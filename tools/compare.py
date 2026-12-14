"""Compare the game's built-in Korean tables with English. usage: compare.py <PC data dir> [outdir]"""
import sys,glob,os,re,json,collections
from edat import Edat; import dic
sys.stdout.reconfigure(encoding='utf-8')
R=sys.argv[1]; T=collections.defaultdict(dict)   # rel -> lang -> (build, path, table)
for p in glob.glob(R+'/**/*.dat',recursive=True):
    m=re.findall(r'\d{6,}',os.path.relpath(p,R)); build=m[-1]
    try: a=Edat(p)
    except Exception as e: print('skip',p,e); continue
    for e in a.entries:
        m=re.match(r'pc\\localisation\\(\w+)\\(.*\.dic)$',e[0].lower())
        if m and m[1] in('kor','us'):
            try: t=dic.load(a.read(e))
            except Exception as x: print('bad',p,e[0],x); continue
            T[m[2]].setdefault(m[1],[]).append((build,os.path.relpath(p,R),t))
H=re.compile('[가-힣]')
tot=collections.Counter()
for rel in sorted(T):
    for (b,p,k) in T[rel].get('kor',[]):
        us=[x for x in T[rel].get('us',[]) if x[1]==p]
        u=us[0][2] if us else {}
        if not k and not u: continue
        miss=[h for h in u if h not in k]; same=[h for h in u if h in k and k[h]==u[h] and re.search('[a-zA-Z]{3}',u[h])]
        han=sum(1 for v in k.values() if H.search(v))
        print(f'{rel:45.45} {p:38} us={len(u)} kor={len(k)} hangul={han} missing={len(miss)} same_as_en={len(same)}')
    for (b,p,u) in T[rel].get('us',[]):
        if not any(x[1]==p for x in T[rel].get('kor',[])) and u: print('US ONLY',rel,p,len(u))
