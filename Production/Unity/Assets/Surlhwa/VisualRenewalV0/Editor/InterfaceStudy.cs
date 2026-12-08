using System;
using System.IO;
using System.Linq;
using Surlhwa.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Surlhwa.VisualRenewal.Editor
{
    public static class InterfaceStudy
    {
        private const string Root="Assets/Surlhwa/VisualRenewalV0/";
        private const string ScenePath=Root+"Interface/WorkbenchStudy.unity";
        private const string Room="Assets/Surlhwa/Scenes/Bar_Q1_Final.unity";
        private const string Bench="Assets/Surlhwa/BartendingPrototype/Bar_BartendingPrototype.unity";

        [MenuItem("Surlhwa/Visual Renewal V0/Open reading and workbench study")]
        public static void Open()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if(!File.Exists(ScenePath)) CreateScene();
            EditorSceneManager.OpenScene(ScenePath);
        }
        public static void CreateScene()
        {
            var previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool additive=!string.IsNullOrEmpty(previous.path);
            if(!additive && previous.isDirty && !UnityEngine.Application.isBatchMode &&
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,additive?NewSceneMode.Additive:NewSceneMode.Single);
            try {
                var root=new GameObject("Surlhwa reading and workbench study");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                var study=root.AddComponent<InterfaceWorkbenchStudy>();
                var camera=new GameObject("Study camera",typeof(Camera));
                camera.transform.SetParent(root.transform,false);camera.tag="MainCamera"; camera.transform.position=new Vector3(0,0,-10);
                study.studyCamera=camera.GetComponent<Camera>();study.studyCamera.orthographic=true;
                study.studyCamera.clearFlags=CameraClearFlags.SolidColor;study.studyCamera.backgroundColor=Color.black;
                study.typeface=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Surlhwa/SliceAssets/SliceKorean.asset");
                study.workbenchTypeface=AssetDatabase.LoadAssetAtPath<Font>("Assets/Surlhwa/SliceAssets/NotoSansKR-Regular.ttf");
                study.contentBundle=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/GeneratedContent/act7-content.json");
                var cups=new[]{"rye_whiskey","jigger","mixing","rocks","cocktail","shaker","spoon","ice","workbench"};
                study.shells=cups.Select(name=>Texture("ToolsArt",name,true)).ToArray();
                var skins=new[]{"cloth-strip","ledger","recipe-leaf","rocks-study","control-idle","control-focus","control-pressed","control-selected","control-disabled","icon-book","icon-glass","icon-turn"};
                study.surfaces=skins.Select(name=>Texture("Interface",name,false)).ToArray();
                Texture("ToolsArt","liquid-material",false);
                if(File.Exists(Bench)) {
                    var reference=EditorSceneManager.OpenPreviewScene(Bench);
                    try {
                        var model=reference.GetRootGameObjects().SelectMany(g=>g.GetComponents<MonoBehaviour>()).FirstOrDefault(m=>m!=null && m.GetType().Name=="WorkbenchPlayer");
                        if(model!=null) {
                            var data=new SerializedObject(model);
                            string[] names={"glass","iceSound","pour","stir","shake","strain","room"};
                            study.workbenchClips=names.Select(name=>(AudioClip)data.FindProperty(name).objectReferenceValue).ToArray();
                        }
                    } finally {EditorSceneManager.ClosePreviewScene(reference);}
                }
                if(!study.typeface || !study.contentBundle) throw new InvalidOperationException("Missing production content or Korean typeface.");
                if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Could not save the isolated study scene.");
            }
            finally {if(additive) EditorSceneManager.CloseScene(scene,true);}
        }
        private static Texture2D Texture(string folder,string name,bool read)
        {
            string path=Root+folder+"/"+name+".png";
            var import=(TextureImporter)AssetImporter.GetAtPath(path);
            if(import==null)throw new FileNotFoundException(path);
            if(import.filterMode!=FilterMode.Point || import.mipmapEnabled || import.npotScale!=TextureImporterNPOTScale.None ||
                import.textureCompression!=TextureImporterCompression.Uncompressed || import.isReadable!=read || import.wrapMode!=TextureWrapMode.Clamp) {
                import.filterMode=FilterMode.Point;import.mipmapEnabled=false;import.npotScale=TextureImporterNPOTScale.None;
                import.textureCompression=TextureImporterCompression.Uncompressed;import.isReadable=read;import.wrapMode=TextureWrapMode.Clamp;
                import.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static void Build()
        {
            CreateScene();
            string output=Path.GetFullPath("../Temp/VisualRenewalV0/Workbench/SurlhwaV0.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath,Room},
                locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException(report.summary.result.ToString());
            Debug.Log("V0_STUDY_BUILD "+output+" "+report.summary.totalSize);
        }
    }
}
