using System;
using System.Collections.Generic;
using Surlhwa.Domain;
using UnityEngine;

namespace Surlhwa.Presentation
{
    // The authored fill mask bounds both liquid and loose objects inside the glass.
    internal sealed class BenchBowl
    {
        private readonly Vector2[] rows;
        private readonly int rimRow,floorRow;
        public Vector2 FillLimits { get; }
        private readonly int width,height;
        private readonly int[] interior;
        private readonly float[] rise, columnWave;
        private readonly float[] area=new float[193];
        private readonly Color32[] pixels;
        private float bottom,pixelDepth,binHeight,poseAngle;
        private Vector2 poseSize;
        private Vector3 poseMotion;
        private int poseRevision, drawnRevision=-1;
        private Texture2D image;
        private IReadOnlyDictionary<string,decimal> drawnAmounts;
        private IReadOnlyList<FloatLayerEvidence> drawnLayers;
        private decimal drawnCapacity;
        private Color[] colors=Array.Empty<Color>();
        private float[] cuts=Array.Empty<float>();

        public BenchBowl(Texture2D mask)
        {
            rows=new Vector2[mask.height];
            width=mask.width; height=mask.height;
            var source=mask.GetPixels32();
            var occupied=new List<int>();
            int bottom=mask.height, top=0;
            for(int y=0;y<mask.height;y++) {
                int left=mask.width,right=0;
                for(int x=0;x<mask.width;x++) if(source[y*mask.width+x].a>25) {
                    left=Mathf.Min(left,x); right=x+1;
                    occupied.Add(y*width+x);
                }
                rows[mask.height-1-y]=new Vector2((float)left/mask.width,(float)right/mask.width);
                if(right>left) { bottom=Mathf.Min(bottom,y); top=y+1; }
            }
            FillLimits=new Vector2((float)bottom/mask.height,(float)top/mask.height);
            rimRow=mask.height-top; floorRow=mask.height-bottom;
            interior=occupied.ToArray();
            rise=new float[interior.Length]; columnWave=new float[width];
            pixels=new Color32[source.Length];
        }

        public float Surface(Rect vessel,float fraction)
        {
            if(fraction<=0 || fraction>=1)
                return vessel.yMax-vessel.height*(fraction<=0 ? FillLimits.x : FillLimits.y);
            Pose(vessel.size,0);
            return PosedSurface(vessel,fraction);
        }

        // Integrate the area of the authored mask below a horizontal world-space plane.
        public void Pose(Vector2 size,float angle,float swirl=0,float phase=0,float sway=0)
        {
            var motion=new Vector3(swirl,swirl>0 ? phase : 0,sway);
            if(size==poseSize && angle==poseAngle && motion==poseMotion) return;
            poseSize=size; poseAngle=angle; poseMotion=motion; poseRevision++;
            float sin=Mathf.Sin(angle*Mathf.Deg2Rad),cos=Mathf.Cos(angle*Mathf.Deg2Rad);
            pixelDepth=Mathf.Abs(sin)*size.x/width+Mathf.Abs(cos)*size.y/height;
            float top=float.MaxValue;
            bottom=float.MinValue;
            for(int x=0;x<width;x++) {
                float u=(x+.5f)/width-.5f;
                columnWave[x]=swirl*Mathf.Sin(u*4.8f+phase)*7.5f+sway*u*17f;
            }
            for(int i=0;i<interior.Length;i++) {
                int x=interior[i]%width,y=interior[i]/width;
                float depth=sin*((x+.5f)/width-.5f)*size.x + cos*(.5f-(y+.5f)/height)*size.y-columnWave[x];
                rise[i]=depth;
                top=Mathf.Min(top,depth); bottom=Mathf.Max(bottom,depth);
            }
            top-=pixelDepth*.5f; bottom+=pixelDepth*.5f;
            int bins=area.Length-1;
            binHeight=(bottom-top)/bins;
            Array.Clear(area,0,area.Length);
            for(int i=0;i<rise.Length;i++) {
                rise[i]=bottom-rise[i];
                float lo=(rise[i]-pixelDepth*.5f)/binHeight, hi=(rise[i]+pixelDepth*.5f)/binHeight;
                int first=Mathf.Clamp((int)lo,0,bins-1),last=Mathf.Min(Mathf.CeilToInt(hi),bins);
                for(int b=first;b<last;b++)
                    area[b+1]+=(Mathf.Min(hi,b+1)-Mathf.Max(lo,b))/(hi-lo);
            }
            for(int i=1;i<area.Length;i++) area[i]+=area[i-1];
        }

        private float Cut(float fraction)
        {
            if(fraction<=0) return 0;
            if(fraction>=1) return binHeight*(area.Length-1);
            float target=area[area.Length-1]*fraction;
            int upper=Array.BinarySearch(area,target);
            if(upper>=0) return upper*binHeight;
            upper=~upper;
            return (upper-1+Mathf.InverseLerp(area[upper-1],area[upper],target))*binHeight;
        }

        public float PosedSurface(Rect body,float fraction) => body.center.y+bottom-Cut(fraction);

        public float WaveAt(Rect body,float x) =>
            columnWave[Mathf.Clamp((int)((x-body.x)/body.width*width),0,width-1)];

