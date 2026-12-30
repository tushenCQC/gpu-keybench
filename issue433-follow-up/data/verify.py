"""Verify the sanitized Issue 433 tables. Python 3.9+, standard library only."""
import csv
import hashlib
import math
import statistics as st
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parent
COUNTERS = 'sw_thermal_us hw_thermal_us power_brake_us powercap_us'.split()


def require(condition, msg):
    if not condition:
        raise ValueError(msg)


def table(name, count):
    with (ROOT / (name + '.csv')).open(encoding='utf-8-sig', newline='') as f:
        rows = list(csv.DictReader(f))
    require(len(rows) == count, name + ' row count')
    return rows


def mean(rows, k):
    return st.mean(float(row[k]) for row in rows)


def check(reported, derived, name, tol=1e-7):
    require(math.isclose(float(reported), derived, abs_tol=tol, rel_tol=1e-10),
            f'{name} mismatch: {reported} vs {derived}')


def block_median(row):
    vals = [float(row[f'group_{i}']) for i in range(1, 7) if row[f'group_{i}']]
    check(row['median_TFLOPS'], st.median(vals), 'block median')
    return float(row['median_TFLOPS'])


def delta(new, old):
    return 100 * (new / old - 1)


def check_legacy():
    digest = hashlib.sha256((ROOT / 'legacy-blocks.csv').read_bytes()).hexdigest()
    require(digest == '002972f61f83c5715aed269dda1ffacf7c5385b159cc9660750df9a976ff3073', 'legacy SHA-256')
    old = defaultdict(list)
    for x in table('legacy-blocks', 146):
        old[x['series'], x['method'], x['precision']].append(block_median(x))
    for series in ['F', 'Z']:
        for kind in ['FP16', 'FP8']:
            a, b = [st.mean(old[series, sm, kind]) for sm in ('34SM', '36SM')]
            print(f'Legacy {series} {kind}: {a:.3f} -> {b:.3f}  {delta(b, a):+.2f}%')
    for series in ['L1', 'L2', 'L3']:
        kind = 'FP8-FP16' if series == 'L3' else 'FP8-FP32'
        a, b = [old[series, method, kind] for method in ('torch', 'tuned')]
        print(f'Legacy {series}: {delta(st.mean(b), st.mean(a)):+.2f}%, {sum(y>x for x,y in zip(a,b))}/8')


