# RTX 4060 Ti 16 GB benchmark report

Tensor acceleration made the largest difference on this card. With two more SMs, FP16 improved while default FP8 did not.

## 01   /   Findings

### Net change from stock   /   165 W → 175 W

| Test | Net change |
| --- | ---: |
| FP16 | +68.97% |
| BF16 | +80.32% |
| FP8 · Lt | +60.37% |
| TF32 | +68.84% |
| FP32 | +12.96% |

The table compares stock run S with user retest R. Only FP8 had an explicitly selected cuBLASLt (Lt) algorithm. Other tests used the default PyTorch path, which may also call cuBLASLt. The net change includes differences in power limit, SM count, clocks and algorithm.

### What the separate tests show

At 165 W, the Tensor-only stage lifted FP16, BF16 and FP8 by 54.14% to 65.35% over stock. The FP32 control rose 2.28%.

At 175 W on the same tuned curve, moving from 34 to 36 SMs raised FP16 by 3.04% and lowered default FP8 by 5.29%. In two separate FP8 tests with FP32 output, explicitly selecting a cuBLASLt algorithm improved throughput by 7.79% and 7.85% over the default PyTorch path.

> These figures measure matrix multiplication throughput. H3 rendering time, desktop responsiveness, game frame rates and long-term stability were not tested.

### Test environment

One NVIDIA GeForce RTX 4060 Ti 16 GB, Windows 11, driver 621.47. Historical boot utility v2.3.0-rc6. PyTorch 2.14.1+cu130 and CUDA 13.0.

The system recorded 34 and 36 streaming multiprocessors (SMs), corresponding to 4,352 and 4,608 CUDA cores. The extra 256 cores represent a 5.88% increase. User retest R used 36 SMs at 175 W.

## 02   /   Stock, Tensor-only and 36 SMs

Higher TFLOPS means more throughput. Each percentage uses its own baseline. Stage gains do not add up to the net change.

### 165 W   /   Three historical stages

| Test | Stock S | Tensor T | T vs S | 36 SM C | C vs T | C vs S |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| FP16 | 48.130 | 78.005 | +62.07% | 77.475 | -0.68% | +60.97% |
| BF16 | 48.200 | 79.700 | +65.35% | 80.625 | +1.16% | +67.27% |
| FP8 | 91.640 | 141.250 | +54.14% | 137.435 | -2.70% | +49.97% |
| TF32 | 22.900 | 37.940 | +65.68% | 38.230 | +0.76% | +66.94% |
| FP32 | 12.270 | 12.550 | +2.28% | 13.360 | +6.45% | +8.88% |

S and T retain the historical stage labels. Their files lack separate SM readings. C recorded 36 SMs before and after the test. TF32 and FP32 use N = 4096. All other rows use N = 8192.

### 175 W   /   Historical 34 SM run vs user retest R

| Test | 34 SM B34 | B34 vs S | 36 SM R | R vs B34 | Net R vs S |
| --- | ---: | ---: | ---: | ---: | ---: |
| FP16 | 79.775 | +65.75% | 81.325 | +1.94% | +68.97% |
| BF16 | 81.990 | +70.10% | 86.915 | +6.01% | +80.32% |
| FP8 | 146.635 | +60.01% | 135.665 | -7.48% | +48.04% |
| FP8-Lt | 146.635 | +60.01% | 146.965 | +0.23% | +60.37% |
| TF32 | 37.310 | +62.93% | 38.665 | +3.63% | +68.84% |
| FP32 | 12.615 | +2.81% | 13.860 | +9.87% | +12.96% |

> Both FP8 rows use the same default B34 score. R measured 135.665 by default and 146.965 with Lt. The panel’s +0.23% mixes the SM and algorithm changes. Within R, switching algorithms yielded +8.33%.

Each score averages two pass medians. The tables show three decimals. The historical panel rounds to two, so the last digit may differ.

## 03   /   Power, SM count and dynamic clocks

The same power limit still allows clocks to vary. The sensor readings below show how closely the runs matched under load.

### Throughput and sensor readings by condition

