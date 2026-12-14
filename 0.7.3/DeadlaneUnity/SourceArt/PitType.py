"""Draw the original Relay Plate bitmap alphabet and instrument graphics. Run with Python and Pillow."""
from pathlib import Path
import math
import struct
from PIL import Image, ImageChops, ImageDraw, ImageFilter

SOURCE = Path(__file__).resolve().parent
ART = SOURCE.parent / 'Assets' / 'Resources' / 'Art'
CELL, COLUMNS = 16, 16
DIGIT_ADVANCE = 8
DISPLAY_CELL, DISPLAY_ADVANCE = 32, 16

# Each slash ends a scanline. Caps are nine rows tall; carved corners and deliberately
# uneven crossbars survive the game's 240-line display. Descenders extend two rows.
CAPS = """
A .###./##..#/#...#/#...#/#####/#...#/#...#/#...#/#...#
B ####./#...#/#...#/#..##/####./#...#/#...#/#..##/####.
C ..###/.#.../#..../#..../#..../#..../#..../.#.../..###
D ###../#.##./#...#/#...#/#...#/#...#/#...#/#..#./###..
E .####/##.../#..../#..../####./#..../#..../#..../#####
F .####/##.../#..../#..../####./#..../#..../#..../#....
G ..###/.#.../#..../#..../#..##/#...#/#...#/.#..#/..###
H #...#/#...#/#...#/#...#/#####/#...#/#...#/#...#/#...#
I ###/.#./.#./.#./.#./.#./.#./.#./###
J ..###/...#./...#./...#./...#./...#./...#./#..#./.##..
K #...#/#..#./#.#../##.../###../#..#./#..#./#...#/#...#
L #..../#..../#..../#..../#..../#..../#..../#..../#####
M #....#/##..##/#.##.#/#.##.#/#....#/#....#/#....#/#....#/#....#
N #...#/##..#/##..#/#.#.#/#.#.#/#..##/#..##/#...#/#...#
O .###./#...#/#...#/#...#/#...#/#...#/#...#/#...#/.###.
P ####./#...#/#...#/#...#/#..##/####./#..../#..../#....
Q .###./#...#/#...#/#...#/#...#/#...#/#.#.#/#..#./.##.#
R ####./#...#/#...#/#...#/####./#.#../#..#./#..#./#...#
S ..###/.#.../#..../#..../.###./....#/....#/...#./###..
T #####/..#../..#../..#../..#../..#../..#../..#../..#..
U #...#/#...#/#...#/#...#/#...#/#...#/#...#/.#..#/..##.
V #...#/#...#/#...#/#...#/#...#/.#.#./.#.#./..#../..#..
W #....#/#....#/#....#/#....#/#.##.#/#.##.#/#.##.#/##..##/.#..#.
X #...#/#...#/.#.#./.#.#./..#../.#.#./.#.#./#...#/#...#
Y #...#/#...#/#...#/.#.#./..#../..#../..#../..#../..#..
Z #####/....#/...#./...#./..#../.#.../.#.../#..../#####
"""
LOWER = """
a .###./....#/.####/#...#/#..##/.##.#
b #..../#..../#..../#.##./##..#/#...#/#...#/#..##/####.
c ..###/.#.../#..../#..../.#.../..###
d ....#/....#/....#/.##.#/#..##/#...#/#...#/#..##/.##.#
e .###./#...#/#####/#..../.#.../..###
f ..##/.#../.#../####/.#../.#../.#../.#../.#..
g .####/#...#/#...#/#...#/.####/....#/...#./###..
h #..../#..../#..../#.##./##..#/#...#/#...#/#...#/#...#
i .#/../../##/.#/.#/.#/.#/.#
j ..#/.../.../.##/..#/..#/..#/..#/..#/.#./#..
k #..../#..../#..../#..#./#.#../##.../###../#..#./#...#
l ##/.#/.#/.#/.#/.#/.#/.#/.##
m #.##../##..#./#.#.##/#.#..#/#.#..#/#.#..#
n #.##./##..#/#...#/#...#/#...#/#...#
o .##./#..#/#..#/#..#/#..#/.##.
p ####./#...#/#...#/#..##/####./#..../#..../#....
q .####/#...#/#...#/#..##/.####/....#/....#/....#
r #.##/##../#.../#.../#.../#...
s .###/#.../.##./...#/...#/###.
t .#../.#../###./.#../.#../.#../.#../.#../..##
u #...#/#...#/#...#/#...#/#..##/.##.#
v #...#/#...#/#...#/.#.#./.#.#./..#..
w #....#/#....#/#.##.#/#.##.#/##..##/.#..#.
x #...#/.#.#./..#../..#../.#.#./#...#
y #...#/#...#/#...#/#..##/.####/....#/...#./###..
z ####/...#/..#./.#../#.../####
"""
NUMBERS = """
0 .###./##..#/#...#/#..##/#.#.#/##..#/#...#/#..##/.###.
1 ..#../.##../#.#../..#../..#../..#../..#../..#./.###.
2 .###./#...#/....#/....#/...#./..#../.#.../#..../#####
3 ####./....#/....#/...#./.###./....#/....#/#...#/.###.
4 ...#./..##./.#.#./#..#./#..#./#####/...#./...#./...#.
5 ####./#..../#..../####./....#/....#/....#/#...#/.###.
6 ..##./.#.../#..../#.##./##..#/#...#/#...#/#..##/.###.
7 #####/....#/...#./...#./..#../.###./..#../.#.../.#...
8 .###./#...#/#...#/.#.#./.###./#...#/#...#/#...#/.###.
9 .###./#..##/#...#/#...#/.####/....#/....#/...#./.##..
"""