def verify():
    check_legacy()
    runs = {r['run']: r for r in table('runs', 39)}
    require(list(runs) == [f'R{i:02}' for i in range(1, 40)], 'run IDs')
    require(Counter(r['status'] for r in runs.values()) ==
            {'passed': 31, 'incomplete': 5, 'checked': 3}, 'attempts')
    failures = table('exceptions', 5)
    require({r['run'] for r in failures if r['accepted_for_averages'] == 'no'} ==
            {k for k, r in runs.items() if r['status'] == 'incomplete'}, 'exception set')

    def group(name, count):
        result = defaultdict(list)
        for row in table(name, count):
            reg = runs[row['run']]
            require(reg['status'] == 'passed' and row['state'] == reg['state']
                    and row['test'] == reg['test'], name + ' eligibility')
            result[row['run']].append(row)
        return result

    blocks, raw = group('blocks', 288), group('group-samples', 1728)
    short = group('summary', 36)
    require(set(blocks) == set(raw) == set(short) ==
            {k for k, r in runs.items() if r['status']=='passed' and r['test'] in ('02','03','04')},
            'short run set')
    for run, rows in blocks.items():
        reg = runs[run]
        test = reg['test']
        metrics = defaultdict(list)
        require(len(rows) == (40 if test == '04' else 16), 'complete short run')
        samples = defaultdict(list)
        for q in raw[run]:
            samples[q['block'], q['order']].append(q)
        for row in rows:
            scores = samples[row['block'], row['order']]
            metric = row['method'] if test == '02' else row['precision']
            metrics[metric].append(row)
            block_median(row)
            require(row['equals_reference'] == 'True' and row['sm']==reg['sm'] and
                    row['profile']==reg['profile'] and len(scores)==6, 'block metadata')
            for i, tx in enumerate(scores, 1):
                require(tx['metric']==metric and int(tx['group'])==i, 'group identity')
                check(row[f'group_{i}'], float(tx['TFLOPS']), 'group throughput')
            for out, col in [('mean_W','watts'), ('mean_MHz','mhz'), ('mean_mem_MHz','mem'),
                             ('mean_C','temp'), ('mean_mV','mv')]:
                check(row[out], mean(scores, col), out)
            check(row['peak_C'], max(float(q['temp']) for q in scores), 'peak')
        require(set(metrics)=={q['metric'] for q in short[run]}, 'short metrics')
        for out in short[run]:
            xs = metrics[out['metric']]
            require([int(r['block']) for r in xs]==list(range(1,9)), 'eight blocks')
            vals = [float(x['median_TFLOPS']) for x in xs]
            for k, fn in [('mean',st.mean), ('min',min), ('max',max), ('sd',st.stdev)]:
                check(out[k+'_TFLOPS'], fn(vals), k)
            for col in ['mean_MHz','mean_mem_MHz','mean_W']:
                check(out[col], mean(xs,col), col)
            if out['metric']=='tuned':
                a = metrics['torch']
                require(all(x['input_sample_sha256']==y['input_sample_sha256'] and
                            x['seed']==y['seed'] and x['order']!=y['order']
                            for x,y in zip(xs,a)), 'pair mismatch')
                check(out['gain_pct'],delta(st.mean(vals),mean(a,'median_TFLOPS')),'LT gain')
                check(out['wins'],sum(y>float(x['median_TFLOPS']) for x,y in zip(a,vals)),'wins')
            print(f"{test} {reg['state']:5} {out['metric']:5}  {st.mean(vals):7.3f} TFLOPS")
    integrity = group('integrity',27)
    for run, data in integrity.items():
        require(all(int(x['mismatches'])==0 for x in data), 'integrity check')
        if runs[run]['test']=='05':
            require(len(data)==4 and all(int(x['blocks'])==2304 and
                    int(x['sm_count'])==int(runs[run]['sm']) and x['invalid_lanes']=='0'
                    and x['unstable_blocks']=='0' for x in data), 'SM coverage')
        else:
            require(len(data)==5 and all(int(x['checked_bytes'])==9*2**30 for x in data), 'VRAM')
    batches, steps = group('mixed-batches',11608), group('h3-steps',100)
    sensors, extra = group('sensors',11960), group('thermal-rechecks',1831)
    require(set(sensors)==set(batches)|set(steps) and len(sensors)==10,'long runs')
    for run, data in extra.items():
        check(runs[run]['extra_reviews'],len(data),'rechecks')
        check(runs[run]['breaks'],sum(not (int(x['event_mask']) & 32) for x in data),'cleared flags')
    for name in ['mixed','h3']:
        for run, summary in group(name,5).items():
            out = summary[0]
            data = sensors[run]
            active = [x for x in data if x['stage'] not in ('setup','teardown')]
            check(runs[run]['guard_samples'],len(data),'sensor count')
            check(runs[run]['sw_bit_samples'],sum(bool(int(x['event_mask']) & 32) for x in data),'flags')
            require(all(float(x['target_pct'])==100 and float(x['enforced_w'])==175 and
                    float(x['requested_w'])==175 for x in data),'setpoints')
            check(out['samples'],len(active),'window size')
            for k in COUNTERS:
                check(out[k],int(active[-1][k])-int(active[0][k]),k)
            for k in ('sm_mhz','mem_mhz','gpu_pct','board_w'):
                col = 'mean_W' if k=='board_w' else 'mean_'+k
                check(out[col],mean(active,k),k)
            check(out['below_1600_samples'], sum(float(x['sm_mhz'])<1600 for x in active), 'low frequency')
            check(out['peak_C'],max(float(x['temp_c']) for x in active), 'peak temperature')
            if name=='mixed':
                lines = batches[run]
                check(out['batches'],len(lines),'checks')
                check(out['operations'],sum(int(x['n']) for x in lines),'operations')
                check(out['work_s'],sum(float(x['batch_wall_ms']) for x in lines)/1000,'batch time')
                require(float(out['elapsed_s'])>=600 and float(out['work_s'])>300 and
                        all(x['ok']=='1' for x in lines),'mixed acceptance')
                print(f"07 {out['state']:5} {out['operations']} operations, {out['batches']} checks")
            else:
                check(out['execution_s'],sum(float(out[k]) for k in
                      ('to_sampler_s','sampler_s','decode_s','save_s')),'stage sum',.000004)
                require([int(x['step']) for x in steps[run]]==list(range(1,21))
                        and out['frames']=='124' and out['cached_nodes']=='0','H3 technical record')
                sample=[x for x in active if x['stage']=='sample']
                check(out['sample_samples'],len(sample),'sampler window')
                for k in ('sm_mhz','mem_mhz','gpu_pct','board_w'):
                    col='sample_mean_W' if k=='board_w' else 'sample_mean_'+k
                    check(out[col],mean(sample,k),'H3 '+k)
                print(f"08 {out['state']:5} {out['execution_s']} s, sampler {mean(sample,'sm_mhz'):.0f} MHz")
    print('PASS. Internal checks only. No device access or rendering.')


if __name__ == '__main__':
    verify()
