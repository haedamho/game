# 모델, 그림, 소리를 웹용으로 꾸린다. 처음 꾸러미(first)와 물고기 하나씩, 수족관
import os,glob,json,struct,gzip,io,subprocess,sys
from PIL import Image
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));from shuffle import segs,fwd
HM='/home/claude/assets/Resources/HM/';HS='/home/claude/assets/Resources/HS/';OUT='/home/claude/pogl/site/'
os.makedirs(OUT+'pack',exist_ok=True);os.makedirs(OUT+'assets',exist_ok=True)
# 면을 줄인 모델(simp.mjs)이 있으면 그것을 쓴다
LESS='/home/claude/pogl/simp/out/'
def src(m): return (LESS if os.path.exists(LESS+m+'.bytes') and '--full' not in sys.argv else HM)+m+'.bytes'
def textures(f):
    b=open(f,'rb').read();o=4;parts=struct.unpack_from('<i',b,o)[0];o+=4;two=b[3]==ord('2');r={}
    for k in range(parts):
        tl=b[o];o+=1;t=b[o:o+tl].decode();o+=tl;c=b[o];o+=1;nv,ni=struct.unpack_from('<ii',b,o);o+=32+nv*(21+(4 if two else 2))+ni*(4 if nv>65535 else 2)
        if tl:r[t]=r.get(t,0)|c
    return r
def pic(t,cut,most):
    i=Image.open(HM+t+'.png');k=min(1,most/max(i.size));
    if k<1:i=i.resize((round(i.size[0]*k),round(i.size[1]*k)),Image.LANCZOS)
    s=io.BytesIO()
    if cut or t in('thumbs','baits'):i.convert('RGBA').quantize(256,method=Image.Quantize.FASTOCTREE,dither=Image.Dither.FLOYDSTEINBERG).save(s,'PNG',optimize=True)
    else:i.convert('RGB').save(s,'JPEG',quality=88,subsampling=0)
    return s.getvalue()
def write(name,items):
    # 모델은 같은 종류의 값끼리 모으고 앞 값과의 차이로 바꿔서 압축이 잘 되게 한다. main.js의 unshuffle이 되돌린다
    head=[];body=[]
    for k,v in items.items():
        if v[:1]==b'\x89' or v[:2]==b'\xff\xd8':head.append([k,len(v)]);body.append(v)
        else:g=segs(v,'_pose' in k);head.append([k,len(v),g]);body.append(fwd(v,g))
    h=json.dumps(head,separators=(',',':')).encode();raw=struct.pack('<I',len(h))+h+b''.join(body);z=gzip.compress(raw,9,mtime=0);open(OUT+'pack/'+name+'.bin','wb').write(z);return len(z)
def items(models,most):
    d={};tx={}
    for m in models:
        d[m]=open(src(m),'rb').read()
        if '_pose' not in m:
            for t,c in textures(src(m)).items():tx[t]=tx.get(t,0)|c
    for t,c in tx.items():d[t]=pic(t,c,2048 if t=='t_b085fd194b' else most)
    return d
allm=[os.path.basename(f)[:-6] for f in glob.glob(HM+'*.bytes')]
fish=sorted(m for m in allm if m.startswith('fish'));sea=['man','rod','bob','isl','gate','rock0','rock1','rock2','rock3','fish02'];pose=sorted(m for m in allm if m.endswith('_pose'));first=sorted(m for m in allm if not m.startswith('fish') and m!='tank' and m not in sea+pose)
d=items(first,1024);d['thumbs']=pic('thumbs',1,2048);d['baits']=pic('baits',1,2048);print('first',write('first',d))
print('pose',write('pose',items(pose,0)));print('sea',write('sea',items(sea,512)));print('tank',write('tank',items(['tank'],1024)))
n=0
for f in fish:
    if f!='fish02':n+=write(f,items([f],512))
print('fish',n,len(fish)-1)
json.dump([f for f in fish if f!='fish02'],open('/home/claude/pogl/fish.json','w'))
# 소리: 계속 도는 짧은 소리는 이음매가 없게 wav, 음악은 mp3
loops={'sea','under','fire','storm','engine','reel'};music={'music','seasong'};rows=[];tot=0
label={'anchor':'닻','bite':'입질','cast':'던지기','catch':'잡았을 때','catch2':'귀한 물고기','close':'닫기','coin':'동전','coins':'동전 여러 개','crash':'암초에 부딪힘','drop':'강화 하락','engine':'배 엔진','fail':'강화 실패','fire':'대장간 불','good':'강화 성공','great':'강화 대성공','gull1':'갈매기 1','gull2':'갈매기 2','gust':'돌풍','hammer':'망치','level':'레벨 오름','lose':'놓침','music':'마을 음악','open':'열기','plop':'퐁당','pop':'뽁','quest':'의뢰 완료','reel':'릴 감기','repair':'수리','sea':'파도','seasong':'바다 음악','sink':'침몰','snap':'줄 끊어짐','splash':'물 튀김','stamp':'도감 도장','storm':'폭풍','tap':'누르기','under':'물속','warp':'항구 도착','wave':'큰 파도','wood':'나무 두드림'}
for f in sorted(glob.glob(HS+'*.*')):
    n=os.path.basename(f)[:-4];ext='wav' if n in loops else 'mp3';o=OUT+'assets/'+n+'.'+ext
    subprocess.run(['ffmpeg','-v','error','-y','-i',f]+(['-ac','1','-ar','24000','-c:a','pcm_s16le'] if ext=='wav' else ['-c:a','libmp3lame','-b:a','80k'])+[o],check=True);tot+=os.path.getsize(o)
    rows.append({'kind':'audio','id':n,'label':label[n],'role':'music' if n in music else 'ambience' if n in loops else 'sfx','prompt':'Fishing game sound: '+n,'url':'assets/'+n+'.'+ext})
print('sound',tot)
json.dump({'version':1,'assets':rows,'palette':[],'tune':[],'objects':[]},open(OUT+'pogl.manifest.json','w'),ensure_ascii=False,indent=1)
