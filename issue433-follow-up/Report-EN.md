# RTX 4060 Ti 16 GB | Benchmark supplement

[GPU Keybench](https://github.com/tushenCQC/gpu-keybench) · [#433](https://github.com/physicsdolphin/nv-uefi-unlocker/issues/433) · [Review questions](https://github.com/physicsdolphin/nv-uefi-unlocker/issues/433#issuecomment-8211404891) · [MIT](LICENSE)

## 01  RTX 4060 Ti 16 GB on one board

Follow-up to #433. F denotes core and memory tuning. Z denotes zero offsets. We separate SM count, FP8 algorithm choice and end-to-end rendering.

- DEFAULT FP8   /   03  **-4.25%**  T34 → F36a
- ALGORITHM   /   02  **+6.37%**  F36a · 8 wins in 8 pairs
- H3   /   TUNED 36 vs 34  **7.534 s**  saved vs T34 in F36b

### What the measurements show

With the same offset profile, FP16 throughput increased while default FP8 throughput decreased at 36 SMs. Both the original F series and test 03 showed this direction. The new comparison reversed the order across boots, leaving order effects unresolved.

The same explicit cuBLASLt algorithm won all eight pairs in each 36 SM profile. Both 34 SM sets were nearly flat on average. The finding applies to the measured shape and output precision.

### Session S3 · end-to-end render time, lower is better

Tuned 36 vs tuned 34 SMs saved 7.534 s (1.38%). Restoring tuning at 36 SMs saved 21.719 s (3.88%) vs zero offsets. Each state has one valid render.

**Why there are two tuned 36 SM runs**

F36a entered a low-clock regime and took 753.292 s. F36b did not reproduce it. The profile matched, but boot and monitoring revision differed. Page 9 keeps the first result separate and reports the repeat independently.

The contribution is performance, power and validation evidence for an existing PCI ID, 10de:2803. All measurements use one desktop card.

### Reading guide

| Pages | Question | Evidence |
| :--- | :--- | :--- |
| 02–04 | Does algorithm choice change the FP8 result? | blocks.csv |
| 05–08 | How do tuning and SM count affect each workload? | summary.csv / h3.csv |
| 09–11 | Did low clocks recur? What is still open? | sensors.csv / logs/ |
| 12 | How were 12 desktop runs selected? | short-tests/ |

*#433   /   GPU Keybench   /   Results from data/summary.csv, mixed.csv and h3.csv*

---

## 02  One card, three Windows boots

S1 to S3 identify the order of the offline sessions. The original F, Z and L series are historical measurements and are computed separately.

| Item | Measured configuration |
| :--- | :--- |
| GPU | NVIDIA GeForce RTX 4060 Ti 16 GB   /   AD106   /   10de:2803 |
| VBIOS | 95.06.34.00.83     •     34 SM = 4,352 CUDA     /     36 SM = 4,608 CUDA |
| CPU  /  RAM | Intel Core i5-13490F    /    10C, 16T    /    2 × 16 GiB DDR4-2400 |
| UEFI  /  BIOS | ASUS PRIME B760M-K D4     /     1846     /     nv-uefi-unlocker v2.3.0-rc6 |
| OS  /  NVIDIA | Windows 11 26H2   ·   26300.10253     /     621.47     /     ssdiag 0.9.13 |
| Runtime | PyTorch 2.14.1+cu130     /     CUDA 13.0     /     cuBLASLt 130000 |

### Run order and scope

| Boot | State | SM | Profile | Run IDs | Scope |
| :--- | :--- | ---: | :--- | :--- | :--- |
| S1 | B34 | 34 | F | R01–R10 | USB absent, evidence unknown |
| S2 | F36a | 36 | F | R11–R21 | First tuned run, 07/08 low clocks |
| S3 | T34 | 34 | F | R22–R32 | Tensor, stock SM count |
| S3 | Z36 | 36 | Z | R33–R37 | Stock offsets, 07/08 before 02–04 |
| S3 | F36b | 36 | F | R38–R39 | Restored offsets, only 07/08 |

F uses one custom frequency curve with 34 adjusted points. Memory normally ran at 8,951 MHz. Z has zero offsets on all 127 points and memory at 8,751 MHz. The F/Z comparison changes both core and memory settings. Requested and enforced limits were 175 W throughout.

Each state except B34 has matching boot evidence. B34 retained the tuned profile and 175 W cap. Its missing boot record does not establish the live Tensor state or a factory baseline. Core count, driver, cap and profile digest matched before and after each of the 31 successful tests.

**Order remains a confounder**

The original F order was 34 then 36 in one boot. New test 03 measured F36a in S2 before T34 in S3. Neither order was randomized. The S3 sequence T34, Z36, F36b never returned to 34 SMs.

B34 here identifies S1, distinct from the earlier short test called B34. The 39 records include fan checks (01), GEMM tests (02–04), integrity checks (05–06), mixed work (07) and H3 (08). F36b repeated 07 and 08 only.

*data/runs.csv   /   logs/device-and-boot.md   /   F = tuned   /   Z = zero offsets*

---

## 03  Default FP8 fell in both comparisons

Both comparisons use 34 SMs as the denominator. The original F and new 03 each have eight blocks per condition. The arrows indicate the comparison direction.

| Series | 34 SM | 36 SM | Change | SM MHz | Board W |
| :--- | ---: | ---: | ---: | ---: | ---: |
| Legacy F · FP16 | 77.549 | 79.908 | +3.04% | 2478 → 2410 | 174.49 → 174.68 |
| Legacy F · FP8 | 141.503 | 134.011 | -5.29% | 2407 → 2318 | 174.60 → 174.56 |
| 03 · FP16 | 75.711 | 81.752 | +7.98% | 2289 → 2318 | 174.74 → 174.79 |
| 03 · FP8 | 144.193 | 138.065 | -4.25% | 2307 → 2108 | 174.66 → 174.85 |

### 03 · FP8 throughput, clock and power per block

| # | T34 TFLOPS | T34 MHz | T34 W | F36a TFLOPS | F36a MHz | F36a W |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 145.375 | 2342.5 | 174.48 | 139.087 | 2137.5 | 174.83 |
| 2 | 145.292 | 2335.0 | 174.51 | 138.947 | 2190.0 | 174.98 |
| 3 | 144.345 | 2302.5 | 174.68 | 138.727 | 2125.0 | 174.60 |
| 4 | 144.989 | 2322.5 | 174.78 | 138.803 | 2140.0 | 174.88 |
| 5 | 143.224 | 2267.5 | 174.80 | 137.126 | 2050.0 | 174.77 |
| 6 | 143.897 | 2315.0 | 174.69 | 138.250 | 2095.0 | 174.88 |
| 7 | 143.549 | 2272.5 | 174.68 | 136.552 | 2055.0 | 174.93 |
| 8 | 142.870 | 2295.0 | 174.70 | 137.032 | 2072.5 | 174.91 |

New 03 default FP8 ranged from 142.87 to 145.38 TFLOPS on T34 and 136.55 to 139.09 on F36a. FP16 ranged from 75.10 to 76.57 and 81.03 to 82.17 TFLOPS respectively. Neither pair of ranges overlaps.

**Clock and throughput fell together**

Mean FP8 clock fell from 2,307 to 2,108 MHz in test 03. Six samples per block cannot isolate clock effects from kernel selection or input differences. The package includes per-block measurements for the other precisions, the original F series and zero offsets.

Each block is the median of six group medians. Each group contains 20 CUDA Event timings converted to TFLOPS. The series mean averages eight blocks. All percentages use unrounded data.

Test 03 resets seed 20261230 and warms up for each four-block half. FP16 runs first in blocks 1 and 4 of each half. FP8 runs first in 2 and 3. The two original F halves ran in separate processes.

*data/legacy-blocks.csv [F]   /   data/blocks.csv [03, R14 & R25]   /   data/group-samples.csv*

---

## 04  One algorithm at 34 and 36 SMs

FP8 E4M3 inputs, FP32 accumulation and output, 8192 × 8192 × 8192. Two seeds per state, four pairs per seed. Inputs matched within each pair. The first path alternated.

| State | Default | cuBLASLt | vs default | Wins | Mean SM MHz |
| :--- | ---: | ---: | ---: | ---: | ---: |
| B34 | 94.642 | 94.550 | -0.10% | 1/8 | 2832 → 2828 |
| T34 | 144.890 | 144.739 | -0.10% | 3/8 | 2316 → 2316 |
| F36a | 138.846 | 147.686 | +6.37% | 8/8 | 2145 → 2254 |
| Z36 | 138.718 | 145.467 | +4.87% | 8/8 | 2140 → 2222 |

### Paired algorithm changes · all eight pairs

| ID | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| B34 | -0.25% | -0.01% | +0.05% | -0.50% | -0.02% | -0.01% | -0.03% | -0.01% |
| T34 | +0.01% | -0.05% | +0.50% | -0.32% | -0.38% | +0.27% | -0.26% | -0.59% |
| F36a | +6.66% | +6.60% | +6.57% | +6.10% | +6.45% | +6.35% | +5.93% | +6.27% |
| Z36 | +5.43% | +5.23% | +4.83% | +5.02% | +4.57% | +4.91% | +4.56% | +4.37% |

Within 02, F36a versus T34 was −4.17% on the default path and +2.04% with the explicit algorithm. Both 36 SM profiles won 8/8 pairs. The two 34 SM means changed by about −0.10%. This shape-specific interaction does not predict video throughput.

**Algorithm identity and validation**

cuBLASLt 130000, algorithm ID 35, tile 20, stages 15, splitK 1, swizzle 1, reduction 0, custom 0. Fast accumulation was off. Workspace was 0 of 64 MiB. Sampled inputs matched within each pair. Outputs passed elementwise checks.

### Three historical 36 SM comparisons

| Series | Output / allocation | Default | Lt | Change |
| :--- | :--- | ---: | ---: | ---: |
| L1 | FP32, default allocation | 133.101 | 143.474 | +7.79% |
| L2 | FP32, both preallocated | 132.823 | 143.250 | +7.85% |
| L3 | FP16, first candidate | 117.422 | 146.485 | +24.75% |

Test 02 follows L1. PyTorch allocates each output while Lt reuses a buffer. The gain includes allocation effects. No new 34 SM L2 or broader L3 sweep was run.

*data/blocks.csv [02, R03 / R13 / R24 / R35]   /   data/legacy-blocks.csv [L1, L2, L3]*

---

## 05  Five precisions and control profiles

Test 04 timed eight valid blocks per precision and state. F36b covered only 07 and 08, so it has no five-precision score.

| TFLOPS | B34 | T34 | F36a | Z36 | F36a / T34 | F36a / B34 |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: |
| FP16 | 49.700 | 75.555 | 83.010 | 79.586 | +9.87% | +67.02% |
| BF16 | 49.619 | 82.493 | 85.862 | 79.231 | +4.08% | +73.04% |
| FP8 | 94.013 | 143.520 | 138.933 | 138.277 | -3.20% | +47.78% |
| TF32 | 23.823 | 38.220 | 38.089 | 38.376 | -0.34% | +59.89% |
| FP32 | 12.483 | 12.477 | 13.873 | 13.368 | +11.19% | +11.14% |

The final columns show relative changes. FP8 here uses the default path. In F36a, TF32 block 7 reached 31.60 TFLOPS at 1,850 MHz. Block 8 recovered to 39.57 TFLOPS. All eight blocks remain in the mean.

### Test 03 and earlier controls · separate comparisons

| Series | Contrast | n/side | FP16 | FP8 |
| :--- | :--- | ---: | ---: | ---: |
| P | 36 SM  ·  165 → 175 W | 4 | +4.73% | +1.46% |
| Z | 175 W  ·  34 → 36 SM | 4 | +6.74% | -0.21% |
| F | 175 W  ·  34 → 36 SM | 8 | +3.04% | -5.29% |
| 03 | T34 → F36a | 8 | +7.98% | -4.25% |
| 03 | Z36 → F36a | 8 | +2.72% | -0.42% |

Z36 scored 79.588 FP16 and 138.650 default FP8 TFLOPS in 03. Legacy Z ran 36 then 34 SMs across two boots, four blocks per state. No new eight-block Z34 run exists. F36a and Z36 differ in more than one clock setting.

**Matrices, timing and correctness**

In 04, FP16, BF16 and FP8 use order 8192. TF32 and FP32 use 4096. FP16 and BF16 retain their output types. The rest output FP32. Each group checks its last full result. CPU FP64 checks use an 8 × 8 grid for 03 and 16 × 16 for 02 and 04.

A shared seed did not reproduce the same tensors across SM counts. Matching T34 to F36a by test, block and path yielded 0/16, 0/16 and 0/40 identical sampled input hashes in 02–04. Cross-SM comparisons match method and size.

*data/summary.csv   /   data/blocks.csv [02–04]   /   data/legacy-blocks.csv [P, Z, F]*

---

## 06  Core count, tuning and algorithm

F means custom tuning. Z means zero offsets. Each column uses the state to the left of the arrow as its denominator. A negative H3 time change means faster completion.

The first two contrasts cross boots. The final column compares states in S3.

### Like-for-like results within each test

| Metric | T34 → F36a | Z36 → F36a | Z36 → F36b |
| :--- | ---: | ---: | ---: |
| 04   FP16 | +9.87% | +4.30% | — |
| 04   BF16 | +4.08% | +8.37% | — |
| 04   Default FP8 | -3.20% | +0.47% | — |
| 04   TF32 | -0.34% | -0.75% | — |
| 04   FP32 | +11.19% | +3.78% | — |
| 02   Default FP8 | -4.17% | +0.09% | — |
| 02   Explicit FP8 | +2.04% | +1.53% | — |
| 07   Matmul count | — | — | +0.10% |
| 08   H3 time | — | — | -3.88% |

T34 and F36a use profile F with different SM counts. Z36 and F36a both use 36 SMs with different profiles. F36a was measured first. The first two columns therefore compare across boots and are not chronological sequences.

### Long workloads within session S3

| Contrast | Difference | 07 count | 08 time |
| :--- | :--- | ---: | ---: |
| T34 → F36b | F on both, 34 → 36 SM | +0.56% | -1.38% |
| Z36 → F36b | 36 SM on both, Z → F | +0.10% | -3.88% |

**Results depend on workload and path**

Restoring core and memory tuning on Z36 added just the final two batches (34 + 13 operations) in 07 and saved 21.719 s in 08. In 02, the direction of the T34/F36a difference depends on algorithm choice. Without Z34, this round cannot isolate the effect of adding SMs at zero offsets.

07 uses raw counts for the full ten-minute windows, without rate normalization. F36b has no 02–04 scores. Page 9 examines the anomalous long workloads in F36a.

For 02, compare default with default or explicit with explicit. Comparing a default path to an explicit one would mix the effect of changing the algorithm into the SM-count difference.

*data/summary.csv   /   data/mixed.csv   /   data/h3.csv   /   Percent changes use unrounded values*

---

## 07  Five ten-minute mixed runs completed

Test 07 rotates five precisions. Each batch checks its final full result, with separate CPU spot checks. Counts describe completed work under this schedule, not TFLOPS.

| State | Wall s | Work s | Checks | Matmuls | MHz | W | Peak °C |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| B34 | 600.141 | 429.480 | 1,949 | 35,867 | 2849 | 138.41 | 63.00 |
| T34 | 600.015 | 382.318 | 2,665 | 49,036 | 2571 | 138.16 | 65.00 |
| Z36 | 600.094 | 384.226 | 2,678 | 49,265 | 2496 | 136.84 | 62.29 |
| F36a | 600.250 | 460.059 | 1,636 | 30,096 | 1224 | 83.43 | 54.39 |
| F36b | 600.032 | 371.789 | 2,680 | 49,312 | 2575 | 136.25 | 61.40 |

Batch sizes were 12 FP16, 12 BF16, 21 FP8, 34 TF32 and 13 FP32. Batches had 60 ms rests. No run needed extra cooling from 73°C to 67°C. Passing required at least 600 s elapsed and over 300 s in batches. All 11,608 batch-end checks passed. Peak is the higher sensor or batch reading.

### 05 SM coverage and 06 memory checks

| State | SMs seen | Blocks | Allocated | Read back | Errors |
| :--- | ---: | ---: | ---: | ---: | ---: |
| B34 | 34/34 | 9,216 | 9 GiB | 45 GiB | 0 |
| T34 | 34/34 | 9,216 | 9 GiB | 45 GiB | 0 |
| F36a | 36/36 | 9,216 | 9 GiB | 45 GiB | 0 |

Each state ran 4 × 2,304 blocks with no SM ID drift. Five fill/read patterns covered the same 9 GiB. These checks cannot validate each physical core or all VRAM. Z36 and F36b did not repeat 05/06.

### Five incomplete attempts excluded from 39 records

| Run IDs | Test | Reason for exclusion |
| :--- | :--- | :--- |
| R05 / R15 / R16 | 04 | Status read denied. 0, 26 and 14 partial rows retained locally. |
| R30 | 08 | Guard stop after step 8/20. No video. |
| R31 | 08 | Duplicate guard prevented another submission. |

**Limits of the test**

The other records comprise 31 passes and 3 environment checks. This validates ten minutes with rests. Long-duration saturation and desktop responsiveness remain untested.

*data/runs.csv   /   integrity.csv   /   mixed.csv   /   mixed-batches.csv   /   exceptions.csv*

---

## 08  H3 timing diverged during sampling

One completed offline image-to-video run per state. Server timing spans execution_start to execution_success and excludes service startup. Stage splits use node events and are approximate.

| State | Prep s | Sample s | VAE s | Save s | Total s | Time vs B34 |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: |
| B34 | 17.653 | 574.182 | 43.587 | 0.826 | 636.248 | ref. |
| T34 | 17.194 | 486.450 | 41.768 | 0.821 | 546.233 | -14.15% |
| Z36 | 17.518 | 500.214 | 41.848 | 0.838 | 560.418 | -11.92% |
| F36a | 20.429 | 688.062 | 43.980 | 0.821 | 753.292 | +18.40% |
| F36b | 17.005 | 480.331 | 40.536 | 0.827 | 538.699 | -15.33% |

### Sampling stage · mean clock and board power

| State | Samples | SM MHz | Memory MHz | Board W | GPU use | Run peak °C |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: |
| B34 | 1127 | 2917.1 | 8951.0 | 91.06 | 68.0% | 63.30 |
| T34 | 950 | 2875.0 | 8951.0 | 90.03 | 61.9% | 66.09 |
| Z36 | 978 | 2775.0 | 8751.0 | 88.16 | 63.6% | 62.64 |
| F36a | 1346 | 1118.9 | 8337.7 | 56.22 | 73.1% | 61.73 |
| F36b | 939 | 2871.3 | 8951.0 | 89.10 | 61.7% | 63.33 |

Within S3, F36b saved 21.719 s (3.88%) vs Z36 and 7.534 s (1.38%) vs T34. The 97.549 s (15.33%) reduction vs B34 includes every configuration difference. One completion per state cannot estimate typical variation.

**Matched inputs, separate executions**

MiniMax H3 Ref2VA BF16, FP32 video VAE, one fixed empty-hall reference, 640 × 352, 124 frames, 24 fps, 20 steps, seed 20261022, res_multistep / simple. No cached nodes. The two 34 SM files share one hash and the three 36 SM files share another. The hashes differ across SM counts.

All five clips decoded fully. Hashes do not rate visual quality. Media stayed local. Earlier four-step, 320 × 192 red-ball trials showed visible artifacts and used a different graph. They are excluded.

### Where F36b saved 7.534 s vs T34

| Contrast | Prep s | Sample s | VAE s | Save s | Total s |
| :--- | ---: | ---: | ---: | ---: | ---: |
| T34 − F36b | 0.189 | 6.119 | 1.232 | -0.006 | 7.534 |

Positive differences mean that F36b took less time.

*data/h3.csv   /   data/h3-steps.csv   /   data/sensors.csv   /   One completed render per state*

---

## 09  Sustained low clocks in the first run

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

---

## 10  Boot log and in-OS readbacks

Selected result fields only. The full redacted selection and hardware inventory are in logs/device-and-boot.md. Ellipses indicate omissions.

### Boot S3 · loader.log

~~~text
POST-BOOT: FEAT_PLM=0xffffffff SS0=0x0 SS1=0x0
TX: execution verified
POST-FLR: verified (selectors survive AON)
POST-GOP: unlock intact after the console rebuild [...]
HANDOFF-OUT: ss0=0x88888888 ss1=0x8 readout1=0x00000000 [...]
CHAIN-BOUNDARY: StartImage enter - control passes to the OS loader [...]
~~~

T34 preceded Z36 and F36b in this boot. These lines establish handoff evidence only. For F36b, pre/post queries establish 36 SMs. No separate contemporaneous ssdiag dump is claimed.

### Original F boot and S2 · two matching ssdiag pairs

~~~text
GR_UNIT_TPC sum=17 (readable 3/3 GPCs)  STATUS_OPT_TPC_GPC active=17/18 (MATCH)
[PASS] TPC scan: active=17/18 TPC = 34/36 SM (AD106; 3 GPC x 6 TPC x 2 SM)
VERDICT [ada]: UNLOCKED (override values live)

GR_UNIT_TPC sum=18 (readable 3/3 GPCs)  STATUS_OPT_TPC_GPC active=18/18 (MATCH)
[PASS] TPC scan: active=18/18 TPC = 36/36 SM (AD106; 3 GPC x 6 TPC x 2 SM)
VERDICT [ada]: UNLOCKED (override values live)
~~~

The original pair was captured between the 34 SM and 36 SM benchmarks. The S2 pair preceded F36a. Both pairs show the same Tensor verdict at different active TPC counts.

**Monitor revisions and interrupted attempts**

The monitor checked the manual 100% fan target, not a fixed RPM. The stop threshold was 88°C. R30 stopped after seven thermal flags spanning 3.094 s. Peak was 56.77°C, with no increase in thermal counters. An nvlddmkm 153 event occurred in the same second. Causality is unknown. R31 did not submit.

Starting at R17 the reader handled transient file contention. H3 added 100 ms checks during alerts from R32 onward, retaining the three-second rule. In R32, 306 of 929 extra checks found the flag clear.

Only attributable excerpts are included. Sensor times are relative. Serial numbers, hardware instance strings, usernames, drive paths and job UUIDs are omitted.

*logs/device-and-boot.md   /   data/runs.csv   /   data/thermal-rechecks.csv   /   data/exceptions.csv*

---

## 11  Evidence supplied and open items

In the order of the maintainer’s comment on #433. The evidence package includes an offline verifier and the standard MIT license.

**1   Test order · Partial**

The new 03 reversed order across boots. FP8 still fell. No randomization or single-boot 34 → 36 → 34 sequence.

**2   Matched algorithm at 34 SMs · Supplied**

T34 used one candidate and two input sets, four pairs each. Mean −0.10%, 3 wins. F36a gained 6.37%, 8 wins.

**3   Telemetry and zero offsets · Telemetry**

Clock and power per block are included. Z36 has eight new blocks. Z34 has only four historical blocks.

**4   Readbacks · Supplied**

Redacted S3 boot excerpts and matched 34/36 SM readbacks for the original F boot and S2 are included.

**5   L3, endurance and H3 · Partial**

Five ten-minute runs and five H3 completions. Only the first L3 candidate was tested. Long-term stability remains open.

### GPU Keybench and verification

![GPU Keybench](assets/keybench-en.png)

GPU Keybench is an independent Windows utility with a bilingual interface and local MCP. The image shows the original X2 dashboard. Separate local scripts collected these multi-block and H3 results.

Run the command below in data with Python 3.9+. It checks the exported CSVs without accessing a GPU.

~~~text
python -I -B -S verify.py
~~~

[GPU Keybench](https://github.com/tushenCQC/gpu-keybench) · [Issue #433](https://github.com/physicsdolphin/nv-uefi-unlocker/issues/433) · [Review](https://github.com/physicsdolphin/nv-uefi-unlocker/issues/433#issuecomment-8211404891) · [Original data](https://github.com/tushenCQC/gpu-keybench/blob/50e8ed27c0acc2df5c763fc63207079e4eaebf1e/blocks.csv) · [Upstream archive](https://github.com/physicsdolphin/nv-uefi-unlocker/tree/main/docs/evidence/issue433-4060ti-2803-sm-power-1230)

Keep LICENSE with redistributed copies. The package excludes raw video, full machine logs and account credentials.

The historical blocks.csv is reissued as data/legacy-blocks.csv with identical bytes. Use SHA256SUMS.txt for integrity checks. The report and tables can be redistributed with the MIT notice.

*GPU Keybench   /   issue #433   /   Reuse terms in LICENSE   /   Data dictionary in data/README.md*

---

## 12  GPU Keybench · three runs per group

Twelve short runs measure desktop variability separately from the eight-block tests. Of 13 valid captures, one was excluded post hoc from G3, the only group with four captures.

### Mean TFLOPS in acquisition order

| Metric | G1 full | G2 USB out | G3 Tensor | G4 full | G3 → G4 |
| :--- | ---: | ---: | ---: | ---: | ---: |
| FP16 | 84.708 | 47.017 | 78.307 | 81.507 | +4.09% |
| BF16 | 82.425 | 47.660 | 79.000 | 83.257 | +5.39% |
| Default FP8 | 135.930 | 91.642 | 141.847 | 135.290 | -4.62% |
| FP8 Lt | 147.788 | 93.152 | 146.158 | 151.602 | +3.72% |
| TF32 | 38.833 | 22.373 | 38.323 | 40.143 | +4.75% |
| FP32 | 13.593 | 12.345 | 12.325 | 13.743 | +11.51% |

SM counts in sequence were 36, 34, 34 and 36. Only G3 and G4 shared the final boot. Across the two full groups, G4 vs G1 changed by −3.78% in FP16, −0.47% in default FP8 and +2.58% in explicit FP8.

### Selection rule · compare two passes within each run

For each metric, divide the absolute pass difference by the mean of the two passes. Average the six percentages equally. Q07–Q10 scored 2.020%, 1.745%, 3.947% and 1.652%. Q09 ranked highest. Its TF32 passes were 39.17 and 35.01, an 11.22% gap. Q09 passed correctness checks and is retained separately.

| G3 → G4 | FP16 | BF16 | FP8 | FP8 Lt | TF32 | FP32 |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: |
| Main 3 vs 3 | +4.09% | +5.39% | -4.62% | +3.72% | +4.75% | +11.51% |
| All 4 vs 3 | +3.95% | +5.59% | -4.76% | +3.78% | +5.60% | +11.55% |

**All six directions are unchanged with Q09 included**

Default FP8 ranged from 140.965 to 142.690 across all four G3 runs and from 134.750 to 137.540 across the six full runs. Including Q09 gives −4.76% on default FP8 and +3.78% on the explicit path.

All runs used 175 W and driver 621.47. Labels use boot and operator records. The short tests report uncertain Tensor status and omit per-run curve hashes. They cannot isolate the 256 cores or establish a single-boot ABA.

[短测数据与复核说明 / Desktop evidence](short-tests/README.md)

*short-tests/quick-12.csv   /   quick-excluded.csv   /   quick-summary.csv   /   verify-quick.py*
