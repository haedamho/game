import struct,zlib,glob,os
import numpy as np
HM='/home/claude/assets/Resources/HM/'
def segs(b,pose):
    # (바이트 폭, 개수, 앞 값과의 차이를 낼 폭)
    r=[];n=len(b)
    if pose:
        k,nv=struct.unpack_from('<ii',b,4);r.append((1,36,0))
        for _ in range(k): r+= [(6,nv,2),(3,nv,1)]
        return r
    o=4;parts=struct.unpack_from('<i',b,o)[0];r.append((1,8,0));o+=4;o=8;two=b[3]==ord('2')
    for k in range(parts):
        tl=b[o];nv,ni=struct.unpack_from('<ii',b,o+1+tl+1);h=1+tl+1+8+24;r.append((1,h,0));o+=h;w=4 if nv>65535 else 2
        r+=[(6,nv,2),(3,nv,1),(8,nv,4),(4,nv,1),(4 if two else 2,nv,1),(w,ni,w)];o+=nv*(21+(4 if two else 2))+ni*w
    assert o==n;return r
def fwd(b,sg):
    a=np.frombuffer(b,np.uint8);o=0;out=[]
    for st,c,d in sg:
        x=a[o:o+st*c];o+=st*c
        if d==0 or c==0:out.append(x);continue
        t={1:np.uint8,2:'<u2',4:'<u4'}[d];y=x.reshape(c,st).copy().view(t).reshape(c,-1)
        z=y.copy();z[1:]=y[1:]-y[:-1];out.append(z.view(np.uint8).reshape(c,st).T.reshape(-1))
    assert o==len(a),(o,len(a));return np.concatenate(out).tobytes()
if __name__=='__main__':
    A=B=0
    for f in glob.glob(HM+'*.bytes'):
        n=os.path.basename(f)
        if n.startswith('fish') or n=='tank.bytes':continue
        b=open(f,'rb').read()
        try:t=fwd(b,segs(b,'_pose' in n))
        except Exception as e:print(n,e);continue
        x,y=len(zlib.compress(b,9)),len(zlib.compress(t,9));A+=x;B+=y
        if x>150000:print(n,x,y)
    print(A,B)
