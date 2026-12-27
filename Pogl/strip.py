# Unity가 기본으로 넣는 마이크와 카메라 코드를 뗀다. 게임은 둘 다 쓰지 않고, 포글은 마이크를 직접 쓰는 게임을 받지 않는다
import re
D='/home/claude/pogl/site/unity/'
f=D+'haedamho.framework.js';s=open(f,encoding='utf-8').read()
a=s.index('function Microphone_GetMediaStream(');i=s.index('{',a);d=0;j=i
while True:
    d+=(s[j]=='{')-(s[j]=='}');j+=1
    if d==0:break
s=s[:i]+'{return Promise.reject("no microphone")}'+s[j:]
s=s.replace('new MediaRecorder(stream)','null')
s=re.sub(r'navigator\.mediaDevices(?![\w])','undefined',s)
s=s.replace('alert("Web Audio','console.warn("Web Audio')
open(f,'w',encoding='utf-8').write(s)
g=D+'haedamho.loader.js';t=open(g,encoding='utf-8').read();t=t.replace('alert(e)','console.warn(e)');open(g,'w',encoding='utf-8').write(t)
for w in('getUserMedia','navigator.mediaDevices','MediaRecorder','alert('):print(w,s.count(w)+t.count(w))
