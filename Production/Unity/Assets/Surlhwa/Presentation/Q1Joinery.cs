using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Surlhwa.Presentation
{
    // Shallow trim for the fixed Q1 view. One mesh, no new colliders or gameplay anchors.
    internal sealed class Q1Joinery
    {
        private readonly Mesh wood;
        private readonly Material finish;
        private readonly Texture2D palette;

        internal Q1Joinery(Transform parent)
        {
            var points=new List<Vector3>();
            var indices=new List<int>();
            var grain=new List<int>();
            var counter=GameObject.Find("C_CounterTop")?.GetComponent<Renderer>();
            var walnut=counter==null ? null : System.Array.Find(counter.sharedMaterials,m=>m!=null && m.name=="Walnut");
            var uv=new List<Vector2>();
            var swatches=new[]{"1e1518","28191b","34201e","422a24","553329","694130","84553a","a16d47","bb8854","301e1e","21181b"};
            palette=new Texture2D(swatches.Length,1,TextureFormat.RGBA32,false) {name="Q1 rubbed walnut",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<swatches.Length;i++) {
                ColorUtility.TryParseHtmlString("#"+swatches[i],out var color);
                palette.SetPixel(i,0,color);
            }
            palette.Apply(false,true);
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,bool grained=false)
            {
                int k=points.Count;
                points.Add(a); points.Add(b); points.Add(c); points.Add(d);
                var batch=indices;
                if(grained && walnut!=null) {
                    batch=grain;
                    float u=a.x>0 ? .58f : .055f;
                    float span=(d-a).magnitude/6.8f;
                    uv.Add(new Vector2(u,.05f)); uv.Add(new Vector2(u,.62f));
                    uv.Add(new Vector2(u+span,.62f)); uv.Add(new Vector2(u+span,.05f));
                } else {
                    var sample=new Vector2((color+.5f)/palette.width,.5f);
                    for(int i=0;i<4;i++) uv.Add(sample);
                }
                batch.Add(k); batch.Add(k+1); batch.Add(k+2);
                batch.Add(k); batch.Add(k+2); batch.Add(k+3);
            }
            // x is the centre, y the top and z the nearest edge of each board.
            void Board(float x,float y,float z,float w,float h,float d,int face,int top,int side)
            {
                var a=new Vector3(x-w*.5f,y,z);
                var b=new Vector3(x+w*.5f,y,z);
                var back=Vector3.forward*d;
                var baseLine=Vector3.down*h;
                Face(a,a+back,b+back,b,top,top==5 && w>1);
                Face(a+baseLine,a,b,b+baseLine,face);
                Face(b+baseLine,b,b+back,b+back+baseLine,side);
            }
            void Rim(float x,float y,float z,float w,float d)
            {
                Board(x,y,z,w,.085f,d,3,5,2);
                Board(x,y-.006f,z-.016f,w,.017f,.022f,6,7,4);
                Board(x,y-.082f,z+.012f,w-.048f,.026f,d-.04f,1,2,0);
            }
            foreach(float x in new[]{-2.45f,2.45f}) {
                // Bottle and glass cutouts meet the two original lips at y = 1.21 / .52.
                Board(x,.003f,3.005f,2.43f,.005f,.409f,0,9,0);
                Board(x,.43f,3.158f,2.37f,.395f,.235f,2,4,1);
                Board(x,.09f,3.11f,2.39f,.055f,.277f,1,3,0);
                for(int i=-1;i<=1;i++) {
                    float bay=x+i*.77f;
                    Board(bay,.382f,3.127f,.72f,.27f,.045f,4,5,2);
                    Board(bay,.345f,3.12f,.63f,.195f,.013f,3,2,2);
                    Board(bay,.228f,3.08f,.126f,.045f,.05f,6,8,3);
                    Board(bay,.214f,3.065f,.079f,.024f,.02f,5,8,3);
                }
                Rim(x,.545f,2.923f,2.48f,.465f);
                Board(x,1.229f,2.965f,2.47f,.049f,.428f,3,5,2);
                foreach(int s in new[]{-1,1}) {
                    float edge=x+s*1.198f;
                    Board(edge,1.974f,2.983f,.075f,1.434f,.411f,4,6,2);
                    Board(edge-.022f,1.925f,2.973f,.019f,1.36f,.023f,6,7,4);
                    Board(edge,1.2f,2.956f,.10f,.093f,.33f,3,5,2);
                    Board(edge,1.972f,2.955f,.094f,.062f,.43f,5,6,3);
                    Board(edge,1.913f,3.043f,.084f,1.352f,.021f,4,5,3);
                    Board(edge,1.887f,3.297f,.08f,1.302f,.02f,4,5,3);
                }
                Board(x,2.012f,3.104f,2.54f,.048f,.327f,4,5,2);
                Board(x,2.002f,3.094f,2.54f,.015f,.048f,6,7,4);
            }
            // Keep the earned skull and its silhouette above the original display surface.
            Rim(0,1.082f,2.823f,1.514f,.487f);
            foreach(float x in new[]{-.586f,.586f}) {
                Board(x,.986f,2.935f,.108f,.115f,.421f,4,5,2);
                Board(x,.88f,3.041f,.087f,.096f,.31f,3,4,1);
                Board(x,.795f,3.164f,.064f,.095f,.21f,3,4,1);
            }
            foreach(float x in new[]{-2.20f,-.55f,1.15f,2.40f}) {
                // Existing .328 seat, .228 underside and four leg centres remain in place.
                Board(x,.002f,-1.804f,.494f,.003f,.394f,0,10,0);
                Board(x,.003f,-1.845f,.372f,.004f,.088f,0,10,0);
                Board(x,.24f,-1.831f,.502f,.069f,.461f,4,5,2);
                Board(x,.237f,-1.839f,.50f,.015f,.014f,6,7,4);
                Board(x,.186f,-1.834f,.465f,.024f,.065f,2,3,1);
                foreach(int s in new[]{-1,1}) {
                    float leg=x+s*.18f;
                    Board(leg,.179f,-1.786f,.067f,.166f,.068f,4,5,2);
                    Board(leg,.051f,-1.799f,.079f,.046f,.087f,2,4,1);
                    Board(leg,.155f,-1.79f,.036f,.023f,.012f,6,7,3);
                    Board(leg,.106f,-1.747f,.04f,.027f,.288f,3,5,2);
                }
                Board(x,.119f,-1.793f,.333f,.027f,.034f,4,6,2);
            }
            wood=new Mesh{name="Q1 shelf, cabinet and seat edges"};
            wood.SetVertices(points); wood.SetUVs(0,uv); wood.subMeshCount=walnut==null ? 1 : 2;
            wood.SetTriangles(indices,0);
            if(walnut!=null) wood.SetTriangles(grain,1);
            wood.RecalculateNormals(); wood.UploadMeshData(true);
            finish=new Material(Shader.Find("Universal Render Pipeline/Unlit")) {name="Q1 cabinet tones"};
            finish.SetTexture("_BaseMap",palette);
            var trim=new GameObject(wood.name,typeof(MeshFilter),typeof(MeshRenderer));
            trim.transform.SetParent(parent,true);
            trim.GetComponent<MeshFilter>().sharedMesh=wood;
            var renderer=trim.GetComponent<MeshRenderer>();
            renderer.sharedMaterials=walnut==null ? new[]{finish} : new[]{finish,walnut};
            renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
        }

        internal void Release()
        {
            Object.Destroy(wood); Object.Destroy(finish); Object.Destroy(palette);
        }
    }
}
