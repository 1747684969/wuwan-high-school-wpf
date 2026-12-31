"""梧湾高中 / 雨过天青. Original, layered 2D campus illustration.
Python 3.12 + Pillow + NumPy. CPU rasterization. No fonts, external media or GPU.
Run with an unused output path, then review before changing the registry.
"""
import argparse
import math
import random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageColor
import numpy as np

cli = argparse.ArgumentParser()
cli.add_argument('output',type=Path)
cli.add_argument('--seed',type=int,default=9107)
cli.add_argument('--scale',type=int,choices=(1,2,3),default=2)
args=cli.parse_args()
if args.output.exists(): cli.error('Choose an unused output to keep the approved illustration intact.')
S=args.scale
W,H=1920*S,1080*S
rnd=random.Random(args.seed)
U=rnd.uniform
pick=rnd.choice
sin,cos,pi=math.sin,math.cos,math.pi
im=Image.new('RGB',(W,H))
d=ImageDraw.Draw(im,'RGBA')
def at(x,y):return (round(x*S),round(y*S))
def rgb(c):return ImageColor.getrgb('#'+c) if isinstance(c,str) else c
def mix(a,b,f):
    return tuple(round(i+(j-i)*max(0,min(1,f))) for i,j in zip(rgb(a),rgb(b)))
def area(points,c):d.polygon([at(x,y) for x,y in points],fill=rgb(c))
def line(points,c,w=1):d.line([at(x,y) for x,y in points],fill=rgb(c),width=max(1,round(S*w)),joint='curve')
def box(x,y,x2,y2,c):d.rectangle([at(x,y),at(x2,y2)],fill=rgb(c))
def disc(x,y,rx,ry,c):d.ellipse([at(x-rx,y-ry),at(x+rx,y+ry)],fill=rgb(c))
def blend(y0,y1,a,b):
    for n in range(round(y0*S),round(y1*S)):
        d.line([(0,n),(W,n)],fill=mix(a,b,(n/S-y0)/(y1-y0)))
def leaf(x,y,r,t,c):
    a,b=cos(t)*r,sin(t)*r
    area([(x-a,y-b),(x-b*.38-a*.3,y+a*.38-b*.3),(x+a,y+b),(x+b*.36,y-a*.36)],c)
def twig(x,y,r,t,c):
    a,b=cos(t)*r,sin(t)*r
    area([(x,y),(x+a*.32-b*.15,y+b*.32+a*.15),(x+a,y+b),(x+a*.36+b*.21,y+b*.36-a*.21)],c)
blend(0,386,'1171ba','6ed0f6')
blend(386,778,'6ed0f6','fff3cc')
blend(778,1080,'f5e4c7','83abc7')
# Cirrus and fine vapour streak, looking into the morning sun.
for i in range(95):
    x,y=U(20,1860),U(6,560)
    r=U(18,238)
    area([(x,y),(x+0.22*r,y-r*.035),(x+r,y-r*.22),(x+0.52*r,y-r*.078)],(255,253,247,rnd.randrange(7,40)))
line([(385,328),(1473,2)],'e6fbff',1.4)
area([(400,328),(749,215),(1474,2)],(247,253,255,85))
def cumulus(x,y,r):
    # Deep blue shelf, violet bounce, warm broken rim, tiny detached tufts.
    masses=[]
    for i in range(16):
        a=U(-1,1)
        rr=U(.2,.52)*r*(1-.54*abs(a))
        masses.append((x+a*r,y-r*(1-abs(a))*.49+U(-.09,.11)*r,rr))
    for i in range(75):
        a,b,k=pick(masses[:16])
        t=U(-pi,.85)
        masses.append((a+k*cos(t),b+k*sin(t)*.87,k*U(.1,.5)))
    for a,b,k in masses:disc(a,b,k,k*.87,'fffcf2')
    for a,b,k in masses:disc(a+4,b+k*.19,k*.92,k*.76,'e8f8ff')
    for a,b,k in masses:disc(a+10,b+k*.32,k*.83,k*.61,'c4e7fb')
    for i in range(190):
        a,b,k=pick(masses)
        t=U(3.3,5)
        m=U(.03,.36)*k
        disc(a+cos(t)*k,b+sin(t)*k*.78,m*1.26,m,pick(['fffdf2','fffdf5','e7faff']))
    for i in range(46):
        a,b=U(-1.46,1.6)*r+x,y+U(.09,.6)*r
        disc(a,b,r*U(.12,.59),r*U(.004,.035),pick(['bde4f7','edf9ff','fffaf1']))
