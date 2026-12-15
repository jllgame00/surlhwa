using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Surlhwa.Domain;
using Surlhwa.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Surlhwa.Editor
{
    // One disposable Play Mode session. Submit both output sizes before the simulation advances.
    [InitializeOnLoad]
    public static class RenewalCapture
    {
        const string Active="Surlhwa.RenewalCapture";
        static readonly int[] Heights={720,1080};
        static readonly List<string> Samples=new List<string>{"height,frame,seconds,mesh,artX,artY,footX,footY"};
        static string output;
        static double start;
        static int lastFrame=-1;
        static bool opened;

        static RenewalCapture() => EditorApplication.update+=Tick;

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
               File.Exists(Path.Combine(run,"samples.csv"))) throw new ArgumentException("Use a fresh capture directory and isolated campaign roots.");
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
                if(start==0) start=EditorApplication.timeSinceStartup;
                if(EditorApplication.timeSinceStartup-start>110) throw new TimeoutException("Final campaign walk");
                var owner=Object.FindFirstObjectByType<CampaignController>();
                if(owner==null || owner.Busy || owner.Ui==null) return;
                if(owner.StartupError!=null) throw new InvalidOperationException(owner.StartupError);
                if(!opened) {
                    if(owner.Saved?.Checkpoint==null) owner.BeginNew(); else owner.ContinueRun();
                    opened=true;
                    return;
                }
                if(owner.Session==null || owner.Session.IsSaving) return;
                var phase=owner.Session.State.Phase;
                if(phase==CampaignPhase.Welcome || phase==CampaignPhase.NightIntro) { owner.Advance(); return; }
                if(phase==CampaignPhase.Arriving || !owner.Ordinary.Renderer.enabled) return;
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
