import sys
from PIL import Image, ImageDraw, ImageFont
H='/home/user/siroogame0316/Assets/Resources/Art/'
heroes=[Image.open(H+'Heroes/%s.png'%n).convert('RGBA') for n in ('knight','archer','mage','priest')]
mon=Image.open(H+'Monsters/shell_crab.png').convert('RGBA')
sys_floor=(40,40,50)
def mock(p, W=420, floor=(40,40,50)):
    global sys_floor; sys_floor=floor
    # world: bg 21.1 x 15.2 centered at 0; view x -5.8..5.8, y -7.6..7.6
    im=Image.open(p).convert('RGB').resize((1024,1024))
    im=im.crop((int(1024*(1-11.6/21.1)/2),0,int(1024*(1+11.6/21.1)/2),1024)).resize((W,int(W*15.2/11.6)))
    ppu=W/11.6
    import numpy as np
    floor=tuple(int(c) for c in sys_floor)
    a=np.zeros((im.height,),np.float32); rim=np.zeros((im.height,),np.float32)
    for py in range(im.height):
        y=7.6-py/ppu
        t=min(1,max(0,(1.15-y)/0.35))
        a[py]=0.88*t*t*(3-2*t)
        rim[py]=max(0,1-abs(y-0.95)/0.12)*0.35
    arr=np.asarray(im).astype(np.float32)
    yy=np.array([7.6-py/ppu for py in range(im.height)],np.float32)
    dark=np.clip(1-(1.0-yy)/9.0,0.6,1)[:,None,None]
    fl=np.array(floor,np.float32)[None,None,:]*dark
    arr=arr*(1-a[:,None,None])+fl*a[:,None,None]
    arr=arr+rim[:,None,None]*255*0.5
    im=Image.fromarray(arr.clip(0,255).astype(np.uint8))
    d=ImageDraw.Draw(im,'RGBA')
    def put(spr, x, y, hgt):
        cx=(x+5.8)*ppu; fy=(7.6-y)*ppu; sw=hgt*ppu*0.45
        d.ellipse([cx-sw/2, fy-sw*0.14, cx+sw/2, fy+sw*0.14], fill=(0,0,0,105))
        s=spr.resize((int(spr.width*hgt*ppu/spr.height), int(hgt*ppu)))
        px=int((x+5.8)*ppu - s.width/2); py=int((7.6-y)*ppu - s.height)
        im.paste(s,(px,py),s)
    for i,(x,y) in enumerate([(-2.0,0.0),(-3.4,-0.8),(-2.6,-1.8),(-1.6,-2.6)]):
        put(heroes[i], x, y-1.0, 2.2*0.9)
    for (x,y) in [(3.5,0.2),(3.9,-1.2),(3.4,-2.4)]:
        put(mon, x, y-0.6, 1.5*0.8)
    return im
if __name__=='__main__':
    ps=sys.argv[2:]; out=sys.argv[1]
    F=[(52,78,92),(170,196,214),(84,66,52),(214,224,232),(214,176,118)]
    ims=[mock(p,300,F[i%len(F)]) for i,p in enumerate(ps)]
    s=Image.new('RGB',(sum(i.width for i in ims)+10*len(ims),ims[0].height),(20,20,30))
    x=0
    for i in ims: s.paste(i,(x,0)); x+=i.width+10
    s.save(out)