for x,y,r in [(320,343,285),(670,465,199),(880,435,166),(1660,350,254),(1100,337,231),(978,508,238),(1380,494,172)]:
    cumulus(x,y,r)
# Two ridges and a glinting coastal skyline.
for k,c in enumerate(('9ecbdc','78aec1','5495a1')):
    p=[(x,597+58*k+23*sin(x/85-k)+13*sin(x/32+k)+U(-8,7)) for x in range(-5,1930,7)]
    area(p+[(1925,790),(-5,790)],c)
    if k==0:
        for n in range(80):
            x=U(50,1920);y=U(572,693);w=U(8,31)
            box(x,y,x+w,760,'b3d3e1');box(x,y,x+3,760,'f5f6e6')
            for j in range(9):line([(x+5,y+6*j),(x+w-1,y+6*j)],'8ab5c8',2)
def gull(x,y,s,theta):
    p=[(-1,-.31),(-.64,-.34),(-.32,-.22),(0,-.04),(.28,-.23),(.52,-.31),(1,-.24),(.48,-.19),(0,.18),(-.56,-.18)]
    area([(x+s*(a*cos(theta)-b*sin(theta)),y+s*(a*sin(theta)+b*cos(theta))) for a,b in p],'356086')
for b in [(985,128,15,-.2),(1046,107,10,.1),(1082,159,8,-.26),(1184,111,6,-.05),(907,188,6,-.2)]:gull(*b)
# Converging planes. Horizontal architectural lines meet at one of two vanishing points.
HORIZON=796
def wing(x,y,width,depth,stories,bays,lit=True):
    floor=106
    def xyz(u,v):
        sc=1-depth*u
        return (x+width*u,HORIZON+(y+v-HORIZON)*sc)
    def slab(a,b,t,f,c):area([xyz(a,t),xyz(b,t),xyz(b,f),xyz(a,f)],c)
    def rule(a,b,t,c,w=1):line([xyz(a,t),xyz(b,t)],c,w)
    def col(a,t,b,c,w=1):line([xyz(a,t),xyz(a,b)],c,w)
    wall,sun,deep,edge=('ffe9bc','fffcdf','47778a','fff7d5') if lit else ('b6d4db','d7e6dd','325372','ebf3de')
    end=floor*stories
    slab(0,1,0,end,wall)
    slab(0,1,-27,0,'598fa1')
    for i in range(bays*5+1):col(i/(bays*5),-27,-1,'275973',1)
    for j in (-28,-23,-8,0):rule(0,1,j,deep,2)
    for j in range(stories):
        v=j*floor
        slab(0,1,v,v+floor,wall)
        slab(0,1,v+6,v+25,'96abb6' if lit else '62879d')
        slab(0,1,v+12,v+17,deep)
        for i in range(bays):
            a,b=(i+.11)/bays,(i+.9)/bays
            slab(a,b,v+21,v+83,'29516e')
            for k in range(4):
                q=a+(b-a)*k/4;z=q+(b-a)*.234
                tint=pick(('5197b1','548aa1','4b7c94','3b718e','438ba2','326281'))
                slab(q,z,v+24,v+78,tint)
                slab(q,z,v+25,v+35,'284e6b')
                slab(q,z,v+38,v+56,mix(tint,'b1def0',U(.13,.45)))
                if rnd.random()<.55:
                    area([xyz(q,v+52),xyz(z,v+39),xyz(z,v+63),xyz(q,v+75)],(210,250,250,68))
                if rnd.random()<.31:
                    slab(q,z,v+39,v+76,'b7dedb')
                    for n in range(3):col(q+(z-q)*n/3,v+40,v+75,'86b8c4',1.5)
                col(q,v+22,v+82,'ecf8dc' if lit else '82abbd',2)
            for t in (36,78,82):rule(a,b,v+t,'d1f2df',2)
            slab(i/bays,a,v+9,v+106,sun)
            slab(a,a+.022/bays,v+10,v+105,'6d92a2')
            slab(i/bays,a,v+9,v+25,'b1c7c5')
            slab(a,b,v+85,v+98,'f0cda5' if lit else '94b3c1')
        for i in range(bays*11):col(i/(bays*11),v+63,v+92,deep,.9)
        for t,shade,w in [(63,'254e66',2.5),(62,edge,1),(70,deep,1),(94,deep,3),(101,sun,9),(106,deep,2)]:
            rule(0,1,v+t,shade,w)
        slab(-.005,1.005,v-1,v+5,'006884')
        slab(-.005,1.005,v+5,v+9,'30b3b0')
        rule(0,1,v-2,edge,4)
    rule(0,1,end,deep,6)
    for u in [0,.5,.996]:
        col(u,8,end,'507286',6);col(u,9,end,sun,2)
