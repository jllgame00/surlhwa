using UnityEngine;
using UnityEngine.UI;
using Surlhwa.Domain;

namespace Surlhwa.Presentation
{
    // Fixed authored Production composition. No campaign state, camera controls or Q2 path.
    [DefaultExecutionOrder(900)]
    public sealed class Q1ProductionView : MonoBehaviour
    {
        public CampaignController Owner;
        public Transform[] FacingProps;
        public Material PrinceSideQuarter, OrdinaryBackQuarter;
        public bool CaptureOwnsPose;
        public const float CharacterScale=1.12f;
        public const float NormalSize=4.85f;
        public static readonly Quaternion WorldAngle=Quaternion.Euler(38,-28,0);
        public static readonly Quaternion FocusAngle=Quaternion.Euler(28,0,0);
        public bool Focused { get; private set; }
        private Image focusVeil;
        private float revealRemaining;
        private float RevealSeconds => Owner.Art!=null && Owner.Art.RefineToolMotion ? .18f : .22f;
        private float RevealOpacity => Owner.Art!=null && Owner.Art.RefineToolMotion ? .42f : .58f;

        private bool Renewed=>Owner.Art!=null && Owner.Art.RefineMemorySurfaces;
        private Q1Joinery trim;
        private void Awake()
        {
            if(Renewed) trim=new Q1Joinery(transform);
            ApplyView(false);
        }
        private void OnDestroy()=>trim?.Release();
        // Input projection changes immediately. This veil never gates input or progression.
        public void SwitchFocus(bool focused)
        {
            if(focused==Focused) return;
            ApplyView(focused);
            if(focusVeil==null) {
                var veilRoot=new GameObject("Q1 focus reveal",typeof(RectTransform),typeof(Canvas));
                veilRoot.transform.SetParent(transform,false);
                var canvas=veilRoot.GetComponent<Canvas>();
                canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=Owner.Camera;
                canvas.planeDistance=2; canvas.sortingOrder=50;
                var surface=new GameObject("Warm charcoal",typeof(RectTransform),typeof(Image));
                surface.transform.SetParent(veilRoot.transform,false);
                focusVeil=surface.GetComponent<Image>(); focusVeil.raycastTarget=false;
                var rect=focusVeil.rectTransform;
                rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
                rect.offsetMin=rect.offsetMax=Vector2.zero;
            }
            revealRemaining=RevealSeconds;
            focusVeil.color=new Color(.035f,.030f,.028f,RevealOpacity);
            focusVeil.enabled=true;
        }
        public void ApplyView(bool focused, string framing="Normal")
        {
            Focused=focused;
            var camera=Owner.Camera;
            camera.orthographic=true; camera.aspect=16f/9; camera.nearClipPlane=.1f; camera.farClipPlane=100;
            camera.transform.rotation=focused ? FocusAngle : WorldAngle;
            camera.orthographicSize=focused ? 3.7f : NormalSize;
            camera.transform.position=focused ? new Vector3(0,10.089f,-17.209f) : new Vector3(0,.50f,.65f)-camera.transform.forward*30;
            if(!focused && framing=="Wide") camera.orthographicSize=5.75f;
            if(!focused && framing=="Grounding") {
                camera.orthographicSize=1.65f;
                camera.transform.position=new Vector3(-.4f,.62f,-.6f)-camera.transform.forward*30;
            }
            if(FacingProps!=null) foreach(var t in FacingProps) if(t!=null) t.rotation=camera.transform.rotation;
            ApplyActors();
            ApplyWorkbench();
            if(Owner.Memory!=null) Owner.Memory.SetPresentationFacing(camera.transform.rotation);
        }
        public void ApplyActors()
        {
            if(Renewed) ComposeActors(CharacterScale*.80f,CharacterScale*.90f);
            else ComposeActors(CharacterScale,CharacterScale);
        }
        public void ComposeActors(float bartender,float guest)
        {
            foreach(var actor in new[]{Owner.Bartender,Owner.Ordinary,Owner.Prince,Owner.Quixote,Owner.Hamlet,Owner.Faust,Owner.SimCheong,Owner.Odysseus}) {
                if(actor==null || actor.Plane==null || actor.SeatAnchor==null || actor.Renderer==null) continue;
                bool seated=actor!=Owner.Bartender && actor.Plane.sharedMesh==actor.SeatedMesh;
                float scale=Focused ? 1 : actor==Owner.Bartender ? bartender : guest;
                Vector3 depth=Vector3.zero;
                var material=actor==Owner.Prince ? PrinceSideQuarter :
                    actor==Owner.Ordinary && actor.SeatedMaterial!=null && actor.SeatedMaterial.name.StartsWith("OrdinaryCoat") ? OrdinaryBackQuarter : null;
                if(seated) {
                    actor.Renderer.sharedMaterial=!Focused && material!=null ? material : actor.SeatedMaterial;
                    // Presentation surface thickness; pelvis/root/contact and gameplay path stay fixed.
                    bool bun=actor==Owner.Ordinary && actor.SeatedMaterial!=null && actor.SeatedMaterial.name.StartsWith("OrdinaryBun");
                    if(!Focused && (material!=null || bun || actor==Owner.Quixote || actor==Owner.Hamlet || actor==Owner.Faust || actor==Owner.SimCheong || actor==Owner.Odysseus)) depth=Quaternion.Inverse(actor.transform.rotation)*Owner.Camera.transform.forward*.14f;
                }
                // The motion sample's facing and the accepted Q1 contact have one
                // final composition; LateUpdate must not erase the walking turn.
                actor.ComposePresentation(Focused ? FocusAngle : WorldAngle,scale,depth,Owner.Camera,!Focused && material!=null);
            }
            Owner.Cast?.ApplyView(Focused,guest);
            Owner.GetComponent<CampaignCharacterArt>()?.ApplyPresentation();
        }
        private void LateUpdate()
        {
            if(CaptureOwnsPose) return;
            bool brewing=Owner.Session?.State.Phase==CampaignPhase.Brewing;
            if(brewing!=Focused) SwitchFocus(brewing);
            ApplyActors();
            ApplyWorkbench();
            if(Owner.Memory!=null) Owner.Memory.SetPresentationFacing(Owner.Camera.transform.rotation);
            if(focusVeil!=null && focusVeil.enabled) {
                revealRemaining=Mathf.Max(0,revealRemaining-Time.unscaledDeltaTime);
                float t=revealRemaining/RevealSeconds;
                focusVeil.color=new Color(.035f,.030f,.028f,RevealOpacity*t*t);
                if(revealRemaining==0) focusVeil.enabled=false;
            }
        }
        private void OnDisable() { revealRemaining=0; if(focusVeil!=null) focusVeil.enabled=false; }
        private void ApplyWorkbench()
        {
            if(Owner.Workbench==null) return;
            Owner.Workbench.gameObject.SetActive(true);
            // Only the served-glass plane turns for Q1. The tool root/mixing input anchor never move.
            Owner.Workbench.SetPresentationVisibility(Focused && Owner.Ui?.Bench==null,!Focused && Owner.PresentedService!=null,Focused ? FocusAngle : WorldAngle);
        }
    }
}
