# GPU Keybench · 12 次平衡短测 / 12-run balanced comparison

[主表 / Primary](quick-12.csv) · [排除记录 / Set aside](quick-excluded.csv) · [组均值与变化 / Summary](quick-summary.csv) · [复算 / Verify](verify-quick.py)

## 口径 / Design

| Group | Boot | SM | 状态 / Session | 主表 / Included |
|---|---|---:|---|---|
| G1 | U1 | 36 | 开头全开 / Full, opening | Q01, Q02, Q03 |
| G2 | U2 | 34 | 拔盘 / USB absent | Q04, Q05, Q06 |
| G3 | U3 | 34 | 同次启动，手动开核前 / Before manual SM change | Q07, Q08, Q10 |
| G4 | U3 | 36 | 结尾全开 / Full, closing | Q11, Q12, Q13 |

每行表示一次桌面短测。Q 编号仅表示采集先后。13 次校验均通过，175 W 请求和生效值相同。组别依据启动信息、U 盘插拔事件、操作者说明和手动程序结果。短测文件本身的 TensorVerdict 均为 Uncertain，未保存每次曲线摘要。G4 前有调频恢复确认。其它组不假设逐次核实同一调频表。U1–U3 为此附录内部的启动编号，不能理解为另外三次独立于主报告的重启。

Rows are individual desktop runs in capture order. All 13 passed validation at 175 W requested and enforced. Group labels use boot IDs, removable-device events, operator context and the manual utility log. Every short record reports TensorVerdict as Uncertain. A curve restoration is documented before G4, but the short records lack per-run profile digests. U1–U3 are local labels for this appendix. Do not add them to the boot count of the offline study.

## 测后选择 / Post-hoc selection

六列为 FP16、BF16、FP8 E4M3（默认）、TF32、FP32 和显式 FP8 Lt。FP16、BF16 和两条 FP8 路径取 8192 阶，TF32、FP32 取 4096 阶。单位 TFLOPS。先取每列两遍中位数的均值，再对同组各次等权平均。每列的内部波动为两遍差值的绝对值除以两遍均值，再乘 100。六列的算术平均记作 gap_pct。只在 G3 的四次中排除分数最高的一次，不对其他组择优。

The six metrics are FP16, BF16, default FP8 E4M3, TF32, FP32 and explicit FP8 Lt. Matrix order is 8192 except for TF32 and FP32 at 4096. Each run averages two pass medians in TFLOPS. The group mean gives equal weight to selected runs. For each metric, divide the absolute gap between passes by their mean and multiply by 100. The simple mean of all six percentages is gap_pct. Only G3 had a fourth observation. The highest gap in that group was set aside after collection, with no trimming of the three other groups.

| Q07 | Q08 | Q09 | Q10 |
|---:|---:|---:|---:|
| 2.020% | 1.745% | **3.947%** | 1.652% |

Q09 的 TF32 两遍为 39.17 和 35.01 TFLOPS。它仍是有效测量，保留在单独的 CSV 中。这不是预先规定的统计异常值检验。不能把所有方向一致解释为统计显著。

Q09 recorded 39.17 and 35.01 TFLOPS for TF32. It remains valid and is retained in a separate CSV. This was not a pre-registered outlier test. The sensitivity comparison cannot establish statistical significance.

## 复算 / Recalculation

G3all 包含 Q09。G3_to_G4 与 G3all_to_G4 各自按 G4 除以对应的 G3 均值减一计算百分比。G1_to_G4 表示首尾变化。所有百分比都用未舍入值计算。G3 和 G4 跨组对照的六项方向在保留 Q09 时不变。

G3all includes Q09. G3_to_G4 and G3all_to_G4 report the percentage change from the respective G3 means to G4. G1_to_G4 compares the two full groups. Calculations use unrounded values. Including Q09 does not change any of the six directions.

Windows 11 · NVIDIA 621.47 · PyTorch 2.14.1+cu130 · CUDA 13.0 · cuBLASLt 130000 · ID 35 · FP8 E4M3 → FP32 · fast accumulation off. The Lt result matched the default result in both passes of every run. These short tests are separate from offline tests 02–04.

使用 Python 3.9+ 在本目录运行，仅读表，不跑分。Run from this directory with Python 3.9+. No GPU access.

~~~text
python -I -B -S verify-quick.py
~~~

[MIT](../LICENSE)