| Series | n | TFLOPS | W | MHz | Avg °C | Max °C |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| P   165W   FP16 | 4 | 75.391 | 164.45 | 2284 | 61.2 | 64 |
| P   175W   FP16 | 4 | 78.961 | 174.69 | 2311 | 62.9 | 65 |
| P   165W   FP8 | 4 | 132.801 | 164.26 | 2092 | 59.9 | 63 |
| P   175W   FP8 | 4 | 134.744 | 174.87 | 2211 | 61.2 | 64 |
| Z   34SM   FP16 | 4 | 74.160 | 174.67 | 2359 | 65.2 | 67 |
| Z   36SM   FP16 | 4 | 79.157 | 174.64 | 2298 | 65.3 | 67 |
| Z   34SM   FP8 | 4 | 136.357 | 174.49 | 2331 | 64.7 | 66 |
| Z   36SM   FP8 | 4 | 136.067 | 174.70 | 2194 | 64.0 | 65 |
| F   34SM   FP16 | 8 | 77.549 | 174.49 | 2478 | 63.4 | 66 |
| F   36SM   FP16 | 8 | 79.908 | 174.68 | 2410 | 65.8 | 67 |
| F   34SM   FP8 | 8 | 141.503 | 174.60 | 2407 | 62.3 | 65 |
| F   36SM   FP8 | 8 | 134.011 | 174.56 | 2318 | 64.4 | 66 |

P alternates power limits at 36 SMs. At 175 W, Z used zero offsets and an 8751 MHz memory clock. F used the same tuned curve for both SM counts and an 8951 MHz memory clock. Each of n blocks has six readings. The table shows mean power, core clock and temperature, plus peak temperature.

### Differences by comparison

| Comparison | Direction | FP16 | FP8 |
| --- | ---: | ---: | ---: |
| P   Power | 165W → 175W | +4.73% | +1.46% |
| Z   SMs | 34SM → 36SM | +6.74% | -0.21% |
| F   SMs | 34SM → 36SM | +3.04% | -5.29% |
| 34 SM tuning | Z → F | +4.57% | +3.77% |
| 36 SM tuning | Z → F | +0.95% | -1.51% |

Z → F compares full profiles, including the memory clock change. In F, the mean core clock under FP8 load fell from 2407 MHz at 34 SMs to 2318 MHz at 36 SMs. The readings alone cannot explain the throughput drop.

## 04   /   FP8 with two implementations

Each of three experiments used eight paired rounds. Every pair compared default PyTorch with a fixed cuBLASLt algorithm on the same FP8 E4M3 inputs and output type.

### 36 SMs   /   175 W   /   8192 × 8192 matrices

| Series | Output | PyTorch | cuBLASLt | Change | Lt wins |
| --- | ---: | ---: | ---: | ---: | ---: |
| L1 | FP32 | 133.101 | 143.474 | +7.79% | 8/8 |
| L2 | FP32 | 132.823 | 143.250 | +7.85% | 8/8 |
| L3 | FP16 | 117.422 | 146.485 | +24.75% | 8/8 |

L1 used PyTorch’s default output allocation. L2 preallocated output for both methods and retained a gain near 8%. L3 used FP16 output and tested only the first candidate. The full search was incomplete, so its optimum is unknown.

### Throughput by round   /   TFLOPS

| Round | L1 Torch | L1 Lt | L2 Torch | L2 Lt | L3 Torch | L3 Lt |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 133.696 | 144.456 | 133.597 | 144.224 | 118.277 | 148.365 |
| 2 | 132.820 | 144.045 | 133.268 | 143.568 | 118.433 | 148.043 |
| 3 | 133.430 | 144.031 | 133.091 | 142.592 | 117.807 | 147.275 |
| 4 | 133.513 | 143.342 | 134.156 | 143.209 | 116.642 | 146.497 |
| 5 | 132.894 | 143.139 | 132.521 | 142.709 | 117.236 | 145.860 |
| 6 | 132.899 | 142.772 | 132.236 | 142.402 | 117.916 | 147.075 |
| 7 | 132.672 | 143.637 | 132.003 | 142.404 | 116.181 | 144.423 |
| 8 | 132.882 | 142.367 | 131.711 | 144.893 | 116.885 | 144.341 |

