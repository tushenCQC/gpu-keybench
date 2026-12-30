# GPU Keybench · RTX 4060 Ti 16 GB

## 补充报告与转载许可 / Follow-up and reuse

[中文补充报告](issue433-follow-up/Report-ZH.pdf) · [English follow-up](issue433-follow-up/Report-EN.pdf) · [证据包 / Evidence ZIP](Issue433-evidence-MIT.zip) · [校验值 / Checksums](issue433-follow-up/SHA256SUMS.txt) · [说明 / Guide](issue433-follow-up/README.md) · [License](LICENSE)

本分支现以标准 MIT 许可重新提供 GPU Keybench 作者拥有权利的报告、图表、测量数据及验证代码。允许其他仓库收录、修改和再分发，随副本保留 LICENSE 即可。这包括与原报告固定版本字节一致的 blocks.csv。本页下方是初版说明，后续 H3 和混合负载数据见补充报告。

The GPU Keybench authors reissue their reports, charts, measurements and verification code on this branch under the standard MIT license. Other repositories may copy, adapt and redistribute them with LICENSE, including the byte-identical blocks.csv from the first report. The original guide below describes the first release. See the follow-up for H3 and mixed-load results.

## 原始报告 / Original report

[中文报告](GPU-Keybench-ZH.pdf) · [English report](GPU-Keybench-EN.pdf) · [中文 Markdown](GPU-Keybench-ZH.md) · [English Markdown](GPU-Keybench-EN.md)

[GPU Keybench · 测量工具 / Measurement tool](https://github.com/tushenCQC/gpu-keybench) · [Windows v1.0.1](https://github.com/tushenCQC/gpu-keybench/releases/tag/v1.0.1)

## 阅读顺序

报告中的 R 是用来计算原厂总提升的指定复测，X1、X2 是之后的补充样本。新版界面截图使用 X2。请用相同测试编号核对表格，避免把不同时间的成绩拼成一次测试。所有 GPU 算力均以 TFLOPS 记录。

| 文件 | 内容 |
| --- | --- |
| [desktop-history.csv](desktop-history.csv) | 63 次历史桌面短测，每次一行，依次编号 B001–B063。驱动、功耗和 SM 数可能不同。未采集的字段留空。 |
| [short-tests.csv](short-tests.csv) | 正文选定样本的 166 行数据，保留两次测量、矩阵尺寸及默认值。与上表部分重叠，不应合并计数。 |
| [blocks.csv](blocks.csv) | 146 个独立实验区块的成绩、各组中位数与遥测。 |
| [stress.csv](stress.csv) | 临时配置的 776 次压力校验，使用相对秒数。 |
| [截图](assets) | 3 张历次界面截图和 4 张新版中英文及宽窄窗口截图。采用本地界面和实测记录离线渲染，时间标签已移除。 |

需要比较硬件变化时，请看第 3 节同一曲线的 34 SM 和 36 SM 对照。需要比较显式选择算法的收益时，请看第 4 节。默认 FP8 与候选 FP8 同时保留。H3 渲染性能和长期稳定性尚未验证。

## Reading guide

The baseline comparison uses run R. X1 and X2 are separate follow-up runs. The new dashboard screenshots show X2. Match the run ID before comparing values. All throughput figures use TFLOPS.

- **desktop-history.csv** contains one row per desktop run in collection order, B001–B063. Empty cells indicate missing readings. The runs span different driver versions, power limits and SM counts.
- **short-tests.csv** contains 166 pass-level rows for the selected runs. These overlap with the history and should not be counted twice.
- **blocks.csv** contains 146 measurement blocks with group medians and telemetry. **stress.csv** contains 776 batch checks with relative elapsed time.
- **assets** includes three earlier views and four new dashboard views rendered from local UI code and actual results with timestamps removed.

Section 3 compares SM counts on the same frequency profile. Section 4 measures explicit algorithm selection separately. H3 rendering and long-term stability were not evaluated. This package was prepared with AI assistance and reviewed against local measurements.