wing(827,486,-800,.45,3,10,False)
wing(828,486,265,.43,3,4,True)
wing(1452,283,744,.45,5,8,False)
wing(1452,283,-650,.56,5,8,True)
# Clock stairwell, projecting cornices, louvers, antenna, ticking minute marks.
tx=1422
area([(tx-79,197),(tx+66,181),(tx+120,201),(tx+120,810),(tx-79,810)],'ffe9c2')
area([(tx+66,181),(tx+120,201),(tx+120,810),(tx+66,810)],'7aa4b5')
for j in range(3):
    t=175+9*j
    line([(tx-95,t+17),(tx+72,t),(tx+132,t+20)],('fffeed','167a90','214d67')[j],9)
line([(tx+22,183),(tx+22,82)],'436982',3)
line([(tx+19,182),(tx+19,83)],'fff9dc',1.6)
for j in [98,120,128]:
    line([(tx+6,j),(tx+44,j-2)],'376280',1.4)
for j in range(10):
    box(tx+82,233+9*j,tx+109,237+9*j,'345874')
box(tx-66,361,tx+55,792,'477d91')
for j in range(4):
    y=366+j*109
    for i in range(5):
        x=tx-63+23*i
        box(x,y,x+20,y+77,'76b3c3')
        box(x,y+3,x+20,y+31,'355d79')
        area([(x,y+52),(x+20,y+39),(x+20,y+53),(x,y+69)],'a3d7d8')
    box(tx-70,y+82,tx+59,y+104,'f5d0a4')
    box(tx-76,y+80,tx+62,y+88,'fffee6')
for r,c in [(57,'ecbe93'),(54,'184462'),(49,'41a1ab'),(45,'fff7da')]:disc(tx-5,274,r,r,c)
for i in range(60):
    t=i*pi/30
    def clock(r):return (tx-5+r*sin(t),274-r*cos(t))
    line([clock(42),clock(33 if i%5==0 else 39)],'234561',3.2 if i%5==0 else 1)
line([(tx-24,287),(tx-5,274),(tx+22,257)],'133e5a',5)
line([(tx-9,267),(tx+10,305)],'fc634e',1.8)
disc(tx-5,274,4,4,'e94b3c')
# Entrance below the clock.
box(1310,713,1565,810,'28506b')
for x in range(1320,1564,24):box(x,720,x+20,803,'619aaa')
for x in [1304,1331,1499,1544]:box(x,705,x+13,818,'fce7c8')
box(1280,690,1575,715,'224766')
box(1271,683,1581,697,'fff2cd')
box(1272,696,1580,703,'1f9d9e')
for i in range(6):
    y=805+i*5
    box(1280-i*9,y,1575+i*9,y+4,'93b3c0')
    line([(1280-i*9,y),(1575+i*9,y)],'fff5de',2)