def rows(table):
    return {key: value.split('/') for key,value in (line.split() for line in table.strip().splitlines())}

LETTERS = rows(CAPS) | rows(LOWER) | rows(NUMBERS)
# Symbols use a five-column, seven-row pen. The low bit is the rightmost dot.
SYMBOLS = {
    '!':'04040404040004','"':'0a0a0000000000','#':'0a0a1f0a1f0a0a','$':'040f140e051e04',
    '%':'19190204081313','&':'0c12140815120d',"'":'04040000000000','(':'02040808080402',
    ')':'08040202020408','*':'000a041f040a00','+':'000004041f0404',',':'00000000000408',
    '-':'0000000e000000','.':'00000000000004','/':'01010204081010',':':'00000400000400',
    ';':'00000400000408','<':'02040810080402','=':'00001f001f0000','>':'08040201020408',
    '?':'0e110102040004','@':'0e11171517100f','[':'0e08080808080e','\\':'10100804020101',
    ']':'0e02020202020e','^':'040a1100000000','_':'0000000000001f','`':'08040000000000',
    '{':'03040408040403','|':'04040404040404','}':'18040402040418','~':'00000009160000',
    '↑':'040e1504040404','↗':'001f0305091000','→':'0004021f020400','↘':'00100905031f00',
    '↓':'04040404150e04','↙':'00011214181f00','←':'0004081f080400','↖':'001f1814120100',
    '×':'00110a040a1100','²':'0c0204080e0000','·':'00000004000000','★':'04041f0e0e0a11','■':'001f1f1f1f1f00',
    '–':'0000001e000000','—':'0000001f000000','’':'06020400000000','‘':'04080600000000',
    '“':'0a141e00000000','”':'1e0a1400000000','…':'00000000000015','•':'0000040e040000',
}
DIGITS='0123456789'
REPERTOIRE=sorted(set(LETTERS)|set(SYMBOLS)|{' '})

def skeleton(char):
    mask=Image.new('L',(CELL,CELL))
    if char==' ':return mask,4
    if char in LETTERS:
        lines=LETTERS[char]
        y=5 if char.islower() and (len(lines)<=8) else 2
        points=[(i,y+j) for j,row in enumerate(lines) for i,dot in enumerate(row) if dot=='#']
    else:
        points=[(i,4+j) for j,bits in enumerate(bytes.fromhex(SYMBOLS[char])) for i in range(5) if bits&(16>>i)]
    left=min(x for x,y in points);width=max(x for x,y in points)-left+1
    bearing=1+(5-width)//2 if char in DIGITS else 1
    for x,y in points:mask.putpixel((x-left+bearing,y),255)
    return mask,7 if char in DIGITS else width+2

