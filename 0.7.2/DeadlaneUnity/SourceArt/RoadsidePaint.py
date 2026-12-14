"""Prepare the painted environment atlas and draw the original transport markings."""
from pathlib import Path
import re,uuid
from PIL import Image,ImageDraw,ImageFilter
from PitType import word

SRC=Path(__file__).resolve().parent
OUT=SRC.parent/"Assets/Resources/Art"


def put(name,image):
    image.save(OUT/(name+".png"))
    meta=OUT/(name+".png.meta")
    if not meta.exists():
        template=(OUT/"dockSign.png.meta").read_text()
        meta.write_text(re.sub(r"guid: [a-f0-9]+","guid: "+uuid.uuid4().hex,template,count=1))


def board():
    img=Image.new("RGB",(96,80),"#342422");d=ImageDraw.Draw(img)
    d.polygon([(1,6),(88,2),(94,5),(92,73),(7,78),(2,74)],fill="#e5c08a")
    d.polygon([(7,10),(85,7),(87,66),(10,72)],fill="#a83e2b")
    d.polygon([(13,58),(44,19),(53,17),(80,53),(65,55),(49,36),(29,58)],fill="#ffde96")
    d.polygon([(21,63),(49,48),(67,60),(61,64),(48,57),(31,65)],fill="#e6a75b")
    d.line([(12,15),(40,12),(54,13)],fill="#b67350",width=2)
    d.line([(69,63),(79,61),(85,62)],fill="#713427",width=2)
    for x,y in [(7,7),(88,6),(9,72),(88,69)]:
        d.rectangle((x,y,x+2,y+2),fill="#28252a")
    return img


