# 设备与日志摘录 / Device and log excerpts

单台台式机，2026-12-30。下表据硬件清单、原报告和运行记录交叉核对。仅保留与复核有关的型号和版本。摘录省略时间、日志前缀、路径、序列号、设备实例和地址。行中的 [...] 表示删节。

One desktop, 2026-12-30. Inventory, the original report and run records establish the platform. Excerpts omit timestamps, logger prefixes, paths, serials, device instances and addresses. In-line omissions are marked [...].

| 项目 / Item | 记录 / Value |
|---|---|
| GPU | NVIDIA GeForce RTX 4060 Ti 16 GB · AD106 · PCI 10de:2803 |
| VBIOS | 95.06.34.00.83 |
| CPU | Intel Core i5-13490F · 10 cores / 16 threads |
| Board / BIOS | ASUS PRIME B760M-K D4 · 1846 |
| Memory | 2 × 16 GiB · DDR4-2400 |
| OS | Windows 11 26H2 build 26300.10253 (ssdiag inventory) |
| Driver | 621.47 (32.0.16.2147) |
| Runtime | PyTorch 2.14.1+cu130 · CUDA 13.0 |
| Tools | nv-uefi-unlocker v2.3.0-rc6 · ssdiag 0.9.13 |

## loader.log · S3 · T34 / Z36 / F36b

该记录只对应 S3 的启动阶段。先测 T34，后测 Z36、F36b。早期 POST-BOOT 和后续验证需顺序阅读。不能据此证明后续 SM 数量，也不能当作原 F 组或 F36a 的日志。

The record covers boot S3 only. T34 preceded Z36 and F36b. Read POST-BOOT before the later checks. These entries do not prove a subsequent SM count or document the original F or F36a boot.

~~~text
POST-BOOT: FEAT_PLM=0xffffffff SS0=0x0 SS1=0x0
POST-BOOT: FACTORY FEAT_READOUT_1=0x00410080 [...]
TX: execution verified
POST-FLR selectors: ss0=0x88888888 ss1=0x8 [...]
POST-FLR: verified (selectors survive AON)
POST-GOP: FEAT_PLM=0xffffffff SS0=0x88888888 SS1=0x8 READOUT_1=0x00000000 [...]
POST-GOP: unlock intact after the console rebuild [...]
HANDOFF-OUT: ss0=0x88888888 ss1=0x8 readout1=0x00000000 feat_plm=0xffffffff [...] ga/ada:ss0_unlock=true ss1_unlock=true plm_open=true
CHAIN-BOUNDARY: LoadImage ok - OS loader image resident
CHAIN-BOUNDARY: StartImage enter - control passes to the OS loader [...]
~~~

## ssdiag 0.9.13 · 34 SM / 36 SM

原 F 所在的启动中，34 与 36 SM 读回位于两次 34 SM 测试之后、两次 36 SM 测试之前。另一次启动 S2 在 F36a 正式测试前也有一对相同摘录。两份中的下列选行逐字相同，合并展示一次。F36b 使用测试前后的核心计数与本次启动记录，没有同期独立的 ssdiag 读回。

In the original F boot, the two readings fall between the 34 SM and 36 SM runs. Another pair in S2 precedes the F36a series. The lines below match in both pairs and appear once. F36b has pre/post core counts and a boot record, with no separate contemporaneous ssdiag dump.

### 34 SM

~~~text
GR_UNIT_TPC sum=17 (readable 3/3 GPCs)  STATUS_OPT_TPC_GPC active=17/18 (MATCH)
total: 17/18 TPC active = 34/36 SM (AD106: 3 GPC x 6 TPC x 2 SM; 1 TPC = 2 SM)
[PASS] TPC scan: active=17/18 TPC = 34/36 SM (AD106; 3 GPC x 6 TPC x 2 SM)
VERDICT [ada]: UNLOCKED (override values live)
~~~

### 36 SM

~~~text
GR_UNIT_TPC sum=18 (readable 3/3 GPCs)  STATUS_OPT_TPC_GPC active=18/18 (MATCH)
total: 18/18 TPC active = 36/36 SM (AD106: 3 GPC x 6 TPC x 2 SM; 1 TPC = 2 SM)
verdict: full die active - 18/18 TPC = 36/36 SM; no TPC cut
[PASS] TPC scan: active=18/18 TPC = 36/36 SM (AD106; 3 GPC x 6 TPC x 2 SM)
VERDICT [ada]: UNLOCKED (override values live)
~~~

两组 Tensor 判定相同，活跃 TPC 数不同。这些快照无法单独证明长期稳定性或 FP8 性能成因。完整日志未随包发布。

Both Tensor verdicts agree, while active TPC counts differ. These snapshots cannot establish long-term stability or explain the FP8 difference. Full machine logs are not distributed.
