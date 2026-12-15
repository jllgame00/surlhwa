using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Surlhwa.ContentIO;
using Surlhwa.Domain;
using Surlhwa.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Surlhwa.Editor
{
    // One disposable Play Mode session. Submit both output sizes before the simulation advances.
    [InitializeOnLoad]
    public static partial class RenewalCapture
    {
        const string Active="Surlhwa.RenewalCapture";
        static readonly int[] Heights={720,1080};
        static readonly List<string> Samples=new List<string>{"height,frame,seconds,mesh,artX,artY,footX,footY"};
        static string output;
        static double start;
        static int lastFrame=-1;
        static bool opened;
        static string checkpoints;
        static string[] gallery;
        static int index,settled;
        static bool ui,startedUi;

        static RenewalCapture()
        {
            if(!string.IsNullOrEmpty(SessionState.GetString(Active,""))) EditorApplication.update+=Tick;
        }

        public static void Run()
        {
            var args=Environment.GetCommandLineArgs();
            string Require(string key) {
                int n=Array.IndexOf(args,key);
                if(n<0 || n+1>=args.Length) throw new ArgumentException(key);
                return Path.GetFullPath(args[n+1]);
            }
            var run=Require("-renewalOutput");
            if(Require("-campaignSaveRoot")!=Path.Combine(run,"save") ||
               Require("-campaignHistoryRoot")!=Path.Combine(run,"history") ||
               Directory.Exists(Path.Combine(run,"save")) || File.Exists(Path.Combine(run,"samples.csv")))
                throw new ArgumentException("Use a fresh capture directory and isolated campaign roots.");
            Directory.CreateDirectory(run);
            EditorSceneManager.OpenScene("Assets/Surlhwa/Scenes/Bar_Q1_Final.unity");
            SessionState.SetString(Active,run);
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying || Time.frameCount<6 || lastFrame==Time.frameCount) return;
            if(output==null) output=SessionState.GetString(Active,"");
            if(output.Length==0) return;
            lastFrame=Time.frameCount;
            try {
                if(start==0) {
                    start=EditorApplication.timeSinceStartup;
                    var args=Environment.GetCommandLineArgs();
                    int source=Array.IndexOf(args,"-renewalCheckpoints");
                    if(source>=0) {
                        checkpoints=Path.GetFullPath(args[source+1]);
                        int list=Array.IndexOf(args,"-renewalGallery");
                        if(list<0) throw new ArgumentException("Expected an earned checkpoint list.");
                        gallery=args[list+1].Split(',');
                        ui=args.Contains("-renewalUi");
                    }
                }
                if(EditorApplication.timeSinceStartup-start>180) throw new TimeoutException("Final campaign capture");
                var owner=Object.FindFirstObjectByType<CampaignController>();
                if(owner==null || owner.Busy || owner.Ui==null) return;
                if(owner.StartupError!=null) throw new InvalidOperationException(owner.StartupError);
                if(gallery!=null) { Gallery(owner); return; }
                if(!opened) {
                    if(owner.Saved?.Checkpoint==null) owner.BeginNew(); else owner.ContinueRun();
                    opened=true;
                    return;
                }
                if(owner.Session==null || owner.Session.IsSaving) return;
                var phase=owner.Session.State.Phase;
                if(phase==CampaignPhase.Welcome || phase==CampaignPhase.NightIntro) { owner.Advance(); return; }
                if(phase==CampaignPhase.Arriving || !owner.Ordinary.Renderer.enabled || ++settled<3) return;
                if(phase!=CampaignPhase.Intro) throw new InvalidOperationException(phase.ToString());
                var view=Object.FindFirstObjectByType<Q1ProductionView>();
                var camera=owner.Camera;
                var previous=camera.targetTexture;
                var canvas=owner.Ui.GetComponentInChildren<Canvas>();
                bool visible=canvas.enabled;
                try {
                    canvas.enabled=false;
                    foreach(int height in Heights) {
                        var target=RenderTexture.GetTemporary(height*16/9,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                        try {
                            camera.targetTexture=target;
                            var seat=owner.SoloGuestSeatPosition;
                            var entry=new Vector3(-4.25f,seat.y,-2.65f);
                            // Replay the same native path at exact intervals. GPU readback stalls
                            // change unscaledDeltaTime, so a live readback loop cannot be paired.
                            for(int i=1;i<=90;i++) {
                                var sample=CharacterMotionSample.At(CampaignPhase.Arriving,i/60f,seat,entry,entry);
                                owner.Ordinary.Present(sample);
                                view.ApplyActors();
                                Draw(camera,target);
                                if(i==15 || i==50 || i==72 || i==90)
                                    Save(target,new Rect(0,0,target.width,height),$"arrival-{i:D3}-{height}");
                                if(sample.Walking) Walk(camera,target,owner.Ordinary,i);
                            }
                        } finally { camera.targetTexture=previous; RenderTexture.ReleaseTemporary(target); }
                    }
                } finally { canvas.enabled=visible; view.ApplyActors(); }
                File.WriteAllLines(Path.Combine(output,"samples.csv"),Samples);
                SessionState.EraseString(Active);
                EditorApplication.Exit(0);
            } catch(Exception ex) {
                Debug.LogException(ex);
                SessionState.EraseString(Active);
                EditorApplication.Exit(1);
            }
        }

        static void Gallery(CampaignController owner)
        {
            string label=gallery[index];
            if(label.Length==0 || label.Any(c=>!char.IsLetterOrDigit(c) && c!='-')) throw new ArgumentException(label);
            var slot=Path.Combine(output,"save","slot1");
            bool prepare=label.StartsWith("brew-",StringComparison.Ordinal);
            bool choice=label.StartsWith("choice-",StringComparison.Ordinal);
            bool feedback=label.StartsWith("result-",StringComparison.Ordinal);
            string original=Path.Combine(checkpoints,prepare ? label.Substring(5) : choice || feedback ? label.Substring(7) : label,"slot1","current.json");
            string copy=Path.Combine(slot,"current.json");
            if(ui && !startedUi) {
                var args=Environment.GetCommandLineArgs();
                if(owner.StorageRoot!=Path.Combine(output,"save")) throw new InvalidDataException("Unisolated UI settings.");
                owner.ChangeSettings(owner.MasterVolume,args.Contains("-renewalLarge"),args.Contains("-renewalContrast"));
                owner.Ui.Refresh();
                Capture(owner,"opening"); Pages(owner,"opening");
                startedUi=true; return;
            }
            if(!opened) {
                if(index==0) primarySeat=owner.Ordinary.transform.position;
                Directory.CreateDirectory(slot);
                File.Copy(original,copy,true);
                opened=true;
                owner.ReturnToSavedMenu();
                return;
            }
            if(owner.Session==null) {
                if(owner.Saved?.Checkpoint==null || owner.Saved.RecoveryRequired) throw new InvalidDataException(label);
                owner.ContinueRun();
                return;
            }
            if(owner.Session.IsSaving) return;
            var state=owner.Session.State;
            if((prepare && state.Phase!=CampaignPhase.Brewing) || (choice && state.Phase!=CampaignPhase.Choice) ||
               (feedback && state.Phase!=CampaignPhase.Result)) {
                if(feedback ? state.Phase!=CampaignPhase.Reaction : state.Phase!=CampaignPhase.Intro && state.Phase!=CampaignPhase.Request)
                    throw new InvalidOperationException(label+" reached "+state.Phase);
                owner.Advance();
                return;
            }
            if(++settled<(prepare ? 45 : 8)) return;
            if(state.Phase==CampaignPhase.Intro && Environment.GetCommandLineArgs().Contains("-renewalHold")) {
                if(settled==8) Capture(owner,label+"-rest");
                if(settled<128) return;
            }
            var published=File.ReadAllBytes(prepare || choice || feedback ? copy : original);
            string encoded=CampaignSaveCodec.Encode(state,owner.Content);
            var pose=owner.Camera.worldToCameraMatrix;
            Capture(owner,label);
            if(state.Phase==CampaignPhase.Intro && Environment.GetCommandLineArgs().Contains("-renewalScale")) CompareScale(owner,label);
            if(Environment.GetCommandLineArgs().Contains("-renewalCast")) CastPass(owner);
            if(prepare && Environment.GetCommandLineArgs().Contains("-renewalCounter")) Counter(owner);
            if(owner.Content.Ending!=null && (state.Phase>=CampaignPhase.EndingReady || state.Phase==CampaignPhase.Complete)) {
                var residual=owner.Workbench.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.enabled && !r.forceRenderingOff);
                if(residual!=null) throw new InvalidDataException("Departed service still visible: "+residual.name);
                var resident=owner.transform.Find("Ending empty cleaning glass");
                if(resident==null || !resident.gameObject.activeInHierarchy || resident.GetComponent<Renderer>().forceRenderingOff)
                    throw new InvalidDataException("Resident cleaning glass missing.");
            }
            if(ui && state.Phase==CampaignPhase.Complete) Pages(owner,label);
            if(!File.ReadAllBytes(copy).SequenceEqual(published) ||
               encoded!=CampaignSaveCodec.Encode(state,owner.Content) || state!=owner.Session.State || pose!=owner.Camera.worldToCameraMatrix)
                throw new InvalidOperationException("Capture changed camera or checkpoint.");
            File.AppendAllText(Path.Combine(output,"rooms.tsv"),$"{label}\t{state.SlotIndex}\t{state.Phase}\t{state.Memories.Count}\t{state.Sequence}\n");
            if(++index<gallery.Length) { settled=0; opened=false; return; }
            SessionState.EraseString(Active);
            EditorApplication.Exit(0);
        }

        static void Pages(CampaignController owner,string label)
        {
            foreach(var kind in new[]{"settings","guide","codex"}) {
                owner.OpenModal(kind); owner.Ui.Refresh();
                Capture(owner,label+"-"+kind);
                owner.CloseModal(); owner.Ui.Refresh();
            }
        }

        // Matched Play Mode renders of actual containers in a disposable, earned late service.
        // Exact quantities are projection fixtures. The Player passage covers live input timing.
        static void Counter(CampaignController owner)
        {
            var session=owner.Session; var input=owner.Input; var view=owner.Workbench;
            if(session.Supply.Count!=22 || !session.CanInteract || view.ServingProfile!=0)
                throw new InvalidOperationException("Use the late shelf in a fresh, focused session.");
            void Clear()
            {
                owner.DiscardDrink(); session.ReleaseHeldInput();
                if(session.Brew.Freeze().TotalMl!=0) throw new InvalidDataException("Discard");
            }
            void Present(string label,bool bottle=false)
            {
                var brew=session.Brew;
                int revision=brew.Revision;
                var served=brew.Freeze();
                view.Refresh(brew,input,.1f);
                view.SetPresentationVisibility(true,false);
                owner.Ui.Refresh();
                if(revision!=brew.Revision || view.ServingFillMl!=served.TotalMl || view.VisibleLayerCount!=served.Layers.Count ||
                   view.ShakerFillMl!=brew.Container(ContainerRole.Shaker).TotalMl) throw new InvalidDataException(label);
                Capture(owner,label,bottle ? new Rect(572,330,56,92) : new Rect(512,310,512,176));
                File.AppendAllText(Path.Combine(output,"counter.tsv"),FormattableString.Invariant(
                    $"{label}\t{view.ServingProfile}\t{input.SelectedIngredient}\t{brew.Container(ContainerRole.Jigger).TotalMl}\t{brew.Container(ContainerRole.Mixing).TotalMl}\t{view.ShakerFillMl}\t{served.TotalMl}\t{served.Layers.Count}\t{served.Garnish}\n"));
            }
            void Hold(string tool)
            {
                input.Begin(tool); input.Step(.1);
                if(!input.AcceptedLiquidThisStep) throw new InvalidDataException("No accepted "+tool);
                Present("held-"+tool);
                input.Release(); view.Refresh(session.Brew,input,.12f);
            }
            Clear();
            foreach(string id in session.Supply) {
                input.SelectIngredient(id);
                if(id!=input.SelectedIngredient || id.Any(c=>!char.IsLetterOrDigit(c) && c!='_')) throw new InvalidDataException(id);
                Present("bottle-"+id,true);
                var bottle=view.transform.Find("Selected bottle/Authored bottle").GetComponent<Renderer>();
                if(bottle.sharedMaterial.GetTexture("_BaseMap").name!=id) throw new InvalidDataException("Bottle binding "+id);
            }
            foreach(string level in new[]{"empty","half","full"}) {
                if(level!="empty") foreach(var pair in new[]{(ContainerRole.Jigger,"rye_whiskey"),(ContainerRole.Mixing,"dry_vermouth"),
                    (ContainerRole.Serving,"campari"),(ContainerRole.Shaker,"green_chartreuse")})
                    session.Brew.Pour(pair.Item2,pair.Item1,session.Brew.Container(pair.Item1).CapacityMl/2);
                for(int p=0;p<4;p++) {
                    if(view.ServingProfile!=p) throw new InvalidDataException("Wrong glass for "+level+" "+p);
                    Present(level+"-"+p);
                    view.CyclePresentationGlass();
                }
            }
            Clear(); input.SelectIngredient("rye_whiskey"); Hold("pour");
            session.Brew.Pour("rye_whiskey",ContainerRole.Jigger,40);
            input.SelectTarget(ContainerRole.Mixing); Hold("transfer");
            var b=session.Brew;
            b.Pour("sweet_red_vermouth",ContainerRole.Mixing,60);
            b.AddIce(ContainerRole.Mixing);
            b.Pour("green_chartreuse",ContainerRole.Shaker,110); b.AddIce(ContainerRole.Shaker);
            b.SetShakerClosed(true); Present("closed"); b.SetShakerClosed(false);
            Hold("strain"); Hold("shaker_strain");
            b.Pour("campari",ContainerRole.Serving,60); b.AddIce(ContainerRole.Serving);
            b.Garnish("orange_slice","rim"); Present("iced");
            foreach(bool high in new[]{false,true}) {
                Clear(); b=session.Brew;
                var recipe=owner.Content.Catalog.Recipes["recipe_manwol"];
                foreach(var id in recipe.LayerOrder) {
                    b.Pour(id,ContainerRole.Jigger,recipe.Amounts[id]); b.BeginFloat();
                    b.UpdateFloat(30000000,.2m,high ? .95 : .1); b.EndFlow();
                }
                var layers=b.Freeze().Layers;
                if(layers.Count!=3 || layers.Skip(1).Any(x=>x.LowerBoundaryGood==high)) throw new InvalidDataException("Float boundaries");
                Present(high ? "float-high" : "float-low");
            }
            Clear(); b=session.Brew;
            // Separate input samples from the 42 matched volume records.
            void Grip(string name,string node,bool active=true)
            {
                int revision=b.Revision;
                view.Refresh(b,input,.06f,null,session.CanInteract);
                view.SetPresentationVisibility(true,false);
                var actual=view.transform.Find(node);
                if(b.Revision!=revision || actual==null || actual.gameObject.activeInHierarchy!=active ||
                    view.transform.Find("2D grip").gameObject.activeInHierarchy!=active)
                    throw new InvalidDataException("Contact "+name);
                Capture(owner,name,new Rect(512,310,512,210));
            }
            var pointer=InputSystem.AddDevice<Mouse>();
            void Move(Vector2 p) {
                InputSystem.QueueStateEvent(pointer,new MouseState {position=p});
                InputSystem.Update();
            }
            try {
                input.SelectTarget(ContainerRole.Mixing);
                b.Pour("rye_whiskey",ContainerRole.Mixing,57); input.Command("ice");
                Grip("placing-ice","Ice tongs"); Grip("lifting-tongs","Ice tongs");
                Vector2 origin=owner.Camera.WorldToScreenPoint(view.MixingCenter);
                float r=Screen.height/(2*owner.Camera.orthographicSize)*.25f;
                for(int i=0;i<=24;i++) {
                    float a=i*Mathf.PI/12;
                    Move(origin+r*new Vector2(Mathf.Cos(a),Mathf.Sin(a)));
                    if(i==0) input.Begin("stir");
                    input.Step(.09);
                    if(i%6==0) Grip("stir-"+i,"Spoon grip");
                }
                if(b.StirAcceptedDegrees<330) throw new InvalidDataException("Stir path");
                input.Release(); view.Refresh(b,input,.12f);
                b.Pour("gin",ContainerRole.Shaker,65); b.AddIce(ContainerRole.Shaker); b.SetShakerClosed(true);
                for(int n=0;n<=4;n++) {
                    Move(new Vector2(Screen.width*(.4f+(n%2)*.2f),Screen.height*.5f));
                    if(n==0) input.Begin("shake");
                    input.Step(.25);
                    if(n<2) Grip("shake-"+n,"Shaker 300 ml/Closed lid");
                }
                input.Release(); view.Refresh(b,input,.12f);
                b.Pour("coffee_liqueur",ContainerRole.Serving,43);
                input.Command("gentle"); Grip("gentle","Spoon grip");
                b.Pour("cream",ContainerRole.Jigger,21);
                Move(new Vector2(.45f*Screen.width,.38f*Screen.height)); input.Begin("float"); input.Step(.1);
                if(!input.AcceptedLiquidThisStep) throw new InvalidDataException("Float contact");
                Grip("float-contact","Float spoon support");
                input.Release(); view.Refresh(b,input,.12f);
                Grip("float-release","Float spoon support",false);
            } finally { InputSystem.RemoveDevice(pointer); }
            Clear();
        }

        static void CompareScale(CampaignController owner,string label)
        {
            var view=Object.FindFirstObjectByType<Q1ProductionView>();
            var actors=new[]{owner.Bartender,owner.Ordinary,owner.Prince,owner.Chunhyang,owner.Mongryong,owner.Quixote,owner.Hamlet,owner.Faust,owner.SimCheong,owner.Odysseus};
            var file=Path.Combine(output,"proportions.csv");
            if(!File.Exists(file)) File.WriteAllText(file,"label,candidate,actor,texture,meshHeight,textureHeight,ppu,scale,anchorX,anchorY,hipOrFootErrorPx1080\n");
            try {
                foreach(var row in new[]{("100",1f,1f),("90",.90f,.90f),("80",.80f,.80f),("split",.80f,.90f)}) {
                    view.ComposeActors(Q1ProductionView.CharacterScale*row.Item2,Q1ProductionView.CharacterScale*row.Item3);
                    Capture(owner,label+"-scale-"+row.Item1);
                    foreach(var actor in actors.Where(a=>a!=null && a.Renderer.enabled && a.Renderer.gameObject.activeInHierarchy)) {
                        var mesh=actor.Plane.sharedMesh;
                        var mat=actor.Renderer.sharedMaterial;
                        var texture=mat.GetTexture("_BaseMap");
                        var pixels=texture.height*mat.GetTextureScale("_BaseMap").y;
                        var hip=actor!=owner.Bartender && mesh==actor.SeatedMesh;
                        var marker=hip ? actor.SeatAnchor : actor.FeetAnchor;
                        var sample=hip ? Quaternion.Inverse(Q1ProductionView.FocusAngle)*marker.localPosition : Vector3.zero;
                        var point=owner.Camera.WorldToViewportPoint(marker.position);
                        var actual=owner.Camera.WorldToViewportPoint(actor.Plane.transform.TransformPoint(sample));
                        float error=Vector2.Scale(new Vector2(1920,1080),actual-point).magnitude;
                        if(error>.01f) throw new InvalidDataException("Projected contact changed: "+actor.name);
                        File.AppendAllText(file,FormattableString.Invariant($"{label},{row.Item1},{actor.name},{texture.name},{mesh.bounds.size.y:F5},{pixels:F2},{pixels/mesh.bounds.size.y:F2},{actor.Plane.transform.localScale.x:F4},{point.x*1920:F2},{1080-point.y*1080:F2},{error:F5}\n"));
                    }
                }
            } finally { view.ApplyActors(); }
        }

        static void Capture(CampaignController owner,string label,Rect? logicalCrop=null)
        {
            var camera=owner.Camera;
            var canvas=owner.Ui.GetComponentInChildren<Canvas>();
            float scale=canvas.scaleFactor;
            var previous=camera.targetTexture;
            foreach(int height in Heights) {
                var target=RenderTexture.GetTemporary(height*16/9,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                try {
                    camera.targetTexture=target;
                    canvas.enabled=ui;
                    if(ui) {
                        // Editor Game View resolution is independent of each camera target.
                        canvas.scaleFactor=height/720f;
                        Canvas.ForceUpdateCanvases();
                    }
                    Draw(camera,target);
                    var region=logicalCrop ?? new Rect(0,0,1280,720);
                    var factor=height/720f;
                    Save(target,new Rect(region.position*factor,region.size*factor),$"{label}-{height}");
                    if(ui) foreach(var text in canvas.GetComponentsInChildren<TMPro.TextMeshProUGUI>())
                        if(text.isActiveAndEnabled && !string.IsNullOrWhiteSpace(text.text) && text.isTextOverflowing)
                            throw new InvalidDataException($"Text overflow at {label}/{height}: "+text.text);
                } finally { canvas.enabled=true; canvas.scaleFactor=scale; camera.targetTexture=previous; RenderTexture.ReleaseTemporary(target); }
            }
        }

        static void Draw(Camera camera,RenderTexture target) =>
            RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});

        static void Walk(Camera camera,RenderTexture target,CharacterView actor,int frame)
        {
            var art=camera.WorldToScreenPoint(actor.Plane.transform.position);
            var foot=camera.WorldToScreenPoint(actor.FeetAnchor.position);
            int unit=target.height/360;
            var region=new Rect(Mathf.Round(art.x)-28*unit,Mathf.Round(art.y)-8*unit,56*unit,72*unit);
            Samples.Add(FormattableString.Invariant($"{target.height},{frame},{frame/60f:F6},{actor.Plane.sharedMesh.name},{art.x:F6},{art.y:F6},{foot.x:F6},{foot.y:F6}"));
            string label=$"{target.height}-{frame:D3}";
            Save(target,region,label);
            // The same submission without the cutout isolates resampling from the boards behind it.
            actor.Renderer.enabled=false;
            try { Draw(camera,target); Save(target,region,label+"-back"); }
            finally { actor.Renderer.enabled=true; }
        }

        static void Save(RenderTexture target,Rect region,string name)
        {
            var previous=RenderTexture.active;
            var pixels=new Texture2D((int)region.width,(int)region.height,TextureFormat.RGB24,false);
            try {
                RenderTexture.active=target;
                pixels.ReadPixels(region,0,0,false);
                File.WriteAllBytes(Path.Combine(output,name+".png"),pixels.EncodeToPNG());
            } finally { RenderTexture.active=previous; Object.DestroyImmediate(pixels); }
        }
    }
}
