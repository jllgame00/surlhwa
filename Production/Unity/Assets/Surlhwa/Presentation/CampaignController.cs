using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using Surlhwa.Application;
using Surlhwa.ContentIO;
using Surlhwa.Domain;

namespace Surlhwa.Presentation
{
    public sealed class CampaignController : MonoBehaviour
    {
        public TextAsset Bundle,LegacyBundle; public TMP_FontAsset Font; public Texture2D Grip;
        public TextAsset[] PriorBundles=Array.Empty<TextAsset>();
        public CampaignArtSet Art;
        public Camera Camera; public CharacterView Bartender,Ordinary,Prince,Chunhyang,Mongryong,Quixote,Hamlet,Faust,SimCheong,Odysseus;
        public AudioClip Room,Winter,Pour,Stir,Strain,Ice,Glass,Seat,Entrance,Foot,Music,Shake;
        public CampaignContent Content { get; private set; } public CampaignSession Session { get; private set; }
        public SliceInputAdapter Input { get; private set; } public SliceWorkbenchView Workbench { get; private set; }
        public CampaignUi Ui { get; private set; } public CampaignAudio Audio { get; private set; }
        public CampaignMemoryView Memory { get; private set; }
        public CampaignCastView Cast { get; private set; }
        // The earned empty chair stays in its accepted location. Only later visits use other stools.
        public bool PrinceChairReserved => Session!=null && Content!=null && Content.ActAt(Session.State.SlotIndex)>1 && Session.State.Memories.Any(x=>x.Id=="mem_01");
        public Vector3 SoloGuestSeatPosition => seatPosition+(PrinceChairReserved ? Vector3.left*1.65f : Vector3.zero);
        // The final service stays in history. The bartender has a separate empty glass in the coda.
        internal ServiceSnapshot PresentedService => Session==null || (Content?.Ending!=null &&
            (Session.State.Phase>=CampaignPhase.EndingReady || Session.State.Phase==CampaignPhase.Complete))
            ? null : Session.State.CurrentService?.Snapshot;
        public bool LegacyContinuationPending { get; private set; }
        public CampaignLoadResult Saved { get; private set; } public bool Busy { get; private set; }
        public string StartupError { get; private set; } public string StorageRoot { get; private set; }
        
        
        internal CampaignSaveStore EvidenceStore => store;
        private CampaignSaveStore store; private Vector3 seatPosition; private CampaignPhase lastPhase=(CampaignPhase)(-1); private int lastEncounter=-1; private float poseClock; private int lastCommandFrame=-1;
        private CampaignSession motionSession;
        private CharacterView presentedSolo;
        private CampaignContinuation continuation; private string legacyRoot;
        private readonly System.Collections.Generic.List<(CampaignContinuation Converter,string Root)> historySources=new System.Collections.Generic.List<(CampaignContinuation,string)>();
        public float MasterVolume { get; private set; }=.65f; public bool LargeText { get; private set; } public bool HighContrast { get; private set; }
        private readonly System.Collections.Generic.HashSet<CharacterView> missingActors=new System.Collections.Generic.HashSet<CharacterView>();
        private bool CanShow(CharacterView actor)
        {
            if(actor==null) return false;
            if(actor.Plane!=null && actor.Renderer!=null && actor.Contact!=null && actor.StandingMesh!=null && actor.SeatedMesh!=null && actor.StandingMaterial!=null && actor.SeatedMaterial!=null) return true;
            if(missingActors.Add(actor)) Debug.LogWarning("Slice character presentation missing: "+actor.name+". Logical staging remains available; visual acceptance fails.");
            return false;
        }
        private async void Start()
        {
            try
            {
                Content=CampaignContentLoader.Load(Bundle.text);
                UnityEngine.Application.targetFrameRate=60;
                ConfigureStorage(Environment.GetCommandLineArgs());
                LoadSettings(); store=new CampaignSaveStore(Path.Combine(StorageRoot,"slot1"),Content);
                Input=gameObject.AddComponent<SliceInputAdapter>(); Input.UiCommand=HandleCommand; Input.Configure(Content.Supply);
                var work=new GameObject("Resident ACT 1 workbench"); work.transform.position=new Vector3(.80f,1.055f,-.65f);
                Workbench=work.AddComponent<SliceWorkbenchView>(); Workbench.Initialize(Art!=null ? Art.Grip : Grip); Workbench.ExtendedTools=true;
                if(Art!=null) { Workbench.ApplyArt(Art); gameObject.AddComponent<CampaignCharacterArt>().Initialize(this); }
                Audio=gameObject.AddComponent<CampaignAudio>(); Audio.Initialize(this); Input.AcceptedCue+=Audio.Cue;
                Input.AcceptedCue+=command=>Workbench.ShowAction(command,Input.Target,Session.Brew);
                Ui=gameObject.AddComponent<CampaignUi>(); Ui.Initialize(this,Font); Memory=gameObject.AddComponent<CampaignMemoryView>(); Memory.RefineSurfaces=Art!=null && Art.RefineMemorySurfaces;
                seatPosition=Ordinary!=null ? Ordinary.transform.position : new Vector3(-.72f,0,-2);
                Cast=GetComponent<CampaignCastView>() ?? gameObject.AddComponent<CampaignCastView>(); Cast.Initialize(this,seatPosition); Cast.Hide();
                if(CanShow(Bartender)) Bartender.Show(true,false); if(CanShow(Ordinary)) Ordinary.Show(false,true); if(CanShow(Prince)) Prince.Show(false,true); if(CanShow(Quixote)) Quixote.Show(false,true); if(CanShow(Hamlet)) Hamlet.Show(false,true); if(CanShow(Faust)) Faust.Show(false,true); if(CanShow(SimCheong)) SimCheong.Show(false,true); if(CanShow(Odysseus)) Odysseus.Show(false,true);
                Busy=true; await LoadSavedAsync();
            }
            catch(Exception e) { StartupError=e.Message; Debug.LogError("CAMPAIGN_STARTUP: "+e.Message); }
            finally { Busy=false; }
        }
        public const string PortableProduct="Surlhwa Direct Q1";
        private static string CampaignFolder(string scope) => scope=="act_01" ? "campaign-act1" : "campaign-"+scope.Replace('_','-');
        private void ConfigureStorage(string[] args)
        {
            string Argument(string key,string fallback) {
                int index=Array.IndexOf(args,key);
                return index>=0 && index+1<args.Length ? Path.GetFullPath(args[index+1]) : fallback;
            }
            // The review EXE and its launcher share one profile inside this extracted copy.
            string persistent=!UnityEngine.Application.isEditor && UnityEngine.Application.productName==PortableProduct
                ? Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,"..","Profile"))
                : Path.Combine(UnityEngine.Application.persistentDataPath,"SurlhwaProduction","v1");
            string history=Argument("-campaignHistoryRoot",persistent);
            StorageRoot=Argument("-campaignSaveRoot",Argument("-campaignEvidenceRoot",Path.Combine(persistent,CampaignFolder(Content.Scope))));
            legacyRoot=Argument("-campaignLegacySaveRoot",Path.Combine(history,"campaign-act1"));
            historySources.Clear(); continuation=null;
            if(Content.Scope=="act_01") return;
            historySources.Add((new CampaignContinuation(LegacyBundle!=null ? LegacyBundle.text : null,Bundle.text),legacyRoot));
            foreach(var prior in PriorBundles ?? Array.Empty<TextAsset>()) {
                var converter=new CampaignContinuation(prior!=null ? prior.text : null,Bundle.text);
                if(historySources.Any(x=>x.Converter.SourceContent.Scope==converter.SourceContent.Scope))
                    throw new InvalidOperationException("Duplicate accepted campaign history binding.");
                historySources.Add((converter,Path.Combine(history,CampaignFolder(converter.SourceContent.Scope))));
            }
            historySources.Sort((a,b)=>b.Converter.SourceContent.Slots.Count.CompareTo(a.Converter.SourceContent.Slots.Count));
            SelectContinuationSource();
        }
        private void SelectContinuationSource()
        {
            if(historySources.Count==0) return;
            var selected=historySources.FirstOrDefault(x=>new CampaignSaveStore(Path.Combine(x.Root,"slot1"),x.Converter.SourceContent).HasHistory);
            // Invalid or future generations still own this source namespace. Loading them
            // must surface their problem rather than silently falling back to older history.
            if(selected.Converter==null) selected=historySources[historySources.Count-1];
            continuation=selected.Converter; legacyRoot=selected.Root;
        }
        public void HandleCommand(string command)
        {
            if(Busy || Session?.IsSaving==true || lastCommandFrame==Time.frameCount) return;
            lastCommandFrame=Time.frameCount;
            if(Session?.SaveError!=null) {
                if(command=="advance" && Ui.VisibleModal=="save_error") Ui.ActivateFocused(true);
                return;
            }
            if(command=="back" && Ui.Bench?.Gripping==true) { Ui.Bench.Cancel(); return; }
            if(command=="back") { if(Session?.Modals.Count>0) CloseModal(); else if(Ui.MenuModal!=null) Ui.CloseMenu(); else OpenModal("settings"); return; }
            if(command=="guide" || command=="codex" || command=="settings") { OpenModal(command); return; }
            if(command=="glass") { if(Session?.CanInteract==true && Session.State.Phase==CampaignPhase.Brewing) Workbench.CyclePresentationGlass(); return; }
            if(command=="advance") { if(Ui.ActivateFocused()) return; Advance(); }
        }
        public void OpenModal(string name)
        { Ui.Bench?.Cancel(); Input.Stop(); if(Session!=null) Session.OpenModal(name); else Ui.MenuModal=name; Ui.RememberFocus(); }
        public void CloseModal() { Input.Stop(); if(Session!=null) Session.CloseModal(); else Ui.MenuModal=null; Ui.RestoreFocus(); }
        public async void BeginNew(bool confirmed=false)
        {
            if(Busy || Session?.IsSaving==true) return;
            if(!confirmed && (Saved?.Checkpoint!=null || Session!=null)) { OpenModal("reset"); return; }
            Busy=true; Input.Stop(); Session?.Dispose();
            Session=await CampaignSession.StartAsync(Content,store); LegacyContinuationPending=false; StartupError=null; Input.Bind(Session,Camera,Workbench.MixingCenter); Ui.CloseMenu(); Busy=false;
        }
        private async Task LoadSavedAsync()
        {
            LegacyContinuationPending=false;
            Saved=await Task.Run(()=>store.Load());
            if(continuation!=null && !store.HasHistory)
            {
                SelectContinuationSource();
                Saved=await Task.Run(()=>continuation.LoadSource(Path.Combine(legacyRoot,"slot1")));
                LegacyContinuationPending=Saved.Checkpoint!=null;
            }
        }
        public async void ContinueRun(bool confirmed=false)
        {
            if(Busy || Saved?.Checkpoint==null) return;
            if(Saved.RecoveryRequired && !confirmed) { Ui.MenuModal="recovery"; return; }
            Busy=true; Input.Stop();
            try {
                if(LegacyContinuationPending) {
                    Saved=await continuation.LoadOrImportAsync(Path.Combine(legacyRoot,"slot1"),store,confirmed);
                    if(Saved.Checkpoint==null) { StartupError=Saved.Message; return; }
                    if(Saved.RecoveryRequired && !confirmed) { Ui.MenuModal="recovery"; return; }
                    LegacyContinuationPending=false;
                }
                Session?.Dispose(); Session=CampaignSession.Continue(Content,store,Saved.Checkpoint); Input.Bind(Session,Camera,Workbench.MixingCenter); Ui.CloseMenu(); StartupError=null;
            } catch(Exception e) { StartupError="기록을 이어오지 못했습니다: "+e.Message; }
            finally { Busy=false; }
        }
        public async void Advance()
        {
            if(Session==null || Busy) return; Input.Stop(); await Session.AdvanceAsync(Input.NextEventId());
        }
        public async void Choose(string choice) { if(Session!=null && !Busy) { Input.Stop(); await Session.ChooseAsync(choice,Input.NextEventId()); } }
        public async void RetrySave() { if(Session!=null) await Session.RetrySaveAsync(); }
        public void DiscardDrink()
        {
            Input.Stop(); if(Session?.DiscardBrew(Input.NextEventId())==true) Input.Bind(Session,Camera,Workbench.MixingCenter);
        }
        public async void ReturnToSavedMenu()
        {
            if(Busy || Session?.IsSaving==true) return;
            Busy=true; Input.Stop(); Session?.Dispose(); Session=null; Saved=null; Ui.CloseMenu(); Audio.Refresh(Input,false);
            if(CanShow(Ordinary)) Ordinary.Show(false,true); if(CanShow(Prince)) Prince.Show(false,true); if(CanShow(Quixote)) Quixote.Show(false,true); if(CanShow(Hamlet)) Hamlet.Show(false,true); if(CanShow(Faust)) Faust.Show(false,true); if(CanShow(SimCheong)) SimCheong.Show(false,true); if(CanShow(Odysseus)) Odysseus.Show(false,true);
            Cast?.Hide();
            try { await LoadSavedAsync(); StartupError=null; } catch(Exception e) { StartupError=e.Message; }
            finally { Busy=false; }
        }
        private async void Update()
        {
            if(Content==null || Ui==null) return;
            if(Session!=null)
            {
                Input.ZestAvailable=Session.State.SlotIndex>=17 && Content.Catalog.Recipes.Values.Any(r=>r.RequiredGarnish=="orange_zest");
                Input.ShakerStrainAvailable=Content.ActAt(Session.State.SlotIndex)>=4;
                Ui.StepInput();
                AnimateGuest();
                if(Ui.Bench==null || Session.Brew==null)
                    Workbench.Refresh(Session.Brew,Input,Time.unscaledDeltaTime,PresentedService,Session.CanInteract);
                Ui.Refresh(); Audio.Refresh(Input,Session.CanInteract);
                Memory.Refresh(Session.State,seatPosition); await Session.TickAsync(Math.Min(Time.unscaledDeltaTime,.25f));
            }
            else { Cast?.Hide(); Workbench.Refresh(null,null,0); Audio.Refresh(Input,false); Memory.Refresh(null,seatPosition); Ui.Refresh(); }
        }
        private void AnimateGuest()
        {
            if(Session==null) {
                presentedSolo?.Show(false,true); presentedSolo=null;
                foreach(var guest in new[]{Ordinary,Prince,Quixote,Hamlet,Faust,SimCheong,Odysseus}) guest?.Show(false,true);
                Cast?.Hide(); motionSession=null; lastPhase=(CampaignPhase)(-1); lastEncounter=-1; poseClock=0; return;
            }
            var phase=Session.State.Phase; int encounter=Session.State.SlotIndex;
            if(motionSession!=Session || lastPhase!=phase || lastEncounter!=encounter) {
                if(motionSession!=Session || lastEncounter!=encounter) CampaignCharacterArt.BindOrdinary(Ordinary,Art,encounter);
                motionSession=Session; poseClock=0; lastPhase=phase; lastEncounter=encounter;
                foreach(var guest in new[]{Ordinary,Prince,Quixote,Hamlet,Faust,SimCheong,Odysseus}) guest?.ResetMotion();
                if(phase==CampaignPhase.Arriving) Audio?.Cue("entrance");
            }
            if(Session.CanInteract) poseClock+=Mathf.Min(Time.unscaledDeltaTime,.25f);
            if(CampaignCastView.OwnsGuest(Session.CurrentEncounter.GuestId)) {
                presentedSolo?.Show(false,true); presentedSolo=null;
                foreach(var guest in new[]{Ordinary,Prince,Quixote,Hamlet,Faust,SimCheong,Odysseus}) guest?.Show(false,true);
                Cast?.Refresh(phase,poseClock,seatPosition); return;
            }
            Cast?.Hide();
            Vector3 activeSeat=SoloGuestSeatPosition;
            if((PrinceChairReserved || Art?.RefineMemorySurfaces==true) && phase!=CampaignPhase.Brewing && PresentedService!=null)
                Workbench?.SetServingPresentationPosition(new Vector3(activeSeat.x+.1714286f,1.055f,-.65f));
            CharacterView actor=SelectGuestActor(Session.CurrentEncounter.GuestId);
            if(presentedSolo!=actor) { presentedSolo?.Show(false,true); presentedSolo=actor; }
            foreach(var other in new[]{Ordinary,Prince,Quixote,Hamlet,Faust,SimCheong,Odysseus}) if(other!=actor) other?.Show(false,true);
            if(!CanShow(actor)) { actor?.Show(false,true); return; } // No stale surface when a binding is lost.
            if(phase==CampaignPhase.Welcome || phase==CampaignPhase.Complete || phase>=CampaignPhase.EndingReady || phase==CampaignPhase.NightIntro || phase==CampaignPhase.NightEnd) { actor.Show(false,true); return; }
            Vector3 entry=new Vector3(-4.25f,activeSeat.y,-2.65f);
            var sample=CharacterMotionSample.At(phase,poseClock,activeSeat,entry,CharacterMotionSample.Exit(Camera,entry));
            if(actor.Present(sample) && phase==CampaignPhase.Arriving) Audio?.Cue("seat");
            if(actor.ObserveFootContact(sample,Session.CanInteract,Camera)) Audio?.Cue("foot");
        }
        private void OnApplicationFocus(bool focus) { Ui?.Bench?.Cancel(); Input?.Stop(); Session?.SetFocus(focus); }
        private void OnApplicationPause(bool paused) { OnApplicationFocus(!paused && UnityEngine.Application.isFocused); }
        private void OnDestroy() { Session?.Dispose(); if(Workbench!=null) Destroy(Workbench.gameObject); }
        private CharacterView SelectGuestActor(string guestId)
        {
            if(Content.Guests[guestId].Kind==GuestKind.Ordinary) return Ordinary;
            return guestId=="guest_little_prince" ? Prince : guestId=="guest_quixote" ? Quixote : guestId=="guest_hamlet" ? Hamlet : guestId=="guest_faust" ? Faust : guestId=="guest_simcheong" ? SimCheong : guestId=="guest_odysseus" ? Odysseus : null;
        }
        [Serializable] private sealed class Settings { public int schemaVersion=1; public float master=.65f; public bool largeText,highContrast; }
        private void LoadSettings()
        {
            var p=Path.Combine(StorageRoot,"settings.json");
            if(!File.Exists(p) && Content?.Scope!="act_01" && legacyRoot!=null) {
                p=historySources.Select(x=>Path.Combine(x.Root,"settings.json")).FirstOrDefault(File.Exists) ?? Path.Combine(legacyRoot,"settings.json");
            }
            if(!File.Exists(p)) return;
            try { var s=JsonUtility.FromJson<Settings>(File.ReadAllText(p)); if(s.schemaVersion!=1 || float.IsNaN(s.master) || s.master<0 || s.master>1) return; MasterVolume=s.master; LargeText=s.largeText; HighContrast=s.highContrast; }
            catch(Exception e) { Debug.LogWarning("Settings were not loaded: "+e.Message); }
        }
        public void ChangeSettings(float volume,bool large,bool contrast)
        {
            MasterVolume=Mathf.Clamp01(volume); LargeText=large; HighContrast=contrast;
            try {
                Directory.CreateDirectory(StorageRoot); string path=Path.Combine(StorageRoot,"settings.json"),temp=path+".pending";
                File.WriteAllText(temp,JsonUtility.ToJson(new Settings{master=MasterVolume,largeText=large,highContrast=contrast}));
                if(File.Exists(path)) File.Replace(temp,path,path+".previous"); else File.Move(temp,path);
            } catch(Exception e) { StartupError="설정 저장 실패: "+e.Message; }
        }
    }
}
