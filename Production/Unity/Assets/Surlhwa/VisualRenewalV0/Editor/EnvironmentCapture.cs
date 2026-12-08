using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Surlhwa.ContentIO;
using Surlhwa.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Surlhwa.VisualRenewalV0.Editor
{
    // Run in a disposable Editor session with a copy of an earned checkpoint.
    [InitializeOnLoad]
    public static class EnvironmentCapture
    {
        const string Scene = "Assets/Surlhwa/Scenes/Bar_Q1_Final.unity";
        const string Active = "Surlhwa.V0.Capture";
        static bool continued;
        static double started;

        static EnvironmentCapture() => EditorApplication.update += Tick;

        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("-campaignSaveRoot") || !args.Contains("-campaignHistoryRoot"))
                throw new InvalidOperationException("Pass isolated storage roots for this capture.");
            EditorSceneManager.OpenScene(Scene);
            SessionState.SetBool(Active, true);
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || Time.frameCount < 6) return;
            try
            {
                if (started == 0) started = EditorApplication.timeSinceStartup;
                if (EditorApplication.timeSinceStartup - started > 75) throw new TimeoutException("Campaign capture");
                var owner = UnityEngine.Object.FindFirstObjectByType<CampaignController>();
                if (owner == null || owner.Busy || owner.Ui == null) return;
                if (owner.StartupError != null) throw new InvalidOperationException(owner.StartupError);
                if (!continued)
                {
                    if (owner.Saved?.Checkpoint == null) throw new InvalidOperationException("Missing earned save.");
                    owner.ContinueRun();
                    continued = true;
                    return;
                }
                if (owner.Session == null || owner.Session.IsSaving || Time.frameCount < 18) return;
                var output = Path.GetFullPath("../Validation/PixelCoreV0/Environment");
                Directory.CreateDirectory(output);
                var save = CampaignSaveCodec.Encode(owner.Session.State, owner.Content);
                var file = Path.Combine(owner.StorageRoot, "slot1", "current.json");
                var published = File.ReadAllBytes(file);
                var canvas = owner.Ui.GetComponentInChildren<Canvas>();
                var camera = owner.Camera;
                var pose = camera.worldToCameraMatrix;
                var report = new List<string> { SystemInfo.graphicsDeviceName, owner.Session.State.Phase.ToString() };
                foreach (var treatment in new[] { "before", "after" })
                {
                    if (treatment == "after") EnvironmentStudy.Apply();
                    foreach (int width in new[] { 1280, 1920 })
                    {
                        canvas.enabled = true;
                        Frame(camera, width, Path.Combine(output, $"unity-{treatment}-dialogue-{width}.png"));
                        canvas.enabled = false;
                        Frame(camera, width, Path.Combine(output, $"unity-{treatment}-{width}.png"));
                        report.Add($"{treatment} {width}x{width * 9 / 16} {RenderCost(camera, width)}");
                    }
                    report.Add($"{treatment} enabled renderers = " + UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.enabled && r.gameObject.activeInHierarchy));
                }
                canvas.enabled = true;
                if (pose != camera.worldToCameraMatrix || save != CampaignSaveCodec.Encode(owner.Session.State, owner.Content)
                    || !published.SequenceEqual(File.ReadAllBytes(file))) throw new InvalidOperationException("Camera or campaign state changed.");
                report.Add("Same simulation frame, camera and encoded state. Published checkpoint byte-identical.");
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[]{"Assets/Surlhwa/VisualRenewalV0/Environment"}))
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
                    report.Add($"{texture.name} {texture.width}x{texture.height} {texture.filterMode}, mips {texture.mipmapCount}, estimated object bytes {Profiler.GetRuntimeMemorySizeLong(texture)}");
                }
                File.WriteAllLines(Path.Combine(output, "unity-context.txt"), report);
                SessionState.SetBool(Active, false);
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                SessionState.SetBool(Active, false);
                EditorApplication.Exit(1);
            }
        }

        static void Frame(Camera camera, int width, string path)
        {
            int height = width * 9 / 16;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.aspect = 16f / 9;
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }

        // Fence each render with one pixel of readback. Includes Editor submission and synchronization.
        static string RenderCost(Camera camera, int width)
        {
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, width * 9 / 16, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            try
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                var samples = new double[32];
                for (int i = -8; i < samples.Length; i++)
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
                    if (i >= 0) samples[i] = clock.Elapsed.TotalMilliseconds;
                }
                Array.Sort(samples);
                return $"offscreen submission+readback ms, n=32 after 8 warmups, p50 {samples[15]:F3}, p95 {samples[30]:F3}";
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(pixel);
            }
        }
    }
}
