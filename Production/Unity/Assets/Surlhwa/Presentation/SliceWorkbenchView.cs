using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Surlhwa.Domain;

namespace Surlhwa.Presentation
{
    public sealed class SliceWorkbenchView : MonoBehaviour
    {
        public bool FlatTools; public bool CocktailGlass; public decimal ServingFillMl { get; private set; }
        public bool ExtendedTools; public decimal ShakerFillMl { get; private set; } public int VisibleLayerCount { get; private set; }
        private int glassProfile;
        public int ServingProfile => glassProfile>=2 ? glassProfile : CocktailGlass ? 1 : 0;
        public float ServingStemTop => ServingProfile==3 ? .285f : art!=null ? .267f : .17f;
        public float ServingFillBottom => ServingProfile==3 ? .30f : ServingProfile==2 ? .045f : CocktailGlass ? (art!=null ? .275f : .19f) : (art!=null ? .065f : .035f);
        private float BowlHeight => ServingProfile==3 ? .43f : ServingProfile==2 ? .575f : CocktailGlass ? (art!=null ? .245f : .33f) : (art!=null ? .40f : .44f);
        private float RocksBottomWidth => ServingProfile==3 ? (art?.LiquidShader!=null ? .041f : .003f) : ServingProfile==2 ? .13f : art!=null ? .144f : .16f;
        private float RocksTopWidth => ServingProfile==3 ? .078f : ServingProfile==2 ? .15f : art!=null ? .17f : .18f;
        public void CyclePresentationGlass()
        {
            glassProfile=(ServingProfile+1)%(art!=null && art.TallGlass!=null && art.Flute!=null ? 4 : 2);
            CocktailGlass=glassProfile==1;
        }
        public Vector3 MixingCenter => transform.TransformPoint(new Vector3(.75f,.4f,0));
        private readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>(); private readonly List<Transform> depth=new List<Transform>();
        private Transform bottle,jigger,mixing,serving,spoon,hand; private MeshFilter jiggerFill,mixingFill,servingFill;
        private GameObject mixingIce,servingIce,cherry; private LineRenderer servingOutline,servingRim,stream; private Material liquid;
        private bool initialized; private int lastRevision=-1,lastGlass=-1;
        private BrewingSession lastBrew; private ServiceSnapshot lastServed;
        private Transform shaker; private MeshFilter shakerFill; private GameObject shakerIce,shakerLid,orange,zest;
        private Vector3 servingHome;
        private readonly List<MeshFilter> layerFills=new List<MeshFilter>();
        private CampaignArtSet art; private GameObject rocksShell,cocktailShell,tallShell,fluteShell; private Transform floatSpoon,strainer;
        private Material bottleSurface; private string picturedIngredient;
        private LineRenderer spoonRunoff;
        private MeshFilter tipped; private Vector3 lip; private Quaternion tip;
        private Transform tongs; private BrewingSession actionBatch;
        private ContainerRole actionTarget; private bool placingIce; private float actionTime;
        private MeshFilter servingIceArt,jiggerIceArt,mixingIceArt,shakerIceArt;
        private Renderer[] presentationRenderers;
        private int presentationOwnedCount=-1;
        private Transform releasedGrip; private string releasedTool;
        private Vector3 releasePosition; private Quaternion releaseRotation; private float returnElapsed;
        public void SetServingPresentationPosition(Vector3? worldPosition)
        {
            // Scene teardown may destroy this child before CampaignCastView.OnDisable.
            if(!initialized || serving==null) return;
            if(worldPosition.HasValue) serving.position=worldPosition.Value;
            else serving.localPosition=servingHome;
        }
        // Q1 visibility only: the existing serving subtree still displays actual Brew/ServiceSnapshot data.
        public void SetPresentationVisibility(bool focused,bool hasServed,Quaternion? servingFacing=null)
        {
            if(!initialized) return;
            if(presentationOwnedCount!=owned.Count) {
                presentationRenderers=GetComponentsInChildren<Renderer>(true);
                presentationOwnedCount=owned.Count;
            }
            foreach(var renderer in presentationRenderers)
                renderer.forceRenderingOff=!focused && (!hasServed || !renderer.transform.IsChildOf(serving));
            serving.rotation=servingFacing ?? transform.rotation;
        }
        public void ApplyArt(CampaignArtSet source)
        {
            if(!initialized || source==null || art!=null) return;
            art=source;
            if(art.LiquidShader!=null)
                foreach(var fill in new[]{jiggerFill,mixingFill,servingFill})
                    fill.GetComponent<Renderer>().sharedMaterial.shader=art.LiquidShader;
            // Opaque production bottle must leave the bartender's face readable.
            bottle.localPosition=new Vector3(-1.20f,.02f,0);
            foreach(var node in new[]{bottle,jigger,mixing,serving})
                foreach(var line in node.GetComponentsInChildren<LineRenderer>()) line.enabled=false;
            foreach(string name in new[]{"Bottle glass","Label"}) bottle.Find(name).gameObject.SetActive(false);
            bottleSurface=Shell(bottle,"Authored bottle",new Rect(-.15f,0,.30f,.68f),art.Bottle).GetComponent<Renderer>().sharedMaterial;
            Shell(jigger,"Authored jigger",new Rect(-.17f,0,.34f,.40f),art.Jigger);
            Shell(mixing,"Authored mixing glass",new Rect(-.245f,0,.49f,.57f),art.Mixing);
            rocksShell=Shell(serving,"Authored rocks glass",new Rect(-.21f,0,.42f,.52f),art.Rocks);
            cocktailShell=Shell(serving,"Authored cocktail glass",new Rect(-.26f,0,.52f,.56f),art.Cocktail);
            if(art.TallGlass!=null) tallShell=Shell(serving,"Authored tall glass",new Rect(-.18f,0,.36f,.66f),art.TallGlass);
            if(art.Flute!=null) fluteShell=Shell(serving,"Authored flute",new Rect(-.11f,0,.22f,.77f),art.Flute);
            foreach(var child in spoon.GetComponentsInChildren<Renderer>()) child.enabled=false;
            Shell(spoon,"Authored stir spoon",art.LiquidShader!=null ? new Rect(-.044f,-.035f,.088f,.68f) : new Rect(-.027f,-.035f,.054f,.48f),art.Spoon);
            floatSpoon=Node("Float spoon support",new Vector3(1.5f,.52f,-.06f));
            Shell(floatSpoon,"Authored float spoon",art.LiquidShader!=null ? new Rect(-.066f,-.041f,.528f,.082f) : new Rect(-.035f,-.045f,.70f,.09f),art.FloatSpoon);
            if(art.LiquidShader!=null) floatSpoon.localRotation=Quaternion.Euler(0,0,9);
            // Preserve a readable one-pixel metal handle when the source's narrow
            // stem falls between Point-sampled pixels at the 720p camera scale.
            if(art.LiquidShader==null) Outline(floatSpoon,new[]{new Vector3(.04f,0,-.05f),new Vector3(.62f,0,-.05f)},Mat(new Color(.68f,.72f,.70f)),false,.014f);
            spoonRunoff=Outline(transform,new[]{Vector3.zero,Vector3.zero},liquid,false,.010f);
            spoonRunoff.gameObject.name="Accepted spoon runoff"; spoonRunoff.enabled=false;
            strainer=Node("Strainer on source",new Vector3(0,.53f,-.05f),mixing);
            Shell(strainer,"Authored strainer",new Rect(-.16f,-.12f,.32f,.32f),art.Strainer);
            foreach(var ice in new[]{mixingIce,servingIce}) {
                foreach(Transform child in ice.transform) child.gameObject.SetActive(false);
                var shell=Shell(ice.transform,"Authored actual ice",new Rect(-.16f,.11f,.32f,.23f),art.Ice);
                if(ice==servingIce) servingIceArt=shell.GetComponent<MeshFilter>();
                else mixingIceArt=shell.GetComponent<MeshFilter>();
            }
            if(art.LiquidShader!=null)
                jiggerIceArt=Shell(jigger,"Measured cup ice",new Rect(-.06f,.25f,.12f,.10f),art.Ice).GetComponent<MeshFilter>();
            if(art.Tongs!=null) {
                tongs=Node("Ice tongs",Vector3.zero);
                Shell(tongs,"Silver tongs",new Rect(-.09f,0,.18f,.44f),art.Tongs);
                tongs.gameObject.SetActive(false);
            }
        }
        private GameObject Shell(Transform parent,string name,Rect rect,Texture2D texture,Rect? sourcePixels=null)
        {
            var material=Mat(Color.white); material.SetTexture("_BaseMap",texture);
            material.SetFloat("_AlphaClip",1); material.SetFloat("_Cutoff",.4f); material.SetFloat("_ZWrite",1);
            material.EnableKeyword("_ALPHATEST_ON"); material.renderQueue=2450;
            var shell=Quad(parent,name,rect,material,-.04f);
            if(sourcePixels.HasValue) {
                var p=sourcePixels.Value; float l=p.xMin/texture.width,r=p.xMax/texture.width,b=1-p.yMax/texture.height,t=1-p.yMin/texture.height;
                shell.sharedMesh.uv=new[]{new Vector2(l,b),new Vector2(l,t),new Vector2(r,t),new Vector2(r,b)};
            }
            return shell.gameObject;
        }
        public void Initialize(Texture2D grip)
        {
            if(initialized) return; initialized=true; transform.rotation=Quaternion.Euler(28,0,0);
            var edge=Mat(new Color(.75f,.81f,.78f)); liquid=Mat(new Color(.64f,.4f,.19f)); var iron=Mat(new Color(.63f,.65f,.62f));
            bottle=Node("Selected bottle",new Vector3(-.65f,.02f,0));
            Outline(bottle,new[]{new Vector3(-.13f,0,0),new Vector3(-.15f,.4f,0),new Vector3(-.06f,.48f,0),new Vector3(-.05f,.67f,0),new Vector3(.05f,.67f,0),new Vector3(.06f,.48f,0),new Vector3(.15f,.4f,0),new Vector3(.13f,0,0)},edge,true);
            Quad(bottle,"Bottle glass",new Rect(-.12f,.04f,.24f,.35f),Mat(new Color(.19f,.3f,.24f)),.02f);
            Quad(bottle,"Label",new Rect(-.1f,.17f,.2f,.15f),Mat(new Color(.74f,.65f,.45f)),-.02f);
            jigger=Node("Jigger 60 ml",Vector3.zero); mixing=Node("Mixing glass 300 ml",new Vector3(.75f,0,0)); serving=Node("Serving glass 180 ml",new Vector3(1.5f,0,0));
            servingHome=serving.localPosition;
            Outline(jigger,new[]{new Vector3(-.16f,.39f,0),new Vector3(-.07f,.2f,0),new Vector3(-.12f,0,0),new Vector3(.12f,0,0),new Vector3(.07f,.2f,0),new Vector3(.16f,.39f,0)},iron,true);
            Outline(mixing,new[]{new Vector3(-.23f,.55f,0),new Vector3(-.19f,0,0),new Vector3(.19f,0,0),new Vector3(.23f,.55f,0)},edge,false);
            servingOutline=Outline(serving,new Vector3[4],edge,false);
            foreach(var item in new[]{jigger,mixing,serving}) {
                float width=item==mixing ? .23f : .16f, y=item==jigger ? .39f : .55f;
                var rim=Node("Shallow rim",Vector3.zero,item); depth.Add(rim);
                var rimLine=Outline(rim,new[]{new Vector3(-width,y,0),new Vector3(-width,y,.08f),new Vector3(width,y,.08f),new Vector3(width,y,0)},edge,false); if(item==serving) servingRim=rimLine;
            }
            jiggerFill=Quad(jigger,"Actual jigger liquid",new Rect(0,0,0,0),Mat(Color.white),.015f);
            mixingFill=Quad(mixing,"Actual mixing liquid",new Rect(0,0,0,0),Mat(Color.white),.015f);
            servingFill=Quad(serving,"Actual bowl liquid",new Rect(0,0,0,0),Mat(Color.white),.015f);
            mixingIce=Ice(mixing); servingIce=Ice(serving); cherry=Quad(serving,"Cherry in glass",new Rect(.075f,.3f,.07f,.07f),Mat(new Color(.52f,.14f,.15f)),-.02f).gameObject;
            spoon=Node("Spoon grip",new Vector3(.75f,.4f,-.04f)); Outline(spoon,new[]{Vector3.zero,new Vector3(.12f,.32f,0)},iron,false,.018f);
            Quad(spoon,"Spoon bowl",new Rect(-.035f,-.03f,.07f,.09f),iron,0);
            hand=Node("2D grip",Vector3.zero);
            if(grip!=null) { var mat=Mat(Color.white); mat.SetTexture("_BaseMap",grip); mat.SetFloat("_AlphaClip",1); mat.SetFloat("_Cutoff",.4f); mat.EnableKeyword("_ALPHATEST_ON"); mat.renderQueue=2450; Quad(hand,"Pixel hand",new Rect(-.10f,-.07f,.24f,.18f),mat,-.07f); }
            else Debug.LogWarning("Slice hand artwork missing; logical actions remain available.");
            stream=Outline(transform,new[]{Vector3.zero,Vector3.zero},liquid,false,.012f); stream.gameObject.name="Accepted liquid stream";
            hand.gameObject.SetActive(false); stream.enabled=false;
        }
        private Transform Node(string label,Vector3 position,Transform parent=null)
        { var t=new GameObject(label).transform; t.SetParent(parent ?? transform,false); t.localPosition=position; return t; }
        private Material Mat(Color color)
        { var m=new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor",color); m.SetFloat("_Cull",0); owned.Add(m); return m; }
        private LineRenderer Outline(Transform parent,Vector3[] points,Material mat,bool loop,float width=.012f)
        {
            var line=Node("Outline",Vector3.zero,parent).gameObject.AddComponent<LineRenderer>(); line.useWorldSpace=false; line.sharedMaterial=mat; line.widthMultiplier=width;
            line.positionCount=points.Length; line.SetPositions(points); line.loop=loop; line.shadowCastingMode=ShadowCastingMode.Off; return line;
        }
        private MeshFilter Quad(Transform parent,string label,Rect rect,Material mat,float z)
        {
            var node=Node(label,Vector3.zero,parent); var f=node.gameObject.AddComponent<MeshFilter>(); f.sharedMesh=new Mesh(); owned.Add(f.sharedMesh);
            var r=node.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial=mat; r.shadowCastingMode=ShadowCastingMode.Off;
            SetQuad(f,rect.xMin,rect.xMax,rect.yMin,rect.yMax,z); return f;
        }
        private static void SetQuad(MeshFilter f,float left,float right,float bottom,float top,float z)
        { var m=f.sharedMesh; m.Clear(); m.vertices=new[]{new Vector3(left,bottom,z),new Vector3(left,top,z),new Vector3(right,top,z),new Vector3(right,bottom,z)}; m.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right}; m.triangles=new[]{0,1,2,0,2,3}; m.RecalculateBounds(); }
        private GameObject Ice(Transform parent)
        { var group=Node("Actual ice",Vector3.zero,parent); var mat=Mat(new Color(.61f,.74f,.78f)); for(int n=0;n<3;n++) Quad(group,"Cube",new Rect(-.14f+n*.09f,.16f+n%2*.08f,.085f,.075f),mat,-.025f); return group.gameObject; }
        private static void PlaceIce(MeshFilter ice,MeshFilter fill,float floor,float rim,float radius,float height,float depth=-.018f)
        {
            float y=Mathf.Clamp(fill.sharedMesh.bounds.max.y-height*.64f,floor,rim-height);
            SetQuad(ice,-radius,radius,y,y+height,depth);
        }
        private static Color IngredientColor(string id)
        {
            switch(id) {
                case "whiskey": return new Color32(191,111,46,255);
                case "rye_whiskey": return new Color32(180,91,36,255);
                case "vermouth": return new Color32(210,172,98,255);
                case "sweet_red_vermouth": return new Color32(129,47,39,255);
                case "dry_vermouth": return new Color32(215,202,156,255);
                case "angostura_bitters": return new Color32(100,47,32,255);
                case "campari": return new Color32(190,53,40,255);
                case "coffee_liqueur": return new Color32(81,43,33,255);
                case "cream": return new Color32(241,221,174,255);
                case "lemon_juice": case "fresh_lemon_juice": return new Color32(230,195,99,255);
                case "simple_syrup": return new Color32(214,196,151,255);
                case "fernet": return new Color32(104,58,38,255);
                case "champagne": return new Color32(224,181,99,255);
                case "green_chartreuse": return new Color32(148,174,61,255);
                case "maraschino_luxardo": return new Color32(210,201,176,255);
                case "fresh_lime_juice": return new Color32(182,198,109,255);
                default: return new Color32(166,196,190,255);
            }
        }
        private Color Tint(ContainerReadModel c)
            => Tint(c.Amounts,c.TotalMl);
        private Color Tint(IReadOnlyDictionary<string,decimal> amounts,decimal total)
        {
            if(total==0) return Color.clear;
            Color sum=Color.clear;
            foreach(var a in amounts) sum+=IngredientColor(a.Key)*(float)(a.Value/total);
            sum.a=1; return sum;
        }
        private void FrustumFill(MeshFilter f,float bottomWidth,float topWidth,float bottom,float height,float fraction,float z=.015f)
        {
            float width=Mathf.Pow(Mathf.Lerp(bottomWidth*bottomWidth*bottomWidth,topWidth*topWidth*topWidth,fraction),1f/3);
            float top=bottom+height*(width-bottomWidth)/(topWidth-bottomWidth);
            if(f!=tipped) { FillBand(f,bottomWidth,width,bottom,top,z); return; }

            // Preserve the projected area. The level through the lip cuts either the base or the far wall.
            float area=(bottomWidth+width)*Mathf.Clamp(top-bottom,0,height);
            float side=f==shakerFill ? -1 : 1;
            lip=new Vector3(side*topWidth,bottom+height,z);
            var heel=new Vector3(side*bottomWidth,bottom,z);
            Vector3 other;
            var m=f.sharedMesh; m.Clear();
            if(area<bottomWidth*height) {
                other=new Vector3(side*(bottomWidth-2*area/height),bottom,z);
                m.vertices=new[]{other,lip,heel};
                m.uv=new[]{Vector2.up,Vector2.one,new Vector2(.5f,0)};
                m.triangles=new[]{0,1,2};
            } else {
                float drop=Mathf.Max(0,((bottomWidth+topWidth)*height-area)/topWidth);
                other=new Vector3(-side*Mathf.Lerp(topWidth,bottomWidth,drop/height),lip.y-drop,z);
                m.vertices=new[]{new Vector3(-heel.x,bottom,z),other,lip,heel};
                m.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
                m.triangles=new[]{0,1,2,0,2,3};
            }
            m.RecalculateBounds();
            tip=Quaternion.Euler(0,0,-side*Mathf.Atan2(lip.y-other.y,Mathf.Abs(lip.x-other.x))*Mathf.Rad2Deg);
        }
        private static void FillBand(MeshFilter f,float bottomWidth,float width,float bottom,float top,float z)
        {
            var m=f.sharedMesh; m.Clear();
            m.vertices=new[]{new Vector3(-bottomWidth,bottom,z),new Vector3(-width,top,z),new Vector3(width,top,z),new Vector3(bottomWidth,bottom,z)};
            m.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            m.triangles=new[]{0,1,2,0,2,3}; m.RecalculateBounds();
        }
        public void ShowAction(string command,ContainerRole target,BrewingSession batch)
        {
            placingIce=command=="ice";
            actionBatch=tongs!=null && (placingIce || command=="gentle") ? batch : null;
            actionTarget=target; actionTime=0;
        }
        public void Refresh(BrewingSession brew,SliceInputAdapter adapter,float seconds,ServiceSnapshot served=null,bool canInteract=true)
        {
            if(!initialized) return;
            if(ExtendedTools && shaker==null) BuildExtendedTools();
            if(art?.SupplyBottles!=null && picturedIngredient!=adapter?.SelectedIngredient) {
                picturedIngredient=adapter?.SelectedIngredient;
                var selected=art.SupplyBottles.FirstOrDefault(t=>t!=null && t.name==picturedIngredient);
                bottleSurface.SetTexture("_BaseMap",selected ?? art.Bottle);
            }
            foreach(var d in depth) d.gameObject.SetActive(!FlatTools);
            var zero=brew==null;
            bool renewed=art?.LiquidShader!=null;
            string tool=adapter?.ActiveTool;
            var source=!renewed ? null : tool=="transfer" || tool=="float" ? jiggerFill :
                tool=="strain" ? mixingFill : tool=="shaker_transfer" || tool=="shaker_strain" ? shakerFill : null;
            if(brew!=lastBrew || served!=lastServed || lastRevision!=(brew?.Revision ?? -1) || lastGlass!=ServingProfile || source!=tipped)
            {
                tipped=source;
                lastBrew=brew; lastServed=served;
                lastRevision=brew?.Revision ?? -1; lastGlass=ServingProfile;
                decimal j=brew?.Container(ContainerRole.Jigger).TotalMl ?? 0,m=brew?.Container(ContainerRole.Mixing).TotalMl ?? 0;
                ServingFillMl=brew?.Container(ContainerRole.Serving).TotalMl ?? served?.TotalMl ?? 0;
                // Authored metal uses a small upper-cup cutaway; measured liquid remains visible.
                if(art!=null) FrustumFill(jiggerFill,.035f,.132f,.235f,.135f,(float)(j/60m),-.05f);
                else FrustumFill(jiggerFill,.065f,.145f,.22f,.15f,(float)(j/60m));
                FrustumFill(mixingFill,.175f,.215f,art!=null ? .04f : .025f,.49f,(float)(m/300m));
                jiggerFill.gameObject.SetActive(j>0); mixingFill.gameObject.SetActive(m>0); servingFill.gameObject.SetActive(ServingFillMl>0);
                var outline=CocktailGlass ? new[]{new Vector3(-.17f,0,0),new Vector3(.17f,0,0),Vector3.zero,new Vector3(0,.18f,0),new Vector3(-.25f,.54f,0),new Vector3(.25f,.54f,0),new Vector3(0,.18f,0)} :
                    new[]{new Vector3(-.20f,.5f,0),new Vector3(-.18f,.01f,0),new Vector3(.18f,.01f,0),new Vector3(.20f,.5f,0)};
                servingOutline.positionCount=outline.Length; servingOutline.SetPositions(outline);
                float rimWidth=CocktailGlass ? .25f : .20f,rimHeight=CocktailGlass ? .54f : .5f;
                if(ServingProfile>=2) { rimWidth=ServingProfile==2 ? .17f : .10f; rimHeight=ServingProfile==2 ? .64f : .74f; }
                servingRim.SetPositions(new[]{new Vector3(-rimWidth,rimHeight,0),new Vector3(-rimWidth,rimHeight,.08f),new Vector3(rimWidth,rimHeight,.08f),new Vector3(rimWidth,rimHeight,0)});
                if(CocktailGlass) {
                    float h=Mathf.Pow((float)(ServingFillMl/180m),1f/3),top=ServingFillBottom+BowlHeight*h,w=.23f*h; var mesh=servingFill.sharedMesh; mesh.Clear();
                    mesh.vertices=new[]{new Vector3(0,ServingFillBottom,.015f),new Vector3(-w,top,.015f),new Vector3(w,top,.015f)};
                    mesh.uv=new[]{new Vector2(.5f,0),Vector2.up,Vector2.one}; mesh.triangles=new[]{0,1,2}; mesh.RecalculateBounds();
                } else FrustumFill(servingFill,RocksBottomWidth,RocksTopWidth,ServingFillBottom,BowlHeight,(float)(ServingFillMl/180m));
                mixingIce.SetActive(!zero && brew.Container(ContainerRole.Mixing).HasIce); servingIce.SetActive(brew?.Container(ContainerRole.Serving).HasIce ?? served?.HasIce ?? false); cherry.SetActive((brew?.GarnishId ?? served?.Garnish)=="cherry");
                cherry.transform.localPosition=ServingProfile==3 ? new Vector3(-.11f,.29f,0) :
                    CocktailGlass ? new Vector3(-.06f,.10f,0) : Vector3.zero;
                if(art?.LiquidShader!=null) {
                    jiggerIceArt.gameObject.SetActive(!zero && brew.Container(ContainerRole.Jigger).HasIce);
                    PlaceIce(jiggerIceArt,jiggerFill,.248f,.37f,.053f,.08f,-.056f);
                    PlaceIce(mixingIceArt,mixingFill,.04f,.53f,.16f,.23f);
                    if(ServingProfile==3) PlaceIce(servingIceArt,servingFill,.322f,.72f,.041f,.115f);
                    else if(ServingProfile==2) PlaceIce(servingIceArt,servingFill,.05f,.61f,.12f,.195f);
                    else if(CocktailGlass) PlaceIce(servingIceArt,servingFill,.37f,.51f,.084f,.12f);
                    else PlaceIce(servingIceArt,servingFill,.067f,.46f,.14f,.20f);
                    float y=Mathf.Clamp(servingFill.sharedMesh.bounds.max.y-.058f,
                        ServingProfile==3 ? .41f : CocktailGlass ? .38f : ServingFillBottom+.008f,ServingFillBottom+BowlHeight-.07f);
                    cherry.transform.localPosition=new Vector3(ServingProfile==3 ? -.11f : CocktailGlass ? -.07f : -.044f,y-.3f,0);
                } else if(servingIceArt!=null) {
                    if(ServingProfile==3) SetQuad(servingIceArt,-.055f,.055f,.49f,.70f,-.04f);
                    else if(ServingProfile==2) SetQuad(servingIceArt,-.12f,.12f,.22f,.45f,-.04f);
                    else if(CocktailGlass) SetQuad(servingIceArt,-.085f,.085f,.39f,.51f,-.04f);
                    else SetQuad(servingIceArt,-.14f,.14f,.16f,.36f,-.04f);
                }
                if(ExtendedTools) RefreshExtended(brew,served);
                if(!zero) { jiggerFill.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor",Tint(brew.Container(ContainerRole.Jigger))); mixingFill.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor",Tint(brew.Container(ContainerRole.Mixing))); servingFill.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor",Tint(brew.Container(ContainerRole.Serving))); }
                else if(served!=null) servingFill.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor",Tint(served.Amounts,served.TotalMl));
            }
            bottle.localRotation=Quaternion.Euler(0,0,tool=="pour" || tool=="splash" ? -45 : 0);
            if(art!=null) {
                rocksShell.SetActive(ServingProfile==0); cocktailShell.SetActive(ServingProfile==1);
                if(tallShell!=null) tallShell.SetActive(ServingProfile==2); if(fluteShell!=null) fluteShell.SetActive(ServingProfile==3);
                floatSpoon.gameObject.SetActive(tool=="float"); strainer.gameObject.SetActive(tool=="strain" || tool=="shaker_strain");
                strainer.SetParent(tool=="shaker_strain" ? shaker : mixing,false); strainer.localPosition=new Vector3(0,.53f,-.05f);
                float support=renewed ? ServingFillBottom+BowlHeight+.071f : .51f+(ServingProfile==2 ? .12f : ServingProfile==3 ? .22f : 0);
                floatSpoon.localPosition=new Vector3(1.5f,support+(adapter?.FloatHeight ?? 0)*.25f,-.06f);
                // Put the tilted source mouth just above the supported spoon. The adapter
                // still owns height/flow; visual placement never delivers any liquid.
                jigger.localPosition=!renewed && tool=="float" ? floatSpoon.localPosition+new Vector3(-.319f,-.144f,-.02f) : Vector3.zero;
            }
            jigger.localRotation=Quaternion.Euler(0,0,tool=="transfer" || tool=="float" ? -55 : 0); mixing.localRotation=Quaternion.Euler(0,0,tool=="strain" ? -55 : 0);
            if(shaker!=null) { shaker.localRotation=Quaternion.Euler(0,0,tool=="shake" ? adapter.ShakePosition*25 : tool=="shaker_transfer" || tool=="shaker_strain" ? -55 : 0); shaker.localPosition=new Vector3(2.2f+(tool=="shake" ? adapter.ShakePosition*.12f : 0),0,0); }
            spoon.localRotation=Quaternion.Euler(0,0,adapter?.SpoonAngle ?? 0); spoon.gameObject.SetActive(tool=="stir"); hand.gameObject.SetActive(tool!=null);
            Transform grip=tool=="pour" || tool=="splash" ? bottle : tool=="transfer" || tool=="float" ? jigger : tool=="strain" ? mixing : tool=="shake" || tool=="shaker_transfer" || tool=="shaker_strain" ? shaker : spoon;
            stream.enabled=adapter!=null && adapter.AcceptedLiquidThisStep;
            if(renewed) {
                bottle.localPosition=new Vector3(-1.20f,.02f,0);
                mixing.localPosition=new Vector3(.75f,0,0);
                spoon.localPosition=new Vector3(.75f,.4f,-.04f);
                spoon.localRotation=Quaternion.identity;
                if(tool=="stir") {
                    float phase=adapter.SpoonAngle*Mathf.Deg2Rad;
                    float y=Mathf.Clamp(mixingFill.sharedMesh.bounds.max.y-.07f,.106f,.26f);
                    spoon.localPosition=new Vector3(.75f+.115f*Mathf.Cos(phase),y+.032f*Mathf.Sin(phase),-.025f);
                    spoon.localRotation=Quaternion.Euler(0,0,-7*Mathf.Cos(phase));
                } else if(tool=="shake") {
                    float x=adapter.ShakePosition;
                    var centre=new Vector3(2.2f+.20f*x,.56f+.074f*x,-.10f);
                    shaker.localPosition=centre-shaker.localRotation*new Vector3(0,.31f,0);
                }
                else if(grip==bottle || tipped!=null) AimPour(adapter,grip,Receiver(tool,adapter.Target));
            }
            string handTool=tool;
            if(art!=null && art.RefineToolMotion && tool==null && releasedGrip!=null && releasedTool==adapter?.ReleasedTool && returnElapsed<.10f) {
                returnElapsed=Mathf.Min(.10f,returnElapsed+Mathf.Max(0,seconds));
                float t=Mathf.SmoothStep(0,1,returnElapsed/.10f);
                releasedGrip.localPosition=Vector3.Lerp(releasePosition,releasedGrip.localPosition,t);
                releasedGrip.localRotation=Quaternion.Slerp(releaseRotation,releasedGrip.localRotation,t);
                if(returnElapsed<.10f) { grip=releasedGrip; handTool=releasedTool; hand.gameObject.SetActive(true); if(grip==spoon) spoon.gameObject.SetActive(true); }
            } else if(tool==null) { releasedGrip=null; releasedTool=null; }
            if(handTool!=null) {
                var contact=handTool=="stir" ? new Vector3(renewed ? .04f : art!=null ? 0 : .12f,renewed ? .54f : .32f,-.05f) : new Vector3(.08f,.27f,-.05f);
                if(renewed && grip!=spoon) contact=grip==jigger ? new Vector3(.012f,.16f,-.07f) : new Vector3(grip==shaker ? -.065f : .055f,.23f,-.07f);
                hand.position=grip.TransformPoint(contact);
                hand.rotation=renewed ? Quaternion.Slerp(transform.rotation,grip.rotation,.42f) : grip.rotation;
            }
            if(tool!=null) { releasedGrip=grip; releasedTool=tool; releasePosition=grip.localPosition; releaseRotation=grip.localRotation; returnElapsed=0; }
            if(tongs!=null) {
                if(!canInteract || adapter==null || !adapter.isActiveAndEnabled || tool!=null || brew!=actionBatch) actionBatch=null;
                tongs.gameObject.SetActive(actionBatch!=null && placingIce);
                if(actionBatch!=null) ShowContact(seconds);
            }
            if(stream.enabled && !renewed) {
                float mouth=grip==bottle ? .67f : grip==jigger ? .39f : .55f;
                stream.SetPosition(0,transform.InverseTransformPoint(grip.TransformPoint(new Vector3(0,mouth,-.02f))));
                var target=Receiver(tool,adapter.Target);
                float targetHeight=target==serving && ServingProfile>=2 ? ServingFillBottom+BowlHeight*.5f : .26f;
                stream.SetPosition(1,target.localPosition+new Vector3(0,targetHeight,-.02f));
            }
            if(spoonRunoff!=null) {
                spoonRunoff.enabled=stream.enabled && tool=="float";
                if(spoonRunoff.enabled) {
                    Vector3 contact=floatSpoon.localPosition;
                    float surface=servingFill.sharedMesh.bounds.max.y;
                    stream.SetPosition(1,contact); spoonRunoff.SetPosition(0,contact);
                    spoonRunoff.SetPosition(1,serving.localPosition+new Vector3(0,surface,-.03f));
                }
            }
        }
        private Transform Receiver(string tool,ContainerRole role)
        {
            if(tool=="strain" || tool=="float" || tool=="shaker_transfer" || tool=="shaker_strain") return serving;
            if(tool=="transfer" && (!ExtendedTools || role==ContainerRole.Jigger)) return mixing;
            return role==ContainerRole.Jigger ? jigger : role==ContainerRole.Mixing ? mixing : role==ContainerRole.Shaker ? shaker : serving;
        }
        private float Rim(Transform target) => target==serving ? ServingFillBottom+BowlHeight : target==jigger ? .37f : target==mixing ? .53f : .515f;
        private void ShowContact(float seconds)
        {
            float t=actionTime;
            var target=placingIce ? Receiver("ice",actionTarget) : serving;
            var tool=placingIce ? tongs : spoon;
            float x=placingIce ? .17f*t*t : .045f*Mathf.Sin(2*Mathf.PI*t);
            float y=placingIce ? Rim(target)-.05f+.23f*t*t :
                Mathf.Max(ServingFillBottom+.024f,servingFill.sharedMesh.bounds.max.y-.067f)+.09f*t*t;
            tool.localPosition=target.localPosition+new Vector3(x,y,-.08f);
            tool.localRotation=Quaternion.Euler(0,0,placingIce ? -27-12*t : -9-75*x);
            tool.gameObject.SetActive(true);
            hand.position=tool.TransformPoint(.04f,placingIce ? .34f : .55f,-.06f);
            hand.rotation=tool.rotation; hand.gameObject.SetActive(true);
            actionTime+=Mathf.Max(0,seconds)/(placingIce ? .19f : .38f);
            if(actionTime>=1) actionBatch=null;
        }
        private void AimPour(SliceInputAdapter input,Transform grip,Transform target)
        {
            var fill=target==jigger ? jiggerFill : target==mixing ? mixingFill : target==shaker ? shakerFill : servingFill;
            bool fromBottle=grip==bottle;
            int side=fromBottle ? (target==jigger || target==mixing ? -1 : 1) : grip==shaker ? -1 : 1;
            var mouth=fromBottle ? new Vector3(0,.67f,-.04f) : lip;
            if(!fromBottle) grip.localRotation=tip;
            else if(!stream.enabled && releasedGrip==bottle && returnElapsed==0) grip.localRotation=releaseRotation;
            else grip.localRotation=Quaternion.Euler(0,0,-side*(stream.enabled ? 108 : 45));
            var offset=grip.localRotation*mouth;
            var aim=input.ActiveTool=="float" ? floatSpoon.localPosition : target.localPosition+Vector3.up*Rim(target);
            var start=aim+new Vector3(-side*.035f,.14f+Mathf.Max(0,offset.y),-.14f);
            grip.localPosition=start-offset;
            if(!stream.enabled) return;
            Color color=fromBottle ? IngredientColor(input.SelectedIngredient) : tipped.GetComponent<Renderer>().sharedMaterial.GetColor("_BaseColor");
            if(color.a>0) liquid.SetColor("_BaseColor",Color.Lerp(color,new Color(1,.9f,.73f),.32f));
            stream.widthMultiplier=input.Fine || input.ActiveTool=="float" ? .012f : .017f;
            stream.SetPosition(0,start);
            stream.SetPosition(1,target.localPosition+new Vector3(0,fill.sharedMesh.bounds.max.y,-.057f));
        }
        private void BuildExtendedTools()
        {
            var iron=Mat(new Color(.64f,.68f,.65f)); shaker=Node("Shaker 300 ml",new Vector3(2.2f,0,0));
            Outline(shaker,new[]{new Vector3(-.21f,.56f,0),new Vector3(-.16f,0,0),new Vector3(.16f,0,0),new Vector3(.21f,.56f,0)},iron,false);
            shakerFill=Quad(shaker,"Actual shaker liquid",new Rect(0,0,0,0),Mat(Color.white),.015f); shakerIce=Ice(shaker);
            shakerLid=Quad(shaker,"Closed lid",new Rect(-.22f,.56f,.44f,.10f),iron,-.02f).gameObject;
            orange=Quad(serving,"Orange slice at rim",new Rect(.14f,.42f,.12f,.13f),Mat(new Color(.91f,.46f,.13f)),-.035f).gameObject;
            zest=Quad(serving,"Orange zest at rim",new Rect(.15f,.45f,.09f,.025f),Mat(new Color(.95f,.56f,.17f)),-.04f).gameObject;
            if(art?.ShakerSheet!=null) {
                foreach(var line in shaker.GetComponentsInChildren<LineRenderer>()) line.enabled=false;
                bool sheet=art.ShakerLid==null;
                if(!sheet) {
                    var inner=Quad(shaker,"Recessed steel",new Rect(),Mat(new Color32(55,63,71,255)),.035f);
                    FillBand(inner,.087f,.168f,.017f,.54f,.035f);
                }
                if(art.LiquidShader!=null) shakerFill.GetComponent<Renderer>().sharedMaterial.shader=art.LiquidShader;
                Shell(shaker,"Authored shaker shell",new Rect(-.22f,0,.44f,.56f),art.ShakerSheet,sheet ? new Rect(204,318,362,502) : (Rect?)null);
                foreach(Transform cube in shakerIce.transform) cube.gameObject.SetActive(false);
                shakerIceArt=Shell(shakerIce.transform,"Authored shaker ice",new Rect(-.09f,.18f,.18f,.22f),art.Ice).GetComponent<MeshFilter>();
                shakerLid.GetComponent<Renderer>().enabled=false;
                Shell(shakerLid.transform,"Authored shaker lid",new Rect(-.22f,.54f,.44f,.18f),sheet ? art.ShakerSheet : art.ShakerLid,sheet ? new Rect(885,474,362,222) : (Rect?)null);
            }
            foreach(var garnish in new[]{orange,zest,cherry}) {
                var texture=garnish==orange ? art?.OrangeSlice : garnish==zest ? art?.OrangeZest : art?.Cherry;
                if(texture==null) continue;
                var material=garnish.GetComponent<Renderer>().sharedMaterial; material.SetTexture("_BaseMap",texture); material.SetColor("_BaseColor",Color.white);
                material.SetFloat("_AlphaClip",1); material.SetFloat("_Cutoff",.4f); material.EnableKeyword("_ALPHATEST_ON"); material.renderQueue=2450;
            }
        }
        private void RefreshExtended(BrewingSession brew,ServiceSnapshot served)
        {
            ShakerFillMl=brew?.Container(ContainerRole.Shaker).TotalMl ?? 0;
            FrustumFill(shakerFill,art?.ShakerSheet!=null ? .073f : .14f,art?.ShakerSheet!=null ? .155f : .19f,.025f,.49f,(float)(ShakerFillMl/300m)); shakerFill.gameObject.SetActive(ShakerFillMl>0);
            if(brew!=null) shakerFill.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor",Tint(brew.Container(ContainerRole.Shaker)));
            shakerIce.SetActive(brew?.Container(ContainerRole.Shaker).HasIce ?? false); shakerLid.SetActive(brew?.ShakerClosed ?? false);
            if(art?.LiquidShader!=null && shakerIceArt!=null) PlaceIce(shakerIceArt,shakerFill,.027f,.513f,.087f,.156f);
            orange.SetActive((brew?.GarnishId ?? served?.Garnish)=="orange_slice");
            zest.SetActive((brew?.GarnishId ?? served?.Garnish)=="orange_zest");
            float garnishRise=ServingProfile==2 ? .12f : ServingProfile==3 ? .22f : 0;
            orange.transform.localPosition=new Vector3(ServingProfile==3 ? -.08f : 0,garnishRise,0);
            zest.transform.localPosition=new Vector3(ServingProfile==3 ? -.08f : 0,garnishRise,0);
            var layers=(brew?.Freeze() ?? served)?.Layers; VisibleLayerCount=layers?.Count ?? 0;
            for(int i=0;i<VisibleLayerCount;i++) if(layerFills.Count<=i) layerFills.Add(Quad(serving,"Actual Float layer "+i,new Rect(0,0,0,0),Mat(Color.white),-.005f));
            decimal accumulated=0; Color below=Color.clear;
            for(int i=0;i<layerFills.Count;i++)
            {
                var f=layerFills[i]; f.gameObject.SetActive(i<VisibleLayerCount); if(i>=VisibleLayerCount) continue;
                decimal amount=layers[i].Amounts.Values.Sum(); float low=(float)(accumulated/180m),high=(float)((accumulated+amount)/180m); accumulated+=amount;
                float w0,w1,y0,y1;
                if(CocktailGlass) { float a=Mathf.Pow(low,1f/3),b=Mathf.Pow(high,1f/3); w0=.23f*a; w1=.23f*b; y0=ServingFillBottom+BowlHeight*a; y1=ServingFillBottom+BowlHeight*b; }
                else { float bottom=RocksBottomWidth,top=RocksTopWidth; w0=Mathf.Pow(Mathf.Lerp(bottom*bottom*bottom,top*top*top,low),1f/3); w1=Mathf.Pow(Mathf.Lerp(bottom*bottom*bottom,top*top*top,high),1f/3); y0=ServingFillBottom+BowlHeight*(w0-bottom)/(top-bottom); y1=ServingFillBottom+BowlHeight*(w1-bottom)/(top-bottom); }
                FillBand(f,w0,w1,y0,y1,-.005f);
                var material=f.GetComponent<Renderer>().sharedMaterial;
                if(art?.LiquidShader!=null) {
                    if(material.shader!=art.LiquidShader) material.shader=art.LiquidShader;
                    material.SetColor("_LowerTone",layers[i].LowerBoundaryGood ? Color.clear : below);
                    material.SetFloat("_Surface",i+1==VisibleLayerCount ? 1 : 0);
                }
                below=Tint(layers[i].Amounts,amount);
                material.SetColor("_BaseColor",below);
            }
        }
        private void OnDisable() { releasedGrip=null; releasedTool=null; actionBatch=null; if(tongs!=null) tongs.gameObject.SetActive(false); if(spoon!=null) spoon.gameObject.SetActive(false); if(hand!=null) hand.gameObject.SetActive(false); if(stream!=null) stream.enabled=false; if(spoonRunoff!=null) spoonRunoff.enabled=false; }
        private void OnDestroy() { foreach(var o in owned) if(o!=null) { if(UnityEngine.Application.isPlaying) Destroy(o); else DestroyImmediate(o); } }
    }
}
