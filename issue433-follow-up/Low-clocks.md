# 首次全开调频的持续低频

R20 和 R21 正确完成，保留实际耗时。R38 和 R39 使用同一调频表复测。两轮不在同一次启动内。

### 07 · 混合负载前 20 秒，独立采样的 SM 频率

第 27 批结束时（6.032 秒）为 2,535 MHz。第 28、29 批（6.313、6.625 秒）依次降至 1,860、1,005 MHz。混合负载的独立样本中，F36a 有 1,158/1,171 个低于 1,600 MHz，F36b 为 0/1,170。

| 阶段与指标 | F36a   /   S2 | F36b   /   S3 |
| :--- | ---: | ---: |
| 07 平均 SM 频率 / MHz | 1,224.3 | 2,574.7 |
| 07 平均板功耗 / W | 83.43 | 136.25 |
| 08 采样平均 SM 频率 / MHz | 1,118.9 | 2,871.3 |
| 08 采样平均板功耗 / W | 56.22 | 89.10 |
| 08 采样低于 1,600 MHz | 1,346 / 1,346 | 0 / 939 |
| 08 总用时 / s | 753.292 | 538.699 |

H3 相差 214.593 秒，其中采样相差 207.731 秒。R21 的解码末 27 秒又达到约 2,395 MHz、171 W。前后功耗上限均为 175 W。热限制与硬件功率制动累计未增加。

**驱动信号存在矛盾，根因未定**

R21 采样时，软件功率限制计时增加约 493.7 秒，但 1,346 条瞬时读数均未出现对应功率位。采样时序可能影响解释。数据不支持固定 56 W 上限，也不足以把降频单独归因于开核、调频或驱动。

R20 从第 28 批起，1,609 个批末读数均不高于 1,860 MHz。相同 12 次 FP16 乘法的批次均时从约 146 ms 升至 304 ms，计算时间也随之改变。

相反的例子也存在。R10 和 R32 的 H3 采样分别有 336 和 888 条记录含功率位 0x04，但各自采样区间的软件功率限制计时增量都为零。两类读数不一致并非低频轮独有。

*data/mixed-batches.csv [R20, rows 27–29]   /   data/sensors.csv [R20, R21, R38, R39]*

---

# Sustained low clocks in the first run

R20 and R21 completed correctly. R38 and R39 repeated these workloads on the same tuning table in a different boot. All four results are retained.

### 07 · SM clock over the first 20 seconds of mixed load

At 6.032 s, batch 27 ended at 2,535 MHz. Batches 28 and 29 ended at 1,860 and 1,005 MHz at 6.313 and 6.625 s. The independent stream had 1,158/1,171 samples below 1,600 MHz in F36a and 0/1,170 in F36b.

| Stage and measure | F36a   /   S2 | F36b   /   S3 |
| :--- | ---: | ---: |
| 07 mean SM clock / MHz | 1,224.3 | 2,574.7 |
| 07 mean board power / W | 83.43 | 136.25 |
| 08 sampler mean SM clock / MHz | 1,118.9 | 2,871.3 |
| 08 sampler mean board power / W | 56.22 | 89.10 |
| 08 sampler below 1,600 MHz | 1,346 / 1,346 | 0 / 939 |
| 08 elapsed / s | 753.292 | 538.699 |

H3 differed by 214.593 s, of which 207.731 s came from sampling. The final 27 s of R21 decoding returned to about 2,395 MHz and 171 W. The enforced limit stayed at 175 W. Thermal and hardware power-brake counters did not rise.

**Conflicting telemetry leaves the cause open**

In R21 sampling, the software power-cap counter rose by about 493.7 s, yet none of 1,346 snapshots showed that power bit. Sampling cadence may matter. The evidence does not establish a fixed 56 W cap or isolate SM count, tuning or the driver as the cause.

Starting with batch 28, none of 1,609 R20 batch-end readings exceeded 1,860 MHz. Mean wall time for twelve FP16 multiplies rose from about 146 to 304 ms per batch, confirming a throughput change alongside the sensor readings.

The reverse also occurred. R10 and R32 had 336 and 888 sampling records with the 0x04 power bit, yet both sampler windows showed zero change in the software power-cap counter. This disagreement was not unique to F36a.

*data/mixed-batches.csv [R20, rows 27–29]   /   data/sensors.csv [R20, R21, R38, R39]*
