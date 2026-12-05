"""第2章の動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
from PIL import Image, ImageDraw, ImageFont
import sys, os
HERE=os.path.dirname(os.path.abspath(__file__))
OUT=sys.argv[1] if len(sys.argv)>1 else os.path.join(HERE,"assets"); W,H=1920,1080
sys.path.insert(0,os.path.join(HERE,"..","..","tools"))
from movie_common import find_font
G="/usr/share/fonts/opentype/ipafont-gothic/ipag.ttf"
if not os.path.exists(G): G=find_font()
def f(s): return ImageFont.truetype(G,s)
BG=(250,248,244); INK=(40,40,48); MUTE=(140,140,150); MB=(70,120,200); PU=(220,110,60); OK=(50,150,80); NG=(200,60,60)
CODEBG=(40,42,54); KW=(198,120,221); TY=(97,175,239); CM=(120,150,120); TX=(230,230,230); ST=(152,195,121)
def new(title=None):
    im=Image.new("RGB",(W,H),BG); d=ImageDraw.Draw(im)
    if title:
        d.rectangle((0,0,W,120),fill=(255,255,255)); d.rectangle((0,116,W,122),fill=PU)
        d.text((80,32),title,font=f(56),fill=INK)
        d.text((W-420,48),"第2章 ピュアクラス",font=f(32),fill=MUTE)
    return im,d
def ctext(d,cx,y,t,font,col=INK):
    d.text((cx-d.textlength(t,font=font)/2,y),t,font=font,fill=col)
def code(d,x,y,w,lines,size=34,hl=None):
    lh=int(size*1.45); h=lh*len(lines)+50
    d.rounded_rectangle((x,y,x+w,y+h),16,fill=CODEBG)
    import re
    kws={"public","class","private","void","new","readonly","struct","int","if","throw","namespace","get","set","using","float"}
    for i,l in enumerate(lines):
        yy=y+25+i*lh
        if hl and i in hl: d.rectangle((x+6,yy-6,x+w-6,yy+lh-10),fill=(70,60,40))
        cx=x+30
        if l.strip().startswith("//"):
            d.text((cx,yy),l,font=f(size),fill=CM); continue
        for tok in re.split(r'(\W)',l):
            col=KW if tok in kws else TY if tok[:1].isupper() else ST if tok.startswith('"') else TX
            d.text((cx,yy),tok,font=f(size),fill=col); cx+=d.textlength(tok,font=f(size))
    return h
SAFE=860  # 字幕より上に収める
# title
im,d=new(); d.rectangle((0,380,W,390),fill=PU)
ctext(d,W/2,230,"新規メンバー研修",f(60),MUTE); ctext(d,W/2,420,"第2章 ピュアクラス",f(110),INK)
ctext(d,W/2,580,"MonoBehaviour を継承しないクラス",f(52),PU); im.save(f"{OUT}/title.png")
# mono vs pure
im,d=new("MonoBehaviour と ピュアクラス")
ctext(d,480,170,"MonoBehaviour",f(44),MB); ctext(d,1440,170,"ピュアクラス",f(44),PU)
code(d,60,240,840,["public class ComboCounterBehaviour","    : MonoBehaviour","{","    private int _count;","    private void Update()","    {","        // Unity が毎フレーム呼ぶ","    }","}"],32)
code(d,1020,240,840,["public class ComboCounter","{","    public int Count { get; private set; }","","    public void Hit()","    {","        Count++;","    }","}"],32)
ctext(d,480,740,"GameObject に付けて Unity が動かす",f(36),MB); ctext(d,1440,740,"new で作って 呼んだ人が動かす",f(36),PU)
im.save(f"{OUT}/mono_vs_pure_code.png")
# why
im,d=new("なぜピュアクラスを使うのか")
items=[("1","Unity なしで動作を確かめられる","シーンを開いて Play しなくても、テストで確かめられる"),("2","動く順番がはっきりする","Awake と Start のどちらが先か、で悩まない"),("3","仕様変更に強い","見た目が変わっても、ルールのクラスは触らない"),("4","大人数で分担しやすい","ルールを書く人と画面を作る人が別のファイルを触れる")]
for i,(n,a,b) in enumerate(items):
    y=180+i*165; d.ellipse((120,y,220,y+100),fill=PU); ctext(d,170,y+22,n,f(52),(255,255,255))
    d.text((260,y+2),a,font=f(50),fill=INK); d.text((262,y+68),b,font=f(34),fill=MUTE)
im.save(f"{OUT}/why_pure.png")
# rule
im,d=new("このプロジェクトのルール")
layers=[("Domain",True),("Application",True),("Adaptor",True),("View",False),("InfraStructure",False),("Composition",False)]
for i,(n,p) in enumerate(layers):
    x=90+i*295; col=PU if p else MB
    d.rounded_rectangle((x,170,x+270,290),14,fill=(253,240,232) if p else (235,242,252),outline=col,width=4)
    ctext(d,x+135,190,n,f(36),col); ctext(d,x+135,240,"ピュアのみ" if p else "Unity 可",f(28),INK)
d.text((140,360),"✓",font=f(64),fill=OK); d.text((240,368),"using UnityEngine; は書いてよい（Vector3・Mathf など）",font=f(42),fill=INK)
d.text((140,480),"×",font=f(72),fill=NG); d.text((240,488),"ピュア層で MonoBehaviour を継承するのはダメ",font=f(42),fill=INK)
d.rounded_rectangle((140,620,W-140,760),18,fill=(255,255,255),outline=INK,width=3)
ctext(d,W/2,660,"Unity の道具は使ってよい。Unity に動かしてもらうのはダメ",f(46),INK)
im.save(f"{OUT}/rule.png")
# combocount
im,d=new("本物のコード: ComboCount")
d.text((80,150),"Assets/Scripts/Runtime/1.Domain/InGame/Mission/ComboCount.cs（要約）",font=f(30),fill=MUTE)
code(d,80,200,1200,["public readonly struct ComboCount","{","    public ComboCount(int value)","    {","        if (value < 0)","            throw new ArgumentOutOfRangeException(...);","        Value = value;","    }","    public int Value { get; }","}"],32,hl={4,5})
for i,(t,c) in enumerate([("MonoBehaviour を継承していない",PU),("new ComboCount(5) で作れる",PU),("マイナスなら例外",NG),("= コンボ数はマイナスにならない",NG),("画面に出すのは View の役目",MB)]):
    d.text((1330,240+i*100),t,font=f(34),fill=c)
im.save(f"{OUT}/combocount_code.png")
# summary
im,d=new("まとめ: 役割が違う")
for x,col,bg,head,lines in [(100,PU,(253,240,232),"ピュアクラス",["ゲームのルール","計算","データ","層: Domain / Application / Adaptor"]),(1000,MB,(235,242,252),"MonoBehaviour",["画面に出す","入力を受ける","Unity のタイミングで動かす","ピュアクラスを組み立てる","層: View / Composition"])]:
    d.rounded_rectangle((x,170,x+820,760),20,fill=bg,outline=col,width=5); ctext(d,x+410,200,head,f(52),col)
    for i,l in enumerate(lines): d.text((x+70,300+i*85),"・"+l,font=f(40),fill=INK)
im.save(f"{OUT}/summary.png")
# credit
im,d=new(); ctext(d,W/2,300,"ご視聴ありがとうございました",f(72),INK)
ctext(d,W/2,470,"VOICEVOX:四国めたん / VOICEVOX:ずんだもん",f(44),MUTE)
ctext(d,W/2,560,"制作: Symphony Kill Chord 開発チーム",f(36),MUTE); im.save(f"{OUT}/credit.png")
