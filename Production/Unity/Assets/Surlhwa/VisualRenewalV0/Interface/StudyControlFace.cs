using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Surlhwa.VisualRenewal
{
    public sealed class StudyControlFace : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        private RawImage face;
        private Texture2D idle, focus, pressed, marked, off;
        private bool over, down, selected, bookmark;
        public GameObject tip;
        public void Initialize(RawImage target, Texture2D normal, Texture2D focused, Texture2D active, Texture2D current, Texture2D disabled, bool mark)
        {
            face=target; idle=normal; focus=focused; pressed=active; marked=current; off=disabled; bookmark=mark; Refresh();
        }
        private void Refresh()
        {
            face.texture=!GetComponent<Button>().interactable?off:down?pressed:over||selected?focus:bookmark?marked:idle;
            if(tip!=null)tip.SetActive((over||selected) && !down);
        }
        public void OnPointerEnter(PointerEventData e){over=true;Refresh();}
        public void OnPointerExit(PointerEventData e){over=down=false;Refresh();}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left){down=true;Refresh();}}
        public void OnPointerUp(PointerEventData e){down=false;Refresh();}
        public void OnSelect(BaseEventData e){selected=true;Refresh();}
        public void OnDeselect(BaseEventData e){selected=down=false;Refresh();}
    }
}
