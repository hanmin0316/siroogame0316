import math, random, sys, json
random.seed(1)
HEROES = {  # hp, atk, interval
 'knight':(160,12,1.0),'archer':(90,10,0.8),'mage':(80,20,1.6),'priest':(100,9,1.3)}
GEAR = { # per hero list of (atk%,hp%) per level
 'knight':[(4,1),(1,4),(0,4),(0,5),(2,2),(0,3),(2,2)],
 'mage':[(5,0),(3,1),(1,3),(3,1),(3,0),(1,2)],
 'priest':[(4,1),(3,1),(0,4),(2,2),(0,4),(1,2)],
 'archer':[(5,0),(3,1),(1,3),(2,2),(3,0),(2,1),(2,2)]}
SKILL = {'knight':[('a',6),('h',8)],'mage':[('a',8),('h',6)],'priest':[('a',8),('h',6)],'archer':[('a',7),('a',5)]}

def gacha_bonus(pulls):
    # crude expected gacha owned+equip attack/hp % per hero from equipment pulls (pulls split per banner)
    # approximated table from rules: grades by level; owned% 1,2,4,8,20 ; equip 5,10,20,40,100 over ~7 slots
    levels=[0,10,30,60,100,160,250,380,550,800]
    rates=[[80,18,2,0,0],[77,20,3,0,0],[74,22,4,0,0],[71,24,5,0,0],[67.5,26,6,.5,0],[64,28,7.3,.7,0],[60.45,30,8.5,1,.05],[56.9,32,9.7,1.3,.1],[53.35,34,10.9,1.6,.15],[49.8,36,12,2,.2]]
    return levels, rates

class P: pass

