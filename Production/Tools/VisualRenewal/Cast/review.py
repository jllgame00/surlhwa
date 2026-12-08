"""Make review plates from transparent outputs. Current art is used only for comparison."""
from pathlib import Path
import json
import math
from PIL import Image, ImageChops, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
PRODUCTION = HERE.parents[2]
ASSETS = PRODUCTION / "Unity/Assets/Surlhwa"
OUT = PRODUCTION / "Validation/PixelCoreV0/Cast"
ATLAS = Image.open(ASSETS / "VisualRenewalV0/Cast/CastStudy.png").convert("RGBA")
NAMES = ("Bartender", "Little Prince", "Winter visitor")
POSES = ("Stand", "Quarter", "Side", "Seated", "Breath", "Settle", "Contact A", "Passing", "Contact B")
DIR = "Act1Assets/ProductionArt/"
STAND = [DIR+"BartenderStanding.png", DIR+"PrinceStanding.png", DIR+"OrdinaryCoatStanding.png"]
REST = [DIR+"BartenderListening.png", "Q1Polish/PrinceSideQuarter.png", "QuarterView/OrdinaryBackQuarter.png"]
BG, PANEL, INK, MUTED, LINE, AMBER = "#29272b", "#716764", "#eee4d6", "#c2b6a8", "#59504f", "#e6bb80"


def font(size=15, face="segoeui"):
    path = Path("C:/Windows/Fonts") / (face+".ttf")
    return ImageFont.truetype(str(path), size) if path.exists() else ImageFont.load_default(size)


def text(draw, xy, string, size=15, color=INK, face="segoeui", anchor="la"):
    draw.text(xy, string, fill=color, font=font(size, face), anchor=anchor)


def cell(row, col):
    return ATLAS.crop((96*col, 100*row, 96*(col+1), 100*(row+1)))


def art(path):
    return Image.open(ASSETS/path).convert("RGBA")


def put(im, sprite, center, sole, height=None):
    cut = sprite.crop(sprite.getbbox())
    if height:
        cut = cut.resize((round(cut.width*height/cut.height), height), Image.Resampling.NEAREST)
    im.paste(cut, (round(center-cut.width/2), sole-cut.height), cut)


def plate(height):
    scale=height/720
    def u(n): return round(n*scale)
    im=Image.new("RGB",(u(1280),height),BG)
    d=ImageDraw.Draw(im)
    def label(x,y,s,size=15,color=INK,face="segoeui",anchor="la"):
        text(d,(u(x),u(y)),s,u(size),color,face,anchor)
    label(46,24,"SURLHWA   /   CAST STUDY",15,AMBER,"consolab")
    label(44,48,"Figures at bar distance",41,INK,"georgia")
    label(46,111,"Both figures in a pair share an opaque height. Seated scale follows the accepted Q1 Prince capture.",16,MUTED)
    for member,name in enumerate(NAMES):
        left=45+member*403
        label(left,163,name,25,INK,"georgia")
        for j,caption in enumerate(("CURRENT","PIXELCORE")):
            label(left+92+j*185,214,caption,14,AMBER,"consolab","ma")
        for index,(sample,peer) in enumerate(((STAND[member],0),(REST[member],1 if member==0 else 3))):
            top=244+index*176
            d.rectangle((u(left),u(top),u(left+368),u(top+127)),fill=PANEL)
            d.line((u(left+184),u(top+14),u(left+184),u(top+113)), fill="#857874",width=u(1))
            nativeHeight=100 if index==0 or member==0 else (89 if height==720 else 135/scale)
            for j,spr in enumerate((art(sample),cell(member,peer))):
                put(im,spr,u(left+92+j*185),u(top+114),u(nativeHeight))
            label(left,top+135,"Standing" if index==0 else ("Listening / quarter" if member==0 else "Seated"),15,MUTED)
    d.line((u(45),u(621),u(1235),u(621)),fill=LINE,width=u(1))
    label(46,643,"Standing / 100 px at 720p, 150 px at 1080p.  Seated / 89 px at 720p, 135 px at 1080p.",15,MUTED)
    label(46,672,"Controlled texture comparison. The separate Unity frames retain the room camera, stool and counter.",15,MUTED)
    im.save(OUT/f"comparison-{height}.png")


