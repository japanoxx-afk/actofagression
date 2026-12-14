"""List every English string still lacking Korean -> work/todo.txt (git-ignored, contains game text).
usage: extract.py <game>/Data/ACTOFRUSE/PC"""
import sys,glob,os,re,json,zlib,hashlib
from edat import Edat; import dic
sys.stdout.reconfigure(encoding='utf-8')
R=sys.argv[1]
MAIN=['770000508']+'770000515 770000521 770000534 770000543 770000549 770000573 770000594 770000620 770000623 770000646 770000653 770000660 770000668 770000686 770000725 770000734 770000737 770000739 770000792'.split()
CHAINS={'orig':MAIN+['1460061062'],'reboot':MAIN+'260000269 260000282 260000296 260000304 260000335 260000390 260000424 260000426 260000430 780061183 780095208 780095353'.split()}
key=lambda s: hashlib.sha1(s.encode('utf-16le')).hexdigest()[:16]
def tables(build,prev):
    p=f'{R}/{build}/ZZ_Win.dat' if prev is None else f'{R}/{prev}/{build}/ZZ_Win.dat'
    if not os.path.exists(p): return
    a=Edat(p)
    for e in a.entries:
        m=re.match(r'pc\\localisation\\(kor|us)\\(.*\.dic)$',e[0].lower())
        if m and 'unitnames' not in m[2]: yield m[1],m[2],dic.load(a.read(e))
refs=b''
for b in ('780095353','1460061062'):
    a=Edat(f'{R}/{b}/NDF_Win.dat')
    for e in a.entries:
        x=a.read(e); refs+=zlib.decompressobj().decompress(x[44:]) if x[12]&0x80 else x
H=re.compile('[가-힣]'); out={}; skipped=0
for name,ch in CHAINS.items():
    eff={}
    for i,b in enumerate(ch):
        for lang,rel,t in tables(b,ch[i-1] if i else None): eff[(lang,rel)]=t
    for (lang,rel),t in eff.items():
        if lang!='us': continue
        k=eff.get(('kor',rel),{})
        for h,v in t.items():
            if h==1<<63 or not re.search('[A-Za-z]{2}',v) or H.search(k.get(h,'')): continue
            if rel.endswith(('unites.dic','techno.dic')) and h.to_bytes(8,'little') not in refs: skipped+=1; continue
            out.setdefault(key(v),(rel,v))
by={}
for k,(rel,v) in out.items(): by.setdefault(rel,[]).append((k,v))
json.dump(by,open('work/todo.json','w',encoding='utf-8'),ensure_ascii=False)
for r in sorted(by): print(r,len(by[r]),sum(len(v) for _,v in by[r]))
print('total',len(out),sum(len(v) for _,v in out.values()),'skipped unused',skipped)
