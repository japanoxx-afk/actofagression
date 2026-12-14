"""Check patched archives against the originals with the independent Python reader: verify.py <original PC dir> <patched PC dir>"""
import sys,glob,os,hashlib; from edat import Edat; import dic
O,P=sys.argv[1:]; bad=n=ch=ko=0
for p in glob.glob(P+'/**/ZZ_Win.dat',recursive=True):
    a=Edat(os.path.join(O,os.path.relpath(p,P))); b=Edat(p); b.f.seek(0); h=b.f.read(0x41)
    bad+=h[0x31:0x41]!=hashlib.md5(b.d).digest(); bad+=b.file_off+b.file_len!=os.path.getsize(p); bad+=[e[0] for e in a.entries]!=[e[0] for e in b.entries]
    for x,y in zip(a.entries,b.entries):
        n+=1; d=b.read(y); bad+=hashlib.md5(d).digest()!=y[4]; bad+=y[2]%8192!=0
        if x[4]!=y[4]:
            ch+=1; u,v=dic.load(a.read(x)),dic.load(d)
            bad+='\\us\\' not in x[0] or list(u)!=list(v); ko+=sum(u[k]!=v[k] for k in u)
            cs=v.get(1<<63)
            if cs: bad+=bool({c for k,t in v.items() if k!=1<<63 for c in t if c>=' '}-set(cs))
print('entries',n,'changed tables',ch,'changed strings',ko,'problems',bad)