def native_sheet():
    im=Image.new("RGB",(1028,444),BG); d=ImageDraw.Draw(im)
    text(d,(26,15),"Casting sheet",30,INK,"georgia")
    text(d,(230,32),"NATIVE GRID   /   96 × 100 PX PER CELL",14,AMBER,"consolab")
    for col,name in enumerate(POSES):
        x=137+96*col
        text(d,(x+48,67),name,13,MUTED,anchor="ma")
    for row,name in enumerate(NAMES):
        y=95+row*106
        text(d,(15,y+40),name,17,INK,"georgia")
        for col in range(9):
            x=137+96*col
            d.rectangle((x,y,x+94,y+99),fill=PANEL)
            sprite=cell(row,col)
            im.paste(sprite,(x,y),sprite)
    text(d,(137,419),"Settle = brief blink for readable faces, scarf movement for the visitor.",14,MUTED)
    im.save(OUT/"native-sheet.png")


def crops():
    im=Image.new("RGB",(1280,516),BG); d=ImageDraw.Draw(im)
    text(d,(24,15),"Costume, gaze and seat",32,INK,"georgia")
    text(d,(25,66),"3× nearest-neighbour detail   /   current on left, PixelCore on right",16,MUTED)
    for i,(name,path,col) in enumerate(zip(NAMES,(STAND[0],REST[1],REST[2]),(0,3,3))):
        left=24+i*420
        text(d,(left,108),name,21,INK,"georgia")
        d.rectangle((left,146,left+390,429),fill=PANEL)
        for j,spr in enumerate((art(path),cell(i,col))):
            cut=spr.crop(spr.getbbox())
            cut=cut.resize((cut.width*3,cut.height*3),Image.Resampling.NEAREST)
            center=left+96+j*196
            im.paste(cut,(int(center-cut.width/2),415-cut.height),cut)
        text(d,(left,449),("Waistcoat and rolled sleeve","Scarf, separated hands and knees","Covered face and coat folds")[i],15,MUTED)
    im.save(OUT/"costume-seat-crops.png")


def matched_gait():
    frames = []
    for phase, proposed in enumerate((6, 7, 8, 7)):
        image = Image.new("RGB", (472, 216), BG)
        draw = ImageDraw.Draw(image)
        text(draw, (14, 10), "Arrival poses at matched height", 22, INK, "georgia")
        for column, (name, prefix, actor) in enumerate((("Prince", "Prince", 1), ("Visitor", "OrdinaryCoat", 2))):
            x = 12 + column * 231
            text(draw, (x + 107, 46), name, 16, AMBER, anchor="ma")
            draw.rectangle((x, 74, x + 217, 176), fill=PANEL)
            current_pose = "WalkA" if phase < 2 else "WalkB"
            put(image, art(DIR + prefix + current_pose + ".png"), x + 51, 169, 84)
            put(image, cell(actor, proposed), x + 160, 169, 84)
            text(draw, (x + 51, 184), "Current", 13, MUTED, anchor="ma")
            text(draw, (x + 160, 184), "PixelCore", 13, MUTED, anchor="ma")
        frames.append(image)
    frames[0].save(OUT/"paired-walk.gif", save_all=True, append_images=frames[1:], duration=165, loop=0, disposal=2)


