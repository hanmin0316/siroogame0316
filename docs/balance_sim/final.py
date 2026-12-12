import sys, json; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sim import run
from after2 import mk
before=dict(hpf=lambda s:1.15**(s-1), atkf=lambda s:1.10**(s-1), goldg=1.12, wcost=50, wgrowth=1.13,
       lvl_eff=lambda l:1, star_eff=0, bt_eff=lambda b:1, growth=False, active_hours=2, offline_kpm=10,
       weekend_cap=1500, weekend_base=200, quest_dia_day=1460/30)
after=mk(1.09,1.06, weekend_cap=250, weekend_base=50, quest_dia_day=1460/30)
out={}
for name,C in [('before',before),('after',after)]:
    log=run(C,120); st=[r[1] for r in log]
    longest=0;cur=0;where=0
    for i in range(1,len(st)):
        cur = cur+1 if st[i]==st[i-1] else 0
        if cur>longest: longest=cur; where=i+1
    print(name,'longest stall',longest,'ending day',where)
    for d in (1,3,7,14,30,60,90,120):
        r=log[d-1]; print('  day',d,'stage',r[1],'weapon',r[2],'lv',list(r[3].values()),'star',list(r[4].values()),'bt',r[5],'pulls',r[7])
    out[name]=st
