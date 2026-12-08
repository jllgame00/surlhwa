using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Surlhwa.Application;
using Surlhwa.ContentIO;
using Surlhwa.Domain;
using Surlhwa.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Surlhwa.VisualRenewal
{
    // The sole entry point is the isolated study scene. No runtime bootstrap or Resources assets.
    public sealed class InterfaceWorkbenchStudy : MonoBehaviour
    {
        public TMP_FontAsset typeface;
        public Font workbenchTypeface;
        public TextAsset contentBundle;
        public Texture2D[] surfaces, shells;
        public AudioClip[] workbenchClips;
        public Camera studyCamera;
        public string captureDirectory;
        private readonly Dictionary<string, Texture2D> originals = new Dictionary<string, Texture2D>();
        private Dictionary<string, Texture2D> workbenchArt;
        private MonoBehaviour physical;
        private Camera roomCamera;
        private RectTransform canvas, page;
        private CampaignContent content;
        private RecipeKnowledge knowledge;
        private string selectedRecipe;
        private int screen, line;
        private bool skinned;
        private float beforeMedian,beforeP95,afterMedian,afterP95;
        private readonly List<Button> controls = new List<Button>();
        private static readonly Color Cream = Rgb(0xf5e5c4), Ink = Rgb(0x383031), Faint = Rgb(0x625140), Brass = Rgb(0xe4c193);
        private const string RoomPath = "Assets/Surlhwa/Scenes/Bar_Q1_Final.unity";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string EntryRecipe = "recipe_test_stir";

        private IEnumerator Start()
        {
            content = CampaignContentLoader.Load(contentBundle.text);
            knowledge = content.CreateKnowledge();
            selectedRecipe = EntryRecipe;
            SceneManager.sceneLoaded += RoomLoaded;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(RoomPath, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            yield return SceneManager.LoadSceneAsync(RoomPath, LoadSceneMode.Additive);
#endif
            BuildWorkbench();
            var surface = new GameObject("Study reading canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            surface.transform.SetParent(transform, false);
            surface.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = surface.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            scaler.matchWidthOrHeight = .5f;
            canvas = (RectTransform)surface.transform;
            var events = new GameObject("Study input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            var input = events.GetComponent<InputSystemUIInputModule>();
            input.AssignDefaultActions();
            Show(0);
            var args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-v0-study-capture");
            if (flag >= 0 && flag + 1 < args.Length) captureDirectory = args[flag + 1];
            if (!string.IsNullOrEmpty(captureDirectory)) {
                for(int i=0;i<8;i++) yield return null;
                yield return Capture(Path.GetFullPath(captureDirectory));
            }
        }

        private void RoomLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != RoomPath) return;
            var owner = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CampaignController>(true)).Single();
            // SceneLoaded precedes Start. This rendering fixture never opens the campaign save store.
            owner.enabled = false;
            roomCamera = owner.Camera;
            studyCamera.enabled = false;
            foreach(var actor in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CharacterView>(true)))
                actor.Show(actor == owner.Bartender || actor == owner.Prince, actor != owner.Bartender);
            owner.Prince.transform.position = owner.Ordinary.transform.position;
            var view = owner.GetComponent<Q1ProductionView>();
            if(view != null) view.ApplyView(false);
        }

        private void BuildWorkbench()
        {
            var type = Type.GetType("Surlhwa.Prototype.WorkbenchPlayer, Surlhwa.Prototype");
            if (type == null) return;
            var host = new GameObject("Phase 4E physical workbench");
            host.transform.SetParent(transform, false);
            host.SetActive(false);
            physical = (MonoBehaviour)host.AddComponent(type);
            type.GetField("bundle").SetValue(physical, contentBundle);
            type.GetField("lettering").SetValue(physical, workbenchTypeface);
            string[] fields = {"glass","iceSound","pour","stir","shake","strain","room"};
            for(int i=0; i<fields.Length && i<workbenchClips.Length; i++) type.GetField(fields[i]).SetValue(physical,workbenchClips[i]);
        }

        private void Physical(bool on)
        {
            if (physical == null) return;
            physical.gameObject.SetActive(on);
            if(!on) return;
            physical.SendMessage("OnApplicationFocus", true);
            if(workbenchArt != null) return;
            // 4E reads this exact per-instance collection for both painting and alpha hit testing.
            workbenchArt = (Dictionary<string, Texture2D>)physical.GetType().GetField("art", Private).GetValue(physical);
            foreach(var texture in shells) originals.Add(texture.name, workbenchArt[texture.name]);
            Skin(true);
        }

        private void Skin(bool enabled)
        {
            foreach(var texture in shells) workbenchArt[texture.name] = enabled ? texture : originals[texture.name];
            skinned = enabled;
        }
        private void OnDestroy() => SceneManager.sceneLoaded -= RoomLoaded;
        private static Color Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb,255);
        private Texture2D Art(string name) => surfaces.First(t => t.name == name);

        private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var o = new GameObject(name,typeof(RectTransform));
            var t = (RectTransform)o.transform; t.SetParent(parent,false);
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(0,1); t.anchoredPosition = new Vector2(x,-y); t.sizeDelta = new Vector2(w,h);
            return t;
        }
        private RawImage Layer(string name, float x, float y, float w, float h, Texture2D texture = null)
        {
            var image = Rect(page, name, x,y,w,h).gameObject.AddComponent<RawImage>();
            image.texture = texture; image.raycastTarget = false; return image;
        }
        private void Rule(float x,float y,float w, Color color) => Layer("Rule",x,y,w,2).color=color;
        private TextMeshProUGUI Label(Transform parent,string name,string value,float x,float y,float w,float h,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft)
        {
            var text=Rect(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font=typeface; text.fontSize=size; text.text=value; text.color=color; text.alignment=align;
            text.richText=false; text.textWrappingMode=TextWrappingModes.Normal; text.raycastTarget=false;
            return text;
        }
        private Button Action(string name,float x,float y,float w,float h,UnityEngine.Events.UnityAction action,bool available=true,bool selected=false,string icon=null,string hint=null)
        {
            var target=Layer(name,x,y,w,h);
            target.raycastTarget=true;
            var button=target.gameObject.AddComponent<Button>(); button.targetGraphic=target;
            button.transition=Selectable.Transition.None; button.interactable=available; button.onClick.AddListener(action);
            var nav=button.navigation; nav.mode=Navigation.Mode.Automatic;button.navigation=nav;
            var face=target.gameObject.AddComponent<StudyControlFace>();
            if(icon!=null){
                var symbol=Rect(target.transform,"Icon",14,(h-16)/2,24,16).gameObject.AddComponent<RawImage>();
                symbol.texture=Art("icon-"+icon);symbol.raycastTarget=false;
            }
            if(hint!=null){
                var tip=Layer("Help for "+name,Mathf.Min(x,950),y-50,290,44,Art("cloth-strip"));
                Label(tip.transform,"Tooltip",hint,12,0,266,41,16,Cream,TextAlignmentOptions.Center);
                face.tip=tip.gameObject;face.tip.SetActive(false);
            }
            face.Initialize(target,Art("control-idle"),Art("control-focus"),Art("control-pressed"),Art("control-selected"),Art("control-disabled"),selected);
            float inset=icon==null?12:38;
            Label(target.transform,"Korean label",name,inset,0,w-inset-12,h,18,available?Cream:Rgb(0xc5c2b0),TextAlignmentOptions.Center);
            controls.Add(button);
            return button;
        }
        private void Show(int next)
        {
            if (next==3 && physical==null) return;
            screen=next;
            if(page!=null){page.gameObject.SetActive(false);Destroy(page.gameObject);}
            controls.Clear();
            if(roomCamera!=null) roomCamera.enabled=next!=3;
            studyCamera.enabled=next==3;
            Physical(next==3);
            if(next==3) { EventSystem.current.SetSelectedGameObject(null); return; }
            page=Rect(canvas,"Reading surface",0,0,1280,720);
            if(next==0) Dialogue();
            else if(next==1) Book();
            else Recipe();
            Canvas.ForceUpdateCanvases();
            EventSystem.current.SetSelectedGameObject(controls.First(b=>b.interactable).gameObject);
        }
        private void Dialogue()
        {
            Layer("Dialogue cloth",134,526,1012,166,Art("cloth-strip"));
            string id="text_rc1_038"+(1+line);
            string speaker=line==0?"둘째 밤":content.Texts[content.Guests["guest_little_prince"].DisplayTextId.Value].Value;
            Label(page,"Speaker",speaker,183,540,740,30,19,Brass);
            Label(page,"Spoken line",content.Texts[id].Value,183,579,852,61,25,Cream);
            Action("계속",944,641,153,37,()=>{ if(line<3){line++;Show(0);} else Show(3); },line<3||physical!=null,icon:"turn");
            Action("도감",182,641,122,37,()=>Show(1),icon:"book",hint:"지금까지 적은 제조법을 펼칩니다.");
            Action("조주대",318,641,133,37,()=>Show(3),physical!=null,icon:"glass");
        }
        private void Book()
        {
            Layer("Page shade",0,0,1280,720).color=new Color(0.075f,.08f,.09f,.62f);
            Layer("Bound book",112,76,1056,568,Art("ledger"));
            Label(page,"Book title","한 잔의 기록",174,125,382,60,38,Ink);
            Rule(176,204,357,Rgb(0xa88b68));
            string[] ids={EntryRecipe,"recipe_dry_martini"};
            for(int i=0;i<ids.Length;i++){
                string id=ids[i];var projection=knowledge.Project(id);
                Action(projection.Name??"아직 빈 페이지",178,240+i*77,354,54,()=>{selectedRecipe=id;Show(1);},true,selectedRecipe==id);
            }
            var current=knowledge.Project(selectedRecipe);
            if(current.Known) Layer("Recorded rocks glass",799,157,172,146,Art("rocks-study"));
            Label(page,"Selected entry",current.Name??"아직 빈 페이지",717,310,342,58,35,Ink,TextAlignmentOptions.Center);
            Label(page,"Knowledge",current.Known?"기록한 제조법":"아직 적어 둔 재료가 없습니다.",707,380,362,57,21,Faint,TextAlignmentOptions.Center);
            Action(current.Known?"제조법 펼치기":"기록을 기다리는 중",746,475,284,51,()=>Show(2),current.Known);
            Action("덮기",178,533,145,44,()=>Show(0));
        }
        private void Recipe()
        {
            var p=knowledge.Project(selectedRecipe);
            if(!p.Known){Show(1);return;}
            Layer("Page shade",0,0,1280,720).color=new Color(.075f,.08f,.09f,.57f);
            Layer("Field card",290,64,704,580,Art("recipe-leaf"));
            Label(page,"Method",p.Method,376,112,315,32,18,Faint);
            Label(page,"Recipe",p.Name,373,146,507,72,47,Ink);
            Rule(377,234,521,Rgb(0xa68c69));
            int row=0;
            foreach(var ingredient in p.Ingredients){
                Label(page,"Ingredient",content.IngredientNames[ingredient],378,255+48*row,316,43,23,Ink);
                Label(page,"Amount",p.Amounts[ingredient].ToString("0.##",CultureInfo.InvariantCulture)+" ml",694,255+48*row,204,43,22,Ink,TextAlignmentOptions.MidlineRight);
                row++;
            }
            Rule(377,413,521,Rgb(0xa68c69));
            var recipe=content.Catalog.Recipes[selectedRecipe];
            if(selectedRecipe!=EntryRecipe || recipe.Method!="stir" || content.RecipePresentation[selectedRecipe].Glassware!="old_fashioned")
                throw new InvalidOperationException("The recipe-leaf specimen requires the known Seolya Stir record.");
            if(p.PreparationVisible) Label(page,"Stir preparation","혼합 잔에 얼음 · 재료를 담은 뒤 원을 그리며 젓기\n서빙 잔에 거르기",378,428,521,80,20,Faint);
            Action("도감으로",377,537,200,46,()=>Show(1));
            Action("조주대로",600,537,218,46,()=>Show(3),physical!=null);
        }
        private void Update()
        {
            if(canvas==null || Keyboard.current==null) return;
            var kb=Keyboard.current;
            if(screen==3) {if(kb.f1Key.wasPressedThisFrame) Show(0);return;}
            if(kb.escapeKey.wasPressedThisFrame && screen!=0){Show(screen==2?1:0);return;}
            if(kb.tabKey.wasPressedThisFrame){
                var enabled=controls.Where(b=>b.interactable).ToList();
                int index=enabled.FindIndex(b=>b.gameObject==EventSystem.current.currentSelectedGameObject);
                int step=kb.shiftKey.isPressed?-1:1;
                EventSystem.current.SetSelectedGameObject(enabled[(index+step+enabled.Count)%enabled.Count].gameObject);
            }
        }
        private void OnGUI()
        {
            if(screen!=3 || physical==null) return;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            var rect=new UnityEngine.Rect((Screen.width-1280*scale)/2+726*scale,(Screen.height-720*scale)/2+22*scale,155*scale,35*scale);
            GUI.depth=-1000;
            var input=physical.GetComponent<SliceInputAdapter>();
            if(skinned && input!=null && input.ActiveTool=="pour"){
                var session=(IBrewingSession)physical.GetType().GetField("session",Private).GetValue(physical);
                var quantity=session.Brew.Container(input.Target).TotalMl.ToString("0.##",CultureInfo.InvariantCulture);
                var readout=new UnityEngine.Rect(rect.x-370*scale,rect.y-7*scale,352*scale,49*scale);
                GUI.DrawTexture(readout,Art("cloth-strip"));
                var type=new GUIStyle(GUI.skin.label){font=workbenchTypeface,fontSize=Mathf.RoundToInt(18*scale),alignment=TextAnchor.MiddleCenter};
                GUI.Label(readout,content.IngredientNames[input.SelectedIngredient]+"    ·    "+quantity+" ml",type);
            }
            GUI.DrawTexture(rect,Art("control-idle"));
            if(GUI.Button(rect,"대화로  F1",new GUIStyle(GUI.skin.label){font=workbenchTypeface,fontSize=Mathf.RoundToInt(17*scale),alignment=TextAnchor.MiddleCenter})) Show(0);
        }

        private IEnumerator Frame(string folder,string name)
        {
            yield return new WaitForEndOfFrame();
            var pixels=ScreenCapture.CaptureScreenshotAsTexture();
            var data=pixels.GetPixels32();
            var colors=new HashSet<Color32>();
            for(int i=0;i<data.Length;i+=47) colors.Add(data[i]);
            if(colors.Count<24) throw new InvalidOperationException(name+" produced an empty or near-uniform game frame.");
            if(screen!=3){
                foreach(var text in page.GetComponentsInChildren<TextMeshProUGUI>()){
                    text.ForceMeshUpdate();
                    if(text.isTextOverflowing || text.textInfo.characterInfo.Take(text.textInfo.characterCount)
                        .Any(c=>c.isVisible && (c.textElement==null || c.textElement.glyph==null)))
                        throw new InvalidOperationException("Invalid visible Korean text in "+name+": "+text.text);
                }
            }
            File.WriteAllBytes(Path.Combine(folder,name+".png"),pixels.EncodeToPNG()); Destroy(pixels);
        }
        private IEnumerator Pointer(Mouse mouse,float x,float y,bool down,float delay)
        {
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            var point=new Vector2((Screen.width-1280*scale)/2+x*scale,(Screen.height-720*scale)/2+(720-y)*scale);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left,down));
            yield return null; yield return new WaitForSecondsRealtime(delay);
        }
        private IEnumerator Timings(bool after)
        {
            for(int i=0;i<8;i++)yield return null;
            var intervals=new float[36];
            for(int i=0;i<intervals.Length;i++){yield return null;intervals[i]=Time.unscaledDeltaTime*1000f;}
            Array.Sort(intervals);
            if(after){afterMedian=intervals[17];afterP95=intervals[34];}
            else{beforeMedian=intervals[17];beforeP95=intervals[34];}
        }
        private IEnumerator Capture(string folder)
        {
            Directory.CreateDirectory(folder);
            var mouse=InputSystem.AddDevice<Mouse>("V0ReviewMouse"); mouse.MakeCurrent();
            var kb=InputSystem.AddDevice<Keyboard>("V0ReviewKeyboard"); kb.MakeCurrent();
            try {
                yield return Frame(folder,"dialogue");
                // Open the book through the on-screen button, then travel to the recipe by keyboard.
                yield return Pointer(mouse,240,660,false,.05f); yield return Pointer(mouse,240,660,true,.07f);
                yield return Pointer(mouse,240,660,false,.08f);
                if(screen!=1) throw new InvalidOperationException("Mouse did not open the book.");
                yield return Frame(folder,"codex");
                for(int i=0;i<2;i++){
                    InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Tab));yield return null;yield return null;
                    InputSystem.QueueStateEvent(kb,new KeyboardState());yield return null;yield return null;
                }
                InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Enter)); yield return null;yield return null;
                InputSystem.QueueStateEvent(kb,new KeyboardState());yield return null;yield return null;
                if(screen!=2) throw new InvalidOperationException("Keyboard did not open the focused recipe.");
                yield return Frame(folder,"recipe");
                yield return Pointer(mouse,708,559,true,.07f); yield return Pointer(mouse,708,559,false,.08f);
                if(screen!=3) throw new InvalidOperationException("Unable to open the original Phase 4E workbench.");
                Skin(false);yield return Timings(false);yield return Frame(folder,"workbench-before");
                Skin(true);yield return Timings(true);yield return Frame(folder,"workbench-after");
                var session=(IBrewingSession)physical.GetType().GetField("session",Private).GetValue(physical);
                var adapter=physical.GetComponent<SliceInputAdapter>();
                yield return Pointer(mouse,506,605,false,.08f);yield return Pointer(mouse,506,605,true,.10f);
                yield return Pointer(mouse,341,326,true,.27f);
                if(session.Brew.Container(ContainerRole.Jigger).TotalMl!=0) throw new InvalidOperationException("Contact changed volume before tilt.");
                yield return Pointer(mouse,424,326,true,.28f);
                yield return Frame(folder,"pour-after");
                yield return Pointer(mouse,424,326,false,.14f);
                var state=session.Brew.Container(ContainerRole.Jigger);
                var amount=state.TotalMl;
                yield return new WaitForSecondsRealtime(.18f);
                Skin(false);yield return null;yield return Frame(folder,"settled-before");
                Skin(true);yield return null;yield return Frame(folder,"settled-after");
                if(adapter.SelectedIngredient!="rye_whiskey" || !state.Amounts.ContainsKey("rye_whiskey") ||
                    amount<=0 || session.Brew.Container(ContainerRole.Jigger).TotalMl!=amount || !skinned)
                    throw new InvalidOperationException("Pour, identity or release contract failed.");
                File.WriteAllText(Path.Combine(folder,"checks.json"),JsonUtility.ToJson(new Receipt{
                    width=Screen.width,height=Screen.height,ingredient=adapter.SelectedIngredient,acceptedMl=(float)amount,
                    artCount=shells.Length,mouseOpenedBook=true,keyboardOpenedRecipe=true,contactMl=0,releaseStable=true,
                    frameSamplesPerSkin=36, beforeMedianMs=beforeMedian, beforeP95Ms=beforeP95, afterMedianMs=afterMedian, afterP95Ms=afterP95
                },true));
            } finally {InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(kb);}
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            UnityEngine.Application.Quit(0);
#endif
        }
        [Serializable] private sealed class Receipt
        {
            public int width,height,artCount,contactMl,frameSamplesPerSkin; public float acceptedMl,beforeMedianMs,beforeP95Ms,afterMedianMs,afterP95Ms; public string ingredient;
            public bool mouseOpenedBook,keyboardOpenedRecipe,releaseStable;
        }
    }
}
