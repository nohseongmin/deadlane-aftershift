"""Build the game's original square-pixel alphabet and instruments. Requires Pillow."""
from pathlib import Path
import math
import struct
from PIL import Image, ImageDraw, ImageFilter

ART = Path(__file__).resolve().parents[1] / 'Assets' / 'Resources' / 'Art'
CELL = 16
COLUMNS = 128

# Five columns, seven rows. Each byte is one hand-set scan line; the low bit is the rightmost pixel.
LATIN = """
A 0e11111f111111 B 1e11111e11111e C 0f10101010100f D 1c12111111121c
E 1f10101e10101f F 1f10101e101010 G 0f10101711110f H 1111111f111111
I 0e04040404040e J 0702020212120c K 11121418141211 L 1010101010101f
M 111b1515111111 N 11191915131311 O 0e11111111110e P 1e11111e101010
Q 0e11111115120d R 1e11111e141211 S 0f10100e01011e T 1f040404040404
U 1111111111110e V 111111110a0a04 W 1111111515150a X 11110a040a1111
Y 11110a04040404 Z 1f01020408101f
a 00000e010f110f b 1010161911111e c 00000f1010100f d 01010d1311110f
e 00000e111f100f f 0609081e080808 g 00000f11110f010e h 10101619111111
i 04000c0404040e j 0200060202120c k 10101214181412 l 0c04040404040e
m 00001a15151515 n 00001619111111 o 00000e1111110e p 00001e11111e1010
q 00000f11110f0101 r 00001619101010 s 00000f100e011e t 08081e08080906
u 0000111111130d v 00001111110a04 w 0000111115150a x 0000110a040a11
y 00001111110f010e z 00001f0204081f
0 0e11131519110e 1 040c140404040e 2 0e11010204081f 3 1e01010e01011e
4 02060a121f0202 5 1f10101e01011e 6 0e10101e11110e 7 1f010204080808
8 0e11110e11110e 9 0e11110f01010e
""".split()
SCAN = dict(zip(LATIN[::2], LATIN[1::2]))
PUNCTUATION = {
    '!':'04040404040004','"':'0a0a0000000000','#':'0a0a1f0a1f0a0a','$':'040f140e051e04',
    '%':'19190204081313','&':'0c12140815120d',"'":'04040000000000','(':'02040808080402',
    ')':'08040202020408','*':'000a041f040a00','+':'000004041f0404',',':'00000000000408',
    '-':'0000001f000000','.':'00000000000004','/':'01010204081010',':':'00000400000400',
    ';':'00000400000408','<':'02040810080402','=':'00001f001f0000','>':'08040201020408',
    '?':'0e110102040004','@':'0e11171517100f','[':'0e08080808080e','\\':'10100804020101',
    ']':'0e02020202020e','^':'040a1100000000','_':'0000000000001f','`':'08040000000000',
    '{':'03040408040403','|':'04040404040404','}':'18040402040418','~':'00000009160000',
    '↑':'040e1504040404','↗':'000f0305091000','→':'0004021f020400','↘':'00100905030f00',
    '↓':'04040404150e04','↙':'00011214181e00','←':'0004081f080400','↖':'001e1814120100',
    '×':'00110a040a1100','²':'0c0204080e0000','·':'00000004000000','★':'04041f0e0e0a11','■':'001f1f1f1f1f00',
}
SCAN.update(PUNCTUATION)

LEADS = 'ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ'
VOWELS = 'ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ'
TAILS = ('','ㄱ','ㄲ','ㄱㅅ','ㄴ','ㄴㅈ','ㄴㅎ','ㄷ','ㄹ','ㄹㄱ','ㄹㅁ','ㄹㅂ','ㄹㅅ','ㄹㅌ','ㄹㅍ','ㄹㅎ','ㅁ','ㅂ','ㅂㅅ','ㅅ','ㅆ','ㅇ','ㅈ','ㅊ','ㅋ','ㅌ','ㅍ','ㅎ')
DOUBLES = dict(zip('ㄲㄸㅃㅆㅉ','ㄱㄷㅂㅅㅈ'))
COMPOUND = {'ㅘ':'ㅗㅏ','ㅙ':'ㅗㅐ','ㅚ':'ㅗㅣ','ㅝ':'ㅜㅓ','ㅞ':'ㅜㅔ','ㅟ':'ㅜㅣ','ㅢ':'ㅡㅣ'}
# Coordinates on a 5x5 design grid. Each path lifts the pen before the following path.
STROKES = {
 'ㄱ':('004044',), 'ㄴ':('000444',), 'ㄷ':('40000444',),
 'ㄹ':('004042020444',), 'ㅁ':('0040440400',),
 'ㅂ':('00044440','0242'), 'ㅅ':('202204','223344'),
 'ㅇ':('103041433414030110',), 'ㅈ':('0040','212204','223344'),
 'ㅊ':('2030','0141','223304','3344'), 'ㅋ':('004044','0242'),
 'ㅌ':('40000444','0232'), 'ㅍ':('0040','1014','3034','0444'),
 'ㅎ':('2030','0141','123242433414030312',),
}

