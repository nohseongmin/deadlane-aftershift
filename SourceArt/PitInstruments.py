"""Generate Aftershift's original chrome instrument case, workshop illustrations and stack numerals."""
from pathlib import Path
import math
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "Assets/Resources/Art"
ink, iron, steel, light = "#151522", "#353846", "#778996", "#c7cdd0"
copper, gold, ivory = "#a9583e", "#e4a753", "#fff1be"
cyan, teal = "#83cfd5", "#377486"


DIGITS=("75557","26227","71747","71717","55711","74617","74757","71122","75757","75717")


def status():
    # Each left instrument shows a live segmented sweep. A frame is a complete value,
    # so partial arcs retain the same native-pixel separators at every fill level.
    width, height, segments = 46, 31, 16
    bars=Image.new("RGBA",(width*(segments+1),height*2))
    for row,(lit,edge,empty) in enumerate((("#ffc04f","#ffdf84","#5d4932"),("#53dbe4","#a1f2f2","#294b55"))):
        for count in range(segments+1):
            face=Image.new("RGBA",(width,height))
            d=ImageDraw.Draw(face)
            for y in range(height):
                for x in range(width):
                    dx,dy=x-13,y-29
                    radius=math.hypot(dx,dy)
                    cell=(math.degrees(math.atan2(dy,dx))+115)*segments/111
                    if not (21<=radius<=27 and 0<=cell<segments and cell%1>.31):continue
                    d.point((x,y),fill=(edge if radius>26 else lit) if cell<count else empty)
            bars.paste(face,(count*width,row*height))
    bars.save(ART/"pitBars.png")

    case=Image.new("RGBA",(108,57))
    d=ImageDraw.Draw(case)
    d.polygon([(1,7),(8,0),(99,0),(107,8),(107,52),(103,56),(5,56),(0,51)],fill=ink)
    d.line([(1,7),(8,1),(99,1),(106,8)],fill=steel)
    d.line([(4,53),(6,55),(102,55),(105,52)],fill="#4c5662")
    d.line([(53,4),(53,37)],fill=iron)
    d.rectangle((3,40,104,53),fill="#242330")
    d.line((5,40,102,40),fill="#545962")
    case.save(ART/"pitStatus.png")

    # The tach-style housing, finish and cold tick marks are the original right-hand
    # NITRO instrument. Its new calibrated scale runs from 0 to 240 km/h.
    speed=Image.new("RGBA",(116,64))
    d=ImageDraw.Draw(speed)
    cx,cy=58,37
    d.polygon([(1,39),(7,34),(108,34),(115,39),(115,57),(109,63),(6,63),(0,57)],fill=ink)
    d.line([(1,39),(7,35),(108,35),(114,39)],fill=light)
    d.line([(2,57),(7,61),(108,61),(113,57)],fill=steel,width=2)
    for r,color in ((37,ink),(35,light),(34,steel),(32,"#303542"),(30,ink)):
        d.pieslice((cx-r,cy-r,cx+r,cy+r),180,360,fill=color)
    for i in range(17):
        theta=math.radians(188+i*164/16)
        def tick(r):return (round(cx+math.cos(theta)*r),round(cy+math.sin(theta)*r))
        d.line((tick(24),tick(29 if i%4==0 else 27)),fill=cyan if i<13 else teal,width=2 if i%4==0 else 1)
    for mark in range(5):
        theta=math.radians(188+mark*41)
        label=str(mark*60)
        left=round(cx+math.cos(theta)*18-(4*len(label)-1)/2)
        top=round(cy+math.sin(theta)*18-3)
        for j,ch in enumerate(label):
            for y,row in enumerate(DIGITS[int(ch)]):
                for x in range(3):
                    if int(row)&(4>>x):d.point((left+j*4+x,top+y),fill="#9caeba")
    d.line((4,37,111,37),fill="#56616d")
    d.line((4,38,111,38),fill=iron)
    for x in (5,110):
        d.point((x,41),fill=steel);d.point((x+1,42),fill=iron)
    speed.save(ART/"pitSpeed.png")


    needles=Image.new("RGBA",(8*57,8*30))
    for i in range(61):
        face=Image.new("RGBA",(57,30))
        q=ImageDraw.Draw(face)
        theta=math.radians(188+i*164/60)
        tip=(round(28+math.cos(theta)*22),round(27+math.sin(theta)*22))
        q.line((29,28,tip[0]+1,tip[1]+1),fill=ink,width=2)
        q.line((28,27,*tip),fill="#f16d3c",width=2)
        q.line((28,26,round(28+math.cos(theta)*9),round(26+math.sin(theta)*9)),fill=ivory)
        q.rectangle((26,25,30,28),fill=ink)
        q.rectangle((27,25,29,27),fill=steel)
        q.point((28,26),fill=ivory)
        needles.paste(face,((i%8)*57,(i//8)*30))
    needles.save(ART/"pitNeedles.png")


def workshop():
    images=[]
    for index,accent in enumerate((gold,cyan,"#ed9276")):
        im=Image.new("RGB",(78,36),ink)
        d=ImageDraw.Draw(im)
        for x in range(2,78,6):
            for y in range(2,36,6): d.point((x,y),fill="#37404b")
        d.line((4,30,15,30,20,25),fill="#485363")
        d.line((60,7,65,3,73,3),fill="#485363")
        d.line((3,3,7,3),fill=accent)
        d.line((70,32,74,32),fill=accent)
        p=d.polygon
        if index==0:  # Breech, recoil slide and separate twin muzzle sockets.
            p([(16,26),(28,20),(49,23),(54,28),(39,33),(19,31)],fill="#1d2530",outline=steel)
            p([(19,26),(31,21),(49,24),(36,29)],fill=teal)
            p([(23,15),(34,10),(47,14),(47,24),(36,29),(23,24)],fill=iron,outline=light)
            p([(24,15),(35,11),(44,14),(34,19)],fill=steel)
            p([(34,19),(45,14),(45,22),(35,27)],fill="#4e5e68")
            for off in (0,5):
                p([(37+off,14+off),(57+off,4+off),(61+off,6+off),(61+off,10+off),(40+off,21+off)],fill="#687783",outline=ink)
                d.line((39+off,15+off,57+off,6+off),fill=light)
                p([(55+off,6+off),(59+off,4+off),(63+off,6+off),(63+off,10+off),(58+off,12+off)],fill=gold,outline=copper)
                d.line((60+off,7+off,60+off,9+off),fill=ink)
            d.rectangle((26,20,30,22),fill=copper)
        elif index==1:  # Guard seen across the front, with rams and warning paint.
            for x in (19,48):
                p([(x,15),(x+4,10),(x+8,12),(x+4,24),(x,26)],fill=steel,outline=ink)
                for j in range(4):d.line((x+3-j//2,14+j*2,x+7-j//2,15+j*2),fill=ink)
            p([(10,18),(20,16),(49,13),(60,8),(69,12),(67,19),(56,26),(25,30),(12,27)],fill="#485c68",outline=ink)
            p([(11,18),(20,15),(50,12),(60,7),(68,11),(55,18),(25,22)],fill=light)
            p([(12,21),(25,24),(55,20),(66,14),(65,18),(55,25),(25,29),(12,26)],fill=teal)
            for x,y in ((22,23),(31,22),(40,21),(49,20)):
                p([(x,y),(x+4,y),(x+1,y+4),(x-3,y+4)],fill=gold)
            for x,y in ((15,23),(57,21),(63,17)):d.point((x,y),fill=ivory)
        else:  # V engine with finned heads, individual manifold bends and belt pulleys.
            p([(20,14),(40,6),(57,13),(55,25),(36,32),(21,25)],fill=iron,outline=light)
            p([(19,12),(37,5),(44,8),(26,16)],fill="#c36649",outline=ink)
            p([(34,18),(53,10),(60,13),(42,22)],fill=copper,outline=ink)
            for x in range(5):
                d.line((23+x*3,12-x,27+x*3,13-x),fill=light)
                d.line((38+x*3,18-x,42+x*3,19-x),fill=ivory)
            for x in range(3):
                d.line([(44+x*5,22-x*2),(44+x*5,26-x*2),(40+x*5,29-x*2)],fill=gold,width=2)
            d.polygon([(20,16),(30,19),(34,27),(29,30),(18,24)],fill=teal,outline=ink)
            for x,y,r in ((22,22,4),(30,26,3)):
                d.ellipse((x-r,y-r,x+r,y+r),fill=iron,outline=steel);d.point((x,y),fill=gold)
            d.line((30,14,38,10,42,11),fill=cyan,width=2)
        images.append(im)
    sheet=Image.new("RGB",(234,36))
    for i,im in enumerate(images): sheet.paste(im,(i*78,0))
    sheet.save(ART/"pitWorkshop.png")


def numerals():
    # Each octal digit is one three-pixel scanline.
    sheet=Image.new("RGBA",(44,6))
    d=ImageDraw.Draw(sheet)
    for i,rows in enumerate(DIGITS+("00525",)):
        for y,row in enumerate(rows):
            for x in range(3):
                if int(row)&(4>>x):d.point((i*4+x,y),fill="#fff5d5")
    sheet.save(ART/"pitCount.png")


if __name__=="__main__":
    status()
    workshop()
    numerals()