# These small outlines are drawn at final size. Openings in e, a, 6, 8 and 9
# need their own pixels; adding weight to a scaled-down display face closes them.
SMALL_CUTS = rows("""
H ##..##/##..##/##..##/######/######/##..##/##..##/##..##/##..##
K ##..##/##..##/##.##./####../####../#####./##.##./##..##/##..##
N ##...##/###..##/###..##/####.##/##.####/##..###/##..###/##...##/##...##
I ####/####/.##./.##./.##./.##./.##./####/####
a .####./...###/.#####/##..##/##..##/.#####
b ##..../##..../##..../#####./##..##/##..##/##..##/##..##/#####.
c .####/##.##/##.../##.../##.##/.####
d ....##/....##/....##/.#####/##..##/##..##/##..##/##..##/.#####
e .####./##..##/######/##..../##...#/.####.
f ..###/.##../.##../#####/.##../.##../.##../.##../.##..
g .#####/##..##/##..##/##..##/.#####/....##/.####./.###..
h ##..../##..../##..../#####./##..##/##..##/##..##/##..##/##..##
i ##/##/../../##/##/##/##/##
j ..##/..##/..../..../..##/..##/..##/..##/..##/.###/###.
k ##..../##..../##..../##..##/##.##./####../#####./##.##./##..##
l ##./##./##./##./##./##./##./##./###
m ########./##..##.##/##..##.##/##..##.##/##..##.##/##..##.##
n #####./##..##/##..##/##..##/##..##/##..##
o .####./##..##/##..##/##..##/##..##/.####.
p #####./##..##/##..##/##..##/#####./##..../##..../##....
q .#####/##..##/##..##/##..##/.#####/....##/....##/....##
r #####/##..#/##.../##.../##.../##...
s .####/##.../.###./...##/...##/####.
t .##./.##./.##./####/.##./.##./.##./.##./..##
u ##..##/##..##/##..##/##..##/##..##/.#####
v ##..##/##..##/##..##/.####./.####./..##..
w ##...##/##...##/##.#.##/##.#.##/.#####./.##.##.
x ##..##/.####./..##../..##../.####./##..##
y ##..##/##..##/##..##/##..##/.#####/....##/.####./.###..
z ######/...###/..###./.###../###.../######
0 .####./##..##/##..##/##..##/##.###/##.###/##..##/##..##/.####.
1 ..##../.###../####../..##../..##../..##../..##../.####./.####.
2 .####./##..##/....##/...###/..###./.###../###.../######/######
3 #####./....##/....##/...##./.####./....##/....##/##..##/.####.
4 ..##.../.##.##./##..##./##..##./#######/#######/....##./....##./....##.
5 ######/######/##..../#####./....##/....##/....##/##..##/.####.
6 ..###./.##.../##..../#####./##..##/##..##/##..##/##..##/.####.
7 ######/######/....##/...##./...##./..##../..##../.##.../.##...
8 .####./##..##/##..##/##..##/.####./##..##/##..##/##..##/.####.
9 .####./##..##/##..##/##..##/.#####/....##/....##/...##./.###..
""")

def glyph(char):
    mask=Image.new('L',(CELL,CELL))
    if char==' ':return mask,4
    if char in SMALL_CUTS:
        scans=SMALL_CUTS[char]
        top=5 if char.islower() and len(scans)<=8 else 2
        width=max(len(row) for row in scans)
        points=[(x,top+y) for y,row in enumerate(scans) for x,v in enumerate(row) if v=='#']
    else:
        guide,_=skeleton(char)
        left,top,right,bottom=guide.getbbox()
        width=right-left+1
        points=[(x-left+offset,y) for y in range(top,bottom) for x in range(left,right)
                if guide.getpixel((x,y)) for offset in (0,1)]
    for x,y in points:
        lean=int(y<=7)+int(y<=3)
        mask.putpixel((1+x+lean,y),255)
    return mask,DIGIT_ADVANCE if char in DIGITS else width+2

def outline(mask):
    tile=Image.new('RGBA',mask.size)
    rim=mask.filter(ImageFilter.MaxFilter(3))
    tile.paste((14,21,28,255),(1,1),rim)
    tile.paste((41,53,65,255),mask=rim)
    tile.paste((237,241,242,255),mask=mask)
    tile.paste((171,193,202,255),mask=ImageChops.subtract(mask,ImageChops.offset(mask,-1,-1)))
    tile.paste((255,255,248,255),mask=ImageChops.subtract(mask,ImageChops.offset(mask,0,1)))
    return tile

