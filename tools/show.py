"""Print one table of work/todo.json, one escaped string per line: show.py <table> [start] [count]"""
import sys,json
sys.stdout.reconfigure(encoding='utf-8')
d=json.load(open('work/todo.json',encoding='utf-8'))
esc=lambda v:v.replace('\\','\\\\').replace('\r','\\r').replace('\n','\\n').replace('\t','\\t')
for r in d:
    if r.endswith(sys.argv[1]):
        s=int(sys.argv[2]) if len(sys.argv)>2 else 0; c=int(sys.argv[3]) if len(sys.argv)>3 else 9999
        print('#',r,len(d[r])); [print(f'{i}|{esc(v)}') for i,(k,v) in list(enumerate(d[r]))[s:s+c]]
