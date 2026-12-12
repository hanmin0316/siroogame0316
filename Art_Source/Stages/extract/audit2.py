import sys
sys.path.insert(0,'/tmp/art')
import mock
from PIL import Image, ImageDraw, ImageFont
B={1:"field",2:"ch02_moss_valley",3:"ch03_underground_lake",4:"ch04_steam_factory",5:"ch05_desert",6:"ch06_snowfield",7:"ch07_volcano",8:"ch08_graveyard",9:"ch09_cloud_kingdom",10:"ch10_demon_castle"}
CH={2:6,3:2,4:3,5:1,6:9,7:7,8:1,9:9,10:1}
FL={1:"58A048",2:"344A34",3:"344E5C",4:"544234",5:"D6B076",6:"AAC4D6",7:"463430",8:"403850",9:"D6E0E8",10:"302C38"}
keep=eval(open('/tmp/art/keep.txt').read())
f=ImageFont.truetype('/home/user/siroogame0316/Assets/Resources/Fonts/Jua-Regular.ttf',16)
tw=150; th=int(tw*15.2/11.6)
sheet=Image.new('RGB',(tw*10,th*10)); d=ImageDraw.Draw(sheet)
for ch in range(1,11):
    col=tuple(int(FL[ch][i:i+2],16) for i in (0,2,4))
    for s in range(1,11):
        fb=(ch,s) not in keep
        if not fb: p='bg/%s_%02d.png'%(B[ch],s); im=mock.mock(p,tw,col)
        elif ch==1:
            p='/home/user/siroogame0316/Assets/Resources/Art/Background/field.png'
            im=Image.open(p).convert('RGB').resize((1024,1024)); im=im.crop((230,0,794,1024)).resize((tw,th))
        else: im=mock.mock('bg/%s_%02d.png'%(B[ch],CH[ch]),tw,col)
        x,y=(s-1)*tw,(ch-1)*th; sheet.paste(im,(x,y))
        t='%d-%d%s'%(ch,s,' 공용' if fb else '')
        d.rectangle([x,y,x+len(t)*9+6,y+18],fill=(0,0,0)); d.text((x+3,y),t,font=f,fill=(255,220,120) if fb else (255,255,255))
sheet.save(sys.argv[1])
