"""Lay out the original exports at their native sizes, plus paired full-resolution Unity evidence."""
from pathlib import Path
import json
from PIL import Image, ImageDraw, ImageFont

here = Path(__file__).resolve().parent
production = here.parents[2]
assets = production / "Unity/Assets/Surlhwa/VisualRenewalV0"
output = production / "Validation/PixelCoreV0/Workbench"
sources = production / "Validation/Evidence"
fontpath = production / "Unity/Assets/Surlhwa/SliceAssets/NotoSansKR-Regular.ttf"
nearest = Image.Resampling.NEAREST


def label(board, xy, message, size=14, color="#e8dbbc"):
    ImageDraw.Draw(board).text(xy, message, font=ImageFont.truetype(str(fontpath), size), fill=color)


def paste(board, path, xy, factor=1):
    art = Image.open(path).convert("RGBA")
    if factor != 1:
        art = art.resize((art.width * factor, art.height * factor), nearest)
    board.paste(art, xy, art)


def plate():
    panel = Image.new("RGB", (960, 660), "#23272a")
    draw = ImageDraw.Draw(panel)
    label(panel, (26, 18), "설화  /  조주 도구와 손기록", 25)
    label(panel, (26, 60), "원본 픽셀 1×    ·    높이와 형태는 실제 도구의 입력 마스크를 유지합니다.", 14, "#b1aa99")
    draw.line((26, 99, 933, 99), fill="#665b4b")
    tools = [("rye_whiskey", "라이 위스키"), ("jigger", "지거"), ("mixing", "믹싱 잔"), ("rocks", "록스 잔"),
             ("cocktail", "칵테일 잔"), ("shaker", "셰이커"), ("spoon", "바 스푼"), ("ice", "얼음"), ("liquid-material", "액체")]
    for i, (name, caption) in enumerate(tools):
        path = assets / "ToolsArt" / (name + ".png")
        im = Image.open(path)
        x = 21 + 102 * i
        paste(panel, path, (x + (95 - im.width) // 2, 227 - im.height))
        label(panel, (x + 7, 242), caption, 14)
    draw.line((26, 280, 933, 280), fill="#665b4b")
    label(panel, (26, 297), "책과 기록지", 18)
    paste(panel, assets / "Interface/ledger.png", (27, 340))
    paste(panel, assets / "Interface/recipe-leaf.png", (322, 348))
    paste(panel, assets / "Interface/rocks-study.png", (387, 380))
    for i, (name, caption) in enumerate([("idle", "기본"), ("focus", "강조"), ("pressed", "누름"), ("selected", "선택"), ("disabled", "비활성")]):
        x = 31 + i * 96
        paste(panel, assets / "Interface" / ("control-" + name + ".png"), (x, 544))
        label(panel, (x, 573), caption, 13)
    label(panel, (546, 297), "작업대  /  배경 발췌 원본 1×", 18)
    counter = Image.open(assets / "ToolsArt/workbench.png")
    panel.paste(counter.crop((50, 20, 438, 180)), (546, 344))
    label(panel, (546, 523), "아이콘", 16)
    for i, name in enumerate(["book", "glass", "turn"]):
        paste(panel, assets / "Interface" / ("icon-" + name + ".png"), (548 + 42 * i, 561), 2)
    label(panel, (26, 619), "조주 중 액면은 실제 용량과 재료로 그립니다. 액체 견본은 재질 비교용입니다.", 14, "#b1aa99")
    panel.save(output / "native-materials.png")


def pair(name, first, second, before_caption, after_caption, size):
    before = Image.open(first).convert("RGB")
    after = Image.open(second).convert("RGB")
    assert before.size == after.size == size, (first, before.size, after.size, size)
    w, h = size
    board = Image.new("RGB", (w * 2, h + 50), "#23272a")
    label(board, (18, 5), before_caption, 19)
    label(board, (w + 18, 5), after_caption, 19)
    board.paste(before, (0, 50)); board.paste(after, (w, 50))
    board.save(output / (name + ".png"), optimize=True)


def comparison(name, paths):
    labels = ["기존 화면", "PixelCore 구성 연구", "Unity 플레이 화면"]
    board = Image.new("RGB",(1920,407),"#23272a")
    for i,(path,caption) in enumerate(zip(paths,labels)):
        frame=Image.open(path).convert("RGB")
        frame.thumbnail((640,360),Image.Resampling.LANCZOS)
        board.paste(frame,(i*640,47))
        label(board,(i*640+18,6),caption,20)
    board.save(output/name)


def composition(width):
    """Compose the editable layout over native PixelCore art before the Unity integration."""
    height = width * 9 // 16
    scale = width / 1280
    original_tools = assets.parent / "BartendingPrototype/Resources/WorkbenchArt"
    campaign = json.loads((production / "Content/Campaign/act7.json").read_text(encoding="utf8"))
    words = {t["id"]:t["value"] for t in campaign["texts"]}
    names = {t["id"]:t["label"] for t in campaign["ingredients"]}
    def pos(x,y):
        return round(x*scale),round(y*scale)
    def stamp(board, folder, key, rect):
        texture = Image.open(folder/(key+".png")).convert("RGBA").resize(pos(rect[2],rect[3]),nearest)
        board.paste(texture,pos(*rect[:2]),texture)
    def word(board, x,y,text,size, color="#efe3c9", anchor="mm"):
        ImageDraw.Draw(board).text(pos(x,y),text,font=ImageFont.truetype(str(fontpath),round(size*scale)),fill=color,anchor=anchor)
    def block(board,x,y,w,h,color):
        ImageDraw.Draw(board).rectangle([pos(x,y),pos(x+w-1,y+h-1)],fill=color)
    interface = assets/"Interface"
    reference = output.parent/"Environment/pixelcore-native.png"
    dialogue = Image.open(reference).convert("RGB").resize((width,height),nearest)
    stamp(dialogue,interface,"cloth-strip",(134,526,1012,166))
    word(dialogue,183,555,"둘째 밤",19,"#e4c193","lm")
    word(dialogue,183,609,words["text_rc1_0381"],25,anchor="lm")
    for x,w,key,icon,state in [(182,122,"도감","book","idle"),(318,133,"조주대","glass","idle"),(944,153,"계속","turn","focus")]:
        stamp(dialogue,interface,"control-"+state,(x,641,w,37));stamp(dialogue,interface,"icon-"+icon,(x+14,652,24,16))
        word(dialogue,x+w/2+12,660,key,18)
    dialogue.save(output/("pixelcore-dialogue-%s.png"%height),optimize=True)

    bench = Image.open(assets/"ToolsArt/workbench.png").convert("RGB").resize((width,height),nearest)
    def tool(key,rect):
        folder=assets/"ToolsArt" if (assets/"ToolsArt"/(key+".png")).exists() else original_tools
        stamp(bench,folder,key,rect)
    block(bench,0,0,1280,78,"#262127");block(bench,0,77,1280,2,"#a88456")
    word(bench,37,17,"설 화    /    S U R L H W A",14,"#e8bd77","lm")
    word(bench,37,50,"자유 조주",30,anchor="lm")
    for x,w,s in [(726,155,"대화로  F1"),(905,124,"레시피 노트"),(1043,77,"설정"),(1134,101,"나가기")]:
        block(bench,x,21,w,38,"#38312e");word(bench,x+w/2,40,s,16)
    tool("ice_bucket",(69,294,135,116));tool("garnish_tray",(1019,333,185,66))
    for i,key in enumerate(["rocks","cocktail","tall","flute"]):tool(key,(1018+57*i,136,42,57))
    for name,x,top,w,caption in [("jigger",341,326,76,"지거"),("mixing",505,274,108,"믹싱 글라스"),("shaker",685,252,108,"셰이커"),("rocks",895,285,108,"서빙 잔")]:
        tool(name,(x-w/2,top,w,420-top));word(bench,x,438,caption,16)
    for name,rect in [("spoon",(539,116,94,69)),("strainer",(414,127,93,62)),("lid",(681,134,74,48)),("scoop",(99,299,85,72)),("tongs",(1160,366,67,39)),("cherry",(1034,320,43,40)),("orange",(1090,320,43,40)),("zest",(1146,320,43,40))]:tool(name,rect)
    block(bench,315,451,52,23,"#242329");word(bench,341,462,"0 ml",15)
    word(bench,139,432,"얼음통",16);word(bench,1115,418,"가니쉬",16)
    for x,w,s in [(1027,95,"완성"),(1138,96,"새 잔")]:block(bench,x,444,w,35,"#3d3531");word(bench,x+w/2,462,s,16)
    block(bench,0,489,1280,231,"#322729");block(bench,0,489,1280,3,"#a77d51")
    word(bench,34,517,"재료 선반",17,"#c4b6a9","lm");word(bench,640,518,"베이스 스피릿",21);word(bench,1228,517,"01  /  04",15,"#e8bd77","rm")
    block(bench,86,658,1108,6,"#a1764f")
    for i,key in enumerate(["whiskey","rye_whiskey","gin","london_dry_gin","vodka"]):
        x=372+i*134;tool(key,(x-30,547,60,112));word(bench,x,687,names[key],15)
    word(bench,46,625,"◀",22);word(bench,1234,625,"▶",22)
    block(bench,412,84,456,29,"#252226");word(bench,640,99,"아래 선반에서 병을 집어 지거 입구로 옮겨 보세요.",15)
    bench.save(output/("pixelcore-workbench-%s.png"%height),optimize=True)


if __name__ == "__main__":
    plate()
    for w, h, archive in [(1280, 720, "final-campaign-media-720-02"), (1920, 1080, "rc-performance-1080-20261121-01")]:
        composition(w)
        run = output / str(h)
        if not (run / "checks.json").exists():
            continue
        frames = {}
        for f in sorted(run.glob("*.png")):
            image = Image.open(f)
            colors = len(image.convert("RGB").getcolors(image.width*image.height))
            assert image.size==(w,h) and colors>1200 and image.getchannel("A").getextrema()==(255,255), f
            frames[f.name]={"size":list(image.size),"distinctRgb":colors,"opaque":True}
        (run/"frame-checks.json").write_text(json.dumps(frames,indent=2),encoding="utf8")
        pair("recipe-%sp" % h, sources / archive / "329-p09-known-0-recipe_test_stir.png", run / "recipe.png",
             "기존 도감  /  설야", "PixelCore 제조 기록지  /  설야", (w,h))
        pair("bench-%sp" % h, run / "workbench-before.png", run / "workbench-after.png",
             "Phase 4E  /  원본 도구", "PixelCore  /  동일 입력과 빈 용기", (w,h))
        comparison("dialogue-review-%s.jpg"%h, [output.parent/"Environment"/("unity-before-dialogue-%s.png"%w),
            output/("pixelcore-dialogue-%s.png"%h),run/"dialogue.png"])
        comparison("workbench-review-%s.jpg"%h, [run/"workbench-before.png",output/("pixelcore-workbench-%s.png"%h),run/"workbench-after.png"])
        if (run/"settled-after.png").exists():
            b=Image.new("RGB",(690,400),"#23272a")
            for i,key in enumerate(["settled-before","settled-after"]):
                frame=Image.open(run/(key+".png"));s=w/1280
                crop=frame.crop(tuple(round(a*s) for a in (288,315,399,478)))
                crop.thumbnail((320,318),nearest)
                if h==720:crop=crop.resize((crop.width*2,crop.height*2),nearest)
                b.paste(crop,(35+i*340,53))
                label(b,(35+i*340,8),["기존 지거","PixelCore 지거"][i],21)
            b.save(output/("settled-jigger-%s.png"%h))
