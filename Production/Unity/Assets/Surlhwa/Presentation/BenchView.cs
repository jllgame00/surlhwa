using System;
using System.Collections.Generic;
using System.Linq;
using Surlhwa.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Surlhwa.Presentation
{
    internal sealed partial class CampaignBench
    {
        private string landed, landedIn;
        private float landedAt;
        private Vector2 departure;
        private float garnishSide=1;
        private float StirEnergy,ShakeImpact,orbitAngle,shakeVelocity,previousShake;
        private double previousDegrees;
        private string motionTool;
        private int shownRevision=-1;
        private BrewingSession shownBrew;
        private ServiceSnapshot snapshot;
        private readonly Dictionary<string,ContainerReadModel> vessels=new Dictionary<string,ContainerReadModel>();
        private readonly Dictionary<string,BenchBowl> bowls=new Dictionary<string,BenchBowl>();
        private readonly Dictionary<string,Texture2D> outlines=new Dictionary<string,Texture2D>();
        private static Rect R(float x,float y,float w,float h) => new Rect(x,y,w,h);
        private static Color Opacity(Color c,float a) { c.a=a; return c; }

        private readonly List<RawImage> layers=new List<RawImage>();
        private int layer;
        private Vector2 pivot;
        private float rotation;

        private void Draw(Texture2D texture,Rect rect,Color tint)
        {
            if(layer==layers.Count) {
                var node=new GameObject("Workbench layer",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                node.transform.SetParent(tools,false);
                node.raycastTarget=false;
                node.rectTransform.anchorMin=node.rectTransform.anchorMax=Vector2.zero;
                layers.Add(node);
            }
            var image=layers[layer++];
            image.enabled=true;
            var at=rotation==0 ? rect.center : pivot+RotateTool(rect.center-pivot,rotation);
            image.rectTransform.anchoredPosition=new Vector2(at.x,720-at.y);
            image.rectTransform.sizeDelta=rect.size;
            image.rectTransform.localRotation=Quaternion.Euler(0,0,-rotation);
            image.color=tint;
            image.texture=texture;
        }

        private void Paint(Rect rect,Color color)=>Draw(Texture2D.whiteTexture,rect,color);
        private void Img(string key,Rect rect,Color? tint=null)=>Draw(art[key],rect,tint ?? Color.white);
        private static string Amount(decimal ml)=>ml.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" ml";
        internal int MethodIndex=>method;
        internal int ShownLayers=>snapshot?.Layers.Count ?? 0;
        internal decimal ShownServing=>vessels.TryGetValue("serving",out var cup) ? cup.TotalMl : 0;
        private decimal Ml(string key) { CacheModels(); return vessels[key].TotalMl; }
        private void CacheModels()
        {
            if(shownBrew==session.Brew && shownRevision==session.Brew.Revision) return;
            shownBrew=session.Brew; shownRevision=shownBrew.Revision; snapshot=shownBrew.Freeze();
            foreach(var key in Vessels) vessels[key]=shownBrew.Container(Role(key));
        }

        internal void Refresh(bool active)
        {
            if(!active) {
                if(Surface.activeSelf) { Cancel(); Surface.SetActive(false); shownBrew=null; }
                return;
            }
            if(shownBrew!=session.Brew) {
                Cancel(); parked=false; mounted=notice=landed=motionTool=null;
                shakeVelocity=StirEnergy=ShakeImpact=0; garnishSide=1;
                width=owner.Camera.pixelWidth; heightPixels=owner.Camera.pixelHeight;
                pages=Array.ConvertAll(Categories,ids=>Array.FindAll(ids,id=>session.Supply.Contains(id)));
                selected=null;
                if(!session.Supply.Contains(input.SelectedIngredient)) input.SelectIngredient(session.Supply.First());
                SelectMethod(0);
                Surface.SetActive(true);
            }
            if(!session.CanInteract && held!=null) Cancel();
            if(Time.unscaledTime>=noticeUntil) notice=null;
            if(returning!=null && Time.unscaledTime-returnTime>=ReturnDuration) returning=null;
            CacheModels();
            RefreshShelf();
            UpdateToolMotion(Time.unscaledDeltaTime);
            layer=0;
            Shadow(136,405,95);
            Shadow(1111,398,150);
            Img("ice_bucket",R(69,294,135,116));
            Img("garnish_tray",R(1019,333,185,66));
            Paint(R(1009,194,248,5),Hex("725538"));
            foreach(string key in Glasses) {
                Img(key,Home(key),Opacity(Color.white,servingGlass==key?1:.8f));
                if(servingGlass==key) Paint(R(Home(key).center.x-13,197,26,2),Gold);
            }
            foreach(string key in Vessels) {
                if(held!=key && returning!=key) {
                    var body=Home(key);
                    Shadow(body.center.x,key=="shaker"?419:key=="jigger"?417:key=="mixing"?414:servingGlass=="rocks"?412:416,
                        key=="jigger" || key=="serving" && (servingGlass=="flute" || servingGlass=="cocktail") ? 56 : 83);
                    ObjectAt(key,body);
                }
                meters[key].text=Amount(vessels[key].TotalMl);
                if(key==aligned || key==preview) {
                    var pt=Mouth(key); Paint(Box(pt.x,pt.y-1,62,3),Opacity(Gold,.9f));
                }
            }
            foreach(var key in SmallTools) {
                if(key==held || key==returning || key=="lid" && (held=="shaker" || returning=="shaker") && session.Brew.ShakerClosed ||
                    key=="tongs" && (Array.IndexOf(Garnishes,held)>=0 || Array.IndexOf(Garnishes,returning)>=0) ||
                    held=="tongs" && key==tongGarnish ||
                    key=="strainer" && mounted!=null && (held==mounted || returning==mounted)) continue;
                if(held=="tongs" && tongGarnish==null && preview==key) Halo(key,Home(key));
                if(key=="zest" && !input.ZestAvailable) Img(key,Home(key),Opacity(Color.white,.28f));
                else ObjectAt(key,Home(key));
            }
            if(held!=null) MovingTool(held,HeldCenter(),HeldAngle(),true);
            if(returning!=null) {
                float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-returnTime)/ReturnDuration);
                if(returning==landed && landedAt==returnTime && Array.IndexOf(Garnishes,returning)>=0) {
                    var tongs=Home("tongs");
                    Img("tongs",WithCenter(tongs,Vector2.Lerp(returnStart+new Vector2(23,-12),tongs.center,t)));
                } else MovingTool(returning,Vector2.Lerp(returnStart,Home(returning).center,t),Mathf.LerpAngle(returnAngle,0,t),false);
            }
            guidance.text=Guidance();
            badge.gameObject.SetActive(IsMetering);
            var hint=R(270,203,740,38);
            if(IsMetering) {
                // Keep the hand, strainer handle and receiving lip clear at every tilt.
                float x=Mouth(aligned).x;
                var area=Box(x+150,226,174,50);
                hint=x<640 ? R(area.xMax+6,201,1258-area.xMax,50) : R(16,201,x-180,50);
                Paint(area,Opacity(Ink,.96f));
                CampaignUi.Position(badge.rectTransform,new Rect(area.x,720-area.yMax,area.width,area.height));
                decimal received=vessels[aligned].TotalMl-initialMl;
                badge.text=Label(aligned)+"  "+Amount(vessels[aligned].TotalMl)+"\n+"+Amount(received);
            }
            Paint(hint,Opacity(Ink,.94f));
            CampaignUi.Position(guidance.rectTransform,new Rect(hint.x+8,720-hint.yMax,hint.width-16,hint.height));
            for(int i=layer;i<layers.Count;i++) layers[i].enabled=false;
        }

        private void Shadow(float x,float y,float w)
        {
            Paint(Box(x+2,y,w,5),Opacity(Ink,.45f));
            Paint(Box(x+2,y,w*.74f,8),Opacity(Ink,.32f));
        }

        private Texture2D Outline(string key)
        {
            var source=art[key];
            if(!outlines.TryGetValue(key,out var outline)) {
                var src=source.GetPixels32(); int w=source.width+2,h=source.height+2;
                var dst=new Color32[w*h];
                for(int y=0;y<source.height;y++) for(int x=0;x<source.width;x++) {
                    if(src[y*source.width+x].a<=38) continue;
                    for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++) dst[(y+1+j)*w+x+1+i]=new Color32(255,255,255,255);
                }
                for(int y=0;y<source.height;y++) for(int x=0;x<source.width;x++)
                    if(src[y*source.width+x].a>38) dst[(y+1)*w+x+1]=default;
                outline=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                outline.SetPixels32(dst); outline.Apply(false,true); outlines[key]=outline;
            }
            return outline;
        }

        private void Halo(string key,Rect rect)
        {
            float x=rect.width/art[key].width,y=rect.height/art[key].height;
            Draw(Outline(key),R(rect.x-x,rect.y-y,rect.width+2*x,rect.height+2*y),Hex("ffda76"));
        }

        internal void Dispose()
        {
            foreach(var texture in outlines.Values) {
                if(UnityEngine.Application.isPlaying) UnityEngine.Object.Destroy(texture);
                else UnityEngine.Object.DestroyImmediate(texture);
            }
            foreach(var bowl in bowls.Values) bowl.ReleaseImage();
        }

        private void Land(string target,string key)
        {
            landed=key; landedIn=target; landedAt=Time.unscaledTime; departure=pointer;
            if(key=="orange" || key=="zest") garnishSide=pointer.x<Home(target).center.x ? -1:1;
        }
        private void ObjectAt(string key,Rect rect,float angle=0)
        {
            var id=KeyArt(key);
            if(hovered==key) Halo(id,rect);
            if(!Vessel(key)) { Img(id,rect); return; }
            var state=vessels[key];
            Img(id,rect);
            var serving=key=="serving"?snapshot:null;
            var bowl=Bowl(id+"_fill",art[id+"_fill"]);
            bowl.Pose(rect.size,angle,key=="mixing" ? StirEnergy : 0,orbitAngle*Mathf.Deg2Rad,key=="shaker" ? shakeVelocity : 0);
            if(state.TotalMl>0) Draw(bowl.Render(state.Amounts,state.TotalMl,state.CapacityMl,serving?.Layers,Blend),rect,Color.white);
            Contents(key,bowl,rect,state.TotalMl,state.CapacityMl,state.HasIce,serving?.Garnish,true,angle);
            if(key=="jigger") for(int n=1;n<=3;n++) Paint(R(rect.center.x+3,rect.y+5+n*7,13-n,1.5f),Gold);
        }
        private Color Blend(IReadOnlyDictionary<string,decimal> amounts)
        {
            Color sum=Color.black; sum.a=0; float total=0;
            foreach(var pair in amounts) { float m=(float)pair.Value; sum+=liquidColors[pair.Key]*m; total+=m; }
            return total>0?sum/total:Color.clear;
        }
        private BenchBowl Bowl(string id,Texture2D mask)
        {
            if(!bowls.TryGetValue(id,out var bowl)) bowls[id]=bowl=new BenchBowl(mask);
            return bowl;
        }
        private Vector2 MaskLimits(string id,Texture2D mask) => Bowl(id,mask).FillLimits;
        private void Contents(string key,BenchBowl bowl,Rect rect,decimal total,decimal capacity,bool ice,string garnishId,bool live,float angle)
        {
            float surface=bowl.PosedSurface(rect,(float)(total/capacity));
            float phase=orbitAngle*Mathf.Deg2Rad;
            var motion=!live ? 0 : key=="mixing" ? StirEnergy : key=="shaker" ? ShakeImpact : 0;
            if(total>0 && motion>.02f && key=="mixing" && Mathf.Abs(angle)<.15f) {
                var span=bowl.Opening(rect,surface+1);
                float wave=Mathf.Cos(phase);
                float dx=(span.y-span.x)*.2f;
                float x=(span.x+span.y)*.5f+wave*dx;
                float ripple=Mathf.Min(16,Mathf.Max(0,span.y-span.x)*.18f)*motion;
                float y=surface+bowl.WaveAt(rect,x);
                if(y+4 < bowl.Surface(rect,0)) {
                    Paint(Box(x,y+1,ripple*2,2),Opacity(Cream,motion*.8f));
                    Paint(Box(x-wave*ripple*.6f,y+3,ripple,1),Opacity(Cream,motion*.45f));
                }
            }
            if(ice) {
                float x=rect.center.x, y=surface;
                if(key=="mixing") { x+=Mathf.Cos(phase-.7f)*rect.width*.25f*motion; y+=Mathf.Sin(phase-.7f)*5f*motion; }
                if(key=="shaker") { x-=shakeVelocity*15; y-=ShakeImpact*7; }
                if(Mathf.Abs(angle)<.15f) y+=bowl.WaveAt(rect,x);
                var size=key=="jigger" ? new Vector2(17,13) : new Vector2(32,24);
                var seat=bowl.TiltedSeat(rect,y,size,angle,x);
                if(live) DrawLanding(key,"ice",seat,bowl,rect); else Img("ice",seat);
            }
            if(garnishId==null) return;
            if(garnishId=="cherry") {
                var seat=bowl.Seat(rect,surface,rect.center.x+rect.width*.10f,new Vector2(18,22),.83f);
                if(live) DrawLanding(key,"cherry",seat,bowl,rect); else Img("cherry",seat);
                return;
            }
            float rim=bowl.Surface(rect,1);
            var edges=bowl.Opening(rect,rim+1);
            float side=live && garnishSide<0 ? edges.x+2:edges.y-2;
            bool zest=garnishId=="orange_zest";
            var garnish=Box(side,rim-(zest?1:4),zest?22:25,zest?14:24);
            string item=zest?"zest":"orange";
            if(live) DrawLanding(key,item,garnish,bowl,rect); else Img(item,garnish);
        }
        private void DrawLanding(string vessel,string item,Rect seat,BenchBowl bowl,Rect body)
        {
            float t=Mathf.Clamp01((Time.unscaledTime-landedAt)/.27f);
            if(landedIn==vessel && landed==item && t<1 && held!=vessel && returning!=vessel) {
                Vector2 start=new Vector2(departure.x,Mathf.Min(departure.y-6,seat.center.y-7));
                Vector2 position=Vector2.Lerp(start,seat.center,t*t);
                if((item=="ice" || item=="cherry") && position.y>=bowl.Surface(body,1)+seat.height/2) {
                    seat=bowl.Seat(body,position.y,position.x,seat.size,.5f);
                } else seat.center=position;
            }
            Img(item,seat);
        }
        private void UpdateToolMotion(float dt)
        {
            string tool=input.ActiveTool;
            var degrees=session.Brew.StirAcceptedDegrees;
            if(tool!=motionTool) {
                previousDegrees=degrees; previousShake=input.ShakePosition;
                if(tool=="stir") orbitAngle=input.SpoonAngle;
                motionTool=tool;
            }
            float blend=1-Mathf.Exp(-dt*10);
            float speed=tool=="stir" && input.AcceptedStirThisStep && dt>0 ?
                (float)Math.Max(0,degrees-previousDegrees)/dt : 0;
            StirEnergy=Mathf.Lerp(StirEnergy,Mathf.Clamp01(speed/360),blend);
            if(tool=="stir") orbitAngle=Mathf.LerpAngle(orbitAngle,input.SpoonAngle,1-Mathf.Exp(-dt*16));
            previousDegrees=degrees;
            float velocity=tool=="shake" && dt>0 ? (input.ShakePosition-previousShake)/dt : 0;
            shakeVelocity=Mathf.Lerp(shakeVelocity,Mathf.Clamp(velocity/6,-1,1),blend);
            previousShake=input.ShakePosition;
            ShakeImpact=input.AcceptedShakeThisStep && tool=="shake" ? 1:Mathf.MoveTowards(ShakeImpact,0,dt*5);
            if(!session.CanInteract) { StirEnergy=0; ShakeImpact=0; shakeVelocity=0; }
        }
        private float HeldAngle()
        {
            if(IsMetering) return Mathf.Lerp(14,92,TipApproach)+tilt*29;
            if(held=="spoon" && aligned=="mixing") return Mathf.Sin(input.SpoonAngle*Mathf.Deg2Rad)*6*StirEnergy;
            if(held=="shaker" && session.Brew.ShakerClosed) return Mathf.Clamp((pointer.x-down.x)*.16f+shakeVelocity*6,-20,20);
            return 0;
        }
        private float SurfaceY(string key)
        {
            var rect=Home(key);
            var id=KeyArt(key)+"_fill";
            CacheModels();
            var state=vessels[key];
            if(!art.TryGetValue(id,out var mask)) return rect.center.y;
            var bowl=Bowl(id,mask);
            if(key=="mixing" && StirEnergy>.001f) {
                bowl.Pose(rect.size,0,StirEnergy,orbitAngle*Mathf.Deg2Rad);
                return bowl.PosedSurface(rect,(float)(state.TotalMl/state.CapacityMl));
            }
            return bowl.Surface(rect,(float)(state.TotalMl/state.CapacityMl));
        }
        private static Vector2 RotateTool(Vector2 local,float degrees)
        {
            float a=degrees*Mathf.Deg2Rad, c=Mathf.Cos(a),s=Mathf.Sin(a);
            return new Vector2(c*local.x-s*local.y,s*local.x+c*local.y);
        }
        private readonly Dictionary<string,Vector2> necks=new Dictionary<string,Vector2>();
        private Vector2 Outlet(string key,Rect body)
        {
            if(Vessel(key)) {
                var id=KeyArt(key)+"_fill";
                return Bowl(id,art[id]).RimOutlet(body);
            }
            if(!necks.TryGetValue(key,out var neck)) {
                var texture=art[key]; var px=texture.GetPixels32();
                for(int y=texture.height-1;y>=0;y--) {
                    int left=texture.width,right=-1;
                    for(int x=0;x<texture.width;x++) if(px[y*texture.width+x].a>38) { left=Mathf.Min(left,x); right=x; }
                    if(right<left) continue;
                    neck=new Vector2((left+right+1)*.5f/texture.width,1f-(y+.5f)/texture.height);
                    break;
                }
                necks[key]=neck;
            }
            return body.position+Vector2.Scale(neck,body.size);
        }
        private Rect MountedStrainer(string key,Rect body)
        {
            var lip=Outlet(key,body);
            float w=body.width*1.45f;
            // The round perforated head ends two thirds along the sprite; the rest is its handle.
            return R(lip.x-w*.63f,lip.y-23,w,37);
        }
        private Rect ParkedSpoon()
        {
            var mouth=Mouth("serving");
            return R(mouth.x-8,SurfaceY("serving")-75,81,77);
        }
        private static Vector2 SpoonTip(Rect body) => body.position+Vector2.Scale(body.size,new Vector2(.045f,.94f));
        private Vector2 Spout()
        {
            var mouth=Mouth(aligned);
            float y=Floating ? SurfaceY(aligned)-8-height*81 : mouth.y-18;
            float x=Floating ? SpoonTip(ParkedSpoon()).x : mouth.x-3;
            return new Vector2(Mathf.Lerp(mouth.x-38,x,TipApproach),y-6*(1-TipApproach));
        }
        private bool IsMetering => held!=null && aligned!=null && (Bottle(held)||Vessel(held));
        private bool Floating => held=="jigger" && aligned=="serving" && parked && Ml("serving")>0;
        private float TipApproach => Mathf.Clamp01((pointer.x-anchor.x)/12);
        private Vector2 HeldCenter()
        {
            if(held==null) return pointer;
            var rect=Home(held);
            if(gesture==Gesture.Grabbed) return rect.center;
            if(aligned!=null && (Bottle(held)||Vessel(held))) {
                return Spout()-RotateTool(Outlet(held,rect)-rect.center,HeldAngle());
            }
            if(held=="spoon") {
                var tip=pointer;
                if(aligned=="mixing" && input.ActiveTool=="stir") {
                    var handOrbit=(pointer-Mouth("mixing"))/32;
                    var mixing=Home("mixing");
                    float surface=SurfaceY("mixing");
                    var bowl=Bowl("mixing_fill",art["mixing_fill"]);
                    float x=mixing.center.x+handOrbit.x*24;
                    tip=new Vector2(x,surface+bowl.WaveAt(mixing,x)+handOrbit.y*4+3);
                }
                return tip-RotateTool(SpoonTip(rect)-rect.center,HeldAngle());
            }
            if(held=="tongs") return pointer+new Vector2(rect.width*.5f-7,-rect.height*.5f+5);
            return pointer+(rect.center-down)*Mathf.Clamp01(1-(pointer-down).magnitude/40);
        }
        private void MovingTool(string key,Vector2 center,float angle,bool captured)
        {
            var rect=WithCenter(Home(key),center);
            if(captured && movement!=null && movement.AcceptedMl+movement.SpilledMl>0 && IsMetering) {
                var start=center+RotateTool(Outlet(key,rect)-center,angle);
                float surface=SurfaceY(aligned);
                var tint=Bottle(key) ? liquidColors[key] : Blend(snapshot.Trace[snapshot.Trace.Count-1].AcceptedByIngredient);
                if(tint.a==0) tint=Blend(vessels[aligned].Amounts);
                if(movement.SpilledMl>0) {
                    var edge=Outlet(aligned,Home(aligned));
                    Paint(Box(edge.x,edge.y+6,3,13),tint);
                    Paint(Box(edge.x+2,edge.y+14+Mathf.Repeat(Time.unscaledTime*88,30),3,5),tint);
                }
                float rate=(float)(movement.AcceptedMl+movement.SpilledMl)/Mathf.Max(.001f,Mathf.Min(.25f,Time.unscaledDeltaTime));
                float width=Mathf.Lerp(1.45f,5.5f,Mathf.Clamp01(rate/40));
                float hit=start.x,streamEnd=surface;
                if(Floating) {
                    var tip=SpoonTip(ParkedSpoon());
                    streamEnd=tip.y;
                    hit=tip.x+3;
                    Paint(R(start.x-width/2,tip.y-1,hit-start.x+width,2),tint);
                    Paint(R(hit-width/2,tip.y,width,Mathf.Max(0,surface-tip.y)),tint);
                    if(height>session.Tuning.Float.MaxHeight) {
                        Paint(Box(hit-4,surface-4-height*4,2,2),Opacity(tint,.8f));
                        Paint(Box(hit+5,surface-2-height*3,2,2),Opacity(Cream,.65f));
                    }
                }
                Paint(R(start.x-width/2,start.y,width,Mathf.Max(0,streamEnd-start.y)),tint);
                Paint(Box(hit,surface,4+width*1.7f,1.6f),Opacity(Cream,.75f));
            }
            pivot=center; rotation=angle;
            ObjectAt(key,rect,angle);
            if(key=="shaker" && session.Brew.ShakerClosed) Img("lid",Box(center.x,rect.y,rect.width*.92f,42));
            if(mounted==key) {
                // Keep the handle on the source side of the tilted rim.
                var lip=Outlet(key,rect);
                var strainer=MountedStrainer(key,rect);
                if(angle>45) {
                    var contact=center+RotateTool(lip-center,angle);
                    rotation=angle-100;
                    pivot=contact;
                    strainer.center+=contact-lip;
                }
                Img("strainer",strainer);
                pivot=center; rotation=angle;
            }
            if(key=="scoop" && (captured || landed!="ice" || Time.unscaledTime-landedAt>ReturnDuration)) Img("ice",Box(center.x-13,center.y+7,24,22));
            if(Array.IndexOf(Garnishes,key)>=0) Img("tongs",Box(center.x+23,center.y-12,54,34));
            if(key=="tongs" && tongGarnish!=null) Img(tongGarnish,Box(rect.x+7,rect.yMax-5,21,21));
            if(captured && (Bottle(key)||Vessel(key))) {
                var grip=key=="shaker" && session.Brew.ShakerClosed ?
                    Box(rect.xMax-14,rect.y+rect.height*.35f,71,55) :
                    Box(rect.x+10,rect.center.y+12,50,40);
                Img("hand",grip);
            }
            rotation=0;
        }

        private string Guidance()
        {
            if(notice!=null) return notice;
            if(input.Feedback!=null) return input.Feedback;
            if(IsMetering) {
                if(tilt<=0) return "입구에 맞췄어요. 오른쪽으로 기울이세요.";
                if(Floating) return "지거를 낮게 유지하고 오른쪽으로 조금만 기울이세요.";
                string rate=held=="angostura_bitters" ? "Dash" : (pointer.x-anchor.x)<52 || input.Fine || UnityEngine.InputSystem.Keyboard.current?.shiftKey.isPressed==true ? "미세" : "보통";
                return rate+"   ·   "+Label(held)+" → "+Label(aligned)+"   ·   놓으면 멈춥니다.";
            }
            if(hovered=="zest" && !input.ZestAvailable) return "아직 오렌지 제스트가 준비되지 않았어요.";
            string msg=null;
            if(msg==null && held!=null) {
                if(held=="spoon" && input.ActiveTool=="stir" && session.Brew.StirAcceptedDegrees>0) return "스푼으로 한 방향을 따라 천천히 저으세요.";
                msg=aligned!=null && held!="spoon" ? (input.ActiveTool=="float"?"낮게 유지하고 오른쪽으로 조금만 기울이세요.":Label(aligned)+"  ·  오른쪽으로 기울여 따르세요.") :
                    held=="spoon"?"혼합 잔에서 원을 그리거나, 서빙 잔 입구에 놓으세요." :
                    held=="shaker" && session.Brew.ShakerClosed?"손을 좌우로 움직여 흔드세요." :
                    held=="strainer"?"혼합 잔 또는 열린 셰이커 입구에 올리세요." :
                    held=="lid"?"뚜껑을 누르거나 셰이커에 올리세요." :
                    held=="tongs"?(tongGarnish==null ? (preview==null?"집게 끝을 가니시에 맞추세요.":Label(preview)+" · 우클릭 또는 Space로 집기") :
                        Label(tongGarnish)+(tongGarnish=="cherry"?"를 잔 안쪽에 놓으세요.":"를 잔 가장자리에 놓으세요.")) :
                    held=="scoop"?"얼음을 담을 잔에 놓으세요." : Array.IndexOf(Garnishes,held)>=0 ?
                    (held=="cherry"?"체리를 잔 안쪽에 놓으세요.":"장식을 잔 가장자리에 놓으세요.") :
                    "병목 또는 도구 끝을 용기 입구에 잠시 맞추세요.";
            }
            if(msg==null && hovered!=null && !Bottle(hovered)) msg=Label(hovered);
            if(msg!=null) return msg;
            if(session.Brew.Revision==0 && method==0) return "아래의 병을 집어 지거 입구에 잠시 맞춘 뒤 오른쪽으로 기울이세요.";
            return Tips[method];
        }
    }
}
