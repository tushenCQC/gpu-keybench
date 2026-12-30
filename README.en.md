# GPU Keybench

[Download for Windows x64](https://github.com/tushenCQC/gpu-keybench/releases/latest) · [简体中文](README.md) · [MCP](#mcp) · [License](LICENSE)

A bilingual Windows dashboard for a single NVIDIA GPU. Check SM and CUDA core counts, power and temperature, then compare FP16, BF16, FP8, TF32 and FP32 throughput against your own measurements. Keybench does not change clocks, power limits, drivers, firmware or boot settings.

**RTX 4060 Ti 16 GB benchmark** · [English report](https://github.com/tushenCQC/gpu-keybench/blob/b0d98e1f1a5e703073eda5e007221d92bfacb3e6/issue433-follow-up/Report-EN.pdf) · [中文](https://github.com/tushenCQC/gpu-keybench/blob/b0d98e1f1a5e703073eda5e007221d92bfacb3e6/issue433-follow-up/Report-ZH.pdf) · [Redacted evidence](https://raw.githubusercontent.com/tushenCQC/gpu-keybench/b0d98e1f1a5e703073eda5e007221d92bfacb3e6/Issue433-evidence-MIT.zip) · [Replication and license](https://github.com/tushenCQC/gpu-keybench/blob/b0d98e1f1a5e703073eda5e007221d92bfacb3e6/issue433-follow-up/README.md)

![Sample comparison with synthetic scores](docs/compare-en.png)

All example screenshots use synthetic data. [Chinese example](docs/baseline-zh.png) · [Before a run](docs/idle-en.png)

## Quick start

1. Extract the entire `GPU-Keybench-1.0.1-win-x64.zip` release and start `GPUKeybench.exe`. Tested on Windows 11 x64 with .NET Framework 4.8 and one NVIDIA RTX 4060 Ti. Requires the driver's nvidia-smi, NVML and CUDA libraries. The application stops testing if multiple NVIDIA devices are visible.
2. Status works without Python. For tests, choose **Select Python** and pick a trusted `python.exe` with CUDA-enabled PyTorch, or set `GPU_KEYBENCH_PYTHON` to its full path. The environment variable takes precedence. Tested with Python 3.12 and PyTorch 2.14.1+cu130. Python, PyTorch and NVIDIA binaries are not bundled.
3. Stop competing GPU jobs. Allow at least 3 GiB of free VRAM. Press **T** for one benchmark or **F5** to refresh. GPU load, temperature and power can rise temporarily. No administrator rights are required. The binaries are unsigned. Verify the published SHA-256 before use.
4. Choose **Set reference** to save the current run for comparison. This replaces the previous reference after confirmation. A user-selected reference is only a stock baseline if you measured the stock configuration. References are matched on GPU model, VRAM, driver and PyTorch/CUDA runtime. Recreate the reference after replacing the card, even with the same model.

## Reading the results

Total gain is `(current / reference − 1) × 100%`. A dash means no comparable data. Changes in power limit, clocks, SM count or algorithm can all affect the result. Short GEMM timings do not establish application speedups or long-term stability.

* Square matrices use dimension 8192 for FP16, BF16 and FP8, or 4096 for TF32 and FP32. Each pass warms up five times and takes the median of 20 GPU event timings. The result averages two passes. The worker checks finiteness and compares 16 × 16 distributed output samples with a CPU FP64 reference.
* FP8 uses E4M3 inputs and FP32 output. A second cuBLASLt candidate is tried only for a matching SM 8.9 and CUDA 13.0 setup. The candidate must match the default output element by element in both passes. A slower candidate is still shown. Unsupported modes can be unavailable. This selection applies only to the benchmark shape.
* On supported systems a boot indicator checks for matching, current-session evidence in an existing local boot log. It cannot prove live throughput. A measured uplift is relative to a user-selected reference. There is no unlocker, firmware payload, driver installer or tuning utility in this package.
* The portable build stores language, the selected interpreter path, reference and latest measurement under `%LOCALAPPDATA%\GPUKeybench`. Refresh matches the current boot and device state. No telemetry is uploaded.

## MCP

Use a local stdio client. There is no listening port. Replace the example path with the path to your extracted executable.

```json
{
  "mcpServers": {
    "gpu-keybench": {
      "command": "C:\\Apps\\GPUKeybench\\GPUKeybench.Mcp.exe",
      "args": ["--allow-benchmark"]
    }
  }
}
```

| Tool | Effect |
| --- | --- |
| `gpu_status` | Read device state, core count, temperatures and power. |
| `latest_results` | Read recent compatible scores and gains. |
| `run_benchmark` | Run and save one local benchmark. Requires explicit opt-in. |

Omit `--allow-benchmark` to expose only the first two tools. All tools accept empty arguments only. The UI and server share a benchmark lock within a Windows session. Press F5 to read a measurement made by the server. A client timeout of 120 seconds is recommended.

## Build and test

Run `./build.ps1` in Windows PowerShell from the repository root with .NET Framework 4.8 installed. Use `dist` as a complete folder. Keep `worker.py` and `lt.py` beside the executables. The optional `-ClassicRoot` flag is for migration only. It pins script hashes for owners of an existing, independently trusted legacy installation. The public build has no dependency on private scripts or historical data.

Install the official Python MCP SDK 1.x in an isolated test environment. Run `python tests/mcp_client.py dist/GPUKeybench.Mcp.exe` to check both permission modes. Add `--test-gpu` to request one real test.

## Credits and license

The dashboard draws on the information hierarchy of [Fan Control](https://github.com/Rem0o/FanControl.Releases) and [Libre Hardware Monitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor). FP8 experiments were informed by [Harry Chen's GEMM research](https://github.com/Harry-Chen/unlocked-ada-gemm). This independent, AI-assisted implementation includes no upstream firmware, third-party icons, drivers or personal benchmark reports.

GPU Keybench uses the standard [MIT License](LICENSE). You may use, modify, redistribute and include the code or documentation in another repository. Keep the copyright and permission notices with copies or substantial portions. See the [report branch](https://github.com/tushenCQC/gpu-keybench/tree/report-rtx-4060-ti-16gb) for the benchmark data license.
