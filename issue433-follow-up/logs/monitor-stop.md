# R30 · 保护中断 / Monitor stop

仅列监测器最后七条读数，秒数相对于本段首条记录。温度为显卡核心读数，余量为驱动 T.Limit。三列累计值单位为微秒。下表用来解释为何停止，不纳入 H3 计时。

The last seven readings are relative to the first row below. Temperature is the GPU core reading. Margin is the driver T.Limit reading. The last three columns are cumulative microseconds. This incomplete attempt contributes no H3 performance figure.

| Δs | °C | Margin °C | MHz | W | Event | SW thermal | HW thermal | HW brake |
|---:|---:|---:|---:|---:|---|---:|---:|---:|
| 0.000 | 51.41 | 45 | 2910 | 99.75 | 0x24 | 0 | 0 | 0 |
| 0.500 | 43.28 | 33 | 2910 | 93.78 | 0x24 | 0 | 0 | 0 |
| 1.015 | 41.84 | 46 | 2910 | 92.23 | 0x24 | 0 | 0 | 0 |
| 1.531 | 41.73 | 34 | 2910 | 89.93 | 0x24 | 0 | 0 | 0 |
| 2.047 | 41.98 | 46 | 2910 | 85.57 | 0x24 | 0 | 0 | 0 |
| 2.578 | 42.28 | 37 | 2910 | 87.14 | 0x24 | 0 | 0 | 0 |
| 3.094 | 42.81 | 46 | 2910 | 89.58 | 0x24 | 0 | 0 | 0 |

R30 在最后确认 8/20 步后被本地监控停止，未产出视频。全程 462 条主采样，最高 56.77°C。系统在同一秒还记下 nvlddmkm 事件 153，消息未指明根因。R31 只触发防重复提交检查。R32 重新执行成功，监测版本增加了约 100 ms 的复核。此前没有中间读数，无法推断新规则会如何判定 R30。

The local guard stopped R30 after the last confirmed step, 8/20. No file was produced. The 462 primary samples peaked at 56.77°C. Windows recorded nvlddmkm event 153 in the same second without identifying a cause. R31 was blocked before submission. R32 completed with additional checks about 100 ms apart during alerts. The missing intermediate readings prevent a retrospective verdict on R30.

[运行记录 / Run index](../data/runs.csv) · [未完成尝试 / Incomplete attempts](../data/exceptions.csv)
