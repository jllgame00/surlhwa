using System;
using Surlhwa.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Surlhwa.Presentation
{
    internal sealed partial class CampaignBench
    {
        private static readonly string[] SmallTools={"lid","strainer","spoon","scoop","cherry","orange","zest","tongs"};
        private decimal initialMl,spilled;
        private int stoppedFrame=-1;
        private bool leftDown;

        internal bool ReadPointer()
        {
            movement=null;
            var mouse=Mouse.current;
            bool pressed=mouse!=null && mouse.leftButton.isPressed;
            bool pick=pressed && !leftDown;
            leftDown=pressed;
            if(session?.Brew==null || !session.CanInteract || !Surface.activeSelf || shownBrew!=session.Brew) {
                if(held!=null) Cancel();
                return false;
            }
            if(owner.Camera.pixelWidth!=width || owner.Camera.pixelHeight!=heightPixels) {
                width=owner.Camera.pixelWidth; heightPixels=owner.Camera.pixelHeight;
                Cancel();
                return false;
            }
            if(stoppedFrame==Time.frameCount) return false;
            input.AimSpoon(StirScreen);
            var kb=Keyboard.current;
            if(held==null && kb!=null) {
                int turn=kb.pageUpKey.wasPressedThisFrame ? -1 : kb.pageDownKey.wasPressedThisFrame ? 1 : 0;
                if(turn!=0) {
                    Page(turn);
                    if(pages[category].Length>0) EventSystem.current?.SetSelectedGameObject(shelf[pages[category][0]].control.gameObject);
                }
            }
            if(mouse==null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(root,mouse.position.ReadValue(),owner.Camera,out var local)) {
                if(held!=null) Cancel();
                return false;
            }
            pointer=new Vector2(local.x,720-local.y);
            hovered=held==null ? Hit(pointer) : null;
            if(pick && hovered!=null && held==null) Grab(hovered);
            if(held==null) return false;
            if(!pressed) Drop();
            else Drag();
            return true;
        }

        internal void Cancel()
        {
            if(held!=null) EndGrip(true);
            else input?.Stop();
            movement=null; hovered=returning=null;
            leftDown=Mouse.current?.leftButton.isPressed==true;
            stoppedFrame=Time.frameCount;
        }

        private void EndGrip(bool cancelled)
        {
            if(!cancelled) {
                returnStart=HeldCenter(); returnAngle=HeldAngle(); returning=held; returnTime=Time.unscaledTime;
                owner.Audio?.Cue("return");
            }
            input.CaptureBench(false);
            held=preview=aligned=tongGarnish=null; tilt=height=0;
        }

        private void Feedback(string message)
        {
            notice=message; noticeUntil=Time.unscaledTime+3.4f;
        }

        [Flags]
        private enum FloatInputIssue { None=0, High=1, Fast=2 }
        private FloatInputIssue gripFloatIssue;

        private void ObserveFloat()
        {
            CacheModels();
            if(snapshot.Layers.Count<2 || snapshot.Layers[snapshot.Layers.Count-1].LowerBoundaryGood) return;
            var tuning=session.Tuning;
            var observed=FloatInputIssue.None;
            if(input.FloatHeight>tuning.Float.MaxHeight) observed|=FloatInputIssue.High;
            if((decimal)input.FloatIntensity*tuning.TransferRate>tuning.Float.MaxStableRate) observed|=FloatInputIssue.Fast;
            // A weak boundary persists across subsequent good samples. Only attribute measured excursions.
            gripFloatIssue|=observed;
        }

        private static string FloatHint(FloatInputIssue observed)
        {
            if(observed==FloatInputIssue.High) return "낙차가 컸어요. 지거를 액면 가까이 낮춰 보세요.";
            if(observed==FloatInputIssue.Fast) return "유량이 컸어요. 지거를 조금 덜 기울여 보세요.";
            if(observed==(FloatInputIssue.High|FloatInputIssue.Fast)) return "낙차와 유량이 컸어요. 지거를 낮추고 기울기를 줄여 보세요.";
            return "층 경계가 섞였어요. 액면 가까이에서 높이와 유량을 일정하게 유지해 보세요.";
        }

        private const float ReturnDuration=.24f;
        private bool movedLiquid;
        private int firstShakeSide;
        private static Rect Box(float x,float y,float w,float h) => new Rect(x-w/2,y-h/2,w,h);
        private static Vector2 Mouth(string key)
        {
            switch(key) {
                case "jigger":return new Vector2(341,326);
                case "mixing":return new Vector2(505,274);
                case "shaker":return new Vector2(685,252);
                case "serving":return new Vector2(895,285);
                default:throw new ArgumentException(key);
            }
        }
        private Rect Home(string key)
        {
            if(Bottle(key)) {
                var page=pages[category];
                return Box(640+(Array.IndexOf(page,key)-(page.Length-1)*.5f)*134,603,60,112);
            }
            if(Vessel(key)) {
                var lip=Mouth(key); float h=420-lip.y;
                float w=key=="jigger"?76:key=="serving" && servingGlass=="flute"?66:108;
                return Box(lip.x,lip.y+h/2,w,h);
            }
            if(key=="lid") return session.Brew.ShakerClosed ? Box(685,246,91,36) : Box(718,158,74,48);
            if(key=="spoon") return parked ? ParkedSpoon() : Box(586,151,94,69);
            if(key=="strainer") return mounted!=null ? MountedStrainer(mounted,Home(mounted)) : Box(461,158,93,62);
            if(key=="scoop") return Box(141,335,85,72);
            if(key=="tongs") return new Rect(1160,366,67,39);
            int i=Array.IndexOf(Garnishes,key);
            if(i>=0) return Box(1055+i*56,340,43,40);
            i=Array.IndexOf(Glasses,key); return Box(1039+i*57,164,42,57);
        }
        private string KeyArt(string key) => key=="serving"?servingGlass:key;
        private static Rect WithCenter(Rect rect,Vector2 center) { rect.center=center; return rect; }
        private static Rect Grow(Rect rect,float px) { return new Rect(rect.x-px,rect.y-px,rect.width+px*2,rect.height+px*2); }
        private bool PixelHit(string key,Vector2 p)
        {
            var rect=Home(key);
            if(!Grow(rect,4).Contains(p)) return false;
            if(!art.TryGetValue(KeyArt(key),out var tex) || !tex.isReadable) return rect.Contains(p);
            var u=(p.x-rect.x)/rect.width; var v=1-(p.y-rect.y)/rect.height;
            art.TryGetValue(KeyArt(key)+"_fill",out var fill);
            for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++) {
                int x=Mathf.FloorToInt((u+i*5/rect.width)*tex.width),y=Mathf.FloorToInt((v+j*5/rect.height)*tex.height);
                if(x<0 || x>=tex.width || y<0 || y>=tex.height) continue;
                if(tex.GetPixel(x,y).a>.15f || (fill!=null && fill.isReadable && fill.GetPixel(x,y).a>.15f)) return true;
            }
            return false;
        }
        private string Hit(Vector2 p)
        {
            foreach(var key in SmallTools) if(PixelHit(key,p)) return key;
            foreach(var key in Vessels) if(PixelHit(key,p)) return key;
            foreach(var key in Glasses) if(PixelHit(key,p)) return key;
            if(Box(132,360,120,104).Contains(p)) return "scoop";
            foreach(var key in pages[category]) if(Box(Home(key).center.x,631,132,176).Contains(p)) return key;
            return null;
        }
        private static bool AtLip(string key,Vector2 p,float dx=48,float dy=26)
        {
            Vector2 d=p-Mouth(key); return d.x*d.x/(dx*dx)+d.y*d.y/(dy*dy)<=1;
        }
        private bool GarnishContact(Vector2 p,bool rim)
        {
            var rect=Home("serving");
            var mask=art[servingGlass+"_fill"];
            float x=(p.x-rect.x)/rect.width;
            if(x<0 || x>=1) return false;
            float firstRow=MaskLimits(servingGlass+"_fill",mask).y;
            float y=1-(p.y-rect.y)/rect.height;
            if(rim) {
                if(Mathf.Abs(p.y-rect.y)>15) return false;
                y=firstRow-1.5f/mask.height;
            } else if(p.y<rect.y+17 || y<0 || y>=1) return false;
            return mask.GetPixel((int)(x*mask.width),(int)(y*mask.height)).a>.1f;
        }
        private string Target(Vector2 p)
        {
            string garnish=held=="tongs"?tongGarnish:held;
            if(Array.IndexOf(Garnishes,garnish)>=0)
                return GarnishContact(p,garnish!="cherry") ? "serving":null;
            foreach(var key in Vessels) {
                if(held==key || !AtLip(key,p)) continue;
                if(Bottle(held) || held=="jigger" || held=="scoop") return key;
                if((held=="mixing" || held=="shaker") && key=="serving") return key;
                if(held=="strainer" && (key=="mixing" || key=="shaker")) return key;
                if(held=="spoon" && (key=="mixing" || key=="serving")) return key;
                if(held=="lid" && key=="shaker") return key;
            }
            foreach(var key in Vessels) {
                if(!Home(key).Contains(p)) continue;
                if(held=="scoop") return key;
            }
            return null;
        }
        private void Grab(string key)
        {
            if(Array.IndexOf(Glasses,key)>=0) { PickGlass(key); return; }
            if(key=="zest" && !input.ZestAvailable) { Feedback("아직 오렌지 제스트가 준비되지 않았어요."); return; }
            notice=null; returning=null; preview=null; aligned=null;
            held=key; down=pointer; anchor=pointer; arc=tilt=height=0; dashed=gentle=movedLiquid=false; lastAngle=float.NaN;
            firstShakeSide=0; tongGarnish=null; gripFloatIssue=FloatInputIssue.None;
            input.CaptureBench(true);
            if(Bottle(key)) { input.SelectIngredient(key); EventSystem.current?.SetSelectedGameObject(shelf[key].control.gameObject); }
            if(key=="spoon") parked=false;
            if(key=="strainer") mounted=null;
            gesture=Gesture.Grabbed; owner.Audio?.Cue("lift");
        }
        private void Drag()
        {
            var keyboard=Keyboard.current;
            if((pointer-down).sqrMagnitude<16 && gesture==Gesture.Grabbed) return;
            gesture=Gesture.Moving;
            if(!new Rect(0,82,1280,625).Contains(pointer)) {
                if(input.ActiveTool!=null) input.Release();
                aligned=preview=null; tilt=0; gesture=Gesture.InvalidTargetPreview; return;
            }
            if(held=="spoon") { Spoon(); return; }
            if(held=="tongs" && tongGarnish==null) {
                preview=null;
                foreach(var garnish in Garnishes) {
                    if(!PixelHit(garnish,pointer)) continue;
                    preview=garnish;
                    break;
                }
                gesture=preview==null ? Gesture.Moving : Gesture.ValidTargetPreview;
                if(preview!=null && (Mouse.current?.rightButton.wasPressedThisFrame==true || keyboard?.spaceKey.wasPressedThisFrame==true)) {
                    if(preview=="zest" && !input.ZestAvailable) { Feedback("아직 오렌지 제스트가 준비되지 않았어요."); return; }
                    tongGarnish=preview;
                    preview=null;
                    owner.Audio?.Cue("pinch");
                }
                return;
            }
            if(held=="shaker" && session.Brew.ShakerClosed) {
                if(Ml("shaker")==0 || !session.Brew.Container(Role("shaker")).HasIce) {
                    Feedback(Ml("shaker")==0?"흔들기 전에 셰이커에 재료를 담으세요.":"뚜껑을 열고 얼음을 먼저 넣으세요."); return;
                }
                float swing=(pointer.x-down.x)/48;
                input.GripSample("shake",new Vector2(Mathf.Clamp(swing,-1.2f,1.2f),0),Time.unscaledDeltaTime);
                gesture=Gesture.Manipulating; return;
            }
            if(!(Bottle(held) || held=="jigger" || held=="shaker" || held=="mixing")) {
                preview=Target(pointer);
                gesture=preview==null?Gesture.InvalidTargetPreview:Gesture.ValidTargetPreview; return;
            }
            if(aligned!=null) {
                var delta=pointer-anchor;
                if(delta.x < -47 || delta.x>161 || delta.y>65 || delta.y < -111) {
                    input.Release(); aligned=preview=null; tilt=0; return;
                }
                PourAt(delta); return;
            }
            var candidate=Target(pointer);
            if(candidate==null) {
                preview=null; gesture=Gesture.InvalidTargetPreview;
                float travel=pointer.x-down.x;
                if(held=="shaker" && Mathf.Abs(travel)>36 && (pointer-down).sqrMagnitude<100*100) {
                    int side=Math.Sign(travel);
                    if(firstShakeSide==0) firstShakeSide=side;
                    else if(firstShakeSide!=side) Feedback("흔들려면 뚜껑을 닫으세요.");
                }
                return;
            }
            gesture=Gesture.ValidTargetPreview;
            if(preview!=candidate || (pointer-anchor).sqrMagnitude>10*10) { preview=candidate; anchor=pointer; alignmentTime=Time.unscaledTime; }
            if(Time.unscaledTime-alignmentTime<.075f) return;
            aligned=candidate; notice=null;
            initialMl=Ml(aligned); spilled=0; input.SelectTarget(Role(aligned)); anchor=pointer; owner.Audio?.Cue("rim");
        }
        private void PourAt(Vector2 delta)
        {
            gesture=Gesture.ValidTargetPreview;
            tilt=Mathf.Clamp01((delta.x-12)/100);
            height=Mathf.Clamp01((Mouth(aligned).y-pointer.y+9)/95);
            if(tilt<=0) { if(input.ActiveTool!=null) input.Release(); dashed=false; return; }
            if(aligned=="shaker" && session.Brew.ShakerClosed) { Feedback("뚜껑을 열면 재료를 넣을 수 있어요."); return; }
            if(Vessel(held) && Ml(held)==0) {
                if(!movedLiquid) Feedback(Label(held)+"에 먼저 재료를 담으세요.");
                input.Release(); return;
            }
            if(held=="angostura_bitters") {
                if(!dashed) { input.Command("dash"); dashed=true; }
                return;
            }
            string tool;
            if(Bottle(held)) tool=held=="soda_water" && aligned=="serving" ? "splash":"pour";
            else if(held=="jigger") tool=aligned=="serving" && parked && Ml("serving")>0 ? "float":"transfer";
            else if(held=="mixing") tool=mounted==held?"strain":"tip_mixing";
            else tool=mounted==held?"shaker_strain":"shaker_transfer";
            movement=input.GripSample(tool,new Vector2(tilt,height),Time.unscaledDeltaTime,
                delta.x<52 || input.Fine || Keyboard.current?.shiftKey.isPressed==true);
            if(movement==null) return;
            movedLiquid |= movement.AcceptedMl+movement.SpilledMl>0;
            if(tool=="float" && movement.AcceptedMl>0) ObserveFloat();
            gesture=Gesture.Manipulating;
            if(movement.SpilledMl>0) {
                spilled+=movement.SpilledMl;
                Feedback(Label(aligned)+"  ·  가득 차서 "+Amount(spilled)+" 넘쳤어요.");
            }
        }
        private void Spoon()
        {
            bool mixing=AtLip("mixing",pointer,53,48);
            if(mixing) {
                var point=(pointer-Mouth("mixing"))/32;
                input.GripSample("stir",point,Time.unscaledDeltaTime);
                if(input.ActiveTool==null) { Feedback("재료와 얼음을 넣고 스푼을 돌리세요."); return; }
                aligned="mixing"; gesture=Gesture.Manipulating; return;
            }
            if(input.ActiveTool!=null) input.Release();
            aligned=null;
            if(!AtLip("serving",pointer,55,50)) { lastAngle=float.NaN; arc=0; preview=null; return; }
            preview="serving"; gesture=Gesture.ValidTargetPreview;
            var radial=pointer-Mouth("serving");
            if(radial.magnitude<9) { lastAngle=float.NaN; return; }
            float angle=Mathf.Atan2(radial.y,radial.x)*Mathf.Rad2Deg;
            if(!float.IsNaN(lastAngle)) {
                float travel=Mathf.DeltaAngle(lastAngle,angle);
                if(Mathf.Abs(travel)<70) arc+=travel;
            }
            lastAngle=angle;
            if(!gentle && Mathf.Abs(arc)>=115 && Ml("serving")>0) {
                input.Command("gentle"); gentle=true; gesture=Gesture.Manipulating;
            }
        }
        private void Drop()
        {
            var target=Target(pointer);
            if(Vessel(held) && gesture==Gesture.Grabbed && (pointer-down).sqrMagnitude<16)
                input.SelectTarget(Role(held));
            else if(held=="lid") {
                bool click=(pointer-down).sqrMagnitude<100;
                bool removed=session.Brew.ShakerClosed && Box(718,158,100,70).Contains(pointer);
                if(mounted=="shaker" && !session.Brew.ShakerClosed)
                    Feedback("거름망을 먼저 작업대에 내려놓으세요.");
                else if(click || removed || (target=="shaker" && !session.Brew.ShakerClosed)) input.Command("lid");
            } else if(held=="scoop" && target!=null) {
                if(target=="shaker" && session.Brew.ShakerClosed) Feedback("뚜껑을 열고 얼음을 넣으세요.");
                else if(!session.Brew.Container(Role(target)).HasIce) { input.SelectTarget(Role(target)); input.Command("ice"); Land(target,"ice"); }
            } else if(held=="strainer" && target!=null) {
                if(target=="shaker" && !input.ShakerStrainAvailable) Feedback("아직 셰이커에는 거름망을 쓸 수 없어요.");
                else if(target=="shaker" && session.Brew.ShakerClosed) Feedback("뚜껑을 열고 거름망을 올리세요.");
                else { mounted=target; owner.Audio?.Cue("rim"); }
            } else if(held=="spoon" && target=="serving" && !gentle) { parked=true; owner.Audio?.Cue("rim"); }
            else if(Array.IndexOf(Garnishes,held)>=0 || held=="tongs" && tongGarnish!=null) {
                string garnish=tongGarnish??held;
                if(target=="serving" && Ml(target)>0) { input.Command(garnish); Land(target,garnish); }
                else Feedback(Ml("serving")==0?"가니시를 놓기 전에 잔에 재료를 담으세요.":garnish=="cherry"?"체리를 잔 안쪽에 놓으세요.":"장식을 잔 가장자리에 놓으세요.");
            } else if((Bottle(held) || Vessel(held)) && !movedLiquid && gesture!=Gesture.Grabbed && !dashed &&
                held!="serving" && !(held=="shaker" && session.Brew.ShakerClosed) && notice==null)
                Feedback("입구에 잠시 맞춘 뒤 오른쪽으로 기울이세요.");
            else if(InputHeldWithoutTarget(target)) Feedback("용기 입구에 도구를 맞춘 뒤 놓으세요.");
            if(held=="spoon" && aligned=="mixing" && session.Brew.StirAcceptedDegrees>0 && session.Brew.StirAcceptedDegrees<session.Tuning.HowDegrees)
                Feedback("지금 그린 원을 따라 조금 더 저어 주세요.");
            if(held=="jigger" && gripFloatIssue!=FloatInputIssue.None) Feedback(FloatHint(gripFloatIssue));
            EndGrip(false);
        }
        private bool InputHeldWithoutTarget(string target) => target==null && aligned==null && (held=="scoop" || held=="strainer");
    }
}
