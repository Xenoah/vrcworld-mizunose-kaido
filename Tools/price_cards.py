"""Single atlas of hand-set price cards for the street market and craft gallery."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import random
P=Path(__file__).resolve().parents[1]/'Art'/'Maps'
font='C:/Windows/Fonts/yumin.ttf'
if not Path(font).exists():font='/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc'
r=random.Random(129);im=Image.new('RGB',(2048,1024));brush=ImageDraw.Draw(im)
for i,(label,price) in enumerate([('朝採りトマト',280),('高原キャベツ',250),('赤かぶ',200),('秋なす',230),('にんじん',160),('山菜',350),('りんご',320),('和梨',300),('きのこ',300),('手仕込み漬物',480),('檜の器',1200),('木べら',650),('塗り椀',2800),('箸・一膳',940),('箸立て',1600),('小物入れ',2300)]):
 x=i%4*512;y=i//4*256
 paper=r.choice([(232,216,184),(227,213,173),(232,227,206),(242,221,189)])
 brush.rectangle((x,y,x+511,y+255),fill=paper)
 brush.rectangle((x+15,y+16,x+496,y+239),outline=(161,118,86),width=3)
 brush.text((x+254,y+55),label,anchor='mm',font=ImageFont.truetype(font,44),fill=(49,35,22))
 brush.line((x+73,y+93,x+431,y+91),fill=(93,57,39),width=3)
 brush.text((x+255,y+151),str(price)+'円',anchor='mm',font=ImageFont.truetype(font,90),fill=(144,37,21))
im.save(P/'price.png')

