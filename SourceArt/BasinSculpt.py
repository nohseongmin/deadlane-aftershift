"""Editable profiles of the five hand-painted desert props, in local metres."""
from pathlib import Path
from math import sin,cos,pi

ROOT=Path(__file__).resolve().parents[1]/"Assets/Resources/DiscModels"


class Sculpt:
    def __init__(self,name):
        self.name=name
        self.data=["o "+name,"s off"]
        self.count=0

    def face(self,vertices,uv,tile):
        indices=[]
        for (x,y,z),(u,v) in zip(vertices,uv):
            col,row=tile
            self.data.extend([f"v {x:.5f} {y:.5f} {z:.5f}",
                f"vt {col*.5+.012+.476*u:.5f} {(.5-row*.5)+.012+.476*v:.5f}"])
            self.count+=1;indices.append(f"{self.count}/{self.count}")
        self.data.append("f "+" ".join(indices))

    def rings(self,profile,tile,sides=7,rotation=0,irregular=0):
        rings=[]
        for x,y,z,rx,rz in profile:
            ring=[]
            for i in range(sides):
                theta=rotation+2*pi*i/sides
                facet=1+irregular*(.65*sin(theta*3+.38)+.35*cos(theta*2+.7))
                ring.append((x+rx*facet*cos(theta),y,z+rz*facet*sin(theta)))
            rings.append(ring)
        ys=[row[1] for row in profile]
        for j in range(len(rings)-1):
            v0=(ys[j]-ys[0])/(ys[-1]-ys[0])
            v1=(ys[j+1]-ys[0])/(ys[-1]-ys[0])
            for i in range(sides):
                n=(i+1)%sides
                # Cacti carry a set of vertical ribs on every facet. Rock beds wrap continuously.
                u0,u1=(i/sides,(i+1)/sides) if tile==(1,0) else ((i%3)/3,(i%3+1)/3)
                self.face([rings[j][i],rings[j+1][i],rings[j+1][n],rings[j][n]],[(u0,v0),(u0,v1),(u1,v1),(u1,v0)],tile)
        for i in range(1,sides-1):
            self.face([rings[-1][0],rings[-1][i+1],rings[-1][i]],[(.4,.9),(.65,.96),(.7,.80)],tile)

    def save(self):
        (ROOT/(self.name+".obj")).write_text("\n".join(self.data)+"\n",encoding="ascii")


def cactus(name,lean):
    s=Sculpt(name);green=(0,0)
    r=.145 if not lean else .115
    bend=-.24 if lean else .045
    s.rings([(0,-.02,0,r*.85,r*.88),(0,.31,0,r,r),(.26*bend,.67,.02,r*1.12,r),
             (bend,1.18,.055,r*.94,r*.87),(bend,1.27,.055,r*.55,r*.57),(bend,1.29,.055,.018,.02)],green,9)
    for direction,y,height,extent in [(-1,.40,.93,.34),(1,.63,1.17,.31)]:
        x=direction*extent + bend*.20
        s.rings([(bend*.2,.96*y,.01,.09,.085),(direction*.18+bend*.2,y+.035,.018,.135,.09),
                 (x,y+.12,.02,.11,.093),(x+direction*.018,height,.035,.078,.070),
                 (x+direction*.018,height+.065,.035,.028,.035)],green,7,.15)
    if not lean:
        s.rings([(.02,.20,.03,.085,.06),(.065,.24,.18,.08,.075),(.075,.38,.24,.065,.065),
                 (.09,.58,.24,.058,.055),(.09,.61,.24,.018,.017)],green,6)
    s.save()


def pear():
    s=Sculpt("desertPear")
    for x,y,z,w,h,tilt in [(0,0,0,.22,.55,.08),(-.14,.24,.07,.19,.42,-.24),(.19,.27,-.03,.19,.46,.18),
                         (-.34,.51,.08,.15,.35,-.14),(.32,.60,0,.14,.32,.13),(.04,.47,.09,.15,.32,-.02)]:
        s.rings([(x,y,z,w*.29,w*.20),(x+tilt*.3,y+h*.29,z,w*.93,w*.42),
                 (x+tilt*.7,y+h*.67,z+.015,w,w*.44),(x+tilt,y+h*.91,z+.02,w*.63,w*.33),
                 (x+tilt,y+h,z+.02,w*.21,w*.19)],(0,1),8,.2)
    s.save()


def stone(name,tall):
    s=Sculpt(name)
    profiles=[
        (0,0,0,.51,.43),(-.04,.13,.015,.58,.44),(-.08,.28,.025,.53,.41),
        (-.14,.32,0,.47,.38),(-.12,.34,.025,.50,.39),(-.15,.47,.045,.41,.34),(-.20,.55,.05,.28,.23)]
    if tall:
        profiles=[(0,-.01,0,.44,.35),(-.07,.18,.02,.50,.37),(-.11,.51,.02,.32,.29),
                  (-.14,.6,0,.33,.28),(-.15,.82,0,.25,.20),(-.12,1.02,.03,.21,.17),
                  (-.10,1.1,.04,.25,.19),(-.10,1.25,.04,.18,.14)]
    s.rings(profiles,(1,0),7,.12,.19)
    s.rings([(.27,0,.13,.28,.24),(.27,.12,.13,.31,.25),(.30,.21 if not tall else .45,.14,.23,.16),
             (.34,.28 if not tall else .67,.13,.16,.13)],(1,0),6,.5,.12)
    s.save()


