using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Surlhwa.Application;
using Surlhwa.ContentIO;
using Surlhwa.Domain;
using Surlhwa.Presentation;
using Object=UnityEngine.Object;

namespace Surlhwa.SpatialTests
{
    public sealed class P11ToolMotionTests
    {
        private sealed class Store:ICampaignSaveStore { public Task SaveAsync(CampaignCheckpoint s)=>Task.CompletedTask; }
        private InputTestFixture inputFixture; private GameObject go; private CampaignSession session; private SliceInputAdapter input; private SliceWorkbenchView view;
        [SetUp] public void Setup()
        {
            inputFixture=new InputTestFixture(); inputFixture.Setup(); InputSystem.AddDevice<Mouse>(); InputSystem.AddDevice<Keyboard>();
            var c=CampaignContentLoader.Load(File.ReadAllText("../Content/Campaign/act7.json"));
            // Presentation-only checkpoint: real brew and adapter, no published save evidence.
            session=CampaignSession.Continue(c,new Store(),new CampaignCheckpoint(1,"123456781234123412341234567890ab",0,CampaignPhase.Brewing,0,null,null,
                new[]{c.Slots[0].EncounterId},Array.Empty<string>(),Array.Empty<string>(),Array.Empty<CommittedService>(),Array.Empty<MemoryReceipt>(),c.KnownSeeds.ToDictionary(x=>x.Key,x=>x.Value),new Dictionary<string,string[]>()));
            go=new GameObject("P11 tool contact"); input=go.AddComponent<SliceInputAdapter>(); input.Bind(session,null,Vector3.zero);
            view=go.AddComponent<SliceWorkbenchView>(); view.Initialize(null); view.ExtendedTools=true;
            var art=AssetDatabase.LoadAssetAtPath<CampaignArtSet>("Assets/Surlhwa/FinalArt/FinalArt.asset"); Assert.That(art,Is.Not.Null); view.ApplyArt(art);
            input.AcceptedCue+=command=>view.ShowAction(command,input.Target,session.Brew);
            input.SelectIngredient("gin"); input.SelectTarget(ContainerRole.Serving);
        }
        [TearDown] public void Teardown() { Object.DestroyImmediate(go); session?.Dispose(); inputFixture.TearDown(); }
        private Transform Find(string name)=>go.GetComponentsInChildren<Transform>(true).Single(x=>x.name==name);
        [TestCase("ice","Ice tongs")][TestCase("gentle","Spoon grip")]
        public void BriefGripRequiresAnAcceptedChangeAndClearsOnInterruption(string command,string name)
        {
            var b=session.Brew;
            void Draw() => view.Refresh(b,input,.02f,null,session.CanInteract);
            if(command=="gentle") {
                input.Command(command); Draw();
                Assert.That(Find(name).gameObject.activeSelf,Is.False);
                b.Pour("gin",ContainerRole.Serving,24);
            } else input.SelectTarget(ContainerRole.Shaker);
            input.Command(command); Draw();
            int revision=b.Revision;
            var tip=Find(name); var before=tip.localPosition;
            Assert.That(tip.gameObject.activeSelf && Find("2D grip").gameObject.activeSelf,Is.True);
            Assert.That(before.x,Is.EqualTo(command=="ice" ? 2.2f : 1.5f).Within(.001f));
            Draw(); Assert.That(tip.localPosition,Is.Not.EqualTo(before));
            session.OpenModal("guide"); input.Step(.02); Draw();
            Assert.That(tip.gameObject.activeSelf || Find("2D grip").gameObject.activeSelf,Is.False);
            session.CloseModal(); input.Step(.02); Draw();
            Assert.That(tip.gameObject.activeSelf,Is.False);
            if(command=="ice") { input.Command(command); Draw(); Assert.That(tip.gameObject.activeSelf,Is.False); }
            Assert.That(b.Revision,Is.EqualTo(revision));
        }
        [Test] public void StirOrbitsWithinTheGlassWithTheSpoonHandleAboveTheRim()
        {
            var b=session.Brew; b.Pour("gin",ContainerRole.Mixing,60); b.AddIce(ContainerRole.Mixing);
            var spoon=Find("Spoon grip"); var hand=Find("2D grip");
            for(int i=0;i<=36;i++) {
                float a=i*Mathf.PI/18;
                var p=new Vector2(Screen.width*.5f,Screen.height*.5f)+30*new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=p}); InputSystem.Update();
                if(i==0) input.Begin("stir");
                input.Step(.07); view.Refresh(b,input,.07f);
                Assert.That(hand.gameObject.activeSelf,Is.True);
                Assert.That(hand.localPosition.y,Is.GreaterThan(.53f));
                Assert.That(spoon.localPosition.x,Is.EqualTo(.75f+.115f*Mathf.Cos(input.SpoonAngle*Mathf.Deg2Rad)).Within(.001f));
                Assert.That(spoon.localPosition.y,Is.InRange(.04f,.32f));
            }
            Assert.That(b.StirAcceptedDegrees,Is.GreaterThan(330));
        }
        [Test] public void ShakerTravelsWithTheHandAndReturnsToItsOriginalSocket()
        {
            var b=session.Brew;
            b.Pour("gin",ContainerRole.Shaker,40); b.AddIce(ContainerRole.Shaker); b.SetShakerClosed(true);
            view.Refresh(b,input,0);
            var body=Find("Shaker 300 ml"); var home=body.localPosition;
            float Sample(float x) {
                InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=new Vector2(x*Screen.width,Screen.height*.5f)});
                InputSystem.Update();
                if(input.ActiveTool==null) input.Begin("shake");
                input.Step(.25); view.Refresh(b,input,.25f);
                var centre=go.transform.InverseTransformPoint(body.TransformPoint(0,.31f,0));
                var hand=Find("2D grip");
                Assert.That(hand.gameObject.activeSelf,Is.True);
                Assert.That(Vector2.Distance(hand.localPosition,centre),Is.LessThan(.12f));
                return hand.localPosition.x;
            }
            float left=Sample(.4f),right=Sample(.6f);
            Assert.That(right-left,Is.GreaterThan(.30f));
            input.Release(); view.Refresh(b,input,.12f);
            Assert.That(body.localPosition,Is.EqualTo(home));
            Assert.That(view.ShakerFillMl,Is.EqualTo(40));
        }
        [TestCase("transfer",ContainerRole.Jigger,"jigger",16)]
        [TestCase("transfer",ContainerRole.Jigger,"jigger",58)]
        [TestCase("strain",ContainerRole.Mixing,"mixing",65)]
        [TestCase("strain",ContainerRole.Mixing,"mixing",195)]
        [TestCase("shaker_transfer",ContainerRole.Shaker,"shaker",60)]
        [TestCase("shaker_strain",ContainerRole.Shaker,"shaker",170)]
        public void TransferKeepsTheSourceLevelAtTheLipAndLandsInsideTheActualBowl(string tool,ContainerRole from,string name,int ml)
        {
            input.ShakerStrainAvailable=true;
            session.Brew.Pour("gin",from,ml);
            input.Begin(tool); input.Step(.1);
            int revision=session.Brew.Revision;
            view.Refresh(session.Brew,input,.1f);
            var stream=Find("Accepted liquid stream").GetComponent<LineRenderer>();
            Assert.That(stream.enabled,Is.True);
            Vector3 start=stream.GetPosition(0),end=stream.GetPosition(1);
            Assert.That(start.y,Is.GreaterThan(.52f));
            Assert.That(Mathf.Abs(start.x-end.x),Is.LessThan(.06f));
            Assert.That(end.y,Is.EqualTo(Find("Actual bowl liquid").GetComponent<MeshFilter>().sharedMesh.bounds.max.y).Within(.001f));
            var fill=Find("Actual "+name+" liquid").GetComponent<MeshFilter>();
            var points=fill.sharedMesh.vertices.Select(v=>go.transform.InverseTransformPoint(fill.transform.TransformPoint(v))).OrderByDescending(v=>v.y).ToArray();
            Assert.That(points[0].y,Is.EqualTo(points[1].y).Within(.001f));
            Assert.That(points.Take(2).Min(p=>Vector2.Distance(p,start)),Is.LessThan(.002f));
            float Area() {
                var v=fill.sharedMesh.vertices;
                return Mathf.Abs(v.Select((point,i)=>Vector3.Cross(point,v[(i+1)%v.Length]).z).Sum()*.5f);
            }
            float tilted=Area();
            Assert.That(tilted,Is.GreaterThan(0));
            Assert.That(session.Brew.Revision,Is.EqualTo(revision));
            input.Release(); view.Refresh(session.Brew,input,.12f);
            Assert.That(Area(),Is.EqualTo(tilted).Within(.00001f));
            Assert.That(session.Brew.Container(from).TotalMl+session.Brew.Container(ContainerRole.Serving).TotalMl,Is.EqualTo(ml));
        }
        [Test] public void ReleaseStopsLiquidImmediatelyWhileTheEmptyGripReturnsWithoutChangingTheBatch()
        {
            input.Begin("pour"); input.Step(.1); view.Refresh(session.Brew,input,.1f);
            Assert.That(Find("Accepted liquid stream").GetComponent<LineRenderer>().enabled,Is.True);
            input.Release(); decimal amount=session.Brew.Container(ContainerRole.Serving).TotalMl; int revision=session.Brew.Revision;
            view.Refresh(session.Brew,input,.03f);
            Assert.That(Find("Accepted liquid stream").GetComponent<LineRenderer>().enabled,Is.False);
            Assert.That(Quaternion.Angle(Find("Selected bottle").localRotation,Quaternion.identity),Is.GreaterThan(1));
            Assert.That(Find("2D grip").gameObject.activeSelf,Is.True);
            view.Refresh(session.Brew,input,.25f);
            Assert.That(Quaternion.Angle(Find("Selected bottle").localRotation,Quaternion.identity),Is.LessThan(.001f));
            Assert.That(Find("2D grip").gameObject.activeSelf,Is.False);
            Assert.That(session.Brew.Revision,Is.EqualTo(revision)); Assert.That(session.Brew.Container(ContainerRole.Serving).TotalMl,Is.EqualTo(amount));
        }
        [Test] public void ModalCancellationNeverLeavesAReturningHandOrStream()
        {
            input.Begin("pour"); input.Step(.1); view.Refresh(session.Brew,input,.1f); session.OpenModal("codex"); input.Step(.1); view.Refresh(session.Brew,input,.01f);
            Assert.That(Find("2D grip").gameObject.activeSelf,Is.False); Assert.That(Find("Accepted liquid stream").GetComponent<LineRenderer>().enabled,Is.False);
        }
        [Test] public void TheAcceptedStreamTargetsTheFluteBowlRatherThanItsStem()
        {
            view.CyclePresentationGlass(); view.CyclePresentationGlass(); view.CyclePresentationGlass();
            input.Begin("pour"); input.Step(.1); view.Refresh(session.Brew,input,.1f);
            var line=Find("Accepted liquid stream").GetComponent<LineRenderer>(); Assert.That(line.enabled,Is.True);
            var serving=Find("Serving glass 180 ml"); var local=serving.InverseTransformPoint(go.transform.TransformPoint(line.GetPosition(1)));
            Assert.That(local.y,Is.GreaterThan(view.ServingFillBottom)); Assert.That(local.y,Is.LessThan(.73f));
        }
        [TestCase("modal")][TestCase("focus")][TestCase("rebind")][TestCase("disable")]
        public void CancellationAlsoClearsAnAlreadyReturningHand(string reason)
        {
            input.Begin("pour"); input.Step(.1); view.Refresh(session.Brew,input,.1f); input.Release(); view.Refresh(session.Brew,input,.02f);
            Assert.That(Find("2D grip").gameObject.activeSelf,Is.True);
            if(reason=="modal") session.OpenModal("codex");
            else if(reason=="focus") session.SetFocus(false);
            else if(reason=="rebind") input.Bind(session,null,Vector3.zero);
            else { input.enabled=false; input.Stop(); }
            input.Step(.01); view.Refresh(session.Brew,input,.01f);
            Assert.That(Find("2D grip").gameObject.activeSelf,Is.False);
            Assert.That(Find("Accepted liquid stream").GetComponent<LineRenderer>().enabled,Is.False);
        }
        [Test] public void ARegripRespondsImmediatelyAndDoesNotReplayTheOldLiquidStep()
        {
            input.Begin("pour"); input.Step(.1); view.Refresh(session.Brew,input,.1f); input.Release(); view.Refresh(session.Brew,input,.03f);
            decimal before=session.Brew.Container(ContainerRole.Serving).TotalMl;
            input.Begin("pour"); view.Refresh(session.Brew,input,.001f);
            Assert.That(Quaternion.Angle(Find("Selected bottle").localRotation,Quaternion.Euler(0,0,-45)),Is.LessThan(.001f));
            Assert.That(Find("Accepted liquid stream").GetComponent<LineRenderer>().enabled,Is.False);
            Assert.That(session.Brew.Container(ContainerRole.Serving).TotalMl,Is.EqualTo(before));
            input.Step(.1); view.Refresh(session.Brew,input,.1f);
            Assert.That(Find("Accepted liquid stream").GetComponent<LineRenderer>().enabled,Is.True);
            Assert.That(session.Brew.Container(ContainerRole.Serving).TotalMl,Is.GreaterThan(before));
        }
    }
}
