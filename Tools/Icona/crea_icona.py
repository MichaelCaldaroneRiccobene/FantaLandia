from PIL import Image
W=64
im=Image.new("RGBA",(W,W),(0,0,0,0)); px=im.load()
def put(x,y,c):
    if 0<=x<W and 0<=y<W: px[x,y]=c
def rect(x0,y0,x1,y1,c):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): put(x,y,c)
OUT=(24,14,10,255)
# --- lattine: fila dietro (più in alto, più scura) e fila davanti
CAN_D=(150,156,165,255); CAN_L=(215,220,228,255); CAN_H=(245,248,252,255); RIM=(110,115,125,255); TAB=(170,176,186,255)
def can(cx,top,w,dark=False):
    h=4  # ellisse del coperchio
    body=(120,30,30,255) if not dark else (90,22,22,255)
    for y in range(top, top+14):
        for x in range(cx-w, cx+w+1):
            put(x,y,body)
    # coperchio (ellisse)
    for y in range(top-h, top+h+1):
        for x in range(cx-w, cx+w+1):
            dx=(x-cx)/(w+0.5); dy=(y-top)/(h+0.5)
            if dx*dx+dy*dy<=1:
                put(x,y, CAN_L if not dark else CAN_D)
    for y in range(top-h, top+h+1):
        for x in range(cx-w, cx+w+1):
            dx=(x-cx)/(w+0.5); dy=(y-top)/(h+0.5); r=dx*dx+dy*dy
            if 0.62<r<=1: put(x,y,RIM)
    # linguetta
    rect(cx-1,top-1,cx+2,top,TAB if not dark else RIM); put(cx+3,top,OUT)
    put(cx-w+2,top-2,CAN_H)
    # contorno del corpo
    for y in range(top,top+14): put(cx-w-1,y,OUT); put(cx+w+1,y,OUT)
    for x in range(cx-w, cx+w+1):
        dx=(x-cx)/(w+0.5)
        yy=top-int(round(h*(1-dx*dx)**0.5))-1
        put(x,yy,OUT)
    put(cx-w,top-1,OUT); put(cx+w,top-1,OUT)
for cx in (16,32,48): can(cx-3,17,7,dark=True)   # dietro
# manico di cartone (divisorio centrale con il buco)
CARD=(196,58,40,255); CARD_D=(150,40,30,255); CARD_L=(226,96,66,255)
rect(26,4,38,22,CARD_D); rect(27,5,37,21,CARD)
rect(29,8,35,11,OUT)                     # il buco per le dita
rect(30,9,34,10,(60,14,10,255))
for x in range(26,39): put(x,3,OUT)
for y in range(4,23): put(25,y,OUT); put(39,y,OUT)
rect(27,5,37,5,CARD_L)
for cx in (13,32,51): can(cx,25,8)       # davanti
# confezione davanti
rect(3,32,60,58,CARD)
rect(3,32,60,33,CARD_L)
rect(3,55,60,58,CARD_D)
rect(3,34,4,58,CARD_L); rect(59,34,60,58,CARD_D)
for x in range(2,62): put(x,31,OUT); put(x,59,OUT)
for y in range(31,60): put(2,y,OUT); put(61,y,OUT)
# fascia chiara con il numero
BAND=(240,206,96,255); BAND_D=(200,160,60,255)
rect(6,37,57,53,BAND); rect(6,53,57,53,BAND_D); rect(6,37,57,37,(252,232,150,255))
for x in range(5,59): put(x,36,OUT); put(x,54,OUT)
for y in range(36,55): put(5,y,OUT); put(58,y,OUT)
# "641" in caratteri pixel 3x5 ingranditi x3
FONT={'6':["111","100","111","101","111"],'4':["101","101","111","001","001"],'1':["010","110","010","010","111"]}
s=3; x0=14
INK=(140,26,20,255); INK_D=(70,12,10,255)
for ch in "641":
    g=FONT[ch]
    for r,row in enumerate(g):
        for c,b in enumerate(row):
            if b=="1":
                rect(x0+c*s+1,39+r*s+1,x0+c*s+s,39+r*s+s,INK_D)  # ombra
                rect(x0+c*s,39+r*s,x0+c*s+s-1,39+r*s+s-1,INK)
    x0+=3*s+5
# stelline/goccioline: una schiuma sul bordo
for x,y in ((8,57),(20,57),(44,57),(54,57)): put(x,y,CARD_L)
import os
im.save("icona_64.png")
for n in (1024,512,256,128):
    im.resize((n,n),Image.NEAREST).save(f"icona_{n}.png")
big=Image.new("RGBA",(512,512),(60,70,80,255)); big.alpha_composite(im.resize((512,512),Image.NEAREST)); big.save("anteprima.png")
