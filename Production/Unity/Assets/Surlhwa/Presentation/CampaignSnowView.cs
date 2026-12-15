using System.Linq;
using UnityEngine;
namespace Surlhwa.Presentation
{
    [DefaultExecutionOrder(910)]
    public sealed class CampaignSnowView : MonoBehaviour
    {
        private Renderer[] flakes; private Vector3[] origins; private float clock;
        private Camera view; private Renderer floor;
        private void Start()
        {
            var surfaces=FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            flakes=surfaces.Where(x=>x.name=="C_SnowfallMark").OrderBy(x=>x.transform.position.x).ToArray();
            origins=flakes.Select(x=>x.transform.position).ToArray();
            floor=surfaces.FirstOrDefault(x=>x.name=="C_Floor");
            view=GetComponent<CampaignController>()?.Camera;
        }
        private void LateUpdate()
        {
            clock+=Mathf.Min(Time.unscaledDeltaTime,.1f);
            var forward=view!=null ? view.transform.forward : Vector3.zero;
            var room=floor!=null ? floor.bounds : new Bounds();
            for(int i=0;i<flakes.Length;i++) if(flakes[i]!=null) {
                // World-space source pixels; quantized drift preserves the authored pixel language.
                float fall=Mathf.Repeat(clock*(.08f+i%3*.015f)+i*.07f,1.6f);
                var at=origins[i]+new Vector3(Mathf.Round(Mathf.Sin(clock*.2f+i)*3)/70f,-Mathf.Round(fall*70)/70f,0);
                flakes[i].transform.position=at;
                // Exterior foreground snow must not drift through guests in the open cutaway.
                flakes[i].forceRenderingOff=forward.y<0 && room.IntersectRay(new Ray(at,forward));
            }
        }
    }
}
