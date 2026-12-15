using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Surlhwa.Application;
using Surlhwa.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Surlhwa.Presentation
{
    // Phase 4D geometry in top-left 1280 x 720 coordinates, on the campaign's camera canvas.
    internal sealed partial class CampaignBench : ITextPreprocessor
    {
        // Break long shelf captions at a word boundary without changing the ingredient name.
        string ITextPreprocessor.PreprocessText(string text)
        {
            int split=text.Length>8 ? text.LastIndexOf(' ') : -1;
            return split>0 ? text.Substring(0,split)+"\n"+text.Substring(split+1) : text;
        }

        private readonly CampaignController owner;
        private readonly RectTransform root, tools;
        private readonly TextMeshProUGUI shelfTitle, guidance, selection, badge;
        private readonly Button previous, next, fine;
        private readonly Button[] methods=new Button[4];
        private readonly Dictionary<string,TextMeshProUGUI> meters=new Dictionary<string,TextMeshProUGUI>();
        private readonly Dictionary<string,(Button control,RawImage bottle,RawImage outline,TextMeshProUGUI held,GameObject mark)> shelf=
            new Dictionary<string,(Button,RawImage,RawImage,TextMeshProUGUI,GameObject)>();
        private readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
        private readonly Dictionary<string,Color> liquidColors=new Dictionary<string,Color>();
        private CampaignSession session=>owner.Session;
        private SliceInputAdapter input=>owner.Input;
        private CampaignArtSet theme=>owner.Art;
        private string servingGlass=>Glasses[owner.Workbench?.ServingProfile ?? 0];
        private string[][] pages;
        private string notice, hovered, held, selected, mounted, aligned, returning, preview, tongGarnish;
        private bool parked, gentle, dashed;
        private int category, method, width, heightPixels;
        private float noticeUntil, returnTime, returnAngle, tilt, height, arc, lastAngle, alignmentTime;
        private Vector2 pointer, down, anchor, returnStart;
        private LiquidMovement movement;
        private enum Gesture { Grabbed, Moving, ValidTargetPreview, InvalidTargetPreview, Manipulating }
        private Gesture gesture;
        private static readonly Color Ink=Hex("241e20"), Cream=Hex("fff0d1"), Gold=Hex("edc686");
        private static readonly string[] Tips={
            "혼합 잔에 얼음과 재료를 담고 스푼으로 원을 그리세요.",
            "서빙 잔에 바로 따르고, 필요한 마무리를 해 주세요.",
            "얼음을 넣고 뚜껑을 닫은 뒤 셰이커를 흔드세요.",
            "첫 재료를 담고, 서빙 잔에 스푼을 걸쳐 낮게 부으세요."
        };
        private static readonly string[][] Categories = {
            new[]{"whiskey","rye_whiskey","gin","london_dry_gin","vodka"},
            new[]{"coffee_liqueur","green_chartreuse","maraschino_luxardo"},
            new[]{"vermouth","sweet_red_vermouth","dry_vermouth","campari","fernet","champagne"},
            new[]{"water","angostura_bitters","cream","lemon_juice","simple_syrup","soda_water","fresh_lemon_juice","fresh_lime_juice"}
        };
        private static readonly string[] CategoryNames = {"베이스 스피릿","리큐르","와인과 아페리티프","믹서와 부재료"};
        private static readonly string[] Vessels = {"jigger","mixing","shaker","serving"};
        private static readonly string[] Glasses = {"rocks","cocktail","tall","flute"};
        private static readonly string[] Garnishes = {"cherry","orange","zest"};
        private static readonly Dictionary<string,string> Names = new Dictionary<string,string>{
            {"jigger","지거"},{"mixing","혼합 잔"},{"shaker","셰이커"},{"serving","서빙 잔"},
            {"rocks","록스 잔"},{"cocktail","칵테일 잔"},{"tall","톨 글라스"},{"flute","플루트"},
            {"spoon","바 스푼"},{"lid","셰이커 뚜껑"},{"strainer","스트레이너"},{"scoop","얼음 스쿱"},
            {"cherry","체리"},{"orange","오렌지 슬라이스"},{"zest","오렌지 제스트"},{"tongs","가니시 집게"}
        };
        private static readonly string[] Tints = {
            "c48745","945524","accad3","b9d8c3","b9dce3","622f28","96b84a","e9ced1",
            "c89154","a64e38","d6c487","e14f40","584737","ebcd82",
            "95bfc8","913e29","e9d8b3","e5bb52","ddb984","a6cedb","e2cc58","b0c86e"
        };
        private static Color Hex(string s) { ColorUtility.TryParseHtmlString("#"+s,out var c); return c; }
        private static bool Vessel(string key) => Array.IndexOf(Vessels,key)>=0;
        private bool Bottle(string key) => key!=null && liquidColors.ContainsKey(key);
        private static ContainerRole Role(string key)
        {
            switch(key) {
                case "jigger": return ContainerRole.Jigger;
                case "mixing": return ContainerRole.Mixing;
                case "shaker": return ContainerRole.Shaker;
                case "serving": return ContainerRole.Serving;
                default: throw new ArgumentException(key);
            }
        }
        private string Label(string key) => key==null ? "" : owner.Content.IngredientNames.TryGetValue(key,out var name) ? name : Names.TryGetValue(key,out name) ? name : key;

        internal GameObject Surface=>root.gameObject;
        internal bool Gripping=>held!=null;
        internal float StirSpeed=>StirEnergy;
        internal Vector2 StirScreen=>RectTransformUtility.WorldToScreenPoint(owner.Camera,
            root.TransformPoint(new Vector3(Mouth("mixing").x,720-Mouth("mixing").y,0)));

        internal CampaignBench(CampaignUi ui,CampaignController controller,RectTransform parent)
        {
            owner=controller;
            root=(RectTransform)ui.Panel(parent,new Rect(0,0,1280,720),Color.clear).transform;
            root.name="Campaign workbench";
            root.SetAsFirstSibling();
            foreach(var tex in Resources.LoadAll<Texture2D>("CampaignBench")) art.Add(tex.name,tex);
            int tint=0;
            foreach(var group in Categories) foreach(var id in group) liquidColors.Add(id,Hex(Tints[tint++]));
            if(owner.Content.Supply.Any(id=>!liquidColors.ContainsKey(id) || !art.ContainsKey(id)))
                throw new InvalidOperationException("Missing campaign bottle art or category.");

            TextMeshProUGUI LabelAt(Rect rect,string words,float size,Color color) {
                var text=ui.Text(root,rect,words,size,color);
                text.alignment=TextAlignmentOptions.Center;
                return text;
            }
            RawImage ImageAt(Transform parentNode,Rect rect,Texture2D texture) {
                var image=new GameObject(texture.name,typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(parentNode,false);
                CampaignUi.Position(image.rectTransform,rect);
                image.texture=texture; image.raycastTarget=false;
                return image;
            }
            ImageAt(root,new Rect(0,0,1280,720),art["workbench"]);
            ui.Panel(root,new Rect(0,610,1280,110),Opacity(Ink,.94f));
            var methodNames=new[]{"Stir","Build","Shake","Float"};
            for(int i=0;i<methods.Length;i++) {
                int n=i;
                methods[i]=ui.Button(root,new Rect(18+i*111,618,104,40),methodNames[i],()=>SelectMethod(n));
            }
            ui.Button(root,new Rect(915,618,154,40),"현재 잔 비우기",()=>owner.OpenModal("discard"),15);
            ui.Button(root,new Rect(1079,618,173,40),"손님께 내기",Serve,17,theme.Call);
            ui.Panel(root,new Rect(0,190,1280,41),Opacity(Ink,.93f));
            ui.Panel(root,new Rect(0,0,1280,190),Opacity(Ink,.79f));
            ui.Panel(root,new Rect(97,56,1086,6),Hex("ab7d4c"));
            ui.Panel(root,new Rect(97,51,1086,5),Hex("5e3e30"));
            shelfTitle=LabelAt(new Rect(416,185,448,44),"",19,Gold);
            selection=LabelAt(new Rect(12,186,402,43),"",15,Cream);
            ui.Button(root,new Rect(870,191,120,35),"대상 변경 J",()=>input.Command("target"),14);
            fine=ui.Button(root,new Rect(995,191,120,35),"미세 따르기",()=>input.Fine=!input.Fine,14);
            ui.Button(root,new Rect(1120,191,140,35),"잔 바꾸기 V",()=>owner.HandleCommand("glass"),14);
            Button Arrow(int x,string direction,string words,int delta) {
                var button=ui.Button(root,new Rect(x,53,88,75),words,()=>Page(delta),13);
                var caption=button.GetComponentInChildren<TextMeshProUGUI>().rectTransform;
                caption.offsetMax=new Vector2(-1,-41); caption.offsetMin=new Vector2(1,2);
                ui.Text(button.transform,new Rect(1,30,86,44),direction,26,Gold).alignment=TextAlignmentOptions.Center;
                return button;
            }
            previous=Arrow(8,"←","이전 재료",-1); next=Arrow(1184,"→","다음 재료",1);
            foreach(string id in owner.Content.Supply) {
                var control=ui.Button(root,new Rect(0,1,132,176),Label(id),()=>SelectBottle(id),15,theme.Row);
                control.name="Bottle "+id;
                var label=control.GetComponentInChildren<TextMeshProUGUI>();
                label.textPreprocessor=this;
                label.rectTransform.offsetMin=new Vector2(1,0);
                label.rectTransform.offsetMax=new Vector2(-1,-124);
                var outline=ImageAt(control.transform,new Rect(34,52,64,116),Outline(id));
                outline.color=Hex("ffda76"); outline.enabled=false;
                var bottle=ImageAt(control.transform,new Rect(36,54,60,112),art[id]);
                var heldMark=ui.Text(control.transform,new Rect(2,82,128,34),"사용 중",15,Gold);
                heldMark.alignment=TextAlignmentOptions.Center; heldMark.gameObject.SetActive(false);
                var mark=ui.Panel(control.transform,new Rect(24,55,84,4),Gold);
                mark.GetComponent<Image>().raycastTarget=false;
                bottle.rectTransform.pivot=outline.rectTransform.pivot=new Vector2(.5f,0);
                bottle.rectTransform.anchoredPosition=new Vector2(66,54);
                outline.rectTransform.anchoredPosition=new Vector2(66,52);
                shelf.Add(id,(control,bottle,outline,heldMark,mark));
            }
            foreach(string key in Vessels) {
                float x=Mouth(key).x;
                LabelAt(new Rect(x-76,268,152,30),Label(key),16,Cream);
                ui.Panel(root,new Rect(x-65,239,130,29),Opacity(Ink,.89f));
                meters[key]=LabelAt(new Rect(x-65,239,130,29),"",16,Gold);
            }
            LabelAt(new Rect(38,260,196,36),"얼음통",16,Cream);
            LabelAt(new Rect(1025,265,198,36),"가니시",16,Cream);
            tools=(RectTransform)ui.Panel(root,new Rect(0,0,1280,720),Color.clear).transform;
            tools.name="Tools and liquid";
            tools.GetComponent<Image>().raycastTarget=false;
            guidance=LabelAt(new Rect(280,480,720,36),"",16,Cream);
            badge=LabelAt(new Rect(0,0,165,58),"",15,Cream);
            badge.name="Live measure";
            Surface.SetActive(false);
        }

        private void SelectMethod(int index)
        {
            Cancel(); method=index; notice=null;
            for(int n=0;n<methods.Length;n++) methods[n].image.sprite=n==method ? theme.Picked : theme.Key;
        }

        private void SelectBottle(string id)
        {
            if(session?.CanInteract!=true || !session.Supply.Contains(id) || held!=null || input.SelectedIngredient==id) return;
            input.SelectIngredient(id);
        }

        private void Serve()
        {
            if(session?.CanInteract!=true || session.Brew==null || held!=null) return;
            if(Ml("serving")==0) { Feedback("서빙 잔에 먼저 한 잔을 담아 주세요."); return; }
            owner.Advance();
        }

        private void PickGlass(string key)
        {
            if(owner.Workbench==null) return;
            for(int n=0;n<Glasses.Length && servingGlass!=key;n++) owner.Workbench.CyclePresentationGlass();
            owner.Audio?.Cue("glass");
        }

        private void Page(int delta)
        {
            if(held!=null || session?.CanInteract!=true) return;
            input.Stop();
            category=Mathf.Clamp(category+delta,0,pages.Length-1);
            selected=input.SelectedIngredient;
            returning=hovered=null;
            notice=null;
            ArrangeShelf();
        }

        private void ArrangeShelf()
        {
            var ids=pages[category];
            previous.interactable=category>0; next.interactable=category+1<pages.Length;
            shelfTitle.text=CategoryNames[category]+"    "+(category+1)+" / "+pages.Length;
            foreach(var pair in shelf) {
                int i=Array.IndexOf(ids,pair.Key);
                var item=pair.Value;
                item.control.gameObject.SetActive(i>=0);
                if(i<0) continue;
                var slot=Home(pair.Key);
                CampaignUi.Position((RectTransform)item.control.transform,new Rect(slot.center.x-66,1,132,176));
                item.control.image.sprite=selected==pair.Key ? theme.Picked : theme.Row;
                item.control.image.color=Opacity(Color.white,selected==pair.Key ? .34f:.035f);
                item.mark.SetActive(selected==pair.Key);
                var label=item.control.GetComponentInChildren<TextMeshProUGUI>();
                label.fontStyle=selected==pair.Key ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        private void RefreshShelf()
        {
            if(input.SelectedIngredient!=selected) {
                selected=input.SelectedIngredient;
                int found=Array.FindIndex(pages,page=>Array.IndexOf(page,selected)>=0);
                if(found>=0) category=found;
                ArrangeShelf();
            }
            foreach(string id in pages[category]) {
                var item=shelf[id];
                bool lifted=id==held || id==returning;
                item.bottle.color=Opacity(Color.white,lifted?.14f:1);
                item.held.gameObject.SetActive(id==held);
                var image=item.bottle.rectTransform;
                float scale=Mathf.MoveTowards(image.localScale.x,id==hovered && !lifted ? 1.1f:1,Time.unscaledDeltaTime);
                image.localScale=item.outline.rectTransform.localScale=new Vector3(scale,scale,1);
                item.outline.enabled=id==hovered && !lifted;
            }
            fine.image.sprite=input.Fine ? theme.Picked : theme.Key;
            selection.text=Label(selected)+"  →  "+CampaignUi.TargetName(input.Target);
        }
    }
}
