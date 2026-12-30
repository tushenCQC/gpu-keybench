"""Exercise the cuBLASLt ABI mismatch without loading CUDA or PyTorch."""
import sys
import runpy
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch

fake=SimpleNamespace(__file__=__file__)
class Function:
    def __call__(self):
        return 999999
lib=SimpleNamespace(cublasLtGetVersion=Function())
with patch.dict(sys.modules, {"torch":fake}), patch("ctypes.WinDLL",return_value=lib,create=True):
    lt=runpy.run_path(str(Path(__file__).resolve().parents[1]/"src"/"lt.py"))
    try:
        lt["init_library"]()
    except RuntimeError as e:
        assert isinstance(e,lt["Unavailable"]) and str(e)=="runtime"
    else:
        raise AssertionError("incompatible library unexpectedly accepted")
print("PASS: version mismatch reaches the optional candidate fallback")