# Twelve original cuts for each figure. Offset the rows when stamping the die to
# lean the whole outline, including its counters, toward the direction of travel.
DISPLAY_NUMBERS = rows("""
0 ..#####../.#######./####..###/###...###/###...###/###...###/###..####/###..####/###...###/###..####/.#######./..#####..
1 ....###../...####../..#####../.######../###.###../....###../....###../....###../....###../..#######/.########/.########
2 .######../########./#########/#.....###/......###/.....###./...####../..####.../.###...../#########/#########/#########
3 .######../########./#########/......###/.....###./..#####../..######./......###/......###/#########/########./.######..
4 ....####./...#####./..######./.###.###./###..###./###..###./#########/#########/.....###./.....###./.....###./.....###.
5 #########/#########/########./###....../###....../#######../########./.....####/......###/#########/########./#######..
6 ...#####./..######./.######../###....../###....../#######../########./###...###/###...###/#########/.#######./..#####..
7 #########/#########/#########/.....###./....###../....###../...###.../...###.../..###..../..###..../.###...../.###.....
8 ..#####../.#######./###...###/###...###/###...###/.#######./.#######./###...###/###...###/###...###/.#######./..#####..
9 ..#####../.#######./#########/###...###/###...###/.########/..#######/......###/.....###./..#####../.#####.../.####....
""")

