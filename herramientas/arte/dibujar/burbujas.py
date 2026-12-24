import sys,re
from PIL import Image
p='herramientas/arte/sprites/efectos/iconos.txt'
s=open(p,encoding='utf-8').read().split('\n')
frame=["...xxxxxxxxxx...","..xAAAAAAAAAAx..",".xAAAAAAAAAAAAx.",]+[".xAAAAAAAAAAAAx."]*7+["..xAAAAAAAAAABx.","..xBAAAAAAABBx..","...xxxxAAxxxx...","......xAAx......",".......xx.......","................"]
frame[10]="..xBAAAAAAAABx.."; frame[11]="...xBBBBBBBBx..."
icons={
"burbuja_comida":[ # zanahoria
"........66..",
"......6.76..",
".......66...",
".....uvu6...",
"....uvvu....",
"...uvvu.....",
"..tuvu......",
"..tuu.......",
"..t........."],
"burbuja_agua":[
".....j......",
"....jlj.....",
"....jlj.....",
"...jlllj....",
"..jlnlllj...",
"..jlnlllj...",
"..jlllkkj...",
"...jkkkj....",
"....jjj....."],
"burbuja_juego":[
"....xxxx....",
"...xwwAAx...",
"..xwwwAAAx..",
"..xwwAAkkx..",
"..xAAAkkkx..",
"..xAACkkkx..",
"..xCCCCkkx..",
"...xCCCCx...",
"....xxxx...."],
"burbuja_limpieza":[
".....e......",
"....ege.....",
"....egge....",
"...egffe....",
"..egggffe...",
"..egfffge...",
".eggggfffe..",
".efffffffe..",
"..eeeeeee..."],
"burbuja_enfermo":[
"....5555....",
"....5665....",
".5555665555.",
".5666666665.",
".5666666665.",
".5555665555.",
"....5665....",
"....5555....",
"............"]}
names=list(icons)
rows=[""]*16
for n in names:
    g=[list(r) for r in frame]
    assert all(len(r)==16 for r in g),[(i,len(r)) for i,r in enumerate(g)]
    for y,r in enumerate(icons[n]):
        assert len(r)==12,(n,y,len(r))
        for x,c in enumerate(r):
            if c!='.' : g[y+2][x+2]=c
    for y in range(16): rows[y]+=''.join(g[y])
i=next(k for k,l in enumerate(s) if l.startswith('# cuadros:'))
if 'burbuja_comida' not in s[i]:
    s[i]+=' '+' '.join(names)
    body=[k for k,l in enumerate(s) if l and not l.startswith('#')]
    pad=8-len(names)
    last=body[-1]
    s[last+1:last+1]=[r+'.'*16*pad for r in rows]
    open(p,'w',encoding='utf-8',newline='\n').write('\n'.join(s))
pal={l.split()[0]:l.split()[1] for l in open('herramientas/arte/sprites/paleta.txt',encoding='utf-8') if re.match(r'^\S #',l)}
im=Image.new('RGB',(80,16),(118,176,78))
for y,r in enumerate(rows):
    for x,c in enumerate(r):
        if c!='.': im.putpixel((x,y),tuple(int(pal[c][k:k+2],16) for k in(1,3,5)))
o=Image.new('RGB',(800,240),(118,176,78)); o.paste(im.resize((800,160),0),(0,0)); o.paste(im.resize((320,64),0),(0,168)); o.save(sys.argv[1])