def motion():
    frames=[]
    for tick in range(24):
        i=4 if 8<=tick<13 else 5 if tick==17 else 3
        stride=(6,7,8,7)[(tick//2)%4]
        im=Image.new("RGB",(624,340),BG); d=ImageDraw.Draw(im)
        text(d,(17,12),"Quiet hold and short stride",25,INK,"georgia")
        for m in range(3):
            x=105+171*m
            text(d,(x+48,53),NAMES[m],14,AMBER,"segoeui","ma")
            for row,p in enumerate((i,stride)):
                y=81+row*123
                d.rectangle((x-22,y-2,x+116,y+110),fill=PANEL)
                img=cell(m,p); im.paste(img,(x,y),img)
        text(d,(12,130),"Seated",14,MUTED)
        text(d,(12,257),"Walk",14,MUTED)
        frames.append(im)
    frames[0].save(OUT/"cast-motion.gif",save_all=True,append_images=frames[1:],duration=100,loop=0,disposal=2)
    with Image.open(OUT/"cast-motion.gif") as gif:
        durations=[]
        for k in range(gif.n_frames):
            gif.seek(k); durations.append(gif.info["duration"])
        assert sum(durations)==2400 and gif.info["loop"]==0


def check_atlas_uvs():
    peers=[(0,1,84,47.5,0,84,43.5,9,85),(1,3,100,60,15,76,44.5,9,77),
           (2,3,100,59,15,76,50,9,75)]
    for row,col,height,old_x,old_y,old_h,new_x,new_y,new_h in peers:
        scale=new_h/old_h
        for y in range(height):
            for x in range(96):
                ax=math.floor(col*96+new_x+(x+.5-old_x)*scale)
                ay=299-math.floor((2-row)*100+new_y+(height-y-.5-old_y)*scale)
                px=min(863,max(0,ax)); py=min(299,max(0,ay))
                if ATLAS.getpixel((px,py))[3]:
                    assert px//96==col and py//100==row, "Another cell bleeds into this material"
        x0,y0,x1,y1=cell(row,col).getbbox()
        assert 0<=old_x+(x0-new_x)/scale and old_x+(x1-new_x)/scale<=96
        assert 0<=old_y+(100-y1-new_y)/scale and old_y+(100-y0-new_y)/scale<=height


def unity_detail():
    board=Image.new("RGB",(1200,574),BG); draw=ImageDraw.Draw(board)
    text(draw,(24,16),"At the counter",34,INK,"georgia")
    text(draw,(25,72),"Q1 Unity camera, 720p  /  crops enlarged 2×  /  the same mesh, stool and depth pass in each pair",16,MUTED)
    samples=(("Bartender","prince",(605,251,697,376)),("Little Prince","prince",(475,386,575,500)),
             ("Winter visitor","visitor",(475,386,575,500)))
    for col,(title,actor,box) in enumerate(samples):
        x=24+col*392
        text(draw,(x,120),title,23,INK,"georgia")
        for i,version in enumerate(("current","pixelcore")):
            im=Image.open(OUT/f"unity-{actor}-{version}-1280.png").crop(box)
            im=im.resize((im.width*2,im.height*2),Image.Resampling.NEAREST)
            # A few pixels of unchanged room on either side overlap on the common matte.
            board.paste(im,(x+i*189,192))
            text(draw,(x+i*189,162),version.upper(),14,AMBER,"consolab")
    text(draw,(24,475),"The accepted Prince has a wider scarf and brighter profile. Both proposed boots clear the frame.",16,MUTED)
    text(draw,(24,505),"The visitor’s coat and scarf merge in the proposed back view. The bartender faces away from the guest.",16,MUTED)
    board.save(OUT/"unity-seat-crops.png")
    counts={}
    for w in (1280,1920):
        scale=w/1280
        for actor in ("prince","visitor"):
            actual=[Image.open(OUT/f"unity-{actor}-{version}-{w}.png").convert("RGB") for version in ("current","pixelcore")]
            assert all(im.size==(w,w*9//16) for im in actual)
            diff=ImageChops.difference(*actual)
            masks=diff.split(); delta=ImageChops.lighter(masks[0],ImageChops.lighter(masks[1],masks[2])).point(lambda x:255 if x else 0)
            before=delta.histogram()[255]
            for box in ((478,388,578,500),(601,250,692,386)):
                region=tuple(round(n*scale) for n in box)
                assert delta.crop(region).getbbox(), "Fixture left one actor unchanged"
                ImageDraw.Draw(delta).rectangle(region,fill=0)
            assert delta.getbbox() is None, "Scene outside the two actors differs"
            counts[f"{actor}-{w}"]=before
    (OUT/"capture-checks.json").write_text(json.dumps({"changedPixels":counts,
        "changesOutsideActorRegions":0,"opaqueSamplesFromAdjacentAtlasCells":0,
        "visibleBoundsOutsideProductionTextureFootprint":0},indent=2)+"\n")


if __name__=="__main__":
    OUT.mkdir(exist_ok=True,parents=True)
    native_sheet(); crops(); motion(); matched_gait()
    for height in (720,1080): plate(height)
    check_atlas_uvs()
    if (OUT/"unity-prince-current-1280.png").is_file(): unity_detail()
