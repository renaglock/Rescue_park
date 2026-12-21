"""Cobertura de líneas del assembly RescueRanch, como la mide docs/calidad.md.

No cuenta Scripts/Prueba/ ni los MonoBehaviour (lo que solo conecta la escena se revisa con capturas).
Lee los XML de OpenCover que deja el paquete Code Coverage al correr las pruebas con -enableCodeCoverage
(el comando completo está en docs/tandas/reglas.md).

Uso: python herramientas/cobertura.py <carpeta de resultados> [cuántos archivos mostrar]
Muestra los archivos con menos cobertura y al final el total.
"""
import sys,re,glob,os,xml.etree.ElementTree as ET
from collections import defaultdict
root_dir=sys.argv[1]
lines=defaultdict(dict)  # path -> line -> covered
for f in glob.glob(os.path.join(root_dir,'**','*.xml'),recursive=True):
    t=ET.parse(f).getroot()
    for mod in t.iter('Module'):
        files={x.get('uid'):x.get('fullPath') for x in mod.iter('File')}
        for sp in mod.iter('SequencePoint'):
            p=files.get(sp.get('fileid'))
            if not p: continue
            l=int(sp.get('sl')); c=int(sp.get('vc'))>0
            lines[p][l]=lines[p].get(l,False) or c
def glue(p):
    s=open(p,encoding='utf-8').read()
    return re.search(r':\s*MonoBehaviour\b',s) is not None
tot=cov=0; rows=[]
for p,ls in lines.items():
    n=p.replace('\\','/')
    if '/Scripts/Prueba/' in n or glue(p): continue
    a=len(ls); b=sum(ls.values()); tot+=a; cov+=b
    rows.append((b/a if a else 1, a-b, n.split('/Scripts/')[-1], b, a))
for r in sorted(rows)[:int(sys.argv[2]) if len(sys.argv)>2 else 25]: print(f'{r[0]*100:5.1f}% faltan {r[1]:3d}  {r[2]} ({r[3]}/{r[4]})')
print(f'TOTAL {cov}/{tot} = {cov/tot*100:.1f}%')