def run(cfg, days=120, verbose=False):
    st = P()
    st.gold=0; st.stage=1; st.wl=0; st.fail=0
    st.mat={'exp_potion':0,'enhance_stone':0,'star_shard':0,'breakthrough_ore':0,'skill_book':0}
    st.gear={h:[0]*len(GEAR[h]) for h in HEROES}
    st.skill={h:[0,0] for h in HEROES}
    st.hlv={h:1 for h in HEROES}; st.star={h:0 for h in HEROES}; st.bt=0
    st.dia=0; st.pulls=0
    st.gacha_atk={h:0.0 for h in HEROES}; st.gacha_hp={h:0.0 for h in HEROES}
    owned={}  # item -> stars
    grade_owned=[1,2,4,8,20]; grade_eq=[5,10,20,40,100]
    def gacha_pull(n):
        levels, rates = gacha_bonus(0)
        for _ in range(n):
            st.pulls+=1
            lv=max(i for i,v in enumerate(levels) if st.pulls/2>=v)
            r=random.random()*100; g=0; acc=0
            for gi,p in enumerate(rates[lv]):
                acc+=p
                if r<acc: g=gi;break
            h=random.choice(list(HEROES)); it=(h,g,random.randrange(5 if g<4 else 3))
            owned[it]=owned.get(it,0)+1
        for h in HEROES:
            items=[(k,v) for k,v in owned.items() if k[0]==h]
            own=sum(grade_owned[k[1]]*(1+0.5*(v-1)) for k,v in items)
            best=sorted([grade_eq[k[1]]*(1+0.5*(v-1)) for k,v in items],reverse=True)[:7]
            st.gacha_atk[h]=(own+sum(best))*0.75  # split between atk & hp roughly + skill banner
            st.gacha_hp[h]=(own+sum(best))*0.6
    C=cfg
    def hp_scale(s): return C['hpf'](s)
    def atk_scale(s): return C['atkf'](s)
    def gold_scale(s): return C['goldg']**(s-1)
    def hero_mult(h):
        lvm = C['lvl_eff'](st.hlv[h]); sm = 1+C['star_eff']*st.star[h]
        return lvm*sm
    def stats():
        out={}
        wa=1+st.wl*0.10; wh=1+st.wl*0.05
        btm=C['bt_eff'](st.bt)
        for h,(hp,atk,iv) in HEROES.items():
            ga=sum(st.gear[h][i]*GEAR[h][i][0] for i in range(len(GEAR[h])))
            gh=sum(st.gear[h][i]*GEAR[h][i][1] for i in range(len(GEAR[h])))
            for (k,p),l in zip(SKILL[h],st.skill[h]):
                if k=='a': ga+=l*p
                else: gh+=l*p
            m=hero_mult(h)
            A=atk*wa*btm*(1+ga/100)*(1+st.gacha_atk[h]/100)*m
            H=hp*wh*btm*(1+gh/100)*(1+st.gacha_hp[h]/100)*m
            out[h]=(A,H,iv)
        return out
    def can_clear(s, S=None):
        S=S or stats()
        D=sum(A/iv*1.15 for h,(A,H,iv) in S.items() if h!='priest') + S['priest'][0]/S['priest'][2]*0.3
        heal=S['priest'][0]/S['priest'][2]*0.8
        HP=sum(H for A,H,iv in S.values())
        hs=hp_scale(s); as_=atk_scale(s)
        dmg=0; t=0
        for w in range(3):
            h=51*hs; d=5.2/1.15*as_
            tt=3*h/D; dmg+=d*h/D*6; t+=tt
        bh=60*8*hs; bd=14/1.5*as_
        dmg+=bd*bh/D; t+=bh/D
        return dmg - heal*t*0.6 < HP
    def best_stage():
        S=stats(); s=st.stage
        while can_clear(s+1,S): s+=1
        while s>1 and not can_clear(s,S): s-=1
        return s
    def weapon_exp_cost():
        L=st.wl; base=C['wcost']*C['wgrowth']**L
        p=max(0.3,1-0.02*L); f=st.fail
        # expected attempts with pity from current fail streak
        e=0; prob_reach=1
        k=f
        while True:
            pr=min(1,p+0.05*k)
            e+=prob_reach
            if pr>=1: break
            prob_reach*=(1-pr); k+=1
        return base*e
    def power():
        S=stats()
        D=sum(A/iv for h,(A,H,iv) in S.items())
        HP=sum(H for A,H,iv in S.values())
        return D*HP
    log=[]
    gold_income_day=0
    for day in range(days):
        dow=day%7  # 0=Mon
        tierMax=min(10,(st.stage-1)//10+1)
        rew=lambda base,g: math.floor(base*g**(tierMax-1))*3
        if dow==0: st.mat['exp_potion']+=rew(10,1.3)
        if dow==1: st.mat['enhance_stone']+=rew(5,1.3)
        if dow==2: st.mat['star_shard']+=rew(3,1.3)
        if dow==3: st.mat['breakthrough_ore']+=rew(2,1.3)
        if dow==4: st.mat['skill_book']+=rew(2,1.3)
        if dow==5: st.dia+=min(C.get('weekend_cap',1500), 3*math.floor(C.get('weekend_base',200)*1.15**(tierMax-1)))
        st.dia+=C.get('quest_dia_day',0)
        if dow==6:
            st.gold+=3*math.floor(1500*1.1**(tierMax-1))*gold_scale(st.stage)
            # raid: 2 entries tier ~ min(10, 2+stage/15), ore + diamonds
            rt=min(10,2+st.stage//15); st.mat['breakthrough_ore']+=2*rt*2; st.dia+=2*rt*10+60; 
        # gacha with diamonds (summon 10 for 450)
        while st.dia>=450: st.dia-=450; gacha_pull(10)
        # shop gold buys (prices scale with gold growth)
        gsc=gold_scale(st.stage)
        for (mid,amt,price,cnt) in [('enhance_stone',5,2000,5),('exp_potion',10,1500,5),('skill_book',1,5000,3)]:
            for _ in range(cnt):
                if price*gsc < 0.03*max(gold_income_day,1): st.gold-=price*gsc; st.mat[mid]+=amt
        # day play: hours
        dayg=0
        for hour in range(C['active_hours']+1):
            if hour<C['active_hours']:
                g=(6*12*60)*gold_scale(st.stage)*(1+ (10*6/ (9*6)) *0.0) *1.3  # active: 12 kills/min + boss share
            else:
                g=6*C['offline_kpm']*60*8*gold_scale(st.stage)
            st.gold+=g; dayg+=g
            spend(st,C,stats,weapon_exp_cost,power)
            st.stage=best_stage()
        gold_income_day=dayg
        log.append((day+1,st.stage,st.wl,dict(st.hlv),dict(st.star),st.bt,sum(st.gear['knight']),st.pulls))
    return log

def spend(st,C,stats,wcost,power):
    pass
    # material-only upgrades first
    if C.get('growth'):
        changed=True
        while changed:
            changed=False
            for h in st.hlv:
                cap=C['lv_cap'](st.star[h])
                if st.hlv[h]<cap:
                    need=C['lv_potions'](st.hlv[h]); gneed=C['lv_gold'](st.hlv[h])
                    if st.mat['exp_potion']>=need and st.gold>=gneed:
                        st.mat['exp_potion']-=need; st.gold-=gneed; st.hlv[h]+=1; changed=True
            for h in st.star:
                if st.star[h]<5:
                    need=C['star_cost'][st.star[h]]
                    if st.mat['star_shard']>=need: st.mat['star_shard']-=need; st.star[h]+=1; changed=True
            if st.bt<C['bt_max'] and st.wl>=C['bt_req'](st.bt+1) and st.mat['breakthrough_ore']>=C['bt_cost'](st.bt+1):
                st.mat['breakthrough_ore']-=C['bt_cost'](st.bt+1); st.bt+=1; changed=True
    # skills (books + gold)
    for h in st.skill:
        for i in range(2):
            l=st.skill[h][i]
            while l<10 and st.mat['skill_book']>=1+l and st.gold>=1000*1.5**l:
                st.mat['skill_book']-=1+l; st.gold-=1000*1.5**l; l+=1
            st.skill[h][i]=l
    # greedy gold: weapon vs gear
    for _ in range(2000):
        p0=power(); opts=[]
        if st.wl<C.get('wcap',lambda b:100)(st.bt):
            c=wcost(); st.wl+=1; opts.append((math.log(power()/p0)/c,'w',c)); st.wl-=1
        for h in st.gear:
            for i,l in enumerate(st.gear[h]):
                if l>=50: continue
                c=200*1.15**l; m=1+l//5
                if st.mat['enhance_stone']<m: continue
                st.gear[h][i]+=1; opts.append((math.log(power()/p0)/c,('g',h,i,m),c)); st.gear[h][i]-=1
        if not opts: break
        opts.sort(key=lambda x:-x[0]); v,k,c=opts[0]
        if st.gold<c: break
        st.gold-=c
        if k=='w': st.wl+=1; st.fail=0  # expected-cost model
        else:
            _,h,i,m=k; st.gear[h][i]+=1; st.mat['enhance_stone']-=m
