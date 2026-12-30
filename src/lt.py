"""GPU Keybench fixed FP8 comparison for the CUDA 13.0 cuBLASLt ABI on SM 8.9.
Only the CUDA libraries provided by the user's PyTorch are loaded.
"""
import ctypes as ct
from pathlib import Path
import torch

CONFIG = dict(id=35, tile=20, splitK=1, reduction=0, swizzle=1, custom=0, stages=15)
N = 8192
class Unavailable(RuntimeError):
    pass

def require(ok, code):
    if not ok:
        raise Unavailable(code)

P=ct.c_void_p
I=ct.c_int
U=ct.c_uint32
Z=ct.c_size_t
ref=ct.byref
class Algo(ct.Structure):
    _fields_=[("data",ct.c_uint64*8)]
class Result(ct.Structure):
    _fields_=[("algo",Algo),("workspace",Z),("state",I),("waves",ct.c_float),("reserved",I*4)]
assert ct.sizeof(Algo)==64 and ct.sizeof(Result)==96
dll=None
def api(name,*args):
    f=getattr(dll,'cublasLt'+name)
    f.argtypes=list(args)
    f.restype=I
    return f
def init_library():
    global dll,version,new_handle,new_desc,attr,new_layout,new_pref,pref_attr,heuristic,config_get,algo_check,mm
    dll=ct.WinDLL(str(Path(torch.__file__).parent/'lib'/'cublasLt64_13.dll'))
    version=api('GetVersion')
    version.restype=Z
    if version()!=130000:raise Unavailable('runtime')
    new_handle=api('Create',P)
    new_desc=api('MatmulDescCreate',P,I,I)
    attr=api('MatmulDescSetAttribute',P,I,P,Z)
    new_layout=api('MatrixLayoutCreate',P,I,ct.c_uint64,ct.c_uint64,ct.c_int64)
    new_pref=api('MatmulPreferenceCreate',P)
    pref_attr=api('MatmulPreferenceSetAttribute',P,I,P,Z)
    heuristic=api('MatmulAlgoGetHeuristic',P,P,P,P,P,P,P,I,P,P)
    config_get=api('MatmulAlgoConfigGetAttribute',P,I,P,Z,P)
    algo_check=api('MatmulAlgoCheck',P,P,P,P,P,P,P,P)
    mm=api('Matmul',P,P,P,P,P,P,P,P,P,P,P,P,P,P,Z,P)
def check(rc):
    if rc:raise RuntimeError(f'cuBLASLt status {rc}')
def make(f,*args):
    h=P()
    check(f(ref(h),*args))
    return h
def set_attr(f,h,key,obj):
    check(f(h,key,ref(obj),ct.sizeof(obj)))
def config(algo):
    fields={}
    for k,name in enumerate(('id','tile','splitK','reduction','swizzle','custom','stages')):
        val=U(); size=Z()
        if config_get(ref(algo),k,ref(val),4,ref(size))==0 and size.value==4:fields[name]=val.value
    return fields

class Case:
    def __init__(self, a, b, one):
        m=n=k=N
        dt=0  # CUDA_R_32F
        workspace=64<<20
        self.a,self.b,self.one=a,b,one
        self.out=torch.empty((m,n),device='cuda',dtype=torch.float32)
        self.ws=torch.empty(workspace,dtype=torch.uint8,device='cuda')
        self.h=make(new_handle)
        self.desc=make(new_desc,68,0)
        # Compute D^T = B^T A^T, using column-major descriptors.
        set_attr(attr,self.desc,3,I(1))
        set_attr(attr,self.desc,4,I(0))
        for idx in (17,18):set_attr(attr,self.desc,idx,P(self.one.data_ptr()))
        set_attr(attr,self.desc,25,ct.c_int8(0))
        self.pref=make(new_pref)
        set_attr(pref_attr,self.pref,1,Z(workspace))
        self.layouts=[make(new_layout,28,k,n,k),make(new_layout,28,k,m,k),make(new_layout,dt,n,m,n)]
        self.la,self.lb,self.ld=self.layouts
        self.op=(self.h,self.desc,self.la,self.lb,self.ld,self.ld)
        self.alpha=ct.c_float(1)
        self.beta=ct.c_float(0)
        self.stream=torch.cuda.current_stream()
        self.args=(self.h,self.desc,ref(self.alpha),self.b.data_ptr(),self.la,self.a.data_ptr(),self.lb,ref(self.beta),
                   self.out.data_ptr(),self.ld,self.out.data_ptr(),self.ld)
        self.tail=(self.ws.data_ptr(),workspace,self.stream.cuda_stream)
        self.algos={}
        self.meta={}
    def candidates(self,maximum=256):
        items=(Result*maximum)();num=I()
        check(heuristic(*self.op,self.pref,maximum,items,ref(num)))
        self.requested=maximum
        self.returned=num.value
        for i in range(num.value):
            item=items[i]
            if item.state or item.workspace>self.ws.numel():continue
            alg=Algo.from_buffer_copy(item.algo)
            self.add(i,alg)
        return self.meta
    def add(self,i,alg):
        r=Result()
        if algo_check(*self.op,ref(alg),ref(r)) or r.state or r.workspace>self.ws.numel():return False
        self.algos[i]=alg
        self.meta[i]=dict(config=config(alg),workspace=r.workspace,waves=float(r.waves))
        return True
    def run(self,i):
        check(mm(*self.args,ref(self.algos[i]),*self.tail))
        return self.out
    def close(self):
        torch.cuda.synchronize()
        for h in self.layouts: check(api('MatrixLayoutDestroy',P)(h))
        check(api('MatmulPreferenceDestroy',P)(self.pref))
        check(api('MatmulDescDestroy',P)(self.desc))
        check(api('Destroy',P)(self.h))
