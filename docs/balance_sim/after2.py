import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sim import run
def mk(hg,ag,gg=1.12, **kw):
    C=dict(hpf=lambda s:hg**(s-1), atkf=lambda s:ag**(s-1), goldg=gg, wcost=50, wgrowth=1.13,
       lvl_eff=lambda l:1+0.05*(l-1), lv_cap=lambda st:50+10*st, lv_potions=lambda l:2+l//4, lv_gold=lambda l:200*1.08**l,
       star_eff=0.2, star_cost=[10,20,40,60,80], bt_max=20, bt_req=lambda b:10*b, bt_cost=lambda b:3*b, bt_eff=lambda b:1+0.15*b,
       wcap=lambda b:100+10*b, growth=True, active_hours=2, offline_kpm=10)
    C.update(kw); return C
if __name__ == "__main__":
    for hg,ag in [(1.10,1.06),(1.09,1.06),(1.09,1.05)]:
        log=run(mk(hg,ag),180)
        print(hg,ag,' '.join(f"d{d}:{log[d-1][1]}" for d in [1,3,7,14,21,30,45,60,90,120,150,180]))
        for d in [30,90,180]:
            r=log[d-1]; print('   d',d,'wl',r[2],'lv',list(r[3].values()),'star',list(r[4].values()),'bt',r[5],'pulls',r[7])