def fittings():
    def box(s,x,y,z,w,h,d,tile,front=None):
        a=(x-w/2,y,z-d/2);b=(x+w/2,y,z-d/2);c=(x+w/2,y,z+d/2);e=(x-w/2,y,z+d/2)
        high=lambda p:(p[0],p[1]+h,p[2])
        uv=[(0,0),(0,1),(1,1),(1,0)]
        for left,right,skin in [(a,b,front or tile),(b,c,tile),(c,e,front or tile),(e,a,tile)]:
            s.face([left,high(left),high(right),right],uv,skin)
        s.face([high(a),high(e),high(c),high(b)],uv,tile)
    s=Sculpt("portSignal")
    box(s,0,0,0,.33,.25,.31,(1,1))
    s.rings([(0,.20,0,.11,.11),(0,.30,0,.075,.075),(0,2.89,0,.064,.064)],(0,1),6)
    box(s,.10,1.88,0,.62,.89,.28,(1,1),(0,0))
    for y in (2.17,2.46,2.76):box(s,.1,y,-.18,.64,.042,.26,(0,1))
    box(s,0,2.9,0,.95,.13,.21,(0,1))
    s.save()
    s=Sculpt("portBarricade")
    for x in (-.72,.72):
        box(s,x,0,0,.44,.12,.53,(0,1));box(s,x,.09,0,.15,.76,.13,(0,1))
    box(s,0,.27,0,1.93,.30,.22,(1,1),(1,0))
    box(s,0,.68,0,2.07,.38,.23,(1,1),(1,0))
    s.save()


def exchange():
    s=Sculpt("machine")
    screen,side,back,badge=(0,0),(1,0),(0,1),(1,1)
    uv=((0,0),(0,1),(1,1),(1,0))
    edge_uv=((.04,.03),(.04,.07),(.19,.07),(.19,.03))

    def housing(profiles,skins):
        rings=[]
        for x,y,z,w,d in profiles:
            rings.append([(x-w/2,y,z-d/2),(x+w/2,y,z-d/2),(x+w/2,y,z+d/2),(x-w/2,y,z+d/2)])
        for a,b in zip(rings,rings[1:]):
            for i in range(4):
                n=(i+1)%4
                trim=b[i][1]-a[i][1]<.17 or abs(a[n][0]-a[i][0])+abs(a[n][2]-a[i][2])<.25
                s.face([a[i],b[i],b[n],a[n]],edge_uv if trim else uv,skins[i])
        s.face(rings[-1][::-1],edge_uv,back)
        s.face(rings[0],edge_uv,back)

    # Chamfered pedestal and a cabinet that slopes towards the customer.
    housing([(0,0,.03,1.14,.93),(0,.13,.03,1.36,1.04),(0,.22,.03,1.24,.98)],(back,side,back,side))
    housing([(0,.19,.03,1.09,.83),(.025,.45,.02,1.17,.92),(.035,1.43,.10,1.08,.81),
             (.03,1.79,.16,.90,.64)],(back,side,back,side))
    # Inset monitor and projecting sunhood read in profile; key return chute sits below it.
    housing([(-.08,.90,-.395,.73,.16),(-.08,1.50,-.345,.74,.18)],(screen,back,back,back))
    housing([(-.08,1.49,-.414,.84,.31),(-.08,1.58,-.40,.94,.40),
             (-.08,1.64,-.34,.81,.25)],(back,side,back,side))
    housing([(-.12,.44,-.455,.65,.22),(-.12,.60,-.49,.73,.34),(-.12,.67,-.43,.61,.21)],(back,side,back,side))
    housing([(.44,.88,-.27,.26,.24),(.47,1.32,-.21,.23,.24)],(side,back,back,back))
    # Offset service handle, exposed rear cooling bank, and two asymmetric marquee brackets.
    for x in (-.58,.58):
        housing([(x,.92,.02,.14,.13),(x*1.13,1.01,.02,.14,.13),
                 (x*1.13,1.35,.02,.13,.13),(x,1.42,.02,.13,.13)],(back,side,back,side))
    housing([(0,.68,.53,.81,.17),(0,1.36,.48,.80,.18)],(back,side,back,side))
    for x,h in [(-.35,2.12),(.19,2.23)]:
        housing([(x,1.60,.15,.09,.13),(x+.06,h,.16,.09,.13)],(side,back,side,back))
    # A double-sided cut-corner trade-token blade slants upward from the post.
    outline=[(-.57,1.99),(-.47,2.42),(.45,2.63),(.66,2.48),(.58,2.16),(-.36,1.92)]
    front=[(x,y,-.065+.13*(y-2)) for x,y in outline]
    rear=[(x,y,z+.17) for x,y,z in front]
    tex=[((x+.57)/1.23,(y-1.92)/.71) for x,y in outline]
    for i in range(1,len(front)-1):
        s.face([front[0],front[i],front[i+1]],[tex[0],tex[i],tex[i+1]],badge)
        s.face([rear[0],rear[i+1],rear[i]],[tex[0],tex[i+1],tex[i]],badge)
    for i in range(len(outline)):
        n=(i+1)%len(outline);s.face([front[i],rear[i],rear[n],front[n]],edge_uv,back)
    s.save()


if __name__=="__main__":
    cactus("desertSaguaro",False);cactus("desertLean",True);pear()
    stone("desertBoulder",False);stone("desertSpire",True)
    fittings()
    exchange()