def display_glyph(char):
    mask=Image.new('L',(DISPLAY_CELL,DISPLAY_CELL))
    if char==' ':return mask,7
    if char in DISPLAY_NUMBERS:
        source=DISPLAY_NUMBERS[char]
        for y in range(18):
            scan=source[y*len(source)//18]
            slant=(17-y)*4//17
            for x in range(11):
                if scan[x*len(scan)//11]=='#':mask.putpixel((1+x+slant,2+y),255)
        return mask,DISPLAY_ADVANCE
    small,_=skeleton(char)
    left,_,right,_=small.getbbox()
    for y in range(small.height):
        for x in range(left,right):
            if not small.getpixel((x,y)):continue
            for yy in (2*y-2,2*y-1,2*y):
                slant=max(0,19-yy)//4
                for xx in range(1+(x-left)*2+slant,4+(x-left)*2+slant):mask.putpixel((xx,yy),255)
    # Keep a common inclined left bearing in words. Punctuation retains its
    # own compact bearings, important in a clock and in three-place readouts.
    if char not in LETTERS:
        dx=1-mask.getbbox()[0]
        mask=ImageChops.offset(mask,dx,0)
        return mask,mask.getbbox()[2]+2
    return mask,(right-left)*2+6

def steel(mask):
    tile=Image.new('RGBA',mask.size)
    outer=mask.filter(ImageFilter.MaxFilter(3))
    tile.paste((12,20,29,255),(1,2),outer)
    tile.paste((57,76,91,255),(1,1),outer)
    tile.paste((34,45,57,255),mask=outer)
    # Light comes from above-left. Wide flat front planes remain near-white;
    # only the lower and right edges pick up deep blue-steel facets.
    tile.paste((234,240,241,255),mask=mask)
    low=ImageChops.subtract(mask,ImageChops.offset(mask,-1,-1))
    high=ImageChops.subtract(mask,ImageChops.offset(mask,0,1))
    tile.paste((149,172,184,255),mask=low)
    tile.paste((255,255,251,255),mask=high)
    return tile

def display_word(value):
    tiles=[display_glyph(c) for c in value]
    out=Image.new('RGBA',(sum(a for _,a in tiles)+2,DISPLAY_CELL))
    pen=0
    for mask,advance in tiles:
        out.alpha_composite(steel(mask),(pen,0));pen+=advance
    return out

def build_type():
    for cell,letter,paint,atlas_name,metrics_name in (
        (CELL,glyph,outline,'ironType','ironMetrics'),
        (DISPLAY_CELL,display_glyph,steel,'ironDisplay','ironDisplayMetrics')
    ):
        atlas=Image.new('RGBA',(cell*COLUMNS,cell*math.ceil(len(REPERTOIRE)/COLUMNS)))
        metrics=bytearray()
        for i,char in enumerate(REPERTOIRE):
            mask,advance=letter(char)
            atlas.paste(paint(mask),(i%COLUMNS*cell,i//COLUMNS*cell))
            metrics.extend(struct.pack('<HB',ord(char),advance))
        atlas.save(ART/(atlas_name+'.png'),optimize=True)
        (ART/(metrics_name+'.bytes')).write_bytes(metrics)

def word(value,ink=(248,242,216,255),keyline=True):
    width=sum(glyph(c)[1] for c in value)
    result=Image.new('RGBA',(width,CELL))
    x=0
    for c in value:
        mask,advance=glyph(c)
        if keyline:
            tile=ImageChops.multiply(outline(mask),Image.new('RGBA',mask.size,ink))
        else:
            tile=Image.new('RGBA',mask.size);tile.paste(ink,mask=mask)
        result.alpha_composite(tile,(x,0));x+=advance
    return result

def logo():
    out=Image.new('RGBA',(143,34))
    name=display_word('DEADLANE')
    out.alpha_composite(name,((out.width-name.width)//2,-1))
    pen=40
    for char in 'AFTERSHIFT':
        mask,advance=skeleton(char)
        out.paste((236,202,125,255),(pen,21),mask);pen+=advance
    accent=ImageDraw.Draw(out)
    for x in (5,12,19,26):accent.polygon([(x+3,24),(x+7,24),(x+3,29),(x,29)],fill=(240,119,57))
    accent.line((115,27,136,27),fill=(67,167,176),width=2)
    out.save(ART/'ironLogo.png')

# Compact engraving for the five scale marks. The liner, needle and digital display share
# a pivot at (48, 32) and the same 175 to 5 degree sweep.
ENGRAVED = {
    '0':('111','101','101','101','111'), '1':('010','110','010','010','111'),
    '2':('111','001','111','100','111'), '4':('101','101','111','001','001'),
    '6':('110','100','111','101','111'), '8':('111','101','111','101','111'),
}

def dial():
    im=Image.new('RGBA',(94,54));d=ImageDraw.Draw(im)
    d.polygon([(0,52),(0,29),(6,29),(10,14),(22,4),(36,0),(74,0),(88,9),(93,19),(93,53)],fill=(22,26,33),outline=(88,97,102))
    d.line([(1,29),(7,29),(11,14),(22,5),(37,1),(74,1),(87,10)],fill=(196,199,183))
    d.polygon([(9,32),(14,16),(26,8),(39,3),(70,3),(84,14),(89,32)],fill=(26,37,44))
    for i in range(25):
        a=math.radians(175-i*170/24);outer=24;inner=outer-(4 if i%6==0 else 2)
        color=(238,100,68) if i>=19 else (78,183,191) if i>=13 else (205,210,187)
        d.line((round(48+outer*math.cos(a)),round(32-outer*math.sin(a)),
                round(48+inner*math.cos(a)),round(32-inner*math.sin(a))),fill=color)
    for label,cx,cy in [('0',15,28),('60',23,13),('120',48,5),('180',74,13),('240',84,28)]:
        left=cx-(4*len(label)-1)//2;top=cy-2
        for n,char in enumerate(label):
            for y,row in enumerate(ENGRAVED[char]):
                for x,bit in enumerate(row):
                    if bit=='1':d.point((left+n*4+x,top+y),fill=(245,228,185))
    d.rectangle((2,34,91,52),fill=(11,17,23))
    d.line((3,33,90,33),fill=(114,122,128));d.line((5,51,86,51),fill=(48,105,113))
    panel=Image.new('RGBA',(114,57))
    panel.alpha_composite(im,(10,0))
    bezel=ImageDraw.Draw(panel)
    bezel.polygon([(0,36),(3,33),(110,33),(113,36),(113,54),(111,56),(2,56),(0,54)],
                  fill=(22,26,33),outline=(88,97,102))
    bezel.line([(1,36),(4,34),(109,34)],fill=(141,153,156))
    bezel.rectangle((3,35,110,54),fill=(11,17,23))
    bezel.line((5,55,108,55),fill=(48,105,113))
    panel.save(ART/'ironDial.png')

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

def verify():
    printable={chr(n) for n in range(32,127)}
    assert printable <= set(REPERTOIRE)
    assert all(not 0xac00<=ord(c)<=0xd7a3 for c in REPERTOIRE)
    assert len({glyph(c)[1] for c in DIGITS})==1
    for a,b in [('0','O'),('1','I'),('1','l'),('I','l'),('5','S'),('8','B')]:
        assert glyph(a)[0].tobytes()!=glyph(b)[0].tobytes()
    for cell,letter,paint,atlas_name,metrics_name in (
        (CELL,glyph,outline,'ironType','ironMetrics'),
        (DISPLAY_CELL,display_glyph,steel,'ironDisplay','ironDisplayMetrics')
    ):
        meta=(ART/(metrics_name+'.bytes')).read_bytes()
        with Image.open(ART/(atlas_name+'.png')) as atlas:
            assert atlas.size==(cell*COLUMNS,cell*math.ceil(len(REPERTOIRE)/COLUMNS))
            assert list(struct.iter_unpack('<HB',meta))==[(ord(c),letter(c)[1]) for c in REPERTOIRE]
            for i,c in enumerate(REPERTOIRE):
                x=i%COLUMNS*cell;y=i//COLUMNS*cell
                mask,_=letter(c)
                assert atlas.crop((x,y,x+cell,y+cell)).tobytes()==paint(mask).tobytes()
                assert c==' ' or mask.getbbox()
            for a,b in [('0','O'),('1','I'),('1','l'),('I','l'),('5','S'),('8','B'),('0','8')]:
                assert letter(a)[0].tobytes()!=letter(b)[0].tobytes()
            assert len({letter(c)[1] for c in DIGITS})==1
    assert len({display_word(value).width for value in ('00:00','09:58','10:00')})==1
    for char in '08abdgopq':
        counters=glyph(char)[0].copy()
        ImageDraw.floodfill(counters,(0,0),64)
        holes=0
        for y in range(CELL):
            for x in range(CELL):
                if counters.getpixel((x,y))==0:
                    holes+=1
                    ImageDraw.floodfill(counters,(x,y),64)
        assert holes==(2 if char=='8' else 1),(char,holes)
    left,_,right,_=glyph('4')[0].crop((0,6,CELL,7)).getbbox()
    assert right-left==7
    for value in ['00:00','09:58','10:00']:
        assert word(value).width==word('88:88').width
    for value in ['000','084','240']:
        assert word(value).width==3*DIGIT_ADVANCE

def web_font(cell,letter,family):
    from fontTools.fontBuilder import FontBuilder
    from fontTools.pens.ttGlyphPen import TTGlyphPen
    from fontTools.pens.pointInsidePen import PointInsidePen
    from fontTools.ttLib import TTFont

    # At 16 CSS pixels, each design pixel equals one browser pixel. Trace only the outside
    # edges of filled squares so touching pixels share a silhouette at fractional sizes.
    baseline=11 if cell==CELL else 20
    cap=9 if cell==CELL else 18
    unit=1024//cell
    names={ord(c):f'uni{ord(c):04X}' for c in REPERTOIRE}
    order=['.notdef',*names.values()]
    outlines={};metrics={}
    for name,char in zip(order,['?',*REPERTOIRE]):
        mask,advance=letter(char);edges={}
        for y in range(cell):
            for x in range(cell):
                if not mask.getpixel((x,y)):continue
                corners=((x,y),(x+1,y),(x+1,y+1),(x,y+1))
                for a,b in zip(corners,corners[1:]+corners[:1]):
                    if (b,a) in edges:del edges[b,a]
                    else:edges[a,b]=True
        outgoing={}
        for a,b in edges:outgoing.setdefault(a,set()).add(b)
        pen=TTGlyphPen(None)
        while outgoing:
            start=min(outgoing);current=start;previous=(start[0],start[1]-1)
            pen.moveTo((start[0]*unit,(baseline-start[1])*unit))
            while True:
                dx,dy=current[0]-previous[0],current[1]-previous[1]
                # Prefer the right turn where two islands meet at just one diagonal corner.
                directions=((-dy,dx),(dx,dy),(dy,-dx),(-dx,-dy))
                target=next((current[0]+u,current[1]+v) for u,v in directions
                            if (current[0]+u,current[1]+v) in outgoing[current])
                outgoing[current].remove(target)
                if not outgoing[current]:del outgoing[current]
                if target==start:break
                pen.lineTo((target[0]*unit,(baseline-target[1])*unit))
                previous,current=current,target
            pen.closePath()
        outlines[name]=pen.glyph()
        bounds=mask.getbbox();metrics[name]=(advance*unit,(bounds[0] if bounds else 0)*unit)

    fb=FontBuilder(cell*unit,isTTF=True)
    fb.setupGlyphOrder(order);fb.setupCharacterMap(names);fb.setupGlyf(outlines)
    fb.setupHorizontalMetrics(metrics);fb.setupHorizontalHeader(ascent=baseline*unit,descent=-(cell-baseline)*unit)
    compact=family.replace(' ','')
    fb.setupNameTable({'familyName':family,'styleName':'Regular','psName':compact+'-Regular',
                       'fullName':family+' Regular','uniqueFontIdentifier':'Deadlane-'+compact+'-1.000',
                       'version':'Version 1.000','copyright':'Original lettering for DEADLANE Aftershift.'})
    descent=cell-baseline
    fb.setupOS2(sTypoAscender=baseline*unit,sTypoDescender=-descent*unit,sTypoLineGap=0,
                usWinAscent=baseline*unit,usWinDescent=descent*unit,sxHeight=(cap*2//3)*unit,sCapHeight=cap*unit)
    fb.setupPost();fb.setupMaxp()
    fb.font['head'].created=fb.font['head'].modified=2082844800
    fb.font.recalcTimestamp=False;fb.font.flavor='woff'
    output=SOURCE.parent/'Steam'/'LocalAudio'/(compact+'.woff')
    output.parent.mkdir(parents=True,exist_ok=True);fb.save(output)

    with TTFont(output) as saved:
        assert saved.flavor=='woff' and saved.getBestCmap()==names
        glyphs=saved.getGlyphSet()
        for char in REPERTOIRE:
            name=names[ord(char)];mask,advance=letter(char)
            assert saved['hmtx'][name][0]==advance*unit
            for y in range(cell):
                for x in range(cell):
                    point=((x+.5)*unit,(baseline-y-.5)*unit)
                    inside=PointInsidePen(glyphs,point);glyphs[name].draw(inside)
                    assert inside.getResult()==bool(mask.getpixel((x,y))),(char,x,y)

def proof():
    import io
    import fitz
    doc=fitz.open();page=doc.new_page(width=595,height=842)
    paper=(.975,.965,.925);ink=(.09,.15,.16);mid=(.29,.37,.37);accent=(.66,.25,.10)
    page.draw_rect(page.rect,color=None,fill=paper)
    def label(x,y,text,size=10,color=mid,bold=False):
        page.insert_text((x,y),text,fontsize=size,fontname='hebo' if bold else 'helv',color=color)
    def lettering(x,y,text,scale,color=ink):
        pen=x;shape=page.new_shape()
        for char in text:
            mask,advance=glyph(char)
            for yy in range(CELL):
                start=None
                for xx in range(CELL+1):
                    on=xx<CELL and mask.getpixel((xx,yy))
                    if on and start is None:start=xx
                    if not on and start is not None:
                        shape.draw_rect(fitz.Rect(pen+start*scale,y+yy*scale,pen+xx*scale,y+(yy+1)*scale))
                        start=None
            pen+=advance*scale
        shape.finish(color=None,fill=color);shape.commit()
    def rule(y):
        page.draw_line((40,y),(555,y),color=(.71,.75,.70),width=.6)
    def specimen(x,y,value,scale,face=display_word):
        image=face(value)
        buffer=io.BytesIO()
        image.resize((image.width*4,image.height*4),Image.Resampling.NEAREST).save(buffer,format='PNG')
        page.insert_image(fitz.Rect(x,y,x+image.width*scale,y+image.height*scale),stream=buffer.getvalue())
    label(40,42,'DEADLANE  /  AFTERSHIFT',9,accent,True)
    label(447,42,'TYPE SPECIMEN',9,mid,True)
    specimen(38,52,'RELAY PLATE',2.60)
    label(40,133,'Two original bitmap cuts for the garage and dashboard.',12)
    rule(149);label(40,173,'DISPLAY  /  UPPER AND LOWER CASE',9,accent,True)
    specimen(39,183,'ABCDEFGHIJKLMNOPQRSTUVWXYZ',1.17)
    specimen(39,224,'abcdefghijklmnopqrstuvwxyz',1.17)
    rule(275);label(40,299,'DISPLAY  /  TABULAR FIGURES',9,accent,True)
    specimen(38,309,DIGITS,2.85)
    label(40,393,'The zero has a long counter. The one carries a rising flag and a wide foot.')
    specimen(39,404,'0 O o    1 I l    5 S s    8 B',1.25)
    rule(459);label(40,484,'PUNCTUATION AND DIRECTIONS',9,accent,True)
    import string
    lettering(39,493,string.punctuation,1.95)
    lettering(39,531,''.join(c for c in SYMBOLS if ord(c)>126),1.88)
    rule(580);label(40,604,'NATIVE GRID',9,accent,True)
    label(40,623,'One point per game pixel at actual print size. The two cuts share the native game grid.',10)
    page.draw_rect(fitz.Rect(40,646,555,785),color=None,fill=(.077,.108,.13))
    ivory=(.97,.91,.74);aqua=(.47,.82,.84)
    lettering(55,658,'AFTERSHIFT / NIGHT RUN',1,aqua)
    specimen(55,684,'09:58',1);lettering(55,717,'Time remaining',1,ivory)
    specimen(185,684,'084',1);lettering(185,717,'D3   km/h',1,ivory)
    lettering(55,748,'Brake  /  Drift  /  Boost',1,aqua)
    with Image.open(ART/'ironDial.png') as dial,Image.open(ART/'ironHands.png') as hands:
        gauge=dial.convert('RGBA');n=21;left=n%8*57;top=n//8*30
        gauge.alpha_composite(hands.crop((left,top,left+57,top+30)),(30,4))
        gauge.alpha_composite(word('D3',(248,197,100,255)),(4,36))
        unit=word('km/h',(173,193,193,255))
        unit_x=gauge.width-3-unit.width
        speed_x=(4+word('D1').width+unit_x-3*DISPLAY_ADVANCE)//2
        gauge.alpha_composite(display_word('084'),(speed_x,31))
        gauge.alpha_composite(unit,(unit_x,36))
        buffer=io.BytesIO();gauge.save(buffer,format='PNG')
        page.insert_image(fitz.Rect(339,663,544.2,765.6),stream=buffer.getvalue())
    label(40,816,'Original lettering and instrument art for DEADLANE Aftershift.',9,mid)
    page=doc.new_page(width=595,height=842)
    page.draw_rect(page.rect,color=None,fill=paper)
    label(40,42,'DEADLANE  /  AFTERSHIFT',9,accent,True)
    label(438,42,'SMALL OPTICAL CUT',9,mid,True)
    specimen(39,57,'Relay Plate',2.60)
    label(40,139,'Hand-fitted small lettering for the garage and moving dashboard.',12)
    rule(165);label(40,192,'SMALL CUT  /  ALPHABET',9,accent,True)
    page.draw_rect(fitz.Rect(40,207,555,327),color=None,fill=(.12,.16,.19))
    specimen(52,218,'ABCDEFGHIJKLMNOPQRSTUVWXYZ',2.20,word)
    specimen(52,269,'abcdefghijklmnopqrstuvwxyz',2.36,word)
    rule(352);label(40,378,'READOUTS  /  EIGHT-PIXEL TABULAR FIGURES',9,accent,True)
    page.draw_rect(fitz.Rect(40,394,555,549),color=None,fill=(.12,.16,.19))
    specimen(52,405,DIGITS,3.60,word)
    specimen(52,474,'Kills 3   Hull 92   Nitro 65',2.50,word)
    rule(577);label(40,603,'BOTH CUTS  /  NATIVE GRID',9,accent,True)
    label(40,623,'One point per game pixel at actual print size.',10)
    page.draw_rect(fitz.Rect(40,643,555,777),color=None,fill=(.077,.108,.13))
    specimen(55,655,'098',1)
    specimen(115,658,'km/h',1,word)
    specimen(55,697,'Drive    Select vehicle    Controls',1,word)
    specimen(55,731,'W Accelerate    A D Steer    Shift Boost',1,word)
    label(40,816,'Relay Plate and Relay Plate Display. Original lettering for DEADLANE Aftershift.',9,mid)
    doc.move_page(1,0)
    doc.set_metadata({'title':'Relay Plate | DEADLANE type specimen','author':'DEADLANE Aftershift'})
    file=SOURCE/'RelayPlate-Proof.pdf'
    doc.save(file,garbage=4,deflate=True,no_new_id=True);doc.close()
    with fitz.open(file) as printed:
        printed[0].get_pixmap(matrix=fitz.Matrix(2,2),alpha=False).save(SOURCE/'RelayPlate-Proof.png')

if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--proof',action='store_true',help='Also produce the printable PDF specimen (requires PyMuPDF).')
    parser.add_argument('--web-font',action='store_true',help='Also export and verify the WOFF for the local sound library (requires fontTools).')
    options=parser.parse_args()
    build_type();logo();dial();selector();verify()
    if options.proof:proof()
    if options.web_font:
        web_font(CELL,glyph,'Relay Plate')
        web_font(DISPLAY_CELL,display_glyph,'Relay Plate Display')