Two input seeds were used for four rounds each, alternating method order. Both output types used FP32 compute with fast accumulation off. Each result matched its PyTorch reference element for element. A 16 × 16 sample against CPU double precision had maximum normalized error below 0.000371.

> The 24.75% gain in L3 applies only to its FP16-output baseline. It cannot predict FP32-output gains or end-to-end application speed.

## 05   /   Short runs and other FP8 checks

Across three consecutive short runs, mean throughput rose from 134.287 to 148.750 TFLOPS. The user retest is shown separately.

### 36 SMs   /   175 W   /   FP8 input, FP32 output

| Run | PyTorch | cuBLASLt | Vs default |
| --- | ---: | ---: | ---: |
| Q1 | 133.050 | 149.355 | +12.25% |
| Q2 | 135.130 | 150.290 | +11.22% |
| Q3 | 134.680 | 146.605 | +8.85% |
| Q1–Q3 mean | 134.287 | 148.750 | +10.77% |
| R | 135.665 | 146.965 | +8.33% |
| X1 | 135.830 | 147.400 | +8.52% |
| X2 | 136.005 | 147.590 | +8.52% |

The mean uses Q1 through Q3 only and compares the two mean scores. R is the user retest. X1 and X2 are later checks. None of these three enters the mean. Two-pass short runs are more sensitive to test order, temperature and clocks than the eight alternating rounds in Section 04.

To reproduce R, average 135.85 and 135.48 for the default path, then 146.81 and 147.12 for Lt. The algorithm comparison uses 135.665 as its denominator. The net change from stock uses 91.640.

### 34 SMs   /   175 W   /   Output reuse and CUDA Graph

| Series O | Mean | Min | Max | Change |
| --- | ---: | ---: | ---: | ---: |
| Default PyTorch | 142.374 | 140.985 | 143.954 | Baseline |
| Preallocated output | 142.627 | 141.441 | 143.760 | +0.18% |
| CUDA Graph replay | 142.572 | 141.692 | 143.521 | +0.14% |

> Six rounds covered every ordering of the three methods. Both gains were below 0.2%, with overlapping ranges. The sample does not establish a consistent benefit.

## 06   /   Temporary undervolt and stress test

This separate 36 SM, 175 W trial ended with the prior settings restored. Its temporary curve differs from the tuned profile in Section 03.

### Series U   /   Four blocks per condition

| Series | n | TFLOPS | W | MHz | Avg °C | Max °C | mV |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| FP16   Original | 4 | 74.066 | 174.70 | 2266 | 62.3 | 65 | 883.5 |
| FP16   UV | 4 | 77.448 | 174.49 | 2254 | 62.2 | 65 | 867.9 |
| FP8   Original | 4 | 135.660 | 174.78 | 2218 | 62.2 | 65 | 869.6 |
| FP8   UV | 4 | 133.539 | 172.98 | 2262 | 62.0 | 65 | 869.6 |

Against the original curve, mean FP16 rose 4.57% and FP8 fell 1.56%. FP8 blocks on the temporary curve ranged from 119.945 to 140.561 TFLOPS. Quoting the fastest block alone would overstate performance.

### Alternating load   /   180.609 seconds

| Metric | Observed value |
| --- | ---: |
| FP16 / FP8 matrix products | 5,432 / 8,924 |
| Successful checks | 776 / 776 |
| Maximum normalized error | 0.00021651 |
| Mean sampled power | 172.41 W |
| Peak sampled temperature | 78 °C |

Batches alternated between 14 FP16 and 23 FP8 operations. The last matrix of each batch was checked, with additional CPU spot checks. One check was performed per batch, for 776 checks in total. Mean power is an arithmetic average of samples without time weighting.

> Two successful reboots were reported. A boot log, a runtime SM count and a throughput measurement answer different questions. Two boots and a three-minute stress test cannot establish long-term stability.

## 07   /   How to verify the results