# Layered trees use separated underpainting, sun-lit leaf clusters and fine broken edges.
def crown(x,y,r,bloom=False,far=False):
    shade=['174967','19525b','1d6b67','359478','6abe77','c5e985']
    if far:shade=['497491','467f86','568d8a','60a890','8cca96','cde9a5']
    if bloom:shade=['812f56','ac3655','dc4353','f06051','ff9471','ffe19b']
    for i in range(36):
        a,b=U(-1,1),U(-1,1)
        if a*a+b*b>1:continue
        xx=x+a*r; yy=y+b*r*.65
        k=U(.16,.43)*r
        v=min(3,max(0,round(1.3-.9*a-1.6*b+U(-.8,.8))))
        disc(xx,yy,k,k*.72,shade[v])
        for n in range(35):
            t=U(0,pi*2);m=U(.64,1.13)
            leaf(xx+cos(t)*k*m,yy+sin(t)*k*m*.8,U(.045,.23)*k,U(-1.4,1.4),shade[max(0,v+pick([-1,0,0,1]))])
    for i in range(36):
        a,b=U(-1,1),U(-1,1)
        if a*a+b*b>1:continue
        xx=x+a*r;yy=y+b*r*.76;k=U(.06,.29)*r
        v=min(5,max(1,round(2.85-a-1.5*b+U(-1.3,1.3))))
        for n in range(25):
            t=U(0,pi*2);m=U(.12,1.23)
            leaf(xx+cos(t)*k*m,yy+sin(t)*k*m*.65,U(.014,.11)*r,U(-1.45,1.15),shade[min(5,max(0,v+pick([-1,0,0,0,1])))])
def small_tree(x,y,h):
    line([(x,y),(x+3,y-h*.57),(x-9,y-h*.8)],'465566',max(4,h*.045))
    for i in range(5):
        a=x+U(-.3,.31)*h;b=y-U(.6,.97)*h
        line([(x,y-h*.39),(a,b)],'385a67',h*.018)
        crown(a,b,U(.15,.29)*h,far=h<155)
def fleck(x,y,r,c):
    disc(x,y,r*1.4,r,c)
    line([(x-r*4,y),(x+r*4,y)],c,.75)
    line([(x,y-r*6),(x,y+r*6)],c,.8)
def sparkle():
    # Warm air, film halation and a small refracted arc.
    global im,d
    arr=np.asarray(im.resize((1920,1080),Image.Resampling.LANCZOS),dtype=np.float32)
    yy,xx=np.mgrid[:1080,:1920]
    for x,y,r,c in [(662,152,460,(81,45,17)),(746,223,238,(83,60,42)),(798,249,64,(43,36,27)),(947,387,23,(9,23,30)),(1142,538,34,(8,22,16)),(1711,950,96,(41,12,3))]:
        a=np.exp(-((xx-x)**2+(yy-y)**2)/(r*r))
        arr+=a[:,:,None]*np.array(c)
    for i in range(3):
        arr[:,:,i]+=np.exp(-((np.hypot(xx-759,yy-176)-825-i*8)/15)**2)*np.exp(-((xx-1450)/202)**2)*[13,19,15][i]
    bright=Image.fromarray(np.clip((arr-204)*2.5,0,255).astype('uint8'))
    arr+=np.asarray(bright.filter(ImageFilter.GaussianBlur(11)),dtype=float)*.145
    arr+=np.random.default_rng(args.seed).normal(0,1.28,(1080,1920,1))
    return Image.fromarray(np.clip(np.round(arr),0,255).astype('uint8'))
# Wet esplanade, clock reflection, tile joints, sun slots and fine glints.
for x in [807,920,1164,1640,1823]:small_tree(x,820,U(135,218))
for x in list(range(40,1240,38))+list(range(1590,1950,45)):crown(x,796,U(27,64),far=True)
reflection=im.crop((0,535*S,W,819*S)).transpose(Image.Transpose.FLIP_TOP_BOTTOM).resize((W,258*S)).filter(ImageFilter.GaussianBlur(2*S))
blend(822,1080,'ffefcb','a1c2d7')
im.paste(reflection,(0,822*S),Image.new('L',reflection.size,60))
for x in range(-2600,4150,240):
    line([(1360+(x-1360)*.095,823),(x,1080)],(56,103,121,129),1.35)
    line([(1360+(x-1360)*.095,824),(x+4,1080)],(255,255,224,118),1)
