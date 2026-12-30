# RTX 4060 Ti 16 GB · Follow-up to #433

[中文 PDF](Report-ZH.pdf) · [English PDF](Report-EN.pdf) · [中文 Markdown](Report-ZH.md) · [English Markdown](Report-EN.md) · [GPU Keybench](https://github.com/tushenCQC/gpu-keybench)

**34 与 36 SM 同卡对照，175 W。** 默认 FP8 在原 F 和新 03 两轮分别下降 5.29% 和 4.25%。在新的 02 配对中，显式路径在两种 36 SM 曲线下都赢得 8/8 对，在 34 SM 下平均变化约 −0.10%。同次启动中，两边都用 F 曲线，H3 从 34 到 36 SM 节省 7.534 秒（1.38%）。固定 36 SM，从零偏移恢复核心与显存调频，H3 节省 21.719 秒（3.88%）。每种状态各有一次有效计时。首次全开低频异常单列。

**34 vs 36 SMs on one board at 175 W.** Default FP8 fell by 5.29% in the original F series and 4.25% in the new 03. In test 02, the explicit path won 8/8 pairs on each 36 SM profile. Mean changes on both 34 SM states were about −0.10%. With F tuning on both sides, 36 SMs saved 7.534 s (1.38%) over 34 in H3. At 36 SMs, restoring core and memory tuning saved 21.719 s (3.88%) over zero offsets. These comparisons share one boot and one completion per state. The earlier low-clock episode is documented separately.

| 核查问题 / Review item | 文件 / Evidence | 范围 / Scope |
|---|---|---|
| 1 · 顺序 / Order | [运行次序 / Runs](data/runs.csv) · [初版 / Original](data/legacy-blocks.csv) | 跨启动反序，非同会话 ABA / Reversed across boots, no single-boot ABA |
| 2 · 同算法 / Matched cuBLASLt | [八对结果 / Pairs](data/blocks.csv) · [汇总 / Means](data/summary.csv) | T34, F36a, Z36, B34 · 8192³ · E4M3 → FP32 · ID 35 |
| 3 · 时钟、功耗 / Clock and power | [每区块 / Blocks](data/blocks.csv) · [组内采样 / Group samples](data/group-samples.csv) | 新 Z36 八块，旧 Z34 四块 / Eight new Z36 blocks, four historical Z34 blocks |
| 4 · 设备与读回 / Device and logs | [脱敏摘录 / Excerpts](logs/device-and-boot.md) | S3 loader plus two earlier pairs of 34/36 SM readbacks |
| 5 · 稳定性和 H3 / Endurance and H3 | [完整性 / Checks](data/integrity.csv) · [混合 / Mixed](data/mixed.csv) · [H3](data/h3.csv) · [未完成 / Exceptions](data/exceptions.csv) | 五次十分钟、五次成功渲染。无长期结论，L3 仍限首项 / Five ten-minute runs, five renders. Long-term stability and a broader L3 sweep remain open. |
| 低频异常 / Low clocks | [专题 / Analysis](Low-clocks.md) · [全曲线 / Telemetry](data/sensors.csv) | R20/R21 vs R38/R39 · 同曲线跨启动 / Same profile across boots |

## 桌面短测附录 / Desktop supplement

[第 12 页的数据与复核规则 / Page 12 data and selection rule](short-tests/README.md) · [12 次主表 / Balanced set](short-tests/quick-12.csv) · [另存 1 次 / Excluded observation](short-tests/quick-excluded.csv)

这一批是独立的 GPU Keybench 桌面短测。13 次测量均通过校验，按四组各三次展示。Q09 是唯一从主表剔除的记录。选择规则在测后确定，结果同时报告保留全部数据的对照。上述 39 条离线记录与这 13 次短测互不合并。

The desktop series is separate from the 39 offline records. All 13 measurements passed their checks. The balanced set retains three runs per group, with Q09 excluded under a post-hoc rule. The all-runs comparison is also reported.

## 复核 / Verify

[R30 监控停测记录 / Guard stop](logs/monitor-stop.md) · [完整硬件清单与日志 / Hardware and logs](logs/device-and-boot.md)

在 data 目录用 Python 3.9 或更高版本运行以下命令。只读这些表格，无需 NVIDIA 显卡。结果只证明数字之间是否一致。每个区块的首次测量与重测不能拼接。分组、计时和归一化见[中文数据说明](Guide-ZH.md)及[英文数据字典](data/README.md)。

Run the following from the data directory with Python 3.9 or later. It checks consistency using only the exported tables. No GPU is required. See the [data dictionary](data/README.md) for pairing and timing rules.

~~~text
python -I -B -S verify.py
~~~

## 许可 / Reuse

本补充包中作者拥有权利的报告、图表、实测数据、界面示例和验证代码按标准 [MIT](LICENSE) 提供。欢迎将整个目录复制到其他仓库并保留 LICENSE。只摘录部分文件时，请随附该版权和许可声明。第三方商标和被引用的外部项目仍归各自权利人所有。

The authors make their reports, figures, measurements, dashboard examples and verification code in this package available under the standard [MIT License](LICENSE). You may vendor this directory in another repository. Keep LICENSE with the files you redistribute. Third-party marks and referenced projects remain with their respective owners.

[最初提交的 blocks.csv / Pinned original](https://github.com/tushenCQC/gpu-keybench/blob/50e8ed27c0acc2df5c763fc63207079e4eaebf1e/blocks.csv) · [原帖 / Issue](https://github.com/physicsdolphin/nv-uefi-unlocker/issues/433) · [维护者回复 / Review](https://github.com/physicsdolphin/nv-uefi-unlocker/issues/433#issuecomment-8211404891) · [项目证据目录 / Upstream record](https://github.com/physicsdolphin/nv-uefi-unlocker/tree/main/docs/evidence/issue433-4060ti-2803-sm-power-1230)

[legacy-blocks.csv](data/legacy-blocks.csv) 是此次 MIT 授权下重新提供的副本，与旧版内容逐字节一致。原有提交不变。The enclosed copy is reissued under MIT and matches the historical file byte for byte. The historical commit is unchanged.

SHA-256 · `002972f61f83c5715aed269dda1ffacf7c5385b159cc9660750df9a976ff3073`

[全部文件校验值 / Package checksums](SHA256SUMS.txt)
