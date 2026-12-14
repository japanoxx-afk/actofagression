"""Merge work/tr/*.txt ('# table' then 'index|korean') into translation/ko.tsv, checking placeholders."""
import sys,json,glob,re,os,hashlib
sys.stdout.reconfigure(encoding='utf-8')
d=json.load(open('work/todo.json',encoding='utf-8')); esc=lambda v:v.replace('\\','\\\\').replace('\r','\\r').replace('\n','\\n').replace('\t','\\t')
ph=lambda s:sorted(re.findall(r'#[A-Za-z]\w*\b(?=[^A-Za-z]|$)|%%|%\d|%[a-zA-Z]|[{}]',re.sub(r'(#[A-Za-z0-9]+)',r'\1 ',s)))
out={}; done={}; bad=0
for f in sorted(glob.glob('work/tr/*.txt')):
    t=None
    for l in open(f,encoding='utf-8'):
        l=l.rstrip('\r\n')
        if l.startswith('# '): t=[r for r in d if r.endswith(l[2:].strip())]; assert len(t)==1,(l,t); t=t[0]; continue
        if not l: continue
        i,ko=l.split('|',1); k,en=d[t][int(i)]; en=esc(en)
        if ph(en)!=ph(ko): print('PLACEHOLDER',f,i,ph(en),ph(ko)); bad+=1; continue
        if en.count('\\n')!=ko.count('\\n'): print('newline',f,i,en.count('\\n'),ko.count('\\n'))
        out[k]=ko; done.setdefault(t,set()).add(int(i))
if os.path.exists('work/extra.txt'):  # English TAB Korean, for strings extract.py takes for unused
    for l in open('work/extra.txt',encoding='utf-8'):
        en,ko=l.rstrip('\r\n').split('\t'); assert ph(en)==ph(ko) and en.count('\\n')==ko.count('\\n'),en
        out[hashlib.sha1(en.replace('\\n','\n').encode('utf-16le')).hexdigest()[:16]]=ko
open('translation/ko.tsv','w',encoding='utf-8',newline='\n').write(''.join(f'{k}\t{v}\n' for k,v in sorted(out.items())))
for t in d:
    n=len(done.get(t,())); 
    if n<len(d[t]): print(f'{t}: {n}/{len(d[t])}')
print('merged',len(out),'of',sum(map(len,d.values())),'bad',bad)