def letter_panel(surface, bounds, label, enamel, paint):
    x,y,right,bottom=bounds
    draw=ImageDraw.Draw(surface)
    draw.rectangle(bounds,fill=enamel)
    draw.line((x,y,right,y),fill=paint)
    draw.line((x,bottom,right,bottom),fill="#483a35")
    mask=word(label,keyline=False).getchannel("A")
    mask=mask.crop(mask.getbbox())
    scale=min((right-x-4)/mask.width,(bottom-y-4)/mask.height)
    mask=mask.resize((round(mask.width*scale),round(mask.height*scale)),Image.Resampling.NEAREST)
    surface.paste(paint,(x+(right-x+1-mask.width)//2,y+(bottom-y+1-mask.height)//2),mask)


def canopy(name,bg,bands):
    img=Image.new("RGB",(128,32),bg);d=ImageDraw.Draw(img)
    for x in range(0,128,16):
        d.rectangle((x,0,x+7,31),fill=bands)
        d.line((x+8,0,x+8,31),fill="#654b44")
    for y in (1,28):d.line((0,y,127,y),fill="#b89567")
    put(name,img)


def deck():
    img=Image.new("RGB",(128,96),"#382f2c");d=ImageDraw.Draw(img)
    colors=["#8b593b","#9a6b47","#806248","#a2734a","#80523a","#a4754b"]
    for i in range(8):
        y=i*12
        d.polygon([(0,y+1),(40,y+2),(87,y+1),(127,y+1),(127,y+10),(76,y+11),(0,y+10)],fill=colors[i%6])
        d.line([(0,y+3),(22,y+3),(51,y+4)],fill="#bc9464",width=1)
        d.line([(73,y+8),(93,y+7),(107,y+7)],fill="#5c4335",width=1)
    for x in (4,116):
        d.rectangle((x,0,x+7,95),fill="#524540")
        for y in range(3,96,12):d.rectangle((x+2,y,x+4,y+2),fill="#c1ac84")
    for y in (17,57):
        d.polygon([(27,y+20),(62,y),(67,y),(101,y+19),(98,y+28),(64,y+10),(31,y+29)],fill="#f6d59a")
        d.line([(35,y+24),(64,y+8),(95,y+24)],fill="#a87c51",width=2)
    return img


def street_hardware():
    img=Image.new("RGB",(128,128),"#324151");d=ImageDraw.Draw(img)
    d.rectangle((1,0,62,63),fill="#263839")
    d.rectangle((4,2,59,61),outline="#b49866",width=2)
    for y,c in [(12,"#86413b"),(31,"#ad6d35"),(50,"#76db98")]:
        d.ellipse((19,y-9,45,y+8),fill="#16272d")
        d.ellipse((23,y-5,41,y+6),fill=c)
        d.line((25,y-4,38,y-4),fill="#d7c695",width=2)
    d.rectangle((64,0,127,63),fill="#e7cc93")
    for j in range(-1,4):
        x=62+21*j
        points=[(max(64,min(127,x)),3),(max(64,min(127,x+10)),3),(max(64,min(127,x+31)),59),(max(64,min(127,x+20)),59)]
        d.polygon(points,fill="#ad4234")
    d.rectangle((65,3,126,60),outline="#47372f",width=2)
    for x in (68,119):
        for y in (7,54):d.rectangle((x,y,x+3,y+3),fill="#4d5042")
    d.rectangle((0,64,63,127), fill="#586e6c")
    d.rectangle((3,67,9,125),fill="#95aba2");d.rectangle((45,65,56,126),fill="#364748")
    for y in (72,109,119):
        d.rectangle((0,y,63,y+2),fill="#384747");d.line((1,y+3,63,y+3),fill="#9a9d82")
    d.rectangle((64,64,127,127),fill="#38575b")
    d.rectangle((70,67,122,120),outline="#8e9e89",width=2)
    d.rectangle((76,73,116,103),fill="#25373d")
    for y in (77,83,89,95):d.rectangle((79,y,113,y+2),fill="#79887b")
    d.rectangle((79,109,116,114),fill="#c59c5a")
    return img


def service_wall(front,steel):
    w,h=front.size
    wall=Image.new("RGB",(144,112),"#466668" if steel else "#887051")
    wall.paste(front.crop((int(w*.06),int(h*.06),int(w*.94),int(h*.33))).resize((144,32),Image.Resampling.LANCZOS),(0,3))
    wall.paste(front.crop((int(w*.02),int(h*.62),int(w*.98),int(h*.98))).resize((144,64),Image.Resampling.LANCZOS),(0,45))
    d=ImageDraw.Draw(wall)
    d.rectangle((0,34,143,44),fill="#365e63" if steel else "#a76f4f")
    d.line((0,35,143,35),fill="#ba9c73",width=2);d.line((0,43,143,43),fill="#4c4640",width=2)
    d.line([(8,0),(8,49),(12,55),(12,110)],fill="#3b4440",width=4)
    d.line([(7,0),(7,49),(11,55),(11,110)],fill="#b4a383",width=1)
    return wall


def exchange_paint():
    a=Image.new("RGB",(128,128),"#24484a");d=ImageDraw.Draw(a)
    # Front glass, enamel frame, and a small amber token chute.
    d.rectangle((1,1,62,62),fill="#345653",outline="#223539",width=3)
    d.polygon([(6,9),(13,5),(57,5),(57,42),(50,48),(7,48)],fill="#152f35",outline="#829989",width=2)
    d.polygon([(13,12),(49,10),(49,30),(42,36),(13,39)],fill="#28585a")
    d.polygon([(19,24),(26,15),(38,14),(44,20),(39,28),(26,30)],fill="#85d8b9")
    d.polygon([(25,22),(29,18),(36,18),(38,21),(34,25),(27,25)],fill="#2c6665")
    d.rectangle((12,51,39,54),fill="#d79b48");d.rectangle((44,50,53,55),fill="#142929")
    for x,y in ((4,5),(58,5),(4,58),(58,58)):d.rectangle((x,y,x+2,y+2),fill="#b1aa83")
    # The side panel carries one large cream stripe, a rust chip and screwed seams.
    d.rectangle((64,0,127,63),fill="#376d69")
    d.polygon([(65,7),(127,7),(127,21),(98,21),(66,40)],fill="#d1aa67")
    d.polygon([(65,13),(126,13),(126,18),(93,18),(65,35)],fill="#b35a33")
    d.line([(68,1),(68,56),(74,60),(125,60)],fill="#223f40",width=3)
    for y in (41,47,53):d.line((85,y,118,y-4),fill="#162f32",width=3)
    for x,y in ((72,3),(122,3),(72,55),(122,55)):d.rectangle((x,y,x+2,y+2),fill="#c5ae81")
    # Rear heat-exchanger panel and shadowed grille, visible on the rotated garage camera.
    d.rectangle((0,64,63,127),fill="#3e514d")
    d.rectangle((6,70,57,114),fill="#21373a",outline="#778578",width=2)
    for y in range(74,113,6):
        d.polygon([(10,y),(52,y),(49,y+3),(10,y+3)],fill="#516762")
    d.rectangle((9,119,51,122),fill="#b5884c")
    # Cream hexagonal nut and a dark centre remain legible at a few pixels.
    d.rectangle((64,64,127,127),fill="#302f2b")
    d.polygon([(64,101),(70,71),(113,64),(127,75),(123,115),(77,126)],fill="#c76c35")
    d.polygon([(70,100),(76,76),(111,69),(120,78),(117,109),(80,119)],fill="#e9ad4d")
    d.polygon([(79,95),(87,82),(102,80),(111,90),(104,103),(89,106)],fill="#253f40")
    d.polygon([(86,94),(91,88),(99,87),(103,91),(99,98),(91,99)],fill="#ffdc88")
    return a


if __name__=="__main__":
    fronts=Image.open(SRC/"PortFrontages.png").convert("RGB")
    rock=Image.open(SRC/"BasinSurfaces.png").convert("RGB")
    tiles=[]
    shop_signs=(
        [((23,44,134,73),"MOTOR","#243b58","#efc887")],
        [((31,42,133,66),"DINER","#eac58a","#285e58")],
        [((0,51,98,79),"MAIL","#975e29","#ffdb91"),((107,56,157,76),"JUNK","#344852","#f1c582")],
        [((5,45,110,79),"VOLT","#eeca8a","#a53627")],
    )
    for i,key in enumerate(("portMotor","portDiner","portMail","portVolt")):
        x=i%2*fronts.width//2;y=i//2*fronts.height//2
        cut=fronts.crop((x+2,y+2,x+fronts.width//2-2,y+fronts.height//2-2))
        tiles.append(cut)
        facade=cut.resize((160,128),Image.Resampling.LANCZOS)
        for bounds,label,enamel,paint in shop_signs[i]:
            letter_panel(facade,bounds,label,enamel,paint)
        put(key,facade)
    for key,label,enamel,paint in (("dockSign","DRY DOCK","#314953","#f2cc88"),("oreSign","ORE / 07","#683e31","#f1c991")):
        sign=Image.new("RGB",(96,24),paint)
        letter_panel(sign,(1,1,94,22),label,enamel,paint)
        put(key,sign)
    put("portServiceSteel",service_wall(tiles[0],True))
    put("portServiceBrick",service_wall(tiles[3],False))
    atlas=rock.resize((256,256),Image.Resampling.LANCZOS)
    # These crops limit the number of ribs and beds that can alias on a small foreground silhouette.
    w,h=rock.size
    for pos,rect,color,blend in [((0,0),(.08,.03,.29,.48),(53,91,59),.22),
                                 ((128,0),(.60,.12,.88,.33),(150,90,56),.33)]:
        tile=rock.crop((int(rect[0]*w),int(rect[1]*h),int(rect[2]*w),int(rect[3]*h))).resize((128,128),Image.Resampling.LANCZOS)
        tile=Image.blend(tile.filter(ImageFilter.GaussianBlur(.45)),Image.new("RGB",tile.size,color),blend)
        atlas.paste(tile,pos)
    put("basinPigments",atlas)
    put("desertStone",rock.crop((rock.width//2+3,3,rock.width-3,rock.height//2-3)).resize((128,96),Image.Resampling.LANCZOS))
    put("signTimber",rock.crop((rock.width//2+4,rock.height//2+4,rock.width-4,rock.height-4)).resize((64,64),Image.Resampling.LANCZOS))
    put("trailBoard",board());put("desertRamp",deck())
    canopy("dinerAwning","#e7c382","#207677")
    canopy("voltAwning","#d29748","#763b32")
    put("streetHardware",street_hardware())
    put("tradeEnamel",exchange_paint())
