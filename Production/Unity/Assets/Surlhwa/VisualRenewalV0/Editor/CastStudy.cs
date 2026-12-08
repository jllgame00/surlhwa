using System;
using System.IO;
using System.Linq;
using Surlhwa.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Surlhwa.VisualRenewalV0.Editor
{
    public static class CastStudy
    {
        // Batch fixture: the production meshes, materials, stool anchors and depth pass stay in use.
        public static void Capture()
        {
            if (!UnityEngine.Application.isBatchMode) throw new InvalidOperationException("Run in a disposable batch Editor.");
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Surlhwa/VisualRenewalV0/Cast/CastStudy.png");
            if (atlas == null || atlas.width != 864 || atlas.height != 300 || atlas.filterMode != FilterMode.Point || atlas.mipmapCount != 1)
                throw new InvalidOperationException("Expected a native-size, point-filtered atlas without mipmaps.");
            var scene = EditorSceneManager.OpenScene("Assets/Surlhwa/Scenes/Bar_Q1_Final.unity");
            var stage = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Q1ProductionView>(true)).Single();
            var owner = stage.Owner;
            var seat = owner.Ordinary.transform.position;
            var output = Path.GetFullPath("../Validation/PixelCoreV0/Cast");
            Directory.CreateDirectory(output);
            foreach (var actor in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CharacterView>(true)))
                actor.Show(false, false);
            foreach (var guest in new[] { owner.Prince, owner.Ordinary })
            {
                guest.gameObject.SetActive(true);
                guest.transform.position = seat;
                guest.Show(true, true);
                owner.Bartender.Show(true, false);
                stage.ApplyView(false);
                var tag = guest == owner.Prince ? "prince" : "visitor";
                foreach (var version in new[] { "current", "pixelcore" })
                {
                    if (version == "pixelcore")
                    {
                        SetFrame(owner.Bartender, atlas, 0, 1, 84, 47.5f, 0, 84, 43.5f, 9, 85);
                        if (guest == owner.Prince) SetFrame(guest, atlas, 1, 3, 100, 60, 15, 76, 44.5f, 9, 77);
                        else SetFrame(guest, atlas, 2, 3, 100, 59, 15, 76, 50, 9, 75);
                    }
                    foreach (var width in new[] { 1280, 1920 })
                        SaveCamera(owner.Camera, width, Path.Combine(output, $"unity-{tag}-{version}-{width}.png"));
                }
                owner.Bartender.Renderer.SetPropertyBlock(null);
                guest.Renderer.SetPropertyBlock(null);
                guest.Show(false, false);
            }
            Debug.Log("CAST_V0_CAPTURED two seated fixtures at both output sizes.");
        }

        // Map centre and lower edge of the measured opaque silhouette to its current Q1 peer.
        static void SetFrame(CharacterView actor, Texture2D atlas, int row, int column, int oldCanvasHeight,
            float oldCentre, float oldSole, float oldHeight, float newCentre, float newSole, float newHeight)
        {
            float scale = newHeight / oldHeight;
            var uv = new Vector4(96 * scale / atlas.width, oldCanvasHeight * scale / atlas.height,
                (column * 96 + newCentre - oldCentre * scale) / atlas.width,
                ((2 - row) * 100 + newSole - oldSole * scale) / atlas.height);
            var block = new MaterialPropertyBlock();
            block.SetTexture("_BaseMap", atlas);
            block.SetTexture("_MainTex", atlas);
            block.SetVector("_BaseMap_ST", uv);
            block.SetVector("_MainTex_ST", uv);
            actor.Renderer.SetPropertyBlock(block);
        }

        static void SaveCamera(Camera camera, int width, string path)
        {
            int height = width * 9 / 16;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest { destination = target });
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
    }
}
