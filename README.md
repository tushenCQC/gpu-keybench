# GPU Keybench

[下载 Windows x64 版](https://github.com/tushenCQC/gpu-keybench/releases/latest) · [English](README.en.md) · [MCP](#mcp) · [许可证](LICENSE)

Windows 上的单卡 NVIDIA 状态查看与矩阵计算短测工具。查看 CUDA 核心、SM、功耗和温度，保存自己的基准，比较 FP16、BF16、FP8、TF32 和 FP32 吞吐量。中英文界面可随时切换。软件只读显卡状态，不修改驱动、固件、时钟、功耗或启动配置。

**RTX 4060 Ti 16 GB 同卡实测** · [中文报告](https://github.com/tushenCQC/gpu-keybench/blob/b0d98e1f1a5e703073eda5e007221d92bfacb3e6/issue433-follow-up/Report-ZH.pdf) · [English](https://github.com/tushenCQC/gpu-keybench/blob/b0d98e1f1a5e703073eda5e007221d92bfacb3e6/issue433-follow-up/Report-EN.pdf) · [脱敏证据包](https://raw.githubusercontent.com/tushenCQC/gpu-keybench/b0d98e1f1a5e703073eda5e007221d92bfacb3e6/Issue433-evidence-MIT.zip) · [复算与许可](https://github.com/tushenCQC/gpu-keybench/blob/b0d98e1f1a5e703073eda5e007221d92bfacb3e6/issue433-follow-up/README.md)

![英文对照示例](docs/compare-en.png)

上图为离线演示数据。另有[中文基准示例](docs/baseline-zh.png)与[等待测试状态](docs/idle-en.png)。公开包不会预置其他用户的跑分。

## 使用

1. 下载 Release 下的 `GPU-Keybench-1.0.1-win-x64.zip`，完整解压到本地文件夹，运行 `GPUKeybench.exe`。测试平台为 Windows 11 x64、.NET Framework 4.8 和一张 NVIDIA RTX 4060 Ti。使用本机 NVIDIA 驱动提供的 nvidia-smi、NVML 和 CUDA。多个 NVIDIA 设备同时可见时会停止测试。
2. 查看状态无需 Python。若要跑分，点击“选择 Python”，选中已装 CUDA 版 PyTorch 的 **python.exe**。也可设置环境变量 `GPU_KEYBENCH_PYTHON` 为该文件的绝对路径，环境变量优先。开发时测试过 Python 3.12、PyTorch 2.14.1+cu130。下载包不含 Python、PyTorch 或 NVIDIA 二进制文件。
3. 先暂停渲染等负载，按 **T** 运行短测，按 **F5** 刷新。跑分会临时增加功耗和温度，建议保留至少 3 GiB 可用显存。软件不需要管理员权限。发行文件未做商业代码签名，请核对 SHA-256。
4. 点击“设为基准”保存希望比较的状态。确认后会替换旧参考值，后续按相同方法复测。只有你亲自确认处于原厂状态时，这份基准才可以称为原厂值。工具按显卡型号、显存容量、驱动和 PyTorch/CUDA 版本筛选参考值，换同型号显卡请重建基准。

## 如何读数

- 总提升按 `(本次最终成绩 / 基准成绩 − 1) × 100%` 计算。空值表示无可比数据。功耗、频率、核心数、输出精度和算法都可能影响结果。短测不能替代稳定性验证或真实工作流计时。
- 默认使用 CUDA Event 计时。FP16、BF16 和 FP8 测 8192 阶方阵，TF32 和 FP32 测 4096 阶。每轮预热 5 次，测 20 次取中位数，最后对两轮取均值。以原输入在 CPU 上计算分散的 16×16 个双精度参考点，检查有限值与误差。
- FP8 使用 E4M3 输入和 FP32 输出。仅在满足 SM 8.9、CUDA 13.0 和匹配 cuBLASLt 配置时尝试额外候选。两轮都和默认输出逐元素相等才显示候选成绩；如候选较慢也照实显示。不支持的精度可显示横线。该优化局限于本工具中的这一矩阵形状。
- 启动证据来自带有指定卷标的本次本地启动日志，程序只读取有限的匹配标记。证据缺失时不宣称解锁。相对用户基准观察到的吞吐增幅也不能证明硬件状态。程序不包含解锁、驱动安装或硬件调校功能。
- 便携版在 `%LOCALAPPDATA%\GPUKeybench` 保存语言、所选解释器路径、基准及最近结果。不会联网收集数据。刷新只展示相同启动及配置下可匹配的最近成绩。

## MCP

本地标准输入输出（stdio），无监听端口。把客户端中的 command 设为解压目录内 `GPUKeybench.Mcp.exe` 的完整路径。默认只允许查询，只有明确加入 `--allow-benchmark` 才会提供短测工具。示例路径需替换为你自己的安装目录。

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

| 工具 | 行为 |
| --- | --- |
| `gpu_status` | 查询设备、核心、功耗与温度 |
| `latest_results` | 读取可匹配的最近成绩及增幅 |
| `run_benchmark` | 按需跑一次短测并保存。需启用参数，占用 GPU |

三个工具都不接收路径、命令或任意参数。窗口和 MCP 共用同一会话互斥锁，避免重复跑分。跑分后按 F5 更新已打开的窗口。不需要 AI 跑分时，移除启动参数。建议 MCP 客户端超时设为 120 秒。

## 构建与验证

在带 .NET Framework 4.8 的 Windows PowerShell 中，仓库根目录运行 `./build.ps1`。默认生成 `dist`。保留 `worker.py` 与 `lt.py` 在两个 exe 旁。可选的 `-ClassicRoot` 只供已持有并审核过旧版私有后端的用户迁移，它绑定本地脚本摘要，保留原有历史；公开便携版独立运行，不依赖这些文件。

在独立测试环境安装官方 Python MCP SDK 1.x 后运行 `python tests/mcp_client.py dist/GPUKeybench.Mcp.exe`。加 `--test-gpu` 会实际跑一次短测。详见 [English build notes](README.en.md#build-and-test)。

## 来源和许可

界面信息层次参考 [Fan Control](https://github.com/Rem0o/FanControl.Releases) 与 [Libre Hardware Monitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)。FP8 候选选择的实验思路参考 [Harry Chen 的 GEMM 研究](https://github.com/Harry-Chen/unlocked-ada-gemm)。本项目独立实现，未附带上游固件、第三方图标、显卡驱动或测试报告。由作者使用 AI 辅助开发和验证。

GPU Keybench 使用标准 [MIT 许可证](LICENSE)。欢迎使用、修改、分发或将代码及文档收录到其他仓库。复制软件的全部或实质部分时，请一并保留版权声明和许可文本。配套实测数据的许可见[报告分支](https://github.com/tushenCQC/gpu-keybench/tree/report-rtx-4060-ti-16gb)。
