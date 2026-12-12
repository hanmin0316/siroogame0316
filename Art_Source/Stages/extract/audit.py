import sys, os
sys.path.insert(0,'/tmp/art')
from bgdata import D
from PIL import Image, ImageDraw, ImageFont
B={1:"field",2:"ch02_moss_valley",3:"ch03_underground_lake",4:"ch04_steam_factory",5:"ch05_desert",6:"ch06_snowfield",7:"ch07_volcano",8:"ch08_graveyard",9:"ch09_cloud_kingdom",10:"ch10_demon_castle"}
CH={2:6,3:2,4:3,5:10,6:9,7:7,8:1,9:9,10:1}
keep=[]
for ch,st in D.items():
    for s,(x0,x1,y0,boxes) in st.items():
        w=x1-x0; h=round(w/1.388); cx0=x0+w*0.2; cx1=x1-w*0.2
        area=sum(max(0,min(c,cx1)-max(a,cx0))*max(0,min(d,y0+h)-max(b,y0)) for a,b,c,d in boxes)
        if area/((cx1-cx0)*h) <= 0.07: keep.append((ch,s))
print(len(keep), sorted(keep))
open('keep.txt','w').write(repr(sorted(keep)))
f=ImageFont.truetype('/home/user/siroogame0316/Assets/Resources/Fonts/Jua-Regular.ttf',16)
tw,th=126,174
sheet=Image.new('RGB',(tw*10,th*10)); d=ImageDraw.Draw(sheet)
for ch in range(1,11):
    for s in range(1,11):
        if (ch,s) in keep: p='bg/%s_%02d.png'%(B[ch],s); fb=False
        elif ch==1: p='/home/user/siroogame0316/Assets/Resources/Art/Background/field.png'; fb=True
        else: p='bg/%s_%02d.png'%(B[ch],CH[ch]); fb=True
        im=Image.open(p).convert('RGB')
        im=im.crop((int(1024*0.225),0,int(1024*0.775),1024)).resize((tw,th))
        x,y=(s-1)*tw,(ch-1)*th
        sheet.paste(im,(x,y))
        dd=ImageDraw.Draw(sheet)
        # character band 33-53% from bottom
        dd.line([(x,y+int(th*0.67)),(x+tw,y+int(th*0.67))],fill=(255,0,0))
        dd.line([(x,y+int(th*0.47)),(x+tw,y+int(th*0.47))],fill=(255,0,0))
        t='%d-%d%s'%(ch,s,' 공용' if fb else '')
        dd.rectangle([x,y,x+len(t)*9+6,y+18],fill=(0,0,0)); dd.text((x+3,y),t,font=f,fill=(255,220,120) if fb else (255,255,255))
sheet.save('audit.png')
