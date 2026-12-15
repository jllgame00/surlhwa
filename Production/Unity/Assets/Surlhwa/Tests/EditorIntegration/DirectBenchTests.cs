using System.Collections;
using System.Linq;
using Surlhwa.Domain;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Surlhwa.SpatialTests
{
    public sealed class DirectBenchTests
    {
        [UnityTearDown] public IEnumerator LeavePlayMode()
        { if(UnityEngine.Application.isPlaying) yield return new ExitPlayMode(); }

        [UnityTest]
        public IEnumerator RealShelfRaycastsAndInterruptedGripsKeepOneLiquidState()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            yield return new EnterPlayMode();
            yield return ExerciseShelf();
            yield return new ExitPlayMode();
        }

        private static IEnumerator ExerciseShelf()
        {
            var previous=InputSystem.settings;
            var isolated=Object.Instantiate(previous);
            isolated.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            isolated.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            isolated.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings=isolated;
            var mouse=InputSystem.AddDevice<Mouse>();
            var keyboard=InputSystem.AddDevice<Keyboard>();
            try {
                using var f=new P09UiFixture(true);
                f.Owner.Input.UiCommand=f.Owner.HandleCommand;
                f.At(0);
                var canvas=f.Ui.GetComponentInChildren<Canvas>();
                canvas.GetComponent<CanvasScaler>().enabled=false;
                void Resize(int h) {
                    f.Resolution(h*16/9,h);
                    canvas.scaleFactor=h/720f;
                    Canvas.ForceUpdateCanvases();
                }
                IEnumerator Frame(float x,float y,bool grab,params Key[] keys) {
                    var at=new Vector2(x,720-y)*canvas.scaleFactor;
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=at,buttons=(ushort)(grab ? 1 : 0)});
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
                    InputSystem.Update();
                    Assert.That(mouse.position.ReadValue(),Is.EqualTo(at));
                    f.Ui.StepInput(); f.Ui.Refresh();
                    yield return null;
                }
                IEnumerator Align(float x,float y) {
                    float until=Time.unscaledTime+.125f;
                    do { yield return Frame(x,y,true); } while(Time.unscaledTime<until);
                    yield return Frame(x,y,true);
                }
                IEnumerator Click(float x,float y) {
                    var system=EventSystem.current;
                    var hits=new System.Collections.Generic.List<RaycastResult>();
                    system.RaycastAll(new PointerEventData(system){position=new Vector2(x,720-y)*canvas.scaleFactor},hits);
                    Assert.That(hits.Count,Is.GreaterThan(0));
                    Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.SameAs(f.Button("다음 재료")),hits[0].gameObject.name);
                    yield return Frame(x,y,false); yield return Frame(x,y,true); yield return Frame(x,y,true);
                    yield return Frame(x,y,false); yield return Frame(x,y,false);
                }
                ContainerReadModel Cup(ContainerRole role)=>f.Owner.Session.Brew.Container(role);
                decimal Measured()=>Cup(ContainerRole.Jigger).TotalMl;
                Resize(720);
                yield return Frame(100,200,false);
                var first=f.Button(f.Content.IngredientNames["whiskey"]);
                var rect=first.GetComponent<RectTransform>().rect;
                yield return Frame(439,603,false);
                Assert.That(first.GetComponentsInChildren<RawImage>().Any(i=>i.enabled && i.texture.name!="whiskey"),Is.True,"gold hover");
                Assert.That(first.GetComponent<RectTransform>().rect,Is.EqualTo(rect));
                yield return Frame(439,603,true);
                yield return Frame(199,128,true); yield return Frame(199,128,false);
                Assert.That(Measured(),Is.Zero,"wrong drop");
                yield return Frame(439,603,true);
                yield return Align(341,326);
                yield return Frame(423,326,true);
                Assert.That(Measured(),Is.GreaterThan(0));
                Assert.That(Cup(ContainerRole.Jigger).Amounts.Keys,Is.EquivalentTo(new[]{"whiskey"}));
                decimal retained=Measured();
                yield return Frame(423,326,false); yield return Frame(605,333,false);
                Assert.That(Measured(),Is.EqualTo(retained),"release");
                yield return Click(1227,628);
                yield return Click(1227,628);
                Assert.That(f.Button(f.Content.IngredientNames["vermouth"]).name,Is.EqualTo("Bottle vermouth"));
                Assert.That(Measured(),Is.EqualTo(retained),"category");
                var other=f.Button(f.Content.IngredientNames["vermouth"]).GetComponent<RectTransform>();
                float sx=RectTransformUtility.WorldToScreenPoint(f.Owner.Camera,other.TransformPoint(other.rect.center)).x;
                yield return Frame(sx,605,true);
                yield return Align(341,326);
                yield return Frame(430,326,true);
                Assert.That(Cup(ContainerRole.Jigger).Amounts.Keys,Is.EquivalentTo(new[]{"whiskey","vermouth"}));
                retained=Measured();
                yield return Frame(430,326,true,Key.Tab);
                Assert.That(f.Ui.VisibleModal,Is.EqualTo("codex"));
                yield return Frame(430,326,true);
                yield return Frame(430,326,true,Key.Escape); yield return Frame(430,326,true);
                Assert.That(f.Ui.VisibleModal,Is.Null);
                Assert.That(Measured(),Is.EqualTo(retained),"closing a book must not resume the pour");
                yield return Frame(430,326,false);
                foreach(bool resize in new[]{false,true}) {
                    yield return Frame(sx,605,true);
                    yield return Align(341,326); yield return Frame(430,326,true);
                    Assert.That(Measured(),Is.GreaterThan(retained),"regrip");
                    retained=Measured();
                    if(resize) Resize(1080);
                    else {
                        f.Owner.SendMessage("OnApplicationFocus",false);
                        f.Owner.SendMessage("OnApplicationFocus",true);
                    }
                    yield return Frame(430,326,true); yield return Frame(430,326,false);
                    Assert.That(Measured(),Is.EqualTo(retained),resize ? "resize" : "focus");
                }
                yield return Frame(341,350,true);
                yield return Align(505,274);
                for(int n=0;n<200 && Measured()>0;n++) yield return Frame(589,274,true);
                yield return Frame(589,274,false);
                Assert.That(Measured(),Is.Zero);
                Assert.That(Cup(ContainerRole.Mixing).TotalMl,Is.EqualTo(retained));
                Assert.That(Cup(ContainerRole.Mixing).Amounts.Keys,Is.EquivalentTo(new[]{"whiskey","vermouth"}));
                Assert.That(Cup(ContainerRole.Serving).TotalMl+Cup(ContainerRole.Shaker).TotalMl,Is.Zero);
                yield return Frame(590,276,false,Key.PageDown);
                Assert.That(f.Button(f.Content.IngredientNames["water"]).isActiveAndEnabled,Is.True);
                yield return Frame(590,276,false);
                IEnumerator Drag(float x,float y,float toX,float toY) {
                    yield return Frame(x,y,true); yield return Frame(toX,toY,true); yield return Frame(toX,toY,false);
                }
                IEnumerator Tilt(float x,float y,float toX,float toY,float seconds,float angle=84,float rise=0) {
                    yield return Frame(x,y,true);
                    yield return Align(toX,toY);
                    var measure=f.Ui.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Single(t=>t.name=="Live measure");
                    Canvas.ForceUpdateCanvases();
                    Assert.That(measure.rectTransform.anchoredPosition.x,Is.GreaterThan(toX+55),"Clear the strainer handle");
                    Assert.That(measure.isTextOverflowing,Is.False);
                    float end=Time.unscaledTime+seconds;
                    do { yield return Frame(toX+angle,toY-rise,true); } while(Time.unscaledTime<end);
                    yield return Frame(toX+angle,toY-rise,false);
                }
                IEnumerator Orbit(float x,float y) {
                    yield return Frame(586,151,true);
                    for(int i=0;i<=48;i++) {
                        float a=i*Mathf.PI/12;
                        yield return Frame(x+32*Mathf.Cos(a),y+32*Mathf.Sin(a),true);
                    }
                    yield return Frame(x+32,y,false);
                }
                ServiceSnapshot Served()=>f.Owner.Session.Brew.Freeze();
                yield return Drag(141,335,505,274);
                Assert.That(Cup(ContainerRole.Mixing).HasIce,Is.True);
                yield return Orbit(505,274);
                Assert.That(f.Owner.Session.Brew.StirAcceptedDegrees,Is.GreaterThan(360));
                yield return Drag(461,158,505,274);
                yield return Tilt(505,333,895,285,1.2f);
                Assert.That(Served().Strained,Is.True);
                Assert.That(Served().TotalMl,Is.EqualTo(retained));
                Assert.That(Served().HasIce,Is.False);
                f.At(17); yield return Frame(590,276,false);
                yield return Drag(141,335,895,285);
                yield return Tilt(707,603,895,285,.18f);
                Assert.That(Served().Amounts.Keys,Is.EquivalentTo(new[]{"gin"}));
                yield return Orbit(895,285);
                yield return Drag(1111,340,895,285);
                Assert.That(Served().Trace.Count(a=>a.Kind==BrewAction.GentleStir),Is.EqualTo(1));
                Assert.That(Served().Garnish,Is.EqualTo("orange_slice"));
                Assert.That(Served().HasIce,Is.True);
                Resize(720);
                f.At(23); yield return Frame(590,276,false);
                yield return Tilt(640,603,685,252,.16f);
                Assert.That(Cup(ContainerRole.Shaker).TotalMl,Is.Positive);
                yield return Drag(141,335,685,252);
                yield return Drag(718,158,685,252);
                Assert.That(f.Owner.Session.Brew.ShakerClosed,Is.True);
                yield return Frame(685,346,true);
                for(int i=0;i<12;i++) yield return Frame(685+(i%2==0 ? -50:50),346,true);
                yield return Frame(685,346,false);
                Assert.That(f.Owner.Session.Brew.ShakeReversals,Is.GreaterThanOrEqualTo(8));
                yield return Drag(685,246,718,158);
                Assert.That(f.Owner.Session.Brew.ShakerClosed,Is.False);
                yield return Tilt(685,346,895,285,.75f);
                Assert.That(Served().Shake,Is.Not.Null);
                Assert.That(Served().Amounts.Keys,Is.EquivalentTo(new[]{"gin"}));
                f.At(17); yield return Frame(590,276,false);
                yield return Tilt(841,603,895,285,.12f);
                yield return Drag(586,151,895,285);
                yield return Click(1227,628);
                yield return Tilt(640,603,341,326,.1f);
                yield return Tilt(341,354,895,285,1.1f,36);
                Assert.That(Served().Layers.Count,Is.EqualTo(2));
                Assert.That(Served().Layers[1].LowerBoundaryGood,Is.True);
                yield return Click(1227,628); yield return Click(1227,628);
                yield return Tilt(573,603,341,326,.1f);
                yield return Tilt(341,354,895,285,.7f,92,62);
                Assert.That(Served().Layers.Count,Is.EqualTo(3));
                Assert.That(Served().Layers[2].LowerBoundaryGood,Is.False);
                Assert.That(Served().Amounts.Keys,Is.EquivalentTo(new[]{"vodka","coffee_liqueur","cream"}));
                yield return Tilt(573,603,341,326,2.32f);
                Assert.That(Measured(),Is.EqualTo(60m));
                Assert.That(Served().Trace.Last().SpilledMl,Is.Positive);
                f.At(42); f.Settings(true,false);
                yield return Frame(590,276,false);
                Assert.That(Measured()+Cup(ContainerRole.Mixing).TotalMl,Is.Zero);
                Assert.That(f.Owner.Input.ActiveTool,Is.Null);
                Assert.That(f.Button(f.Content.IngredientNames["london_dry_gin"]).isActiveAndEnabled,Is.True);
            } finally {
                InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse);
                InputSystem.settings=previous; Object.DestroyImmediate(isolated);
            }
        }

        [TestCase(0,1280,720)]
        [TestCase(42,1280,720)]
        [TestCase(42,1920,1080)]
        public void CampaignShelfShowsOnlyRealSuppliesAsHorizontalBottles(int slot,int width,int height)
        {
            using var f=new P09UiFixture(true);
            f.At(slot); f.Resolution(width,height); f.Settings(slot==42,false);
            var seen=new System.Collections.Generic.HashSet<string>();
            for(int page=0;page<4;page++) {
                f.Render();
                var bottles=f.Ui.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Bottle ")).ToArray();
                Assert.That(bottles,Is.Not.Empty,"The default campaign must display a bottom bottle shelf.");
                var bounds=bottles.Select(b=>RectTransformUtility.CalculateRelativeRectTransformBounds(b.GetComponentInParent<Canvas>().transform,b.transform)).OrderBy(b=>b.center.x).ToArray();
                Assert.That(bounds.All(b=>b.max.y< -108 && Mathf.Abs(b.center.y-bounds[0].center.y)<1),Is.True);
                for(int i=1;i<bounds.Length;i++) Assert.That(bounds[i].min.x,Is.GreaterThanOrEqualTo(bounds[i-1].max.x-.01f));
                foreach(var button in bottles) {
                    string id=button.name.Substring(7);
                    Assert.That(seen.Add(id),Is.True,id);
                    Assert.That(button.GetComponentsInChildren<RawImage>().Any(icon=>icon.texture.name==id && !icon.raycastTarget && icon.color.a>.9f),Is.True,id);
                    Assert.That(button.IsInteractable() && button.image.raycastTarget,Is.True);
                    Assert.That(f.Button(f.Content.IngredientNames[id]),Is.SameAs(button),"No duplicate text list");
                    var label=button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                    label.ForceMeshUpdate();
                    Assert.That(label.textInfo.lineCount,Is.InRange(1,2),label.text);
                    if(label.textInfo.lineCount==2)
                        Assert.That(label.textInfo.lineInfo[1].visibleCharacterCount,Is.GreaterThan(1),label.text);
                }
                if(page<3) { f.Button("다음 재료").onClick.Invoke(); f.Ui.Refresh(); }
            }
            Assert.That(seen,Is.EquivalentTo(f.Owner.Session.Supply));
        }
    }
}
