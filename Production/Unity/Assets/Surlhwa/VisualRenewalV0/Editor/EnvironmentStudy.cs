using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Surlhwa.VisualRenewalV0.Editor
{
    public static class EnvironmentStudy
    {
        private const string Root = "Assets/Surlhwa/VisualRenewalV0/Environment/";
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            var renderers = new List<MeshRenderer>();
            foreach (var root in scene.GetRootGameObjects())
                renderers.AddRange(root.GetComponentsInChildren<MeshRenderer>(true));

            var bindings = new List<(MeshRenderer renderer, int face, Texture2D texture)>();
            void Bind(string target, int count, int face, string textureName)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + textureName + ".png");
                if (texture == null || texture.filterMode != FilterMode.Point || texture.mipmapCount != 1)
                    throw new InvalidOperationException("Missing point-filtered V0 environment map: " + textureName);
                int found = 0;
                foreach (var renderer in renderers)
                {
                    if (renderer.name != target || !renderer.enabled) continue;
                    if (renderer.sharedMaterials.Length <= face || !renderer.sharedMaterials[face].HasProperty(BaseMap))
                        throw new InvalidOperationException("Unexpected Q1 face layout on " + target);
                    bindings.Add((renderer, face, texture));
                    found++;
                }
                if (found != count)
                    throw new InvalidOperationException($"Expected {count} visible {target} in the active Q1 scene, found {found}.");
            }

            Bind("C_Floor", 1, 4, "Floor");
            Bind("C_RearPlane", 1, 0, "Rear");
            Bind("C_CounterFront", 1, 0, "Panels");
            Bind("C_CounterTop", 1, 4, "Top");
            Bind("C_CounterReturnTop", 2, 4, "ReturnTop");
            Bind("C_CounterReturn", 2, 2, "SidePanels");
            Bind("C_CounterReturn", 2, 3, "SidePanels");
            var properties = new MaterialPropertyBlock();
            foreach (var binding in bindings)
            {
                binding.renderer.GetPropertyBlock(properties, binding.face);
                properties.SetTexture(BaseMap, binding.texture);
                binding.renderer.SetPropertyBlock(properties, binding.face);
            }
            Debug.Log($"V0 environment assigned {bindings.Count} material slots in {scene.name}.");
        }
    }
}
