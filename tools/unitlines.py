"""Unit texts are templated: list their unique lines, or compose work/tr/09_units.txt from translated lines.
unitlines.py list | unitlines.py build"""
import sys,json,re
sys.stdout.reconfigure(encoding='utf-8')
T='localisation\\unites.dic'; d=json.load(open('work/todo.json',encoding='utf-8'))[T]
U=re.compile(r'^\s*-\s*#styleGreen\{\s*(.+?)\s*\}\s*(?:in |once |$)(.*)$')
lines={}; ups={}; locs={}
def parts(v): return re.split(r'(\r?\n|\\\\)',v.replace('\\\\','\\\\'))
norm=lambda s:re.sub(r'\s+',' ',s.replace('Â','')).strip()
for k,v in d:
    for p in re.split(r'\n|\\',v):
        p=norm(p)
        if not p: continue
        m=re.match(r'^-? ?#styleGreen\{ ?(.+?) ?\} in (.+?)\.*$',p)
        if m: ups.setdefault(m[1],None); locs.setdefault(m[2],None)
        else: lines.setdefault(p,None)
if sys.argv[1]=='list':
    for n,x in (('L',lines),('U',ups),('P',locs)):
        for i,p in enumerate(x): print(f'{n}{i}|{p}')
else:
    tr={}
    for l in open('work/units_ko.txt',encoding='utf-8'):
        if '|' in l: i,t=l.rstrip('\r\n').split('|',1); tr[i]=t
    for n,x in (('L',lines),('U',ups),('P',locs)):
        for i,p in enumerate(x): x[p]=tr.get(f'{n}{i}')
    out=['# '+T]; miss=0
    for idx,(k,v) in enumerate(d):
        res=[]; ch=False; ok=True
        for seg in re.split(r'(\n|\\)',v):
            p=norm(seg)
            if seg in('\n','\\') or not p: res.append('\\n' if seg=='\n' else '\\n' if seg=='\\' else ''); continue
            m=re.match(r'^-? ?#styleGreen\{ ?(.+?) ?\} in (.+?)\.*$',p)
            if m:
                if ups[m[1]] is None or locs[m[2]] is None: ok=False; miss+=1; print('miss',p,file=sys.stderr); res.append(p)
                else: res.append(' - #styleGreen{'+ups[m[1]]+'}: '+locs[m[2]]); ch=True
            elif lines[p] is None or lines[p]=='=': res.append(seg); 
            else: res.append(lines[p]); ch=True
        if ch: out.append(f'{idx}|'+''.join(res))
    open('work/tr/09_units.txt','w',encoding='utf-8').write('\n'.join(out)+'\n'); print('composed',len(out)-1,'missing',miss)
