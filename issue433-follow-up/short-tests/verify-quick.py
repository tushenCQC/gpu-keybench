"""Reproduce the desktop supplement using local CSVs only. Python 3.9+."""
from pathlib import Path
from decimal import Decimal as D, ROUND_HALF_UP
import csv
from statistics import mean

ROOT=Path(__file__).resolve().parent
METRICS=['FP16','BF16','FP8','TF32','FP32','FP8_Lt']
GROUPS=['G1','G2','G3','G4']
def check(ok,why):
    if not ok:raise ValueError(why)
def load(name):
    with (ROOT/name).open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f))
def show(v,places=3):return format(v.quantize(D(1).scaleb(-places),rounding=ROUND_HALF_UP),'f')
def pairs(row):
    p=[(D(row[k+'_1']), D(row[k+'_2'])) for k in METRICS]
    check(all(a.is_finite() and b.is_finite() and a>0 and b>0 for a,b in p),'invalid rate')
    return p
def gap(x):return mean([100*abs(a-b)/mean((a,b)) for a,b in pairs(x)])
def means(items):return [mean([mean(v) for v in t]) for t in zip(*(pairs(row) for row in items))]
def changes(a,b):return [100*(y/x-1) for x,y in zip(a,b)]
def main():
    keep=load('quick-12.csv');drop=load('quick-excluded.csv');allrows=sorted(keep+drop,key=lambda r:r['id'])
    check(len(keep)==12 and len(drop)==1 and [r['id'] for r in allrows]==['Q%02d'%i for i in range(1,14)],'cohort')
    for i,row in enumerate(allrows):
        ix=0 if i<3 else 1 if i<6 else 2 if i<10 else 3
        check(row['group']==GROUPS[ix] and row['boot']==('U1','U2','U3','U3')[ix],'order')
        check(int(row['sm'])==(36 if ix in (0,3) else 34) and D(row['cap_W'])==175 and row['lt_exact']=='2/2','controls')
        check(row['gap_pct']==show(gap(row),6),'gap')
    eligible=[r for r in allrows if r['group']=='G3']
    check(len(eligible)==4 and max(eligible,key=gap)==drop[0],'only the largest G3 within-run gap may be excluded')
    calc={}
    for g in GROUPS:
        rows=[r for r in keep if r['group']==g]
        check(len(rows)==3,'group size')
        calc[g]=means(rows)
        print(g,*[show(q) for q in calc[g]])
    extra=means(eligible)
    comparisons={'G3_to_G4':changes(calc['G3'],calc['G4']),'G3all_to_G4':changes(extra,calc['G4']),
                 'G1_to_G4':changes(calc['G1'],calc['G4'])}
    expected={**calc,'G3all':extra,**comparisons}
    summary=load('quick-summary.csv')
    check([r['row'] for r in summary]==list(expected),'summary row mismatch')
    for row in summary:
        check([row[n] for n in METRICS]==[show(t,6) for t in expected[row['row']]],'summary values')
    print('Excluded only from balanced comparison:',drop[0]['id'],show(gap(drop[0]),3),'%')
    print('G3 to G4, percent:',*[show(v,2) for v in comparisons['G3_to_G4']])
    print('G3 including all four to G4, percent:',*[show(v,2) for v in comparisons['G3all_to_G4']])
    print('PASS: 12 selected, 1 valid sensitivity observation. No GPU access.')
if __name__=='__main__':main()