        public Texture2D Render(IReadOnlyDictionary<string,decimal> amounts,decimal total,decimal capacity,
            IReadOnlyList<FloatLayerEvidence> layers,Func<IReadOnlyDictionary<string,decimal>,Color> blend)
        {
            if(image==null) image=new Texture2D(width,height,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            if(drawnRevision==poseRevision && ReferenceEquals(drawnAmounts,amounts) &&
                ReferenceEquals(drawnLayers,layers) && drawnCapacity==capacity) return image;
            drawnAmounts=amounts; drawnLayers=layers; drawnRevision=poseRevision; drawnCapacity=capacity;
            int count=layers!=null && layers.Count>1 ? layers.Count : 1;
            if(colors.Length<count) { colors=new Color[count]; cuts=new float[count]; }
            decimal volume=0;
            for(int i=0;i<count;i++) {
                var layer=count==1 ? amounts : layers[i].Amounts;
                colors[i]=blend(layer);
                if(i>0 && !layers[i].LowerBoundaryGood) colors[i]=Color.Lerp(colors[i-1],colors[i],.7f);
                foreach(var entry in layer) volume+=entry.Value;
                cuts[i]=Cut((float)(volume/capacity));
            }
            float surface=Cut((float)(total/capacity));
            for(int i=0;i<interior.Length;i++) {
                float z=rise[i];
                Color col=colors[0];
                for(int layer=1;layer<count;layer++) {
                    float boundary=cuts[layer-1];
                    if(layers[layer].LowerBoundaryGood) {
                        col=Color.Lerp(col,colors[layer],Mathf.Clamp01(.5f+(z-boundary)/pixelDepth));
                    } else {
                        // Keep both recorded portions. Diffusion crosses only their shared boundary.
                        float below=boundary-(layer==1 ? 0 : cuts[layer-2]),above=cuts[layer]-boundary;
                        float spread=Mathf.Max(pixelDepth*.5f,Mathf.Min(Mathf.Min(below*.6f,above*.85f),poseSize.y*.15f));
                        float x=(float)(interior[i]%width)/width;
                        float drift=spread*.48f*(Mathf.Sin(11*x+(float)total*.08f)+.4f*Mathf.Sin(23*x));
                        float mix=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-spread,spread,z-boundary+drift));
                        col=Color.Lerp(col,colors[layer],mix);
                    }
                }
                col.a=.9f*Mathf.Clamp01(.5f+(surface-z)/pixelDepth);
                pixels[interior[i]]=col;
            }
            image.SetPixels32(pixels); image.Apply(false,false);
            return image;
        }

        public void ReleaseImage()
        {
            if(image==null) return;
            if(UnityEngine.Application.isPlaying) UnityEngine.Object.Destroy(image);
            else UnityEngine.Object.DestroyImmediate(image);
        }

        public Vector2 RimOutlet(Rect body)
        {
            float rim=Surface(body,1);
            var edges=Opening(body,rim+body.height/height*.5f);
            return new Vector2(edges.y,rim);
        }

        // An ice cluster settles against the retained low wall or strainer during a tilt.
        public Rect TiltedSeat(Rect body,float surface,Vector2 size,float angle,float preferredX)
        {
            var upright=Seat(body,surface,preferredX,size,.62f);
            if(Mathf.Abs(angle)<.15f) return upright;
            var best=upright;
            float score=float.MaxValue, sin=Mathf.Sin(angle*Mathf.Deg2Rad),cos=Mathf.Cos(angle*Mathf.Deg2Rad);
            for(int row=rimRow;row<floorRow;row+=2) {
                float y=body.y+(row+.5f)*body.height/height;
                float wanted=body.center.x+(surface-body.center.y-(y-body.center.y)*cos)/sin;
                var slot=Seat(body,y,wanted,size,.5f);
                if(slot.width<size.x*.9f) continue;
                Vector2 p=slot.center-body.center;
                float depth=p.x*sin+p.y*cos+body.center.y;
                float side=p.x*cos-p.y*sin+body.center.x;
                float error=Mathf.Abs(depth-surface)+Mathf.Abs(side-preferredX)*.09f;
                if(error<score) { score=error; best=slot; }
            }
            return best;
        }

        public Vector2 Opening(Rect vessel,float y)
        {
            int row=Mathf.Clamp(Mathf.FloorToInt((y-vessel.y)/vessel.height*rows.Length),0,rows.Length-1);
            return new Vector2(vessel.x,vessel.x)+rows[row]*vessel.width;
        }

        // A cube settles against the converging bowl in a cocktail glass or flute.
        public Rect Seat(Rect vessel,float surface,float preferredX,Vector2 size,float immersion)
        {
            float rim=Surface(vessel,1), floor=Surface(vessel,0);
            float h=Mathf.Min(size.y,(floor-rim)*.57f), w=size.x*h/size.y;
            float rowHeight=vessel.height/rows.Length;
            float top=Mathf.Clamp(surface-h*(1-immersion),rim,floor-h);
            int count=Mathf.Max(1,Mathf.CeilToInt(h/rowHeight));
            int topRow=Mathf.Clamp(Mathf.FloorToInt((top-vessel.y)/rowHeight+.0001f),rimRow,floorRow-count);
            for(int first=topRow;first>=rimRow;first--) {
                float y=first==topRow ? top : vessel.y+first*rowHeight;
                int last=Mathf.Clamp(Mathf.CeilToInt((y+h-vessel.y)/rowHeight-.0001f)-1,first,floorRow-1);
                float left=0,right=1;
                for(int i=first;i<=last;i++) { left=Mathf.Max(left,rows[i].x); right=Mathf.Min(right,rows[i].y); }
                float x0=vessel.x+left*vessel.width, x1=vessel.x+right*vessel.width;
                if(x1-x0>=w || first==rimRow) {
                    float width=Mathf.Clamp(x1-x0,0,w);
                    float x=Mathf.Clamp(preferredX-width/2,x0,x1-width);
                    return new Rect(x,y,width,h*width/w);
                }
            }
            return Rect.zero;
        }
    }
}