def consonant(draw, jamo, box):
    x,y,w,h = box
    pair = DOUBLES.get(jamo,'') * 2 if len(jamo)==1 else jamo
    if pair:
        left=(w-1)//2
        consonant(draw,pair[0],(x,y,left,h))
        consonant(draw,pair[1],(x+left+1,y,w-left-1,h))
        return
    for stroke in STROKES[jamo]:
        points=[(x+round(int(a)*(w-1)/4),y+round(int(b)*(h-1)/4)) for a,b in zip(stroke[::2],stroke[1::2])]
        draw.line(points,fill=255)

def vowel(draw, name, box):
    x,y,w,h=box
    r,b=x+w-1,y+h-1
    horizontal=name in 'ㅗㅛㅜㅠㅡ'
    if horizontal:
        above=name in 'ㅗㅛ';base=b if above else y
        if name=='ㅡ':base=y+h//2
        draw.line((x,base,r,base),fill=255)
        if name!='ㅡ':
            xs=(x+w//3,x+w*2//3) if name in 'ㅛㅠ' else (x+w//2,)
            for xx in xs:draw.line((xx,y,xx,b),fill=255)
        return
    if name=='ㅣ':draw.line((x+w//2,y,x+w//2,b),fill=255);return
    extra=name in 'ㅐㅒㅔㅖ'
    right=name in 'ㅏㅐㅑㅒ'
    stem=x if right else r-(2 if extra else 0)
    draw.line((stem,y,stem,b),fill=255)
    if extra:draw.line((r,y,r,b),fill=255)
    double=name in 'ㅑㅒㅕㅖ'
    ys=(y+max(1,h//3-1),y+2*h//3) if double else (y+h//2,)
    for yy in ys:
        end=(r if not extra else r-1) if right else x
        draw.line((stem,yy,end,yy),fill=255)

def syllable(code):
    mask=Image.new('L',(CELL,CELL));d=ImageDraw.Draw(mask)
    ix=code-0xac00
    lead=LEADS[ix//588];v=VOWELS[ix//28%21];tail=TAILS[ix%28]
    upper=8 if tail else 12
    if v in COMPOUND:
        horiz,vertical=COMPOUND[v]
        consonant(d,lead,(1,1,7,upper-3))
        vowel(d,horiz,(1,upper-2,7,3))
        vowel(d,vertical,(9,1,4,upper))
    elif v in 'ㅗㅛㅜㅠㅡ':
        consonant(d,lead,(3,1,8,upper-3))
        vowel(d,v,(1,upper-2,12,3))
    else:
        consonant(d,lead,(1,2,7,upper-1))
        vowel(d,v,(9,1,4,upper))
    if tail:consonant(d,tail,(2,10,10,4))
    return mask,14

def latin(char):
    mask=Image.new('L',(CELL,CELL))
    if char==' ':return mask,4
    rows=bytes.fromhex(SCAN[char])
    points={(x,y) for y,row in enumerate(rows) for x in range(5) if row & (16>>x)}
    minimum=min(x for x,y in points)
    width=max(x for x,y in points)-minimum+1
    draw=ImageDraw.Draw(mask)
    for x,y in points:
        # Two repeated middle scan lines give the caps their tall car-plate cut.
        y0=3+y+(y>=2)+(y>=5)
        draw.line((x-minimum+1,y0,x-minimum+1,y0+(y in (1,4))),fill=255)
    if char.isdigit():return mask,7
    return mask,width+2

def outline(mask):
    face=Image.new('RGBA',mask.size)
    edge=mask.filter(ImageFilter.MaxFilter(3))
    face.paste((18,18,24,255),mask=edge)
    face.paste((255,255,255,255),mask=mask)
    return face

def build_type():
    codes=sorted(set(range(0xac00,0xd7a4))|set(map(ord,SCAN))|{32})
    atlas=Image.new('RGBA',(CELL*COLUMNS,CELL*math.ceil(len(codes)/COLUMNS)))
    metrics=bytearray()
    for i,code in enumerate(codes):
        mask,advance=syllable(code) if code>=0xac00 else latin(chr(code))
        tile=outline(mask)
        atlas.paste(tile,(i%COLUMNS*CELL,i//COLUMNS*CELL))
        metrics.extend(struct.pack('<HB',code,advance))
    atlas.save(ART/'ironType.png',optimize=True)
    (ART/'ironMetrics.bytes').write_bytes(metrics)

def logo():
    # A wide stepped E and broken outside corners are cut directly into the title die.
    mask=Image.new('L',(143,34)); d=ImageDraw.Draw(mask)
    for i,letter in enumerate('DEADLANE'):
        for row,stroke in enumerate(bytes.fromhex(SCAN[letter])):
            for col in range(5):
                if not stroke&(16>>col):continue
                x=3+i*17+col*3+(6-row)//2;y=2+3*row
                d.rectangle((x,y,x+3,y+2),fill=255)
    out=Image.new('RGBA',mask.size)
    edge=mask.filter(ImageFilter.MaxFilter(3))
    out.paste((15,14,27,255),(2,3),edge)
    out.paste((49,28,62,255),(1,2),edge)
    out.paste((26,20,36,255),mask=edge)
    fill=Image.new('RGBA',mask.size,(253,250,234,255));f=ImageDraw.Draw(fill)
    f.rectangle((0,14,142,17),fill=(214,206,228));f.rectangle((0,18,142,23),fill=(166,159,202))
    out.paste(fill,mask=mask)
    o=ImageDraw.Draw(out)
    for i in range(4):o.polygon([(4+i*6,29),(8+i*6,29),(5+i*6,32),(1+i*6,32)],fill=(255,126,50))
    o.line((31,30,135,30),fill=(45,178,214),width=2)
    out.save(ART/'ironLogo.png')

def dial():
    im=Image.new('RGBA',(94,54));d=ImageDraw.Draw(im)
    d.polygon([(0,52),(0,30),(7,30),(10,14),(23,4),(37,0),(74,0),(88,9),(93,19),(93,53)],fill=(22,23,33),outline=(91,83,107))
    d.line([(1,30),(8,30),(11,15),(24,5),(37,1),(74,1),(87,10)],fill=(225,226,230))
    d.polygon([(10,32),(15,16),(26,8),(39,4),(71,4),(83,12),(87,23),(87,32)],fill=(28,33,48))
    for i in range(25):
        a=math.radians(175-i*170/24);radius=28;cx=48;cy=32
        inner=radius-(4 if i%3==0 else 2)
        c=(255,85,75) if i>=19 else (77,211,235) if i>=13 else (235,235,227)
        d.line((round(cx+radius*math.cos(a)),round(cy-radius*math.sin(a)),round(cx+inner*math.cos(a)),round(cy-inner*math.sin(a))),fill=c)
    d.polygon([(2,34),(90,34),(90,51),(3,51)],fill=(12,13,21))
    d.line((3,33,90,33),fill=(112,109,147))
    d.line((5,51,86,51),fill=(55,121,148))
    im.save(ART/'ironDial.png')
    hands=Image.new('RGBA',(8*57,8*30));draw=ImageDraw.Draw(hands)
    for i in range(61):
        cx=i%8*57+28;cy=i//8*30+28;a=math.radians(175-170*i/60)
        end=(round(cx+22*math.cos(a)),round(cy-22*math.sin(a)))
        draw.line((cx,cy,*end),fill=(255,113,44),width=2)
        draw.point(end,fill=(255,245,175))
        draw.rectangle((cx-2,cy-1,cx+2,cy+1),fill=(252,229,170))
    hands.save(ART/'ironHands.png')

def selector():
    # The pressed plate has a saw-cut shoulder and orange recessed grips in its mounting flange.
    im=Image.new('RGBA',(151,197));d=ImageDraw.Draw(im)
    edge=[(0,0),(138,0),(149,11),(149,41),(145,45),(145,158),(150,164),(150,185),(139,196),(0,196)]
    d.polygon(edge,fill=(33,31,40,248),outline=(143,135,153))
    d.line([(1,1),(137,1),(147,11)],fill=(237,233,221))
    d.line([(148,12),(148,40),(144,44),(144,157)],fill=(72,63,84))
    for y in range(6,185,4):
        d.line((5,y,140,y),fill=(35+(y//4)%3,34,43,248))
    d.polygon([(4,42),(136,42),(129,47),(4,47)],fill=(57,106,125))
    d.line((8,184,138,184),fill=(93,83,103))
    for x in range(12,54,7):d.polygon([(x,189),(x+4,189),(x+1,193),(x-3,193)],fill=(234,102,49))
    for x,y in [(3,3),(136,5),(4,188),(136,187)]:
        d.rectangle((x,y,x+3,y+3),fill=(13,15,22))
        d.line((x,y,x+2,y),fill=(183,176,186));d.line((x,y+1,x,y+2),fill=(111,105,118))
    im.save(ART/'ironDoor.png')

if __name__=='__main__':
    build_type()
    logo()
    dial()
    selector()