for y in [828,834,841,851,867,895,938,1008]:
    line([(0,y),(1920,y)],(56,103,121,119),1)
    line([(0,y+2),(1920,y+2)],(255,255,224,196),1.6)
for i in range(600):
    x,y=U(500,1920),U(825,1080)
    disc(x,y,U(1,55),U(.3,2),pick([(230,255,255,80),(252,245,219,94),(122,182,203,48)]))
for i in range(8):
    x=U(724,1600);y=U(841,1040)
    fleck(x,y,U(1.5,3.5),'fffff4')
for i in range(146):
    x=U(1420,2080);y=U(881,1140);r=U(4,144)
    area([(x-r,y),(x,y-r*.1),(x+r*2,y+r*.02),(x+r,y+r*.15)],(31,77,123,52))
# Metal fence and brick planters.
for sign,lim in [(-1,1145),(1,1613)]:
    end=lim+sign*1050
    for y,off in [(743,-38),(756,-31),(815,8),(835,31)]:
        line([(lim,y),(end,y+off)],'205776',5)
        line([(lim,y-3),(end,y+off-3)],'feefc7',1.8)
    for m in range(55):
        x=lim+sign*m*18
        line([(x,742-m*.67),(x,839+m*.59)],'347480',3.7)
        if m%7==0:
            box(x-15,712-m*.6,x+16,861+m*.74,'eab98c')
            box(x-14,712-m*.6,x+8,861+m*.74,'fff2d5')
            box(x-22,707-m*.6,x+22,721-m*.6,'1c5368')
            box(x-25,706-m*.6,x+23,711-m*.6,'44a9a4')
    for j in range(8):
        x=lim+sign*(70+j*67)
        crown(x,856+j*4,51,False)
        crown(x,846+j*4,24,True)
    area([(lim,861),(end,916),(end,993),(lim,899)],'9cb6ba')
    line([(lim,860),(end,915)],'fff4d1',10)
    line([(lim,896),(end,989)],'235778',5)
# Trunk and broken arcs of scarlet flamboyant flowers.
area([(1925,-30),(1810,161),(1798,398),(1731,717),(1649,966),(1925,995)],'18364c')
for path,wide in [([(1875,968),(1795,636),(1845,343),(1778,143),(1455,33),(1250,-90)],62),
                  ([(1830,454),(1638,269),(1607,60),(1544,-26)],29),
                  ([(1820,385),(1743,195),(1503,104),(1298,94),(1155,0)],20)]:
    line(path,'243f55',wide)
    line([(x-wide*.38,y-2) for x,y in path],'84604d',wide*.16)
for n in range(45):
    x,y=U(1565,2012),U(-145,235)
    if x<1660 and y>120:continue
    crown(x,y,U(69,142),n%4==0)
for n in range(29):
    x=U(1060,1580)
    crown(x,U(-107,44)+(x-1100)*.082,U(46,101),n%3!=0)
for n in range(12):crown(U(1810,2020),U(228,461),U(60,116),n%4==0)
for n in range(16):
    x=U(1440,1980)
    crown(x,1155-(x-1400)*.35,U(83,133),n%3==0)
for n in range(11):
    x=U(355,940)
    crown(x,989+(x-470)*.24,U(84,164),n%4==0)
# Foreground leaf silhouettes and drifting petals.
for i in range(93):
    x,y=U(785,1825),U(68,1060)
    r=U(1.5,5.5)*(1.7 if i%8==0 else 1)
    t=U(-1.8,.71)
    c=pick(['fe724f','f5564e','ffb677','fff5ce'])
    leaf(x,y,r,t,c)
    if i%3==0:leaf(x+1,y-1,r*.58,t-.28,'ffe7b3')
for i in range(62):
    x,y=U(1480,1985),U(1040,1235)
    leaf(x,y,U(25,96),U(-2.65,-.37),pick(['164261','156765','299271','8abb60']))
for i in range(180):
    x,y=U(600,1900),U(120,1070)
    disc(x,y,1.1,1.3,(255,255,229,181))
sparkle().save(args.output,quality=98,subsampling=0,optimize=True)