All measurements come from historical records for one card. Match the run ID, matrix size, precision, output type and power limit before comparing scores.

### Calculation and checks

For square matrix multiplication, TFLOPS = 2 × N³ / elapsed seconds / 10¹². CUDA events provided timing. Each short pass used five warm-ups and 20 timed operations. Average the two pass medians. Change = (new mean / baseline mean − 1) × 100%.

Multi-round tests used N = 8192. Each block is the median of six group medians, or five in O. Each group timed 20 operations. Blocks receive equal weight. Normalized error is the largest absolute difference divided by the largest absolute reference value in the sample.

L1 to L3 used cuBLASLt 130000, algorithm ID 35, tile 20, splitK 1, reduction 0, swizzle 1, custom 0, stages 15 and a 64 MiB workspace limit. Zero-based candidate ranks were 2, 2 and 0.

### Companion data

[short-tests.csv](short-tests.csv)    166 rows with pass minima, medians and maxima. Missing SM readings are blank.

[blocks.csv](blocks.csv)    146 blocks with group scores and block-level sensor statistics.

[stress.csv](stress.csv)    776 checks using relative elapsed seconds.

### Reading the historical labels

The F script used a fixed “34 SM” text label. Both 36 SM files reported 36 SMs and 4,608 cores before and after measurement, with a runtime core check. Grouping follows those readings. F blocks 1 to 4 are the first run and 5 to 8 the repeat.

The short-run data also include FP16 and BF16 at N = 4096. Use their N = 8192 rows for the main tables. Instantaneous power readings do not measure mean load power.

### References and credits

- [physicsdolphin / nv-uefi-unlocker  ·  Hardware report template](https://github.com/physicsdolphin/nv-uefi-unlocker/blob/main/.github/ISSUE_TEMPLATE/02-hardware-report.yml)
- [Harry-Chen / unlocked-ada-gemm  ·  GEMM benchmark](https://github.com/Harry-Chen/unlocked-ada-gemm)

The projects above informed the reporting format and benchmark approach. Measurements are local. AI assisted with organization, recalculation, anonymization and translation. Raw logs, host identifiers and absolute timestamps are omitted.

## 08   /   Desktop reading at 34 SMs

The panel reported 4,352 CUDA cores, 34 SMs and a 175 W limit. The 36 SM column on the right came from a different run.

![Figure A   /   Offline rendering of B34 and historical B36. The original Chinese labels and values are preserved with timestamps removed. Power and temperature in the top row are snapshots at refresh.](assets/panel-base.png)

Figure A   /   Offline rendering of B34 and historical B36. The original Chinese labels and values are preserved with timestamps removed. Power and temperature in the top row are snapshots at refresh.

> The left table shows the 165 W history. The right table compares 175 W short runs. Default FP8 was 146.635 in B34 and 133.540 in B36. Clock variation can affect these scores. Use section 03 for the multi-round comparison.

## 09   /   Two FP8 scores in run Q3

This panel version kept default FP8 in the main table and showed cuBLASLt separately below it. Both numbers came from the same short run.

![Figure B   /   Original WPF panel rendered offline from Q3 with timestamps removed. The middle strip compares default and optimized implementations.](assets/panel-fp8.png)

Figure B   /   Original WPF panel rendered offline from Q3 with timestamps removed. The middle strip compares default and optimized implementations.

> Q3 rose from 134.680 to 146.605 TFLOPS, up 8.85%. The −8.15% above compares default Q3 with historical B34 and uses a different baseline.

## 10   /   User retest R and net gains

This version shows optimized FP8 in the main table. Green percentages use the 165 W stock baseline. Blue-column changes use the historical 175 W run at 34 SMs.

![Figure C   /   Offline rendering of R and B34 with timestamps removed. The lower rows are separate historical experiments. Their gains do not add together.](assets/panel-total.png)

Figure C   /   Offline rendering of R and B34 with timestamps removed. The lower rows are separate historical experiments. Their gains do not add together.

> FP8 net gain = 146.965 / 91.640 − 1, or +60.37%. Using the default PyTorch score in R gives +48.04%. Estimating real application gains requires timing the full workload.
