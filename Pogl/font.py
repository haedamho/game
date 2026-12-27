# 웹용 글꼴: 게임 코드에 나오는 글자만 남긴다. 원래 글꼴의 이름은 예약돼 있어서(OFL) 줄인 글꼴에는 다른 이름을 붙인다
import glob,sys
from fontTools import subset
from fontTools.ttLib import TTFont
R='/home/claude/game/'
t=set(chr(i) for i in range(32,127))
for f in glob.glob(R+'Assets/Scripts/**/*.cs',recursive=True):t|=set(open(f,encoding='utf-8').read())
t={c for c in t if ord(c)>=32}
f=TTFont(R+'Assets/Resources/Fonts/NanumGothic-Bold.ttf');cm=f.getBestCmap();miss=[c for c in t if ord(c) not in cm]
o=subset.Options();o.layout_features=[];o.hinting=False;o.name_IDs=['*'];o.notdef_outline=True
s=subset.Subsetter(o);s.populate(text=''.join(t));s.subset(f)
for n in f['name'].names:
    if n.nameID in(1,3,4,6,16):n.string='HaedamWebGothic' if n.nameID!=6 else 'HaedamWebGothic-Bold'
f.save(R+'Pogl/unity/NanumGothic-Bold.ttf');print(len(t),'글자',''.join(miss))
