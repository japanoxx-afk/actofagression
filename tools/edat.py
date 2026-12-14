"""Eugen Systems EDAT v2 archive reader."""
import struct
class Edat:
    def __init__(s, path):
        s.path=str(path); s.f=open(path,'rb'); h=s.f.read(0x31)
        if h[:4]!=b'edat': raise ValueError('not edat: '+s.path)
        s.version=struct.unpack_from('<I',h,4)[0]
        s.dict_off,s.dict_len,s.file_off,s.file_len=struct.unpack_from('<IIII',h,0x19)
        s.f.seek(s.dict_off); s.d=s.f.read(s.dict_len); s.entries=[]; s._parse()
    def _parse(s):
        d=s.d; pos=0; stack=[]   # (end, prefixlen)
        prefix=''
        if d[:1]==b'\x0a': pos=10     # v2 dictionary preamble
        while pos+8<=len(d):
            start=pos; gid,size=struct.unpack_from('<II',d,pos); pos+=8
            meta=None
            if gid==0:
                off,ln=struct.unpack_from('<QQ',d,pos); meta=(pos,off,ln,d[pos+16:pos+32]); pos+=32
            e=d.index(b'\0',pos); name=d[pos:e].decode('latin1'); pos=e+1
            if (e-pos+1+len(name))%2==0 and False: pass
            if len(name)%2==0: pos+=1
            if gid==0:
                s.entries.append((prefix+name,)+meta)
                # size==0 => last sibling in its directory
                if size==0:
                    while stack:
                        last,pl=stack.pop(); prefix=prefix[:pl]
                        if not last: break
            else:
                stack.append((size==0,len(prefix))); prefix+=name
    def read(s,e):
        s.f.seek(s.file_off+e[2]); return s.f.read(e[3])
if __name__=='__main__':
    import sys
    for p in sys.argv[1:]:
        a=Edat(p); print('##',p,a.version,hex(a.dict_off),a.dict_len,hex(a.file_off),a.file_len,len(a.entries))
        for e in a.entries: print(e[3],hex(e[2]),e[0])
