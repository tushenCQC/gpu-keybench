"""GPU Keybench portable mode. Generates synthetic matrices locally; no external model or network."""
import json
import math
import statistics
import sys
from pathlib import Path

try:
    import torch
except (ImportError, OSError):
    sys.exit(22)

def timed(op, n):
    for _ in range(5):
        op()
    torch.cuda.synchronize()
    times = []
    for _ in range(20):
        start, end = (torch.cuda.Event(enable_timing=True) for _ in range(2))
        start.record()
        result = op()
        end.record()
        end.synchronize()
        times.append(start.elapsed_time(end))
    if min(times) <= 0:
        sys.exit(23)
    return statistics.median(2 * n**3 / (ms * 1e9) for ms in times), result

def verify(a, b, result):
    if not torch.isfinite(result).all().item():
        sys.exit(23)
    step = a.shape[0] // 16
    expected = a[::step, :].float().cpu().double() @ b[:, ::step].float().cpu().double()
    observed = result[::step, ::step].cpu().double()
    err = ((expected - observed).abs().max() / expected.abs().max()).item()
    if not math.isfinite(err) or err > .01:
        sys.exit(23)

def regular(name):
    n = 4096 if name in ('TF32', 'FP32') else 8192
    dtype = {'FP16': torch.float16, 'BF16': torch.bfloat16}.get(name, torch.float32)
    torch.backends.cuda.matmul.allow_tf32 = name == 'TF32'
    a = torch.randn((n,n),device='cuda',dtype=dtype)
    b = torch.randn_like(a)
    score, result = timed(lambda: torch.mm(a,b), n)
    verify(a,b,result)
    return score

def fp8():
    torch.backends.cuda.matmul.allow_tf32 = False
    n = 8192
    a = torch.randn((n,n),device='cuda').to(torch.float8_e4m3fn)
    b = torch.randn((n,n),device='cuda').to(torch.float8_e4m3fn).t()
    one = torch.ones((),device='cuda')
    def default():
        return torch._scaled_mm(a,b,scale_a=one,scale_b=one,out_dtype=torch.float32,use_fast_accum=False)
    ref, gold = timed(default,n)
    verify(a,b,gold)
    if torch.cuda.get_device_capability() != (8,9) or torch.version.cuda != '13.0':
        return ref,None
    try:
        import importlib.util
        spec=importlib.util.spec_from_file_location('keybench_lt',Path(__file__).with_name('lt.py'))
        lt=importlib.util.module_from_spec(spec)
        spec.loader.exec_module(lt)
        lt.init_library()
        case=lt.Case(a,b,one)
        try:
            configs=case.candidates()
            rank=next(i for i,v in configs.items() if v['config']==lt.CONFIG and v['workspace']==0)
            case.out.fill_(float('nan'))
            if not torch.equal(gold,case.run(rank)):
                return ref,None
            faster,last=timed(lambda: case.run(rank),n)
            if torch.equal(gold,last) and math.isfinite(faster) and faster>0:
                return ref,faster
        finally:
            case.close()
    except (ImportError, OSError, RuntimeError, ValueError, StopIteration, AttributeError):
        pass
    return ref,None

def main():
    if not torch.cuda.is_available() or torch.cuda.device_count()!=1:
        sys.exit(22)
    if torch.cuda.mem_get_info()[0] < 3 * 1024**3:
        sys.exit(21)
    torch.manual_seed(2026)
    torch.backends.cuda.matmul.allow_fp16_reduced_precision_reduction=False
    torch.backends.cuda.matmul.allow_bf16_reduced_precision_reduction=False
    props=torch.cuda.get_device_properties(0)
    modes=['FP16','BF16','FP8','TF32','FP32']
    values={name:[] for name in modes}
    tuned=[]
    for _ in range(2):
        for name in ('FP32','TF32','FP16','BF16','FP8'):
            if name=='BF16' and not torch.cuda.is_bf16_supported():
                continue
            if name=='TF32' and props.major<8:
                continue
            if name=='FP8':
                if (props.major,props.minor)<(8,9) or not hasattr(torch,'_scaled_mm'):
                    continue
                try:
                    baseline,optimized=fp8()
                except (RuntimeError, TypeError, AttributeError):
                    continue
                values[name].append(baseline)
                if optimized is not None:
                    tuned.append(optimized)
            else:
                values[name].append(regular(name))
    avg=lambda a: statistics.mean(a) if len(a)==2 else None
    scores=[avg(values[name]) for name in modes]
    default8=scores[2]
    if len(tuned)==2:
        scores[2]=avg(tuned)
    print(json.dumps(dict(Device=props.name,SM=props.multi_processor_count,
        Current=scores,Default8=default8,Optimized=len(tuned)==2,
        Runtime=str(torch.__version__)+' / '+str(torch.version.cuda)),allow_nan=False))

if __name__=='__main__':
    main()
