using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Surlhwa.Domain;
using Surlhwa.Presentation;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Surlhwa.Editor
{
    public static partial class RenewalCapture
    {
        static Vector3 primarySeat;
        // Replay presentation only, over the earned room. Compare the visible result with
        // the same cutout submitted alone using the production camera and alpha cutoff.
        static void CastPass(CampaignController owner)
        {
            var state=owner.Session.State;
            var actors=Object.FindObjectsByType<CharacterView>(FindObjectsSortMode.None)
                .Where(a=>a!=owner.Bartender && a.Renderer.enabled).OrderBy(a=>a.name).ToArray();
            if(state.Phase!=CampaignPhase.Intro || actors.Length!=owner.Session.CurrentEncounter.GuestIds.Count)
                throw new InvalidDataException("Expected visible guests in Intro.");
            var seats=actors.Select(a=>a.transform.position).ToArray();
            var view=Object.FindFirstObjectByType<Q1ProductionView>();
            var camera=owner.Camera; var previous=camera.targetTexture;
            var canvas=owner.Ui.GetComponentInChildren<Canvas>();
            var lines=new List<string>();
            var path=Path.Combine(output,"cast.csv");
            if(!File.Exists(path)) lines.Add("height,shot,slot,actor,material,mesh,sign,artX,artY,footX,footY,pixels,hidden,aboveAnkles,topColor,topY");
            bool cast=CampaignCastView.OwnsGuest(owner.Session.CurrentEncounter.GuestId);
            var solo=seats[0]; var entry=new Vector3(-4.25f,solo.y,-2.65f);
            var exit=CharacterMotionSample.Exit(camera,entry);
            bool muted=!owner.Audio.enabled;
            owner.Audio.enabled=false;
            canvas.enabled=false;
            try {
                foreach(int height in Heights) {
                    var target=RenderTexture.GetTemporary(height*16/9,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                    int unit=height/360;
                    var pixels=new Texture2D(88*unit,92*unit,TextureFormat.RGB24,false);
                    try {
                        camera.targetTexture=target;
                        foreach(var phase in new[]{CampaignPhase.Arriving,CampaignPhase.Departing}) {
                            bool arrival=phase==CampaignPhase.Arriving;
                            foreach(int frame in arrival ? new[]{1,9,17,26,35,44,50,56,60,63,66,69,72,76,78,81,86} :
                                new[]{0,4,6,8,10,12,16,20,26,32,40,48,56,66,80,90}) {
                                string shot=(arrival ? "in" : "out")+frame.ToString("D2");
                                float clock=frame/60f;
                                if(cast) owner.Cast.Refresh(phase,clock,primarySeat);
                                else actors[0].Present(CharacterMotionSample.At(phase,clock,solo,entry,exit));
                                view.ApplyActors();
                                if(arrival && frame==86 && actors.Where((a,i)=>Vector3.Distance(a.transform.position,seats[i])>.001f).Any())
                                    throw new InvalidDataException("Replay moved an earned seat.");
                                Draw(camera,target);
                                var visible=actors.Select(a=>camera.WorldToScreenPoint(a.FeetAnchor.position)).ToArray();
                                if(actors.Length==2 && height==720)
                                    Save(target,new Rect(128,112,672,278),"pair-"+shot);
                                var crops=new Rect[actors.Length];
                                var room=new Color32[actors.Length][];
                                for(int n=0;n<actors.Length;n++) {
                                    var at=visible[n];
                                    if(at.x<-pixels.width/2) continue;
                                    float x=Mathf.Clamp(Mathf.Round(at.x)-38*unit,0,target.width-pixels.width);
                                    crops[n]=new Rect(x,Mathf.Round(at.y)-9*unit,pixels.width,pixels.height);
                                    room[n]=Read(target,pixels,crops[n]);
                                    if(actors.Length==1 && (height==720 || frame==72 || frame==86) && frame!=90)
                                        File.WriteAllBytes(Path.Combine(output,$"{state.SlotIndex}-{shot}-{height}.png"),pixels.EncodeToPNG());
                                }
                                for(int n=0;n<actors.Length;n++) {
                                    if(room[n]==null) continue;
                                    var actor=actors[n]; var foot=visible[n]; var plane=actor.Plane.transform;
                                    var art=camera.WorldToScreenPoint(plane.position);
                                    var node=actor.Renderer.gameObject;
                                    var layer=node.layer; var mask=camera.cullingMask;
                                    var clear=camera.clearFlags; var background=camera.backgroundColor;
                                    try {
                                        node.layer=31; camera.cullingMask=1<<31;
                                        camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Color.magenta;
                                        Draw(camera,target);
                                        var soloPixels=Read(target,pixels,crops[n]);
                                        int covered=0,count=0,upper=0,top=0;
                                        for(int j=0;j<soloPixels.Length;j++) {
                                            var a=soloPixels[j]; var b=room[n][j];
                                            if(a.r>245 && a.b>245 && a.g<12) continue;
                                            count++;
                                            if(Math.Abs(a.r-b.r)<=2 && Math.Abs(a.g-b.g)<=2 && Math.Abs(a.b-b.b)<=2) continue;
                                            covered++; top=j;
                                            if(j/pixels.width>17*unit) upper++;
                                        }
                                        if(count>pixels.width*pixels.height*.65f || count<100 && foot.x>pixels.width/2)
                                            throw new InvalidDataException($"Isolation {node.name} {shot} {count}");
                                        lines.Add(FormattableString.Invariant($"{height},{shot},{state.SlotIndex},{actor.name},{actor.Renderer.sharedMaterial.name},{actor.Plane.sharedMesh.name},{Mathf.Sign(plane.localScale.x)},{art.x:F3},{art.y:F3},{foot.x:F3},{foot.y:F3},{count},{covered},{upper},{ColorUtility.ToHtmlStringRGB(room[n][top])},{top/pixels.width-9*unit}"));
                                    } finally {
                                        camera.cullingMask=mask; camera.backgroundColor=background;
                                        camera.clearFlags=clear; node.layer=layer;
                                    }
                                }
                            }
                        }
                    } finally {
                        camera.targetTexture=previous; RenderTexture.ReleaseTemporary(target); Object.DestroyImmediate(pixels);
                    }
                }
            } finally {
                owner.Audio.enabled=!muted; canvas.enabled=true;
                if(cast) owner.Cast.Refresh(state.Phase,0,primarySeat);
                else actors[0].Present(CharacterMotionSample.At(state.Phase,0,solo,entry,exit));
                view.ApplyActors();
            }
            File.AppendAllLines(path,lines);
        }
        static Color32[] Read(RenderTexture target,Texture2D pixels,Rect region)
        {
            var previous=RenderTexture.active;
            try {
                RenderTexture.active=target; pixels.ReadPixels(region,0,0,false);
                return pixels.GetPixels32();
            } finally { RenderTexture.active=previous; }
        }
    }
}
