using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Surlhwa.Domain;
namespace Surlhwa.Presentation
{
    public sealed class CampaignUi : MonoBehaviour
    {
        private CampaignController owner; private TMP_FontAsset font; private RectTransform root;
        internal CampaignBench Bench { get; private set; }
        private CampaignArtSet art;
        private Transform page; private RectTransform notice;
        private Button fine;
        private readonly List<(Button Control,string Tool)> heldControls=new List<(Button,string)>();
        private GameObject welcome,dialogue,brewing,ingredients,modal,requestPanel,choicePanel;
        private TextMeshProUGUI speaker,body,request,measurement,status,title;
        private Button next,continueButton; private readonly Stack<GameObject> focus=new Stack<GameObject>();
        private readonly List<GameObject> methodPanels=new List<GameObject>(); private int method,recipePage;
        private readonly List<GameObject> methodMarks=new List<GameObject>();
        private readonly List<(RectTransform Transform,Rect Normal)> toolControls=new List<(RectTransform,Rect)>();
        private GameObject classicStir,expandedStir,classicShake,expandedShake;
        private TextMeshProUGUI shelfTitle; private Button previousShelf,nextShelf; private int shelfPage; private string shownIngredient;
        private readonly Dictionary<string,Button> shelf=new Dictionary<string,Button>();
        private readonly List<(TextMeshProUGUI Text,float Size,Color Color)> readingStyles=new List<(TextMeshProUGUI,float,Color)>();
        private bool styledLarge,styledContrast; private string focusRecipeId,focusControlName;
        private string shownModal; public string MenuModal; public string VisibleModal=>shownModal;
        public string DisplayedSpeaker=>speaker.text;
        public bool ModalOwnsFocus=>modal!=null && EventSystem.current?.currentSelectedGameObject!=null && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(modal.transform);
        private readonly Color ink=new Color(.93f,.86f,.73f),muted=new Color(.70f,.68f,.62f),paper=new Color(.075f,.068f,.061f,.97f),gold=new Color(.72f,.53f,.29f);
        public void Initialize(CampaignController controller,TMP_FontAsset face)
        {
            owner=controller; font=face;
            art=owner.Art!=null && owner.Art.Linen!=null ? owner.Art : null;
            var canvas=new GameObject("ACT 1 reading and tools",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root=canvas.GetComponent<RectTransform>(); root.SetParent(transform,false);
            var surface=canvas.GetComponent<Canvas>(); surface.renderMode=RenderMode.ScreenSpaceCamera; surface.worldCamera=owner.Camera; surface.planeDistance=1; surface.sortingOrder=100;
            var scaler=canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1280,720); scaler.matchWidthOrHeight=.5f;
            var events=new GameObject("ACT 1 input focus",typeof(EventSystem),typeof(InputSystemUIInputModule)); events.transform.SetParent(transform);
            var module=events.GetComponent<InputSystemUIInputModule>(); module.AssignDefaultActions(); module.submit=null; module.cancel=null;
            if(art!=null) {
                Panel(root,new Rect(14,664,456,50),paper,skin:art.Linen).GetComponent<Image>().raycastTarget=false;
                Stamp(root,new Rect(34,680,20,18),art.BookMark);
            } else Panel(root,new Rect(0,664,1280,56),paper);
            title=Text(root,new Rect(28,675,600,30),"설화   /   첫 번째 이야기",20,ink);
            Button(root,new Rect(913,673,102,34),"손길  B",()=>owner.OpenModal("guide"));
            Button(root,new Rect(1023,673,102,34),"도감  Tab",()=>owner.OpenModal("codex"));
            Button(root,new Rect(1133,673,119,34),"설정  Esc",()=>owner.OpenModal("settings"));
            if(art!=null) {
                notice=(RectTransform)Panel(root,new Rect(996,594,268,54),paper,skin:art.Linen).transform;
                notice.GetComponent<Image>().raycastTarget=false;
                status=Text(notice,new Rect(14,6,240,42),"",16,ink);
                status.alignment=TextAlignmentOptions.Center;
            } else status=Text(root,new Rect(28,627,550,28),"",16,muted);
            requestPanel=Panel(root,new Rect(292,582,696,66),paper,true,art?.Facing); request=Text(requestPanel.transform,new Rect(16,5,664,56),"",18,ink); request.alignment=TextAlignmentOptions.Center;
            // Keep the two opening actions at their original screen coordinates and uncover the bartender.
            welcome=Panel(root,art!=null ? new Rect(320,202,640,176) : new Rect(348,194,584,318),paper,skin:art?.Facing);
            var heading=Text(welcome.transform,art!=null ? new Rect(44,96,166,76) : new Rect(36,222,512,60),"설화",art!=null ? 44 : 40,ink);
            if(art!=null) {
                heading.alignment=TextAlignmentOptions.Center;
                Stamp(welcome.transform,new Rect(80,80,94,32),art.Plate);
                Rule(welcome.transform,new Rect(218,90,1,62),gold);
            }
            Text(welcome.transform,art!=null ? new Rect(252,84,372,82) : new Rect(36,108,512,104),"눈이 내리는 밤, 문을 열고.\n한 잔과 이야기를 기다립니다.",23,ink);
            var newGame=Button(welcome.transform,art!=null ? new Rect(64,26,242,48) : new Rect(36,34,242,48),"새로 시작",()=>owner.BeginNew(),face:art?.Call);
            continueButton=Button(welcome.transform,art!=null ? new Rect(322,26,254,48) : new Rect(294,34,254,48),"이어 하기",()=>owner.ContinueRun(),face:art?.Call);
            dialogue=Panel(root,new Rect(216,24,848,176),paper,true,art?.Facing);
            speaker=Text(dialogue.transform,new Rect(26,132,796,28),"",17,art!=null ? new Color32(235,191,125,255) : muted);
            body=Text(dialogue.transform,new Rect(26,48,796,82),"",21,ink);
            if(art!=null) {
                body.alignment=TextAlignmentOptions.Left;
                Stamp(dialogue.transform,new Rect(24,20,192,14),art.Hem);
            }
            next=Button(dialogue.transform,new Rect(660,8,162,34),"계속  Enter",()=>owner.Advance(),face:art?.Call);
            // Keep both replies on the page, below the prompt and clear of the previous Continue hit box.
            choicePanel=art!=null ? Panel(root,new Rect(216,56,848,98),Color.clear) : Panel(root,new Rect(216,204,848,98),paper);
            int ci=0; foreach(var pair in owner.Content.PrinceChoices) { string key=pair.Key; Button(choicePanel.transform,new Rect(20+ci*410,16,398,66),owner.Content.Texts[pair.Value].Value,()=>owner.Choose(key),18); ci++; }
            if(art?.SupplyBottles?.Length>0) {
                Bench=new CampaignBench(this,owner,root);
                brewing=Bench.Surface;
            } else InitializeLegacyTools();
            Refresh(); EventSystem.current.SetSelectedGameObject(newGame.gameObject);
        }
        private void OnDestroy()=>Bench?.Dispose();
        private void InitializeLegacyTools()
        {
            brewing=Panel(root,new Rect(220,18,1032,174),paper,skin:art?.Linen);
            measurement=Text(brewing.transform,new Rect(18,134,996,28),"",16,ink);
            string[] methods={"Stir","Build","Shake","Float"};
            for(int n=0;n<4;n++) {
                int index=n; var control=Button(brewing.transform,new Rect(18+n*120,92,112,34),methods[n],()=>SelectMethod(index));
                if(art!=null) methodMarks.Add(Rule(control.transform,new Rect(12,2,88,2),gold));
            }
            Button(brewing.transform,new Rect(508,92,120,34),"대상 변경 J",()=>owner.Input.Command("target"),15);
            fine=Button(brewing.transform,new Rect(636,92,120,34),"미세 따르기",()=>owner.Input.Fine=!owner.Input.Fine,15);
            Button(brewing.transform,new Rect(764,92,112,34),"잔 바꾸기 V",()=>owner.HandleCommand("glass"),15);
            Button(brewing.transform,new Rect(884,92,130,34),"손님께 내기",()=>owner.Advance(),16,art?.Call);
            for(int n=0;n<4;n++) methodPanels.Add(Panel(brewing.transform,new Rect(12,8,1008,76),Color.clear));
            classicStir=Panel(methodPanels[0].transform,new Rect(0,0,1008,76),Color.clear);
            Hold(classicStir.transform,new Rect(6,29,140,38),"따르기 Q","pour"); Hold(classicStir.transform,new Rect(154,29,140,38),"지거 이동 E","transfer");
            Hold(classicStir.transform,new Rect(302,29,140,38),"원 그리기 S","stir"); Hold(classicStir.transform,new Rect(450,29,140,38),"거르기 R","strain");
            Cmd(classicStir.transform,598,"얼음 I","ice"); Cmd(classicStir.transform,730,"Dash D","dash"); Cmd(classicStir.transform,862,"체리 C","cherry");
            expandedStir=Panel(methodPanels[0].transform,new Rect(0,0,1008,76),Color.clear);
            Hold(expandedStir.transform,new Rect(6,29,116,38),"따르기 Q","pour"); Hold(expandedStir.transform,new Rect(130,29,116,38),"지거 이동 E","transfer");
            Hold(expandedStir.transform,new Rect(254,29,116,38),"원 그리기 S","stir"); Hold(expandedStir.transform,new Rect(378,29,116,38),"거르기 R","strain");
            string[] garnishLabels={"얼음 I","Dash D","체리 C","제스트 Z"},garnishCommands={"ice","dash","cherry","zest"};
            for(int n=0;n<4;n++) { string command=garnishCommands[n]; Button(expandedStir.transform,new Rect(502+n*124,29,116,38),garnishLabels[n],()=>owner.Input.Command(command),15); }
            Text(methodPanels[0].transform,new Rect(6,0,990,25),"S를 누르고 혼합 잔 둘레를 천천히 돕니다. 혼합 잔에 얼음이 필요합니다.",14,muted);
            Hold(methodPanels[1].transform,new Rect(6,29,174,38),"따르기 Q","pour"); Hold(methodPanels[1].transform,new Rect(188,29,174,38),"지거 이동 E","transfer");
            Cmd(methodPanels[1].transform,370,"얼음 I","ice"); Cmd(methodPanels[1].transform,502,"가볍게 젓기 G","gentle"); Cmd(methodPanels[1].transform,634,"오렌지 O","orange");
            Text(methodPanels[1].transform,new Rect(6,0,990,25),"서빙 잔에 직접 담고 가볍게 섞습니다. 지거를 쓸 때는 이동할 대상을 먼저 고릅니다.",14,muted);
            classicShake=Panel(methodPanels[2].transform,new Rect(0,0,1008,76),Color.clear);
            Hold(classicShake.transform,new Rect(6,29,124,38),"따르기 Q","pour"); Cmd(classicShake.transform,138,"얼음 I","ice"); Cmd(classicShake.transform,270,"뚜껑 L","lid");
            Hold(classicShake.transform,new Rect(402,29,144,38),"흔들기 K","shake"); Hold(classicShake.transform,new Rect(554,29,144,38),"잔에 옮기기 T","shaker_transfer"); Hold(classicShake.transform,new Rect(706,29,144,38),"Splash X","splash");
            Text(classicShake.transform,new Rect(6,0,990,25),"뚜껑을 닫고 K를 누른 채 화면 중앙에서 좌우로 흔듭니다. 뚜껑을 열고 T로 잔에 옮깁니다.",14,muted);
            Text(classicShake.transform,new Rect(862,29,124,38),"←  K  →",18,ink).alignment=TextAlignmentOptions.Center;
            expandedShake=Panel(methodPanels[2].transform,new Rect(0,0,1008,76),Color.clear);
            string[] shakeLabels={"따르기 Q","지거 이동 E","얼음 I","뚜껑 L","흔들기 K","잔에 옮기기 T","거르기 U","Splash X","가볍게 G"};
            string[] shakeCommands={"pour","transfer","ice","lid","shake","shaker_transfer","shaker_strain","splash","gentle"};
            for(int n=0;n<shakeLabels.Length;n++) {
                string command=shakeCommands[n]; var rect=new Rect(6+n*110,29,102,38);
                if(command=="ice" || command=="lid" || command=="gentle") Button(expandedShake.transform,rect,shakeLabels[n],()=>owner.Input.Command(command),14);
                else Hold(expandedShake.transform,rect,shakeLabels[n],command,14);
            }
            Text(expandedShake.transform,new Rect(6,0,990,25),"L로 닫고 K와 좌우 움직임으로 흔듭니다. 열어서 T로 옮기거나 U로 거릅니다. G는 서빙 잔을 가볍게 젓습니다.",14,muted);
            Hold(methodPanels[3].transform,new Rect(6,29,174,38),"지거에 따르기 Q","pour"); Hold(methodPanels[3].transform,new Rect(188,29,190,38),"층 쌓기 F","float");
            Text(methodPanels[3].transform,new Rect(6,0,990,25),"지거로 양을 재고 F를 누릅니다. 낮게, 천천히 — 오른쪽은 유량, 위쪽은 높이입니다.",14,muted);
            Text(methodPanels[3].transform,new Rect(402,29,584,38),"F · 화면 중앙 아래에서 낮게, 천천히   |   높이 ↑   유량 →",16,ink).alignment=TextAlignmentOptions.Center;
            ingredients=Panel(root,new Rect(24,188,180,464),paper,skin:art?.Linen); shelfTitle=Text(ingredients.transform,new Rect(12,430,156,28),"재료 선반",17,ink);
            if(art!=null) shelfTitle.alignment=TextAlignmentOptions.Center;
            int i=0;
            foreach(var id in owner.Content.Supply) {
                string ingredient=id;
                shelf[id]=Button(ingredients.transform,new Rect(10,402-i*25,160,24),(i<9 ? (i+1)+"  " : "")+owner.Content.IngredientNames[id],()=>owner.Input.SelectIngredient(ingredient),14);
                if(art!=null) shelf[id].GetComponentInChildren<TextMeshProUGUI>().alignment=TextAlignmentOptions.Left;
                i++;
            }
            previousShelf=Button(ingredients.transform,new Rect(10,42,78,22),"이전 재료",()=>ChangeShelfPage(-1),13);
            nextShelf=Button(ingredients.transform,new Rect(92,42,78,22),"다음 재료",()=>ChangeShelfPage(1),13);
            Button(ingredients.transform,new Rect(10,8,160,30),"현재 잔 비우기",()=>owner.DiscardDrink(),14);
            SelectMethod(0);
        }
        private void Cmd(Transform parent,float x,string label,string command)=>Button(parent,new Rect(x,29,124,38),label,()=>owner.Input.Command(command),15);
        private void ChangeShelfPage(int delta)
        {
            owner.Input.Stop();
            // An explicit page turn takes priority over an ingredient selected in the same frame.
            shownIngredient=owner.Input.SelectedIngredient;
            shelfPage+=delta; Refresh();
        }
        private void SelectMethod(int index) { owner.Input.Stop(); method=index; for(int i=0;i<methodPanels.Count;i++) methodPanels[i].SetActive(i==index); for(int i=0;i<methodMarks.Count;i++) methodMarks[i].SetActive(i==index); }
        internal GameObject Panel(Transform parent,Rect rect,Color color,bool resizeRules=false,Sprite skin=null)
        {
            var g=new GameObject("Panel",typeof(RectTransform),typeof(Image)); g.transform.SetParent(parent,false); Position((RectTransform)g.transform,rect);
            var image=g.GetComponent<Image>();
            if(skin!=null) {
                image.sprite=skin; image.type=skin.border==Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
                return g;
            }
            image.color=color;
            if(rect.width>160 && rect.height>60 && color.a>.9f) {
                var edge=new Color(.40f,.31f,.21f,.8f);
                var rules=new[]{
                    Rule(g.transform,new Rect(1,rect.height-2,rect.width-2,1),edge),
                    Rule(g.transform,new Rect(1,1,rect.width-2,1),edge),
                    Rule(g.transform,new Rect(1,1,1,rect.height-2),edge),
                    Rule(g.transform,new Rect(rect.width-2,1,1,rect.height-2),edge),
                    Rule(g.transform,new Rect(5,rect.height-6,13,2),gold),
                    Rule(g.transform,new Rect(rect.width-18,rect.height-6,13,2),gold)};
                if(resizeRules) {
                    AnchorRule(rules[0],Vector2.up,Vector2.one,new Vector2(1,-2),new Vector2(-1,-1));
                    AnchorRule(rules[1],Vector2.zero,Vector2.right,new Vector2(1,1),new Vector2(-1,2));
                    AnchorRule(rules[2],Vector2.zero,Vector2.up,new Vector2(1,1),new Vector2(2,-1));
                    AnchorRule(rules[3],Vector2.right,Vector2.one,new Vector2(-2,1),new Vector2(-1,-1));
                    AnchorRule(rules[4],Vector2.up,Vector2.up,new Vector2(5,-6),new Vector2(18,-4));
                    AnchorRule(rules[5],Vector2.one,Vector2.one,new Vector2(-18,-6),new Vector2(-5,-4));
                }
            }
            return g;
        }
        private void Stamp(Transform parent,Rect rect,Sprite sprite)
        {
            var mark=Panel(parent,rect,Color.clear,skin:sprite);
            mark.name=sprite.name; mark.GetComponent<Image>().raycastTarget=false;
        }
        private static GameObject Rule(Transform parent,Rect rect,Color color)
        {
            var g=new GameObject("Quiet brass rule",typeof(RectTransform),typeof(Image)); g.transform.SetParent(parent,false);
            Position((RectTransform)g.transform,rect); var image=g.GetComponent<Image>(); image.color=color; image.raycastTarget=false; return g;
        }
        private static void AnchorRule(GameObject rule,Vector2 anchorMin,Vector2 anchorMax,Vector2 offsetMin,Vector2 offsetMax)
        {
            var rect=(RectTransform)rule.transform; rect.anchorMin=anchorMin; rect.anchorMax=anchorMax;
            rect.offsetMin=offsetMin; rect.offsetMax=offsetMax;
        }
        internal static void Position(RectTransform t,Rect r) { t.anchorMin=t.anchorMax=Vector2.zero; t.pivot=Vector2.zero; t.anchoredPosition=r.position; t.sizeDelta=r.size; }
        internal TextMeshProUGUI Text(Transform parent,Rect rect,string value,float size,Color color)
        {
            if(art!=null && parent==page) color=color==muted ? new Color32(78,53,39,255) : new Color32(47,36,36,255);
            var g=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI)); g.transform.SetParent(parent,false); Position((RectTransform)g.transform,rect);
            var t=g.GetComponent<TextMeshProUGUI>(); t.font=font; t.fontSize=ReadingSize(size); t.color=ReadingColor(color); t.text=value; t.richText=false; t.textWrappingMode=TextWrappingModes.Normal; t.overflowMode=TextOverflowModes.Overflow; t.raycastTarget=false;
            readingStyles.Add((t,size,color)); return t;
        }
        private float ReadingSize(float size)=>size+(owner.LargeText ? (size>=26 ? 3 : 2) : 0);
        private Color ReadingColor(Color color)=>owner.HighContrast ? Color.white : color;
        private void RefreshReadingStyles()
        {
            if(styledLarge==owner.LargeText && styledContrast==owner.HighContrast) return;
            readingStyles.RemoveAll(x=>x.Text==null);
            foreach(var style in readingStyles) { style.Text.fontSize=ReadingSize(style.Size); style.Text.color=ReadingColor(style.Color); }
            if(art!=null && page!=null) {
                var sheet=page.GetComponent<Image>();
                sheet.sprite=owner.HighContrast ? art.Linen : art.Leaf;
                sheet.type=owner.HighContrast ? Image.Type.Sliced : Image.Type.Simple;
            }
            styledLarge=owner.LargeText; styledContrast=owner.HighContrast;
        }
        internal Button Button(Transform parent,Rect rect,string label,Action click,float size=17,Sprite face=null)
        {
            var panel=Panel(parent,rect,new Color(.17f,.15f,.12f,.98f),skin:face ?? art?.Key); panel.name=label; var b=panel.AddComponent<Button>();
            if(art!=null) {
                b.targetGraphic=panel.GetComponent<Image>();
                b.transition=Selectable.Transition.SpriteSwap;
                b.spriteState=new SpriteState{highlightedSprite=art.Over,pressedSprite=art.Down,disabledSprite=art.Off};
            } else {
                var colors=b.colors; colors.highlightedColor=new Color(.76f,.70f,.55f); colors.selectedColor=new Color(.78f,.64f,.42f); b.colors=colors;
            }
            var text=Text(panel.transform,new Rect(6,1,rect.width-12,rect.height-2),label,size,ink); text.alignment=TextAlignmentOptions.Center;
            text.rectTransform.anchorMin=Vector2.zero; text.rectTransform.anchorMax=Vector2.one;
            text.rectTransform.offsetMin=new Vector2(6,1); text.rectTransform.offsetMax=new Vector2(-6,-1);
            panel.AddComponent<SliceFocusOutline>().Initialize(b,art?.Brackets); b.onClick.AddListener(()=>click());
            if(methodPanels.Any(p=>parent==p.transform || parent.IsChildOf(p.transform))) toolControls.Add(((RectTransform)panel.transform,rect));
            return b;
        }
        private void Hold(Transform parent,Rect rect,string label,string tool,float size=15)
        {
            var b=Button(parent,rect,label,()=>{},size); var h=b.gameObject.AddComponent<SliceHoldButton>();
            h.Down=()=>owner.Input.Begin(tool); h.Up=()=>owner.Input.Release();
            if(art!=null) heldControls.Add((b,tool));
        }
        public void RememberFocus()=>focus.Push(EventSystem.current?.currentSelectedGameObject);
        private static bool Available(GameObject target)
        { var selectable=target!=null ? target.GetComponent<Selectable>() : null; return selectable!=null && selectable.isActiveAndEnabled && selectable.IsInteractable(); }
        private GameObject ContextualFocus()
        {
            GameObject area=modal!=null && modal.activeInHierarchy ? modal : choicePanel.activeInHierarchy ? choicePanel : brewing.activeInHierarchy ? brewing : welcome.activeInHierarchy ? welcome : null;
            var candidate=area?.GetComponentsInChildren<Button>().FirstOrDefault(x=>Available(x.gameObject));
            if(candidate!=null) return candidate.gameObject;
            if(Available(next.gameObject)) return next.gameObject;
            return root.GetComponentsInChildren<Button>().FirstOrDefault(x=>Available(x.gameObject))?.gameObject;
        }
        private void RecoverFocus()
        {
            if(EventSystem.current==null || owner.Busy || owner.Session?.IsSaving==true) return;
            var selected=EventSystem.current.currentSelectedGameObject;
            if(!Available(selected) || (modal!=null && modal.activeInHierarchy && !selected.transform.IsChildOf(modal.transform)))
                EventSystem.current.SetSelectedGameObject(ContextualFocus());
        }
        public void RestoreFocus() { var old=focus.Count>0 ? focus.Pop() : null; EventSystem.current?.SetSelectedGameObject(Available(old) ? old : ContextualFocus()); }
        public void CloseMenu() { MenuModal=null; focus.Clear(); }
        public bool ActivateFocused(bool modalOnly=false)
        {
            var selected=EventSystem.current?.currentSelectedGameObject; var button=selected!=null ? selected.GetComponent<Button>() : null;
            if(modalOnly && !ModalOwnsFocus) return false;
            if(button!=null && button.isActiveAndEnabled && button.interactable) { button.onClick.Invoke(); return true; } return false;
        }
        public void StepInput()
        {
            if(Bench?.ReadPointer()!=true) owner.Input.Step(Time.unscaledDeltaTime);
        }
        public void Refresh()
        {
            var s=owner.Session; bool brew=s?.State.Phase==CampaignPhase.Brewing;
            bool changedStyle=styledLarge!=owner.LargeText;
            RefreshReadingStyles();
            bool expanded=s!=null && s.State.SlotIndex>=17 && owner.Content.Scope!="act_01";
            bool paired=owner.PrinceChairReserved && s.CurrentEncounter.GuestIds.Count>1;
            Position((RectTransform)dialogue.transform,paired ? new Rect(24,24,1232,144) : new Rect(216,24,848,176));
            // Two lines of large service feedback need 66.61 units. Keep the paired panel below the fourth stool.
            Position(speaker.rectTransform,paired ? new Rect(26,112,1180,28) : new Rect(26,132,796,28));
            bool replies=art!=null && s?.State.Phase==CampaignPhase.Choice;
            Position(body.rectTransform,replies ? new Rect(26,118,796,50) : paired ? new Rect(26,44,1180,68) : new Rect(26,48,796,82));
            Position((RectTransform)next.transform,paired ? new Rect(1044,8,162,34) : new Rect(660,8,162,34));
            Position(title.rectTransform,art!=null ? new Rect(64,670,394,38) : owner.LargeText ? new Rect(28,671,600,34) : new Rect(28,675,600,30));
            if(Bench!=null) {
                Position((RectTransform)requestPanel.transform,new Rect(468,610,444,108));
                Position(request.rectTransform,new Rect(10,3,424,102));
                Bench.Refresh(brew);
            } else RefreshLegacyTools(brew,expanded,changedStyle);
            welcome.SetActive(s==null); dialogue.SetActive(s!=null && !brew); requestPanel.SetActive(brew); choicePanel.SetActive(s?.State.Phase==CampaignPhase.Choice);
            RefreshStory(brew,expanded);
        }
        private void RefreshLegacyTools(bool brew,bool expanded,bool changedStyle)
        {
            var s=owner.Session;
            bool reveal=brew && (changedStyle || shownIngredient!=owner.Input.SelectedIngredient);
            shownIngredient=brew ? owner.Input.SelectedIngredient : null;
            Position((RectTransform)requestPanel.transform,owner.LargeText ? new Rect(292,562,696,86) : new Rect(292,582,696,66));
            Position(request.rectTransform,owner.LargeText ? new Rect(16,7,664,72) : new Rect(16,5,664,56));
            classicStir.SetActive(!expanded); expandedStir.SetActive(expanded);
            foreach(var control in toolControls) Position(control.Transform,owner.LargeText ? new Rect(control.Normal.x,25,control.Normal.width,48) : control.Normal);
            bool expandedFinish=s!=null && owner.Content.ActAt(s.State.SlotIndex)>=4;
            classicShake.SetActive(!expandedFinish); expandedShake.SetActive(expandedFinish);
            int supplied=s?.Supply.Count ?? 0; int pageSize=owner.LargeText ? 8 : 15;
            bool paged=supplied>(owner.LargeText ? pageSize : 17); int pages=paged ? (supplied+pageSize-1)/pageSize : 1;
            if(reveal && paged) shelfPage=s.Supply.TakeWhile(id=>id!=shownIngredient).Count()/pageSize;
            shelfPage=Mathf.Clamp(shelfPage,0,pages-1); int physicalIndex=0,shelfIndex=0;
            foreach(var item in shelf) {
                bool available=s?.Supply.Contains(item.Key)==true;
                item.Value.gameObject.SetActive(available && (!paged || physicalIndex/pageSize==shelfPage));
                if(art!=null && available) item.Value.image.sprite=owner.Input.SelectedIngredient==item.Key ? art.Picked : art.Row;
                Position((RectTransform)item.Value.transform,owner.LargeText ? new Rect(10,382-(physicalIndex%pageSize)*42,160,42) :
                    paged ? new Rect(10,402-(physicalIndex%pageSize)*24,160,24) : new Rect(10,402-shelfIndex*(expanded ? 22.5f : 25),160,expanded ? 22 : 24));
                var label=item.Value.GetComponentInChildren<TextMeshProUGUI>(true).rectTransform;
                float inset=expanded && !paged && !owner.LargeText ? 0 : 1;
                label.offsetMin=new Vector2(art!=null ? 10 : 6,inset); label.offsetMax=new Vector2(art!=null ? -3 : -6,-inset);
                if(available) physicalIndex++; shelfIndex++;
            }
            shelfTitle.text="재료 선반"+(paged ? "  "+(shelfPage+1)+"/"+pages : "");
            Position((RectTransform)previousShelf.transform,owner.LargeText ? new Rect(10,40,78,26) : new Rect(10,42,78,22));
            Position((RectTransform)nextShelf.transform,owner.LargeText ? new Rect(92,40,78,26) : new Rect(92,42,78,22));
            previousShelf.gameObject.SetActive(paged); nextShelf.gameObject.SetActive(paged);
            previousShelf.interactable=shelfPage>0; nextShelf.interactable=shelfPage+1<pages;
            brewing.SetActive(brew); ingredients.SetActive(brew);
        }
        private void RefreshStory(bool brew,bool expanded)
        {
            var s=owner.Session;
            continueButton.interactable=owner.Saved?.Checkpoint!=null && !owner.Busy;
            status.text=owner.Busy || s?.IsSaving==true ? "기록 중…" : owner.StartupError!=null ? "기록을 확인해 주세요: "+owner.StartupError : brew && Bench!=null ? "" : owner.Input.Feedback ?? "";
            if(art!=null) {
                notice.gameObject.SetActive(!string.IsNullOrEmpty(status.text));
                if(notice.gameObject.activeSelf) {
                    float width=brew ? 268 : 520;
                    float height=Mathf.Max(50,Mathf.Ceil(status.GetPreferredValues(status.text,width-28,float.PositiveInfinity).y)+20);
                    Position(notice,new Rect(1264-width,648-height,width,height));
                    Position(status.rectTransform,new Rect(14,10,width-28,height-20));
                }
                if(brew && Bench==null) {
                    fine.image.sprite=owner.Input.Fine ? art.Picked : art.Key;
                    foreach(var hold in heldControls) hold.Control.image.sprite=owner.Input.ActiveTool==hold.Tool ? art.Down : art.Key;
                }
            }
            int act=s==null ? 1 : owner.Content.ActAt(s.State.SlotIndex);
            bool ending=s!=null && owner.Content.Ending!=null && (s.State.Phase>=CampaignPhase.EndingReady || s.State.Phase==CampaignPhase.Complete);
            title.text=ending ? "설화   /   남아 있는 이야기" : "설화   /   "+new[]{"첫 번째","두 번째","세 번째","네 번째","다섯 번째","여섯 번째","일곱 번째"}[act-1]+" 이야기"+(s==null ? "" : "   ·   "+s.CurrentEncounter.Night+"번째 밤");
            if(s!=null)
            {
                request.text=owner.Content.Texts[s.CurrentEncounter.SummaryTextId].Value;
                var phase=s.State.Phase; string name=owner.Content.Texts[owner.Content.Guests[s.CurrentEncounter.GuestId].DisplayTextId.Value].Value;
                if(s.CurrentEncounter.GuestIds.Count>1) name=string.Join(" · ",s.CurrentEncounter.GuestIds.Select(id=>owner.Content.Texts[owner.Content.Guests[id].DisplayTextId.Value].Value));
                speaker.text=s.CurrentText?.Role=="spoken" ? (ending ? "기억 속 어린왕자" : name) : s.CurrentText?.Role=="request_summary" ? "손님이 바라는 한 잔" : phase==CampaignPhase.Result || phase==CampaignPhase.Discovery ? "내어드린 한 잔" : "";
                body.text=s.CurrentText?.Value ?? (phase==CampaignPhase.EndingReady ? "마지막 손님이 떠난 자리를 돌아봅니다." : phase==CampaignPhase.Welcome ? "작은 바의 불을 켭니다.\n오늘은 어떤 이야기가 이곳에 머물까요." : phase==CampaignPhase.NightIntro ? "눈이 내려앉은 문턱을 쓸고, 잔을 꺼냅니다." :
                    phase==CampaignPhase.NightEnd ? "마지막 잔을 닦습니다.\n창밖의 눈은 조금 더 쌓여 있습니다." : phase==CampaignPhase.Arriving ? "눈길 끝에서 발소리가 다가옵니다." : phase==CampaignPhase.Departing ? "잠시, 문밖의 겨울을 듣습니다." :
                    phase==CampaignPhase.Complete ? (act==6 ? owner.Content.Texts["text_rc1_0293"].Value : act==5 ? owner.Content.Texts["text_rc1_0074"].Value : act==4 ? owner.Content.Texts["text_rc1_0096"].Value : act==3 ? owner.Content.Texts["text_rc1_0250"].Value : expanded ? "작은 그네 곁에 빈자리가 남아 있습니다.\n두 사람이 머물던 밤을 이곳에 남겨 둡니다." : s.State.Farewell==PrinceFarewell.Open ? "빈 의자 곁에 작은 별이 빛납니다.\n그가 머물던 밤을 이곳에 남겨 둡니다." : "빈 의자 곁에 작은 별이 놓여 있습니다.\n말하지 못한 것들도 이곳에 남겨 둡니다.") : phase==CampaignPhase.Retry ? "들었던 이야기를 도감에서 다시 살펴봅니다.\n새 잔으로 천천히 이어갈 수 있습니다." : ResultText());
                next.gameObject.SetActive(phase!=CampaignPhase.Arriving && phase!=CampaignPhase.Departing && phase!=CampaignPhase.Choice && phase!=CampaignPhase.Complete);
                next.interactable=s.CanInteract; next.GetComponentInChildren<TextMeshProUGUI>().text=phase==CampaignPhase.Request ? "한 잔 준비하기" : phase==CampaignPhase.EndingReady ? "밤을 정리하기" : "계속  Enter";
                if(brew && Bench==null) measurement.text=owner.Content.IngredientNames[owner.Input.SelectedIngredient]+" → "+TargetName(owner.Input.Target)+"   |   지거 "+Ml(s.Brew.Container(ContainerRole.Jigger).TotalMl)+"   혼합 "+Ml(s.Brew.Container(ContainerRole.Mixing).TotalMl)+"   셰이커 "+Ml(s.Brew.Container(ContainerRole.Shaker).TotalMl)+"   서빙 "+Ml(s.Brew.Container(ContainerRole.Serving).TotalMl)+" ml"+(owner.Input.Fine ? " · 미세" : "")+(s.Brew.ShakerClosed ? " · 뚜껑 닫힘" : "");
            }
            string requested=s?.SaveError!=null ? "save_error" : s?.Modals.Top ?? MenuModal;
            if(requested!=shownModal) BuildModal(requested);
            RecoverFocus();
        }
        private static string Ml(decimal value)=>value.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
        internal static string TargetName(ContainerRole role)=>role==ContainerRole.Jigger ? "지거" : role==ContainerRole.Mixing ? "혼합 잔" : role==ContainerRole.Shaker ? "셰이커" : "서빙 잔";
        private string ResultText()
        {
            var state=owner.Session.State; var o=state.CurrentService?.Outcome; if(o==null) return "";
            string name=(o.RecipeId==null ? null : owner.Session.Knowledge.Project(o.RecipeId).Name) ?? "아직 이름을 알 수 없는 한 잔";
            if(state.Phase==CampaignPhase.Discovery) return name+"\n만들어 본 한 잔을 도감에 기록했습니다.";
            string preparation=o.Preparation==PreparationResult.NotEvaluable ? "재료 구성을 다시 살펴봅니다." : o.Preparation!=PreparationResult.Good ? "도감의 준비 순서와 마무리를 돌아봅니다." : !o.QualityApplicable ? "잔 안에서 준비가 고르게 담겼습니다." : !o.QualityGood ? "조금 더 고른 손길을 남길 수 있겠습니다." : "준비와 손길이 고르게 담겼습니다.";
            return name+" · "+Ml(state.CurrentService.Snapshot.TotalMl)+" ml\n"+preparation+" "+(o.Fits ? "손님의 바람에 닿았습니다." : "손님의 바람과는 다른 결입니다.");
        }
        private void BuildModal(string kind)
        {
            readingStyles.RemoveAll(x=>x.Text==null || (modal!=null && x.Text.transform.IsChildOf(modal.transform)));
            shownModal=kind; page=null; if(modal!=null) { modal.SetActive(false); Destroy(modal); } if(kind==null) return;
            modal=Panel(root,new Rect(0,0,1280,720),new Color(.025f,.04f,.05f,.82f));
            var card=Panel(modal.transform,new Rect(174,54,932,604),new Color(paper.r,paper.g,paper.b,1),skin:owner.HighContrast ? art?.Linen : art?.Leaf);
            page=card.transform;
            Rule(card.transform,new Rect(28,524,876,2),art!=null && !owner.HighContrast ? new Color32(138,100,65,255) : gold);
            Rule(card.transform,new Rect(28,76,876,1),new Color(.35f,.28f,.19f));
            Text(card.transform,owner.LargeText ? new Rect(30,534,800,46) : new Rect(30,540,800,40),kind=="codex" ? "한 잔의 기록" : kind=="guide" ? "손에 익히는 일" : kind=="settings" ? "소리와 읽기" : kind=="reset" ? "새로운 밤을 시작할까요?" : kind=="discard" ? "지금 만들던 잔을 비울까요?" : kind=="recovery" ? "이전 기록에서 이어 하기" : "기록을 저장하지 못했습니다",27,ink);
            Button preferred=null;
            if(kind=="codex") preferred=Book(card.transform);
            else if(kind=="discard") {
                Text(card.transform,new Rect(36,252,860,210),"지거와 혼합 잔, 셰이커와 서빙 잔을 모두 비웁니다.\n손님의 주문은 그대로 남습니다.",23,ink);
                Button(card.transform,new Rect(36,160,410,52),"비우고 다시 만들기",()=>{owner.CloseModal(); owner.DiscardDrink();});
            }
            else if(kind=="guide" && Bench!=null) {
                float left=500,right=500;
                GuideSection(card.transform,36,ref left,"따르기","병을 지거 입구에 잠시 맞춘 뒤 오른쪽으로 기울이세요. 지거도 같은 방법으로 옮겨요. 조금만 기울이면 가늘게 흐릅니다.");
                GuideSection(card.transform,36,ref left,"선반과 도구","PgUp · PgDn 선반 이동, 방향키와 Enter 선택\nJ 대상 변경 · Q 따르기 · Shift 미세 조절\nE 지거 이송 · I 얼음 · D 비터스 한 방울");
                GuideSection(card.transform,36,ref left,"장식","직접 옮기거나 집게를 대고 우클릭하세요. 체리(C)는 잔 안에, 오렌지(O)는 가장자리에 놓습니다."+(owner.Input.ZestAvailable ? " 제스트는 Z입니다." : ""));
                GuideSection(card.transform,484,ref right,"Stir  ·  Build","얼음과 재료를 담은 혼합 잔에서 원을 그리세요(S). 거름망을 올려 따르세요(R). 서빙 잔에서는 가볍게 젓습니다(G).");
                GuideSection(card.transform,484,ref right,"Shake","뚜껑을 닫고(L) 좌우로 흔드세요(K). 열어서 옮기고(T) 소다를 더하세요(X)."+(owner.Input.ShakerStrainAvailable ? " 거를 때는 U를 씁니다." : ""));
                GuideSection(card.transform,484,ref right,"Float","첫 재료를 담고 잔에 스푼을 걸쳐 지거를 낮게 기울이세요. F를 누를 때는 오른쪽이 유량, 위쪽이 높이입니다.");
                Rule(card.transform,new Rect(461,98,1,402),new Color(.35f,.28f,.19f));
            }
            else if(kind=="guide") {
                float left=500,right=500;
                GuideSection(card.transform,36,ref left,"따르기","Q를 누르는 동안 실제 양이 늘어납니다. Shift 또는 미세 따르기로 속도를 낮춥니다. 지거로 잰 뒤 대상을 고르고 E로 옮깁니다.");
                GuideSection(card.transform,36,ref left,"Stir","혼합 잔에 얼음과 재료를 담고 S를 누른 채 잔 둘레를 돕니다. R로 거릅니다.");
                GuideSection(card.transform,36,ref left,"Build","서빙 잔에서 얼음과 재료를 가볍게 섞습니다. G로 젓고 필요한 가니시를 놓습니다.");
                GuideSection(card.transform,484,ref right,"Shake","셰이커에 재료와 얼음을 담고 L로 닫습니다. "+(owner.Input.ShakerStrainAvailable ?
                    "K와 좌우 움직임으로 흔든 뒤 열어 T로 옮기거나 U로 거릅니다. X로 재료를 조금씩 더하고, G로 서빙 잔을 가볍게 저을 수 있습니다." :
                    "K와 좌우 움직임으로 흔든 뒤 열고 T로 옮깁니다. X로 선택한 재료를 조금씩 더할 수 있습니다."));
                GuideSection(card.transform,484,ref right,"Float","재료마다 지거로 양을 잽니다. F를 누른 채 화면 중앙 아래에서 천천히 붓습니다. 오른쪽으로 갈수록 빠르고 위로 갈수록 높습니다.");
                Rule(card.transform,new Rect(461,98,1,402),new Color(.35f,.28f,.19f));
            }
            else if(kind=="settings")
            {
                Text(card.transform,new Rect(36,438,860,50),"소리와 글자 설정은 새로운 기록에서도 유지됩니다.",20,muted);
                var volumes=new List<(Button Control,float Level)>();
                void ShowVolume() {
                    if(art!=null) foreach(var pair in volumes) pair.Control.image.sprite=Mathf.Approximately(pair.Level,owner.MasterVolume) ? art.Picked : art.Key;
                }
                void Volume(float x,float width,string label,float value) {
                    var control=Button(card.transform,new Rect(x,352,width,48),label,()=>{owner.ChangeSettings(value,owner.LargeText,owner.HighContrast); ShowVolume();});
                    volumes.Add((control,value));
                }
                Volume(36,268,"소리 낮게",.3f); Volume(320,268,"소리 보통",.65f); Volume(604,292,"고요하게",0); ShowVolume();
                Button(card.transform,new Rect(36,282,410,48),"글자 크기 바꾸기",()=>{owner.ChangeSettings(owner.MasterVolume,!owner.LargeText,owner.HighContrast); focusControlName="글자 크기 바꾸기"; BuildModal(kind);},face:owner.LargeText ? art?.Picked : null);
                Button(card.transform,new Rect(462,282,434,48),"글자 대비 바꾸기",()=>{owner.ChangeSettings(owner.MasterVolume,owner.LargeText,!owner.HighContrast); focusControlName="글자 대비 바꾸기"; BuildModal(kind);},face:owner.HighContrast ? art?.Picked : null);
                Button(card.transform,new Rect(36,190,268,48),"새로 시작…",()=>owner.OpenModal("reset"));
                Button(card.transform,new Rect(320,190,268,48),"저장된 기록으로 나가기",()=>owner.ReturnToSavedMenu());
                Button(card.transform,new Rect(604,190,292,48),"게임 종료",()=>UnityEngine.Application.Quit());
            }
            else if(kind=="reset")
            {
                Text(card.transform,new Rect(36,252,860,210),"현재 이야기의 진행과 발견을 새 기록으로 바꿉니다.\n소리와 읽기 설정은 유지됩니다.",23,ink);
                Button(card.transform,new Rect(36,160,410,52),"새 기록으로 시작",()=>owner.BeginNew(true));
            }
            else if(kind=="recovery")
            {
                Text(card.transform,new Rect(36,252,860,210),"최근 기록을 읽지 못했습니다. 이전에 확인된 기록으로 돌아갑니다.\n\n"+(owner.Saved?.Message ?? ""),21,ink);
                Button(card.transform,new Rect(36,160,410,52),"이전 기록으로 이어 하기",()=>owner.ContinueRun(true));
            }
            else
            {
                Text(card.transform,new Rect(36,252,860,210),"읽던 곳을 그대로 두었습니다. 저장할 수 있게 되면 다시 시도해 주세요.\n\n"+owner.Session?.SaveError,21,ink);
                Button(card.transform,new Rect(36,160,410,52),"저장 다시 시도",()=>owner.RetrySave());
                Button(card.transform,new Rect(462,160,434,52),"저장된 기록으로 나가기",()=>owner.ReturnToSavedMenu());
            }
            var close=kind!="save_error" ? Button(card.transform,new Rect(728,20,168,40),"돌아가기  Esc",()=>owner.CloseModal()) : card.GetComponentInChildren<Button>();
            var controls=card.GetComponentsInChildren<Button>(); foreach(var control in controls) { var nav=control.navigation; nav.mode=Navigation.Mode.Explicit;
                nav.selectOnLeft=Neighbor(control,controls,Vector2.left); nav.selectOnRight=Neighbor(control,controls,Vector2.right); nav.selectOnUp=Neighbor(control,controls,Vector2.up); nav.selectOnDown=Neighbor(control,controls,Vector2.down); control.navigation=nav; }
            if(focusControlName!=null) preferred=controls.FirstOrDefault(x=>x.name==focusControlName && Available(x.gameObject));
            EventSystem.current.SetSelectedGameObject(preferred!=null && Available(preferred.gameObject) ? preferred.gameObject : close.gameObject);
            focusRecipeId=null; focusControlName=null;
        }
        private void GuideSection(Transform card,float x,ref float top,string heading,string words)
        {
            Paragraph(card,x,ref top,412,heading,18,muted); top-=4;
            Paragraph(card,x,ref top,412,words,19,ink); top-=18;
        }
        private void Paragraph(Transform parent,float x,ref float top,float width,string words,float size,Color color)
        {
            var text=Text(parent,new Rect(x,0,width,1),words,size,color);
            if(art!=null && color==muted) text.fontStyle=FontStyles.Bold;
            float height=Mathf.Ceil(text.GetPreferredValues(words,width,float.PositiveInfinity).y)+2;
            top-=height; Position(text.rectTransform,new Rect(x,top,width,height));
        }
        private static bool HasClue(KnowledgeProjection p)=>p.Name!=null || p.Method!=null || p.Ingredients.Count>0 || p.Amounts.Count>0 || p.PreparationVisible || p.GarnishVisible;
        private static string RecipeLabel(KnowledgeProjection p)=>p.Name ?? (HasClue(p) ? "들었던 한 잔" : "아직 빈 페이지");
        private static string GlasswareLabel(string glass)=>glass=="old_fashioned" ? "올드 패션드 잔" : glass=="cocktail" ? "칵테일 잔" : glass=="tumbler" ? "텀블러 잔" : glass=="flute" ? "플루트 잔" : "잔";
        private Button Book(Transform card)
        {
            var knowledge=owner.Session?.Knowledge ?? owner.Content.CreateKnowledge(); var ids=owner.Content.Catalog.Recipes.Keys.ToArray(); recipePage=Mathf.Clamp(recipePage,0,ids.Length-1);
            var indexPaper=Panel(card,new Rect(20,88,244,424),new Color(.10f,.092f,.078f),skin:art?.Linen); indexPaper.GetComponent<Image>().raycastTarget=false;
            Button preferred=null; int index=0;
            foreach(string id in ids) {
                int page=index; string recipeId=id;
                var entry=knowledge.Project(id);
                var button=Button(card,new Rect(28,460-index*45,228,40),RecipeLabel(entry),()=>{recipePage=page; focusRecipeId=recipeId; BuildModal("codex");},18,index==recipePage ? art?.Picked : art?.Row);
                button.name="Recipe page "+index;
                if(art!=null) {
                    var label=button.GetComponentInChildren<TextMeshProUGUI>();
                    label.alignment=TextAlignmentOptions.MidlineLeft; label.rectTransform.offsetMin=new Vector2(38,1);
                    Stamp(button.transform,new Rect(14,11,16,18),entry.Known ? art.KeptPage : HasClue(entry) ? art.HeardPage : art.BlankPage);
                } else button.GetComponent<Image>().color=index==recipePage ? new Color(.21f,.17f,.11f) : new Color(.12f,.11f,.09f,.65f);
                if(index==recipePage) Rule(button.transform,new Rect(4,10,2,20),gold).name="Current recipe mark";
                if(id==focusRecipeId) preferred=button; index++;
            }
            Rule(card,new Rect(280,96,1,410),gold);
            var projection=knowledge.Project(ids[recipePage]); var recipe=owner.Content.Catalog.Recipes[ids[recipePage]];
            Text(card,new Rect(308,472,594,48),projection.Name ?? "이름을 기다리는 한 잔",28,ink);
            Text(card,new Rect(308,440,594,30),(projection.Known ? "만들어 본 기록" : "대화 속에서 들은 단서")+"    ·    "+(projection.Method ?? "제조법 미상"),16,muted);
            float top=436;
            Paragraph(card,308,ref top,594,"재료와 양",14,muted); top-=3;
            if(projection.Ingredients.Count==0) Paragraph(card,308,ref top,594,"아직 적어 둔 재료가 없습니다.",20,ink);
            else foreach(string id in projection.Ingredients) {
                var ingredient=Text(card,new Rect(308,0,414,1),owner.Content.IngredientNames[id],20,ink);
                var amount=Text(card,new Rect(734,0,168,1),(projection.Amounts.TryGetValue(id,out var ml) ? Ml(ml)+" ml" : "양 미상")+
                    (projection.PreparationVisible && recipe.DashIngredient==id ? " · Dash" : ""),20,ink);
                amount.alignment=TextAlignmentOptions.TopRight;
                float row=Mathf.Ceil(Mathf.Max(ingredient.GetPreferredValues(ingredient.text,414,float.PositiveInfinity).y,
                    amount.GetPreferredValues(amount.text,168,float.PositiveInfinity).y))+2;
                top-=row; Position(ingredient.rectTransform,new Rect(308,top,414,row)); Position(amount.rectTransform,new Rect(734,top,168,row));
                Rule(card,new Rect(308,top,594,1),new Color(.26f,.22f,.17f,.55f));
            }
            top-=8; Paragraph(card,308,ref top,594,"준비",14,muted); top-=3;
            Paragraph(card,308,ref top,594,projection.PreparationVisible ? Preparation(recipe,projection) : "준비 순서는 아직 듣지 못했습니다.",18,ink);
            var finish=new List<string>(); var presentation=owner.Content.RecipePresentation[recipe.Id];
            if(projection.Known) finish.Add(GlasswareLabel(presentation.Glassware));
            if(projection.PreparationVisible) finish.Add(recipe.Method=="build" ? "서빙 얼음" : "서빙 얼음 없음");
            if(finish.Count>0 || projection.GarnishVisible) {
                top-=5; Rule(card,new Rect(308,top+3,594,1),new Color(.35f,.28f,.19f));
                string words=string.Join(" · ",finish);
                if(projection.GarnishVisible) words+=(words.Length>0 ? "\n" : "")+Garnish(recipe,presentation);
                Paragraph(card,308,ref top,594,"마무리 · "+words,18,ink);
            }
            Text(card,new Rect(30,26,650,30),"발견은 이름을 남깁니다. 단서는 그 전의 길을 비춥니다.",15,muted);
            return preferred;
        }
        private string Preparation(StirRecipe recipe,KnowledgeProjection projection)
        {
            if(recipe.Method=="stir") return "혼합 잔에 얼음 · 재료를 담은 뒤 원을 그리며 젓기\n서빙 잔에 거르기";
            if(recipe.Method=="build") return "서빙 잔에 얼음과 재료 · 가볍게 젓기";
            if(recipe.Method=="float") return string.Join(" → ",recipe.LayerOrder.Select(id=>projection.Ingredients.Contains(id) ? owner.Content.IngredientNames[id] : "아직 모르는 재료"))+"\n각 재료를 낮게, 천천히 층으로 쌓기";
            if(recipe.ShakeFinish==ShakeFinishPolicy.StrainOnly) return "재료와 얼음을 셰이커에\n뚜껑을 닫고 흔들기 · 열어서 U로 거르기";
            string late=projection.Ingredients.Contains(recipe.LateIngredient) ? owner.Content.IngredientNames[recipe.LateIngredient] : "나중에 더할 재료";
            return late+" 제외 · 나머지 재료와 얼음을 셰이커에\n뚜껑을 닫고 흔들기 · "+(recipe.ShakeFinish==ShakeFinishPolicy.StrainThenPourAndGentleStir ?
                "열어서 U로 거르기\n"+late+" · 마지막에 양을 재어 따르고 G로 가볍게 젓기" : "열어 잔에 옮기기\n"+late+" · 마지막에 Splash");
        }
        private static string Garnish(StirRecipe recipe,RecipePresentation presentation)
        {
            if(recipe.RequiredGarnish==null) return presentation.OptionalGarnish ? "가니시 생략 가능" : "가니시 없음";
            string name=recipe.RequiredGarnish=="cherry" ? "체리" : recipe.RequiredGarnish=="orange_slice" ? "오렌지 슬라이스" : "오렌지 제스트";
            return name+" · "+(recipe.GarnishPosition=="in_glass" ? "잔 안" : "잔 가장자리");
        }
        private static Selectable Neighbor(Button origin,Button[] controls,Vector2 direction)
        {
            Vector2 center=origin.transform.position; Button best=origin; float score=0;
            foreach(var c in controls) { if(c==origin || !Available(c.gameObject)) continue; Vector2 delta=(Vector2)c.transform.position-center; float forward=Vector2.Dot(delta,direction);
                if(forward>0 && forward/delta.sqrMagnitude>score) { score=forward/delta.sqrMagnitude; best=c; } } return best;
        }
    }
}
