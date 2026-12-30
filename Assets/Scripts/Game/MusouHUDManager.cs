using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Yukine.Game
{
    public enum TownModalKind
    {
        None, WorldMap, BagForge, Skills, SignIn, Quests, WishGacha, DemonTower, TalismanHall, Bestiary, Settings, Shop, Pets
    }

    public class UiSpinAndPulse : MonoBehaviour
    {
        public float SpinSpeed = 24f;
        public float PulseAmp = 0.06f;
        public float PulseFreq = 3.2f;
        private Vector3 _baseScale = Vector3.one;
        private void Start() => _baseScale = transform.localScale;
        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Mathf.Abs(SpinSpeed) > 0.01f) transform.Rotate(0f, 0f, SpinSpeed * dt);
            if (PulseAmp > 0.001f)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * PulseFreq) * PulseAmp;
                transform.localScale = _baseScale * s;
            }
        }
    }

    public class UiFloatBob : MonoBehaviour
    {
        public float Amp = 6f;
        public float Freq = 1.45f;
        private RectTransform _rt;
        private Vector2 _basePos;
        private void Start() { _rt = GetComponent<RectTransform>(); _basePos = _rt.anchoredPosition; }
        private void Update()
        {
            if (_rt == null) return;
            _rt.anchoredPosition = _basePos + new Vector2(0f, Mathf.Sin(Time.unscaledTime * Freq) * Amp);
        }
    }

    public class UiPopInBounce : MonoBehaviour
    {
        public float Delay = 0f;
        public float Duration = 0.24f;
        private float _t;
        private void Start() { transform.localScale = Vector3.zero; }
        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_t < Delay) return;
            float p = Mathf.Clamp01((_t - Delay) / Mathf.Max(0.01f, Duration));
            // Overshoot elastic pop: 0 -> 1.12 -> 1.0
            float s = p < 0.72f ? Mathf.Lerp(0.15f, 1.10f, p / 0.72f) : Mathf.Lerp(1.10f, 1.0f, (p - 0.72f) / 0.28f);
            transform.localScale = Vector3.one * s;
            if (p >= 1f) { transform.localScale = Vector3.one; Destroy(this); }
        }
    }

    public class UiTitlePetal : MonoBehaviour
    {
        public float DriftX = -48f;
        public float DriftY = -36f;
        public float SwayAmp = 22f;
        public float SwayFreq = 1.6f;
        public float RotSpeed = 38f;
        public float Phase;
        private RectTransform _rt;
        private Vector2 _pos;
        private void Start() { _rt = GetComponent<RectTransform>(); _pos = _rt.anchoredPosition; }
        private void Update()
        {
            if (_rt == null) return;
            float dt = Time.unscaledDeltaTime;
            _pos.x += DriftX * dt;
            _pos.y += DriftY * dt;
            if (_pos.x < -1040f) _pos.x = 1040f;
            if (_pos.x > 1040f)  _pos.x = -1040f;
            if (_pos.y < -600f)  _pos.y = 600f;
            if (_pos.y > 600f)   _pos.y = -600f;
            float sway = Mathf.Sin(Time.unscaledTime * SwayFreq + Phase) * SwayAmp;
            _rt.anchoredPosition = _pos + new Vector2(sway, 0f);
            _rt.Rotate(0f, 0f, RotSpeed * dt);
        }
    }

    public class MusouFloatText : MonoBehaviour
    {
        public Vector3 WorldPos;
        public float Life, MaxLife;
        public Text Label;
        public RectTransform Rt;
        public Color BaseColor;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Life -= dt;
            if (Life <= 0f) { Destroy(gameObject); return; }
            WorldPos.y += 1.45f * dt;
            if (Camera.main != null) Rt.position = Camera.main.WorldToScreenPoint(WorldPos);
            var c = BaseColor; c.a = Mathf.Clamp01(Life / Mathf.Max(0.01f, MaxLife));
            Label.color = c;
        }
    }

    /// <summary>
    /// Authentic 《造梦西游》 Lacquer-Gold UI Architecture for 《绯樱无双传》:
    /// 1. Atmospheric Title Screen (live animated Yukine in moonlit sakura shrine + Emblem + Enter Town)
    /// 2. Live Open Main Town Lobby (open playable shrine center + Top-Left Hero/Currencies + Top-Right 6 Activity Icons w/ Red Dots + Bottom Function Dock + Giant Portal!)
    /// 3. 10 Rich Pop-Over Modals: World Map (w/ Combat Power warning), Bag+Forge+10, Skills+Cultivation, 7-Day Sign-In, Daily Bounties & Achievements, Sakura Wish Gacha, Endless Demon Tower, Talisman Hall, Bestiary, Settings
    /// 4. In-Stage Combat HUD + Classic Bottom Skill Dock ([U][I][O][Q][H][E]) + Boss Bar + Victory Loot Summary!
    /// Strict layout discipline: every VerticalLayoutGroup enforces childControlHeight = true -> ZERO overflow!
    /// </summary>
    public class MusouHUDManager : MonoBehaviour
    {
        private MusouGameManager _gm;
        private Canvas _canvas;
        private Font _font;

        // Cached Hand-Painted Lacquer-Gold, Warm Luxury Panel, 5 Rarity Slots & Paper-Doll Sprites
        private Sprite _spPlayerFrame, _spBossFrame, _spFlaskFull, _spFlaskEmpty, _spSoulIcon, _spTitleCrest;
        private Sprite _spPanel9, _spCardPlaque, _spBtnNormal, _spBtnActive, _spSunburst, _spPortalCrest, _spPaperDoll;
        private Sprite _spTitleCover, _spTitleLogo, _spGachaCosmos, _spGachaMeteor, _spCutInUltimate;
        private Sprite _spTitleBtnHero, _spSaveSlotCard, _spToastRibbon;
        private Sprite _spBarHp, _spBarMp, _spBarExp, _spAvatarRing, _spCircleMask;
        private readonly Sprite[] _spRaritySlots = new Sprite[9];
        private int _bagFilterSlot = -1; // -1 = All, 0..3 = EquipSlot
        private int _bagPage = 0;
        private int _bagSubTab = 0;      // 0=行囊炼器, 1=三合一升品&图纸锻造, 2=外观幻化衣橱, 3=属性明细
        private string _rebindingKeyAction = "";
        private GameObject _townDummyDpsRoot;
        private Text _townDummyDpsTxt;
        private RectTransform _townDummyPlaqueRt;
        private readonly Text[] _dockKeycapTxts = new Text[7];
        private Text _combatKeyLegendTxt;

        private static readonly Color ColGold    = new Color(0.96f, 0.82f, 0.48f, 1f);
        private static readonly Color ColIvory   = new Color(0.96f, 0.94f, 0.91f, 1f);
        private static readonly Color ColSakura  = new Color(1.00f, 0.72f, 0.86f, 1f);
        private static readonly Color ColMuted   = new Color(0.74f, 0.70f, 0.80f, 1f);
        private static readonly Color ColCyan    = new Color(0.45f, 0.94f, 1.00f, 1f);
        private static readonly Color ColCrimson = new Color(0.98f, 0.28f, 0.42f, 1f);
        private static readonly Color ColGreen   = new Color(0.42f, 0.96f, 0.58f, 1f);
        private static readonly Color ColVeil    = new Color(0.03f, 0.02f, 0.06f, 0.76f);

        // 1. Title Screen
        private GameObject _titleRoot;
        private Text _titleStartBtnLbl;
        private Text _titleStartSubLbl;
        private GameObject _titleSaveBadgeRoot;
        private Image _titleSaveAvatarImg;
        private Text _titleSaveSlotTitleTxt;
        private Text _titleSaveTimeTxt;
        private Text _titleSaveStatsTxt;
        private Text _titleSaveLvlBadgeTxt;

        // 3-Slot Save Archive Overlay (usable from BOTH Title Screen & In-Game!)
        private GameObject _saveArchiveRoot;
        private Transform _saveArchiveBody;
        private bool _saveArchiveFromTitle;
        private int _pendingDeleteSlot = -1;
        private int _pendingOverwriteSlot = -1;

        // 2. Open Main Town Lobby HUD
        private GameObject _townRoot;
        private Transform _townNpcLabelRoot;
        private struct NpcOverlayRef { public TownNpcActor Actor; public RectTransform PlaqueRt; public GameObject PromptGo; }
        private readonly List<NpcOverlayRef> _npcOverlays = new List<NpcOverlayRef>();
        private List<MusouSaveSystem.ShopOffer> _shopOffers;
        private Text _townHeroLvlTxt, _townPowerTxt, _townSoulsTxt, _townJadeTxt, _townStonesTxt, _townDustTxt, _townScrollsTxt, _townTicketsTxt, _townPortalSubTxt;
        private Image _townExpFill, _townAvatarImg;
        private Text _townLvlBadgeTxt;
        private GameObject _dotSignIn, _dotQuests, _dotGacha, _dotTower;
        private GameObject _glowSignIn, _glowQuests, _glowGacha;
        private GameObject _starterGiftRoot;

        // 3. Town Modal Overlay Host (pops over live town!)
        private GameObject _modalRoot;
        private Text _modalTitleTxt, _modalCurTxt;
        private Transform _modalBody;
        private TownModalKind _activeModal = TownModalKind.None;

        private int _selectedStageIdx = 0;
        private bool _selectedHell = false;
        private int _selectedTowerFloor = 1;
        private int _selectedTowerPage = 0;
        private int _selectedBossRushTier = 0;
        private string _selectedBagUid;
        private EquipItem _lastGachaDrop;
        private int _lastGachaStones;
        private Text _signInCountdownTxt;
        private Text _bountyCountdownTxt;
        private float _dailyClockTimer;

        // 4. In-Stage Combat HUD + Classic Bottom Skill Dock
        private GameObject _combatRoot;
        private Image _hpFill, _mpFill, _expFill, _musouFill, _combatAvatarImg;
        private Text _hpTxt, _mpTxt, _lvlPowerTxt, _combatLvlBadgeTxt, _combatSoulsValTxt, _combatStonesValTxt, _stageWaveTxt, _comboTxt;
        private readonly List<Image> _flaskImgs = new List<Image>();
        private Transform _flaskRow;

        private GameObject _bossBarRoot;
        private Image _bossHpFill, _bossStaggerFill;
        private Text _bossNameTxt, _bossPhaseTxt, _bossStaggerTxt;

        private GameObject _goArrowRoot;
        private Image _goArrowImg;

        // Spirit Pet Capture Realm [C] Golden Gourd Prompt Button (Combat HUD)
        private GameObject _capturePromptRoot;
        private Image _capturePromptBg;
        private Text _capturePromptTxt;
        private GameObject _capturePromptSunburst;

        // Full-Screen Lv.5 Pet Evolution Ceremony Overlay
        private GameObject _petEvoRoot;
        private Coroutine _petEvoRoutine;

        private readonly Image[] _dockCdOverlays = new Image[7];
        private readonly Text[] _dockCdTexts = new Text[7];
        private readonly Image[] _dockSkillIcons = new Image[7];
        private readonly Text[] _dockSkillLbls = new Text[7];
        private Image _dockMusouBg;
        private GameObject _dockMusouGlow;
        private Image _dockParryBg;
        private GameObject _dockParryGlow;
        private Image _dockTalismanIcon;
        private Text _dockTalismanLbl;

        // 5. Center Banner, Toast, Pause & Stage Clear Result Modal
        private GameObject _bannerRoot;
        private CanvasGroup _bannerCg;
        private RectTransform _bannerRt;
        private Text _bannerTitle, _bannerSub;
        private float _bannerTimer, _bannerTotalDur = 2.0f;

        private GameObject _toastRoot;
        private CanvasGroup _toastCg;
        private RectTransform _toastRt;
        private Text _toastTxt;
        private float _toastTimer, _toastTotalDur = 2.05f;

        private GameObject _pauseRoot;
        private GameObject _resultRoot;
        private Transform _resultBody;
        private GameObject _gachaFxRoot;
        private Coroutine _gachaAnimRoutine;
        private bool _gachaSkipRequested;

        // Anime Ultimate Cut-In & Boss Pre-Fight VN Story Dialogue Overlays
        private GameObject _cutInRoot;
        private CanvasGroup _cutInCg;
        private Coroutine _cutInAnimRoutine;
        private float _cutInTimer;
        private GameObject _vnRoot;
        private MusouDatabase.BossDialogueLine[] _vnLines;
        private int _vnIdx;
        private string _vnBossPortraitRes;
        private Image _vnHeroImg, _vnBossImg;
        private Text _vnSpeakerTxt, _vnBodyTxt;

        private Transform _floatRoot;

        public bool IsTownModalOpen => (_activeModal != TownModalKind.None && _modalRoot != null && _modalRoot.activeSelf)
                                    || (_gachaFxRoot != null && _gachaFxRoot.activeSelf)
                                    || (_petEvoRoot != null && _petEvoRoot.activeSelf)
                                    || (_saveArchiveRoot != null && _saveArchiveRoot.activeSelf);
        public bool IsModalBlockingCombat => (_pauseRoot != null && _pauseRoot.activeSelf) || (_resultRoot != null && _resultRoot.activeSelf) || (_vnRoot != null && _vnRoot.activeSelf);

        public void Initialize(MusouGameManager gm)
        {
            _gm = gm;
            RefreshDynamicFont();

            _spPlayerFrame = gm.Visuals.LoadSprite("Art/UI/hud_player_frame");
            _spBossFrame   = gm.Visuals.LoadSprite("Art/UI/hud_boss_frame");
            _spFlaskFull   = gm.Visuals.LoadSprite("Art/UI/hud_flask_full");
            _spFlaskEmpty  = gm.Visuals.LoadSprite("Art/UI/hud_flask_empty");
            _spSoulIcon    = gm.Visuals.LoadSprite("Art/UI/hud_soul_icon");
            _spTitleCrest  = gm.Visuals.LoadSprite("Art/UI/ui_title_crest");
            _spPanel9        = gm.Visuals.LoadSprite("Art/MusouUI/ui_panel_warm_lacquer") ?? gm.Visuals.LoadSprite("Art/UI/ui_panel_9slice");
            _spCardPlaque    = gm.Visuals.LoadSprite("Art/MusouUI/ui_card_plaque") ?? _spPanel9;
            _spBtnNormal     = gm.Visuals.LoadSprite("Art/UI/ui_btn_normal");
            _spBtnActive     = gm.Visuals.LoadSprite("Art/UI/ui_btn_active");
            _spSunburst      = gm.Visuals.LoadSprite("Art/MusouUI/ui_sunburst_glow");
            _spPortalCrest   = gm.Visuals.LoadSprite("Art/MusouUI/ui_portal_crest");
            _spPaperDoll     = gm.Visuals.LoadSprite("Art/MusouUI/yukine_paperdoll");
            _spTitleCover    = gm.Visuals.LoadSprite("Art/MusouUI/cover_yukine_keyart");
            _spTitleLogo     = gm.Visuals.LoadSprite("Art/MusouUI/logo_title_yukine");
            _spGachaCosmos   = gm.Visuals.LoadSprite("Art/MusouUI/bg_gacha_cosmos");
            _spGachaMeteor   = gm.Visuals.LoadSprite("Art/MusouUI/vfx_gacha_meteor");
            _spCutInUltimate = gm.Visuals.LoadSprite("Art/MusouUI/cutin_yukine_ultimate");
            _spTitleBtnHero = gm.Visuals.LoadSprite("Art/MusouUI/ui_title_btn_hero");
            _spSaveSlotCard = gm.Visuals.LoadSprite("Art/MusouUI/ui_save_slot_card");
            _spToastRibbon  = gm.Visuals.LoadSprite("Art/MusouUI/ui_toast_ribbon");
            _spBarHp       = gm.Visuals.LoadSprite("Art/MusouUI/hud_bar_hp_gloss");
            _spBarMp       = gm.Visuals.LoadSprite("Art/MusouUI/hud_bar_mp_gloss");
            _spBarExp      = gm.Visuals.LoadSprite("Art/MusouUI/hud_bar_exp_gloss");
            _spAvatarRing  = gm.Visuals.LoadSprite("Art/MusouUI/hud_avatar_ring");
            _spCircleMask  = gm.Visuals.LoadSprite("Art/MusouUI/hud_circle_mask");
            for (int r = 0; r < 9; r++) _spRaritySlots[r] = gm.Visuals.LoadSprite($"Art/MusouUI/slot_rarity_{r}") ?? _spRaritySlots[Mathf.Min(4, r)];

            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
            }

            var cgo = new GameObject("MusouHUDCanvas");
            _canvas = cgo.AddComponent<Canvas>(); _canvas.renderMode = RenderMode.ScreenSpaceOverlay; _canvas.sortingOrder = 100;
            var sc = cgo.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920f, 1080f); sc.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            var fgo = new GameObject("FloatRoot", typeof(RectTransform)); fgo.transform.SetParent(_canvas.transform, false);
            var flCg = fgo.AddComponent<CanvasGroup>(); flCg.blocksRaycasts = false; flCg.interactable = false;
            _floatRoot = fgo.transform;

            BuildCombatHUD();
            BuildTitleScreen();
            BuildOpenMainTownHUD();
            BuildTownModalShell();
            BuildPauseModal();
            BuildResultModalShell();
            _gachaFxRoot = MakeFullScreen(_canvas.transform, "GachaFxOverlay");
            _gachaFxRoot.SetActive(false);
            _petEvoRoot = MakeFullScreen(_canvas.transform, "PetEvolutionOverlay");
            _petEvoRoot.SetActive(false);
            BuildSaveArchiveOverlay();
            BuildUltimateCutInOverlay();
            BuildBossDialogueOverlay();
            BuildBannerAndToast();
        }

        private void RefreshDynamicFont()
        {
            _font = Font.CreateDynamicFontFromOSFont(MusouLoc.GetPreferredOsFonts(), 24);
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>Hot-swaps language (简体中文 / English / 日本語) immediately across every HUD root, modal & NPC plaque!</summary>
        public void ApplyLanguageChange(GameLang newLang, bool showToast = true)
        {
            MusouLoc.SetLanguage(newLang);
            RefreshDynamicFont();

            TownModalKind prevModal = _activeModal;
            bool wasPaused = _pauseRoot != null && _pauseRoot.activeSelf;

            if (_titleRoot != null) Destroy(_titleRoot);
            if (_townRoot != null) Destroy(_townRoot);
            if (_modalRoot != null) Destroy(_modalRoot);
            if (_combatRoot != null) Destroy(_combatRoot);
            if (_pauseRoot != null) Destroy(_pauseRoot);
            if (_resultRoot != null) Destroy(_resultRoot);
            if (_saveArchiveRoot != null) Destroy(_saveArchiveRoot);
            if (_vnRoot != null) Destroy(_vnRoot);
            if (_bannerRoot != null) Destroy(_bannerRoot);
            if (_toastRoot != null) Destroy(_toastRoot);
            _flaskImgs.Clear();
            _npcOverlays.Clear();
            _shopOffers = null;

            BuildCombatHUD();
            BuildTitleScreen();
            BuildOpenMainTownHUD();
            BuildTownModalShell();
            BuildPauseModal();
            BuildResultModalShell();
            BuildSaveArchiveOverlay();
            BuildBossDialogueOverlay();
            BuildBannerAndToast();

            if (_gm.Flow == MusouFlow.Title)
            {
                ShowTitleScreen();
            }
            else if (_gm.Flow == MusouFlow.MainTown)
            {
                RebuildTownNpcOverlays();
                if (prevModal != TownModalKind.None) OpenTownModal(prevModal);
                else ShowMainTownLobby();
            }
            else if (_gm.Flow == MusouFlow.InStage)
            {
                ShowStageCombatHUD();
                if (wasPaused && _pauseRoot != null) _pauseRoot.SetActive(true);
            }

            if (showToast)
            {
                string ok = newLang == GameLang.En ? "Language switched to English"
                          : (newLang == GameLang.Ja ? "言語を「日本語」に切り替えました" : "已切换语言为：简体中文");
                ShowToast(ok);
            }
        }

        // =========================================================================
        // 1. AAA COMMERCIAL ANIME ARPG TITLE COVER (FULL-BLEED KEY ART + CALLIGRAPHY LOGO + LIVE PETALS!)
        // =========================================================================
        private void BuildTitleScreen()
        {
            _titleRoot = MakeFullScreen(_canvas.transform, "TitleScreenUI");
            MakeSolid(_titleRoot.transform, "BaseBlack", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.02f, 0.07f, 1f));

            // Layer 1: Full-Bleed 16:9 Painted Key Art Cover with Gentle Cinematic Breathing Zoom!
            var coverMask = MakeFullScreen(_titleRoot.transform, "CoverMask");
            coverMask.AddComponent<RectMask2D>();
            var coverGo = MakeFullScreen(coverMask.transform, "CoverKeyArt");
            var coverImg = coverGo.AddComponent<Image>();
            coverImg.sprite = _spTitleCover;
            coverImg.raycastTarget = false;
            var arf = coverGo.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = 16f / 9f;
            coverGo.transform.localScale = Vector3.one * 1.024f;
            var coverBreath = coverGo.AddComponent<UiSpinAndPulse>();
            coverBreath.SpinSpeed = 0f; coverBreath.PulseAmp = 0.016f; coverBreath.PulseFreq = 0.42f;

            // Layer 2: Silky Atmospheric Left-Side Twilight Vignette (Zero Hard Boxes — Pure Cinema Contrast!)
            var vigGo = MakeFullScreen(_titleRoot.transform, "LeftSoftVignette");
            var vigImg = vigGo.AddComponent<Image>();
            vigImg.sprite = MakeLeftGradientSprite();
            vigImg.raycastTarget = false;

            // Layer 3: Live Drifting Sakura Petals & Warm Golden Embers Field Across Entire Cover!
            var petalField = MakeFullScreen(_titleRoot.transform, "TitlePetalField");
            var spPetal = MakeSoftPetalSprite();
            var spEmber = MakeSoftGlowDotSprite();
            var rng = new System.Random(20261227);
            for (int i = 0; i < 24; i++)
            {
                bool isEmber = i >= 15;
                var pg = new GameObject(isEmber ? "Ember_" + i : "Petal_" + i, typeof(RectTransform));
                pg.transform.SetParent(petalField.transform, false);
                var prt = pg.GetComponent<RectTransform>();
                prt.anchorMin = prt.anchorMax = Vector2.one * 0.5f;
                prt.anchoredPosition = new Vector2((float)(rng.NextDouble() * 1960.0 - 980.0), (float)(rng.NextDouble() * 1120.0 - 560.0));
                float sz = isEmber ? (float)(8.0 + rng.NextDouble() * 12.0) : (float)(16.0 + rng.NextDouble() * 22.0);
                prt.sizeDelta = isEmber ? new Vector2(sz, sz) : new Vector2(sz, sz * 1.45f);
                prt.localRotation = Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() * 360.0));
                var pi = pg.AddComponent<Image>();
                pi.sprite = isEmber ? spEmber : spPetal;
                pi.color = isEmber
                    ? new Color(1f, 0.84f, 0.46f, (float)(0.38 + rng.NextDouble() * 0.42))
                    : new Color(1f, (float)(0.70 + rng.NextDouble() * 0.22), (float)(0.84 + rng.NextDouble() * 0.14), (float)(0.42 + rng.NextDouble() * 0.44));
                pi.raycastTarget = false;
                var dp = pg.AddComponent<UiTitlePetal>();
                dp.DriftX = isEmber ? (float)(-12.0 - rng.NextDouble() * 24.0) : (float)(-32.0 - rng.NextDouble() * 48.0);
                dp.DriftY = isEmber ? (float)(18.0 + rng.NextDouble() * 28.0) : (float)(-24.0 - rng.NextDouble() * 34.0);
                dp.SwayAmp = isEmber ? 14f : (float)(16.0 + rng.NextDouble() * 20.0);
                dp.SwayFreq = (float)(1.0 + rng.NextDouble() * 1.4);
                dp.RotSpeed = isEmber ? 0f : (float)(28.0 + rng.NextDouble() * 64.0) * (i % 2 == 0 ? 1f : -1f);
                dp.Phase = (float)(rng.NextDouble() * 6.283);
            }

            // Layer 4: Left-Side Majestic Calligraphy Title Logo (Perfectly Framed in Deep Twilight Sky!)
            const float leftCenterX = 455f;

            // Subtle warm breathing golden aura behind the calligraphy logo
            if (_spSunburst != null)
            {
                var aura = new GameObject("LogoAura", typeof(RectTransform)); aura.transform.SetParent(_titleRoot.transform, false);
                var art = aura.GetComponent<RectTransform>(); art.anchorMin = art.anchorMax = new Vector2(0f, 1f);
                art.anchoredPosition = new Vector2(leftCenterX, -278f); art.sizeDelta = new Vector2(720f, 440f);
                var ai = aura.AddComponent<Image>(); ai.sprite = _spSunburst; ai.color = new Color(1f, 0.62f, 0.42f, 0.20f); ai.raycastTarget = false;
                var asp = aura.AddComponent<UiSpinAndPulse>(); asp.SpinSpeed = 6f; asp.PulseAmp = 0.06f; asp.PulseFreq = 1.6f;
            }

            if (_spTitleLogo != null)
            {
                var logoGo = new GameObject("TitleCalligraphyLogo", typeof(RectTransform)); logoGo.transform.SetParent(_titleRoot.transform, false);
                var lrt = logoGo.GetComponent<RectTransform>(); lrt.anchorMin = lrt.anchorMax = new Vector2(0f, 1f);
                lrt.anchoredPosition = new Vector2(leftCenterX, -274f); lrt.sizeDelta = new Vector2(780f, 294f);
                var li = logoGo.AddComponent<Image>(); li.sprite = _spTitleLogo; li.preserveAspect = true; li.raycastTarget = false;
                var bob = logoGo.AddComponent<UiFloatBob>(); bob.Amp = 5.5f; bob.Freq = 1.45f;
            }
            else
            {
                var mainT = MakeText(_titleRoot.transform, "MainTitle", "绯 樱 无 双 传", 72, TextAnchor.MiddleCenter, ColGold,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(leftCenterX, -260f), new Vector2(780f, 96f));
                mainT.fontStyle = FontStyle.Bold; AddCrispOutline(mainT.gameObject, 2.5f);
            }

            // Ornate Gilded Sakura Ribbon Subtitle Directly Under Logo (Replacing plain flat yellow lines!)
            var subWrap = new GameObject("SubRibbon", typeof(RectTransform)); subWrap.transform.SetParent(_titleRoot.transform, false);
            var swrt = subWrap.GetComponent<RectTransform>(); swrt.anchorMin = swrt.anchorMax = new Vector2(0f, 1f);
            swrt.anchoredPosition = new Vector2(leftCenterX, -432f); swrt.sizeDelta = new Vector2(580f, 48f);
            var srImg = subWrap.AddComponent<Image>();
            srImg.sprite = _spToastRibbon != null ? _spToastRibbon : _spBtnNormal;
            srImg.type = Image.Type.Sliced; srImg.pixelsPerUnitMultiplier = _spToastRibbon != null ? 2.5f : 2.8f;
            srImg.color = new Color(1f, 0.96f, 0.98f, 0.92f); srImg.raycastTarget = false;
            var subT = MakeText(subWrap.transform, "Sub", "星见雪音百鬼讨伐录  ·  横版闯关刷装动作 RPG", 17, TextAnchor.MiddleCenter, ColGold,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            subT.fontStyle = FontStyle.Bold; subT.raycastTarget = false; AddCrispOutline(subT.gameObject, 1.5f);

            // Layer 5: Luxury Imperial Lacquer-Gold Action Stack (Aligned Under Logo!)
            var menuStack = new GameObject("TitleActionStack", typeof(RectTransform)); menuStack.transform.SetParent(_titleRoot.transform, false);
            var msrt = menuStack.GetComponent<RectTransform>(); msrt.anchorMin = msrt.anchorMax = new Vector2(0f, 1f);
            msrt.anchoredPosition = new Vector2(leftCenterX, -636f); msrt.sizeDelta = new Vector2(496f, 286f);
            var mvl = menuStack.AddComponent<VerticalLayoutGroup>();
            mvl.spacing = 14f; mvl.childAlignment = TextAnchor.UpperCenter;
            mvl.childControlWidth = true; mvl.childControlHeight = true; mvl.childForceExpandWidth = true; mvl.childForceExpandHeight = false;

            // 1. Bespoke Hand-Painted Imperial Crimson-Gold Hero Start / Continue CTA Button!
            var heroBtnWrap = new GameObject("TitleHeroBtnWrap", typeof(RectTransform)); heroBtnWrap.transform.SetParent(menuStack.transform, false);
            var hbLe = heroBtnWrap.AddComponent<LayoutElement>(); hbLe.minHeight = 104f; hbLe.preferredHeight = 104f; hbLe.flexibleHeight = 0f;
            SpawnSunburst(heroBtnWrap.transform, Vector2.zero, 280f, new Color(1.0f, 0.72f, 0.36f, 0.34f), 10f);

            var heroBtnGo = new GameObject("TitleHeroBtn", typeof(RectTransform)); heroBtnGo.transform.SetParent(heroBtnWrap.transform, false);
            var hbrt = heroBtnGo.GetComponent<RectTransform>(); hbrt.anchorMin = Vector2.zero; hbrt.anchorMax = Vector2.one;
            hbrt.offsetMin = Vector2.zero; hbrt.offsetMax = Vector2.zero;
            var hbImg = heroBtnGo.AddComponent<Image>();
            hbImg.sprite = _spTitleBtnHero != null ? _spTitleBtnHero : _spBtnActive;
            hbImg.type = Image.Type.Sliced; hbImg.pixelsPerUnitMultiplier = _spTitleBtnHero != null ? 2.65f : 2.0f;
            var hbBtn = heroBtnGo.AddComponent<Button>(); hbBtn.targetGraphic = hbImg;
            var hcb = hbBtn.colors; hcb.highlightedColor = new Color(1.16f, 1.08f, 1.04f, 1f); hcb.pressedColor = new Color(0.88f, 0.80f, 0.84f, 1f); hbBtn.colors = hcb;
            hbBtn.onClick.AddListener(() =>
            {
                _gm.Sfx.Play("kanji", 0.58f);
                if (_gm.Save == null) _gm.ResetFreshSave();
                _gm.EnterMainTown();
            });
            var ctaPulse = heroBtnGo.AddComponent<UiSpinAndPulse>();
            ctaPulse.SpinSpeed = 0f; ctaPulse.PulseAmp = 0.016f; ctaPulse.PulseFreq = 2.6f;

            _titleStartBtnLbl = MakeText(heroBtnGo.transform, "MainLbl", "▶   继 续 冒 险", 26, TextAnchor.MiddleCenter, ColGold,
                new Vector2(0f, 0.44f), new Vector2(1f, 0.88f), Vector2.zero, Vector2.zero);
            _titleStartBtnLbl.fontStyle = FontStyle.Bold; _titleStartBtnLbl.raycastTarget = false; AddCrispOutline(_titleStartBtnLbl.gameObject, 2.0f);
            _titleStartSubLbl = MakeText(heroBtnGo.transform, "SubLbl", "载入 绯樱档案 · 壹", 13, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.82f, 0.94f),
                new Vector2(0f, 0.21f), new Vector2(1f, 0.46f), Vector2.zero, Vector2.zero);
            _titleStartSubLbl.raycastTarget = false; AddCrispOutline(_titleStartSubLbl.gameObject, 1.3f);

            // 2. Bespoke Gilded Japanese Scroll Active Save Card (Replaces flat dark rectangle — Click to Switch Slots!)
            _titleSaveBadgeRoot = new GameObject("TitleSaveScrollCard", typeof(RectTransform));
            _titleSaveBadgeRoot.transform.SetParent(menuStack.transform, false);
            var scLe = _titleSaveBadgeRoot.AddComponent<LayoutElement>(); scLe.minHeight = 96f; scLe.preferredHeight = 96f; scLe.flexibleHeight = 0f;
            var scImg = _titleSaveBadgeRoot.AddComponent<Image>();
            scImg.sprite = _spSaveSlotCard != null ? _spSaveSlotCard : _spCardPlaque;
            scImg.type = Image.Type.Sliced; scImg.pixelsPerUnitMultiplier = _spSaveSlotCard != null ? 2.65f : 2.2f;
            var scBtn = _titleSaveBadgeRoot.AddComponent<Button>(); scBtn.targetGraphic = scImg;
            var scb = scBtn.colors; scb.highlightedColor = new Color(1.12f, 1.06f, 1.08f, 1f); scBtn.colors = scb;
            scBtn.onClick.AddListener(() => { _gm.Sfx.Play("soul", 0.45f); OpenSaveArchiveOverlay(fromTitle: true); });

            // Mini Circular Yukine Avatar Medallion on Left Inside the Save Scroll Card!
            BuildCircularAvatarMedallion(_titleSaveBadgeRoot.transform, new Vector2(54f, -48f), 64f, out _titleSaveAvatarImg, out _titleSaveLvlBadgeTxt);

            _titleSaveSlotTitleTxt = MakeText(_titleSaveBadgeRoot.transform, "ST", "★  绯樱档案 · 壹", 17, TextAnchor.MiddleLeft, ColGold,
                new Vector2(0f, 0.50f), new Vector2(0.62f, 0.90f), Vector2.zero, Vector2.zero);
            _titleSaveSlotTitleTxt.fontStyle = FontStyle.Bold; _titleSaveSlotTitleTxt.raycastTarget = false;
            _titleSaveSlotTitleTxt.rectTransform.offsetMin = new Vector2(98f, 0f); AddCrispOutline(_titleSaveSlotTitleTxt.gameObject, 1.3f);

            _titleSaveTimeTxt = MakeText(_titleSaveBadgeRoot.transform, "Tm", "点击切换档位 ▸", 12, TextAnchor.MiddleRight, ColSakura,
                new Vector2(0.55f, 0.50f), new Vector2(1f, 0.90f), Vector2.zero, Vector2.zero);
            _titleSaveTimeTxt.raycastTarget = false; _titleSaveTimeTxt.rectTransform.offsetMax = new Vector2(-24f, 0f); AddCrispOutline(_titleSaveTimeTxt.gameObject, 1.1f);

            _titleSaveStatsTxt = MakeText(_titleSaveBadgeRoot.transform, "Stats", "总战力 0  ·  妖塔第 0 层", 14, TextAnchor.MiddleLeft, ColIvory,
                new Vector2(0f, 0.14f), new Vector2(1f, 0.54f), Vector2.zero, Vector2.zero);
            _titleSaveStatsTxt.fontStyle = FontStyle.Bold; _titleSaveStatsTxt.raycastTarget = false;
            _titleSaveStatsTxt.rectTransform.offsetMin = new Vector2(98f, 0f); _titleSaveStatsTxt.rectTransform.offsetMax = new Vector2(-24f, 0f);
            AddCrispOutline(_titleSaveStatsTxt.gameObject, 1.2f);

            // 3. Two Sleek Ceremonial Secondary Buttons Side-by-Side (NO accidental one-click save overwrite!)
            var subBtnRow = new GameObject("TitleSubBtns", typeof(RectTransform)); subBtnRow.transform.SetParent(menuStack.transform, false);
            var sbLe = subBtnRow.AddComponent<LayoutElement>(); sbLe.minHeight = 54f; sbLe.preferredHeight = 54f; sbLe.flexibleHeight = 0f;
            var shl = subBtnRow.AddComponent<HorizontalLayoutGroup>();
            shl.spacing = 14f; shl.childAlignment = TextAnchor.MiddleCenter;
            shl.childControlWidth = true; shl.childControlHeight = true; shl.childForceExpandWidth = true; shl.childForceExpandHeight = false;

            var archBtn = MakeButton(subBtnRow.transform, "选择 / 新建存档（3 档位）", false, () => OpenSaveArchiveOverlay(fromTitle: true), 15, 54f, 2.55f);
            archBtn.color = new Color(1.06f, 1.00f, 1.10f, 0.96f);

            var quitBtn = MakeButton(subBtnRow.transform, "退 出 游 戏", false, () => Application.Quit(), 15, 54f, 2.55f);
            quitBtn.color = new Color(0.92f, 0.90f, 0.98f, 0.90f);

            // Layer 6: Refined Bottom Corner Footers
            var tipL = MakeText(_titleRoot.transform, "TipL", "✦  按 [Enter / 空格] 或点击按钮启程   ·   [A/D] 移动  [W] 二段跳  [J/K/L] 连斩反击  [U/I/O/Q/H] 绝技", 14, TextAnchor.MiddleLeft,
                new Color(0.96f, 0.88f, 0.78f, 0.86f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(450f, 28f), new Vector2(820f, 28f));
            AddCrispOutline(tipL.gameObject, 1.3f);

            var verR = MakeText(_titleRoot.transform, "VerR", "绯樱无双传  v2.0 典藏版  ·  Unity URP 2D + Spine 实时换装", 14, TextAnchor.MiddleRight,
                new Color(0.88f, 0.84f, 0.94f, 0.80f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-340f, 28f), new Vector2(600f, 28f));
            AddCrispOutline(verR.gameObject, 1.3f);

            // Layer 7: Top-Right 3-Language Quick-Switcher (简体中文 / English / 日本語)
            var langDock = MakeSolid(_titleRoot.transform, "TitleLangBar", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-196f, -44f), new Vector2(344f, 44f), new Color(0.06f, 0.03f, 0.13f, 0.86f));
            MakeSolid(langDock.transform, "TopG", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColGold);
            var lRow = new GameObject("LRow", typeof(RectTransform)); lRow.transform.SetParent(langDock.transform, false);
            var langRt = lRow.GetComponent<RectTransform>(); langRt.anchorMin = Vector2.zero; langRt.anchorMax = Vector2.one;
            langRt.offsetMin = new Vector2(8f, 5f); langRt.offsetMax = new Vector2(-8f, -5f);
            var lhl = lRow.AddComponent<HorizontalLayoutGroup>(); lhl.spacing = 6f; lhl.childControlWidth = true; lhl.childControlHeight = true; lhl.childForceExpandWidth = true; lhl.childForceExpandHeight = true;
            BuildLangButton(lRow.transform, "简体中文", GameLang.Zh);
            BuildLangButton(lRow.transform, "English",  GameLang.En);
            BuildLangButton(lRow.transform, "日本語",   GameLang.Ja);

            _titleRoot.SetActive(false);
        }

        private void BuildLangButton(Transform parent, string nativeLabel, GameLang targetLang)
        {
            bool active = MusouLoc.CurrentLang == targetLang;
            var btnImg = MakeButton(parent, nativeLabel, active, () =>
            {
                if (MusouLoc.CurrentLang == targetLang) return;
                _gm.Sfx.Play("soul", 0.55f);
                ApplyLanguageChange(targetLang, showToast: true);
            }, 13, 34f, 3.0f);
            var t = btnImg.GetComponentInChildren<Text>();
            if (t != null) { t.text = nativeLabel; t.color = active ? ColGold : ColIvory; t.fontStyle = FontStyle.Bold; }
        }

        private static Sprite MakeLeftGradientSprite()
        {
            const int w = 256;
            var tex = new Texture2D(w, 4, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                float a = t < 0.58f ? Mathf.Pow(1f - t / 0.58f, 1.45f) * 0.56f : 0f;
                var c = new Color(0.04f, 0.02f, 0.09f, a);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, 4), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakeSoftPetalSprite()
        {
            const int sz = 48;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float nx = (x / (float)(sz - 1)) * 2f - 1f;
                float ny = (y / (float)(sz - 1)) * 2f - 1f;
                float widthAtY = Mathf.Lerp(0.75f, 0.35f, (ny + 1f) * 0.5f);
                float d = (nx * nx) / Mathf.Max(0.08f, widthAtY * widthAtY) + ny * ny;
                // Subtle cherry-blossom notch at petal tip
                if (ny > 0.55f && Mathf.Abs(nx) < 0.18f) d += (ny - 0.55f) * 1.4f;
                float a = Mathf.Clamp01((1f - d) * 3.2f);
                float shade = Mathf.Lerp(0.84f, 1.0f, (ny + 1f) * 0.5f);
                tex.SetPixel(x, y, new Color(1f, shade * 0.92f, shade * 0.96f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 48f);
        }

        private static Sprite MakeSoftGlowDotSprite()
        {
            const int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float nx = (x / (float)(sz - 1)) * 2f - 1f;
                float ny = (y / (float)(sz - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.1f);
                tex.SetPixel(x, y, new Color(1f, 0.95f, 0.80f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 32f);
        }

        public void ShowTitleScreen()
        {
            _combatRoot.SetActive(false);
            _townRoot.SetActive(false);
            _modalRoot.SetActive(false);
            _pauseRoot.SetActive(false);
            _resultRoot.SetActive(false);
            if (_bannerRoot != null) { _bannerRoot.SetActive(false); _bannerTimer = 0f; }
            _activeModal = TownModalKind.None;
            CloseSaveArchiveOverlay();

            RefreshTitleSaveSummaryCard();
            _titleRoot.SetActive(true);
        }

        private void RefreshTitleSaveSummaryCard()
        {
            if (_gm.Save != null)
            {
                var s = _gm.Save;
                var st = MusouSaveSystem.ComputeHeroStats(s);
                bool hasProg = s.totalStageClears > 0 || s.level > 1 || s.highestTowerFloor > 0;
                string slotNm = string.IsNullOrEmpty(s.slotName) ? MusouSaveSystem.GetDefaultSlotName(MusouSaveSystem.ActiveSlotIndex) : s.slotName;
                if (_titleStartBtnLbl != null)
                    _titleStartBtnLbl.text = MusouLoc.T(hasProg ? "▶   继 续 冒 险" : "▶   开 始 冒 险");
                if (_titleStartSubLbl != null)
                    _titleStartSubLbl.text = MusouLoc.Pick(
                        hasProg ? $"当前档位：{slotNm}  ·  点击即刻归城" : $"将自动保存至 {slotNm}（共 3 个独立存档位）",
                        hasProg ? $"Active Slot: {MusouLoc.T(slotNm)} · Click to Enter Town" : $"Auto-saves to {MusouLoc.T(slotNm)} (3 Independent Slots)",
                        hasProg ? $"現在の記録：{MusouLoc.T(slotNm)} · クリックで城下町へ" : $"{MusouLoc.T(slotNm)}へ自動保存（独立3スロット）");
                if (_titleSaveBadgeRoot != null)
                {
                    _titleSaveBadgeRoot.SetActive(hasProg);
                    if (hasProg)
                    {
                        if (_titleSaveAvatarImg != null) _titleSaveAvatarImg.sprite = GetHeroAvatarSprite(false, true);
                        if (_titleSaveLvlBadgeTxt != null) _titleSaveLvlBadgeTxt.text = $"Lv.{s.level}";
                        if (_titleSaveSlotTitleTxt != null) _titleSaveSlotTitleTxt.text = $"★  {MusouLoc.T(slotNm)}";
                        if (_titleSaveTimeTxt != null) _titleSaveTimeTxt.text = string.IsNullOrEmpty(s.lastSavedTime) ? MusouLoc.T("点击切换档位 ▸") : $"{s.lastSavedTime}  ▸";
                        string towerStr = s.highestTowerFloor > 0 ? MusouLoc.T($"  ·  妖塔第 {s.highestTowerFloor} 层") : "";
                        int pets = s.unlockedPets != null ? s.unlockedPets.Count : 0;
                        if (_titleSaveStatsTxt != null)
                            _titleSaveStatsTxt.text = MusouLoc.Pick(
                                $"总战力 <color=#F6D17A>{st.CombatPower}</color>{towerStr}  ·  灵宠 ×{pets}",
                                $"Power <color=#F6D17A>{st.CombatPower}</color>{towerStr}  ·  Pets ×{pets}",
                                $"総戦力 <color=#F6D17A>{st.CombatPower}</color>{towerStr}  ·  霊獣 ×{pets}");
                        if (_titleSaveStatsTxt != null) _titleSaveStatsTxt.supportRichText = true;
                    }
                }
            }
            else
            {
                if (_titleStartBtnLbl != null) _titleStartBtnLbl.text = MusouLoc.T("▶   开 始 冒 险");
                if (_titleStartSubLbl != null) _titleStartSubLbl.text = MusouLoc.Pick("开启全新冒险（共 3 个独立存档位）", "Begin a New Journey (3 Save Slots)", "新たな冒険を開始（3セーブ枠）");
                if (_titleSaveBadgeRoot != null) _titleSaveBadgeRoot.SetActive(false);
            }
        }

        // =========================================================================
        // 1B. LUXURY 3-SLOT SAVE & LOAD ARCHIVE OVERLAY ("绯樱卷轴 · 三档位存档管理")
        // =========================================================================
        private void BuildSaveArchiveOverlay()
        {
            _saveArchiveRoot = MakeFullScreen(_canvas.transform, "SaveArchiveOverlay");
            MakeSolid(_saveArchiveRoot.transform, "Veil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.06f, 0.84f));
            var win = Make9Slice(_saveArchiveRoot.transform, "ArchiveWin", Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1340f, 820f), 1.45f);
            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.84f, 0.72f, 0.86f, 0.56f), 24f);
            _saveArchiveBody = win.transform;
            _saveArchiveRoot.SetActive(false);
        }

        public void CloseSaveArchiveOverlay()
        {
            _pendingDeleteSlot = -1;
            _pendingOverwriteSlot = -1;
            if (_saveArchiveRoot != null) _saveArchiveRoot.SetActive(false);
        }

        public void OpenSaveArchiveOverlay(bool fromTitle)
        {
            _saveArchiveFromTitle = fromTitle;
            _pendingDeleteSlot = -1;
            _pendingOverwriteSlot = -1;
            RebuildSaveArchiveBody();
            _saveArchiveRoot.SetActive(true);
            _saveArchiveRoot.transform.SetAsLastSibling();
        }

        private Sprite GetAvatarSpriteForSkin(string armorSkin)
        {
            string hair = armorSkin == "gothic" ? "obsidian_gold" : (armorSkin == "sakura" || armorSkin == "paladin" ? "sakura_azure" : "silver_crimson");
            return _gm.Visuals.LoadSprite($"Art/Portraits/yukine_{hair}_head_neutral")
                ?? _gm.Visuals.LoadSprite("Art/Portraits/yukine_sakura_azure_head_neutral");
        }

        private void RebuildSaveArchiveBody()
        {
            // Keep MaskedBackdrop (child 0), clear dynamic contents!
            for (int i = _saveArchiveBody.childCount - 1; i >= 1; i--) Destroy(_saveArchiveBody.GetChild(i).gameObject);

            // Top Ceremonial Header
            var topBar = MakePlaque(_saveArchiveBody, "ArchHdr", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 2.3f, new Color(0.96f, 0.90f, 1.0f, 0.96f));
            topBar.GetComponent<RectTransform>().offsetMin = new Vector2(40f, -104f); topBar.GetComponent<RectTransform>().offsetMax = new Vector2(-40f, -34f);

            var tTitle = MakeText(topBar.transform, "T", "绯樱卷轴  ·  三档位独立存档管理", 26, TextAnchor.MiddleLeft, ColGold,
                Vector2.zero, new Vector2(0.75f, 1f), Vector2.zero, Vector2.zero);
            tTitle.fontStyle = FontStyle.Bold; tTitle.rectTransform.offsetMin = new Vector2(30f, 0f); AddCrispOutline(tTitle.gameObject, 1.6f);

            var closeBtn = MakeButton(topBar.transform, "✕  关 闭", false, () =>
            {
                CloseSaveArchiveOverlay();
                if (_saveArchiveFromTitle) RefreshTitleSaveSummaryCard();
            }, 16, 44f, 2.55f);
            var cbrt = closeBtn.GetComponent<RectTransform>(); cbrt.anchorMin = cbrt.anchorMax = new Vector2(1f, 0.5f);
            cbrt.anchoredPosition = new Vector2(-88f, 0f); cbrt.sizeDelta = new Vector2(142f, 44f);

            string tipStr = _saveArchiveFromTitle
                ? "★  3 个卷轴档位完全独立！可在空白档位新建开荒，绝不覆盖旧进度；删除档位需二次确认防误触！"
                : $"★  当前游玩【{MusouSaveSystem.GetDefaultSlotName(MusouSaveSystem.ActiveSlotIndex)}】· 可随时手动保存、备份至其他空白档位，或无缝切换存档！";
            var subTip = MakeText(_saveArchiveBody, "Tip", tipStr, 16, TextAnchor.MiddleCenter, ColSakura,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            subTip.fontStyle = FontStyle.Bold; subTip.rectTransform.offsetMin = new Vector2(44f, -142f); subTip.rectTransform.offsetMax = new Vector2(-44f, -110f);
            AddCrispOutline(subTip.gameObject, 1.2f);

            // 3 Luxury Horizontal Save Scroll Cards Stack!
            var listGo = new GameObject("SlotList", typeof(RectTransform)); listGo.transform.SetParent(_saveArchiveBody, false);
            var lrt = listGo.GetComponent<RectTransform>(); lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(46f, 44f); lrt.offsetMax = new Vector2(-46f, -152f);
            var vl = listGo.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 16f; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = true;

            var summaries = MusouSaveSystem.GetAllSlotSummaries();
            for (int i = 0; i < summaries.Length; i++)
            {
                var sum = summaries[i];
                int slot = sum.slotIndex;
                bool isActive = sum.exists && (slot == MusouSaveSystem.ActiveSlotIndex);

                var card = new GameObject($"SaveSlotCard_{slot}", typeof(RectTransform)); card.transform.SetParent(listGo.transform, false);
                var cImg = card.AddComponent<Image>();
                cImg.sprite = _spSaveSlotCard != null ? _spSaveSlotCard : _spCardPlaque;
                cImg.type = Image.Type.Sliced; cImg.pixelsPerUnitMultiplier = _spSaveSlotCard != null ? 2.15f : 2.0f;
                cImg.color = isActive ? new Color(1.12f, 1.04f, 1.08f, 1f) : (sum.exists ? Color.white : new Color(0.76f, 0.72f, 0.84f, 0.90f));

                if (sum.exists)
                {
                    // Left: Circular Yukine Avatar Medallion matching that save slot's armor!
                    BuildCircularAvatarMedallion(card.transform, new Vector2(88f, -96f), 112f, out Image avImg, out Text lvTxt);
                    if (avImg != null) avImg.sprite = GetAvatarSpriteForSkin(sum.armorSkinKey);
                    if (lvTxt != null) lvTxt.text = $"Lv.{sum.level}";

                    // Middle: Rich Telemetry (Slot Name + Active Tag + Timestamp + Power + Stage + Tower + Pets!)
                    string activeBadge = isActive ? "   <color=#6BF594>★ 当前正在游玩 ★</color>" : "";
                    var titleT = MakeText(card.transform, "Nm", $"{sum.slotName}{activeBadge}", 23, TextAnchor.MiddleLeft, ColGold,
                        new Vector2(0f, 0.58f), new Vector2(0.68f, 0.90f), Vector2.zero, Vector2.zero);
                    titleT.supportRichText = true; titleT.fontStyle = FontStyle.Bold; titleT.rectTransform.offsetMin = new Vector2(164f, 0f);
                    AddCrispOutline(titleT.gameObject, 1.5f);

                    string stgTitle = MusouDatabase.Stages[Mathf.Clamp(sum.highestUnlockedStage, 0, MusouDatabase.Stages.Length - 1)].title;
                    string towerTxt = sum.highestTowerFloor > 0 ? $"无尽妖塔 第 {sum.highestTowerFloor} 层" : "妖塔尚未挑战";
                    var statT = MakeText(card.transform, "St",
                        $"<color=#F6D17A>总战力 {sum.combatPower}</color>   |   进度：{stgTitle}   |   <color=#61C7FF>{towerTxt}</color>\n" +
                        $"收服灵宠：{sum.petCount} / 3   |   持有樱魂：{sum.souls}   |   <color=#C4BCD4>上次保存：{sum.lastSavedTime}</color>",
                        15, TextAnchor.MiddleLeft, ColIvory, new Vector2(0f, 0.14f), new Vector2(0.66f, 0.62f), Vector2.zero, Vector2.zero);
                    statT.supportRichText = true; statT.lineSpacing = 1.38f; statT.rectTransform.offsetMin = new Vector2(164f, 0f);
                    AddCrispOutline(statT.gameObject, 1.2f);

                    // Right: Clean Action Button Stack (Load / Save-Backup / 2-Step Safe Delete!)
                    var bCol = new GameObject("Btns", typeof(RectTransform)); bCol.transform.SetParent(card.transform, false);
                    var brt = bCol.GetComponent<RectTransform>(); brt.anchorMin = new Vector2(0.68f, 0.14f); brt.anchorMax = new Vector2(1f, 0.86f);
                    brt.offsetMin = Vector2.zero; brt.offsetMax = new Vector2(-34f, 0f);
                    var bvl = bCol.AddComponent<VerticalLayoutGroup>(); bvl.spacing = 10f; bvl.childAlignment = TextAnchor.MiddleCenter;
                    bvl.childControlWidth = true; bvl.childControlHeight = true; bvl.childForceExpandWidth = true; bvl.childForceExpandHeight = false;

                    if (_saveArchiveFromTitle)
                    {
                        MakeButton(bCol.transform, isActive ? "▶ 继续此存档" : "▶ 读取此存档", true, () =>
                        {
                            CloseSaveArchiveOverlay();
                            _gm.LoadSaveSlotAndEnterTown(slot);
                        }, 18, 52f, 2.35f);

                        bool confirmingDel = (_pendingDeleteSlot == slot);
                        var delImg = MakeButton(bCol.transform, confirmingDel ? "⚠ 再次点击确认永久清空！" : "清空此档位", confirmingDel, () =>
                        {
                            if (_pendingDeleteSlot != slot) { _pendingDeleteSlot = slot; RebuildSaveArchiveBody(); return; }
                            if (MusouSaveSystem.DeleteSlot(slot, out string msg))
                            {
                                _gm.RefreshActiveSaveFromDiskIfDeleted(slot);
                                ShowToast(msg);
                                _pendingDeleteSlot = -1;
                                RefreshTitleSaveSummaryCard();
                                RebuildSaveArchiveBody();
                            }
                        }, 15, 42f, 2.65f);
                        if (confirmingDel) delImg.color = new Color(1.25f, 0.62f, 0.65f, 1f);
                    }
                    else
                    {
                        // In-Game Mode: Save/Overwrite Backup + Switch Slot + 2-Step Delete!
                        bool confirmingOv = (_pendingOverwriteSlot == slot);
                        string saveLbl = isActive ? "★ 立即保存到此档位" : (confirmingOv ? "⚠ 确认备份覆盖此档？" : "备份当前进度到此档");
                        MakeButton(bCol.transform, saveLbl, isActive || confirmingOv, () =>
                        {
                            if (!isActive && _pendingOverwriteSlot != slot) { _pendingOverwriteSlot = slot; _pendingDeleteSlot = -1; RebuildSaveArchiveBody(); return; }
                            if (MusouSaveSystem.SaveCopyToSlot(_gm.Save, slot, out string msg))
                            {
                                _gm.Sfx.Play("chest", 0.78f);
                                ShowToast(msg);
                                _pendingOverwriteSlot = -1;
                                RebuildSaveArchiveBody();
                            }
                        }, 16, 46f, 2.45f);

                        var row2 = new GameObject("R2", typeof(RectTransform)); row2.transform.SetParent(bCol.transform, false);
                        var r2Le = row2.AddComponent<LayoutElement>(); r2Le.minHeight = 44f; r2Le.preferredHeight = 44f; r2Le.flexibleHeight = 0f;
                        var rhl = row2.AddComponent<HorizontalLayoutGroup>(); rhl.spacing = 8f; rhl.childAlignment = TextAnchor.MiddleCenter;
                        rhl.childControlWidth = true; rhl.childControlHeight = true; rhl.childForceExpandWidth = true; rhl.childForceExpandHeight = false;

                        if (!isActive)
                        {
                            MakeButton(row2.transform, "切换读取", false, () =>
                            {
                                CloseSaveArchiveOverlay();
                                CloseTownModal();
                                _gm.LoadSaveSlotAndEnterTown(slot);
                            }, 15, 42f, 2.65f);
                        }
                        bool confirmingDel = (_pendingDeleteSlot == slot);
                        var delB = MakeButton(row2.transform, isActive ? "当前游玩中" : (confirmingDel ? "⚠ 确认删除" : "清空档位"), confirmingDel, () =>
                        {
                            if (isActive) return;
                            if (_pendingDeleteSlot != slot) { _pendingDeleteSlot = slot; _pendingOverwriteSlot = -1; RebuildSaveArchiveBody(); return; }
                            if (MusouSaveSystem.DeleteSlot(slot, out string msg))
                            {
                                ShowToast(msg);
                                _pendingDeleteSlot = -1;
                                RebuildSaveArchiveBody();
                            }
                        }, 14, 42f, 2.70f);
                        delB.GetComponent<Button>().interactable = !isActive;
                    }
                }
                else
                {
                    // EMPTY SAVE SLOT — Clean Inviting Scroll Ready for New Playthrough OR Backup!
                    var seal = MakeSolid(card.transform, "EmptyCrest", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(88f, 0f), new Vector2(88f, 88f), new Color(0.10f, 0.06f, 0.20f, 0.88f));
                    MakeSolid(seal.transform, "TL", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColGold);
                    MakeSolid(seal.transform, "BL", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), ColGold);
                    var st = MakeText(seal.transform, "S", $"档位\n{slot}", 18, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    st.fontStyle = FontStyle.Bold;

                    var eTitle = MakeText(card.transform, "ET", $"{sum.slotName}   ·   【空白卷轴】", 22, TextAnchor.MiddleLeft, ColIvory,
                        new Vector2(0f, 0.52f), new Vector2(0.65f, 0.88f), Vector2.zero, Vector2.zero);
                    eTitle.fontStyle = FontStyle.Bold; eTitle.rectTransform.offsetMin = new Vector2(160f, 0f); AddCrispOutline(eTitle.gameObject, 1.4f);

                    var eDesc = MakeText(card.transform, "ED", _saveArchiveFromTitle
                        ? "此卷轴空置！点击右侧即可开启 Lv.1 全新冒险，绝不会覆盖已有老存档！"
                        : "此卷轴空置！可将当前进度一键备份至此，或在此新开 Lv.1 冒险！",
                        15, TextAnchor.MiddleLeft, ColMuted, new Vector2(0f, 0.16f), new Vector2(0.65f, 0.54f), Vector2.zero, Vector2.zero);
                    eDesc.rectTransform.offsetMin = new Vector2(160f, 0f);

                    var bCol = new GameObject("EBtns", typeof(RectTransform)); bCol.transform.SetParent(card.transform, false);
                    var brt = bCol.GetComponent<RectTransform>(); brt.anchorMin = new Vector2(0.68f, 0.16f); brt.anchorMax = new Vector2(1f, 0.84f);
                    brt.offsetMin = Vector2.zero; brt.offsetMax = new Vector2(-34f, 0f);
                    var bvl = bCol.AddComponent<VerticalLayoutGroup>(); bvl.spacing = 10f; bvl.childAlignment = TextAnchor.MiddleCenter;
                    bvl.childControlWidth = true; bvl.childControlHeight = true; bvl.childForceExpandWidth = true; bvl.childForceExpandHeight = false;

                    if (!_saveArchiveFromTitle)
                    {
                        MakeButton(bCol.transform, "★ 备份当前进度到此档位", true, () =>
                        {
                            if (MusouSaveSystem.SaveCopyToSlot(_gm.Save, slot, out string msg))
                            {
                                _gm.Sfx.Play("chest", 0.78f);
                                ShowToast(msg);
                                RebuildSaveArchiveBody();
                            }
                        }, 16, 48f, 2.45f);
                    }
                    MakeButton(bCol.transform, "＋ 在此档位新建开荒 (Lv.1)", _saveArchiveFromTitle, () =>
                    {
                        CloseSaveArchiveOverlay();
                        CloseTownModal();
                        _gm.CreateNewSaveInSlotAndEnterTown(slot);
                    }, 16, 48f, 2.45f);
                }
            }
        }

        // =========================================================================
        // 2. CLASSIC 《造梦西游》 OPEN MAIN TOWN LOBBY! (YUKINE PLAYABLE IN CENTER!)
        // =========================================================================
        private void BuildOpenMainTownHUD()
        {
            _townRoot = MakeFullScreen(_canvas.transform, "MainTownHUD");

            // World-Space Floating Interactive NPC Nameplates & [F] Prompt Layer (under HUD bars!)
            var npcLayer = MakeFullScreen(_townRoot.transform, "TownNpcLabelLayer");
            _townNpcLabelRoot = npcLayer.transform;

            // --- TOP-LEFT: Commercial Circular Yukine Avatar + Name/Power + Glossy EXP + Currency Strip ---
            var townInfoBar = MakeSolid(_townRoot.transform, "TownHeroBar", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(292f, -72f), new Vector2(404f, 94f), new Color(0.07f, 0.03f, 0.14f, 0.84f));
            MakeSolid(townInfoBar.transform, "TopTrim", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), new Color(0.92f, 0.74f, 0.38f, 0.85f));
            MakeSolid(townInfoBar.transform, "BotTrim", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), new Color(0.92f, 0.74f, 0.38f, 0.65f));

            _townHeroLvlTxt = MakeText(townInfoBar.transform, "HeroLvl", "星见·雪音", 20, TextAnchor.MiddleLeft, ColIvory,
                new Vector2(0f, 0.56f), new Vector2(0.62f, 0.96f), Vector2.zero, Vector2.zero);
            _townHeroLvlTxt.fontStyle = FontStyle.Bold; _townHeroLvlTxt.rectTransform.offsetMin = new Vector2(62f, 0f); AddCrispOutline(_townHeroLvlTxt.gameObject, 1.5f);

            _townPowerTxt = MakeText(townInfoBar.transform, "HeroPwr", "★ 战力 620", 17, TextAnchor.MiddleRight, ColGold,
                new Vector2(0.45f, 0.56f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
            _townPowerTxt.fontStyle = FontStyle.Bold; _townPowerTxt.rectTransform.offsetMax = new Vector2(-18f, 0f); AddCrispOutline(_townPowerTxt.gameObject, 1.4f);

            var tExpRim = MakeSolid(townInfoBar.transform, "ExpRim", new Vector2(0f, 0.16f), new Vector2(1f, 0.40f), Vector2.zero, Vector2.zero, new Color(0.86f, 0.68f, 0.34f, 0.85f));
            tExpRim.GetComponent<RectTransform>().offsetMin = new Vector2(62f, 0f); tExpRim.GetComponent<RectTransform>().offsetMax = new Vector2(-18f, 0f);
            var tExpBg = MakeSolid(tExpRim.transform, "ExpBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.03f, 0.10f, 0.96f));
            tExpBg.GetComponent<RectTransform>().offsetMin = new Vector2(2f, 2f); tExpBg.GetComponent<RectTransform>().offsetMax = new Vector2(-2f, -2f);
            _townExpFill = MakeGlossFillBar(tExpBg.transform, "ExpFill", _spBarExp, new Color(1f, 0.92f, 0.65f, 1f));
            var tExpLbl = MakeText(tExpBg.transform, "ExpLbl", "EXP", 10, TextAnchor.MiddleLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            tExpLbl.fontStyle = FontStyle.Bold; tExpLbl.rectTransform.offsetMin = new Vector2(6f, 0f); AddCrispOutline(tExpLbl.gameObject, 1.1f);

            BuildCircularAvatarMedallion(_townRoot.transform, new Vector2(84f, -76f), 118f, out _townAvatarImg, out _townLvlBadgeTxt);

            // 2-Row Commercial 6-Currency Tray neatly under Hero Card with bespoke hand-painted icons!
            var curBar = Make9Slice(_townRoot.transform, "CurrencyBar", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(302f, -196f), new Vector2(544f, 92f), 2.35f);
            var curRow = new GameObject("CurRow", typeof(RectTransform)); curRow.transform.SetParent(curBar.transform, false);
            var crrt = curRow.GetComponent<RectTransform>(); crrt.anchorMin = Vector2.zero; crrt.anchorMax = Vector2.one;
            crrt.offsetMin = new Vector2(20f, 10f); crrt.offsetMax = new Vector2(-18f, -10f);
            var cgl = curRow.AddComponent<GridLayoutGroup>(); cgl.cellSize = new Vector2(164f, 34f); cgl.spacing = new Vector2(6f, 4f);
            cgl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; cgl.constraintCount = 3;

            _townSoulsTxt   = MakeCurrencyCell(curRow.transform, "Art/UI/hud_soul_icon",          "樱魂 80",  ColGold);
            _townJadeTxt    = MakeCurrencyCell(curRow.transform, "Art/MusouUI/icon_cur_jade",     "灵玉 160", new Color(1.00f, 0.48f, 0.66f, 1f));
            _townTicketsTxt = MakeCurrencyCell(curRow.transform, "Art/MusouUI/icon_cur_ticket",   "祈愿符 1", ColSakura);
            _townStonesTxt  = MakeCurrencyCell(curRow.transform, "Art/MusouUI/icon_cur_stone",    "强化石 5", ColCyan);
            _townDustTxt    = MakeCurrencyCell(curRow.transform, "Art/MusouUI/icon_cur_dust",     "玄砂 8",   new Color(0.82f, 0.58f, 1.00f, 1f));
            _townScrollsTxt = MakeCurrencyCell(curRow.transform, "Art/MusouUI/icon_cur_scroll",   "残卷 2",   ColGreen);

            // --- LEFT-SIDE SPARKLING "新手豪礼" FREE GIFT CHEST (Commercial Lobby Vibe!) ---
            _starterGiftRoot = new GameObject("StarterGiftBadge", typeof(RectTransform)); _starterGiftRoot.transform.SetParent(_townRoot.transform, false);
            var sgrt = _starterGiftRoot.GetComponent<RectTransform>(); sgrt.anchorMin = sgrt.anchorMax = new Vector2(0f, 1f);
            sgrt.anchoredPosition = new Vector2(96f, -334f); sgrt.sizeDelta = new Vector2(126f, 134f);

            var sgGlow = SpawnSunburst(_starterGiftRoot.transform, new Vector2(0f, 10f), 178f, new Color(1f, 0.78f, 0.28f, 0.92f), 28f);
            var sgBtnGo = new GameObject("ChestBtn", typeof(RectTransform)); sgBtnGo.transform.SetParent(_starterGiftRoot.transform, false);
            var sbrt = sgBtnGo.GetComponent<RectTransform>(); sbrt.anchorMin = sbrt.anchorMax = new Vector2(0.5f, 0.58f); sbrt.sizeDelta = new Vector2(96f, 96f);
            var sbi = sgBtnGo.AddComponent<Image>(); sbi.sprite = _gm.Visuals.LoadSprite("Art/MusouUI/icon_act_signin"); sbi.preserveAspect = true;
            var sbp = sgBtnGo.AddComponent<UiSpinAndPulse>(); sbp.SpinSpeed = 0f; sbp.PulseAmp = 0.07f; sbp.PulseFreq = 4.2f;
            var sbb = sgBtnGo.AddComponent<Button>(); sbb.targetGraphic = sbi;
            sbb.onClick.AddListener(() =>
            {
                if (MusouSaveSystem.TryClaimStarterGift(_gm.Save, out string msg))
                {
                    _gm.Sfx.Play("victory", 0.85f);
                    _gm.Hero.RefreshMaxStatsKeepRatio(true);
                    ShowToast(msg);
                    RefreshMainTownHUD();
                }
            });
            var sgRibbon = MakeSolid(_starterGiftRoot.transform, "Ribbon", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(122f, 26f), new Color(0.78f, 0.10f, 0.20f, 0.94f));
            var sgTxt = MakeText(sgRibbon.transform, "L", "免费新手豪礼", 14, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            sgTxt.fontStyle = FontStyle.Bold; AddCrispOutline(sgTxt.gameObject, 1.2f);
            var sgTag = MakeSolid(_starterGiftRoot.transform, "FreeTag", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -14f), new Vector2(54f, 22f), new Color(1f, 0.14f, 0.22f, 1f));
            var sgTagT = MakeText(sgTag.transform, "T", "限领!", 12, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            sgTagT.fontStyle = FontStyle.Bold;

            // --- TOP-RIGHT: Classic 《造梦西游》 6-Icon Glossy Activity & Event Dock (with Sunbursts & Red Dots!) ---
            var actBar = new GameObject("TopActivityBar", typeof(RectTransform)); actBar.transform.SetParent(_townRoot.transform, false);
            var art = actBar.GetComponent<RectTransform>(); art.anchorMin = art.anchorMax = new Vector2(1f, 1f);
            art.anchoredPosition = new Vector2(-384f, -74f); art.sizeDelta = new Vector2(708f, 114f);
            var ahl = actBar.AddComponent<HorizontalLayoutGroup>(); ahl.spacing = 12f; ahl.childControlWidth = true; ahl.childControlHeight = true; ahl.childForceExpandWidth = true;

            _dotSignIn = MakeTownIconTile(actBar.transform, "七日签到", "Art/MusouUI/icon_act_signin", true,  () => OpenTownModal(TownModalKind.SignIn), out _glowSignIn);
            _dotQuests = MakeTownIconTile(actBar.transform, "每日悬赏", "Art/MusouUI/icon_act_bounty", true,  () => OpenTownModal(TownModalKind.Quests), out _glowQuests);
            _dotGacha  = MakeTownIconTile(actBar.transform, "妖玉祈愿", "Art/MusouUI/icon_act_gacha",  true,  () => OpenTownModal(TownModalKind.WishGacha), out _glowGacha);
            _dotTower  = MakeTownIconTile(actBar.transform, "无尽妖塔", "Art/MusouUI/icon_act_tower",  false, () => OpenTownModal(TownModalKind.DemonTower), out _);
                         MakeTownIconTile(actBar.transform, "妖鬼图鉴", "Art/MusouUI/icon_act_codex",  false, () => OpenTownModal(TownModalKind.Bestiary), out _);
                         MakeTownIconTile(actBar.transform, "系统设置", "Art/UI/charm_mirror",         false, () => OpenTownModal(TownModalKind.Settings), out _);

            // --- TOP-CENTER Celebratory Crimson-Gold Festival Announcement Strip ---
            var townTag = MakeSolid(_townRoot.transform, "TownTag", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-58f, -34f), new Vector2(610f, 34f), new Color(0.18f, 0.04f, 0.12f, 0.82f));
            var tagCg = townTag.AddComponent<CanvasGroup>(); tagCg.blocksRaycasts = false; tagCg.interactable = false;
            var tt = MakeText(townTag.transform, "TT", "★ 绯樱祭典城下町 · [A/D] 逛街 · 点击或靠近 NPC 按 [F] 购物/强化/出征 ★", 14, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            tt.fontStyle = FontStyle.Bold; tt.raycastTarget = false; AddCrispOutline(tt.gameObject, 1.1f);

            // --- BOTTOM-LEFT: Classic 《造梦西游》 Glossy 6-Icon Main Function Dock (w/ Mystery Shop!) ---
            var funcBg = Make9Slice(_townRoot.transform, "BottomFuncDock", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(452f, 78f), new Vector2(852f, 122f), 2.15f);
            var fRow = new GameObject("FRow", typeof(RectTransform)); fRow.transform.SetParent(funcBg.transform, false);
            var frrt = fRow.GetComponent<RectTransform>(); frrt.anchorMin = Vector2.zero; frrt.anchorMax = Vector2.one;
            frrt.offsetMin = new Vector2(28f, 12f); frrt.offsetMax = new Vector2(-28f, -12f);
            var fhl = fRow.AddComponent<HorizontalLayoutGroup>(); fhl.spacing = 10f; fhl.childControlWidth = true; fhl.childControlHeight = true; fhl.childForceExpandWidth = true;

            MakeTownIconTile(fRow.transform, "行囊炼器", "Art/MusouUI/icon_act_bag",    false, () => OpenTownModal(TownModalKind.BagForge), out _);
            MakeTownIconTile(fRow.transform, "神秘商店", "Art/MusouUI/icon_act_shop",   false, () => OpenTownModal(TownModalKind.Shop), out _);
            MakeTownIconTile(fRow.transform, "灵宠助战", "Art/MusouUI/pet_fox",         false, () => OpenTownModal(TownModalKind.Pets), out _);
            MakeTownIconTile(fRow.transform, "转职技能", "Art/MusouUI/icon_act_skills", false, () => OpenTownModal(TownModalKind.Skills), out _);
            MakeTownIconTile(fRow.transform, "法宝阁",   "Art/UI/charm_thunder",        false, () => OpenTownModal(TownModalKind.TalismanHall), out _);
            MakeTownIconTile(fRow.transform, "成就里程", "Art/UI/charm_heart",          false, () => OpenTownModal(TownModalKind.Quests), out _);

            // --- BOTTOM-RIGHT: GIANT BLAZING PORTAL BUTTON "出征 · 闯关地图 ▶" ---
            var portalGo = new GameObject("PortalExpedition", typeof(RectTransform)); portalGo.transform.SetParent(_townRoot.transform, false);
            var prt = portalGo.GetComponent<RectTransform>(); prt.anchorMin = prt.anchorMax = new Vector2(1f, 0f);
            prt.anchoredPosition = new Vector2(-216f, 80f); prt.sizeDelta = new Vector2(364f, 114f);
            var pImg = portalGo.AddComponent<Image>(); pImg.sprite = _spBtnActive; pImg.type = Image.Type.Sliced; pImg.pixelsPerUnitMultiplier = 2.1f;
            var pBtn = portalGo.AddComponent<Button>(); pBtn.targetGraphic = pImg;
            var pcb = pBtn.colors; pcb.highlightedColor = new Color(1.22f, 1.10f, 1.05f, 1f); pBtn.colors = pcb;
            pBtn.onClick.AddListener(() => { _gm.Sfx.Play("kanji", 0.55f); OpenTownModal(TownModalKind.WorldMap); });

            var pIco = new GameObject("PIco", typeof(RectTransform)); pIco.transform.SetParent(portalGo.transform, false);
            var pirt = pIco.GetComponent<RectTransform>(); pirt.anchorMin = pirt.anchorMax = new Vector2(0f, 0.5f); pirt.anchoredPosition = new Vector2(62f, 0f); pirt.sizeDelta = new Vector2(88f, 88f);
            var pi = pIco.AddComponent<Image>(); pi.sprite = _spPortalCrest != null ? _spPortalCrest : _gm.Visuals.LoadSprite("Art/UI/charm_thunder"); pi.preserveAspect = true;
            var pSpin = pIco.AddComponent<UiSpinAndPulse>(); pSpin.SpinSpeed = -26f; pSpin.PulseAmp = 0.05f; pSpin.PulseFreq = 3.5f;

            var pTitle = MakeText(portalGo.transform, "PT", "出征 · 闯关地图 ▶", 25, TextAnchor.MiddleLeft, ColGold,
                new Vector2(0f, 0.48f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            pTitle.fontStyle = FontStyle.Bold; pTitle.rectTransform.offsetMin = new Vector2(110f, 0f); pTitle.rectTransform.offsetMax = new Vector2(-18f, -12f);
            AddCrispOutline(pTitle.gameObject, 1.6f);

            _townPortalSubTxt = MakeText(portalGo.transform, "PS", "挑战百鬼关卡 · 爆神装", 14, TextAnchor.MiddleLeft, ColIvory,
                new Vector2(0f, 0f), new Vector2(1f, 0.50f), Vector2.zero, Vector2.zero);
            _townPortalSubTxt.rectTransform.offsetMin = new Vector2(110f, 14f); _townPortalSubTxt.rectTransform.offsetMax = new Vector2(-18f, 0f);

            // --- MAIN TOWN LIVE TRAINING DUMMY DPS TELEMETRY WIDGET (Centered strictly in open gap between Hero & Activity Bar!) ---
            _townDummyDpsRoot = MakeSolid(_townRoot.transform, "TownDummyDpsBox", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-88f, -108f), new Vector2(548f, 72f), new Color(0.08f, 0.03f, 0.14f, 0.90f));
            MakeSolid(_townDummyDpsRoot.transform, "TopG", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 3f), ColGold);
            MakeSolid(_townDummyDpsRoot.transform, "BotG", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), ColCyan);
            _townDummyDpsTxt = MakeText(_townDummyDpsRoot.transform, "T", "", 15, TextAnchor.MiddleCenter, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _townDummyDpsTxt.supportRichText = true; _townDummyDpsTxt.fontStyle = FontStyle.Bold; _townDummyDpsTxt.lineSpacing = 1.24f;
            AddCrispOutline(_townDummyDpsTxt.gameObject, 1.3f);
            _townDummyDpsRoot.SetActive(false);

            _townRoot.SetActive(false);
        }

        private Text MakeCurrencyCell(Transform parent, string iconRes, string initText, Color col)
        {
            var cell = new GameObject("Cur_" + initText, typeof(RectTransform)); cell.transform.SetParent(parent, false);
            var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(cell.transform, false);
            var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f); irt.anchoredPosition = new Vector2(20f, 0f); irt.sizeDelta = new Vector2(30f, 30f);
            var ii = ico.AddComponent<Image>(); ii.sprite = _gm.Visuals.LoadSprite(iconRes); ii.preserveAspect = true;
            var t = MakeText(cell.transform, "T", initText, 16, TextAnchor.MiddleLeft, col, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            t.fontStyle = FontStyle.Bold; t.rectTransform.offsetMin = new Vector2(38f, 0f); t.rectTransform.offsetMax = new Vector2(-2f, 0f);
            return t;
        }

        private GameObject MakeTownIconTile(Transform parent, string label, string iconRes, bool withRedDot, Action onClick, out GameObject glowObj)
        {
            var go = new GameObject("Tile_" + label, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>(); img.sprite = _spPanel9; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 2.95f;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
            var cb = btn.colors; cb.highlightedColor = new Color(1.24f, 1.14f, 1.06f, 1f); cb.pressedColor = new Color(0.88f, 0.82f, 0.90f, 1f); btn.colors = cb;
            btn.onClick.AddListener(() => { _gm.Sfx.Play("soul", 0.4f); onClick?.Invoke(); });

            glowObj = null;
            if (withRedDot)
            {
                glowObj = SpawnSunburst(go.transform, new Vector2(0f, 10f), 110f, new Color(1f, 0.82f, 0.35f, 0.72f), 22f);
            }

            var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(go.transform, false);
            var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.62f); irt.sizeDelta = new Vector2(64f, 64f);
            var ii = ico.AddComponent<Image>(); ii.sprite = _gm.Visuals.LoadSprite(iconRes); ii.preserveAspect = true;

            var lbl = MakeText(go.transform, "L", label, 15, TextAnchor.LowerCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            lbl.fontStyle = FontStyle.Bold; lbl.rectTransform.offsetMin = new Vector2(4f, 7f); lbl.rectTransform.offsetMax = new Vector2(-4f, 0f);
            AddCrispOutline(lbl.gameObject, 1.3f);

            if (!withRedDot) return null;
            var dot = MakeSolid(go.transform, "RedDot", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(20f, 20f), new Color(1.0f, 0.14f, 0.22f, 1f));
            var dotTxt = MakeText(dot.transform, "Ex", "!", 13, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dotTxt.fontStyle = FontStyle.Bold;
            return dot;
        }

        private GameObject SpawnSunburst(Transform parent, Vector2 offset, float size, Color col, float spinDeg = 22f)
        {
            if (_spSunburst == null) return null;
            var g = new GameObject("SunburstGlow", typeof(RectTransform)); g.transform.SetParent(parent, false);
            var rt = g.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = Vector2.one * 0.5f;
            rt.anchoredPosition = offset; rt.sizeDelta = new Vector2(size, size);
            var im = g.AddComponent<Image>(); im.sprite = _spSunburst; im.color = col; im.raycastTarget = false;
            var sp = g.AddComponent<UiSpinAndPulse>(); sp.SpinSpeed = spinDeg; sp.PulseAmp = 0.05f; sp.PulseFreq = 2.6f;
            return g;
        }

        private void AddMaskedBackdrop(Transform parent, string resPath, Color tint, float pad = 26f, float aspect = 16f / 9f, float xOffset = 0f)
        {
            var mask = new GameObject("ArtBackdropMask", typeof(RectTransform)); mask.transform.SetParent(parent, false);
            var mrt = mask.GetComponent<RectTransform>(); mrt.anchorMin = Vector2.zero; mrt.anchorMax = Vector2.one;
            mrt.offsetMin = new Vector2(pad, pad); mrt.offsetMax = new Vector2(-pad, -pad);
            mask.AddComponent<RectMask2D>();

            var art = new GameObject("ArtBackdrop", typeof(RectTransform)); art.transform.SetParent(mask.transform, false);
            var artRt = art.GetComponent<RectTransform>(); artRt.anchorMin = Vector2.zero; artRt.anchorMax = Vector2.one;
            artRt.offsetMin = Vector2.zero; artRt.offsetMax = Vector2.zero;
            var img = art.AddComponent<Image>(); img.sprite = _gm.Visuals.LoadSprite(resPath); img.color = tint; img.raycastTarget = false;
            var arf = art.AddComponent<AspectRatioFitter>(); arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; arf.aspectRatio = aspect;
            if (Mathf.Abs(xOffset) > 0.1f) artRt.anchoredPosition = new Vector2(xOffset, 0f);
        }

        public void ShowMainTownLobby()
        {
            _titleRoot.SetActive(false);
            _combatRoot.SetActive(false);
            _pauseRoot.SetActive(false);
            _resultRoot.SetActive(false);
            if (_bannerRoot != null) { _bannerRoot.SetActive(false); _bannerTimer = 0f; }
            if (_toastRoot != null) { _toastRoot.SetActive(false); _toastTimer = 0f; }
            _townRoot.SetActive(true);
            CloseTownModal();
            RebuildTownNpcOverlays();
            RefreshMainTownHUD();
        }

        private void RebuildTownNpcOverlays()
        {
            if (_townNpcLabelRoot == null) return;
            foreach (Transform c in _townNpcLabelRoot) Destroy(c.gameObject);
            _npcOverlays.Clear();

            foreach (var npc in _gm.Visuals.TownNpcs)
            {
                var captured = npc;
                var plaque = MakeSolid(_townNpcLabelRoot, "NpcPlaque_" + npc.Id, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(228f, 52f), new Color(0.08f, 0.03f, 0.14f, 0.82f));
                MakeSolid(plaque.transform, "TopCol", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 3f), npc.TagColor);
                var btn = plaque.AddComponent<Button>();
                btn.targetGraphic = plaque.GetComponent<Image>();
                btn.onClick.AddListener(() => _gm.InteractWithTownNpc(captured));

                var roleT = MakeText(plaque.transform, "Role", npc.RoleTag, 13, TextAnchor.MiddleCenter, npc.TagColor, new Vector2(0f, 0.46f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
                roleT.fontStyle = FontStyle.Bold; AddCrispOutline(roleT.gameObject, 1.1f);
                var nameT = MakeText(plaque.transform, "Name", npc.DisplayName, 16, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 0.04f), new Vector2(1f, 0.52f), Vector2.zero, Vector2.zero);
                nameT.fontStyle = FontStyle.Bold; AddCrispOutline(nameT.gameObject, 1.2f);

                // Pulsing Golden "[F] 对话 / 拜访" Proximity Prompt Pill!
                var prompt = MakeSolid(plaque.transform, "PromptF", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 22f), new Vector2(210f, 30f), new Color(0.76f, 0.14f, 0.22f, 0.95f));
                MakeSolid(prompt.transform, "Line", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), ColGold);
                var pt = MakeText(prompt.transform, "PT", $"[F] 点击 · {npc.ActionHint}", 13, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                pt.fontStyle = FontStyle.Bold; AddCrispOutline(pt.gameObject, 1.1f);
                prompt.SetActive(false);

                _npcOverlays.Add(new NpcOverlayRef { Actor = npc, PlaqueRt = plaque.GetComponent<RectTransform>(), PromptGo = prompt });
            }

            // World-space nameplate perched cleanly above the Main Town Wooden Training Dummy!
            var dumPlaque = MakeSolid(_townNpcLabelRoot, "DummyPlaque", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(246f, 52f), new Color(0.08f, 0.03f, 0.14f, 0.84f));
            MakeSolid(dumPlaque.transform, "TopCol", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 3f), ColGold);
            var dr1 = MakeText(dumPlaque.transform, "R", "【灵力演武木桩 · 测秒伤 DPS】", 12, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.46f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
            dr1.fontStyle = FontStyle.Bold; AddCrispOutline(dr1.gameObject, 1.1f);
            var dr2 = MakeText(dumPlaque.transform, "N", "靠近按 [J/U/I/O/H] 随时试招！", 13, TextAnchor.MiddleCenter, ColCyan, new Vector2(0f, 0.04f), new Vector2(1f, 0.50f), Vector2.zero, Vector2.zero);
            dr2.fontStyle = FontStyle.Bold; AddCrispOutline(dr2.gameObject, 1.1f);
            _townDummyPlaqueRt = dumPlaque.GetComponent<RectTransform>();

            UpdateTownNpcOverlays();
        }

        private void UpdateTownNpcOverlays()
        {
            if (_npcOverlays.Count == 0 || Camera.main == null || _gm.Hero == null) return;
            if (_townDummyPlaqueRt != null && _gm.Visuals != null)
            {
                Vector3 dwp = new Vector3(_gm.Visuals.TownDummyX, 4.15f, 0f);
                Vector3 dsp = Camera.main.WorldToScreenPoint(dwp);
                bool dOn = dsp.z > 0f && dsp.x > -140f && dsp.x < Screen.width + 140f;
                _townDummyPlaqueRt.gameObject.SetActive(dOn);
                if (dOn) _townDummyPlaqueRt.position = new Vector3(dsp.x, dsp.y, 0f);
            }
            if (_townDummyDpsRoot != null)
            {
                bool showDps = _gm.DummyDpsActive;
                _townDummyDpsRoot.SetActive(showDps);
                if (showDps && _townDummyDpsTxt != null)
                {
                    var cls = MusouDatabase.GetJobClass(_gm.Save.activeClassId);
                    _townDummyDpsTxt.text = MusouLoc.T(
                        $"★ 演武测伤【{cls.name}】  |  <color=#F6D17A>秒伤 DPS：{Mathf.RoundToInt(_gm.DummyDps)}</color>  |  <color=#FF78B0>最高暴击：{Mathf.RoundToInt(_gm.DummyMaxCrit)}</color>\n" +
                        $"<color=#61C7FF>总伤害：{Mathf.RoundToInt(_gm.DummyTotalDmg)}</color>   ·   命中连击：{_gm.DummyHits} 段   ·   （停手 4.5 秒自动归零）");
                }
            }
            var nearest = _gm.GetNearestTownNpc(3.3f);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.045f;
            foreach (var item in _npcOverlays)
            {
                if (item.PlaqueRt == null || item.Actor == null) continue;
                Vector3 wp = item.Actor.WorldPos + new Vector3(0f, item.Actor.LabelHeight, 0f);
                Vector3 sp = Camera.main.WorldToScreenPoint(wp);
                bool onScreen = sp.z > 0f && sp.x > -140f && sp.x < Screen.width + 140f;
                item.PlaqueRt.gameObject.SetActive(onScreen);
                if (!onScreen) continue;
                item.PlaqueRt.position = new Vector3(sp.x, sp.y, 0f);
                bool showPrompt = (nearest == item.Actor);
                if (item.PromptGo != null)
                {
                    item.PromptGo.SetActive(showPrompt);
                    if (showPrompt) item.PromptGo.transform.localScale = Vector3.one * pulse;
                }
            }
        }

        public void RefreshMainTownHUD()
        {
            var s = _gm.Save; if (s == null) return;
            var st = MusouSaveSystem.ComputeHeroStats(s);
            if (_townHeroLvlTxt != null) _townHeroLvlTxt.text = MusouLoc.T("星见·雪音");
            if (_townLvlBadgeTxt != null) _townLvlBadgeTxt.text = $"Lv.{s.level}";
            if (_townPowerTxt != null) _townPowerTxt.text = MusouLoc.T($"★ 战力 {st.CombatPower}");
            if (_townAvatarImg != null) _townAvatarImg.sprite = GetHeroAvatarSprite(hurtExpr: false, smileExpr: true);
            if (_townExpFill != null) _townExpFill.fillAmount = Mathf.Clamp01(s.exp / (float)Mathf.Max(1, MusouSaveSystem.ExpNeededForLevel(s.level)));
            if (_townSoulsTxt != null)   _townSoulsTxt.text   = MusouLoc.T($"樱魂 {s.souls}");
            if (_townJadeTxt != null)    _townJadeTxt.text    = MusouLoc.T($"灵玉 {s.spiritJade}");
            if (_townStonesTxt != null)  _townStonesTxt.text  = MusouLoc.T($"强化石 {s.forgeStones}");
            if (_townDustTxt != null)    _townDustTxt.text    = MusouLoc.T($"玄砂 {s.reforgeDust}");
            if (_townScrollsTxt != null) _townScrollsTxt.text = MusouLoc.T($"残卷 {s.masteryScrolls}");
            if (_townTicketsTxt != null) _townTicketsTxt.text = MusouLoc.T($"祈愿符 {s.wishTickets}");

            int nextStg = Mathf.Clamp(s.highestUnlockedStage, 0, MusouDatabase.Stages.Length - 1);
            if (_townPortalSubTxt != null) _townPortalSubTxt.text = MusouLoc.T($"进度：{MusouDatabase.Stages[nextStg].code} · {MusouDatabase.Stages[nextStg].title}");

            bool signReady = MusouSaveSystem.CanClaimSignIn(s);
            bool questReady = MusouSaveSystem.CanClaimAnyBounty(s) || MusouSaveSystem.CanClaimAnyAchievement(s);
            bool gachaReady = s.wishTickets > 0;
            if (_dotSignIn != null) _dotSignIn.SetActive(signReady);
            if (_dotQuests != null) _dotQuests.SetActive(questReady);
            if (_dotGacha != null)  _dotGacha.SetActive(gachaReady);
            if (_dotTower != null)  _dotTower.SetActive(false);
            if (_glowSignIn != null) _glowSignIn.SetActive(signReady);
            if (_glowQuests != null) _glowQuests.SetActive(questReady);
            if (_glowGacha != null)  _glowGacha.SetActive(gachaReady);
            if (_starterGiftRoot != null) _starterGiftRoot.SetActive(!s.starterGiftClaimed);
        }

        // =========================================================================
        // 3. TOWN POP-OVER MODAL HOST (ALL 10 ACTIVITIES & MANAGEMENT PANELS!)
        // =========================================================================
        private void BuildTownModalShell()
        {
            _modalRoot = MakeFullScreen(_canvas.transform, "TownModalHost");
            MakeSolid(_modalRoot.transform, "Veil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.05f, 0.68f));

            // Top Header Strip with Modal Title + Live Currencies + "✕ 返回主城"
            var topBar = Make9Slice(_modalRoot.transform, "ModalTopBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(1792f, 82f), 2.15f);
            _modalTitleTxt = MakeText(topBar.transform, "MTitle", "", 26, TextAnchor.MiddleLeft, ColGold, new Vector2(0f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero);
            _modalTitleTxt.fontStyle = FontStyle.Bold; _modalTitleTxt.rectTransform.offsetMin = new Vector2(42f, 6f); _modalTitleTxt.rectTransform.offsetMax = Vector2.zero;

            _modalCurTxt = MakeText(topBar.transform, "MCur", "", 15, TextAnchor.MiddleCenter, ColIvory, new Vector2(0.34f, 0f), new Vector2(0.84f, 1f), Vector2.zero, Vector2.zero);
            _modalCurTxt.supportRichText = true; _modalCurTxt.fontStyle = FontStyle.Bold;
            _modalCurTxt.rectTransform.offsetMin = Vector2.zero; _modalCurTxt.rectTransform.offsetMax = Vector2.zero;

            var closeImg = MakeButton(topBar.transform, "✕ 返回主城", true, CloseTownModal, 18, 46f, 2.5f);
            var clrt = closeImg.GetComponent<RectTransform>(); clrt.anchorMin = clrt.anchorMax = new Vector2(1f, 0.5f);
            clrt.anchoredPosition = new Vector2(-118f, 0f); clrt.sizeDelta = new Vector2(168f, 46f);

            var body = new GameObject("ModalBody", typeof(RectTransform)); body.transform.SetParent(_modalRoot.transform, false);
            var brt = body.GetComponent<RectTransform>(); brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(64f, 42f); brt.offsetMax = new Vector2(-64f, -106f);
            _modalBody = body.transform;

            _modalRoot.SetActive(false);
        }

        public void CloseTownModal()
        {
            CloseGachaOverlay();
            ClosePetEvolutionOverlay();
            _activeModal = TownModalKind.None;
            if (_modalRoot != null) _modalRoot.SetActive(false);
            if (_townRoot != null && _gm.Flow == MusouFlow.MainTown) _townRoot.SetActive(true);
            RefreshMainTownHUD();
        }

        public void ClosePetEvolutionOverlay()
        {
            if (_petEvoRoutine != null) { StopCoroutine(_petEvoRoutine); _petEvoRoutine = null; }
            if (_petEvoRoot != null)
            {
                foreach (Transform c in _petEvoRoot.transform) Destroy(c.gameObject);
                _petEvoRoot.SetActive(false);
            }
        }

        public void CloseGachaOverlay()
        {
            if (_gachaAnimRoutine != null) { StopCoroutine(_gachaAnimRoutine); _gachaAnimRoutine = null; }
            if (_gachaFxRoot != null)
            {
                foreach (Transform c in _gachaFxRoot.transform) Destroy(c.gameObject);
                _gachaFxRoot.SetActive(false);
            }
        }

        public void OpenTownModal(TownModalKind kind)
        {
            bool freshOpen = _activeModal != kind;
            _activeModal = kind;
            if (kind == TownModalKind.None) { CloseTownModal(); return; }
            if (freshOpen && kind == TownModalKind.WorldMap)
                _selectedStageIdx = Mathf.Clamp(_gm.Save.highestUnlockedStage, 0, MusouDatabase.Stages.Length - 1);
            if (freshOpen && kind == TownModalKind.DemonTower)
            {
                _selectedTowerFloor = Mathf.Max(1, _gm.Save.highestTowerFloor + 1);
                _selectedTowerPage = (_selectedTowerFloor - 1) / 20;
            }
            if (_townRoot != null) _townRoot.SetActive(false);
            _modalRoot.SetActive(true);
            RefreshModalHeader(kind);
            foreach (Transform c in _modalBody) Destroy(c.gameObject);

            switch (kind)
            {
                case TownModalKind.WorldMap:     BuildWorldMapModal(_modalBody); break;
                case TownModalKind.BagForge:     BuildBagForgeModal(_modalBody); break;
                case TownModalKind.Skills:       BuildSkillsModal(_modalBody); break;
                case TownModalKind.SignIn:       BuildSignInModal(_modalBody); break;
                case TownModalKind.Quests:       BuildQuestsModal(_modalBody); break;
                case TownModalKind.WishGacha:    BuildWishGachaModal(_modalBody); break;
                case TownModalKind.DemonTower:   BuildDemonTowerModal(_modalBody); break;
                case TownModalKind.TalismanHall: BuildTalismanHallModal(_modalBody); break;
                case TownModalKind.Bestiary:     BuildBestiaryModal(_modalBody); break;
                case TownModalKind.Settings:     BuildSettingsModal(_modalBody); break;
                case TownModalKind.Shop:         BuildShopModal(_modalBody); break;
                case TownModalKind.Pets:         BuildPetsModal(_modalBody); break;
            }
            RefreshMainTownHUD();
        }

        private void RefreshModalHeader(TownModalKind kind)
        {
            string title;
            switch (kind)
            {
                case TownModalKind.WorldMap:     title = "百鬼征伐 · 闯关大地图"; break;
                case TownModalKind.BagForge:     title = "装备行囊 · +20 无尽炼器 / 升品锻造 / 幻化衣橱"; break;
                case TownModalKind.Skills:       title = "流派转职 · 绝学自由装配 & 樱魂修炼"; break;
                case TownModalKind.SignIn:       title = "活动 · 七日樱花庆典签到"; break;
                case TownModalKind.Shop:         title = "绯樱万宝阁 · 狐铃娘神秘商店"; break;
                case TownModalKind.Pets:         title = "灵宠仙苑 · 秘境御灵收服 & 二阶蜕变进化"; break;
                case TownModalKind.Quests:       title = "活动 · 每日悬赏 & 成就里程"; break;
                case TownModalKind.WishGacha:    title = "活动 · 樱花神龛 妖玉祈愿"; break;
                case TownModalKind.DemonTower:   title = "挑战 · 无尽妖塔（无限重天试炼）"; break;
                case TownModalKind.TalismanHall: title = "镇魂法宝阁（Boss 专属主动法宝）"; break;
                case TownModalKind.Bestiary:     title = "百鬼妖录 · 妖鬼图鉴（永久战力加成）"; break;
                default:                         title = "系统设置与存档管理"; break;
            }
            _modalTitleTxt.text = MusouLoc.T(title);
            var s = _gm.Save; var st = MusouSaveSystem.ComputeHeroStats(s);
            _modalCurTxt.text = MusouLoc.Pick(
                $"Lv.{s.level} · 战力 {st.CombatPower}  |  <color=#F6D17A>魂 {s.souls}</color> · <color=#FF78A4>玉 {s.spiritJade}</color> · <color=#61C7FF>石 {s.forgeStones}</color> · <color=#CFA0FF>砂 {s.reforgeDust}</color> · <color=#62F8A8>卷 {s.masteryScrolls}</color> · <color=#FFA8D0>符 {s.wishTickets}</color>",
                $"Lv.{s.level} · PWR {st.CombatPower}  |  <color=#F6D17A>Sl {s.souls}</color> · <color=#FF78A4>Jd {s.spiritJade}</color> · <color=#61C7FF>Stn {s.forgeStones}</color> · <color=#CFA0FF>Dst {s.reforgeDust}</color> · <color=#62F8A8>Scr {s.masteryScrolls}</color> · <color=#FFA8D0>Tkt {s.wishTickets}</color>",
                $"Lv.{s.level} · 戦力 {st.CombatPower}  |  <color=#F6D17A>魂 {s.souls}</color> · <color=#FF78A4>玉 {s.spiritJade}</color> · <color=#61C7FF>石 {s.forgeStones}</color> · <color=#CFA0FF>砂 {s.reforgeDust}</color> · <color=#62F8A8>巻 {s.masteryScrolls}</color> · <color=#FFA8D0>符 {s.wishTickets}</color>");
        }

        // --- MODAL 1: 9-CHAPTER 3-ACT WORLDVIEW MAP WITH NATIVE BIOME ECOLOGY & LORE! ---
        private void BuildWorldMapModal(Transform parent)
        {
            var s = _gm.Save; var st = MusouSaveSystem.ComputeHeroStats(s);
            var left = Make9Slice(parent, "StageMap", new Vector2(0f, 0f), new Vector2(0.63f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-14f, 0f);

            string mapRes = _gm.Visuals.LoadSprite("Art/MusouUI/bg_world_map_9") != null ? "Art/MusouUI/bg_world_map_9" : "Art/MusouUI/bg_world_map_scroll";
            AddMaskedBackdrop(left.transform, mapRes, new Color(0.96f, 0.94f, 0.98f, 0.94f), 26f);
            var mapHdrPill = MakeSolid(left.transform, "MapHdrBg", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.03f, 0.09f, 0.78f));
            mapHdrPill.GetComponent<RectTransform>().offsetMin = new Vector2(30f, -110f); mapHdrPill.GetComponent<RectTransform>().offsetMax = new Vector2(-30f, -30f);

            var title = MakeText(left.transform, "MapTitle", "绯樱百鬼录 · 三大妖域九重劫（9 大原生生态关卡）", 24, TextAnchor.MiddleLeft, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            title.fontStyle = FontStyle.Bold; title.rectTransform.offsetMin = new Vector2(46f, -74f); title.rectTransform.offsetMax = new Vector2(-46f, -34f);
            AddCrispOutline(title.gameObject, 1.4f);
            var sub = MakeText(left.transform, "MapSub", "第一幕·苇原古都（1-3关）  ➔  第二幕·鬼界深渊（4-6关）  ➔  第三幕·妖皇天守（7-9关）  |  每图独立原生妖魔！", 14, TextAnchor.MiddleLeft, ColSakura, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            sub.fontStyle = FontStyle.Bold; sub.rectTransform.offsetMin = new Vector2(46f, -104f); sub.rectTransform.offsetMax = new Vector2(-46f, -74f); AddCrispOutline(sub.gameObject, 1.1f);

            var graph = new GameObject("MapGraph", typeof(RectTransform)); graph.transform.SetParent(left.transform, false);
            var grt = graph.GetComponent<RectTransform>(); grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.45f); grt.sizeDelta = new Vector2(960f, 620f);

            for (int i = 0; i < MusouDatabase.Stages.Length - 1; i++)
            {
                bool open = i + 1 <= s.highestUnlockedStage;
                DrawLine(graph.transform, MusouDatabase.Stages[i].mapCoord, MusouDatabase.Stages[i + 1].mapCoord,
                    open ? new Color(0.98f, 0.80f, 0.42f, 0.88f) : new Color(0.45f, 0.42f, 0.55f, 0.36f));
            }

            foreach (var stg in MusouDatabase.Stages)
            {
                int idx = stg.stageIndex;
                bool unlocked = idx <= s.highestUnlockedStage;
                bool sel = idx == _selectedStageIdx;
                var rec = MusouSaveSystem.GetClearRecord(s, idx);

                var nodeGo = new GameObject($"Stage_{idx}", typeof(RectTransform)); nodeGo.transform.SetParent(graph.transform, false);
                var rt = nodeGo.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = Vector2.one * 0.5f;
                rt.anchoredPosition = stg.mapCoord; rt.sizeDelta = new Vector2(182f, 68f);

                var img = nodeGo.AddComponent<Image>(); img.sprite = sel ? _spBtnActive : _spBtnNormal;
                img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 2.65f;
                img.color = unlocked ? (sel ? Color.white : new Color(0.96f, 0.94f, 1f, 0.96f)) : new Color(0.46f, 0.44f, 0.56f, 0.80f);
                nodeGo.AddComponent<Button>().onClick.AddListener(() => { _selectedStageIdx = idx; OpenTownModal(TownModalKind.WorldMap); });

                string badge = !unlocked ? "未解锁" : (rec != null ? $"★ 通关 {rec.bestRank} 级" : $"推荐战力 {stg.recPower}");
                var l1 = MakeText(nodeGo.transform, "L1", $"{stg.code}·{stg.title}", 13, TextAnchor.MiddleCenter, unlocked ? ColIvory : ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                l1.fontStyle = FontStyle.Bold; l1.rectTransform.offsetMin = new Vector2(8f, 24f); l1.rectTransform.offsetMax = new Vector2(-8f, -6f); AddCrispOutline(l1.gameObject, 1.1f);
                var l2 = MakeText(nodeGo.transform, "L2", badge, 12, TextAnchor.MiddleCenter,
                    rec != null ? ColGold : (unlocked ? (st.CombatPower < stg.recPower * 0.85f ? ColCrimson : ColCyan) : ColMuted), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                l2.fontStyle = FontStyle.Bold; l2.rectTransform.offsetMin = new Vector2(8f, 6f); l2.rectTransform.offsetMax = new Vector2(-8f, -36f);
            }

            // Bottom Strip on World Map: 【九大妖王 · 百鬼修罗场】 (3-Tier Endgame Boss Rush: 修罗 / 炼狱 / 鸿蒙绝境!)
            var brBar = MakeSolid(left.transform, "BossRushBar", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.24f, 0.05f, 0.14f, 0.94f));
            brBar.GetComponent<RectTransform>().offsetMin = new Vector2(28f, 24f); brBar.GetComponent<RectTransform>().offsetMax = new Vector2(-28f, 94f);
            MakeSolid(brBar.transform, "TopL", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColGold);
            var brDef = MusouDatabase.CreateBossRushStage(_selectedBossRushTier);
            string brDropHint = _selectedBossRushTier == 2 ? "必掉圣/混沌/鸿蒙神装 · 圣材×5" : (_selectedBossRushTier == 1 ? "必掉仙/圣/混沌神装 · 圣材×3" : "必掉神器/仙器 · 圣材×2");
            string brRec = s.bestBossRushSec > 0.1f ? $"最佳【{s.bestBossRushRank} · {s.bestBossRushSec:F1}s】 · {brDropHint}" : brDropHint;
            var brTxt = MakeText(brBar.transform, "BRT", $"★ 百鬼修罗场（推荐战力 {brDef.recPower}）\n<color=#F6D17A>{brRec}</color>", 13, TextAnchor.MiddleLeft, ColIvory,
                new Vector2(0f, 0f), new Vector2(0.45f, 1f), Vector2.zero, Vector2.zero);
            brTxt.supportRichText = true; brTxt.fontStyle = FontStyle.Bold; brTxt.lineSpacing = 1.24f;
            brTxt.rectTransform.offsetMin = new Vector2(16f, 4f); brTxt.rectTransform.offsetMax = new Vector2(-6f, -4f); AddCrispOutline(brTxt.gameObject, 1.1f);

            // 3 Endgame Boss Rush Difficulty Pills (修罗 / 炼狱 / 鸿蒙绝境)
            var brTierRow = new GameObject("BrTierRow", typeof(RectTransform)); brTierRow.transform.SetParent(brBar.transform, false);
            var btrt = brTierRow.GetComponent<RectTransform>(); btrt.anchorMin = new Vector2(0.46f, 0.16f); btrt.anchorMax = new Vector2(0.79f, 0.84f);
            btrt.offsetMin = Vector2.zero; btrt.offsetMax = Vector2.zero;
            var bthl = brTierRow.AddComponent<HorizontalLayoutGroup>(); bthl.spacing = 6f; bthl.childControlWidth = true; bthl.childControlHeight = true; bthl.childForceExpandWidth = true; bthl.childForceExpandHeight = true;
            string[] brTierLabels = { "修罗", "炼狱", "鸿蒙绝境" };
            for (int t = 0; t < 3; t++)
            {
                int tierIdx = t;
                MakeButton(brTierRow.transform, brTierLabels[t], _selectedBossRushTier == tierIdx, () =>
                {
                    _selectedBossRushTier = tierIdx;
                    OpenTownModal(TownModalKind.WorldMap);
                }, 13, 42f, 2.8f);
            }

            var brBtn = MakeButton(brBar.transform, "迎战九大妖王 ▶", true, () =>
            {
                CloseTownModal();
                _gm.StartBossRush(_selectedBossRushTier);
            }, 15, 46f, 2.55f);
            var brbrt = brBtn.GetComponent<RectTransform>(); brbrt.anchorMin = new Vector2(0.80f, 0.14f); brbrt.anchorMax = new Vector2(0.99f, 0.86f);
            brbrt.offsetMin = Vector2.zero; brbrt.offsetMax = Vector2.zero;

            // Right Stage Details + Exclusive Biome Backdrop + Act Lore + Native Monster Ecology + Boss!
            var right = Make9Slice(parent, "StageDetail", new Vector2(0.63f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(10f, 0f); right.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var cur = MusouDatabase.Stages[Mathf.Clamp(_selectedStageIdx, 0, MusouDatabase.Stages.Length - 1)];
            bool canPlay = cur.stageIndex <= s.highestUnlockedStage;
            int reqPower = _selectedHell ? Mathf.RoundToInt(cur.recPower * 1.75f) : cur.recPower;

            AddMaskedBackdrop(right.transform, cur.bgResource, new Color(0.72f, 0.64f, 0.78f, 0.48f), 24f);

            // Top Act Ribbon Pill!
            var actPill = MakeSolid(right.transform, "ActPill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(280f, 30f), new Color(0.58f, 0.12f, 0.22f, 0.92f));
            var actT = MakeText(actPill.transform, "T", cur.actName, 14, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            actT.fontStyle = FontStyle.Bold; AddCrispOutline(actT.gameObject, 1.1f);

            SpawnSunburst(right.transform, new Vector2(0f, 286f), 230f, new Color(1f, 0.52f, 0.42f, 0.62f), 18f);

            var bossBox = MakeSolid(right.transform, "BossBox", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -152f), new Vector2(180f, 172f), new Color(0.08f, 0.03f, 0.12f, 0.80f));
            var bSlot = bossBox.GetComponent<Image>();
            if (_spRaritySlots[Mathf.Clamp(cur.stageIndex / 2 + 1, 1, 4)] != null) { bSlot.sprite = _spRaritySlots[Mathf.Clamp(cur.stageIndex / 2 + 1, 1, 4)]; bSlot.color = Color.white; }
            var bIco = new GameObject("BossArt", typeof(RectTransform)); bIco.transform.SetParent(bossBox.transform, false);
            var birt = bIco.GetComponent<RectTransform>(); birt.anchorMin = Vector2.zero; birt.anchorMax = Vector2.one; birt.offsetMin = new Vector2(14f, 14f); birt.offsetMax = new Vector2(-14f, -14f);
            var bimg = bIco.AddComponent<Image>(); bimg.sprite = _gm.Visuals.LoadSprite(cur.bossPortraitRes); bimg.preserveAspect = true;

            var nmPill = MakeSolid(right.transform, "StNmP", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.03f, 0.11f, 0.84f));
            nmPill.GetComponent<RectTransform>().offsetMin = new Vector2(34f, -326f); nmPill.GetComponent<RectTransform>().offsetMax = new Vector2(-34f, -248f);
            var stName = MakeText(nmPill.transform, "StName", $"{cur.code}  ·  {cur.title}", 24, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.46f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            stName.fontStyle = FontStyle.Bold; AddCrispOutline(stName.gameObject, 1.5f);
            var bName = MakeText(nmPill.transform, "BName", $"守关 Boss：{cur.bossDisplayName}   |   推荐战力 {reqPower}", 14, TextAnchor.MiddleCenter, ColSakura, new Vector2(0f, 0f), new Vector2(1f, 0.46f), Vector2.zero, Vector2.zero);

            bool underPowered = st.CombatPower < reqPower * 0.85f;
            bool closePower = !underPowered && st.CombatPower < reqPower * 1.05f;
            string pwrStatus = underPowered
                ? $"⚠ 战力不足（当前 {st.CombatPower} / 推荐 {reqPower}）Boss 极其凶险！"
                : (closePower ? $"◆ 战力接近（当前 {st.CombatPower} / 推荐 {reqPower}）考验闪避与弹反" : $"✓ 战力充沛（当前 {st.CombatPower} / 推荐 {reqPower}）");
            var pwrBadge = MakeSolid(right.transform, "PwrBadge", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                underPowered ? new Color(0.50f, 0.08f, 0.14f, 0.88f) : new Color(0.08f, 0.24f, 0.26f, 0.86f));
            var pbrt = pwrBadge.GetComponent<RectTransform>(); pbrt.offsetMin = new Vector2(34f, -366f); pbrt.offsetMax = new Vector2(-34f, -334f);
            var pwrTxt = MakeText(pwrBadge.transform, "PT", pwrStatus, 13, TextAnchor.MiddleCenter, underPowered ? ColCrimson : (closePower ? ColGold : ColGreen), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pwrTxt.fontStyle = FontStyle.Bold;

            int bossArmPct = Mathf.RoundToInt(Mathf.Clamp(0.05f + cur.stageIndex * 0.056f + 0.08f + (_selectedHell ? 0.09f : 0f), 0.05f, 0.65f) * 100f);
            var dropBox = MakeSolid(right.transform, "DropBox", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.03f, 0.12f, 0.86f));
            dropBox.GetComponent<RectTransform>().offsetMin = new Vector2(34f, -514f); dropBox.GetComponent<RectTransform>().offsetMax = new Vector2(-34f, -374f);
            var dTxt = MakeText(dropBox.transform, "DTxt",
                $"<color=#61C7FF>{cur.nativeEcology}</color>\n" +
                $"<color=#FF8AA8>【Boss 特性】护甲减伤 {bossArmPct}%{(_selectedHell ? " · 炼狱全程妖气重伤(-45%吸血)" : " · 暴走后开启妖气重伤")}</color>\n" +
                $"<color=#F6D17A>【爆装掉落】</color>{cur.dropSummary}",
                14, TextAnchor.UpperLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dTxt.supportRichText = true; dTxt.horizontalOverflow = HorizontalWrapMode.Wrap; dTxt.lineSpacing = 1.28f;
            dTxt.rectTransform.offsetMin = new Vector2(18f, 10f); dTxt.rectTransform.offsetMax = new Vector2(-18f, -10f);

            var rwRow = new GameObject("StRwRow", typeof(RectTransform)); rwRow.transform.SetParent(right.transform, false);
            var rwrt = rwRow.GetComponent<RectTransform>(); rwrt.anchorMin = new Vector2(0f, 1f); rwrt.anchorMax = new Vector2(1f, 1f);
            rwrt.offsetMin = new Vector2(34f, -574f); rwrt.offsetMax = new Vector2(-34f, -524f);
            var rwhl = rwRow.AddComponent<HorizontalLayoutGroup>(); rwhl.spacing = 10f; rwhl.childControlWidth = true; rwhl.childControlHeight = true; rwhl.childForceExpandWidth = true;
            MakeIconRewardPill(rwRow.transform, "Art/UI/hud_soul_icon",          $"樱魂 +{cur.baseSoulReward}",  ColGold);
            MakeIconRewardPill(rwRow.transform, "Art/MusouUI/icon_cur_stone",    $"强化石 +{cur.baseStoneReward}", ColCyan);
            MakeIconRewardPill(rwRow.transform, "Art/MusouUI/icon_act_skills",   $"经验 +{cur.baseExpReward}",   ColSakura);

            var diffRow = new GameObject("DiffRow", typeof(RectTransform)); diffRow.transform.SetParent(right.transform, false);
            var dfrt = diffRow.GetComponent<RectTransform>(); dfrt.anchorMin = new Vector2(0f, 0f); dfrt.anchorMax = new Vector2(1f, 0f);
            dfrt.offsetMin = new Vector2(44f, 128f); dfrt.offsetMax = new Vector2(-44f, 174f);
            var dhl = diffRow.AddComponent<HorizontalLayoutGroup>(); dhl.spacing = 12f; dhl.childControlWidth = true; dhl.childControlHeight = true; dhl.childForceExpandWidth = true;
            MakeButton(diffRow.transform, "普通模式", !_selectedHell, () => { _selectedHell = false; OpenTownModal(TownModalKind.WorldMap); }, 16, 46f, 2.5f);
            MakeButton(diffRow.transform, "炼狱模式 (高难 · 2×橙装)", _selectedHell, () => { _selectedHell = true; OpenTownModal(TownModalKind.WorldMap); }, 14, 46f, 2.5f);

            var goBtn = MakeButton(right.transform, canPlay ? "出征闯关！ ▶" : "请先通关上一关解锁", canPlay, () =>
            {
                if (!canPlay) return;
                CloseTownModal();
                _gm.StartStage(cur.stageIndex, _selectedHell);
            }, 21, 56f, 2.3f);
            var gbrt = goBtn.GetComponent<RectTransform>(); gbrt.anchorMin = new Vector2(0f, 0f); gbrt.anchorMax = new Vector2(1f, 0f);
            gbrt.offsetMin = new Vector2(54f, 52f); gbrt.offsetMax = new Vector2(-54f, 108f);
            goBtn.GetComponent<Button>().interactable = canPlay;
        }

        // --- MODAL 2: 4-TAB HUB (行囊炼器+🔒锁 | 无尽三合一升品&图纸锻造 | 外观幻化衣橱 | 属性明细!) ---
        public void SetBagSubTabAndOpen(int subTab)
        {
            _bagSubTab = Mathf.Clamp(subTab, 0, 3);
            OpenTownModal(TownModalKind.BagForge);
        }

        public void ShowcaseSelectTowerFloor(int floor)
        {
            _selectedTowerFloor = Mathf.Max(1, floor);
            _selectedTowerPage = (_selectedTowerFloor - 1) / 20;
            OpenTownModal(TownModalKind.DemonTower);
        }

        public void ShowcaseSelectWorldMap(int stageIdx, int bossRushTier = 0, bool hellMode = false)
        {
            _selectedStageIdx = Mathf.Clamp(stageIdx, 0, MusouDatabase.Stages.Length - 1);
            _selectedBossRushTier = Mathf.Clamp(bossRushTier, 0, 2);
            _selectedHell = hellMode;
            OpenTownModal(TownModalKind.WorldMap);
        }

        private void BuildBagForgeModal(Transform parent)
        {
            // Top 4-Tab Bar (height 52px) cleanly docked at top of modal body!
            var topTabs = new GameObject("BagTopTabs", typeof(RectTransform)); topTabs.transform.SetParent(parent, false);
            var ttrt = topTabs.GetComponent<RectTransform>(); ttrt.anchorMin = new Vector2(0f, 1f); ttrt.anchorMax = new Vector2(1f, 1f);
            ttrt.offsetMin = new Vector2(0f, -52f); ttrt.offsetMax = Vector2.zero;
            var thlTop = topTabs.AddComponent<HorizontalLayoutGroup>(); thlTop.spacing = 12f;
            thlTop.childControlWidth = true; thlTop.childControlHeight = true; thlTop.childForceExpandWidth = true; thlTop.childForceExpandHeight = false;

            var tabSpecs = new[]
            {
                (0, "★  神兵行囊 & +20 炼器强化"),
                (1, "✦  无尽升品合成 & Boss 图纸锻造（仙/圣/混沌/鸿蒙）"),
                (2, "✿  外观幻化衣橱（属性颜值解绑）"),
                (3, "◆  详细属性拆解面板"),
            };
            foreach (var ts in tabSpecs)
            {
                int idx = ts.Item1;
                MakeButton(topTabs.transform, ts.Item2, _bagSubTab == idx, () => { _bagSubTab = idx; OpenTownModal(TownModalKind.BagForge); }, 16, 48f, 2.55f);
            }

            var content = new GameObject("BagSubContent", typeof(RectTransform)); content.transform.SetParent(parent, false);
            var crt = content.GetComponent<RectTransform>(); crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
            crt.offsetMin = Vector2.zero; crt.offsetMax = new Vector2(0f, -62f);

            if (_bagSubTab == 1) { BuildEndlessForgeSynthesisTab(content.transform); return; }
            if (_bagSubTab == 2) { BuildTransmogWardrobeTab(content.transform); return; }
            if (_bagSubTab == 3) { BuildStatBreakdownTab(content.transform); return; }
            BuildBagForgeMainTab(content.transform);
        }

        private void BuildBagForgeMainTab(Transform parent)
        {
            var s = _gm.Save;
            var filtered = new List<EquipItem>();
            foreach (var it in s.inventory)
                if (_bagFilterSlot < 0 || (int)it.slot == _bagFilterSlot) filtered.Add(it);
            filtered.Sort((a, b) =>
            {
                int eqCmp = MusouSaveSystem.IsEquipped(s, b).CompareTo(MusouSaveSystem.IsEquipped(s, a));
                if (eqCmp != 0) return eqCmp;
                return b.GetPowerScore().CompareTo(a.GetPowerScore());
            });
            if (string.IsNullOrEmpty(_selectedBagUid) && filtered.Count > 0) _selectedBagUid = filtered[0].uid;
            var selItem = MusouSaveSystem.FindItem(s, _selectedBagUid) ?? (filtered.Count > 0 ? filtered[0] : (s.inventory.Count > 0 ? s.inventory[0] : null));

            // ===== COL 1 (33%): CHARACTER PAPER-DOLL SHOWCASE + 4 FLANKING SQUARE JEWEL SLOTS! =====
            var col1 = Make9Slice(parent, "PaperDollCol", new Vector2(0f, 0f), new Vector2(0.33f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            col1.GetComponent<RectTransform>().offsetMin = Vector2.zero; col1.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, 0f);
            AddMaskedBackdrop(col1.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.68f, 0.56f, 0.66f, 0.44f), 24f);

            var h1Pill = MakeSolid(col1.transform, "H1P", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.10f, 0.04f, 0.14f, 0.78f));
            h1Pill.GetComponent<RectTransform>().offsetMin = new Vector2(26f, -72f); h1Pill.GetComponent<RectTransform>().offsetMax = new Vector2(-26f, -26f);
            var h1 = MakeText(h1Pill.transform, "H1", $"星见 · 雪音   Lv.{s.level}   （换装实时变外观）", 19, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            h1.fontStyle = FontStyle.Bold; AddCrispOutline(h1.gameObject, 1.3f);

            // Radiant Sunburst Halo + Full-Body Anime Yukine Paper-Doll in Center!
            SpawnSunburst(col1.transform, new Vector2(0f, 96f), 390f, new Color(1f, 0.72f, 0.86f, 0.52f), 14f);
            if (_spPaperDoll != null)
            {
                var pd = new GameObject("YukinePaperDoll", typeof(RectTransform)); pd.transform.SetParent(col1.transform, false);
                var pdrt = pd.GetComponent<RectTransform>(); pdrt.anchorMin = pdrt.anchorMax = new Vector2(0.5f, 0.5f);
                pdrt.anchoredPosition = new Vector2(0f, 78f); pdrt.sizeDelta = new Vector2(360f, 520f);
                var pdi = pd.AddComponent<Image>(); pdi.sprite = _spPaperDoll; pdi.preserveAspect = true; pdi.raycastTarget = false;
            }

            // 4 Symmetrical Flanking Square Jewel Equipped Slots around Yukine!
            var eqPositions = new[]
            {
                (EquipSlot.Weapon,    "太刀武器", new Vector2(-204f,  204f)),
                (EquipSlot.Armor,     "羽织防具", new Vector2(-204f,   12f)),
                (EquipSlot.Accessory, "妖力饰品", new Vector2( 204f,  204f)),
                (EquipSlot.Talisman,  "主动法宝", new Vector2( 204f,   12f)),
            };
            foreach (var ep in eqPositions)
            {
                var eq = MusouSaveSystem.GetEquipped(s, ep.Item1);
                var slotGo = CreateJewelSlotCell(col1.transform, eq, selItem != null && eq != null && selItem.uid == eq.uid, showEquipTag: false, slotSize: 112f,
                    emptyHint: ep.Item2, onClick: () => { if (eq != null) { _selectedBagUid = eq.uid; OpenTownModal(TownModalKind.BagForge); } });
                var srt = slotGo.GetComponent<RectTransform>();
                srt.anchorMin = srt.anchorMax = Vector2.one * 0.5f;
                srt.anchoredPosition = ep.Item3;

                var cap = MakeSolid(slotGo.transform, "Cap", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -15f), new Vector2(106f, 24f), new Color(0.08f, 0.03f, 0.12f, 0.88f));
                var capT = MakeText(cap.transform, "T", ep.Item2, 13, TextAnchor.MiddleCenter, eq != null ? MusouDatabase.GetRarityColor(eq.rarity) : ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                capT.fontStyle = FontStyle.Bold;
            }

            // Bottom Combat Power Ribbon + 2-Piece Set Bonus Strip + 2x2 Glowing Stat Badge Pills!
            var st = MusouSaveSystem.ComputeHeroStats(s);
            bool hasSet = !string.IsNullOrEmpty(st.ActiveSetName);
            var setBar = MakeSolid(col1.transform, "SetBan", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero,
                hasSet ? new Color(0.10f, 0.30f, 0.22f, 0.90f) : new Color(0.08f, 0.05f, 0.14f, 0.80f));
            setBar.GetComponent<RectTransform>().offsetMin = new Vector2(34f, 218f); setBar.GetComponent<RectTransform>().offsetMax = new Vector2(-34f, 250f);
            var setT = MakeText(setBar.transform, "ST",
                hasSet ? $"★ 套装：{st.ActiveSetName} · {st.ActiveSetDesc}" : "提示：穿戴同系列太刀 + 羽织可激活【2件套羁绊】！",
                12, TextAnchor.MiddleCenter, hasSet ? ColGreen : ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            setT.fontStyle = FontStyle.Bold;

            var pwrBanner = MakeSolid(col1.transform, "PwrBan", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.52f, 0.08f, 0.18f, 0.90f));
            pwrBanner.GetComponent<RectTransform>().offsetMin = new Vector2(34f, 166f); pwrBanner.GetComponent<RectTransform>().offsetMax = new Vector2(-34f, 212f);
            var pwrT = MakeText(pwrBanner.transform, "PT", $"★  综合战力  {st.CombatPower}  ★", 24, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pwrT.fontStyle = FontStyle.Bold; AddCrispOutline(pwrT.gameObject, 1.5f);

            var statGrid = new GameObject("StatChips", typeof(RectTransform)); statGrid.transform.SetParent(col1.transform, false);
            var sgrt = statGrid.GetComponent<RectTransform>(); sgrt.anchorMin = new Vector2(0f, 0f); sgrt.anchorMax = new Vector2(1f, 0f);
            sgrt.offsetMin = new Vector2(34f, 38f); sgrt.offsetMax = new Vector2(-34f, 156f);
            var sgl = statGrid.AddComponent<GridLayoutGroup>(); sgl.cellSize = new Vector2(246f, 52f); sgl.spacing = new Vector2(12f, 10f);
            sgl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; sgl.constraintCount = 2;

            MakeStatChip(statGrid.transform, "攻击力",  $"{st.Atk}",                               ColGold);
            MakeStatChip(statGrid.transform, "生命上限",$"{Mathf.RoundToInt(st.MaxHp)}",            ColSakura);
            MakeStatChip(statGrid.transform, "暴击率",  $"{Mathf.RoundToInt(st.CritRate * 100f)}%", ColCrimson);
            MakeStatChip(statGrid.transform, "回蓝速度",$"{st.MpRegen:F1}/秒",                      ColCyan);

            // ===== COL 2 (35%): PAGINATED 4x4 JEWEL-SLOT INVENTORY GRID + FILTER TABS + SMART SMELT! =====
            var col2 = Make9Slice(parent, "BagCol", new Vector2(0.33f, 0f), new Vector2(0.68f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            col2.GetComponent<RectTransform>().offsetMin = new Vector2(4f, 0f); col2.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, 0f);

            int totalPages = Mathf.Max(1, Mathf.CeilToInt(filtered.Count / 16f));
            _bagPage = Mathf.Clamp(_bagPage, 0, totalPages - 1);

            var h2 = MakeText(col2.transform, "H2", $"神兵行囊（{filtered.Count} 件 · 按战力排序 · 第 {_bagPage + 1}/{totalPages} 页）", 17, TextAnchor.MiddleLeft, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h2.fontStyle = FontStyle.Bold; h2.rectTransform.offsetMin = new Vector2(36f, -64f); h2.rectTransform.offsetMax = new Vector2(-28f, -28f);

            // 5 Category Filter Tabs (全部 / 太刀 / 羽织 / 饰品 / 法宝)
            var tabRow = new GameObject("FilterTabs", typeof(RectTransform)); tabRow.transform.SetParent(col2.transform, false);
            var trt = tabRow.GetComponent<RectTransform>(); trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(36f, -108f); trt.offsetMax = new Vector2(-36f, -70f);
            var thl = tabRow.AddComponent<HorizontalLayoutGroup>(); thl.spacing = 8f; thl.childControlWidth = true; thl.childControlHeight = true; thl.childForceExpandWidth = true;
            var filterSpecs = new[] { (-1, "全部"), (0, "太刀"), (1, "羽织"), (2, "饰品"), (3, "法宝") };
            foreach (var fs in filterSpecs)
            {
                int fk = fs.Item1;
                MakeButton(tabRow.transform, fs.Item2, _bagFilterSlot == fk, () => { _bagFilterSlot = fk; _bagPage = 0; OpenTownModal(TownModalKind.BagForge); }, 15, 36f, 3.0f);
            }

            // Paginated 4x4 Square Jewel Slot Grid (supports unlimited inventory pages!)
            var gridGo = new GameObject("BagJewelGrid", typeof(RectTransform)); gridGo.transform.SetParent(col2.transform, false);
            var ggrt = gridGo.GetComponent<RectTransform>(); ggrt.anchorMin = Vector2.zero; ggrt.anchorMax = Vector2.one;
            ggrt.offsetMin = new Vector2(46f, 150f); ggrt.offsetMax = new Vector2(-46f, -118f);
            var gl = gridGo.AddComponent<GridLayoutGroup>(); gl.cellSize = new Vector2(122f, 122f); gl.spacing = new Vector2(10f, 10f);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 4;

            int pageStart = _bagPage * 16;
            for (int i = 0; i < 16; i++)
            {
                int idx = pageStart + i;
                EquipItem it = idx < filtered.Count ? filtered[idx] : null;
                bool isSel = it != null && selItem != null && selItem.uid == it.uid;
                CreateJewelSlotCell(gridGo.transform, it, isSel, showEquipTag: true, slotSize: 122f, emptyHint: "",
                    onClick: () => { if (it != null) { _selectedBagUid = it.uid; OpenTownModal(TownModalKind.BagForge); } });
            }

            // Sleek Pagination Controls Row
            var pageRow = new GameObject("BagPageRow", typeof(RectTransform)); pageRow.transform.SetParent(col2.transform, false);
            var pgrt = pageRow.GetComponent<RectTransform>(); pgrt.anchorMin = new Vector2(0f, 0f); pgrt.anchorMax = new Vector2(1f, 0f);
            pgrt.offsetMin = new Vector2(44f, 96f); pgrt.offsetMax = new Vector2(-44f, 138f);
            var pghl = pageRow.AddComponent<HorizontalLayoutGroup>(); pghl.spacing = 12f; pghl.childControlWidth = true; pghl.childControlHeight = true; pghl.childForceExpandWidth = true;
            var prevB = MakeButton(pageRow.transform, "◀ 上一页", false, () => { if (_bagPage > 0) { _bagPage--; OpenTownModal(TownModalKind.BagForge); } }, 15, 40f, 2.8f);
            prevB.GetComponent<Button>().interactable = _bagPage > 0;
            var pMid = MakeSolid(pageRow.transform, "PM", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(142f, 40f), new Color(0.08f, 0.04f, 0.16f, 0.85f));
            var pMidLe = pMid.AddComponent<LayoutElement>(); pMidLe.minWidth = 136f; pMidLe.preferredWidth = 148f; pMidLe.preferredHeight = 40f;
            var pMidT = MakeText(pMid.transform, "T", $"第 {_bagPage + 1} / {totalPages} 页", 15, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pMidT.fontStyle = FontStyle.Bold; pMidT.horizontalOverflow = HorizontalWrapMode.Overflow;
            var nextB = MakeButton(pageRow.transform, "下一页 ▶", false, () => { if (_bagPage + 1 < totalPages) { _bagPage++; OpenTownModal(TownModalKind.BagForge); } }, 15, 40f, 2.8f);
            nextB.GetComponent<Button>().interactable = _bagPage + 1 < totalPages;

            // Smart Batch Smelt Button (yields Forge Stones + Arcane Reforge Dust + Souls!)
            var smeltBtn = MakeButton(col2.transform, "一键智能熔炼多余低阶装（产出强化石 + 洗炼玄砂！）", false, () =>
            {
                int n = MusouSaveSystem.SmeltRedundantGear(s, out int stn, out int sl, out int dst);
                ShowToast(n > 0 ? $"智能熔炼 {n} 件闲置装备 → +{stn} 强化石 · +{dst} 洗炼玄砂 · +{sl} 樱魂！" : "背包已很整洁，暂无多余低阶重复装");
                OpenTownModal(TownModalKind.BagForge);
            }, 14, 46f, 2.6f);
            var smrt = smeltBtn.GetComponent<RectTransform>(); smrt.anchorMin = new Vector2(0f, 0f); smrt.anchorMax = new Vector2(1f, 0f);
            smrt.offsetMin = new Vector2(40f, 38f); smrt.offsetMax = new Vector2(-40f, 84f);

            // ===== COL 3 (32%): SPIRIT FORGE + SPECIAL AFFIX REFORGE + JADE GEM SOCKETING! =====
            var col3 = Make9Slice(parent, "ForgeCol", new Vector2(0.68f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            col3.GetComponent<RectTransform>().offsetMin = new Vector2(4f, 0f); col3.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(col3.transform, "Art/MusouUI/bg_forge_furnace", new Color(0.84f, 0.68f, 0.72f, 0.62f), 24f);

            if (selItem != null)
            {
                Color rarCol = MusouDatabase.GetRarityColor(selItem.rarity);
                // 1. Compact Luxury Item Tooltip Header (114px tall -> maximizes space for 5 sub-stats + passive + gem!)
                var hdrCard = MakeSolid(col3.transform, "ItemHdrCard", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.03f, 0.13f, 0.88f));
                hdrCard.GetComponent<RectTransform>().offsetMin = new Vector2(30f, -138f); hdrCard.GetComponent<RectTransform>().offsetMax = new Vector2(-30f, -24f);
                MakeSolid(hdrCard.transform, "TopL", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 3f), rarCol);

                SpawnSunburst(hdrCard.transform, new Vector2(-198f, 0f), 146f, new Color(rarCol.r, rarCol.g, rarCol.b, 0.85f), 22f);
                var bigSlot = CreateJewelSlotCell(hdrCard.transform, selItem, false, showEquipTag: false, slotSize: 94f, emptyHint: "", onClick: null);
                var bsrt = bigSlot.GetComponent<RectTransform>(); bsrt.anchorMin = bsrt.anchorMax = new Vector2(0f, 0.5f); bsrt.anchoredPosition = new Vector2(58f, 0f);

                var nm = MakeText(hdrCard.transform, "Nm", selItem.DisplayTitle, 19, TextAnchor.MiddleLeft, rarCol, new Vector2(0f, 0.64f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero);
                nm.fontStyle = FontStyle.Bold; nm.rectTransform.offsetMin = new Vector2(114f, 0f); nm.rectTransform.offsetMax = new Vector2(-12f, 0f); AddCrispOutline(nm.gameObject, 1.3f);

                var eqCur = MusouSaveSystem.GetEquipped(s, selItem.slot);
                int delta = eqCur != null ? (selItem.GetPowerScore() - eqCur.GetPowerScore()) : selItem.GetPowerScore();
                string dStr = MusouSaveSystem.IsEquipped(s, selItem) ? "【已穿戴】" : (delta >= 0 ? $"▲+{delta}" : $"▼{delta}");
                int qPct = Mathf.RoundToInt(selItem.SafeQualityPct * 100f);
                var meta = MakeText(hdrCard.transform, "Meta", $"【{MusouDatabase.GetRarityName(selItem.rarity)}·{selItem.QualityTag} {qPct}%】 战力 {selItem.GetPowerScore()} · {dStr}", 13, TextAnchor.MiddleLeft,
                    delta > 0 ? ColGreen : (MusouSaveSystem.IsEquipped(s, selItem) ? ColGold : ColSakura), new Vector2(0f, 0.36f), new Vector2(1f, 0.66f), Vector2.zero, Vector2.zero);
                meta.fontStyle = FontStyle.Bold; meta.rectTransform.offsetMin = new Vector2(114f, 0f); meta.rectTransform.offsetMax = new Vector2(-12f, 0f);

                var baseParts = new List<string>();
                if (selItem.EffectiveAtk > 0) baseParts.Add($"<color=#F6D17A>攻+{selItem.EffectiveAtk}</color>");
                if (selItem.EffectiveDef > 0) baseParts.Add($"<color=#61C7FF>防+{selItem.EffectiveDef}</color>");
                if (selItem.EffectiveHp > 0)  baseParts.Add($"<color=#FF9CC8>血+{selItem.EffectiveHp}</color>");
                if (selItem.EffectiveCrit > 0.005f) baseParts.Add($"<color=#FF5874>暴+{Mathf.RoundToInt(selItem.EffectiveCrit * 100f)}%</color>");
                if (selItem.EffectiveMp > 0)  baseParts.Add($"<color=#68E0FF>蓝+{selItem.EffectiveMp}</color>");
                var baseLine = MakeText(hdrCard.transform, "BaseLine", string.Join("  ", baseParts), 13, TextAnchor.MiddleLeft, ColIvory, new Vector2(0f, 0.04f), new Vector2(1f, 0.38f), Vector2.zero, Vector2.zero);
                baseLine.supportRichText = true; baseLine.fontStyle = FontStyle.Bold; baseLine.rectTransform.offsetMin = new Vector2(114f, 0f); baseLine.rectTransform.offsetMax = new Vector2(-12f, 0f);

                // 2. MULTI-LINE GRADED SUB-STATS BOX WITH PER-LINE LOCKABLE REFORGE (1..5 Lines, C/B/A/★S!)
                var subBox = MakeSolid(col3.transform, "SubStatsBox", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.03f, 0.14f, 0.90f));
                subBox.GetComponent<RectTransform>().offsetMin = new Vector2(30f, -374f); subBox.GetComponent<RectTransform>().offsetMax = new Vector2(-30f, -146f);
                MakeSolid(subBox.transform, "SubTop", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColGold);

                int subCnt = selItem.subStats != null ? selItem.subStats.Count : 0;
                int subDustCost = MusouSaveSystem.GetSubStatReforgeDustCost(selItem);
                int subRefCost = MusouSaveSystem.GetSubStatReforgeCost(selItem);
                var subHdr = MakeText(subBox.transform, "SH", $"随机副词条（{subCnt} 条 · 点击锁保底重铸）", 13, TextAnchor.MiddleLeft, ColGold,
                    new Vector2(0f, 1f), new Vector2(0.62f, 1f), Vector2.zero, Vector2.zero);
                subHdr.fontStyle = FontStyle.Bold; subHdr.rectTransform.offsetMin = new Vector2(14f, -34f); subHdr.rectTransform.offsetMax = new Vector2(0f, -4f);

                if (selItem.rarity >= ItemRarity.Rare)
                {
                    bool canRfSub = s.reforgeDust >= subDustCost && s.souls >= subRefCost;
                    var rfSubBtn = MakeButton(subBox.transform, $"重铸 {subDustCost}砂+{subRefCost}魂", canRfSub, () =>
                    {
                        if (MusouSaveSystem.TryReforgeSubStats(s, selItem, out string msg)) { _gm.Sfx.Play("chest", 0.70f); _gm.Hero.RefreshMaxStatsKeepRatio(false); }
                        ShowToast(msg); OpenTownModal(TownModalKind.BagForge);
                    }, 11, 28f, 3.2f);
                    var rfsrt = rfSubBtn.GetComponent<RectTransform>(); rfsrt.anchorMin = rfsrt.anchorMax = new Vector2(1f, 1f);
                    rfsrt.anchoredPosition = new Vector2(-84f, -19f); rfsrt.sizeDelta = new Vector2(154f, 28f);
                }

                var subList = new GameObject("SubList", typeof(RectTransform)); subList.transform.SetParent(subBox.transform, false);
                var slistRt = subList.GetComponent<RectTransform>(); slistRt.anchorMin = Vector2.zero; slistRt.anchorMax = Vector2.one;
                slistRt.offsetMin = new Vector2(12f, 8f); slistRt.offsetMax = new Vector2(-12f, -38f);
                var svl = subList.AddComponent<VerticalLayoutGroup>(); svl.spacing = 4f;
                svl.childControlWidth = true; svl.childControlHeight = true; svl.childForceExpandWidth = true; svl.childForceExpandHeight = false;

                if (subCnt == 0)
                {
                    var noSub = MakeText(subList.transform, "NoSub", "凡品白装无随机副词条（精良 1 条 → 混沌/鸿蒙 5 条满词条！）", 13, TextAnchor.MiddleCenter, ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    noSub.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
                }
                else
                {
                    for (int si = 0; si < subCnt; si++)
                    {
                        int capturedSi = si;
                        var ss = selItem.subStats[si];
                        var sDef = MusouDatabase.GetSubStatDef(ss.statId);
                        Color gCol = MusouDatabase.GetRollGradeColor(ss.rollGrade);
                        Color sCol = sDef.HasValue ? sDef.Value.col : ColIvory;

                        var sRow = MakeSolid(subList.transform, "SS_" + si, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(460f, 32f),
                            ss.locked ? new Color(0.22f, 0.12f, 0.08f, 0.90f) : new Color(0.11f, 0.06f, 0.20f, 0.84f));
                        var sLe = sRow.AddComponent<LayoutElement>(); sLe.minHeight = 32f; sLe.preferredHeight = 32f; sLe.flexibleHeight = 0f;

                        // Grade Pill (★S / A / B / C)
                        var gPill = MakeSolid(sRow.transform, "GP", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(40f, 24f),
                            new Color(gCol.r * 0.30f, gCol.g * 0.26f, gCol.b * 0.30f, 0.96f));
                        var gTxt = MakeText(gPill.transform, "G", MusouDatabase.GetRollGradeTag(ss.rollGrade), 12, TextAnchor.MiddleCenter, gCol, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                        gTxt.fontStyle = FontStyle.Bold; AddCrispOutline(gTxt.gameObject, 1.0f);

                        string lbl = sDef.HasValue ? sDef.Value.label : ss.statId;
                        string valStr = (sDef.HasValue && !sDef.Value.isPercent) ? $"+{Mathf.RoundToInt(ss.value)}" : $"+{ss.value * 100f:F1}%";
                        var lineT = MakeText(sRow.transform, "LT", $"{lbl}   <color=#FFFFFF>{valStr}</color>", 14, TextAnchor.MiddleLeft, sCol,
                            new Vector2(0f, 0f), new Vector2(0.80f, 1f), Vector2.zero, Vector2.zero);
                        lineT.supportRichText = true; lineT.fontStyle = FontStyle.Bold; lineT.rectTransform.offsetMin = new Vector2(54f, 0f); AddCrispOutline(lineT.gameObject, 1.0f);

                        if (subCnt >= 2)
                        {
                            var lkBtn = MakeButton(sRow.transform, ss.locked ? "🔒已锁" : "🔓锁定", ss.locked, () =>
                            {
                                MusouSaveSystem.TryToggleSubStatLock(s, selItem, capturedSi, out string msg);
                                ShowToast(msg); OpenTownModal(TownModalKind.BagForge);
                            }, 11, 24f, 3.2f);
                            var lkrt = lkBtn.GetComponent<RectTransform>(); lkrt.anchorMin = lkrt.anchorMax = new Vector2(1f, 0.5f);
                            lkrt.anchoredPosition = new Vector2(-42f, 0f); lkrt.sizeDelta = new Vector2(72f, 24f);
                        }
                    }
                }

                // 3. LEGENDARY COMBAT PASSIVE PANEL (12 Unique Passives with Fluctuating Potency C..★S, Separate Reforge!)
                var afBox = MakeSolid(col3.transform, "AffixBox", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.11f, 0.04f, 0.18f, 0.90f));
                afBox.GetComponent<RectTransform>().offsetMin = new Vector2(30f, -458f); afBox.GetComponent<RectTransform>().offsetMax = new Vector2(-30f, -382f);
                var af = MusouDatabase.GetAffix(selItem.affixId);
                MakeSolid(afBox.transform, "Acc", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 0f), new Vector2(4f, 0f), af.HasValue ? af.Value.col : ColMuted);
                string afGr = MusouDatabase.GetRollGradeTag(selItem.affixGrade);
                int afPct = Mathf.RoundToInt(selItem.SafeAffixRoll * 100f);
                string afStr = af.HasValue
                    ? $"★ 传奇神通 · 【{af.Value.tag}】[{afGr} {afPct}%]\n{MusouDatabase.FormatAffixDesc(selItem.affixId, selItem.SafeAffixRoll)}"
                    : "【无传奇神通】\n紫品秘宝以上装备自带 12 大波动数值战斗神通！";
                var afT = MakeText(afBox.transform, "AT", afStr, 12, TextAnchor.MiddleLeft, af.HasValue ? af.Value.col : ColMuted, new Vector2(0f, 0f), new Vector2(0.74f, 1f), Vector2.zero, Vector2.zero);
                afT.fontStyle = FontStyle.Bold; afT.horizontalOverflow = HorizontalWrapMode.Wrap; afT.lineSpacing = 1.24f;
                afT.rectTransform.offsetMin = new Vector2(14f, 4f); afT.rectTransform.offsetMax = new Vector2(-4f, -4f);

                if (selItem.rarity >= ItemRarity.Epic)
                {
                    bool canRfAf = s.reforgeDust >= MusouSaveSystem.AffixReforgeDustCost && s.souls >= MusouSaveSystem.AffixReforgeSoulCost;
                    var rfBtn = MakeButton(afBox.transform, $"洗神通\n{MusouSaveSystem.AffixReforgeDustCost}砂+{MusouSaveSystem.AffixReforgeSoulCost}魂", canRfAf, () =>
                    {
                        if (MusouSaveSystem.TryReforgeAffix(s, selItem, out string msg)) { _gm.Sfx.Play("chest", 0.65f); _gm.Hero.RefreshMaxStatsKeepRatio(false); }
                        ShowToast(msg); OpenTownModal(TownModalKind.BagForge);
                    }, 11, 44f, 2.95f);
                    var rfrt = rfBtn.GetComponent<RectTransform>(); rfrt.anchorMin = rfrt.anchorMax = new Vector2(1f, 0.5f);
                    rfrt.anchoredPosition = new Vector2(-64f, 0f); rfrt.sizeDelta = new Vector2(116f, 44f);
                }

                // 4. 4-SOCKET INDEPENDENT JADE GEM PANEL (ALL 4 GEMS COEXIST & LEVEL INDEPENDENTLY — ZERO OVERWRITE!)
                selItem.MigrateLegacyGem();
                var gemBox = MakeSolid(col3.transform, "GemBox", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.04f, 0.14f, 0.88f));
                gemBox.GetComponent<RectTransform>().offsetMin = new Vector2(30f, -592f); gemBox.GetComponent<RectTransform>().offsetMax = new Vector2(-30f, -464f);
                string gHdrStr = $"★ 四象妖玉槽（共 Lv.{selItem.TotalGemLevels}/20 · 四玉独立升级，互不覆盖！）";
                var gHdr = MakeText(gemBox.transform, "GH", gHdrStr, 12, TextAnchor.MiddleLeft, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                gHdr.fontStyle = FontStyle.Bold; gHdr.rectTransform.offsetMin = new Vector2(14f, -28f); gHdr.rectTransform.offsetMax = new Vector2(-12f, -4f);

                var gLegend = MakeText(gemBox.transform, "GLeg",
                    "<color=#FF7888>赤炎:攻+10/+2%</color> · <color=#66F59E>翠灵:血+65防+10</color> · <color=#D87AFF>紫电:暴1.5/伤4%</color> · <color=#6CE0FF>玄冰:蓝0.7/技2%</color>",
                    10, TextAnchor.MiddleLeft, ColIvory, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                gLegend.supportRichText = true; gLegend.rectTransform.offsetMin = new Vector2(14f, -50f); gLegend.rectTransform.offsetMax = new Vector2(-12f, -28f);
                gLegend.resizeTextForBestFit = true; gLegend.resizeTextMinSize = 8; gLegend.resizeTextMaxSize = 11;

                var gRow = new GameObject("GemRow", typeof(RectTransform)); gRow.transform.SetParent(gemBox.transform, false);
                var gRowRt = gRow.GetComponent<RectTransform>(); gRowRt.anchorMin = new Vector2(0f, 0f); gRowRt.anchorMax = new Vector2(1f, 0f);
                gRowRt.offsetMin = new Vector2(12f, 10f); gRowRt.offsetMax = new Vector2(-12f, 70f);
                var ghl = gRow.AddComponent<HorizontalLayoutGroup>(); ghl.spacing = 8f; ghl.childControlWidth = true; ghl.childControlHeight = true; ghl.childForceExpandWidth = true;
                foreach (var gd in MusouDatabase.GemList)
                {
                    var capturedGem = gd;
                    int glv = selItem.GetGemLevel(gd.type);
                    int cost = MusouSaveSystem.GetGemUpgradeCost(glv);
                    bool activeGem = glv > 0;
                    string gLbl = glv >= 5
                        ? $"{gd.name}\n★ 满Lv.5"
                        : $"{gd.name} Lv.{glv}/5\n↑ {cost}魂";
                    var gb = MakeButton(gRow.transform, gLbl, activeGem, () =>
                    {
                        if (MusouSaveSystem.TrySocketOrUpgradeGem(s, selItem, capturedGem.type, out string msg))
                        { _gm.Sfx.Play("chest", 0.72f); _gm.Hero.RefreshMaxStatsKeepRatio(false); }
                        ShowToast(msg); OpenTownModal(TownModalKind.BagForge);
                    }, 12, 56f, 2.9f);
                    var gbt = gb.GetComponentInChildren<Text>();
                    if (gbt != null) { gbt.color = glv >= 5 ? ColGold : (activeGem ? ColIvory : gd.col); gbt.resizeTextForBestFit = true; gbt.resizeTextMinSize = 9; gbt.resizeTextMaxSize = 12; }
                }

                // Forge Cost Strip + Equip/Lock/Enhance Action Buttons!
                int maxEnh = selItem.MaxEnhanceLevel;
                int sCost = MusouSaveSystem.GetForgeStoneCost(selItem);
                int soulCost = MusouSaveSystem.GetForgeSoulCost(selItem);
                bool hasBreakMat = MusouSaveSystem.GetForgeBreakthroughMat(selItem, out _, out string bmName, out int bmQty);
                string matTail = hasBreakMat ? $" + {bmName}×{bmQty}" : "";
                var fCostBg = MakeSolid(col3.transform, "FCostBg", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.12f, 0.04f, 0.08f, 0.86f));
                fCostBg.GetComponent<RectTransform>().offsetMin = new Vector2(34f, 162f); fCostBg.GetComponent<RectTransform>().offsetMax = new Vector2(-34f, 200f);
                var forgeCost = MakeText(fCostBg.transform, "FCost",
                    selItem.enhanceLevel >= maxEnh ? $"★ 已炼至本品阶上限 +{maxEnh}！（仙器+15 / 混沌鸿蒙+20） ★" : $"炼器 (+{selItem.enhanceLevel}→+{selItem.enhanceLevel + 1} / 上限+{maxEnh})：{sCost} 石 + {soulCost} 魂{matTail}",
                    12, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                forgeCost.fontStyle = FontStyle.Bold;

                var actStack = new GameObject("ActBtns", typeof(RectTransform)); actStack.transform.SetParent(col3.transform, false);
                var asrt = actStack.GetComponent<RectTransform>(); asrt.anchorMin = new Vector2(0f, 0f); asrt.anchorMax = new Vector2(1f, 0f);
                asrt.offsetMin = new Vector2(40f, 32f); asrt.offsetMax = new Vector2(-40f, 152f);
                var avl = actStack.AddComponent<VerticalLayoutGroup>(); avl.spacing = 8f; avl.childControlWidth = true; avl.childControlHeight = true; avl.childForceExpandWidth = true; avl.childForceExpandHeight = false;

                bool eqNow = MusouSaveSystem.IsEquipped(s, selItem);
                var topActRow = new GameObject("TopActRow", typeof(RectTransform)); topActRow.transform.SetParent(actStack.transform, false);
                var taLe = topActRow.AddComponent<LayoutElement>(); taLe.minHeight = 48f; taLe.preferredHeight = 48f; taLe.flexibleHeight = 0f;
                var tahl = topActRow.AddComponent<HorizontalLayoutGroup>(); tahl.spacing = 10f; tahl.childControlWidth = true; tahl.childControlHeight = true; tahl.childForceExpandWidth = true; tahl.childForceExpandHeight = false;

                if (!eqNow)
                {
                    MakeButton(topActRow.transform, "穿戴此装备", true, () =>
                    {
                        MusouSaveSystem.Equip(s, selItem); _gm.Hero.RefreshMaxStatsKeepRatio(true);
                        ShowToast($"已穿戴 {selItem.DisplayTitle}！"); OpenTownModal(TownModalKind.BagForge);
                    }, 16, 48f, 2.5f);
                }
                MakeButton(topActRow.transform, selItem.isLocked ? "🔓 解锁防误熔" : "🔒 锁定防误熔", false, () =>
                {
                    MusouSaveSystem.TryToggleItemLock(s, selItem, out string msg);
                    ShowToast(msg); OpenTownModal(TownModalKind.BagForge);
                }, 15, 48f, 2.5f);

                MakeButton(actStack.transform, selItem.enhanceLevel >= maxEnh ? $"已达上限 +{maxEnh}" : $"炼器强化 → +{selItem.enhanceLevel + 1}", eqNow, () =>
                {
                    if (MusouSaveSystem.TryEnhance(s, selItem, out string msg)) { _gm.Sfx.Play("parry"); _gm.Hero.RefreshMaxStatsKeepRatio(true); }
                    ShowToast(msg); OpenTownModal(TownModalKind.BagForge);
                }, 17, 48f, 2.5f);
            }
        }

        // --- BAG SUB-TAB 1: ENDLESS 9-TIER 3-IN-1 SYNTHESIS & BOSS MATERIAL BLUEPRINTS! ---
        private void BuildEndlessForgeSynthesisTab(Transform parent)
        {
            var s = _gm.Save;

            // LEFT 48%: 9-TIER ENDLESS 3-IN-1 SYNTHESIS LADDER (凡品→精良→秘宝→史诗→神器→仙器→圣器→混沌→鸿蒙→无限破界!)
            var left = Make9Slice(parent, "SynthCol", new Vector2(0f, 0f), new Vector2(0.48f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, 0f);
            AddMaskedBackdrop(left.transform, "Art/MusouUI/bg_forge_furnace", new Color(0.76f, 0.56f, 0.68f, 0.44f), 22f);

            var h1 = MakeText(left.transform, "H1", "无尽神兵 · 三合一升品合成（凡品→仙/圣/混沌→鸿蒙无限破界！）", 18, TextAnchor.MiddleLeft, ColGold,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h1.fontStyle = FontStyle.Bold; h1.rectTransform.offsetMin = new Vector2(34f, -64f); h1.rectTransform.offsetMax = new Vector2(-30f, -26f); AddCrispOutline(h1.gameObject, 1.3f);

            var list = new GameObject("SynthList", typeof(RectTransform)); list.transform.SetParent(left.transform, false);
            var lrt = list.GetComponent<RectTransform>(); lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(30f, 30f); lrt.offsetMax = new Vector2(-30f, -72f);
            var vl = list.AddComponent<VerticalLayoutGroup>(); vl.spacing = 7f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = true;

            for (int r = 0; r <= 8; r++)
            {
                var srcR = (ItemRarity)r;
                bool endless = (r == 8);
                var dstR = endless ? ItemRarity.Primordial : (ItemRarity)(r + 1);
                int avail = MusouSaveSystem.CountSynthesizable(s, srcR);
                int soulCost = 220 + r * 340;
                int dustCost = r >= 3 ? (r - 2) * 5 : 0;
                bool canDo = avail >= 3 && s.souls >= soulCost && s.reforgeDust >= dustCost;
                Color srcCol = MusouDatabase.GetRarityColor(srcR);
                Color dstCol = MusouDatabase.GetRarityColor(dstR);

                var row = MakeSolid(list.transform, "Syn_" + r, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(760f, 74f), new Color(0.09f, 0.04f, 0.16f, 0.88f));
                MakeSolid(row.transform, "Acc", new Vector2(0f, 0.08f), new Vector2(0f, 0.92f), new Vector2(3f, 0f), new Vector2(4f, 0f), dstCol);

                // Source & Target Jewel Frame Previews!
                var sBox = new GameObject("SB", typeof(RectTransform)); sBox.transform.SetParent(row.transform, false);
                var sbrt = sBox.GetComponent<RectTransform>(); sbrt.anchorMin = sbrt.anchorMax = new Vector2(0f, 0.5f); sbrt.anchoredPosition = new Vector2(42f, 0f); sbrt.sizeDelta = new Vector2(54f, 54f);
                sBox.AddComponent<Image>().sprite = _spRaritySlots[r];
                var sTxt = MakeText(sBox.transform, "T", "×3", 14, TextAnchor.MiddleCenter, srcCol, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); sTxt.fontStyle = FontStyle.Bold; AddCrispOutline(sTxt.gameObject, 1.3f);

                var arr = MakeText(row.transform, "A", "➔", 20, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, 0f), new Vector2(30f, 30f)); arr.fontStyle = FontStyle.Bold;

                var dBox = new GameObject("DB", typeof(RectTransform)); dBox.transform.SetParent(row.transform, false);
                var dbrt = dBox.GetComponent<RectTransform>(); dbrt.anchorMin = dbrt.anchorMax = new Vector2(0f, 0.5f); dbrt.anchoredPosition = new Vector2(130f, 0f); dbrt.sizeDelta = new Vector2(58f, 58f);
                dBox.AddComponent<Image>().sprite = _spRaritySlots[(int)dstR];
                var dTxt = MakeText(dBox.transform, "T", endless ? "破界" : MusouDatabase.GetRarityName(dstR), 12, TextAnchor.MiddleCenter, dstCol, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); dTxt.fontStyle = FontStyle.Bold; AddCrispOutline(dTxt.gameObject, 1.3f);

                string label = endless
                    ? $"3 件【鸿蒙】➔  【鸿蒙 · 无限破界 +1阶】（全属性 +22% 无上限！）"
                    : $"3 件【{MusouDatabase.GetRarityName(srcR)}】➔  1 件【{MusouDatabase.GetRarityName(dstR)}】";
                string costNote = dustCost > 0 ? $"消耗 {soulCost} 樱魂 + {dustCost} 洗炼玄砂" : $"消耗 {soulCost} 樱魂";
                var desc = MakeText(row.transform, "D", $"{label}\n<color=#B8ACC8>可用闲置未锁：{avail}/3 件  ·  {costNote}</color>",
                    13, TextAnchor.MiddleLeft, dstCol, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                desc.supportRichText = true; desc.fontStyle = FontStyle.Bold; desc.lineSpacing = 1.24f;
                desc.rectTransform.offsetMin = new Vector2(174f, 4f); desc.rectTransform.offsetMax = new Vector2(-156f, -4f);

                var btn = MakeButton(row.transform, canDo ? "立即升品!" : $"缺材料 ({avail}/3)", canDo, () =>
                {
                    if (MusouSaveSystem.TrySynthesizeThreeInOne(s, srcR, out var res, out string msg))
                    {
                        _gm.Sfx.Play("victory", 0.82f);
                        if (res != null) _selectedBagUid = res.uid;
                    }
                    ShowToast(msg); OpenTownModal(TownModalKind.BagForge);
                }, 14, 42f, 2.75f);
                var brt = btn.GetComponent<RectTransform>(); brt.anchorMin = brt.anchorMax = new Vector2(1f, 0.5f);
                brt.anchoredPosition = new Vector2(-80f, 0f); brt.sizeDelta = new Vector2(136f, 42f);
            }

            // RIGHT 52%: BOSS MATERIAL STOCK BAR + 6 SIGNATURE HIGH-TIER BLUEPRINTS!
            var right = Make9Slice(parent, "BpCol", new Vector2(0.48f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 0f); right.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(right.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.60f, 0.52f, 0.68f, 0.40f), 22f);

            var h2 = MakeText(right.transform, "H2", "Boss 圣材神兵图纸锻造（击败各关 Boss / 妖塔 / 修罗连战必掉神材！）", 18, TextAnchor.MiddleLeft, ColCyan,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h2.fontStyle = FontStyle.Bold; h2.rectTransform.offsetMin = new Vector2(34f, -64f); h2.rectTransform.offsetMax = new Vector2(-30f, -26f); AddCrispOutline(h2.gameObject, 1.3f);

            // 4 Boss Materials Inventory Strip
            var matBar = MakeSolid(right.transform, "MatBar", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.14f, 0.88f));
            matBar.GetComponent<RectTransform>().offsetMin = new Vector2(32f, -112f); matBar.GetComponent<RectTransform>().offsetMax = new Vector2(-32f, -70f);
            MakeSolid(matBar.transform, "ML", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), ColCyan);
            var matT = MakeText(matBar.transform, "MT",
                $"当前神材库存：  <color=#61C7FF>天狗雷羽 ×{s.matTengu}</color>   ·   <color=#FFAD38>炎狱鬼角 ×{s.matOni}</color>   ·   <color=#D673FF>苍穹雷核 ×{s.matThunder}</color>   ·   <color=#FF476B>妖皇血玉 ×{s.matEmperor}</color>",
                15, TextAnchor.MiddleCenter, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            matT.supportRichText = true; matT.fontStyle = FontStyle.Bold; AddCrispOutline(matT.gameObject, 1.2f);

            // 2x3 Signature Blueprint Cards Grid!
            var bpGrid = new GameObject("BpGrid", typeof(RectTransform)); bpGrid.transform.SetParent(right.transform, false);
            var bgrt = bpGrid.GetComponent<RectTransform>(); bgrt.anchorMin = Vector2.zero; bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = new Vector2(32f, 30f); bgrt.offsetMax = new Vector2(-32f, -124f);
            var gl = bpGrid.AddComponent<GridLayoutGroup>(); gl.cellSize = new Vector2(414f, 226f); gl.spacing = new Vector2(14f, 14f);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 2;

            foreach (var bp in MusouDatabase.Blueprints)
            {
                var capturedBp = bp;
                Color rc = MusouDatabase.GetRarityColor(bp.rarity);
                bool afford = s.souls >= bp.soulsCost && s.forgeStones >= bp.stonesCost
                           && s.matTengu >= bp.needTengu && s.matOni >= bp.needOni
                           && s.matThunder >= bp.needThunder && s.matEmperor >= bp.needEmperor;

                var card = MakeSolid(bpGrid.transform, "BP_" + bp.id, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(414f, 226f), new Color(0.09f, 0.04f, 0.16f, 0.90f));
                MakeSolid(card.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 3f), rc);

                var slot = new GameObject("S", typeof(RectTransform)); slot.transform.SetParent(card.transform, false);
                var srt = slot.GetComponent<RectTransform>(); srt.anchorMin = srt.anchorMax = new Vector2(0f, 1f); srt.anchoredPosition = new Vector2(54f, -58f); srt.sizeDelta = new Vector2(82f, 82f);
                slot.AddComponent<Image>().sprite = _spRaritySlots[Mathf.Clamp((int)bp.rarity, 0, 8)];
                var ico = new GameObject("I", typeof(RectTransform)); ico.transform.SetParent(slot.transform, false);
                var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = Vector2.one * 0.5f; irt.sizeDelta = new Vector2(60f, 60f);
                var im = ico.AddComponent<Image>(); im.sprite = _gm.Visuals.LoadSprite(bp.iconRes); im.preserveAspect = true;

                var nm = MakeText(card.transform, "Nm", $"【{MusouDatabase.GetRarityName(bp.rarity)}】{bp.name}", 16, TextAnchor.MiddleLeft, rc,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                nm.fontStyle = FontStyle.Bold; nm.rectTransform.offsetMin = new Vector2(106f, -44f); nm.rectTransform.offsetMax = new Vector2(-12f, -14f); AddCrispOutline(nm.gameObject, 1.2f);

                var ds = MakeText(card.transform, "Ds", bp.desc, 12, TextAnchor.UpperLeft, ColIvory, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                ds.horizontalOverflow = HorizontalWrapMode.Wrap; ds.lineSpacing = 1.24f;
                ds.rectTransform.offsetMin = new Vector2(106f, -104f); ds.rectTransform.offsetMax = new Vector2(-12f, -46f);

                var matsNeeded = new List<string>();
                if (bp.needTengu > 0) matsNeeded.Add($"雷羽×{bp.needTengu}");
                if (bp.needOni > 0) matsNeeded.Add($"鬼角×{bp.needOni}");
                if (bp.needThunder > 0) matsNeeded.Add($"雷核×{bp.needThunder}");
                if (bp.needEmperor > 0) matsNeeded.Add($"血玉×{bp.needEmperor}");
                matsNeeded.Add($"石×{bp.stonesCost}"); matsNeeded.Add($"魂×{bp.soulsCost}");

                var reqT = MakeText(card.transform, "Req", "配方：" + string.Join(" + ", matsNeeded), 12, TextAnchor.MiddleLeft, afford ? ColGreen : ColGold,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
                reqT.fontStyle = FontStyle.Bold; reqT.rectTransform.offsetMin = new Vector2(16f, 64f); reqT.rectTransform.offsetMax = new Vector2(-16f, 94f);

                var cBtn = MakeButton(card.transform, afford ? $"★ 立即锻造【{MusouDatabase.GetRarityName(bp.rarity)}】 ★" : "神材 / 资源不足", afford, () =>
                {
                    if (MusouSaveSystem.TryCraftBlueprint(s, capturedBp, out var crafted, out string msg))
                    {
                        _gm.Sfx.Play("victory", 0.88f);
                        if (crafted != null) _selectedBagUid = crafted.uid;
                    }
                    ShowToast(msg); OpenTownModal(TownModalKind.BagForge);
                }, 15, 42f, 2.65f);
                var cbrt = cBtn.GetComponent<RectTransform>(); cbrt.anchorMin = new Vector2(0f, 0f); cbrt.anchorMax = new Vector2(1f, 0f);
                cbrt.offsetMin = new Vector2(18f, 14f); cbrt.offsetMax = new Vector2(-18f, 56f);
            }
        }

        // --- BAG SUB-TAB 2: TRANSMOG WARDROBE ("外观幻化衣橱" — DECOUPLED STATS & COSMETICS!) ---
        private void BuildTransmogWardrobeTab(Transform parent)
        {
            var s = _gm.Save;

            // LEFT 34%: Live Yukine Transmog Preview Card!
            var left = Make9Slice(parent, "TmPrev", new Vector2(0f, 0f), new Vector2(0.34f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, 0f);
            AddMaskedBackdrop(left.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.80f, 0.66f, 0.78f, 0.50f), 22f);

            var h0 = MakeText(left.transform, "H0", "✿  幻化外观预览（只改颜值 · 不损属性！）", 18, TextAnchor.MiddleCenter, ColGold,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h0.fontStyle = FontStyle.Bold; h0.rectTransform.offsetMin = new Vector2(24f, -72f); h0.rectTransform.offsetMax = new Vector2(-24f, -28f); AddCrispOutline(h0.gameObject, 1.3f);

            SpawnSunburst(left.transform, new Vector2(0f, 46f), 380f, new Color(1f, 0.72f, 0.88f, 0.56f), 14f);
            if (_spPaperDoll != null)
            {
                var pd = new GameObject("TmDoll", typeof(RectTransform)); pd.transform.SetParent(left.transform, false);
                var pdrt = pd.GetComponent<RectTransform>(); pdrt.anchorMin = pdrt.anchorMax = new Vector2(0.5f, 0.54f); pdrt.sizeDelta = new Vector2(360f, 520f);
                var pdi = pd.AddComponent<Image>(); pdi.sprite = _spPaperDoll; pdi.preserveAspect = true;
            }

            string curWpName = string.IsNullOrEmpty(s.transmogWeaponSkin) ? "跟随当前装备" : s.transmogWeaponSkin;
            string curArName = string.IsNullOrEmpty(s.transmogArmorSkin) ? "跟随当前装备" : s.transmogArmorSkin;
            foreach (var w in MusouDatabase.WeaponSkins) if (w.key == s.transmogWeaponSkin) curWpName = w.name;
            foreach (var a in MusouDatabase.ArmorSkins) if (a.key == s.transmogArmorSkin) curArName = a.name;

            var statusBox = MakeSolid(left.transform, "TmSt", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.04f, 0.16f, 0.88f));
            statusBox.GetComponent<RectTransform>().offsetMin = new Vector2(32f, 102f); statusBox.GetComponent<RectTransform>().offsetMax = new Vector2(-32f, 184f);
            var stt = MakeText(statusBox.transform, "T", $"当前幻化太刀：<color=#F6D17A>{curWpName}</color>\n当前幻化羽织：<color=#FF9CC8>{curArName}</color>\n（凡曾获得的装备造型均永久免费收录！）",
                14, TextAnchor.MiddleCenter, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            stt.supportRichText = true; stt.lineSpacing = 1.30f;

            var rstBtn = MakeButton(left.transform, "一键还原为跟随当前穿戴装备", false, () =>
            {
                s.transmogWeaponSkin = ""; s.transmogArmorSkin = ""; s.transmogEarSkin = "";
                MusouSaveSystem.Save(s); _gm.Hero.ApplyEquipmentSkins(); RefreshMainTownHUD();
                ShowToast("已还原外观为跟随当前穿戴装备！"); OpenTownModal(TownModalKind.BagForge);
            }, 16, 48f, 2.5f);
            var rbrt = rstBtn.GetComponent<RectTransform>(); rbrt.anchorMin = new Vector2(0f, 0f); rbrt.anchorMax = new Vector2(1f, 0f);
            rbrt.offsetMin = new Vector2(36f, 36f); rbrt.offsetMax = new Vector2(-36f, 84f);

            // RIGHT 66%: WEAPON SKINS (Top Half) + ARMOR OUTFIT SKINS (Bottom Half)!
            var right = Make9Slice(parent, "TmList", new Vector2(0.34f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 0f); right.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var hWp = MakeText(right.transform, "HWp", "太刀幻化衣橱（点击即刻锁定实时 Spine 武器造型）", 19, TextAnchor.MiddleLeft, ColGold,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            hWp.fontStyle = FontStyle.Bold; hWp.rectTransform.offsetMin = new Vector2(36f, -68f); hWp.rectTransform.offsetMax = new Vector2(-32f, -30f); AddCrispOutline(hWp.gameObject, 1.3f);

            var wpGrid = new GameObject("WpSkinGrid", typeof(RectTransform)); wpGrid.transform.SetParent(right.transform, false);
            var wgrt = wpGrid.GetComponent<RectTransform>(); wgrt.anchorMin = new Vector2(0f, 0.52f); wgrt.anchorMax = new Vector2(1f, 1f);
            wgrt.offsetMin = new Vector2(36f, 12f); wgrt.offsetMax = new Vector2(-36f, -78f);
            var wgl = wpGrid.AddComponent<GridLayoutGroup>(); wgl.cellSize = new Vector2(340f, 152f); wgl.spacing = new Vector2(14f, 14f);
            wgl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; wgl.constraintCount = 3;

            foreach (var sk in MusouDatabase.WeaponSkins)
            {
                var cap = sk;
                bool unlocked = string.IsNullOrEmpty(sk.key) || s.unlockedWeaponSkins.Contains(sk.key);
                bool active = s.transmogWeaponSkin == sk.key;
                BuildTransmogSkinCard(wpGrid.transform, sk.name, sk.iconRes, unlocked, active, () =>
                {
                    if (!unlocked) { ShowToast($"尚未收录【{cap.name}】，获取过对应太刀后自动解锁！"); return; }
                    s.transmogWeaponSkin = cap.key; MusouSaveSystem.Save(s); _gm.Hero.ApplyEquipmentSkins();
                    _gm.Sfx.Play("parry", 0.6f); ShowToast($"太刀外观已幻化为【{cap.name}】！"); OpenTownModal(TownModalKind.BagForge);
                });
            }

            var hAr = MakeText(right.transform, "HAr", "羽织礼装幻化衣橱（同步切换实机 Spine 礼装、兽耳与头像！）", 19, TextAnchor.MiddleLeft, ColSakura,
                new Vector2(0f, 0.50f), new Vector2(1f, 0.50f), new Vector2(0f, -14f), new Vector2(0f, 36f));
            hAr.fontStyle = FontStyle.Bold; hAr.rectTransform.offsetMin = new Vector2(36f, -32f); hAr.rectTransform.offsetMax = new Vector2(-32f, 4f); AddCrispOutline(hAr.gameObject, 1.3f);

            var arGrid = new GameObject("ArSkinGrid", typeof(RectTransform)); arGrid.transform.SetParent(right.transform, false);
            var agrt = arGrid.GetComponent<RectTransform>(); agrt.anchorMin = new Vector2(0f, 0f); agrt.anchorMax = new Vector2(1f, 0.48f);
            agrt.offsetMin = new Vector2(36f, 32f); agrt.offsetMax = new Vector2(-36f, -34f);
            var agl = arGrid.AddComponent<GridLayoutGroup>(); agl.cellSize = new Vector2(340f, 152f); agl.spacing = new Vector2(14f, 14f);
            agl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; agl.constraintCount = 3;

            foreach (var sk in MusouDatabase.ArmorSkins)
            {
                var cap = sk;
                bool unlocked = string.IsNullOrEmpty(sk.key) || s.unlockedArmorSkins.Contains(sk.key);
                bool active = s.transmogArmorSkin == sk.key;
                BuildTransmogSkinCard(arGrid.transform, sk.name, sk.iconRes, unlocked, active, () =>
                {
                    if (!unlocked) { ShowToast($"尚未收录【{cap.name}】，获取过对应羽织后自动解锁！"); return; }
                    s.transmogArmorSkin = cap.key; s.transmogEarSkin = cap.earKey;
                    MusouSaveSystem.Save(s); _gm.Hero.ApplyEquipmentSkins(); RefreshMainTownHUD();
                    _gm.Sfx.Play("parry", 0.6f); ShowToast($"服饰外观已幻化为【{cap.name}】！"); OpenTownModal(TownModalKind.BagForge);
                });
            }
        }

        private void BuildTransmogSkinCard(Transform parent, string title, string iconRes, bool unlocked, bool active, Action onClick)
        {
            var card = MakeSolid(parent, "TmC_" + title, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(340f, 152f),
                active ? new Color(0.22f, 0.08f, 0.22f, 0.94f) : new Color(0.09f, 0.05f, 0.16f, 0.88f));
            MakeSolid(card.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 3f), active ? ColGold : (unlocked ? ColCyan : ColMuted));

            var slot = new GameObject("S", typeof(RectTransform)); slot.transform.SetParent(card.transform, false);
            var srt = slot.GetComponent<RectTransform>(); srt.anchorMin = srt.anchorMax = new Vector2(0f, 0.5f); srt.anchoredPosition = new Vector2(58f, 0f); srt.sizeDelta = new Vector2(88f, 88f);
            slot.AddComponent<Image>().sprite = _spRaritySlots[active ? 5 : (unlocked ? 2 : 0)];
            var ico = new GameObject("I", typeof(RectTransform)); ico.transform.SetParent(slot.transform, false);
            var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = Vector2.one * 0.5f; irt.sizeDelta = new Vector2(64f, 64f);
            var im = ico.AddComponent<Image>(); im.sprite = _gm.Visuals.LoadSprite(iconRes); im.preserveAspect = true;
            if (!unlocked) im.color = new Color(0.40f, 0.38f, 0.46f, 0.78f);

            var nm = MakeText(card.transform, "Nm", title, 17, TextAnchor.MiddleLeft, active ? ColGold : (unlocked ? ColIvory : ColMuted),
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            nm.fontStyle = FontStyle.Bold; nm.rectTransform.offsetMin = new Vector2(114f, -52f); nm.rectTransform.offsetMax = new Vector2(-12f, -18f); AddCrispOutline(nm.gameObject, 1.2f);

            var btn = MakeButton(card.transform, active ? "★ 当前幻化中" : (unlocked ? "使用此外观" : "未收录造型"), active, onClick, 14, 42f, 2.75f);
            var brt = btn.GetComponent<RectTransform>(); brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f);
            brt.offsetMin = new Vector2(114f, 24f); brt.offsetMax = new Vector2(-18f, 66f);
        }

        // --- BAG SUB-TAB 3: FULL 14-STAT ARPG CHARACTER SHEET & ACTIVE LEGENDARY PASSIVES! ---
        private void BuildStatBreakdownTab(Transform parent)
        {
            var s = _gm.Save;
            var st = MusouSaveSystem.ComputeHeroStats(s);
            var bd = st.Breakdown;
            var cls = MusouDatabase.GetJobClass(s.activeClassId);

            var win = Make9Slice(parent, "StatBdWin", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 1.5f);
            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.62f, 0.54f, 0.72f, 0.42f), 24f);

            var topSum = MakeSolid(win.transform, "TopSum", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.46f, 0.08f, 0.18f, 0.90f));
            topSum.GetComponent<RectTransform>().offsetMin = new Vector2(36f, -98f); topSum.GetComponent<RectTransform>().offsetMax = new Vector2(-36f, -32f);
            var topT = MakeText(topSum.transform, "T",
                $"★  星见·雪音  Lv.{s.level}  ·  流派【{cls.name}】  ·  综合总战力 {st.CombatPower}  ·  14 项全维战斗属性  ★",
                24, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            topT.fontStyle = FontStyle.Bold; AddCrispOutline(topT.gameObject, 1.6f);

            var cols = new GameObject("BdCols", typeof(RectTransform)); cols.transform.SetParent(win.transform, false);
            var crt = cols.GetComponent<RectTransform>(); crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
            crt.offsetMin = new Vector2(36f, 34f); crt.offsetMax = new Vector2(-36f, -110f);
            var hl = cols.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 16f;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            BuildStatBreakdownColumn(cols.transform, "基础攻防与生存面板", ColGold, new[]
            {
                ("总攻击力（含装备/副词条%）", $"{st.Atk}"),
                ("总护甲防御（减伤上限 60%）", $"{st.Def}  (-{Mathf.RoundToInt(st.DefReductionPct * 100f)}%伤)"),
                ("生命上限（含套装/修罗加成）", $"{Mathf.RoundToInt(st.MaxHp)}"),
                ("灵力上限 / 每秒回蓝", $"{Mathf.RoundToInt(st.MaxMp)}  /  {st.MpRegen:F1}/s"),
                ("身法闪避率（上限 42%）", $"{st.DodgePct * 100f:F1}%"),
                ("全攻击吸血续航", $"{st.LifestealPct * 100f:F1}%"),
                ("灵宠 + 图鉴 + 修炼攻击", $"+{bd.PetAtk + bd.BestiaryAtk + bd.CultAtk}"),
            });
            BuildStatBreakdownColumn(cols.transform, "爆发、破甲与终伤输出", ColCrimson, new[]
            {
                ("会心暴击率（上限 95%）", $"{st.CritRate * 100f:F1}%"),
                ("暴击伤害倍率", $"{Mathf.RoundToInt(st.CritDmgMult * 100f)}%"),
                ("破甲穿透（无视 Boss 护甲）", $"{st.ArmorPenPct * 100f:F1}%"),
                ("主动绝学增伤倍率", $"{Mathf.RoundToInt(st.SkillDmgMult * 100f)}%"),
                ("最终伤害总倍率", $"{Mathf.RoundToInt(st.FinalDmgMult * 100f)}%"),
                ("Boss 破防削韧效率", $"{Mathf.RoundToInt(st.StaggerDmgMult * 100f)}%"),
                ("技能冷却缩减（上限 62%）", $"-{Mathf.RoundToInt((1f - st.CdMult) * 100f)}%"),
            });

            // Col 3: Farm Luck, Active Set, & Live Equipped Legendary Combat Passives!
            var col3 = MakeSolid(cols.transform, "Col_Passives", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(540f, 680f), new Color(0.08f, 0.04f, 0.15f, 0.88f));
            MakeSolid(col3.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 4f), ColCyan);
            var h3 = MakeText(col3.transform, "H", "福缘羁绊 & 当前激活传奇神通", 20, TextAnchor.MiddleCenter, ColCyan, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h3.fontStyle = FontStyle.Bold; h3.rectTransform.offsetMin = new Vector2(16f, -60f); h3.rectTransform.offsetMax = new Vector2(-16f, -12f); AddCrispOutline(h3.gameObject, 1.3f);

            var pList = new GameObject("PL", typeof(RectTransform)); pList.transform.SetParent(col3.transform, false);
            var plrt = pList.GetComponent<RectTransform>(); plrt.anchorMin = Vector2.zero; plrt.anchorMax = Vector2.one;
            plrt.offsetMin = new Vector2(20f, 20f); plrt.offsetMax = new Vector2(-20f, -68f);
            var pvl = pList.AddComponent<VerticalLayoutGroup>(); pvl.spacing = 10f;
            pvl.childControlWidth = true; pvl.childControlHeight = true; pvl.childForceExpandWidth = true; pvl.childForceExpandHeight = false;

            // Compact Utility Summary Row (Luck + Set)
            var uBox = MakeSolid(pList.transform, "UB", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(480f, 82f), new Color(0.12f, 0.07f, 0.22f, 0.88f));
            var uLe = uBox.AddComponent<LayoutElement>(); uLe.minHeight = 82f; uLe.preferredHeight = 82f; uLe.flexibleHeight = 0f;
            MakeSolid(uBox.transform, "B", new Vector2(0f, 0.12f), new Vector2(0f, 0.88f), new Vector2(4f, 0f), new Vector2(4f, 0f), ColGold);
            var uT = MakeText(uBox.transform, "UT",
                $"<color=#F6D17A>聚灵福缘（樱魂/经验获取）：</color>+{Mathf.RoundToInt((st.SoulLuckMult - 1f) * 100f)}%\n" +
                $"<color=#61C7FF>当前 2 件套羁绊：</color>{(string.IsNullOrEmpty(st.ActiveSetName) ? "未激活" : $"{st.ActiveSetName} · {st.ActiveSetDesc}")}",
                14, TextAnchor.MiddleLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            uT.supportRichText = true; uT.fontStyle = FontStyle.Bold; uT.lineSpacing = 1.32f; uT.rectTransform.offsetMin = new Vector2(18f, 4f); uT.rectTransform.offsetMax = new Vector2(-12f, -4f);

            // List every Active Legendary Combat Passive equipped across all 4 slots (with rolled potency!)
            if (st.ActiveAffixIds != null && st.ActiveAffixIds.Count > 0)
            {
                for (int ai = 0; ai < st.ActiveAffixIds.Count; ai++)
                {
                    string aid = st.ActiveAffixIds[ai];
                    float aRoll = (st.ActiveAffixRolls != null && ai < st.ActiveAffixRolls.Count) ? st.ActiveAffixRolls[ai] : 1f;
                    int aGrade = (st.ActiveAffixGrades != null && ai < st.ActiveAffixGrades.Count) ? st.ActiveAffixGrades[ai] : 1;
                    var af = MusouDatabase.GetAffix(aid);
                    if (!af.HasValue) continue;
                    var aCard = MakeSolid(pList.transform, "PA_" + aid, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(480f, 94f), new Color(0.12f, 0.05f, 0.20f, 0.90f));
                    var aLe = aCard.AddComponent<LayoutElement>(); aLe.minHeight = 94f; aLe.preferredHeight = 94f; aLe.flexibleHeight = 0f;
                    MakeSolid(aCard.transform, "B", new Vector2(0f, 0.08f), new Vector2(0f, 0.92f), new Vector2(4f, 0f), new Vector2(5f, 0f), af.Value.col);
                    string grTag = MusouDatabase.GetRollGradeTag(aGrade);
                    var aT = MakeText(aCard.transform, "AT", $"★ 激活神通 · 【{af.Value.tag}】[{grTag} {Mathf.RoundToInt(aRoll * 100f)}%]\n<color=#E8E2F4>{MusouDatabase.FormatAffixDesc(aid, aRoll)}</color>",
                        14, TextAnchor.MiddleLeft, af.Value.col, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    aT.supportRichText = true; aT.fontStyle = FontStyle.Bold; aT.horizontalOverflow = HorizontalWrapMode.Wrap; aT.lineSpacing = 1.30f;
                    aT.rectTransform.offsetMin = new Vector2(18f, 6f); aT.rectTransform.offsetMax = new Vector2(-14f, -6f);
                }
            }
            else
            {
                var emptyA = MakeSolid(pList.transform, "NoA", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(480f, 80f), new Color(0.10f, 0.06f, 0.16f, 0.78f));
                emptyA.AddComponent<LayoutElement>().preferredHeight = 80f;
                MakeText(emptyA.transform, "T", "穿戴【秘宝】以上装备即可激活最多 4 条专属传奇战斗神通！", 14, TextAnchor.MiddleCenter, ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
        }

        private void BuildStatBreakdownColumn(Transform parent, string header, Color col, (string k, string v)[] rows)
        {
            var colBox = MakeSolid(parent, "Col_" + header, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(540f, 680f), new Color(0.08f, 0.04f, 0.15f, 0.88f));
            MakeSolid(colBox.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 4f), col);
            var h = MakeText(colBox.transform, "H", header, 21, TextAnchor.MiddleCenter, col, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h.fontStyle = FontStyle.Bold; h.rectTransform.offsetMin = new Vector2(16f, -64f); h.rectTransform.offsetMax = new Vector2(-16f, -14f); AddCrispOutline(h.gameObject, 1.3f);

            var list = new GameObject("L", typeof(RectTransform)); list.transform.SetParent(colBox.transform, false);
            var lrt = list.GetComponent<RectTransform>(); lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(22f, 24f); lrt.offsetMax = new Vector2(-22f, -74f);
            var vl = list.AddComponent<VerticalLayoutGroup>(); vl.spacing = 12f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = true;

            foreach (var r in rows)
            {
                var row = MakeSolid(list.transform, "R_" + r.k, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(480f, 80f), new Color(0.13f, 0.07f, 0.22f, 0.86f));
                MakeSolid(row.transform, "B", new Vector2(0f, 0.16f), new Vector2(0f, 0.84f), new Vector2(5f, 0f), new Vector2(4f, 0f), col);
                var kl = MakeText(row.transform, "K", r.k, 17, TextAnchor.MiddleLeft, ColIvory, new Vector2(0f, 0f), new Vector2(0.66f, 1f), Vector2.zero, Vector2.zero);
                kl.rectTransform.offsetMin = new Vector2(20f, 0f);
                var vlT = MakeText(row.transform, "V", r.v, 20, TextAnchor.MiddleRight, col, new Vector2(0.55f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                vlT.fontStyle = FontStyle.Bold; vlT.rectTransform.offsetMax = new Vector2(-20f, 0f); AddCrispOutline(vlT.gameObject, 1.2f);
            }
        }

        private GameObject CreateJewelSlotCell(Transform parent, EquipItem item, bool isSelected, bool showEquipTag, float slotSize, string emptyHint, Action onClick)
        {
            var go = new GameObject(item != null ? ("Slot_" + item.uid) : "Slot_Empty", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(slotSize, slotSize);

            int rIdx = item != null ? Mathf.Clamp((int)item.rarity, 0, 8) : 0;
            var bg = go.AddComponent<Image>();
            bg.sprite = _spRaritySlots[rIdx] != null ? _spRaritySlots[rIdx] : _spPanel9;
            bg.color = item != null ? Color.white : new Color(0.55f, 0.50f, 0.65f, 0.42f);

            if (onClick != null)
            {
                var btn = go.AddComponent<Button>(); btn.targetGraphic = bg;
                var cb = btn.colors; cb.highlightedColor = new Color(1.18f, 1.12f, 1.06f, 1f); btn.colors = cb;
                btn.onClick.AddListener(() => { _gm.Sfx.Play("soul", 0.35f); onClick(); });
            }

            if (isSelected)
            {
                // Crisp luminous golden outer highlight ring!
                var selRing = MakeSolid(go.transform, "SelGlow", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 0.88f, 0.35f, 0.28f));
                selRing.GetComponent<RectTransform>().offsetMin = new Vector2(-4f, -4f); selRing.GetComponent<RectTransform>().offsetMax = new Vector2(4f, 4f);
                selRing.GetComponent<Image>().raycastTarget = false;
            }

            if (item != null)
            {
                var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(go.transform, false);
                var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = Vector2.one * 0.5f;
                irt.sizeDelta = new Vector2(slotSize * 0.72f, slotSize * 0.72f);
                var ii = ico.AddComponent<Image>(); ii.sprite = _gm.Visuals.LoadSprite(item.iconRes); ii.preserveAspect = true; ii.raycastTarget = false;

                if (item.enhanceLevel > 0)
                {
                    var enhBg = MakeSolid(go.transform, "Enh", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -16f), new Vector2(36f, 22f), new Color(0.08f, 0.04f, 0.10f, 0.86f));
                    var et = MakeText(enhBg.transform, "T", $"+{item.enhanceLevel}", 13, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    et.fontStyle = FontStyle.Bold;
                }
                if (showEquipTag && MusouSaveSystem.IsEquipped(_gm.Save, item))
                {
                    var eqBg = MakeSolid(go.transform, "EqTag", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(40f, 20f), new Color(0.84f, 0.14f, 0.24f, 0.94f));
                    var eqt = MakeText(eqBg.transform, "T", "已穿", 11, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    eqt.fontStyle = FontStyle.Bold;
                }
                if (item.isLocked)
                {
                    var lkBg = MakeSolid(go.transform, "LkTag", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 36f), new Vector2(26f, 22f), new Color(0.16f, 0.10f, 0.04f, 0.94f));
                    var lkt = MakeText(lkBg.transform, "T", "锁", 12, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    lkt.fontStyle = FontStyle.Bold; lkt.raycastTarget = false;
                }
                if (item.ascensionTier > 0)
                {
                    var asBg = MakeSolid(go.transform, "AscTag", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 36f), new Vector2(40f, 20f), new Color(0.56f, 0.10f, 0.42f, 0.95f));
                    var ast = MakeText(asBg.transform, "T", $"破{item.ascensionTier}", 11, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    ast.fontStyle = FontStyle.Bold; ast.raycastTarget = false;
                }
                // Compact rarity/power footer strip inside square slot
                var bot = MakeSolid(go.transform, "Bot", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.02f, 0.09f, 0.76f));
                bot.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 7f); bot.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, 26f);
                var bt = MakeText(bot.transform, "T", $"战 {item.GetPowerScore()}", 12, TextAnchor.MiddleCenter, MusouDatabase.GetRarityColor(item.rarity), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                bt.fontStyle = FontStyle.Bold;
            }
            else if (!string.IsNullOrEmpty(emptyHint))
            {
                var et = MakeText(go.transform, "Empty", emptyHint, 14, TextAnchor.MiddleCenter, new Color(0.75f, 0.70f, 0.85f, 0.55f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                et.fontStyle = FontStyle.Bold;
            }
            return go;
        }

        private void MakeStatChip(Transform parent, string label, string val, Color valCol)
        {
            var chip = MakeSolid(parent, "Chip_" + label, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(236f, 50f), new Color(0.08f, 0.04f, 0.14f, 0.82f));
            var bar = MakeSolid(chip.transform, "Bar", new Vector2(0f, 0.16f), new Vector2(0f, 0.84f), new Vector2(6f, 0f), new Vector2(4f, 0f), valCol);
            var l = MakeText(chip.transform, "L", label, 15, TextAnchor.MiddleLeft, ColMuted, new Vector2(0f, 0f), new Vector2(0.55f, 1f), Vector2.zero, Vector2.zero);
            l.rectTransform.offsetMin = new Vector2(18f, 0f); l.rectTransform.offsetMax = Vector2.zero;
            var v = MakeText(chip.transform, "V", val, 18, TextAnchor.MiddleRight, valCol, new Vector2(0.45f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            v.fontStyle = FontStyle.Bold; v.rectTransform.offsetMin = Vector2.zero; v.rectTransform.offsetMax = new Vector2(-14f, 0f);
            AddCrispOutline(v.gameObject, 1.1f);
        }

        // --- MODAL 3: JOB CLASS ADVANCEMENT + 12-SKILL INTERCHANGEABLE LOADOUT + CULTIVATION! ---
        private void BuildSkillsModal(Transform parent)
        {
            var s = _gm.Save;

            // ===== TOP STRIP (height 236px): 3 JOB CLASS ADVANCEMENT BRANCH CARDS =====
            var classStrip = new GameObject("JobClassStrip", typeof(RectTransform));
            classStrip.transform.SetParent(parent, false);
            var csrt = classStrip.GetComponent<RectTransform>();
            csrt.anchorMin = new Vector2(0f, 1f); csrt.anchorMax = new Vector2(1f, 1f);
            csrt.offsetMin = new Vector2(0f, -236f); csrt.offsetMax = Vector2.zero;
            var cshl = classStrip.AddComponent<HorizontalLayoutGroup>();
            cshl.spacing = 14f; cshl.childControlWidth = true; cshl.childControlHeight = true;
            cshl.childForceExpandWidth = true; cshl.childForceExpandHeight = true;

            foreach (var cls in MusouDatabase.JobClasses)
            {
                var capturedCls = cls;
                bool unlocked = MusouSaveSystem.IsClassUnlocked(s, cls.id);
                bool isActive = s.activeClassId == cls.id;

                var card = Make9Slice(classStrip.transform, "Class_" + cls.id, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(580f, 236f), 1.65f);
                Color bgTint = isActive
                    ? new Color(Mathf.Lerp(0.55f, cls.themeCol.r, 0.35f), Mathf.Lerp(0.45f, cls.themeCol.g, 0.35f), Mathf.Lerp(0.55f, cls.themeCol.b, 0.35f), 0.52f)
                    : new Color(0.44f, 0.38f, 0.54f, 0.36f);
                AddMaskedBackdrop(card.transform, "Art/MusouUI/bg_talisman_sanctuary", bgTint, 20f);

                // Colored top accent bar
                var topLine = MakeSolid(card.transform, "TopAcc", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, cls.themeCol);
                topLine.GetComponent<RectTransform>().offsetMin = new Vector2(24f, -25f); topLine.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -21f);

                // Left Class Medallion Jewel + Active Sunburst
                if (isActive)
                    SpawnSunburst(card.transform, new Vector2(-216f, 22f), 146f, new Color(cls.themeCol.r, cls.themeCol.g, cls.themeCol.b, 0.85f), 22f);

                var badgeSlot = new GameObject("ClsBadge", typeof(RectTransform)); badgeSlot.transform.SetParent(card.transform, false);
                var bsrt = badgeSlot.GetComponent<RectTransform>(); bsrt.anchorMin = bsrt.anchorMax = new Vector2(0f, 0.5f);
                bsrt.anchoredPosition = new Vector2(76f, 22f); bsrt.sizeDelta = new Vector2(92f, 92f);
                var bSlotImg = badgeSlot.AddComponent<Image>();
                bSlotImg.sprite = _spRaritySlots[isActive ? 4 : (unlocked ? 3 : 0)];
                var bIco = new GameObject("Ico", typeof(RectTransform)); bIco.transform.SetParent(badgeSlot.transform, false);
                var birt = bIco.GetComponent<RectTransform>(); birt.anchorMin = birt.anchorMax = Vector2.one * 0.5f; birt.sizeDelta = new Vector2(70f, 70f);
                var bim = bIco.AddComponent<Image>(); bim.sprite = _gm.Visuals.LoadSprite(cls.badgeIconRes); bim.preserveAspect = true;
                if (!unlocked) bim.color = new Color(0.55f, 0.52f, 0.62f, 0.88f);

                var stPill = MakeSolid(card.transform, "StPill", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(76f, -38f), new Vector2(94f, 22f),
                    isActive ? new Color(0.76f, 0.14f, 0.26f, 0.96f) : (unlocked ? new Color(0.10f, 0.34f, 0.24f, 0.92f) : new Color(0.14f, 0.10f, 0.20f, 0.92f)));
                var stTxt = MakeText(stPill.transform, "T", isActive ? "★ 当前流派" : (unlocked ? "✓ 已解锁" : "未转职"), 12, TextAnchor.MiddleCenter,
                    isActive ? ColGold : (unlocked ? ColGreen : ColMuted), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                stTxt.fontStyle = FontStyle.Bold; AddCrispOutline(stTxt.gameObject, 1.0f);

                // Right Name, Subtitle & Passive Aura Box
                var cName = MakeText(card.transform, "CNm", cls.name, 24, TextAnchor.MiddleLeft, cls.themeCol, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                cName.fontStyle = FontStyle.Bold; cName.rectTransform.offsetMin = new Vector2(138f, -66f); cName.rectTransform.offsetMax = new Vector2(-180f, -28f);
                AddCrispOutline(cName.gameObject, 1.5f);

                var cSub = MakeText(card.transform, "CSub", cls.title, 13, TextAnchor.MiddleRight, ColIvory, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                cSub.fontStyle = FontStyle.Bold; cSub.rectTransform.offsetMin = new Vector2(250f, -64f); cSub.rectTransform.offsetMax = new Vector2(-28f, -30f);
                AddCrispOutline(cSub.gameObject, 1.1f);

                var pasBox = MakeSolid(card.transform, "PasBox", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.12f, 0.84f));
                pasBox.GetComponent<RectTransform>().offsetMin = new Vector2(138f, -158f); pasBox.GetComponent<RectTransform>().offsetMax = new Vector2(-26f, -72f);
                MakeSolid(pasBox.transform, "PL", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 0f), new Vector2(4f, 0f), cls.themeCol);
                var pasT = MakeText(pasBox.transform, "PT", $"<color=#F6D17A>{cls.passiveTitle}</color>\n{cls.passiveDesc}", 13, TextAnchor.MiddleLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                pasT.supportRichText = true; pasT.horizontalOverflow = HorizontalWrapMode.Wrap; pasT.lineSpacing = 1.32f;
                pasT.rectTransform.offsetMin = new Vector2(14f, 4f); pasT.rectTransform.offsetMax = new Vector2(-10f, -4f);

                // Bottom Fixed-Height Class Action Button (Enforces Milestone Gate + 悟道残卷 + 樱魂!)
                bool gateOk = MusouSaveSystem.MeetsClassMilestoneGate(s, cls);
                bool canUnlockCls = gateOk && s.masteryScrolls >= cls.unlockScrolls && s.souls >= cls.unlockSouls;
                string btnLabel = isActive ? $"★ 当前激活 · 一键重配【{cls.name}】4 绝学"
                                : (unlocked ? $"自由切换至【{cls.name}】并装配全套绝学 ▶"
                                : (!gateOk ? $"🔒 {cls.unlockGateDesc}"
                                           : $"转职【{cls.name}】（{cls.unlockScrolls}残卷 + {cls.unlockSouls}魂）"));
                bool highlightBtn = isActive || (!unlocked && canUnlockCls);
                var cBtn = MakeButton(card.transform, btnLabel, highlightBtn, () =>
                {
                    if (MusouSaveSystem.TryUnlockOrSwitchClass(s, capturedCls.id, applyPresetSkills: true, out string msg))
                    {
                        _gm.Sfx.Play("victory", 0.72f);
                        _gm.Hero.RefreshMaxStatsKeepRatio(true);
                        SyncCombatSkillDock();
                    }
                    ShowToast(msg);
                    OpenTownModal(TownModalKind.Skills);
                }, 14, 44f, 2.65f);
                var cbrt = cBtn.GetComponent<RectTransform>();
                cbrt.anchorMin = new Vector2(0f, 0f); cbrt.anchorMax = new Vector2(1f, 0f);
                cbrt.offsetMin = new Vector2(28f, 22f); cbrt.offsetMax = new Vector2(-28f, 66f);
            }

            // ===== BOTTOM AREA: LEFT 64% INTERCHANGEABLE 4-SLOT LOADOUT + RIGHT 36% CULTIVATION =====
            var lowerHost = new GameObject("SkillsLowerArea", typeof(RectTransform));
            lowerHost.transform.SetParent(parent, false);
            var lhrt = lowerHost.GetComponent<RectTransform>();
            lhrt.anchorMin = Vector2.zero; lhrt.anchorMax = Vector2.one;
            lhrt.offsetMin = Vector2.zero; lhrt.offsetMax = new Vector2(0f, -246f);

            // --- LEFT 64%: 4 INTERCHANGEABLE SKILL SLOTS [U] [I] [O] [H] ---
            var left = Make9Slice(lowerHost.transform, "SkillsCol", new Vector2(0f, 0f), new Vector2(0.64f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, 0f);
            AddMaskedBackdrop(left.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.58f, 0.46f, 0.58f, 0.38f), 22f);

            var h1 = MakeText(left.transform, "H1", "绝学自由混搭装配（点击图标任意替换 [U][I][O][H] 技能 · 槽位等级全流派通用！）", 18, TextAnchor.MiddleLeft, ColGold,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h1.fontStyle = FontStyle.Bold; h1.rectTransform.offsetMin = new Vector2(36f, -64f); h1.rectTransform.offsetMax = new Vector2(-32f, -28f);
            AddCrispOutline(h1.gameObject, 1.3f);

            var slist = new GameObject("SkillList", typeof(RectTransform)); slist.transform.SetParent(left.transform, false);
            var slrt = slist.GetComponent<RectTransform>(); slrt.anchorMin = Vector2.zero; slrt.anchorMax = Vector2.one;
            slrt.offsetMin = new Vector2(32f, 30f); slrt.offsetMax = new Vector2(-32f, -70f);
            var svl = slist.AddComponent<VerticalLayoutGroup>(); svl.spacing = 10f;
            svl.childControlWidth = true; svl.childControlHeight = true; svl.childForceExpandWidth = true; svl.childForceExpandHeight = true;

            string[] slotKeyLabels = { "U", "I", "O", "H" };
            string[] classShortTags = { "绯樱", "雷刃", "修罗" };
            for (int slotIdx = 0; slotIdx < 4; slotIdx++)
            {
                int capturedSlot = slotIdx;
                var eqSk = MusouSaveSystem.GetEquippedSkill(s, slotIdx);
                var eqCls = MusouDatabase.GetJobClass(eqSk.classId);
                var choices = MusouDatabase.GetSkillsForSlot(slotIdx);
                int lv = s.skillLevels[slotIdx];
                MusouSaveSystem.GetSkillUpgradeCost(lv, out int scCost, out int soulCost);

                var row = MakeSolid(slist.transform, "SlotRow_" + slotIdx, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(1040f, 134f), new Color(0.10f, 0.05f, 0.16f, 0.88f));
                MakeSolid(row.transform, "Edge", new Vector2(0f, 0.06f), new Vector2(0f, 0.94f), new Vector2(3f, 0f), new Vector2(5f, 0f), eqSk.elemCol);

                // Keycap Pillar ([U] / [I] / [O] / [H])
                var keyCol = MakeSolid(row.transform, "KeyBox", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(38f, 92f), new Color(0.18f, 0.08f, 0.24f, 0.96f));
                MakeSolid(keyCol.transform, "KTop", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColGold);
                var kt = MakeText(keyCol.transform, "K", slotKeyLabels[slotIdx], 22, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.34f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
                kt.fontStyle = FontStyle.Bold; AddCrispOutline(kt.gameObject, 1.4f);
                var kSub = MakeText(keyCol.transform, "KS", slotIdx == 3 ? "奥义" : "绝学", 11, TextAnchor.MiddleCenter, ColSakura, new Vector2(0f, 0.04f), new Vector2(1f, 0.38f), Vector2.zero, Vector2.zero);
                kSub.fontStyle = FontStyle.Bold;

                // 3 Clickable Skill Jewel Selector Buttons (Sakura / Thunder / Shura)!
                for (int optIdx = 0; optIdx < choices.Count; optIdx++)
                {
                    var optSk = choices[optIdx];
                    var optCls = MusouDatabase.GetJobClass(optSk.classId);
                    bool optUnlocked = MusouSaveSystem.IsClassUnlocked(s, optSk.classId);
                    bool optEquipped = eqSk.id == optSk.id;
                    float cx = 104f + optIdx * 92f;

                    var cell = new GameObject("Opt_" + optSk.id, typeof(RectTransform)); cell.transform.SetParent(row.transform, false);
                    var crt = cell.GetComponent<RectTransform>(); crt.anchorMin = crt.anchorMax = new Vector2(0f, 0.5f);
                    crt.anchoredPosition = new Vector2(cx, 6f); crt.sizeDelta = new Vector2(82f, 82f);

                    if (optEquipped)
                    {
                        var glow = MakeSolid(cell.transform, "SelGlow", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 0.86f, 0.32f, 0.42f));
                        glow.GetComponent<RectTransform>().offsetMin = new Vector2(-4f, -4f); glow.GetComponent<RectTransform>().offsetMax = new Vector2(4f, 4f);
                        glow.GetComponent<Image>().raycastTarget = false;
                    }

                    var cBg = cell.AddComponent<Image>();
                    cBg.sprite = _spRaritySlots[optEquipped ? 3 : (optUnlocked ? 1 : 0)];
                    cBg.color = optUnlocked ? Color.white : new Color(0.55f, 0.52f, 0.62f, 0.65f);
                    var cBtn = cell.AddComponent<Button>(); cBtn.targetGraphic = cBg;
                    var cb = cBtn.colors; cb.highlightedColor = new Color(1.18f, 1.12f, 1.06f, 1f); cBtn.colors = cb;
                    cBtn.onClick.AddListener(() =>
                    {
                        if (MusouSaveSystem.TryEquipSkillToSlot(s, capturedSlot, optSk.id, out string msg))
                        {
                            _gm.Sfx.Play("parry", 0.58f);
                            SyncCombatSkillDock();
                        }
                        ShowToast(msg);
                        OpenTownModal(TownModalKind.Skills);
                    });

                    var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(cell.transform, false);
                    var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = Vector2.one * 0.5f; irt.sizeDelta = new Vector2(62f, 62f);
                    var im = ico.AddComponent<Image>(); im.sprite = _gm.Visuals.LoadSprite(optSk.iconRes); im.preserveAspect = true; im.raycastTarget = false;
                    if (!optUnlocked) im.color = new Color(0.45f, 0.42f, 0.52f, 0.78f);

                    if (optEquipped)
                    {
                        var eqTag = MakeSolid(cell.transform, "EqTag", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(54f, 18f), new Color(0.84f, 0.14f, 0.24f, 0.96f));
                        var eqt = MakeText(eqTag.transform, "T", "装配中", 11, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                        eqt.fontStyle = FontStyle.Bold; eqt.raycastTarget = false;
                    }
                    else if (!optUnlocked)
                    {
                        var lkTag = MakeSolid(cell.transform, "LkTag", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 20f), new Color(0.06f, 0.04f, 0.12f, 0.88f));
                        var lkt = MakeText(lkTag.transform, "T", "未转职", 11, TextAnchor.MiddleCenter, ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                        lkt.fontStyle = FontStyle.Bold; lkt.raycastTarget = false;
                    }

                    // Bottom 2-char class tag below each mini skill icon
                    string shortTag = optIdx < classShortTags.Length ? classShortTags[optIdx] : optCls.name;
                    var tagBg = MakeSolid(row.transform, "Tag_" + optSk.id, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(cx, -46f), new Vector2(76f, 20f),
                        optEquipped ? new Color(0.24f, 0.10f, 0.22f, 0.94f) : new Color(0.07f, 0.04f, 0.13f, 0.82f));
                    var tagT = MakeText(tagBg.transform, "T", shortTag + (optEquipped ? " ★" : ""), 11, TextAnchor.MiddleCenter, optUnlocked ? optCls.themeCol : ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    tagT.fontStyle = FontStyle.Bold; tagT.raycastTarget = false;
                }

                // Middle Zone: Equipped Skill Name + Lv.1..5 Stars + Full Description + MP/CD!
                string pips = "";
                for (int p = 0; p < 5; p++) pips += p < lv ? "★" : "☆";
                var nm = MakeText(row.transform, "Nm", $"{eqSk.name}   <color=#F6D17A>{pips} Lv.{lv}/5</color>   <color=#C8B8E0>【{eqCls.name}】</color>",
                    18, TextAnchor.MiddleLeft, eqSk.elemCol, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                nm.supportRichText = true; nm.fontStyle = FontStyle.Bold;
                nm.rectTransform.offsetMin = new Vector2(344f, -44f); nm.rectTransform.offsetMax = new Vector2(-176f, -10f);
                AddCrispOutline(nm.gameObject, 1.2f);

                string costLine = slotIdx == 3
                    ? "无双满怒 100% 释放  ·  点击左侧图标可自由替换流派奥义！"
                    : $"耗蓝 {eqSk.mpCost:F0}  ·  基础冷却 {eqSk.cooldown:F1} 秒  ·  点击左侧图标随时换技！";
                var ds = MakeText(row.transform, "Ds", $"{eqSk.desc}\n<color=#B8ACC8>{costLine}</color>",
                    13, TextAnchor.UpperLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                ds.supportRichText = true; ds.horizontalOverflow = HorizontalWrapMode.Wrap; ds.lineSpacing = 1.28f;
                ds.rectTransform.offsetMin = new Vector2(344f, 10f); ds.rectTransform.offsetMax = new Vector2(-176f, -46f);

                // Right Zone: Lv.1..5 Slot Breakthrough Upgrade Button (悟道残卷 + 樱魂!)
                bool canUpSk = lv < 5 && s.masteryScrolls >= scCost && s.souls >= soulCost;
                var uBtn = MakeButton(row.transform, lv >= 5 ? "满阶 ✓" : $"突破\n{scCost}卷+{soulCost}魂", canUpSk, () =>
                {
                    if (MusouSaveSystem.TryUpgradeSkill(s, capturedSlot, out string msg)) _gm.Sfx.Play("victory", 0.6f);
                    ShowToast(msg); OpenTownModal(TownModalKind.Skills);
                }, 13, 52f, 2.65f);
                var ubrt = uBtn.GetComponent<RectTransform>(); ubrt.anchorMin = ubrt.anchorMax = new Vector2(1f, 0.5f);
                ubrt.anchoredPosition = new Vector2(-92f, 0f); ubrt.sizeDelta = new Vector2(154f, 52f);
            }

            // --- RIGHT 36%: PERMANENT SOUL CULTIVATION ---
            var right = Make9Slice(lowerHost.transform, "CultCol", new Vector2(0.64f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 0f); right.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(right.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.46f, 0.54f, 0.68f, 0.36f), 22f);

            var h2 = MakeText(right.transform, "H2", "樱魂修炼（永久增幅基础属性）", 18, TextAnchor.MiddleLeft, ColCyan,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h2.fontStyle = FontStyle.Bold; h2.rectTransform.offsetMin = new Vector2(34f, -64f); h2.rectTransform.offsetMax = new Vector2(-30f, -28f);
            AddCrispOutline(h2.gameObject, 1.3f);

            var clist = new GameObject("CultList", typeof(RectTransform)); clist.transform.SetParent(right.transform, false);
            var clrt = clist.GetComponent<RectTransform>(); clrt.anchorMin = Vector2.zero; clrt.anchorMax = Vector2.one;
            clrt.offsetMin = new Vector2(30f, 30f); clrt.offsetMax = new Vector2(-30f, -70f);
            var cvl = clist.AddComponent<VerticalLayoutGroup>(); cvl.spacing = 10f;
            cvl.childControlWidth = true; cvl.childControlHeight = true; cvl.childForceExpandWidth = true; cvl.childForceExpandHeight = true;

            var cults = new[]
            {
                ("atk",  "剑意淬魂", "Art/MusouUI/icon_wp_mythic",  s.cultAtk,     "每阶永久攻击 +6",     ColGold),
                ("hp",   "古樱护体", "Art/MusouUI/icon_ar_kimono",  s.cultHp,      "每阶永久生命 +38",    ColSakura),
                ("crit", "残月破绽", "Art/MusouUI/icon_wp_cyber",   s.cultCrit,    "每阶永久暴击 +2.0%",  ColCrimson),
                ("mp",   "灵脉引泉", "Art/MusouUI/icon_acc_jade",   s.cultMpRegen, "每阶永久回蓝 +0.75/秒", ColCyan),
            };
            foreach (var c in cults)
            {
                string key = c.Item1; int lv = c.Item4; int cost = MusouSaveSystem.GetCultivationCost(lv); Color col = c.Item6;
                var row = MakeSolid(clist.transform, "C_" + key, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(540f, 134f), new Color(0.10f, 0.06f, 0.18f, 0.88f));
                MakeSolid(row.transform, "Edge", new Vector2(0f, 0.08f), new Vector2(0f, 0.92f), new Vector2(3f, 0f), new Vector2(5f, 0f), col);

                var slotBg = new GameObject("SlotBg", typeof(RectTransform)); slotBg.transform.SetParent(row.transform, false);
                var sbrt = slotBg.GetComponent<RectTransform>(); sbrt.anchorMin = sbrt.anchorMax = new Vector2(0f, 0.5f); sbrt.anchoredPosition = new Vector2(52f, 0f); sbrt.sizeDelta = new Vector2(76f, 76f);
                var sbImg = slotBg.AddComponent<Image>(); sbImg.sprite = _spRaritySlots[Mathf.Clamp(lv / 2, 1, 4)];
                var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(slotBg.transform, false);
                var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = Vector2.one * 0.5f; irt.sizeDelta = new Vector2(56f, 56f);
                var im = ico.AddComponent<Image>(); im.sprite = _gm.Visuals.LoadSprite(c.Item3); im.preserveAspect = true;

                var nm = MakeText(row.transform, "Nm", $"{c.Item2}  Lv.{lv}/10", 17, TextAnchor.MiddleLeft, col, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                nm.fontStyle = FontStyle.Bold; nm.rectTransform.offsetMin = new Vector2(100f, -46f); nm.rectTransform.offsetMax = new Vector2(-156f, -12f); AddCrispOutline(nm.gameObject, 1.2f);
                var ds = MakeText(row.transform, "Ds", c.Item5, 14, TextAnchor.MiddleLeft, ColIvory, new Vector2(0f, 0.34f), new Vector2(1f, 0.68f), Vector2.zero, Vector2.zero);
                ds.rectTransform.offsetMin = new Vector2(100f, 0f); ds.rectTransform.offsetMax = new Vector2(-156f, 0f);

                var pbg = MakeSolid(row.transform, "PBg", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.02f, 0.08f, 0.9f));
                pbg.GetComponent<RectTransform>().offsetMin = new Vector2(100f, 22f); pbg.GetComponent<RectTransform>().offsetMax = new Vector2(-162f, 33f);
                var pf = MakeFillBar(pbg.transform, "PF", Vector2.zero, Vector2.one, col); pf.fillAmount = lv / 10f;

                var btn = MakeButton(row.transform, lv >= 10 ? "极境 ✓" : $"修炼 ({cost}魂)", lv < 10 && s.souls >= cost, () =>
                {
                    if (MusouSaveSystem.TryUpgradeCultivation(s, key, out string msg)) { _gm.Sfx.Play("chest", 0.6f); _gm.Hero.RefreshMaxStatsKeepRatio(true); }
                    ShowToast(msg); OpenTownModal(TownModalKind.Skills);
                }, 14, 44f, 2.7f);
                var brt = btn.GetComponent<RectTransform>(); brt.anchorMin = brt.anchorMax = new Vector2(1f, 0.5f); brt.anchoredPosition = new Vector2(-80f, 0f); brt.sizeDelta = new Vector2(138f, 44f);
            }
        }

        // --- MODAL 4: 7-DAY REAL-CALENDAR DAILY SIGN-IN EVENT (RESETS AT 00:00 LOCAL TIME!) ---
        private void BuildSignInModal(Transform parent)
        {
            var s = _gm.Save;
            MusouSaveSystem.EnsureDailyCalendarSync(s);
            bool signedToday = MusouSaveSystem.HasSignedInToday(s);
            bool canClaim = MusouSaveSystem.CanClaimSignIn(s);
            int nextDayNum = s.signInClaimedCount >= MusouDatabase.SignInRewards.Length ? 1 : (s.signInClaimedCount + 1);
            string todayStr = MusouSaveSystem.GetTodayDateKey();
            string remStr = MusouSaveSystem.GetTimeUntilMidnightText();

            // LEFT 37%: Full-Art Celebratory Yukine & Golden Treasure Chest Banner (True 16:9 Masked, Centered on Yukine!)
            var left = Make9Slice(parent, "SignInHeroArt", new Vector2(0f, 0f), new Vector2(0.37f, 1f), Vector2.zero, Vector2.zero, 1.6f);
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, 0f);
            AddMaskedBackdrop(left.transform, "Art/MusouUI/banner_signin_festival", new Color(1f, 0.97f, 0.97f, 0.96f), 24f, 16f / 9f, xOffset: 255f);
            var topSc = MakeSolid(left.transform, "TSc", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.14f, 0.03f, 0.09f, 0.80f));
            topSc.GetComponent<RectTransform>().offsetMin = new Vector2(26f, -142f); topSc.GetComponent<RectTransform>().offsetMax = new Vector2(-26f, -26f);
            var botSc = MakeSolid(left.transform, "BSc", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.10f, 0.02f, 0.08f, 0.88f));
            botSc.GetComponent<RectTransform>().offsetMin = new Vector2(26f, 26f); botSc.GetComponent<RectTransform>().offsetMax = new Vector2(-26f, 186f);

            var festTitle = MakeText(topSc.transform, "FT", $"绯樱庆典 · 每日签到（第 {s.signInCycle} 轮）", 27, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.44f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            festTitle.fontStyle = FontStyle.Bold; AddCrispOutline(festTitle.gameObject, 1.8f);
            var festSub = MakeText(topSc.transform, "FS", $"按现实日期每日 00:00 刷新  ·  累计现实签到 {s.signInTotalDays} 天", 14, TextAnchor.MiddleCenter, ColSakura, new Vector2(0f, 0f), new Vector2(1f, 0.46f), Vector2.zero, Vector2.zero);
            festSub.fontStyle = FontStyle.Bold; AddCrispOutline(festSub.gameObject, 1.1f);

            _signInCountdownTxt = MakeText(botSc.transform, "Tip",
                signedToday
                    ? $"今日 ({todayStr}) 已签领！距明日 00:00 解锁第 {nextDayNum} 日还剩 {remStr}"
                    : $"今日日期：{todayStr}  ·  距次日 00:00 刷新还剩 {remStr}",
                14, TextAnchor.MiddleCenter, signedToday ? ColCyan : ColGold, new Vector2(0f, 0.62f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _signInCountdownTxt.fontStyle = FontStyle.Bold; AddCrispOutline(_signInCountdownTxt.gameObject, 1.2f);

            var cBtn = MakeButton(botSc.transform,
                canClaim ? $"★ 今日签到 · 领取第 {nextDayNum} 日豪礼！ ★" : $"✓ 今日已签到（明日 00:00 解锁第 {nextDayNum} 日）",
                canClaim, () =>
                {
                    if (MusouSaveSystem.TryClaimNextSignIn(s, out string msg)) _gm.Sfx.Play("victory", 0.8f);
                    ShowToast(msg); OpenTownModal(TownModalKind.SignIn);
                }, 17, 60f, 2.3f);
            var cbrt = cBtn.GetComponent<RectTransform>(); cbrt.anchorMin = cbrt.anchorMax = new Vector2(0.5f, 0f);
            cbrt.anchoredPosition = new Vector2(0f, 52f); cbrt.sizeDelta = new Vector2(510f, 60f);
            cBtn.GetComponent<Button>().interactable = canClaim;

            // RIGHT 63%: 7 Dazzling Reward Cards Strictly Tracking Real Calendar Days!
            var right = Make9Slice(parent, "SignInCards", new Vector2(0.37f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 0f); right.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var grid = new GameObject("DayGrid", typeof(RectTransform)); grid.transform.SetParent(right.transform, false);
            var grt = grid.GetComponent<RectTransform>(); grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(42f, 44f); grt.offsetMax = new Vector2(-42f, -44f);
            var gl = grid.AddComponent<GridLayoutGroup>(); gl.cellSize = new Vector2(248f, 396f); gl.spacing = new Vector2(16f, 18f);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 4;

            ItemRarity[] dayRarities = { ItemRarity.Rare, ItemRarity.Rare, ItemRarity.Epic, ItemRarity.Epic, ItemRarity.Epic, ItemRarity.Legendary, ItemRarity.Mythic };
            for (int i = 0; i < MusouDatabase.SignInRewards.Length; i++)
            {
                var rw = MusouDatabase.SignInRewards[i];
                bool claimed = i < s.signInClaimedCount;
                bool readyToday = canClaim && i == s.signInClaimedCount;
                bool tomorrowSlot = !canClaim && i == s.signInClaimedCount;
                Color rCol = MusouDatabase.GetRarityColor(dayRarities[i]);

                var card = Make9Slice(grid.transform, "Day_" + rw.day, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(248f, 396f), 2.35f);
                card.GetComponent<Image>().color = claimed ? new Color(0.62f, 0.60f, 0.70f, 0.90f) : (readyToday || i == 6 ? new Color(1.26f, 1.06f, 0.88f, 1f) : Color.white);
                if (readyToday)
                {
                    var cardBtn = card.AddComponent<Button>(); cardBtn.targetGraphic = card.GetComponent<Image>();
                    cardBtn.onClick.AddListener(() =>
                    {
                        if (MusouSaveSystem.TryClaimNextSignIn(s, out string msg)) _gm.Sfx.Play("victory", 0.8f);
                        ShowToast(msg); OpenTownModal(TownModalKind.SignIn);
                    });
                }

                // Rarity-colored top ribbon strip!
                var rib = MakeSolid(card.transform, "Rib", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(rCol.r * 0.45f, rCol.g * 0.35f, rCol.b * 0.45f, 0.85f));
                rib.GetComponent<RectTransform>().offsetMin = new Vector2(18f, -62f); rib.GetComponent<RectTransform>().offsetMax = new Vector2(-18f, -20f);
                var dLbl = MakeText(rib.transform, "D", $"第 {rw.day} 日 · {rw.title}", 16, TextAnchor.MiddleCenter,
                    readyToday || i == 6 ? ColGold : (claimed ? ColMuted : ColIvory), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                dLbl.fontStyle = FontStyle.Bold; AddCrispOutline(dLbl.gameObject, 1.2f);

                if (!claimed && (readyToday || i == 6))
                    SpawnSunburst(card.transform, new Vector2(0f, 22f), 178f, new Color(rCol.r, rCol.g, rCol.b, 0.88f), i == 6 ? 26f : 18f);

                var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(card.transform, false);
                var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.56f); irt.sizeDelta = new Vector2(106f, 106f);
                var ii = ico.AddComponent<Image>(); ii.sprite = _gm.Visuals.LoadSprite(rw.iconRes); ii.preserveAspect = true;
                if (!claimed && (readyToday || i == 6)) { var p = ico.AddComponent<UiSpinAndPulse>(); p.SpinSpeed = 0f; p.PulseAmp = 0.06f; p.PulseFreq = 3.5f; }

                var desc = MakeText(card.transform, "Desc", rw.desc, 14, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 0f), new Vector2(1f, 0.36f), Vector2.zero, Vector2.zero);
                desc.horizontalOverflow = HorizontalWrapMode.Wrap; desc.lineSpacing = 1.25f;
                desc.rectTransform.offsetMin = new Vector2(18f, 54f); desc.rectTransform.offsetMax = new Vector2(-18f, -6f);

                string stStr = claimed ? "✓ 已签领"
                             : (readyToday ? "★ 今日可签领！"
                             : (tomorrowSlot ? "明日 00:00 可领"
                             : (i == 6 ? "第 7 日压轴大奖" : $"累计第 {rw.day} 日领")));
                var stPill = MakeSolid(card.transform, "StP", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero,
                    readyToday ? new Color(0.75f, 0.14f, 0.22f, 0.92f) : (tomorrowSlot ? new Color(0.10f, 0.20f, 0.34f, 0.88f) : new Color(0.06f, 0.04f, 0.12f, 0.78f)));
                stPill.GetComponent<RectTransform>().offsetMin = new Vector2(22f, 22f); stPill.GetComponent<RectTransform>().offsetMax = new Vector2(-22f, 50f);
                var stTxt = MakeText(stPill.transform, "St", stStr, 13, TextAnchor.MiddleCenter, claimed ? ColGreen : (readyToday ? ColGold : (tomorrowSlot ? ColCyan : ColMuted)), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                stTxt.fontStyle = FontStyle.Bold;
            }
        }

        // --- MODAL 5: DAILY BOUNTIES (REAL-DAY 00:00 RESET!) & ACHIEVEMENT MILESTONES ---
        private void BuildQuestsModal(Transform parent)
        {
            var s = _gm.Save;
            MusouSaveSystem.EnsureDailyCalendarSync(s);
            int bDone = 0; foreach (var q in MusouDatabase.DailyBounties) if (s.claimedBounties.Contains(q.id)) bDone++;
            int aDone = 0; foreach (var q in MusouDatabase.Achievements) if (s.claimedAchievements.Contains(q.id)) aDone++;

            var left = Make9Slice(parent, "BountiesCol", new Vector2(0f, 0f), new Vector2(0.495f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, 0f);
            AddMaskedBackdrop(left.transform, "Art/MusouUI/bg_bounty_hall", new Color(0.86f, 0.74f, 0.68f, 0.58f), 24f);

            var lhBar = MakePlaque(left.transform, "LHB", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 2.2f, new Color(1.06f, 0.96f, 0.92f, 0.94f));
            lhBar.GetComponent<RectTransform>().offsetMin = new Vector2(30f, -112f); lhBar.GetComponent<RectTransform>().offsetMax = new Vector2(-30f, -28f);
            var h1 = MakeText(lhBar.transform, "H1", $"每日悬赏令  ·  今日 {bDone} / {MusouDatabase.DailyBounties.Length}", 20, TextAnchor.MiddleLeft, ColGold, new Vector2(0f, 0.44f), new Vector2(0.56f, 1f), Vector2.zero, Vector2.zero);
            h1.fontStyle = FontStyle.Bold; h1.rectTransform.offsetMin = new Vector2(24f, 0f); h1.rectTransform.offsetMax = new Vector2(0f, -4f); AddCrispOutline(h1.gameObject, 1.3f);
            _bountyCountdownTxt = MakeText(lhBar.transform, "H1Cd", $"今日 {MusouSaveSystem.GetTodayDateKey()} · 00:00 重置 ({MusouSaveSystem.GetTimeUntilMidnightText()})", 13, TextAnchor.MiddleRight, ColCyan, new Vector2(0.48f, 0.44f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _bountyCountdownTxt.fontStyle = FontStyle.Bold; _bountyCountdownTxt.rectTransform.offsetMin = Vector2.zero; _bountyCountdownTxt.rectTransform.offsetMax = new Vector2(-24f, -4f); AddCrispOutline(_bountyCountdownTxt.gameObject, 1.1f);
            var lpRim = MakeSolid(lhBar.transform, "LPRim", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.86f, 0.68f, 0.34f, 0.82f));
            lpRim.GetComponent<RectTransform>().offsetMin = new Vector2(24f, 14f); lpRim.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, 28f);
            var lpBg = MakeSolid(lpRim.transform, "LPBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.03f, 0.10f, 0.96f));
            lpBg.GetComponent<RectTransform>().offsetMin = new Vector2(1.5f, 1.5f); lpBg.GetComponent<RectTransform>().offsetMax = new Vector2(-1.5f, -1.5f);
            var lpf = MakeGlossFillBar(lpBg.transform, "LPF", _spBarExp, new Color(1f, 0.92f, 0.68f, 1f)); lpf.fillAmount = bDone / (float)MusouDatabase.DailyBounties.Length;

            var blist = new GameObject("BList", typeof(RectTransform)); blist.transform.SetParent(left.transform, false);
            var blrt = blist.GetComponent<RectTransform>(); blrt.anchorMin = Vector2.zero; blrt.anchorMax = Vector2.one;
            blrt.offsetMin = new Vector2(32f, 36f); blrt.offsetMax = new Vector2(-32f, -124f);
            var bvl = blist.AddComponent<VerticalLayoutGroup>(); bvl.spacing = 14f; bvl.childControlWidth = true; bvl.childControlHeight = true; bvl.childForceExpandWidth = true; bvl.childForceExpandHeight = true;
            foreach (var q in MusouDatabase.DailyBounties) BuildQuestRow(blist.transform, q, isAch: false, compact: false);

            var right = Make9Slice(parent, "AchCol", new Vector2(0.495f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(10f, 0f); right.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(right.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.72f, 0.66f, 0.82f, 0.54f), 24f);

            var rhBar = MakePlaque(right.transform, "RHB", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 2.2f, new Color(0.94f, 0.96f, 1.08f, 0.94f));
            rhBar.GetComponent<RectTransform>().offsetMin = new Vector2(30f, -112f); rhBar.GetComponent<RectTransform>().offsetMax = new Vector2(-30f, -28f);
            var h2 = MakeText(rhBar.transform, "H2", $"百鬼讨伐成就里程碑   ·   已达成 {aDone} / {MusouDatabase.Achievements.Length}", 21, TextAnchor.MiddleLeft, ColCyan, new Vector2(0f, 0.44f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h2.fontStyle = FontStyle.Bold; h2.rectTransform.offsetMin = new Vector2(24f, 0f); h2.rectTransform.offsetMax = new Vector2(-24f, -4f); AddCrispOutline(h2.gameObject, 1.3f);
            var rpRim = MakeSolid(rhBar.transform, "RPRim", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.62f, 0.84f, 0.96f, 0.82f));
            rpRim.GetComponent<RectTransform>().offsetMin = new Vector2(24f, 14f); rpRim.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, 28f);
            var rpBg = MakeSolid(rpRim.transform, "RPBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.05f, 0.12f, 0.96f));
            rpBg.GetComponent<RectTransform>().offsetMin = new Vector2(1.5f, 1.5f); rpBg.GetComponent<RectTransform>().offsetMax = new Vector2(-1.5f, -1.5f);
            var rpf = MakeGlossFillBar(rpBg.transform, "RPF", _spBarMp, Color.white); rpf.fillAmount = aDone / (float)MusouDatabase.Achievements.Length;

            var alist = new GameObject("AList", typeof(RectTransform)); alist.transform.SetParent(right.transform, false);
            var alrt = alist.GetComponent<RectTransform>(); alrt.anchorMin = Vector2.zero; alrt.anchorMax = Vector2.one;
            alrt.offsetMin = new Vector2(32f, 36f); alrt.offsetMax = new Vector2(-32f, -124f);
            var avl = alist.AddComponent<VerticalLayoutGroup>(); avl.spacing = 10f; avl.childControlWidth = true; avl.childControlHeight = true; avl.childForceExpandWidth = true; avl.childForceExpandHeight = true;
            foreach (var q in MusouDatabase.Achievements) BuildQuestRow(alist.transform, q, isAch: true, compact: true);
        }

        private void BuildQuestRow(Transform parent, MusouDatabase.QuestDef q, bool isAch, bool compact)
        {
            var s = _gm.Save;
            int prog = MusouSaveSystem.GetQuestProgress(s, q.id);
            int clamped = Mathf.Min(prog, q.target);
            bool claimed = (isAch ? s.claimedAchievements : s.claimedBounties).Contains(q.id);
            bool ready = !claimed && prog >= q.target;

            Color plaqueTint = ready ? new Color(1.22f, 1.00f, 0.88f, 0.96f) : (claimed ? new Color(0.84f, 0.92f, 0.90f, 0.90f) : new Color(0.96f, 0.94f, 1.04f, 0.92f));
            var row = MakePlaque(parent, "Q_" + q.id, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(720f, compact ? 110f : 148f), 2.35f, plaqueTint);

            // Jewel-Framed Icon Slot on Left!
            float slotSz = compact ? 70f : 84f;
            var slotBg = new GameObject("SlotBg", typeof(RectTransform)); slotBg.transform.SetParent(row.transform, false);
            var sbrt = slotBg.GetComponent<RectTransform>(); sbrt.anchorMin = sbrt.anchorMax = new Vector2(0f, 0.5f); sbrt.anchoredPosition = new Vector2(slotSz * 0.5f + 22f, 0f); sbrt.sizeDelta = new Vector2(slotSz, slotSz);
            var sbi = slotBg.AddComponent<Image>(); sbi.sprite = _spRaritySlots[ready ? 3 : (claimed ? 1 : 2)];
            if (claimed) sbi.color = new Color(0.78f, 0.86f, 0.84f, 0.88f);
            var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(slotBg.transform, false);
            var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = Vector2.one * 0.5f; irt.sizeDelta = new Vector2(slotSz * 0.74f, slotSz * 0.74f);
            var im = ico.AddComponent<Image>(); im.sprite = _gm.Visuals.LoadSprite(q.iconRes); im.preserveAspect = true;

            float textLeft = slotSz + 36f;
            // Title + Description + Glossy Beveled Progress Bar (ZERO flat neon green blocks!)
            var nm = MakeText(row.transform, "Nm", q.title, compact ? 17 : 19, TextAnchor.MiddleLeft,
                ready ? ColGold : (claimed ? new Color(0.82f, 0.96f, 0.88f, 1f) : ColIvory), new Vector2(0f, 1f), new Vector2(0.62f, 1f), Vector2.zero, Vector2.zero);
            nm.fontStyle = FontStyle.Bold; nm.rectTransform.offsetMin = new Vector2(textLeft, compact ? -38f : -46f); nm.rectTransform.offsetMax = new Vector2(0f, -10f);
            AddCrispOutline(nm.gameObject, 1.2f);

            var ds = MakeText(row.transform, "Ds", q.desc, compact ? 13 : 14, TextAnchor.MiddleLeft, ColMuted, new Vector2(0f, 0.34f), new Vector2(0.62f, 0.66f), Vector2.zero, Vector2.zero);
            ds.rectTransform.offsetMin = new Vector2(textLeft, 0f); ds.rectTransform.offsetMax = Vector2.zero;

            var pRim = MakeSolid(row.transform, "PRim", new Vector2(0f, 0f), new Vector2(0.56f, 0f), Vector2.zero, Vector2.zero,
                ready ? new Color(0.92f, 0.76f, 0.36f, 0.90f) : new Color(0.72f, 0.62f, 0.42f, 0.72f));
            pRim.GetComponent<RectTransform>().offsetMin = new Vector2(textLeft, compact ? 14f : 22f); pRim.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, compact ? 32f : 42f);
            var pbg = MakeSolid(pRim.transform, "PBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.03f, 0.10f, 0.96f));
            pbg.GetComponent<RectTransform>().offsetMin = new Vector2(1.5f, 1.5f); pbg.GetComponent<RectTransform>().offsetMax = new Vector2(-1.5f, -1.5f);
            var pf = MakeGlossFillBar(pbg.transform, "PF", claimed ? _spBarMp : _spBarExp,
                claimed ? new Color(0.58f, 0.96f, 0.80f, 1f) : (ready ? new Color(1f, 0.92f, 0.56f, 1f) : new Color(0.88f, 0.76f, 0.52f, 1f)));
            pf.fillAmount = Mathf.Clamp01(clamped / (float)Mathf.Max(1, q.target));
            var pt = MakeText(pbg.transform, "PT", $"{clamped} / {q.target}", 11, TextAnchor.MiddleCenter, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pt.fontStyle = FontStyle.Bold; AddCrispOutline(pt.gameObject, 1.4f);

            // Center-Right Juicy Reward Badges WITH REAL ICONS
            var rwCol = new GameObject("Rws", typeof(RectTransform)); rwCol.transform.SetParent(row.transform, false);
            var rrt = rwCol.GetComponent<RectTransform>(); rrt.anchorMin = new Vector2(0.56f, 0.5f); rrt.anchorMax = new Vector2(0.79f, 0.5f);
            rrt.offsetMin = new Vector2(4f, compact ? -38f : -46f); rrt.offsetMax = new Vector2(-6f, compact ? 38f : 46f);
            var rvl = rwCol.AddComponent<VerticalLayoutGroup>(); rvl.spacing = 4f; rvl.childAlignment = TextAnchor.MiddleLeft;
            rvl.childControlWidth = true; rvl.childControlHeight = true; rvl.childForceExpandWidth = true; rvl.childForceExpandHeight = true;
            if (q.rewardJade > 0)    MakeMiniRewardRow(rwCol.transform, "Art/MusouUI/icon_cur_jade",   $"+{q.rewardJade} 灵玉",   new Color(1.00f, 0.48f, 0.66f, 1f));
            if (q.rewardDust > 0)    MakeMiniRewardRow(rwCol.transform, "Art/MusouUI/icon_cur_dust",   $"+{q.rewardDust} 玄砂",   new Color(0.82f, 0.58f, 1.00f, 1f));
            if (q.rewardScrolls > 0) MakeMiniRewardRow(rwCol.transform, "Art/MusouUI/icon_cur_scroll", $"+{q.rewardScrolls} 残卷", ColGreen);
            else                     MakeMiniRewardRow(rwCol.transform, "Art/MusouUI/icon_cur_stone",  $"+{q.rewardStones} 强化石", ColCyan);
            if (q.rewardTickets > 0) MakeMiniRewardRow(rwCol.transform, "Art/MusouUI/icon_cur_ticket", $"+{q.rewardTickets} 祈愿符", ColSakura);

            // Far-Right Ornate Lacquer Button (ZERO flat solid green CSS boxes!)
            if (claimed)
            {
                var doneBtn = MakeButton(row.transform, "✓ 已领取", false, null, 14, 42f, 2.85f);
                var drt = doneBtn.GetComponent<RectTransform>(); drt.anchorMin = drt.anchorMax = new Vector2(1f, 0.5f);
                drt.anchoredPosition = new Vector2(-88f, 0f); drt.sizeDelta = new Vector2(134f, 42f);
                doneBtn.color = new Color(0.62f, 0.72f, 0.70f, 0.78f);
                doneBtn.GetComponent<Button>().interactable = false;
                var dt = doneBtn.GetComponentInChildren<Text>(); if (dt != null) { dt.color = new Color(0.62f, 0.96f, 0.74f, 1f); dt.fontStyle = FontStyle.Bold; }
            }
            else
            {
                var btn = MakeButton(row.transform, ready ? "立即领取!" : "进行中", ready, () =>
                {
                    if (MusouSaveSystem.TryClaimQuest(s, q, isAch, out string msg)) _gm.Sfx.Play("chest", 0.75f);
                    ShowToast(msg); OpenTownModal(TownModalKind.Quests);
                }, 15, 44f, 2.75f);
                var brt = btn.GetComponent<RectTransform>(); brt.anchorMin = brt.anchorMax = new Vector2(1f, 0.5f);
                brt.anchoredPosition = new Vector2(-88f, 0f); brt.sizeDelta = new Vector2(134f, 44f);
                btn.GetComponent<Button>().interactable = ready;
            }
        }

        private void MakeMiniRewardRow(Transform parent, string iconRes, string txt, Color col)
        {
            var g = new GameObject("MRw", typeof(RectTransform)); g.transform.SetParent(parent, false);
            var ico = new GameObject("I", typeof(RectTransform)); ico.transform.SetParent(g.transform, false);
            var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f); irt.anchoredPosition = new Vector2(12f, 0f); irt.sizeDelta = new Vector2(22f, 22f);
            var ii = ico.AddComponent<Image>(); ii.sprite = _gm.Visuals.LoadSprite(iconRes); ii.preserveAspect = true;
            var t = MakeText(g.transform, "T", txt, 13, TextAnchor.MiddleLeft, col, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            t.fontStyle = FontStyle.Bold; t.rectTransform.offsetMin = new Vector2(28f, 0f); t.rectTransform.offsetMax = Vector2.zero;
        }

        private void MakeIconRewardPill(Transform parent, string iconRes, string txt, Color col)
        {
            var pill = MakePlaque(parent, "RP_" + txt, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(180f, 52f), 2.85f, new Color(0.96f, 0.92f, 1.02f, 0.94f));
            var ico = new GameObject("I", typeof(RectTransform)); ico.transform.SetParent(pill.transform, false);
            var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f); irt.anchoredPosition = new Vector2(30f, 0f); irt.sizeDelta = new Vector2(30f, 30f);
            var ii = ico.AddComponent<Image>(); ii.sprite = _gm.Visuals.LoadSprite(iconRes); ii.preserveAspect = true;
            var t = MakeText(pill.transform, "T", txt, 15, TextAnchor.MiddleLeft, col, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            t.fontStyle = FontStyle.Bold; t.rectTransform.offsetMin = new Vector2(52f, 0f); t.rectTransform.offsetMax = new Vector2(-10f, 0f);
            AddCrispOutline(t.gameObject, 1.2f);
        }

        // --- MODAL 6: GENSHIN / HONOR-OF-KINGS STYLE WISH GACHA (1x / 10x + DUAL PITY + METEOR SUMMON FX!) ---
        private void BuildWishGachaModal(Transform parent)
        {
            var s = _gm.Save;
            int mythicRem = Mathf.Max(1, MusouSaveSystem.GachaMythicHardPity - s.gachaMythicPity);
            int epicRem = Mathf.Max(1, MusouSaveSystem.GachaEpicHardPity - s.gachaEpicPity);
            bool inSoftPity = s.gachaMythicPity >= MusouSaveSystem.GachaMythicSoftPityStart - 1;

            var win = Make9Slice(parent, "GachaWin", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 1.5f);
            win.GetComponent<RectTransform>().offsetMin = Vector2.zero; win.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_wish_gacha_altar", new Color(1f, 0.96f, 1f, 0.95f), 24f);

            // Top translucent header banner over radiant starry sky
            var hdrPill = MakeSolid(win.transform, "GHdrPill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(1140f, 88f), new Color(0.06f, 0.03f, 0.12f, 0.78f));
            MakeSolid(hdrPill.transform, "TopL", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColGold);
            var title = MakeText(hdrPill.transform, "T", "樱花狐火神龛 · 妖玉祈愿神坛", 32, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.44f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            title.fontStyle = FontStyle.Bold; AddCrispOutline(title.gameObject, 1.8f);
            var sub = MakeText(hdrPill.transform, "Sub", "10 抽必出【紫品秘宝】以上 · 50 抽大保底必出【红品神器】（出红清零）· 每抽附赠 2~4 强化石",
                15, TextAnchor.MiddleCenter, ColSakura, new Vector2(0f, 0f), new Vector2(1f, 0.44f), Vector2.zero, Vector2.zero);
            AddCrispOutline(sub.gameObject, 1.1f);

            // === LEFT FLOATING GLASS CARD: DUAL PITY GAUGES + TOTAL PULLS + HISTORY & RATES BUTTONS! ===
            var leftCard = MakeSolid(win.transform, "GachaPityCard", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(246f, 24f), new Vector2(406f, 512f), new Color(0.06f, 0.03f, 0.13f, 0.86f));
            MakeSolid(leftCard.transform, "TopStrip", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 4f), ColCrimson);
            MakeSolid(leftCard.transform, "BotStrip", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), new Color(0.92f, 0.76f, 0.42f, 0.65f));

            var lcHdr = MakeText(leftCard.transform, "H", "★  祈愿保底与统计  ★", 21, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            lcHdr.fontStyle = FontStyle.Bold; lcHdr.rectTransform.offsetMin = new Vector2(16f, -54f); lcHdr.rectTransform.offsetMax = new Vector2(-16f, -14f); AddCrispOutline(lcHdr.gameObject, 1.3f);

            // Mythic Hard Pity Box (0..50)
            var mBox = MakeSolid(leftCard.transform, "MythicPityBox", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.18f, 0.05f, 0.12f, 0.84f));
            mBox.GetComponent<RectTransform>().offsetMin = new Vector2(20f, -214f); mBox.GetComponent<RectTransform>().offsetMax = new Vector2(-20f, -64f);
            MakeSolid(mBox.transform, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 0f), new Vector2(4f, 0f), ColCrimson);

            var mTitle = MakeText(mBox.transform, "MT", "红品神器 · 大保底进度", 16, TextAnchor.MiddleLeft, ColCrimson, new Vector2(0f, 1f), new Vector2(0.68f, 1f), Vector2.zero, Vector2.zero);
            mTitle.fontStyle = FontStyle.Bold; mTitle.rectTransform.offsetMin = new Vector2(16f, -38f); mTitle.rectTransform.offsetMax = new Vector2(0f, -8f); AddCrispOutline(mTitle.gameObject, 1.2f);
            var mCnt = MakeText(mBox.transform, "MC", $"{s.gachaMythicPity} / {MusouSaveSystem.GachaMythicHardPity} 抽", 18, TextAnchor.MiddleRight, ColGold, new Vector2(0.55f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            mCnt.fontStyle = FontStyle.Bold; mCnt.rectTransform.offsetMin = new Vector2(0f, -38f); mCnt.rectTransform.offsetMax = new Vector2(-14f, -8f); AddCrispOutline(mCnt.gameObject, 1.3f);

            var mpRim = MakeSolid(mBox.transform, "MPRim", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.92f, 0.72f, 0.38f, 0.85f));
            mpRim.GetComponent<RectTransform>().offsetMin = new Vector2(16f, -68f); mpRim.GetComponent<RectTransform>().offsetMax = new Vector2(-14f, -46f);
            var mpBg = MakeSolid(mpRim.transform, "MPBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.02f, 0.08f, 0.96f));
            mpBg.GetComponent<RectTransform>().offsetMin = new Vector2(2f, 2f); mpBg.GetComponent<RectTransform>().offsetMax = new Vector2(-2f, -2f);
            var mpf = MakeGlossFillBar(mpBg.transform, "MPF", _spBarHp, Color.white);
            mpf.fillAmount = Mathf.Clamp01(s.gachaMythicPity / (float)MusouSaveSystem.GachaMythicHardPity);

            string mTipStr = inSoftPity
                ? $"★ 已触发软保底高概率 UP！\n再抽 {mythicRem} 抽必出【红品神器】（出红清零）"
                : $"再祈愿 {mythicRem} 抽必出【红品神器】！\n（38 抽起概率飙升，出红品后保底清零）";
            var mTip = MakeText(mBox.transform, "MTip", mTipStr, 13, TextAnchor.MiddleLeft, inSoftPity ? ColGold : ColIvory, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            mTip.horizontalOverflow = HorizontalWrapMode.Wrap; mTip.lineSpacing = 1.28f;
            mTip.rectTransform.offsetMin = new Vector2(16f, 10f); mTip.rectTransform.offsetMax = new Vector2(-14f, -74f);
            if (inSoftPity) mTip.fontStyle = FontStyle.Bold;

            // Epic Small Pity Box (0..10)
            var eBox = MakeSolid(leftCard.transform, "EpicPityBox", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.12f, 0.06f, 0.22f, 0.82f));
            eBox.GetComponent<RectTransform>().offsetMin = new Vector2(20f, -310f); eBox.GetComponent<RectTransform>().offsetMax = new Vector2(-20f, -226f);
            MakeSolid(eBox.transform, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 0f), new Vector2(4f, 0f), new Color(0.84f, 0.45f, 1f, 1f));
            var eTitle = MakeText(eBox.transform, "ET", $"紫品秘宝以上 · 小保底：{s.gachaEpicPity} / {MusouSaveSystem.GachaEpicHardPity}", 14, TextAnchor.MiddleLeft, new Color(0.88f, 0.62f, 1f, 1f), new Vector2(0f, 0.52f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            eTitle.fontStyle = FontStyle.Bold; eTitle.rectTransform.offsetMin = new Vector2(16f, 0f); eTitle.rectTransform.offsetMax = new Vector2(-14f, -4f);
            var epBg = MakeSolid(eBox.transform, "EPBg", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.02f, 0.09f, 0.94f));
            epBg.GetComponent<RectTransform>().offsetMin = new Vector2(16f, 28f); epBg.GetComponent<RectTransform>().offsetMax = new Vector2(-14f, 40f);
            var epf = MakeFillBar(epBg.transform, "EPF", Vector2.zero, Vector2.one, new Color(0.84f, 0.45f, 1f, 1f));
            epf.fillAmount = Mathf.Clamp01(s.gachaEpicPity / (float)MusouSaveSystem.GachaEpicHardPity);
            var eSub = MakeText(eBox.transform, "ES", $"再抽 {epicRem} 抽必出紫/橙/红高阶装备", 12, TextAnchor.MiddleLeft, ColMuted, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
            eSub.rectTransform.offsetMin = new Vector2(16f, 4f); eSub.rectTransform.offsetMax = new Vector2(-14f, 24f);

            // Lifetime Stats Strip
            var stBox = MakeSolid(leftCard.transform, "StatBox", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.04f, 0.16f, 0.80f));
            stBox.GetComponent<RectTransform>().offsetMin = new Vector2(20f, -396f); stBox.GetComponent<RectTransform>().offsetMax = new Vector2(-20f, -322f);
            var stT = MakeText(stBox.transform, "T",
                $"历史累计祈愿：{s.gachaTotalPulls} 抽\n当前祈愿符：{s.wishTickets} 张  ·  绯月灵玉：{s.spiritJade}\n（符不够时耗 {MusouSaveSystem.GachaJadePerTicket} 绯月灵玉 / 抽补差）",
                13, TextAnchor.MiddleLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            stT.lineSpacing = 1.28f; stT.rectTransform.offsetMin = new Vector2(16f, 6f); stT.rectTransform.offsetMax = new Vector2(-12f, -6f);

            // Bottom 2 Utility Buttons: Pull History & Drop Rates!
            var uRow = new GameObject("UtilBtns", typeof(RectTransform)); uRow.transform.SetParent(leftCard.transform, false);
            var urt = uRow.GetComponent<RectTransform>(); urt.anchorMin = new Vector2(0f, 0f); urt.anchorMax = new Vector2(1f, 0f);
            urt.offsetMin = new Vector2(20f, 22f); urt.offsetMax = new Vector2(-20f, 70f);
            var uhl = uRow.AddComponent<HorizontalLayoutGroup>(); uhl.spacing = 10f; uhl.childControlWidth = true; uhl.childControlHeight = true; uhl.childForceExpandWidth = true;
            MakeButton(uRow.transform, "祈愿记录", false, ShowGachaHistoryPopup, 15, 46f, 2.75f);
            MakeButton(uRow.transform, "概率公示", false, ShowGachaRatesPopup, 15, 46f, 2.75f);

            // === RIGHT FLOATING FEATURED MYTHIC PRIZE CARD ===
            var rightCard = MakeSolid(win.transform, "GachaPrizeCard", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-224f, 24f), new Vector2(362f, 446f), new Color(0.06f, 0.03f, 0.13f, 0.84f));
            MakeSolid(rightCard.transform, "TopStrip", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 4f), ColGold);
            var rcHdr = MakeText(rightCard.transform, "H", "★  终极红品神器一览  ★", 19, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            rcHdr.fontStyle = FontStyle.Bold; rcHdr.rectTransform.offsetMin = new Vector2(12f, -52f); rcHdr.rectTransform.offsetMax = new Vector2(-12f, -12f); AddCrispOutline(rcHdr.gameObject, 1.3f);

            SpawnSunburst(rightCard.transform, new Vector2(0f, 66f), 220f, new Color(1f, 0.30f, 0.42f, 0.85f), 20f);
            var mSlot = new GameObject("MythSlot", typeof(RectTransform)); mSlot.transform.SetParent(rightCard.transform, false);
            var msrt = mSlot.GetComponent<RectTransform>(); msrt.anchorMin = msrt.anchorMax = new Vector2(0.5f, 1f); msrt.anchoredPosition = new Vector2(0f, -148f); msrt.sizeDelta = new Vector2(146f, 146f);
            mSlot.AddComponent<Image>().sprite = _spRaritySlots[4];
            var mIco = new GameObject("I", typeof(RectTransform)); mIco.transform.SetParent(mSlot.transform, false);
            var mirt = mIco.GetComponent<RectTransform>(); mirt.anchorMin = mirt.anchorMax = Vector2.one * 0.5f; mirt.sizeDelta = new Vector2(108f, 108f);
            var mii = mIco.AddComponent<Image>(); mii.sprite = _gm.Visuals.LoadSprite("Art/MusouUI/icon_wp_mythic"); mii.preserveAspect = true;
            var mip = mIco.AddComponent<UiSpinAndPulse>(); mip.SpinSpeed = 0f; mip.PulseAmp = 0.05f; mip.PulseFreq = 3.2f;

            var mName = MakeText(rightCard.transform, "MN", "绝世·星见神刀·残月", 20, TextAnchor.MiddleCenter, ColCrimson, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            mName.fontStyle = FontStyle.Bold; mName.rectTransform.offsetMin = new Vector2(14f, -264f); mName.rectTransform.offsetMax = new Vector2(-14f, -230f); AddCrispOutline(mName.gameObject, 1.3f);

            var rateSum = MakeText(rightCard.transform, "RS",
                "<color=#FF476B>■ 红品 · 神器：1.2%</color>  (50 抽必出)\n<color=#FFAD38>■ 橙品 · 史诗：5.8%</color>  (高阶武装)\n<color=#D673FF>■ 紫品 · 秘宝：18.0%</color> (10 抽必出)\n<color=#61C7FF>■ 蓝品 · 精良：75.0%</color> (附强化石)",
                14, TextAnchor.UpperLeft, ColIvory, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            rateSum.supportRichText = true; rateSum.lineSpacing = 1.42f;
            rateSum.rectTransform.offsetMin = new Vector2(28f, 22f); rateSum.rectTransform.offsetMax = new Vector2(-18f, -278f);

            // === CENTER RADIANT SACRED LOTUS ORB (Cleanly Open Over Torii!) ===
            SpawnSunburst(win.transform, new Vector2(0f, 44f), 280f, new Color(1f, 0.72f, 0.88f, 0.75f), 16f);
            var orb = new GameObject("SpotIco", typeof(RectTransform)); orb.transform.SetParent(win.transform, false);
            var ort = orb.GetComponent<RectTransform>(); ort.anchorMin = ort.anchorMax = new Vector2(0.5f, 0.54f); ort.sizeDelta = new Vector2(146f, 146f);
            var oim = orb.AddComponent<Image>(); oim.sprite = _gm.Visuals.LoadSprite("Art/MusouUI/icon_act_gacha"); oim.preserveAspect = true;
            var op = orb.AddComponent<UiSpinAndPulse>(); op.SpinSpeed = 0f; op.PulseAmp = 0.06f; op.PulseFreq = 2.8f;

            // === BOTTOM STANDARD COMMERCIAL 1x & 10x PULL BUTTONS (AUTO-SUPPLEMENT IF TICKETS SHORT!) ===
            var btnRow = new GameObject("GachaBtns", typeof(RectTransform)); btnRow.transform.SetParent(win.transform, false);
            var grt = btnRow.GetComponent<RectTransform>(); grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0f);
            grt.anchoredPosition = new Vector2(0f, 84f); grt.sizeDelta = new Vector2(820f, 70f);
            var ghl = btnRow.AddComponent<HorizontalLayoutGroup>(); ghl.spacing = 28f; ghl.childControlWidth = true; ghl.childControlHeight = true; ghl.childForceExpandWidth = true;

            MakeGachaPullButton(btnRow.transform, "祈愿 1 次", 1, crimson: false, badgeText: null, onClick: () => RequestGachaPull(1));
            MakeGachaPullButton(btnRow.transform, "祈愿 10 次", 10, crimson: true, badgeText: "十连必出秘宝+", onClick: () => RequestGachaPull(10));
        }

        private void MakeGachaPullButton(Transform parent, string label, int ticketCost, bool crimson, string badgeText, Action onClick)
        {
            var btnImg = MakeButton(parent, "", crimson, onClick, 20, 68f, 2.05f);
            var mainTxt = MakeText(btnImg.transform, "MainL", label, 22, TextAnchor.MiddleLeft, crimson ? ColGold : ColIvory, new Vector2(0f, 0f), new Vector2(0.62f, 1f), Vector2.zero, Vector2.zero);
            mainTxt.fontStyle = FontStyle.Bold; mainTxt.rectTransform.offsetMin = new Vector2(46f, 0f); AddCrispOutline(mainTxt.gameObject, 1.5f);

            // Ticket cost pill right side of button
            var costChip = MakeSolid(btnImg.transform, "CostChip", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-88f, 0f), new Vector2(118f, 36f), new Color(0.05f, 0.02f, 0.10f, 0.80f));
            var tIco = new GameObject("TI", typeof(RectTransform)); tIco.transform.SetParent(costChip.transform, false);
            var tirt = tIco.GetComponent<RectTransform>(); tirt.anchorMin = tirt.anchorMax = new Vector2(0f, 0.5f); tirt.anchoredPosition = new Vector2(24f, 0f); tirt.sizeDelta = new Vector2(28f, 28f);
            var tii = tIco.AddComponent<Image>(); tii.sprite = _gm.Visuals.LoadSprite("Art/MusouUI/icon_cur_ticket"); tii.preserveAspect = true;
            bool hasEnough = _gm.Save != null && _gm.Save.wishTickets >= ticketCost;
            var ct = MakeText(costChip.transform, "CT", $"× {ticketCost}", 17, TextAnchor.MiddleLeft, hasEnough ? ColGold : ColSakura, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ct.fontStyle = FontStyle.Bold; ct.rectTransform.offsetMin = new Vector2(44f, 0f); AddCrispOutline(ct.gameObject, 1.2f);

            if (!string.IsNullOrEmpty(badgeText))
            {
                var rib = MakeSolid(btnImg.transform, "TenBadge", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-86f, 8f), new Vector2(146f, 26f), new Color(0.86f, 0.14f, 0.24f, 0.98f));
                MakeSolid(rib.transform, "BLine", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), ColGold);
                var rt = MakeText(rib.transform, "T", badgeText, 13, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                rt.fontStyle = FontStyle.Bold; AddCrispOutline(rt.gameObject, 1.1f);
            }
        }

        public void RequestGachaPull(int count)
        {
            var s = _gm.Save; if (s == null) return;
            MusouSaveSystem.ComputeGachaCost(s, count, out int tUsed, out int tMiss, out int sNeed);
            if (tMiss == 0)
            {
                ExecuteGachaPull(count, allowSoulSupplement: false);
            }
            else
            {
                ShowGachaSupplementConfirm(count);
            }
        }

        public void ShowGachaSupplementConfirm(int count)
        {
            CloseGachaOverlay();
            _gachaFxRoot.SetActive(true);
            var s = _gm.Save;
            MusouSaveSystem.ComputeGachaCost(s, count, out int tUsed, out int tMiss, out int jNeed);
            bool canAfford = s.spiritJade >= jNeed;

            MakeSolid(_gachaFxRoot.transform, "Veil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.06f, 0.80f));
            var win = Make9Slice(_gachaFxRoot.transform, "ConfirmWin", Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(680f, 410f), 1.6f);
            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.68f, 0.52f, 0.64f, 0.42f), 22f);

            var hdr = MakeText(win.transform, "H", "祈愿符不足 · 绯月灵玉补差确认", 26, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            hdr.fontStyle = FontStyle.Bold; hdr.rectTransform.offsetMin = new Vector2(32f, -84f); hdr.rectTransform.offsetMax = new Vector2(-32f, -34f); AddCrispOutline(hdr.gameObject, 1.5f);

            string bodyMsg = tUsed > 0
                ? $"本次【祈愿 {count} 次】需要 {count} 张祈愿符。\n您当前拥有 <color=#F6D17A>{tUsed} 张</color> 祈愿符，还差 <color=#FF78B0>{tMiss} 张</color>。\n是否消耗剩余 <color=#F6D17A>{tUsed} 张祈愿符</color> + <color=#FF78A4>{jNeed} 绯月灵玉</color> 补足并立即祈愿？"
                : $"您当前暂无祈愿符，本次【祈愿 {count} 次】需补足 <color=#FF78B0>{tMiss} 张</color> 祈愿符。\n是否消耗 <color=#FF78A4>{jNeed} 绯月灵玉</color>（{MusouSaveSystem.GachaJadePerTicket} 灵玉 / 抽）进行祈愿？";
            var msgT = MakeText(win.transform, "Msg", bodyMsg, 17, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            msgT.supportRichText = true; msgT.horizontalOverflow = HorizontalWrapMode.Wrap; msgT.lineSpacing = 1.42f;
            msgT.rectTransform.offsetMin = new Vector2(44f, -206f); msgT.rectTransform.offsetMax = new Vector2(-44f, -94f);

            // Visual Cost Pill Row
            var costBox = MakeSolid(win.transform, "CostBox", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 138f), new Vector2(560f, 54f), new Color(0.06f, 0.03f, 0.13f, 0.88f));
            MakeSolid(costBox.transform, "TopL", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), canAfford ? ColGold : ColCrimson);
            string costSummary = canAfford
                ? $"本次消耗：{(tUsed > 0 ? $"祈愿符 ×{tUsed}  +  " : "")}绯月灵玉 ×{jNeed}    （当前灵玉：{s.spiritJade}）"
                : $"绯月灵玉不足！还差 {jNeed - s.spiritJade} 灵玉（通过首通关卡、悬赏、签到、登塔获取！）";
            var cstT = MakeText(costBox.transform, "T", costSummary, 14, TextAnchor.MiddleCenter, canAfford ? ColGold : ColCrimson, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            cstT.fontStyle = FontStyle.Bold; AddCrispOutline(cstT.gameObject, 1.1f);

            var bRow = new GameObject("Btns", typeof(RectTransform)); bRow.transform.SetParent(win.transform, false);
            var brt = bRow.GetComponent<RectTransform>(); brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f);
            brt.offsetMin = new Vector2(56f, 44f); brt.offsetMax = new Vector2(-56f, 102f);
            var bhl = bRow.AddComponent<HorizontalLayoutGroup>(); bhl.spacing = 20f; bhl.childControlWidth = true; bhl.childControlHeight = true; bhl.childForceExpandWidth = true;

            MakeButton(bRow.transform, "取消", false, CloseGachaOverlay, 18, 54f, 2.4f);
            if (canAfford)
            {
                MakeButton(bRow.transform, $"确认补 {jNeed} 灵玉并祈愿 ▶", true, () =>
                {
                    CloseGachaOverlay();
                    ExecuteGachaPull(count, allowSoulSupplement: true);
                }, 18, 54f, 2.3f);
            }
        }

        private void ExecuteGachaPull(int count, bool allowSoulSupplement)
        {
            var s = _gm.Save;
            if (!MusouSaveSystem.TryPerformGachaPulls(s, count, allowSoulSupplement, out var items, out int stones, out bool hitMythic, out string msg))
            {
                ShowToast(msg);
                return;
            }
            if (items.Count > 0) { _lastGachaDrop = items[items.Count - 1]; _lastGachaStones = stones; }
            RefreshModalHeader(TownModalKind.WishGacha);
            RefreshMainTownHUD();
            PlayGachaSummonSequence(items, stones, hitMythic);
        }

        public void PlayGachaSummonSequence(List<EquipItem> items, int bonusStones, bool hitMythic, float startAtPhaseTime = 0f)
        {
            CloseGachaOverlay();
            _gachaFxRoot.SetActive(true);
            _gachaSkipRequested = false;
            _gachaAnimRoutine = StartCoroutine(GachaCutsceneCoroutine(items, bonusStones, hitMythic, startAtPhaseTime));
        }

        private IEnumerator GachaCutsceneCoroutine(List<EquipItem> items, int bonusStones, bool hitMythic, float startTime)
        {
            // AAA GENSHIN / HONKAI-STYLE PAINTED COSMOS MULTI-METEOR WISHING SEQUENCE!
            ItemRarity bestRar = ItemRarity.Rare;
            foreach (var it in items) if (it.rarity > bestRar) bestRar = it.rarity;
            Color peakCol = MusouDatabase.GetRarityColor(bestRar);
            Color trailCol = bestRar == ItemRarity.Mythic ? new Color(1.00f, 0.28f, 0.42f, 1f)
                           : bestRar == ItemRarity.Legendary ? new Color(1.00f, 0.82f, 0.30f, 1f)
                           : bestRar == ItemRarity.Epic ? new Color(0.86f, 0.48f, 1.00f, 1f)
                           : new Color(0.42f, 0.84f, 1.00f, 1f);

            // 1. Opaque Painted Starry Shrine Night Cosmos Backdrop (Slow Dramatic Camera Zoom!)
            MakeSolid(_gachaFxRoot.transform, "CosmosOpaque", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.02f, 0.08f, 1.0f));
            var skyGo = new GameObject("StarryCosmos", typeof(RectTransform)); skyGo.transform.SetParent(_gachaFxRoot.transform, false);
            var skyRt = skyGo.GetComponent<RectTransform>(); skyRt.anchorMin = Vector2.zero; skyRt.anchorMax = Vector2.one; skyRt.offsetMin = Vector2.zero; skyRt.offsetMax = Vector2.zero;
            var skyImg = skyGo.AddComponent<Image>(); skyImg.sprite = _spGachaCosmos; skyImg.preserveAspect = false; skyImg.color = Color.white; skyImg.raycastTarget = false;

            // Subtle atmospheric aura glow centered in sky
            var auraGo = new GameObject("CosmosAura", typeof(RectTransform)); auraGo.transform.SetParent(_gachaFxRoot.transform, false);
            var auraRt = auraGo.GetComponent<RectTransform>(); auraRt.anchorMin = auraRt.anchorMax = new Vector2(0.5f, 0.52f); auraRt.sizeDelta = new Vector2(1150f, 1150f);
            var auraImg = auraGo.AddComponent<Image>(); auraImg.sprite = _spSunburst; auraImg.color = new Color(trailCol.r, trailCol.g, trailCol.b, 0f); auraImg.raycastTarget = false;

            // 2. Drifting Cherry Blossom Petals & Twinkling Stardust Across the Painted Cosmos!
            var spPetal = _gm.Visuals.LoadSprite("Art/VFX/vfx_sakura_petal");
            var spStar = _gm.Visuals.LoadSprite("Art/VFX/vfx_parry_star");
            var rng = new System.Random(items.Count * 1337 + _gm.Save.gachaTotalPulls);
            var petals = new List<(RectTransform rt, Vector2 v, float spin, Image img)>();
            for (int i = 0; i < 28; i++)
            {
                var pGo = new GameObject("GPetal_" + i, typeof(RectTransform)); pGo.transform.SetParent(_gachaFxRoot.transform, false);
                var prt = pGo.GetComponent<RectTransform>(); prt.anchorMin = prt.anchorMax = Vector2.one * 0.5f;
                prt.anchoredPosition = new Vector2((float)(rng.NextDouble() * 2000 - 1000), (float)(rng.NextDouble() * 1100 - 550));
                float sz = (float)(16.0 + rng.NextDouble() * 26.0);
                prt.sizeDelta = new Vector2(sz, sz);
                var pim = pGo.AddComponent<Image>();
                pim.sprite = (i % 3 == 0 && spStar != null) ? spStar : spPetal;
                pim.color = (i % 3 == 0) ? new Color(trailCol.r, trailCol.g, trailCol.b, 0.85f) : new Color(1f, 0.78f, 0.90f, 0.78f);
                pim.raycastTarget = false;
                petals.Add((prt, new Vector2((float)(-90 - rng.NextDouble() * 160), (float)(-50 - rng.NextDouble() * 90)), (float)(rng.NextDouble() * 220 - 110), pim));
            }

            // 3. Delicate Distant Shrine Constellation Ring (Crisp & Subtle — NOT a giant ugly flat pentagram!)
            var sealGo = new GameObject("ConstellationRing", typeof(RectTransform)); sealGo.transform.SetParent(_gachaFxRoot.transform, false);
            var sealRt = sealGo.GetComponent<RectTransform>(); sealRt.anchorMin = sealRt.anchorMax = new Vector2(0.5f, 0.50f); sealRt.sizeDelta = new Vector2(460f, 460f);
            var sealImg = sealGo.AddComponent<Image>(); sealImg.sprite = _gm.Visuals.LoadSprite("Art/VFX/vfx_magic_seal"); sealImg.color = new Color(trailCol.r, trailCol.g, trailCol.b, 0f); sealImg.raycastTarget = false;

            // 4. Dazzling Multi-Comet Wishing Starfall (Hand-Painted `vfx_gacha_meteor` + Companion Shooting Stars!)
            int cometCnt = items.Count > 1 ? 6 : 1;
            var comets = new List<(RectTransform rt, Image img, Vector2 p0, Vector2 p1, float delay, float scale, Color col)>();
            for (int c = 0; c < cometCnt; c++)
            {
                bool isMain = (c == 0);
                var mGo = new GameObject("WishComet_" + c, typeof(RectTransform)); mGo.transform.SetParent(_gachaFxRoot.transform, false);
                var mRt = mGo.GetComponent<RectTransform>(); mRt.anchorMin = mRt.anchorMax = Vector2.one * 0.5f;
                float offY = isMain ? 0f : (c % 2 == 1 ? 1f : -1f) * (95f + c * 42f);
                float offX = isMain ? 0f : -120f * c;
                Vector2 p0 = new Vector2(-1280f + offX, 540f + offY * 0.7f);
                Vector2 p1 = isMain ? new Vector2(180f, -60f) : new Vector2(1050f, -380f + offY);
                float ang = Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg;
                mRt.localRotation = Quaternion.Euler(0f, 0f, ang);
                mRt.sizeDelta = isMain ? new Vector2(960f, 480f) : new Vector2(540f, 270f);
                mRt.anchoredPosition = p0;
                var mImg = mGo.AddComponent<Image>();
                mImg.sprite = _spGachaMeteor != null ? _spGachaMeteor : spStar;
                mImg.preserveAspect = true; mImg.raycastTarget = false;
                Color cCol = isMain ? trailCol : (c % 2 == 0 ? new Color(0.56f, 0.88f, 1.00f, 0.90f) : new Color(0.92f, 0.62f, 1.00f, 0.90f));
                mImg.color = new Color(cCol.r, cCol.g, cCol.b, 0f);
                mGo.SetActive(false);
                comets.Add((mRt, mImg, p0, p1, isMain ? 0.36f : (0.44f + c * 0.08f), isMain ? 1.0f : 0.68f, cCol));
            }

            // 5. Expanding Supernova Shockwave Ring + Painted Sumi-e Subtitle Banner
            var shockGo = new GameObject("ImpactShockwave", typeof(RectTransform)); shockGo.transform.SetParent(_gachaFxRoot.transform, false);
            var shockRt = shockGo.GetComponent<RectTransform>(); shockRt.anchorMin = shockRt.anchorMax = new Vector2(0.5f, 0.50f); shockRt.sizeDelta = new Vector2(620f, 620f);
            var shockImg = shockGo.AddComponent<Image>(); shockImg.sprite = spStar; shockImg.color = new Color(peakCol.r, peakCol.g, peakCol.b, 0f); shockImg.raycastTarget = false;

            string dramaStr = bestRar == ItemRarity.Mythic ? "★  苍穹赤星降世 · 绝世红品神器现身！！  ★"
                            : bestRar == ItemRarity.Legendary ? "★  金芒破晓 · 橙品史诗降临！  ★"
                            : bestRar == ItemRarity.Epic ? "✦  紫电惊鸿 · 秘宝降临！  ✦"
                            : "✦  星河祈愿 · 灵玉降神  ✦";
            var dBanner = new GameObject("DramaBanner", typeof(RectTransform)); dBanner.transform.SetParent(_gachaFxRoot.transform, false);
            var dbrt = dBanner.GetComponent<RectTransform>(); dbrt.anchorMin = dbrt.anchorMax = new Vector2(0.5f, 0.12f); dbrt.sizeDelta = new Vector2(880f, 78f);
            var dbCg = dBanner.AddComponent<CanvasGroup>(); dbCg.alpha = 0f; dbCg.blocksRaycasts = false;
            var dbImg = dBanner.AddComponent<Image>(); dbImg.sprite = _gm.Visuals.LoadSprite("Art/MusouUI/ui_toast_ribbon"); dbImg.type = Image.Type.Sliced; dbImg.pixelsPerUnitMultiplier = 2.0f; dbImg.raycastTarget = false;
            var dramaTxt = MakeText(dBanner.transform, "Drama", dramaStr, 24, TextAnchor.MiddleCenter, peakCol, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dramaTxt.fontStyle = FontStyle.Bold; dramaTxt.raycastTarget = false; AddCrispOutline(dramaTxt.gameObject, 1.8f);

            var flashGo = MakeSolid(_gachaFxRoot.transform, "Flash", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 0.96f, 0.92f, 0f));
            var flashImg = flashGo.GetComponent<Image>(); flashImg.raycastTarget = false;

            var skipBtn = MakeButton(_gachaFxRoot.transform, "跳过动画 ▶▶", false, () => _gachaSkipRequested = true, 16, 44f, 2.65f);
            var skrt = skipBtn.GetComponent<RectTransform>(); skrt.anchorMin = skrt.anchorMax = new Vector2(1f, 1f);
            skrt.anchoredPosition = new Vector2(-118f, -52f); skrt.sizeDelta = new Vector2(158f, 44f);

            _gm.Sfx.Play("kanji", 0.55f);

            float t = startTime;
            bool meteorSfxPlayed = startTime > 0.42f;
            bool impactSfxPlayed = startTime > 1.38f;
            while (t < 1.82f && !_gachaSkipRequested)
            {
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                t += dt;

                // Continuous cinematic cosmos zoom & drifting petals!
                skyRt.localScale = Vector3.one * Mathf.Lerp(1.00f, 1.14f, Mathf.Clamp01(t / 1.80f));
                for (int i = 0; i < petals.Count; i++)
                {
                    var pt = petals[i];
                    pt.rt.anchoredPosition += pt.v * dt;
                    pt.rt.Rotate(0f, 0f, pt.spin * dt);
                }

                // Subtle gathering sky glow & distant constellation seal
                float p1 = Mathf.Clamp01(t / 1.45f);
                auraRt.Rotate(0f, 0f, -24f * dt);
                auraRt.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.42f, p1);
                auraImg.color = new Color(trailCol.r, trailCol.g, trailCol.b, Mathf.Sin(p1 * Mathf.PI) * 0.22f);

                sealRt.Rotate(0f, 0f, (42f + p1 * 110f) * dt);
                sealRt.localScale = Vector3.one * Mathf.Lerp(0.42f, 1.15f, p1);
                sealImg.color = new Color(trailCol.r, trailCol.g, trailCol.b, Mathf.Sin(p1 * Mathf.PI) * 0.42f);

                // Phase 2: Multi-Meteor Painted Starfall across the Starry Sky!
                if (t >= 0.36f && !meteorSfxPlayed)
                {
                    meteorSfxPlayed = true;
                    _gm.Sfx.Play(bestRar >= ItemRarity.Legendary ? "ultimate" : "dash", 0.78f);
                }
                for (int c = 0; c < comets.Count; c++)
                {
                    var cm = comets[c];
                    if (t < cm.delay) continue;
                    cm.rt.gameObject.SetActive(true);
                    float mp = Mathf.Clamp01((t - cm.delay) / (c == 0 ? 1.02f : 0.88f));
                    float ease = mp * mp * (3f - 2f * mp);
                    cm.rt.anchoredPosition = Vector2.Lerp(cm.p0, cm.p1, ease);
                    float sc = cm.scale * Mathf.Lerp(0.75f, c == 0 ? 1.28f : 0.92f, ease);
                    cm.rt.localScale = Vector3.one * sc;
                    // Mid-flight Dramatic Rarity Metamorphosis (Blue/Gold -> Blazing Crimson for Mythic!)
                    Color curC = (c == 0 && bestRar == ItemRarity.Mythic && mp < 0.38f) ? new Color(1.00f, 0.84f, 0.32f, 1f) : cm.col;
                    float a = Mathf.Clamp01(mp * 4.5f) * (c == 0 ? 1.0f : Mathf.Clamp01((1f - mp) * 3.5f));
                    cm.img.color = new Color(curC.r, curC.g, curC.b, a);
                }

                dbCg.alpha = Mathf.Clamp01((t - 0.58f) * 3.0f);

                // Phase 3: Starburst Supernova Flash Impact!
                if (t >= 1.36f)
                {
                    if (!impactSfxPlayed)
                    {
                        impactSfxPlayed = true;
                        _gm.Sfx.Play(bestRar >= ItemRarity.Legendary ? "victory" : "chest", 0.90f);
                    }
                    float fp = Mathf.Clamp01((t - 1.36f) / 0.44f);
                    shockRt.localScale = Vector3.one * Mathf.Lerp(0.35f, 3.2f, fp);
                    shockRt.Rotate(0f, 0f, 160f * dt);
                    shockImg.color = new Color(peakCol.r, peakCol.g, peakCol.b, Mathf.Sin(fp * Mathf.PI) * 0.92f);

                    float fa = fp < 0.36f ? (fp / 0.36f) : (1f - (fp - 0.36f) / 0.64f);
                    flashImg.color = new Color(Mathf.Lerp(1f, peakCol.r, 0.22f), Mathf.Lerp(1f, peakCol.g, 0.22f), Mathf.Lerp(1f, peakCol.b, 0.22f), Mathf.Clamp01(fa) * 0.96f);
                }

                yield return null;
            }

            BuildGachaRevealShowcase(items, bonusStones, hitMythic, bestRar);
            _gachaAnimRoutine = null;
        }

        public void BuildGachaRevealShowcase(List<EquipItem> items, int bonusStones, bool hitMythic, ItemRarity bestRar)
        {
            foreach (Transform c in _gachaFxRoot.transform) Destroy(c.gameObject);
            _gachaFxRoot.SetActive(true);
            var s = _gm.Save;
            bool isTen = items.Count > 1;
            Color peakCol = MusouDatabase.GetRarityColor(bestRar);

            // Radiant dark starry shrine reveal backdrop (100% opaque base + crisp altar art overlay!)
            MakeSolid(_gachaFxRoot.transform, "RevBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.025f, 0.012f, 0.065f, 1.0f));
            AddMaskedBackdrop(_gachaFxRoot.transform, "Art/MusouUI/bg_wish_gacha_altar", new Color(0.75f, 0.66f, 0.85f, 0.36f), 0f);

            // Celebratory Header Banner
            var hdrBar = MakeSolid(_gachaFxRoot.transform, "RevHdr", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(1280f, 104f),
                hitMythic ? new Color(0.52f, 0.08f, 0.16f, 0.92f) : new Color(0.10f, 0.05f, 0.20f, 0.88f));
            MakeSolid(hdrBar.transform, "TopL", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 3f), peakCol);
            string hTitle = hitMythic ? "★  绝世红品神器降临 · 欧气冲天！！  ★"
                          : bestRar == ItemRarity.Legendary ? "★  史诗出金 · 妖玉祈愿大丰收！  ★"
                          : (isTen ? "✦  十连祈愿结果揭晓  ✦" : $"✦  祈愿降神 · 【{MusouDatabase.GetRarityName(bestRar)}】  ✦");
            var ht = MakeText(hdrBar.transform, "T", hTitle, 34, TextAnchor.MiddleCenter, hitMythic ? ColGold : peakCol, new Vector2(0f, 0.44f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            ht.fontStyle = FontStyle.Bold; AddCrispOutline(ht.gameObject, 1.8f);

            int remMyth = Mathf.Max(1, MusouSaveSystem.GachaMythicHardPity - s.gachaMythicPity);
            string subInfo = hitMythic
                ? $"附赠强化石 +{bonusStones}   |   ★ 红品神器大保底已触发并自动清零！（下一轮 50 抽保底重新计数）"
                : $"附赠强化石 +{bonusStones}   |   已累计 {s.gachaTotalPulls} 抽 · 距【红品神器】大保底还剩 {remMyth} 抽（当前 {s.gachaMythicPity}/{MusouSaveSystem.GachaMythicHardPity}）";
            var st = MakeText(hdrBar.transform, "Sub", subInfo, 16, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 0f), new Vector2(1f, 0.44f), Vector2.zero, Vector2.zero);
            st.fontStyle = FontStyle.Bold; AddCrispOutline(st.gameObject, 1.2f);

            if (!isTen && items.Count == 1)
            {
                // === SINGLE PULL GIANT SPOTLIGHT SHOWCASE ===
                var it = items[0];
                Color rc = MusouDatabase.GetRarityColor(it.rarity);
                SpawnSunburst(_gachaFxRoot.transform, new Vector2(0f, 52f), 460f, new Color(rc.r, rc.g, rc.b, 0.92f), 22f);

                var slot = CreateJewelSlotCell(_gachaFxRoot.transform, it, false, showEquipTag: false, slotSize: 184f, emptyHint: "", onClick: null);
                var srt = slot.GetComponent<RectTransform>(); srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f); srt.anchoredPosition = new Vector2(0f, 52f);
                var sp = slot.AddComponent<UiSpinAndPulse>(); sp.SpinSpeed = 0f; sp.PulseAmp = 0.04f; sp.PulseFreq = 3.0f;

                var card = MakeSolid(_gachaFxRoot.transform, "SingleInfo", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -144f), new Vector2(760f, 134f), new Color(0.08f, 0.04f, 0.16f, 0.90f));
                MakeSolid(card.transform, "Line", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 3f), rc);
                var nm = MakeText(card.transform, "Nm", $"【{MusouDatabase.GetRarityName(it.rarity)}】  {it.name}", 28, TextAnchor.MiddleCenter, rc, new Vector2(0f, 0.48f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                nm.fontStyle = FontStyle.Bold; AddCrispOutline(nm.gameObject, 1.5f);
                var dt = MakeText(card.transform, "Dt", $"综合战力 {it.GetPowerScore()}   |   {FormatItemShortStats(it)}   ·   已自动收入神兵行囊！", 17, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 0f), new Vector2(1f, 0.48f), Vector2.zero, Vector2.zero);
                AddCrispOutline(dt.gameObject, 1.1f);
            }
            else
            {
                // === 10-PULL GENSHIN / HoK 5x2 GLOWING JEWEL CARD REVEAL GRID ===
                var grid = new GameObject("TenPullGrid", typeof(RectTransform)); grid.transform.SetParent(_gachaFxRoot.transform, false);
                var grt = grid.GetComponent<RectTransform>(); grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
                grt.anchoredPosition = new Vector2(0f, -6f); grt.sizeDelta = new Vector2(1500f, 500f);
                var gl = grid.AddComponent<GridLayoutGroup>(); gl.cellSize = new Vector2(284f, 236f); gl.spacing = new Vector2(16f, 18f);
                gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 5;

                // Sort highlight or preserve pull order? Preserve pull order (authentic gacha thrill!)
                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i];
                    Color rc = MusouDatabase.GetRarityColor(it.rarity);
                    bool hi = it.rarity >= ItemRarity.Epic;
                    Color pTint = it.rarity == ItemRarity.Mythic ? new Color(1.32f, 0.82f, 0.90f, 0.98f)
                                : it.rarity == ItemRarity.Legendary ? new Color(1.24f, 1.06f, 0.84f, 0.96f)
                                : it.rarity == ItemRarity.Epic ? new Color(1.06f, 0.86f, 1.24f, 0.94f)
                                : new Color(0.92f, 0.96f, 1.06f, 0.92f);
                    var cell = MakePlaque(grid.transform, "GCard_" + i, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(284f, 236f), 2.15f, pTint);
                    var pop = cell.AddComponent<UiPopInBounce>(); pop.Delay = i * 0.055f; pop.Duration = 0.24f;

                    // Top-Left Rarity Badge Ribbon!
                    var rTag = MakeSolid(cell.transform, "RTag", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -20f), new Vector2(74f, 22f),
                        new Color(rc.r * 0.42f, rc.g * 0.34f, rc.b * 0.42f, 0.96f));
                    var rtt = MakeText(rTag.transform, "T", MusouDatabase.GetRarityName(it.rarity), 13, TextAnchor.MiddleCenter, it.rarity >= ItemRarity.Legendary ? ColGold : ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    rtt.fontStyle = FontStyle.Bold; AddCrispOutline(rtt.gameObject, 1.1f);

                    if (hi)
                        SpawnSunburst(cell.transform, new Vector2(0f, 24f), it.rarity == ItemRarity.Mythic ? 200f : 168f, new Color(rc.r, rc.g, rc.b, it.rarity == ItemRarity.Mythic ? 0.95f : 0.72f), it.rarity == ItemRarity.Mythic ? 28f : 18f);

                    var slot = CreateJewelSlotCell(cell.transform, it, false, showEquipTag: false, slotSize: 122f, emptyHint: "", onClick: null);
                    var srt = slot.GetComponent<RectTransform>(); srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f); srt.anchoredPosition = new Vector2(0f, -88f);

                    var nm = MakeText(cell.transform, "Nm", it.name, 16, TextAnchor.MiddleCenter, rc, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 48f), new Vector2(0f, 28f));
                    nm.fontStyle = FontStyle.Bold; nm.rectTransform.offsetMin = new Vector2(10f, 36f); nm.rectTransform.offsetMax = new Vector2(-10f, 64f);
                    AddCrispOutline(nm.gameObject, 1.2f);

                    var pwr = MakeText(cell.transform, "Pwr", $"战力 {it.GetPowerScore()}  ·  {FormatItemShortStats(it)}", 12, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
                    pwr.rectTransform.offsetMin = new Vector2(8f, 12f); pwr.rectTransform.offsetMax = new Vector2(-8f, 34f);
                }
            }

            // Bottom Action Buttons Row!
            var bRow = new GameObject("RevBtns", typeof(RectTransform)); bRow.transform.SetParent(_gachaFxRoot.transform, false);
            var brt = bRow.GetComponent<RectTransform>(); brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 84f); brt.sizeDelta = new Vector2(960f, 62f);
            var bhl = bRow.AddComponent<HorizontalLayoutGroup>(); bhl.spacing = 22f; bhl.childControlWidth = true; bhl.childControlHeight = true; bhl.childForceExpandWidth = true;

            MakeButton(bRow.transform, "返回祈愿神坛", false, () => { CloseGachaOverlay(); OpenTownModal(TownModalKind.WishGacha); }, 18, 58f, 2.3f);
            MakeButton(bRow.transform, "前往行囊换装强化", false, () => { CloseGachaOverlay(); OpenTownModal(TownModalKind.BagForge); }, 18, 58f, 2.3f);
            MakeButton(bRow.transform, isTen ? "再来 10 连！ ▶" : "再来 1 次！ ▶", true, () => RequestGachaPull(isTen ? 10 : 1), 19, 58f, 2.2f);
        }

        private void ShowGachaHistoryPopup()
        {
            CloseGachaOverlay();
            _gachaFxRoot.SetActive(true);
            var s = _gm.Save;

            MakeSolid(_gachaFxRoot.transform, "Veil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.06f, 0.82f));
            var win = Make9Slice(_gachaFxRoot.transform, "HistWin", Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(920f, 760f), 1.55f);
            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_bounty_hall", new Color(0.68f, 0.56f, 0.64f, 0.38f), 22f);

            var hdr = MakeText(win.transform, "H", $"祈愿历史记录（总计 {s.gachaTotalPulls} 抽 · 当前红品保底 {s.gachaMythicPity}/{MusouSaveSystem.GachaMythicHardPity}）",
                23, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            hdr.fontStyle = FontStyle.Bold; hdr.rectTransform.offsetMin = new Vector2(36f, -84f); hdr.rectTransform.offsetMax = new Vector2(-36f, -34f); AddCrispOutline(hdr.gameObject, 1.4f);

            var listBox = MakeSolid(win.transform, "ListBox", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.12f, 0.84f));
            listBox.GetComponent<RectTransform>().offsetMin = new Vector2(40f, 108f); listBox.GetComponent<RectTransform>().offsetMax = new Vector2(-40f, -96f);

            if (s.gachaHistory == null || s.gachaHistory.Count == 0)
            {
                MakeText(listBox.transform, "Empty", "暂无祈愿记录，点击【祈愿 1 次】或【祈愿 10 次】开启您的欧皇之旅！", 18, TextAnchor.MiddleCenter, ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
            else
            {
                var col = new GameObject("Rows", typeof(RectTransform)); col.transform.SetParent(listBox.transform, false);
                var crt = col.GetComponent<RectTransform>(); crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
                crt.offsetMin = new Vector2(18f, 14f); crt.offsetMax = new Vector2(-18f, -14f);
                var vl = col.AddComponent<VerticalLayoutGroup>(); vl.spacing = 6f; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;

                int showCnt = Mathf.Min(15, s.gachaHistory.Count);
                for (int i = 0; i < showCnt; i++)
                {
                    string raw = s.gachaHistory[i];
                    int rIdx = 1; string line = raw;
                    int bar = raw.IndexOf('|');
                    if (bar > 0) { int.TryParse(raw.Substring(0, bar), out rIdx); line = raw.Substring(bar + 1); }
                    Color rc = MusouDatabase.GetRarityColor((ItemRarity)Mathf.Clamp(rIdx, 0, 4));
                    var row = MakeSolid(col.transform, "HR_" + i, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(800f, 30f),
                        rIdx >= 3 ? new Color(0.24f, 0.08f, 0.14f, 0.82f) : new Color(0.10f, 0.06f, 0.18f, 0.72f));
                    row.AddComponent<LayoutElement>().preferredHeight = 30f;
                    MakeSolid(row.transform, "Dot", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 0f), new Vector2(4f, 0f), rc);
                    var rt = MakeText(row.transform, "T", line, 15, TextAnchor.MiddleLeft, rc, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    if (rIdx >= 3) rt.fontStyle = FontStyle.Bold;
                    rt.rectTransform.offsetMin = new Vector2(18f, 0f); rt.rectTransform.offsetMax = new Vector2(-12f, 0f);
                }
            }

            var clBtn = MakeButton(win.transform, "关闭记录", true, CloseGachaOverlay, 18, 52f, 2.4f);
            var clrt = clBtn.GetComponent<RectTransform>(); clrt.anchorMin = clrt.anchorMax = new Vector2(0.5f, 0f);
            clrt.anchoredPosition = new Vector2(0f, 64f); clrt.sizeDelta = new Vector2(240f, 52f);
        }

        private void ShowGachaRatesPopup()
        {
            CloseGachaOverlay();
            _gachaFxRoot.SetActive(true);

            MakeSolid(_gachaFxRoot.transform, "Veil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.06f, 0.82f));
            var win = Make9Slice(_gachaFxRoot.transform, "RatesWin", Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(800f, 580f), 1.55f);
            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.68f, 0.56f, 0.68f, 0.42f), 22f);

            var hdr = MakeText(win.transform, "H", "妖玉祈愿 · 概率公示与保底规则", 26, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            hdr.fontStyle = FontStyle.Bold; hdr.rectTransform.offsetMin = new Vector2(36f, -84f); hdr.rectTransform.offsetMax = new Vector2(-36f, -34f); AddCrispOutline(hdr.gameObject, 1.4f);

            var infoBox = MakeSolid(win.transform, "Info", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.12f, 0.86f));
            infoBox.GetComponent<RectTransform>().offsetMin = new Vector2(44f, 110f); infoBox.GetComponent<RectTransform>().offsetMax = new Vector2(-44f, -96f);
            var txt = MakeText(infoBox.transform, "T",
                "<color=#F6D17A>【基础出货概率（越稀有概率越低）】</color>\n" +
                "  <color=#FF476B>● 红品 · 绝世神器：1.2%</color>（含绝世太刀、战衣、饰品与绯月妖葫芦）\n" +
                "  <color=#FFAD38>● 橙品 · 史诗武装：5.8%</color>（霓虹苍雷、圣殿武装、高阶主动法宝）\n" +
                "  <color=#D673FF>● 紫品 · 秘宝装备：18.0%</color>（穿戴即可实时改变雪音外观）\n" +
                "  <color=#61C7FF>● 蓝品 · 精良装备：75.0%</color>（多余蓝装可回行囊一键熔炼换强化石！）\n\n" +
                "<color=#F6D17A>【双保底机制与清零规则】</color>\n" +
                "  1. <color=#FF476B>红品大保底（50 抽必出）</color>：连续 37 抽未出红品时，从第 38 抽起每抽大幅提升出红概率；\n" +
                "     最多第 50 抽 100% 必出【红品神器】！一旦获得红品神器，大保底计数立即清零。\n" +
                "  2. <color=#D673FF>秘宝小保底（10 抽必出）</color>：每 10 抽必定获得至少 1 件紫品/橙品/红品装备（出货清零）。\n" +
                "  3. <color=#61C7FF>祈愿符补差规则</color>：优先消耗祈愿符；数量不足时弹窗提示按 160 绯月灵玉/张 补差（灵玉通过首通/悬赏/签到/登塔获取）。",
                15, TextAnchor.UpperLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            txt.supportRichText = true; txt.horizontalOverflow = HorizontalWrapMode.Wrap; txt.lineSpacing = 1.42f;
            txt.rectTransform.offsetMin = new Vector2(24f, 16f); txt.rectTransform.offsetMax = new Vector2(-24f, -18f);

            var clBtn = MakeButton(win.transform, "我明白了", true, CloseGachaOverlay, 18, 52f, 2.4f);
            var clrt = clBtn.GetComponent<RectTransform>(); clrt.anchorMin = clrt.anchorMax = new Vector2(0.5f, 0f);
            clrt.anchoredPosition = new Vector2(0f, 64f); clrt.sizeDelta = new Vector2(240f, 52f);
        }

        // --- MODAL 7: TRUE ENDLESS DEMON TOWER (无尽妖塔 · 无限重天 1..∞，每页 20 层)! ---
        private void BuildDemonTowerModal(Transform parent)
        {
            var s = _gm.Save; var st = MusouSaveSystem.ComputeHeroStats(s);
            int maxUnlockedFloor = Mathf.Max(1, s.highestTowerFloor + 1);
            int maxPage = Mathf.Max(0, (maxUnlockedFloor - 1) / 20);
            _selectedTowerPage = Mathf.Clamp(_selectedTowerPage, 0, maxPage);
            int pageStart = _selectedTowerPage * 20 + 1;
            int pageEnd = pageStart + 19;
            if (_selectedTowerFloor < pageStart || _selectedTowerFloor > Mathf.Min(pageEnd, maxUnlockedFloor))
                _selectedTowerFloor = Mathf.Clamp(_selectedTowerFloor, pageStart, Mathf.Min(pageEnd, maxUnlockedFloor));
            var floorDef = MusouDatabase.CreateTowerFloorStage(_selectedTowerFloor);
            int bossArmorPct = Mathf.RoundToInt(Mathf.Clamp(0.14f + _selectedTowerFloor * 0.022f + 0.08f, 0.14f, 0.68f) * 100f);

            var left = Make9Slice(parent, "TowerListCol", new Vector2(0f, 0f), new Vector2(0.54f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, 0f);
            AddMaskedBackdrop(left.transform, "Art/MusouUI/bg_demon_tower", new Color(0.52f, 0.44f, 0.64f, 0.36f), 24f);
            var h1 = MakeText(left.transform, "H1", $"无尽妖塔（最高第 {s.highestTowerFloor} 层 · 第 {pageStart}-{pageEnd} 层）", 19, TextAnchor.MiddleLeft, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            h1.fontStyle = FontStyle.Bold; h1.rectTransform.offsetMin = new Vector2(36f, -74f); h1.rectTransform.offsetMax = new Vector2(-276f, -36f); AddCrispOutline(h1.gameObject, 1.3f);

            // Infinite Realm Pagination Buttons (◀ 上重天 / 下重天 ▶)
            var pgRow = new GameObject("TowerPgNav", typeof(RectTransform)); pgRow.transform.SetParent(left.transform, false);
            var pgrt = pgRow.GetComponent<RectTransform>(); pgrt.anchorMin = new Vector2(1f, 1f); pgrt.anchorMax = new Vector2(1f, 1f);
            pgrt.offsetMin = new Vector2(-272f, -74f); pgrt.offsetMax = new Vector2(-34f, -38f);
            var pghl = pgRow.AddComponent<HorizontalLayoutGroup>(); pghl.spacing = 8f; pghl.childControlWidth = true; pghl.childControlHeight = true; pghl.childForceExpandWidth = true; pghl.childForceExpandHeight = true;
            var prevPg = MakeButton(pgRow.transform, "◀ 上重天", _selectedTowerPage > 0, () =>
            {
                if (_selectedTowerPage <= 0) return;
                _selectedTowerPage--;
                _selectedTowerFloor = _selectedTowerPage * 20 + 1;
                OpenTownModal(TownModalKind.DemonTower);
            }, 13, 36f, 2.9f);
            prevPg.GetComponent<Button>().interactable = _selectedTowerPage > 0;
            bool canNextPg = _selectedTowerPage < maxPage;
            var nextPg = MakeButton(pgRow.transform, canNextPg ? "下重天 ▶" : "通关解锁 ▶", canNextPg, () =>
            {
                if (!canNextPg) return;
                _selectedTowerPage++;
                _selectedTowerFloor = _selectedTowerPage * 20 + 1;
                OpenTownModal(TownModalKind.DemonTower);
            }, 13, 36f, 2.9f);
            nextPg.GetComponent<Button>().interactable = canNextPg;

            var grid = new GameObject("FloorGrid", typeof(RectTransform)); grid.transform.SetParent(left.transform, false);
            var grt = grid.GetComponent<RectTransform>(); grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(36f, 42f); grt.offsetMax = new Vector2(-36f, -92f);
            var gl = grid.AddComponent<GridLayoutGroup>(); gl.cellSize = new Vector2(204f, 122f); gl.spacing = new Vector2(12f, 12f);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 4;

            for (int f = pageStart; f <= pageEnd; f++)
            {
                int fl = f;
                bool unlocked = fl <= maxUnlockedFloor;
                bool cleared = fl <= s.highestTowerFloor;
                bool sel = fl == _selectedTowerFloor;
                Color plqTint = sel ? new Color(1.36f, 0.86f, 0.90f, 0.98f)
                              : (cleared ? new Color(0.86f, 1.08f, 0.98f, 0.94f)
                              : (unlocked ? new Color(0.96f, 0.92f, 1.12f, 0.94f) : new Color(0.56f, 0.54f, 0.64f, 0.78f)));
                var c = MakePlaque(grid.transform, "F_" + fl, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(204f, 122f), 2.55f, plqTint);
                var btn = c.AddComponent<Button>(); btn.targetGraphic = c.GetComponent<Image>();
                var cb = btn.colors; cb.highlightedColor = new Color(1.16f, 1.10f, 1.05f, 1f); btn.colors = cb;
                btn.onClick.AddListener(() => { if (unlocked) { _gm.Sfx.Play("soul", 0.35f); _selectedTowerFloor = fl; OpenTownModal(TownModalKind.DemonTower); } });

                var l1 = MakeText(c.transform, "L1", $"第 {fl} 层", 21, TextAnchor.MiddleCenter, unlocked ? (sel ? ColGold : ColIvory) : ColMuted, new Vector2(0f, 0.46f), new Vector2(1f, 0.92f), Vector2.zero, Vector2.zero);
                l1.fontStyle = FontStyle.Bold; if (unlocked) AddCrispOutline(l1.gameObject, 1.3f);
                var l2 = MakeText(c.transform, "L2", cleared ? "★ 已破劫" : (unlocked ? (fl % 2 == 1 ? "可战 · 赠祈愿符" : "可挑战") : "未解锁"), 12, TextAnchor.MiddleCenter, cleared ? new Color(0.62f, 0.98f, 0.74f, 1f) : (unlocked ? ColCyan : ColMuted), new Vector2(0f, 0.12f), new Vector2(1f, 0.48f), Vector2.zero, Vector2.zero);
                l2.fontStyle = FontStyle.Bold; AddCrispOutline(l2.gameObject, 1.1f);
            }

            var right = Make9Slice(parent, "TowerInfo", new Vector2(0.54f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.6f);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(10f, 0f); right.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(right.transform, "Art/MusouUI/bg_demon_tower", new Color(0.92f, 0.88f, 0.96f, 0.78f), 24f);

            // Radiant Sunburst + Ruby/Dragon-Gold/Primordial Jewel Boss Frame!
            bool bossOdd = (_selectedTowerFloor % 2 == 1);
            SpawnSunburst(right.transform, new Vector2(0f, 314f), 258f, bossOdd ? new Color(1f, 0.36f, 0.44f, 0.85f) : new Color(1f, 0.78f, 0.28f, 0.82f), 18f);
            var bSlot = new GameObject("TBJewel", typeof(RectTransform)); bSlot.transform.SetParent(right.transform, false);
            var bsrt = bSlot.GetComponent<RectTransform>(); bsrt.anchorMin = bsrt.anchorMax = new Vector2(0.5f, 1f); bsrt.anchoredPosition = new Vector2(0f, -148f); bsrt.sizeDelta = new Vector2(188f, 188f);
            int frameTier = _selectedTowerFloor >= 31 ? 8 : (_selectedTowerFloor >= 21 ? 7 : (_selectedTowerFloor >= 15 ? 5 : (_selectedTowerFloor >= 10 ? 4 : 3)));
            bSlot.AddComponent<Image>().sprite = _spRaritySlots[frameTier] ?? _spRaritySlots[4];
            var bi = new GameObject("BI", typeof(RectTransform)); bi.transform.SetParent(bSlot.transform, false);
            var birt = bi.GetComponent<RectTransform>(); birt.anchorMin = Vector2.zero; birt.anchorMax = Vector2.one; birt.offsetMin = new Vector2(18f, 18f); birt.offsetMax = new Vector2(-18f, -18f);
            var bimg = bi.AddComponent<Image>(); bimg.sprite = _gm.Visuals.LoadSprite(floorDef.bossPortraitRes); bimg.preserveAspect = true;

            var fnmPill = MakePlaque(right.transform, "FNmP", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 2.25f, new Color(1.06f, 0.94f, 1.02f, 0.94f));
            fnmPill.GetComponent<RectTransform>().offsetMin = new Vector2(36f, -342f); fnmPill.GetComponent<RectTransform>().offsetMax = new Vector2(-36f, -254f);
            var fnm = MakeText(fnmPill.transform, "FNm", floorDef.title, 26, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.44f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
            fnm.fontStyle = FontStyle.Bold; AddCrispOutline(fnm.gameObject, 1.6f);
            var fBoss = MakeText(fnmPill.transform, "FB", $"镇塔妖王：{floorDef.bossDisplayName}   |   推荐战力 {floorDef.recPower}",
                14, TextAnchor.MiddleCenter, ColSakura, new Vector2(0f, 0.08f), new Vector2(1f, 0.46f), Vector2.zero, Vector2.zero);

            bool enoughPwr = st.CombatPower >= floorDef.recPower * 0.88f;
            var pwrBadge = MakePlaque(right.transform, "PwrB", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 2.9f,
                enoughPwr ? new Color(0.84f, 1.12f, 0.96f, 0.94f) : new Color(1.28f, 0.78f, 0.82f, 0.96f));
            pwrBadge.GetComponent<RectTransform>().offsetMin = new Vector2(36f, -388f); pwrBadge.GetComponent<RectTransform>().offsetMax = new Vector2(-36f, -348f);
            var pwt = MakeText(pwrBadge.transform, "T", enoughPwr ? $"✓ 战力充沛（当前 {st.CombatPower} / 推荐 {floorDef.recPower}）" : $"⚠ 妖王极强（当前 {st.CombatPower} / 推荐 {floorDef.recPower} · 建议先炼器洗词条）",
                14, TextAnchor.MiddleCenter, enoughPwr ? ColGreen : ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pwt.fontStyle = FontStyle.Bold; AddCrispOutline(pwt.gameObject, 1.2f);

            var rwBox = MakePlaque(right.transform, "TRw", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 2.25f, new Color(0.94f, 0.92f, 1.02f, 0.92f));
            rwBox.GetComponent<RectTransform>().offsetMin = new Vector2(36f, -498f); rwBox.GetComponent<RectTransform>().offsetMax = new Vector2(-36f, -396f);
            string woundNote = _selectedTowerFloor >= 6 ? " · 开启【妖气重伤】(-45%吸血)" : "";
            string dropTierNote = _selectedTowerFloor >= 28 ? "必爆圣器/混沌/鸿蒙神装！" : (_selectedTowerFloor >= 18 ? "必爆仙器/圣器神装！" : "高爆高阶秘宝/史诗/神器！");
            var rwt = MakeText(rwBox.transform, "T",
                $"<color=#FF8AA8>【妖王特性】护甲减伤 {bossArmorPct}%{woundNote}（堆高破甲穿透或真伤破局！）</color>\n" +
                (bossOdd ? $"【奇数层悬赏 · 必赠祈愿符 ×1】{dropTierNote}" : $"【无尽重天 · 突破极限】{dropTierNote}，通达 20 层后开启无限高层挑战！"),
                14, TextAnchor.UpperLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rwt.supportRichText = true; rwt.horizontalOverflow = HorizontalWrapMode.Wrap; rwt.lineSpacing = 1.32f;
            rwt.rectTransform.offsetMin = new Vector2(20f, 12f); rwt.rectTransform.offsetMax = new Vector2(-20f, -12f);

            // Real Icon Reward Pills Row!
            var rwRow = new GameObject("TRwPills", typeof(RectTransform)); rwRow.transform.SetParent(right.transform, false);
            var rwr = rwRow.GetComponent<RectTransform>(); rwr.anchorMin = new Vector2(0f, 1f); rwr.anchorMax = new Vector2(1f, 1f);
            rwr.offsetMin = new Vector2(36f, -564f); rwr.offsetMax = new Vector2(-36f, -508f);
            var rwhl = rwRow.AddComponent<HorizontalLayoutGroup>(); rwhl.spacing = 10f; rwhl.childControlWidth = true; rwhl.childControlHeight = true; rwhl.childForceExpandWidth = true;
            MakeIconRewardPill(rwRow.transform, "Art/UI/hud_soul_icon",       $"樱魂 +{floorDef.baseSoulReward}",  ColGold);
            MakeIconRewardPill(rwRow.transform, "Art/MusouUI/icon_cur_stone", $"强化石 +{floorDef.baseStoneReward}", ColCyan);
            MakeIconRewardPill(rwRow.transform, bossOdd ? "Art/MusouUI/icon_cur_ticket" : "Art/MusouUI/icon_act_skills",
                bossOdd ? "祈愿符 ×1" : $"经验 +{floorDef.baseExpReward}", ColSakura);

            var goT = MakeButton(right.transform, $"登塔迎战 · 第 {_selectedTowerFloor} 层 ▶", true, () =>
            {
                CloseTownModal();
                _gm.StartTowerFloor(_selectedTowerFloor);
            }, 21, 58f, 2.3f);
            var gtrt = goT.GetComponent<RectTransform>(); gtrt.anchorMin = new Vector2(0f, 0f); gtrt.anchorMax = new Vector2(1f, 0f);
            gtrt.offsetMin = new Vector2(64f, 64f); gtrt.offsetMax = new Vector2(-64f, 122f);
        }

        // --- MODAL 8: TALISMAN HALL — 4 TALL ELEMENTAL SACRED PILLAR CARDS OVER SHRINE PAVILION! ---
        private void BuildTalismanHallModal(Transform parent)
        {
            var s = _gm.Save;
            var win = Make9Slice(parent, "TalWin", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 1.45f);
            win.GetComponent<RectTransform>().offsetMin = Vector2.zero; win.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.88f, 0.80f, 0.88f, 0.72f), 24f);

            var hdrPill = MakeSolid(win.transform, "HP", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.03f, 0.12f, 0.78f));
            hdrPill.GetComponent<RectTransform>().offsetMin = new Vector2(36f, -92f); hdrPill.GetComponent<RectTransform>().offsetMax = new Vector2(-36f, -34f);
            var hdr = MakeText(hdrPill.transform, "H", "四大镇魂法宝阁   ·   按 [Q] 键释放专属法宝大招，击败对应关底 Boss 爆出高阶极品法宝！", 21, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hdr.fontStyle = FontStyle.Bold; AddCrispOutline(hdr.gameObject, 1.4f);

            var row = new GameObject("PillarRow", typeof(RectTransform)); row.transform.SetParent(win.transform, false);
            var rrt = row.GetComponent<RectTransform>(); rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(44f, 44f); rrt.offsetMax = new Vector2(-44f, -108f);
            var hl = row.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 20f; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var pillarDefs = new[]
            {
                ("bell",  "青樱净魂 · 回复震退", "第一/二关 Boss 掉落",     new Color(0.32f, 0.92f, 0.78f, 1f), 1),
                ("fan",   "九天青雷 · 全场轰击", "第三关天狗 / 签到第6日",   new Color(0.32f, 0.82f, 1.00f, 1f), 2),
                ("gong",  "金钟护体 · 减伤震慑", "第四关骸炎 Boss 掉落",     new Color(1.00f, 0.76f, 0.28f, 1f), 3),
                ("gourd", "绯月血刃 · 追踪吸血", "第六关终局 Boss 胧月",     new Color(1.00f, 0.28f, 0.44f, 1f), 4),
            };
            foreach (var entry in pillarDefs)
            {
                EquipItem ownedBest = null;
                foreach (var it in s.inventory)
                    if (it.slot == EquipSlot.Talisman && it.talismanId == entry.Item1 && (ownedBest == null || it.GetPowerScore() > ownedBest.GetPowerScore()))
                        ownedBest = it;
                var preview = ownedBest ?? MusouDatabase.CreateTalisman(entry.Item1, ItemRarity.Epic);
                bool eqNow = ownedBest != null && MusouSaveSystem.IsEquipped(s, ownedBest);
                Color elemCol = entry.Item4;

                var pillar = Make9Slice(row.transform, "TH_" + entry.Item1, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(400f, 760f), 1.9f);
                pillar.GetComponent<Image>().color = ownedBest != null ? new Color(1.04f, 0.98f, 1.04f, 0.94f) : new Color(0.76f, 0.72f, 0.82f, 0.90f);

                // Top Elemental Banner Strip!
                var topBand = MakeSolid(pillar.transform, "TB", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                    new Color(elemCol.r * 0.42f, elemCol.g * 0.34f, elemCol.b * 0.45f, 0.90f));
                topBand.GetComponent<RectTransform>().offsetMin = new Vector2(20f, -68f); topBand.GetComponent<RectTransform>().offsetMax = new Vector2(-20f, -20f);
                var tbTxt = MakeText(topBand.transform, "T", entry.Item2, 16, TextAnchor.MiddleCenter, ownedBest != null ? ColGold : ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                tbTxt.fontStyle = FontStyle.Bold; AddCrispOutline(tbTxt.gameObject, 1.2f);

                // Spinning Elemental Sunburst + Large Pedestal Medallion!
                if (ownedBest != null)
                    SpawnSunburst(pillar.transform, new Vector2(0f, 168f), 250f, new Color(elemCol.r, elemCol.g, elemCol.b, 0.90f), 22f);

                var slotRing = new GameObject("SlotR", typeof(RectTransform)); slotRing.transform.SetParent(pillar.transform, false);
                var srrt = slotRing.GetComponent<RectTransform>(); srrt.anchorMin = srrt.anchorMax = new Vector2(0.5f, 1f); srrt.anchoredPosition = new Vector2(0f, -196f); srrt.sizeDelta = new Vector2(168f, 168f);
                var sri = slotRing.AddComponent<Image>(); sri.sprite = _spRaritySlots[ownedBest != null ? Mathf.Clamp((int)ownedBest.rarity, 0, 4) : entry.Item5];
                sri.color = ownedBest != null ? Color.white : new Color(0.45f, 0.42f, 0.52f, 0.65f);

                var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(slotRing.transform, false);
                var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = Vector2.one * 0.5f; irt.sizeDelta = new Vector2(126f, 126f);
                var ii = ico.AddComponent<Image>(); ii.sprite = _gm.Visuals.LoadSprite(preview.iconRes); ii.preserveAspect = true;
                ii.color = ownedBest != null ? Color.white : new Color(0.32f, 0.30f, 0.38f, 0.80f);
                if (ownedBest != null) { var p = ico.AddComponent<UiSpinAndPulse>(); p.SpinSpeed = 0f; p.PulseAmp = 0.05f; p.PulseFreq = 3.0f; }

                // Big Gilded Title + Status Tag
                var nm = MakeText(pillar.transform, "Nm", ownedBest != null ? preview.DisplayTitle : preview.name, 26, TextAnchor.MiddleCenter,
                    ownedBest != null ? MusouDatabase.GetRarityColor(preview.rarity) : ColMuted, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                nm.fontStyle = FontStyle.Bold; nm.rectTransform.offsetMin = new Vector2(24f, -342f); nm.rectTransform.offsetMax = new Vector2(-24f, -294f);
                AddCrispOutline(nm.gameObject, 1.5f);

                string stLbl = eqNow ? "★ 当前出战法宝" : (ownedBest != null ? $"【{MusouDatabase.GetRarityName(ownedBest.rarity)}】已收录 · 战力 {ownedBest.GetPowerScore()}" : "尚未解锁");
                var stPill = MakeSolid(pillar.transform, "SP", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                    eqNow ? new Color(0.70f, 0.14f, 0.22f, 0.88f) : new Color(0.06f, 0.03f, 0.10f, 0.78f));
                stPill.GetComponent<RectTransform>().offsetMin = new Vector2(46f, -380f); stPill.GetComponent<RectTransform>().offsetMax = new Vector2(-46f, -348f);
                var spt = MakeText(stPill.transform, "T", stLbl, 14, TextAnchor.MiddleCenter, eqNow ? ColGold : (ownedBest != null ? elemCol : ColMuted), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                spt.fontStyle = FontStyle.Bold;

                // Crisp Frosted Skill & Drop Info Box (Zero Empty Void, Zero Line Clip!)
                var descBox = MakeSolid(pillar.transform, "DBox", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.11f, 0.80f));
                descBox.GetComponent<RectTransform>().offsetMin = new Vector2(28f, 108f); descBox.GetComponent<RectTransform>().offsetMax = new Vector2(-28f, -392f);
                var ds = MakeText(descBox.transform, "Ds",
                    $"【法宝神通】\n{preview.flavor.Replace("] ", "]")}\n\n【属性增幅】 {(ownedBest != null ? FormatItemShortStats(ownedBest) : FormatItemShortStats(preview) + "（史诗）")}\n\n【获取途径】 {entry.Item3}",
                    15, TextAnchor.UpperLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                ds.horizontalOverflow = HorizontalWrapMode.Wrap; ds.lineSpacing = 1.24f;
                ds.rectTransform.offsetMin = new Vector2(18f, 12f); ds.rectTransform.offsetMax = new Vector2(-18f, -12f);

                var btn = MakeButton(pillar.transform, eqNow ? "当前已穿戴 ✓" : (ownedBest != null ? "立即装备此法宝" : "击败 Boss 解锁"), ownedBest != null && !eqNow, () =>
                {
                    if (ownedBest == null) return;
                    MusouSaveSystem.Equip(s, ownedBest); _gm.Hero.RefreshMaxStatsKeepRatio(true);
                    ShowToast($"已装备主动法宝【{ownedBest.DisplayTitle}】！"); OpenTownModal(TownModalKind.TalismanHall);
                }, 17, 54f, 2.5f);
                var brt = btn.GetComponent<RectTransform>(); brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f);
                brt.offsetMin = new Vector2(36f, 38f); brt.offsetMax = new Vector2(-36f, 92f);
                btn.GetComponent<Button>().interactable = ownedBest != null && !eqNow;
            }
        }

        // --- MODAL 9: BESTIARY ENCYCLOPEDIA (WARM ARCHIVE + STAT BONUS CHIPS!) ---
        private void BuildBestiaryModal(Transform parent)
        {
            var s = _gm.Save;
            int bonusAtk = 0, bonusHp = 0, unlocked = 0;
            foreach (var b in MusouDatabase.BestiaryList)
                if (s.defeatedTypes.Contains(b.typeId)) { unlocked++; bonusAtk += b.bonusAtk; bonusHp += b.bonusHp; }

            var win = Make9Slice(parent, "BestWin", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 1.45f);
            win.GetComponent<RectTransform>().offsetMin = Vector2.zero; win.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_bounty_hall", new Color(0.62f, 0.50f, 0.56f, 0.45f), 24f);

            var hdrPill = MakeSolid(win.transform, "HP", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.03f, 0.12f, 0.80f));
            hdrPill.GetComponent<RectTransform>().offsetMin = new Vector2(36f, -90f); hdrPill.GetComponent<RectTransform>().offsetMax = new Vector2(-36f, -34f);
            var hdr = MakeText(hdrPill.transform, "H", $"百鬼妖录（已收录 {unlocked} / {MusouDatabase.BestiaryList.Length}）  ·  图鉴永久战力加成：攻击 +{bonusAtk}  ·  生命 +{bonusHp}",
                21, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hdr.fontStyle = FontStyle.Bold; AddCrispOutline(hdr.gameObject, 1.4f);

            var grid = new GameObject("BGrid", typeof(RectTransform)); grid.transform.SetParent(win.transform, false);
            var grt = grid.GetComponent<RectTransform>(); grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(40f, 30f); grt.offsetMax = new Vector2(-40f, -100f);
            var gl = grid.AddComponent<GridLayoutGroup>(); gl.cellSize = new Vector2(330f, 240f); gl.spacing = new Vector2(14f, 12f);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 5;

            foreach (var b in MusouDatabase.BestiaryList)
            {
                bool got = s.defeatedTypes.Contains(b.typeId);
                var card = MakePlaque(grid.transform, "BE_" + b.typeId, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(330f, 240f), 2.35f,
                    got ? new Color(1.06f, 0.98f, 1.04f, 0.96f) : new Color(0.74f, 0.70f, 0.80f, 0.90f));

                var portFrame = MakeSolid(card.transform, "PF", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -66f), new Vector2(96f, 96f), new Color(0.06f, 0.03f, 0.11f, 0.86f));
                if (got) SpawnSunburst(portFrame.transform, Vector2.zero, 102f, new Color(1f, 0.65f, 0.35f, 0.45f), 16f);
                var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(portFrame.transform, false);
                var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = new Vector2(4f, 4f); irt.offsetMax = new Vector2(-4f, -4f);
                var ii = ico.AddComponent<Image>(); ii.sprite = _gm.Visuals.LoadSprite(b.portraitRes); ii.preserveAspect = true;
                ii.color = got ? Color.white : new Color(0.18f, 0.16f, 0.24f, 0.85f);

                var nm = MakeText(card.transform, "Nm", b.name, 15, TextAnchor.MiddleLeft, got ? ColGold : ColMuted, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                nm.fontStyle = FontStyle.Bold; nm.rectTransform.offsetMin = new Vector2(120f, -54f); nm.rectTransform.offsetMax = new Vector2(-14f, -20f); AddCrispOutline(nm.gameObject, 1.2f);

                var roleT = MakeText(card.transform, "Rl", $"【{b.title}】", 12, TextAnchor.MiddleLeft, got ? ColSakura : ColMuted, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                roleT.fontStyle = FontStyle.Bold; roleT.rectTransform.offsetMin = new Vector2(120f, -76f); roleT.rectTransform.offsetMax = new Vector2(-14f, -52f);

                var ds = MakeText(card.transform, "Ds", $"绝技：{b.skills}\n掉落：{b.drops}", 11, TextAnchor.UpperLeft, got ? ColIvory : ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                ds.horizontalOverflow = HorizontalWrapMode.Wrap; ds.lineSpacing = 1.24f;
                ds.rectTransform.offsetMin = new Vector2(18f, 52f); ds.rectTransform.offsetMax = new Vector2(-18f, -122f);

                var bonPill = MakeSolid(card.transform, "BP", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero,
                    got ? new Color(0.10f, 0.32f, 0.22f, 0.92f) : new Color(0.08f, 0.04f, 0.12f, 0.84f));
                bonPill.GetComponent<RectTransform>().offsetMin = new Vector2(18f, 18f); bonPill.GetComponent<RectTransform>().offsetMax = new Vector2(-18f, 46f);
                var bt = MakeText(bonPill.transform, "T", got ? $"✓ 攻 +{b.bonusAtk} · 血 +{b.bonusHp}" : $"未收录 · 攻+{b.bonusAtk} 血+{b.bonusHp}",
                    12, TextAnchor.MiddleCenter, got ? ColGreen : ColMuted, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                bt.fontStyle = FontStyle.Bold;
            }
        }

        // --- MODAL 11: MYSTERY SHOP ("绯樱万宝阁 · 狐铃娘神秘商店") ---
        private void BuildShopModal(Transform parent)
        {
            var s = _gm.Save;
            if (_shopOffers == null || _shopOffers.Count == 0)
                _shopOffers = MusouSaveSystem.GenerateMysteryShopOffers(s);

            // LEFT 31%: FOX-BELL MERCHANT GIRL 狐铃娘 SHOWCASE + SPEECH BUBBLE + REFRESH BUTTON!
            var left = Make9Slice(parent, "ShopNpcCol", new Vector2(0f, 0f), new Vector2(0.31f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, 0f);
            AddMaskedBackdrop(left.transform, "Art/MusouUI/bg_bounty_hall", new Color(0.92f, 0.78f, 0.68f, 0.66f), 24f);

            var topSign = MakeSolid(left.transform, "ShopSign", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.56f, 0.10f, 0.18f, 0.90f));
            topSign.GetComponent<RectTransform>().offsetMin = new Vector2(30f, -84f); topSign.GetComponent<RectTransform>().offsetMax = new Vector2(-30f, -32f);
            var stxt = MakeText(topSign.transform, "T", "★  绯樱万宝阁 · 掌柜狐铃娘  ★", 19, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            stxt.fontStyle = FontStyle.Bold; AddCrispOutline(stxt.gameObject, 1.4f);

            SpawnSunburst(left.transform, new Vector2(0f, 52f), 340f, new Color(1f, 0.78f, 0.36f, 0.56f), 14f);
            var npcImgGo = new GameObject("MerchantArt", typeof(RectTransform)); npcImgGo.transform.SetParent(left.transform, false);
            var nrt = npcImgGo.GetComponent<RectTransform>(); nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.56f); nrt.sizeDelta = new Vector2(360f, 470f);
            var ni = npcImgGo.AddComponent<Image>(); ni.sprite = _gm.Visuals.LoadSprite("Art/MusouUI/npc_merchant"); ni.preserveAspect = true;
            var nbob = npcImgGo.AddComponent<UiFloatBob>(); nbob.Amp = 5f; nbob.Freq = 2.0f;

            var bubble = MakeSolid(left.transform, "SpeechBubble", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.03f, 0.14f, 0.88f));
            bubble.GetComponent<RectTransform>().offsetMin = new Vector2(32f, 118f); bubble.GetComponent<RectTransform>().offsetMax = new Vector2(-32f, 224f);
            MakeSolid(bubble.transform, "BTop", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 3f), ColGold);
            var bt = MakeText(bubble.transform, "BT", "“客官里边请！刚从天守阁淘来的高阶神兵、强化石礼袋与修炼丹，全按您当前进度特供，童叟无欺哦～”",
                15, TextAnchor.MiddleLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bt.horizontalOverflow = HorizontalWrapMode.Wrap; bt.lineSpacing = 1.32f;
            bt.rectTransform.offsetMin = new Vector2(18f, 10f); bt.rectTransform.offsetMax = new Vector2(-18f, -10f);

            MusouSaveSystem.EnsureDailyCalendarSync(s);
            bool hasFreeRef = s.dailyFreeShopRefreshes > 0;
            var refBtn = MakeButton(left.transform,
                hasFreeRef ? $"★ 今日免费刷新货架（剩 {s.dailyFreeShopRefreshes}/1 · 00:00 重置）" : "刷新全部货架（消耗 120 樱魂）",
                hasFreeRef || s.souls >= 120, () =>
                {
                    if (s.dailyFreeShopRefreshes > 0)
                    {
                        s.dailyFreeShopRefreshes--;
                        MusouSaveSystem.Save(s);
                        _shopOffers = MusouSaveSystem.GenerateMysteryShopOffers(s);
                        _gm.Sfx.Play("chest", 0.65f);
                        ShowToast("已使用今日免费刷新！万宝阁货架焕然一新！");
                        OpenTownModal(TownModalKind.Shop);
                        return;
                    }
                    if (s.souls < 120) { ShowToast("樱魂不足 120，去刷关或领悬赏再来刷新吧！"); return; }
                    s.souls -= 120;
                    MusouSaveSystem.Save(s);
                    _shopOffers = MusouSaveSystem.GenerateMysteryShopOffers(s);
                    _gm.Sfx.Play("chest", 0.65f);
                    ShowToast("万宝阁货架已焕新！快看看有没有心仪的橙红神兵！");
                    OpenTownModal(TownModalKind.Shop);
                }, 15, 56f, 2.35f);
            var rbrt = refBtn.GetComponent<RectTransform>(); rbrt.anchorMin = new Vector2(0f, 0f); rbrt.anchorMax = new Vector2(1f, 0f);
            rbrt.offsetMin = new Vector2(36f, 40f); rbrt.offsetMax = new Vector2(-36f, 96f);

            // RIGHT 69%: 3x2 GLOWING JEWEL COMMODITY CARDS!
            var right = Make9Slice(parent, "ShopGoodsCol", new Vector2(0.31f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(10f, 0f); right.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(right.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.76f, 0.64f, 0.72f, 0.45f), 24f);

            var hdrPill = MakeSolid(right.transform, "SHdr", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.03f, 0.14f, 0.84f));
            hdrPill.GetComponent<RectTransform>().offsetMin = new Vector2(32f, -90f); hdrPill.GetComponent<RectTransform>().offsetMax = new Vector2(-32f, -32f);
            var shTxt = MakeText(hdrPill.transform, "T", $"万宝阁奇珍特惠  ·  樱魂 {s.souls}  ·  绯月灵玉 {s.spiritJade}  ·  日用耗樱魂 / 稀世耗灵玉！",
                18, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shTxt.fontStyle = FontStyle.Bold; AddCrispOutline(shTxt.gameObject, 1.3f);

            var grid = new GameObject("ShopGrid", typeof(RectTransform)); grid.transform.SetParent(right.transform, false);
            var grt = grid.GetComponent<RectTransform>(); grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(36f, 38f); grt.offsetMax = new Vector2(-36f, -106f);
            var gl = grid.AddComponent<GridLayoutGroup>(); gl.cellSize = new Vector2(362f, 368f); gl.spacing = new Vector2(16f, 16f);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3;

            foreach (var offer in _shopOffers)
            {
                var captured = offer;
                Color rarCol = MusouDatabase.GetRarityColor(offer.visualRarity);
                Color cardBg = offer.soldOut ? new Color(0.07f, 0.08f, 0.11f, 0.76f) : new Color(0.11f, 0.05f, 0.18f, 0.88f);
                var card = MakeSolid(grid.transform, "Offer_" + offer.id, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(362f, 368f), cardBg);
                MakeSolid(card.transform, "TopStrip", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 4f), offer.soldOut ? ColMuted : rarCol);

                // Corner Discount / Feature Ribbon!
                var tag = MakeSolid(card.transform, "Tag", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(62f, -22f), new Vector2(106f, 26f),
                    offer.soldOut ? new Color(0.18f, 0.24f, 0.22f, 0.90f) : new Color(0.72f, 0.14f, 0.22f, 0.94f));
                var tagT = MakeText(tag.transform, "T", offer.soldOut ? "已售罄" : offer.badge, 13, TextAnchor.MiddleCenter, offer.soldOut ? ColGreen : ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                tagT.fontStyle = FontStyle.Bold;

                // Spinning Sunburst on Legendary / Mythic Stock!
                if (!offer.soldOut && offer.visualRarity >= ItemRarity.Legendary)
                    SpawnSunburst(card.transform, new Vector2(0f, 82f), 192f, new Color(rarCol.r, rarCol.g, rarCol.b, 0.86f), 22f);

                // Glowing Square Rarity Jewel Icon!
                var slot = new GameObject("Jewel", typeof(RectTransform)); slot.transform.SetParent(card.transform, false);
                var srt = slot.GetComponent<RectTransform>(); srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f); srt.anchoredPosition = new Vector2(0f, -94f); srt.sizeDelta = new Vector2(124f, 124f);
                var sbg = slot.AddComponent<Image>(); sbg.sprite = _spRaritySlots[Mathf.Clamp((int)offer.visualRarity, 0, 4)];
                if (offer.soldOut) sbg.color = new Color(0.45f, 0.45f, 0.52f, 0.72f);
                var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(slot.transform, false);
                var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = Vector2.one * 0.5f; irt.sizeDelta = new Vector2(88f, 88f);
                var im = ico.AddComponent<Image>(); im.sprite = _gm.Visuals.LoadSprite(offer.iconRes); im.preserveAspect = true;
                if (offer.soldOut) im.color = new Color(0.42f, 0.42f, 0.48f, 0.80f);

                // Bold Item Name
                var nm = MakeText(card.transform, "Nm", offer.title, 19, TextAnchor.MiddleCenter, offer.soldOut ? ColMuted : rarCol, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                nm.fontStyle = FontStyle.Bold; nm.rectTransform.offsetMin = new Vector2(14f, -198f); nm.rectTransform.offsetMax = new Vector2(-14f, -162f);
                AddCrispOutline(nm.gameObject, 1.2f);

                // Crisp Description
                var ds = MakeText(card.transform, "Ds", offer.desc, 13, TextAnchor.UpperCenter, ColIvory, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                ds.horizontalOverflow = HorizontalWrapMode.Wrap; ds.lineSpacing = 1.25f;
                ds.rectTransform.offsetMin = new Vector2(18f, -264f); ds.rectTransform.offsetMax = new Vector2(-18f, -202f);

                // Price Strip + Buy Button OR Sold-Out Emerald Stamp!
                if (offer.soldOut)
                {
                    var stamp = MakeSolid(card.transform, "Sold", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.28f, 0.20f, 0.90f));
                    stamp.GetComponent<RectTransform>().offsetMin = new Vector2(32f, 22f); stamp.GetComponent<RectTransform>().offsetMax = new Vector2(-32f, 70f);
                    var st = MakeText(stamp.transform, "T", "✓  已购入 · 点击左侧可刷新货架", 14, TextAnchor.MiddleCenter, ColGreen, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    st.fontStyle = FontStyle.Bold;
                }
                else
                {
                    bool canAfford = offer.payWithJade ? (s.spiritJade >= offer.soulCost) : (s.souls >= offer.soulCost);
                    var priceRow = new GameObject("PR", typeof(RectTransform)); priceRow.transform.SetParent(card.transform, false);
                    var prt = priceRow.GetComponent<RectTransform>(); prt.anchorMin = new Vector2(0.5f, 0f); prt.anchorMax = new Vector2(0.5f, 0f);
                    prt.anchoredPosition = new Vector2(0f, 84f); prt.sizeDelta = new Vector2(172f, 28f);
                    var pico = new GameObject("PI", typeof(RectTransform)); pico.transform.SetParent(priceRow.transform, false);
                    var pirt = pico.GetComponent<RectTransform>(); pirt.anchorMin = pirt.anchorMax = new Vector2(0f, 0.5f); pirt.anchoredPosition = new Vector2(22f, 0f); pirt.sizeDelta = new Vector2(26f, 26f);
                    var pii = pico.AddComponent<Image>(); pii.sprite = offer.payWithJade ? _gm.Visuals.LoadSprite("Art/MusouUI/icon_cur_jade") : _spSoulIcon; pii.preserveAspect = true;
                    string curUnit = offer.payWithJade ? "灵玉" : "樱魂";
                    Color pCol = canAfford ? (offer.payWithJade ? new Color(1.00f, 0.54f, 0.72f, 1f) : ColGold) : ColCrimson;
                    var pt = MakeText(priceRow.transform, "PT", $"{offer.soulCost} {curUnit}", 16, TextAnchor.MiddleLeft, pCol, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    pt.fontStyle = FontStyle.Bold; pt.rectTransform.offsetMin = new Vector2(42f, 0f); pt.rectTransform.offsetMax = Vector2.zero; AddCrispOutline(pt.gameObject, 1.1f);

                    var buyBtn = MakeButton(card.transform, canAfford ? "立即购买" : $"{curUnit}不足", canAfford, () =>
                    {
                        if (MusouSaveSystem.TryBuyShopOffer(s, captured, out string msg))
                        {
                            _gm.Sfx.Play("chest", 0.80f);
                            _gm.Hero.RefreshMaxStatsKeepRatio(false);
                        }
                        ShowToast(msg);
                        OpenTownModal(TownModalKind.Shop);
                    }, 16, 46f, 2.55f);
                    var bbrt = buyBtn.GetComponent<RectTransform>(); bbrt.anchorMin = new Vector2(0f, 0f); bbrt.anchorMax = new Vector2(1f, 0f);
                    bbrt.offsetMin = new Vector2(36f, 18f); bbrt.offsetMax = new Vector2(-36f, 64f);
                    buyBtn.GetComponent<Button>().interactable = canAfford;
                }
            }
        }

        // --- MODAL 12: SPIRIT PET SANCTUARY ("灵宠仙苑 · 秘境御灵收服与二阶蜕变进化") ---
        private void BuildPetsModal(Transform parent)
        {
            var s = _gm.Save;
            var win = Make9Slice(parent, "PetWin", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 1.45f);
            win.GetComponent<RectTransform>().offsetMin = Vector2.zero; win.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.84f, 0.78f, 0.90f, 0.70f), 24f);

            // Top Resource & Capture Guide Banner (Shows Golden Capture Gourds ×N + Pet Evolution Essence ×N!)
            var hdrPill = MakePlaque(win.transform, "PH", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 2.5f, new Color(0.95f, 0.90f, 1.0f, 0.96f));
            hdrPill.GetComponent<RectTransform>().offsetMin = new Vector2(36f, -94f); hdrPill.GetComponent<RectTransform>().offsetMax = new Vector2(-36f, -26f);

            var gIco = new GameObject("GourdIco", typeof(RectTransform)); gIco.transform.SetParent(hdrPill.transform, false);
            var girt = gIco.GetComponent<RectTransform>(); girt.anchorMin = girt.anchorMax = new Vector2(0f, 0.5f); girt.anchoredPosition = new Vector2(36f, 0f); girt.sizeDelta = new Vector2(44f, 44f);
            var gi = gIco.AddComponent<Image>(); gi.sprite = _gm.Visuals.LoadSprite("Art/MusouUI/icon_capture_gourd"); gi.preserveAspect = true;

            var hdr = MakeText(hdrPill.transform, "H",
                $"<color=#F6D17A>御灵金葫芦 ×{s.captureGourds}</color>   <color=#61C7FF>灵宠进化丹 ×{s.petEssence}</color>   |   " +
                $"闯【灵兽秘境】打残灵兽按 [C] 收服！喂养至 <color=#FF9CC8>Lv.5</color> 永久蜕变为二阶仙灵真身！",
                18, TextAnchor.MiddleLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hdr.supportRichText = true; hdr.fontStyle = FontStyle.Bold; AddCrispOutline(hdr.gameObject, 1.4f);
            hdr.rectTransform.offsetMin = new Vector2(68f, 4f); hdr.rectTransform.offsetMax = new Vector2(-24f, -4f);

            var row = new GameObject("PetRow", typeof(RectTransform)); row.transform.SetParent(win.transform, false);
            var rrt = row.GetComponent<RectTransform>(); rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(40f, 34f); rrt.offsetMax = new Vector2(-40f, -106f);
            var hl = row.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 22f; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            foreach (var pet in MusouDatabase.PetList)
            {
                var captured = pet;
                bool unlocked = MusouSaveSystem.IsPetUnlocked(s, pet.id);
                bool active = unlocked && s.activePetId == pet.id;
                int lv = MusouSaveSystem.GetPetLevel(s, pet.id);
                bool evolved = unlocked && lv >= 5;
                bool hasEss = s.petEssence > 0;
                int upCost = MusouSaveSystem.GetPetUpgradeCost(lv, hasEss);
                string dispName = MusouDatabase.GetPetDisplayName(pet, unlocked ? lv : 1);
                string dispIcon = MusouDatabase.GetPetDisplayIcon(pet, unlocked ? lv : 1);

                var card = MakePlaque(row.transform, "Pet_" + pet.id, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(540f, 760f), 1.95f,
                    active ? new Color(1.12f, 1.02f, 1.06f, 0.98f) : (unlocked ? new Color(0.96f, 0.94f, 1.0f, 0.96f) : new Color(0.76f, 0.72f, 0.84f, 0.94f)));

                // 1. Top Title Ribbon
                var topBan = MakeSolid(card.transform, "TB", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                    evolved ? new Color(0.64f, 0.14f, 0.24f, 0.94f)
                    : (unlocked ? new Color(pet.elemCol.r * 0.40f, pet.elemCol.g * 0.34f, pet.elemCol.b * 0.44f, 0.92f)
                    : new Color(0.14f, 0.08f, 0.22f, 0.92f)));
                topBan.GetComponent<RectTransform>().offsetMin = new Vector2(22f, -66f); topBan.GetComponent<RectTransform>().offsetMax = new Vector2(-22f, -20f);
                string topStr = !unlocked
                    ? $"【未收服】{pet.name}  ·  秘境：{pet.realmTitle}"
                    : (active ? $"★ 随行出战 · {dispName} ★" : (evolved ? $"★ 二阶真身 · {dispName} ★" : $"一阶幼态 · {dispName}"));
                var tbt = MakeText(topBan.transform, "T", topStr, 17, TextAnchor.MiddleCenter, (active || evolved) ? ColGold : ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                tbt.fontStyle = FontStyle.Bold; AddCrispOutline(tbt.gameObject, 1.3f);

                // 2. Main Hero Showcase Portrait (Current Form OR Dark Silhouette if Uncaptured!)
                SpawnSunburst(card.transform, new Vector2(0f, 204f), evolved ? 275f : 210f,
                    new Color(pet.elemCol.r, pet.elemCol.g, pet.elemCol.b, unlocked ? (evolved ? 0.92f : 0.65f) : 0.24f), evolved ? 28f : 14f);
                var pIco = new GameObject("PetArt", typeof(RectTransform)); pIco.transform.SetParent(card.transform, false);
                var pirt = pIco.GetComponent<RectTransform>(); pirt.anchorMin = pirt.anchorMax = new Vector2(0.5f, 1f);
                pirt.anchoredPosition = new Vector2(0f, -174f); pirt.sizeDelta = new Vector2(222f, 186f);
                var pii = pIco.AddComponent<Image>(); pii.sprite = _gm.Visuals.LoadSprite(dispIcon); pii.preserveAspect = true;
                pii.color = unlocked ? Color.white : new Color(0.14f, 0.11f, 0.22f, 0.94f);
                if (unlocked) { var bob = pIco.AddComponent<UiFloatBob>(); bob.Amp = 6f; bob.Freq = 2.4f; }
                else
                {
                    var sealPill = MakeSolid(pIco.transform, "WildSeal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 40f), new Color(0.58f, 0.10f, 0.18f, 0.94f));
                    MakeSolid(sealPill.transform, "TopL", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColGold);
                    MakeSolid(sealPill.transform, "BotL", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), ColGold);
                    var st = MakeText(sealPill.transform, "T", $"秘境待收服 · 战力{pet.realmRecPower}", 13, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    st.fontStyle = FontStyle.Bold; AddCrispOutline(st.gameObject, 1.2f);
                }

                // 3. SIDE-BY-SIDE EVOLUTION PREVIEW STRIP: [Stage-1 Baby] ➔ Lv.5 进化 ➔ [Stage-2 Evolved Celestial Form!]
                var evoStrip = MakeSolid(card.transform, "EvoStrip", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.13f, 0.88f));
                evoStrip.GetComponent<RectTransform>().offsetMin = new Vector2(24f, -370f); evoStrip.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -276f);
                MakeSolid(evoStrip.transform, "ELine", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), new Color(pet.elemCol.r, pet.elemCol.g, pet.elemCol.b, 0.72f));

                // Left Baby Preview Box
                var bSlot = new GameObject("BabySlot", typeof(RectTransform)); bSlot.transform.SetParent(evoStrip.transform, false);
                var bsrt = bSlot.GetComponent<RectTransform>(); bsrt.anchorMin = bsrt.anchorMax = new Vector2(0f, 0.5f); bsrt.anchoredPosition = new Vector2(54f, 2f); bsrt.sizeDelta = new Vector2(72f, 72f);
                bSlot.AddComponent<Image>().sprite = _spRaritySlots[unlocked && !evolved ? 2 : 1];
                var bImgGo = new GameObject("I", typeof(RectTransform)); bImgGo.transform.SetParent(bSlot.transform, false);
                var bimgRt = bImgGo.GetComponent<RectTransform>(); bimgRt.anchorMin = bimgRt.anchorMax = Vector2.one * 0.5f; bimgRt.sizeDelta = new Vector2(56f, 56f);
                var bImg = bImgGo.AddComponent<Image>(); bImg.sprite = _gm.Visuals.LoadSprite(pet.iconRes); bImg.preserveAspect = true;
                var bLbl = MakeText(evoStrip.transform, "BL", $"一阶 · {pet.name}", 12, TextAnchor.MiddleLeft, ColIvory, new Vector2(0f, 0f), new Vector2(0.45f, 1f), Vector2.zero, Vector2.zero);
                bLbl.rectTransform.offsetMin = new Vector2(96f, 0f); bLbl.rectTransform.offsetMax = new Vector2(0f, 0f);

                // Center Evolution Arrow
                var arrT = MakeText(evoStrip.transform, "Arr", evolved ? "★ 已进化 ★\n➔" : "Lv.5 进化\n➔", 12, TextAnchor.MiddleCenter, ColGold, new Vector2(0.36f, 0f), new Vector2(0.64f, 1f), Vector2.zero, Vector2.zero);
                arrT.fontStyle = FontStyle.Bold; AddCrispOutline(arrT.gameObject, 1.1f);

                // Right Evolved Stage-2 Preview Box!
                var eSlot = new GameObject("EvoSlot", typeof(RectTransform)); eSlot.transform.SetParent(evoStrip.transform, false);
                var esrt = eSlot.GetComponent<RectTransform>(); esrt.anchorMin = esrt.anchorMax = new Vector2(1f, 0.5f); esrt.anchoredPosition = new Vector2(-54f, 2f); esrt.sizeDelta = new Vector2(76f, 76f);
                eSlot.AddComponent<Image>().sprite = _spRaritySlots[evolved ? 4 : 3];
                var eImgGo = new GameObject("I", typeof(RectTransform)); eImgGo.transform.SetParent(eSlot.transform, false);
                var eimgRt = eImgGo.GetComponent<RectTransform>(); eimgRt.anchorMin = eimgRt.anchorMax = Vector2.one * 0.5f; eimgRt.sizeDelta = new Vector2(62f, 62f);
                var eImg = eImgGo.AddComponent<Image>(); eImg.sprite = _gm.Visuals.LoadSprite(pet.evolvedIconRes); eImg.preserveAspect = true;
                var eLbl = MakeText(evoStrip.transform, "EL", $"二阶真身\n<color=#F6D17A>{pet.evolvedName}</color>", 12, TextAnchor.MiddleRight, ColGold, new Vector2(0.55f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                eLbl.supportRichText = true; eLbl.fontStyle = FontStyle.Bold;
                eLbl.rectTransform.offsetMin = Vector2.zero; eLbl.rectTransform.offsetMax = new Vector2(-98f, 0f);

                // 4. Level Status Pill + Passive/Active Skill Info Box
                var lvPill = MakeSolid(card.transform, "LvP", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                    evolved ? new Color(0.60f, 0.14f, 0.22f, 0.92f) : new Color(0.08f, 0.04f, 0.15f, 0.88f));
                lvPill.GetComponent<RectTransform>().offsetMin = new Vector2(28f, -412f); lvPill.GetComponent<RectTransform>().offsetMax = new Vector2(-28f, -380f);
                string lvStr = !unlocked
                    ? $"【未收服】请前往【{pet.realmTitle}】用御灵葫芦收服"
                    : (evolved ? $"★ Lv.{lv} / 10  ·  二阶仙灵真身（全光环 ×1.25） ★" : $"Lv.{lv} / 10  ·  再升 {5 - lv} 级蜕变进化为【{pet.evolvedName}】！");
                var lvt = MakeText(lvPill.transform, "T", lvStr, 13, TextAnchor.MiddleCenter, unlocked ? (evolved ? ColGold : pet.elemCol) : ColSakura, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                lvt.fontStyle = FontStyle.Bold;

                float evoM = evolved ? 1.25f : 1.0f;
                int showLv = unlocked ? lv : 1;
                var infoBox = MakeSolid(card.transform, "InfoBox", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.12f, 0.86f));
                infoBox.GetComponent<RectTransform>().offsetMin = new Vector2(26f, 148f); infoBox.GetComponent<RectTransform>().offsetMax = new Vector2(-26f, -422f);
                var infoT = MakeText(infoBox.transform, "T",
                    $"<color=#F6D17A>{pet.skillTitle}</color>\n{pet.skillDesc}\n\n" +
                    $"<color=#61C7FF>【随行光环（Lv.{showLv}{(evolved ? " · 进化×1.25" : "")}）】</color>\n" +
                    $"· 攻 +{Mathf.RoundToInt(pet.atkPerLv * showLv * evoM)}   · 血 +{Mathf.RoundToInt(pet.hpPerLv * showLv * evoM)}   · 暴 +{Mathf.RoundToInt(pet.critPerLv * showLv * evoM * 100f)}%   · 回蓝 +{pet.mpRegenPerLv * showLv * evoM:F1}/秒",
                    13, TextAnchor.UpperLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                infoT.supportRichText = true; infoT.horizontalOverflow = HorizontalWrapMode.Wrap; infoT.lineSpacing = 1.28f;
                infoT.rectTransform.offsetMin = new Vector2(16f, 10f); infoT.rectTransform.offsetMax = new Vector2(-16f, -10f);

                // 5. Bottom Action Buttons (NO CASH-BUY! Capture in Dedicated Pet Realm -> Equip / Evolve / Re-Farm Essence!)
                var bStack = new GameObject("PBtns", typeof(RectTransform)); bStack.transform.SetParent(card.transform, false);
                var brt = bStack.GetComponent<RectTransform>(); brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f);
                brt.offsetMin = new Vector2(28f, 26f); brt.offsetMax = new Vector2(-28f, 138f);
                var bvl = bStack.AddComponent<VerticalLayoutGroup>(); bvl.spacing = 8f; bvl.childControlWidth = true; bvl.childControlHeight = true; bvl.childForceExpandWidth = true; bvl.childForceExpandHeight = false;

                if (!unlocked)
                {
                    MakeButton(bStack.transform, $"前往【{pet.realmTitle}】秘境收服 ▶", true, () =>
                    {
                        if (s.captureGourds <= 0) ShowToast("提示：御灵金葫芦为 0，可先去【神秘商店】购买后再来收服！");
                        CloseTownModal();
                        _gm.StartPetRealm(captured.id);
                    }, 17, 52f, 2.35f);

                    var hintBar = MakeSolid(bStack.transform, "HBar", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(100f, 38f), new Color(0.10f, 0.05f, 0.18f, 0.85f));
                    hintBar.AddComponent<LayoutElement>().preferredHeight = 38f;
                    MakeText(hintBar.transform, "T", $"秘境玩法：压血至 35% 以下按 [C] 祭出御灵葫芦收服！", 12, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                }
                else
                {
                    var topBtnRow = new GameObject("TopBRow", typeof(RectTransform)); topBtnRow.transform.SetParent(bStack.transform, false);
                    topBtnRow.AddComponent<LayoutElement>().preferredHeight = 46f;
                    var thl = topBtnRow.AddComponent<HorizontalLayoutGroup>(); thl.spacing = 10f; thl.childControlWidth = true; thl.childControlHeight = true; thl.childForceExpandWidth = true;

                    var eqBtn = MakeButton(topBtnRow.transform, active ? "随行出战中 ✓" : "设为随行灵宠", !active, () =>
                    {
                        if (MusouSaveSystem.TryEquipPet(s, captured.id, out string msg))
                        { _gm.Sfx.Play("victory", 0.72f); _gm.Hero.RefreshMaxStatsKeepRatio(false); _gm.SyncActivePetVisual(snapToHero: true); }
                        ShowToast(msg); OpenTownModal(TownModalKind.Pets);
                    }, 15, 46f, 2.5f);
                    eqBtn.GetComponent<Button>().interactable = !active;

                    MakeButton(topBtnRow.transform, $"闯【{pet.realmTitle}】刷丹 ▶", false, () =>
                    {
                        CloseTownModal();
                        _gm.StartPetRealm(captured.id);
                    }, 14, 46f, 2.5f);

                    bool needEss = MusouSaveSystem.PetUpgradeRequiresEssence(lv);
                    bool canUpPet = lv < 10 && s.souls >= upCost && (!needEss || hasEss);
                    string upLbl = lv >= 10
                        ? "★ 已满级 Lv.10 仙灵巅峰 ★"
                        : (lv == 4
                            ? $"★ 蜕变进化 → {pet.evolvedName}（1进化丹+{upCost}魂）★"
                            : (needEss
                                ? $"仙灵突破 → Lv.{lv + 1}（1进化丹 + {upCost}魂）"
                                : $"喂养升级 → Lv.{lv + 1}（{upCost} 樱魂{(hasEss ? " · 进化丹6折" : "")}）"));
                    var upBtn = MakeButton(bStack.transform, upLbl, canUpPet, () =>
                    {
                        if (MusouSaveSystem.TryUpgradePet(s, captured.id, out bool didEvolve, out string msg))
                        {
                            _gm.Sfx.Play(didEvolve ? "victory" : "chest", 0.85f);
                            _gm.Hero.RefreshMaxStatsKeepRatio(false);
                            _gm.SyncActivePetVisual(snapToHero: false);
                            if (didEvolve)
                            {
                                ShowPetEvolutionCeremony(captured);
                                return;
                            }
                        }
                        ShowToast(msg); OpenTownModal(TownModalKind.Pets);
                    }, lv == 4 ? 15 : 15, 48f, 2.4f);
                    upBtn.GetComponent<Button>().interactable = lv < 10;
                }
            }
        }

        // --- FULL-SCREEN LV.5 SPIRIT PET EVOLUTION CEREMONY OVERLAY ---
        public void ShowPetEvolutionCeremony(MusouDatabase.PetDef pet, float startAtPhaseTime = 0f)
        {
            if (_petEvoRoot == null) return;
            ClosePetEvolutionOverlay();
            _petEvoRoutine = StartCoroutine(PetEvolutionCeremonyCoroutine(pet, startAtPhaseTime));
        }

        private IEnumerator PetEvolutionCeremonyCoroutine(MusouDatabase.PetDef pet, float startAtPhaseTime)
        {
            _petEvoRoot.SetActive(true);
            _petEvoRoot.transform.SetAsLastSibling();

            // 1. 100% Opaque Dark Cosmos Base + Starry Cosmos Backdrop (ZERO bleed-through from modal underneath!)
            MakeSolid(_petEvoRoot.transform, "OpaqueBase", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.01f, 0.07f, 1f));
            var bgGo = MakeFullScreen(_petEvoRoot.transform, "EvoCosmosBg");
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = _spGachaCosmos != null ? _spGachaCosmos : MusouGameManager.WhitePixel;
            bgImg.color = _spGachaCosmos != null ? new Color(0.96f, 0.90f, 1.0f, 1.0f) : new Color(0.05f, 0.02f, 0.10f, 1.0f);

            var sunGo = SpawnSunburst(_petEvoRoot.transform, new Vector2(0f, 44f), 820f, new Color(pet.elemCol.r, pet.elemCol.g, pet.elemCol.b, 0.88f), 26f);
            var sunGo2 = SpawnSunburst(_petEvoRoot.transform, new Vector2(0f, 44f), 560f, new Color(1.0f, 0.86f, 0.42f, 0.86f), -34f);

            // Drifting golden sakura petals across the ceremony!
            var pSp = _gm.Visuals.LoadSprite("Art/VFX/vfx_sakura_petal");
            if (pSp != null)
            {
                for (int i = 0; i < 16; i++)
                {
                    var pt = new GameObject("EP_" + i, typeof(RectTransform)); pt.transform.SetParent(_petEvoRoot.transform, false);
                    var prt = pt.GetComponent<RectTransform>(); prt.anchorMin = prt.anchorMax = Vector2.one * 0.5f;
                    prt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-880f, 880f), UnityEngine.Random.Range(-420f, 420f));
                    float sz = UnityEngine.Random.Range(16f, 34f); prt.sizeDelta = new Vector2(sz, sz);
                    var pi = pt.AddComponent<Image>(); pi.sprite = pSp; pi.preserveAspect = true; pi.raycastTarget = false;
                    pi.color = Color.Lerp(ColGold, pet.elemCol, UnityEngine.Random.value);
                    var mv = pt.AddComponent<UiTitlePetal>(); mv.DriftX = UnityEngine.Random.Range(-50f, 50f); mv.DriftY = UnityEngine.Random.Range(45f, 110f); mv.Phase = i * 0.7f;
                }
            }

            // Phase 1 (0..0.75s): Stage-1 Baby Silhouette Charging into Radiant Evolution Flash!
            if (startAtPhaseTime < 0.75f)
            {
                var babyGo = new GameObject("BabyMorph", typeof(RectTransform)); babyGo.transform.SetParent(_petEvoRoot.transform, false);
                var brt = babyGo.GetComponent<RectTransform>(); brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.54f); brt.sizeDelta = new Vector2(340f, 340f);
                var bi = babyGo.AddComponent<Image>(); bi.sprite = _gm.Visuals.LoadSprite(pet.iconRes); bi.preserveAspect = true;

                var flashGo = MakeFullScreen(_petEvoRoot.transform, "EvoFlash");
                var flashImg = flashGo.AddComponent<Image>(); flashImg.color = new Color(1f, 0.96f, 0.82f, 0f); flashImg.raycastTarget = false;

                var waitTxt = MakeText(_petEvoRoot.transform, "WT", $"★  【{pet.name}】仙灵血脉觉醒中……  ★", 34, TextAnchor.MiddleCenter, ColGold,
                    new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(960f, 60f));
                waitTxt.fontStyle = FontStyle.Bold; AddCrispOutline(waitTxt.gameObject, 2.0f);

                _gm.Sfx.Play("kanji", 0.90f);
                float t = startAtPhaseTime;
                while (t < 0.75f)
                {
                    t += Time.unscaledDeltaTime;
                    float p = Mathf.Clamp01(t / 0.75f);
                    float sc = Mathf.Lerp(1.0f, 1.55f, p * p) + Mathf.Sin(t * 36f) * 0.08f;
                    brt.localScale = Vector3.one * sc;
                    bi.color = Color.Lerp(Color.white, new Color(1f, 0.96f, 0.72f, 1f), p);
                    if (p > 0.65f) flashImg.color = new Color(1f, 0.95f, 0.76f, (p - 0.65f) / 0.35f);
                    yield return null;
                }
                Destroy(babyGo); Destroy(waitTxt.gameObject); Destroy(flashGo);
                _gm.Sfx.Play("victory", 1.0f);
            }

            // Phase 2: GRAND STAGE-2 EVOLVED CELESTIAL REVEAL!
            var titleBan = MakePlaque(_petEvoRoot.transform, "EvoHdr", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(820f, 84f), 2.2f, new Color(1.0f, 0.92f, 0.88f, 0.98f));
            var titleT = MakeText(titleBan.transform, "T", "★   仙 灵 蜕 变 进 化 ！   ★", 38, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            titleT.fontStyle = FontStyle.Bold; AddCrispOutline(titleT.gameObject, 2.2f);

            // Grand Evolved Stage-2 Celestial Portrait Floating Center!
            var evoArtGo = new GameObject("EvolvedCelestialArt", typeof(RectTransform)); evoArtGo.transform.SetParent(_petEvoRoot.transform, false);
            var eart = evoArtGo.GetComponent<RectTransform>(); eart.anchorMin = eart.anchorMax = new Vector2(0.5f, 0.56f); eart.sizeDelta = new Vector2(540f, 440f);
            var eai = evoArtGo.AddComponent<Image>(); eai.sprite = _gm.Visuals.LoadSprite(pet.evolvedIconRes); eai.preserveAspect = true;
            var bobE = evoArtGo.AddComponent<UiFloatBob>(); bobE.Amp = 9f; bobE.Freq = 2.1f;

            // Before -> After Transformation Plaque!
            var infoCard = MakePlaque(_petEvoRoot.transform, "EvoCard", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 198f), new Vector2(960f, 178f), 2.1f, new Color(0.95f, 0.90f, 1.0f, 0.96f));

            // Mini Baby Icon on Left of Info Plaque
            var mBaby = new GameObject("MB", typeof(RectTransform)); mBaby.transform.SetParent(infoCard.transform, false);
            var mbrt = mBaby.GetComponent<RectTransform>(); mbrt.anchorMin = mbrt.anchorMax = new Vector2(0f, 0.5f); mbrt.anchoredPosition = new Vector2(78f, 0f); mbrt.sizeDelta = new Vector2(106f, 106f);
            mBaby.AddComponent<Image>().sprite = _spRaritySlots[1];
            var mbI = new GameObject("I", typeof(RectTransform)); mbI.transform.SetParent(mBaby.transform, false);
            mbI.GetComponent<RectTransform>().sizeDelta = new Vector2(82f, 82f);
            var mbIm = mbI.AddComponent<Image>(); mbIm.sprite = _gm.Visuals.LoadSprite(pet.iconRes); mbIm.preserveAspect = true;

            // Mini Evolved Icon on Right of Info Plaque
            var mEvo = new GameObject("ME", typeof(RectTransform)); mEvo.transform.SetParent(infoCard.transform, false);
            var mert = mEvo.GetComponent<RectTransform>(); mert.anchorMin = mert.anchorMax = new Vector2(1f, 0.5f); mert.anchoredPosition = new Vector2(-78f, 0f); mert.sizeDelta = new Vector2(114f, 114f);
            mEvo.AddComponent<Image>().sprite = _spRaritySlots[4];
            var meI = new GameObject("I", typeof(RectTransform)); meI.transform.SetParent(mEvo.transform, false);
            meI.GetComponent<RectTransform>().sizeDelta = new Vector2(92f, 92f);
            var meIm = meI.AddComponent<Image>(); meIm.sprite = _gm.Visuals.LoadSprite(pet.evolvedIconRes); meIm.preserveAspect = true;

            var morphTitle = MakeText(infoCard.transform, "MT",
                $"<color=#C4C0D4>{pet.name}</color>    ➔    <color=#F6D17A>{pet.evolvedName}</color>",
                30, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.54f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
            morphTitle.supportRichText = true; morphTitle.fontStyle = FontStyle.Bold; AddCrispOutline(morphTitle.gameObject, 1.8f);

            var morphDesc = MakeText(infoCard.transform, "MD",
                $"★ 二阶仙灵真身永久解锁！实机 Spine 骨骼形态全面蜕变！\n" +
                $"<color=#61C7FF>全被动光环属性 ×1.25</color>   ·   <color=#FF9CC8>主动技能升级觉醒</color>   ·   主城与战斗全程环绕仙灵神环！",
                17, TextAnchor.MiddleCenter, ColIvory, new Vector2(0.15f, 0.08f), new Vector2(0.85f, 0.56f), Vector2.zero, Vector2.zero);
            morphDesc.supportRichText = true; morphDesc.lineSpacing = 1.32f; AddCrispOutline(morphDesc.gameObject, 1.3f);

            var okBtn = MakeButton(_petEvoRoot.transform, "收下二阶仙灵真身，随行出战！", true, () =>
            {
                ClosePetEvolutionOverlay();
                OpenTownModal(TownModalKind.Pets);
            }, 22, 62f, 2.2f);
            var obrt = okBtn.GetComponent<RectTransform>(); obrt.anchorMin = obrt.anchorMax = new Vector2(0.5f, 0f);
            obrt.anchoredPosition = new Vector2(0f, 64f); obrt.sizeDelta = new Vector2(440f, 62f);
            _petEvoRoutine = null;
        }

        // --- MODAL 10: UPGRADED SETTINGS (BGM/SFX VOLUME SLIDERS + CUSTOM KEYBINDINGS + STORY REPLAY + 3-SLOT SAVE!) ---
        private void BuildSettingsModal(Transform parent)
        {
            var s = _gm.Save;

            // LEFT 46%: INDEPENDENT AUDIO VOLUME CONTROLS + STORY REPLAY + ARCHIVE & SYSTEM
            var left = Make9Slice(parent, "SetLeft", new Vector2(0f, 0f), new Vector2(0.46f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, 0f);
            AddMaskedBackdrop(left.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.68f, 0.52f, 0.64f, 0.42f), 22f);

            var hL = MakeText(left.transform, "HL", "视听音量 · 剧情回放 & 存档操作", 22, TextAnchor.MiddleLeft, ColGold,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            hL.fontStyle = FontStyle.Bold; hL.rectTransform.offsetMin = new Vector2(36f, -72f); hL.rectTransform.offsetMax = new Vector2(-32f, -30f); AddCrispOutline(hL.gameObject, 1.4f);

            var stack = new GameObject("SetLStack", typeof(RectTransform)); stack.transform.SetParent(left.transform, false);
            var srt = stack.GetComponent<RectTransform>(); srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(36f, 28f); srt.offsetMax = new Vector2(-36f, -80f);
            var vl = stack.AddComponent<VerticalLayoutGroup>(); vl.spacing = 10f; vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;

            // Language Switcher Box (简体中文 / English / 日本語) — Instant Live Hot-Swap!
            var langBox = MakeSolid(stack.transform, "LangSwitcherBox", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(600f, 80f), new Color(0.08f, 0.04f, 0.16f, 0.90f));
            var lbLe = langBox.AddComponent<LayoutElement>(); lbLe.minHeight = 80f; lbLe.preferredHeight = 80f; lbLe.flexibleHeight = 0f;
            MakeSolid(langBox.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColGold);
            var lbHdr = MakeText(langBox.transform, "LH", "游戏语言 / Language / 言語", 14, TextAnchor.MiddleLeft, ColGold,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            lbHdr.fontStyle = FontStyle.Bold; lbHdr.rectTransform.offsetMin = new Vector2(16f, -30f); lbHdr.rectTransform.offsetMax = new Vector2(-16f, -4f);
            var lbRow = new GameObject("LR", typeof(RectTransform)); lbRow.transform.SetParent(langBox.transform, false);
            var lbrt = lbRow.GetComponent<RectTransform>(); lbrt.anchorMin = new Vector2(0f, 0f); lbrt.anchorMax = new Vector2(1f, 0f);
            lbrt.offsetMin = new Vector2(14f, 8f); lbrt.offsetMax = new Vector2(-14f, 46f);
            var lbhl = lbRow.AddComponent<HorizontalLayoutGroup>(); lbhl.spacing = 10f; lbhl.childControlWidth = true; lbhl.childControlHeight = true; lbhl.childForceExpandWidth = true; lbhl.childForceExpandHeight = true;
            BuildLangButton(lbRow.transform, "简体中文", GameLang.Zh);
            BuildLangButton(lbRow.transform, "English",  GameLang.En);
            BuildLangButton(lbRow.transform, "日本語",   GameLang.Ja);

            // Independent BGM Volume Stepper Row
            BuildVolumeControlRow(stack.transform, "背景音乐 (BGM · 分区主题旋律)", s.bgmVolume, ColGold, (nv) =>
            {
                s.bgmVolume = Mathf.Clamp01(nv); s.audioEnabled = true; _gm.ApplyAudioSettingsFromSave(); MusouSaveSystem.Save(s);
                OpenTownModal(TownModalKind.Settings);
            });
            // Independent SFX Volume Stepper Row
            BuildVolumeControlRow(stack.transform, "战斗音效 (SFX · 刀光与技能)", s.sfxVolume, ColCyan, (nv) =>
            {
                s.sfxVolume = Mathf.Clamp01(nv); s.audioEnabled = true; _gm.ApplyAudioSettingsFromSave(); MusouSaveSystem.Save(s);
                _gm.Sfx.Play("parry", 0.72f);
                OpenTownModal(TownModalKind.Settings);
            });

            // Mute + Fullscreen Side-by-Side
            var dispRow = new GameObject("DispRow", typeof(RectTransform)); dispRow.transform.SetParent(stack.transform, false);
            var dLe = dispRow.AddComponent<LayoutElement>(); dLe.minHeight = 48f; dLe.preferredHeight = 48f; dLe.flexibleHeight = 0f;
            var dhl = dispRow.AddComponent<HorizontalLayoutGroup>(); dhl.spacing = 12f; dhl.childControlWidth = true; dhl.childControlHeight = true; dhl.childForceExpandWidth = true; dhl.childForceExpandHeight = false;
            MakeButton(dispRow.transform, $"总声音：{(s.audioEnabled ? "开启 ✓" : "已静音")}", false, () =>
            {
                s.audioEnabled = !s.audioEnabled; _gm.ApplyAudioSettingsFromSave(); MusouSaveSystem.Save(s); OpenTownModal(TownModalKind.Settings);
            }, 15, 48f, 2.65f);
            MakeButton(dispRow.transform, $"显示：{(Screen.fullScreen ? "全屏" : "窗口")}", false, () =>
            {
                Screen.fullScreen = !Screen.fullScreen; OpenTownModal(TownModalKind.Settings);
            }, 15, 48f, 2.65f);

            // Story Replay Scroll Row (Prologue & Epilogue!)
            var storyBox = MakeSolid(stack.transform, "StoryReplay", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(600f, 96f), new Color(0.08f, 0.04f, 0.16f, 0.88f));
            var stLe = storyBox.AddComponent<LayoutElement>(); stLe.minHeight = 96f; stLe.preferredHeight = 96f; stLe.flexibleHeight = 0f;
            MakeSolid(storyBox.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColSakura);
            var stHdr = MakeText(storyBox.transform, "SH", "✿  剧情回放卷轴（随时重温主线序章与凯旋大结局）", 14, TextAnchor.MiddleLeft, ColSakura,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            stHdr.fontStyle = FontStyle.Bold; stHdr.rectTransform.offsetMin = new Vector2(16f, -34f); stHdr.rectTransform.offsetMax = new Vector2(-16f, -6f);
            var stRow = new GameObject("SR", typeof(RectTransform)); stRow.transform.SetParent(storyBox.transform, false);
            var srrt = stRow.GetComponent<RectTransform>(); srrt.anchorMin = new Vector2(0f, 0f); srrt.anchorMax = new Vector2(1f, 0f);
            srrt.offsetMin = new Vector2(16f, 12f); srrt.offsetMax = new Vector2(-16f, 56f);
            var sthl = stRow.AddComponent<HorizontalLayoutGroup>(); sthl.spacing = 10f; sthl.childControlWidth = true; sthl.childControlHeight = true; sthl.childForceExpandWidth = true; sthl.childForceExpandHeight = false;
            MakeButton(stRow.transform, "回看【序章 · 血月初现】", false, () =>
            {
                CloseTownModal(); ShowBossDialogue(MusouDatabase.GetPrologueDialogue(), "Art/MusouUI/npc_shrine_priest");
            }, 14, 44f, 2.75f);
            MakeButton(stRow.transform, "回看【终章 · 樱海凯旋】", false, () =>
            {
                CloseTownModal(); ShowBossDialogue(MusouDatabase.GetEpilogueDialogue(), "Art/Enemies/demon_emperor");
            }, 14, 44f, 2.75f);

            MakeButton(stack.transform, "★  三档位存档管理（手动存 / 备份 / 切换 / 新建）", true, () => OpenSaveArchiveOverlay(fromTitle: false), 16, 52f, 2.45f);
            MakeButton(stack.transform, $"立即保存至当前【{MusouSaveSystem.GetDefaultSlotName(MusouSaveSystem.ActiveSlotIndex)}】", false, () =>
            {
                MusouSaveSystem.Save(s); ShowToast($"★ 已保存至【{s.slotName}】· {s.lastSavedTime}！");
            }, 16, 48f, 2.5f);

            var exitRow = new GameObject("ExitRow", typeof(RectTransform)); exitRow.transform.SetParent(stack.transform, false);
            var eLe = exitRow.AddComponent<LayoutElement>(); eLe.minHeight = 48f; eLe.preferredHeight = 48f; eLe.flexibleHeight = 0f;
            var ehl = exitRow.AddComponent<HorizontalLayoutGroup>(); ehl.spacing = 12f; ehl.childControlWidth = true; ehl.childControlHeight = true; ehl.childForceExpandWidth = true; ehl.childForceExpandHeight = false;
            MakeButton(exitRow.transform, "保存并返回标题封面", false, () => { MusouSaveSystem.Save(s); CloseTownModal(); _gm.EnterTitleScreen(); }, 15, 48f, 2.65f);
            MakeButton(exitRow.transform, "退出游戏", false, () => Application.Quit(), 15, 48f, 2.65f);

            // RIGHT 54%: CUSTOMIZABLE COMBAT KEYBINDING REMAPPER!
            var right = Make9Slice(parent, "SetRight", new Vector2(0.46f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, 1.55f);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(10f, 0f); right.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            AddMaskedBackdrop(right.transform, "Art/MusouUI/bg_bounty_hall", new Color(0.56f, 0.48f, 0.66f, 0.40f), 22f);

            var hR = MakeText(right.transform, "HR", "自定义战斗按键映射（点击右侧键位 → 按下新按键即可改键！）", 20, TextAnchor.MiddleLeft, ColCyan,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            hR.fontStyle = FontStyle.Bold; hR.rectTransform.offsetMin = new Vector2(36f, -72f); hR.rectTransform.offsetMax = new Vector2(-32f, -30f); AddCrispOutline(hR.gameObject, 1.3f);

            var kGrid = new GameObject("KeyGrid", typeof(RectTransform)); kGrid.transform.SetParent(right.transform, false);
            var kgrt = kGrid.GetComponent<RectTransform>(); kgrt.anchorMin = Vector2.zero; kgrt.anchorMax = Vector2.one;
            kgrt.offsetMin = new Vector2(36f, 108f); kgrt.offsetMax = new Vector2(-36f, -84f);
            var kgl = kGrid.AddComponent<GridLayoutGroup>(); kgl.cellSize = new Vector2(432f, 114f); kgl.spacing = new Vector2(14f, 14f);
            kgl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; kgl.constraintCount = 2;

            var keyDefs = new[]
            {
                ("attack",   "普攻 / 空连 / 下劈", "三连斩、空中 2 连及 [S+攻击] 坠地重劈"),
                ("skill_u",  "主动绝学槽 1 [U]",   "当前流派/混搭的 1 号主动技能"),
                ("skill_i",  "主动绝学槽 2 [I]",   "当前流派/混搭的 2 号主动技能"),
                ("skill_o",  "主动绝学槽 3 [O]",   "当前流派/混搭的 3 号主动技能"),
                ("talisman", "主动法宝大招 [Q]",   "释放当前穿戴 Boss 镇魂法宝"),
                ("ultimate", "无双奥义觉醒 [H]",   "无双满怒释放流派终极奥义"),
                ("parry",    "见切架势 [L]",       "长按最多 1 秒保持见切架势弹反破防（冷却 3 秒）"),
                ("dash",     "瞬步闪避 [Shift]",   "高速位移躲避红圈与全屏大招"),
                ("flask",    "回复生命葫芦 [E]",   "闯关中回复 35% 血量与 25% 蓝量"),
                ("capture",  "御灵金葫芦 [C]",     "灵兽秘境中收服虚弱野生灵兽"),
            };
            foreach (var kd in keyDefs)
            {
                string actId = kd.Item1;
                bool listening = _rebindingKeyAction == actId;
                KeyCode curK = MusouSaveSystem.GetKey(s, actId);
                var cell = MakeSolid(kGrid.transform, "KB_" + actId, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(432f, 114f),
                    listening ? new Color(0.32f, 0.10f, 0.24f, 0.94f) : new Color(0.09f, 0.05f, 0.17f, 0.88f));
                MakeSolid(cell.transform, "Acc", new Vector2(0f, 0.10f), new Vector2(0f, 0.90f), new Vector2(3f, 0f), new Vector2(4f, 0f), listening ? ColGold : ColCyan);

                var l1 = MakeText(cell.transform, "L1", kd.Item2, 16, TextAnchor.MiddleLeft, listening ? ColGold : ColIvory,
                    new Vector2(0f, 0.50f), new Vector2(0.66f, 0.94f), Vector2.zero, Vector2.zero);
                l1.fontStyle = FontStyle.Bold; l1.rectTransform.offsetMin = new Vector2(18f, 0f); AddCrispOutline(l1.gameObject, 1.1f);
                var l2 = MakeText(cell.transform, "L2", kd.Item3, 12, TextAnchor.MiddleLeft, ColMuted,
                    new Vector2(0f, 0.08f), new Vector2(0.66f, 0.52f), Vector2.zero, Vector2.zero);
                l2.horizontalOverflow = HorizontalWrapMode.Wrap; l2.rectTransform.offsetMin = new Vector2(18f, 0f);

                var kbBtn = MakeButton(cell.transform, listening ? "请按新键..." : $"[ {MusouSaveSystem.KeyShortLabel(curK)} ]", listening, () =>
                {
                    _rebindingKeyAction = listening ? "" : actId;
                    OpenTownModal(TownModalKind.Settings);
                }, 15, 48f, 2.7f);
                var kbrt = kbBtn.GetComponent<RectTransform>(); kbrt.anchorMin = kbrt.anchorMax = new Vector2(1f, 0.5f);
                kbrt.anchoredPosition = new Vector2(-76f, 0f); kbrt.sizeDelta = new Vector2(126f, 48f);
            }

            var rstKeysBtn = MakeButton(right.transform, "一键恢复全部默认按键（J / U / I / O / Q / H / L / Shift / E / C）", false, () =>
            {
                _rebindingKeyAction = "";
                MusouSaveSystem.ResetKeysToDefault(s);
                SyncCombatSkillDock();
                ShowToast("已恢复全部默认战斗按键！");
                OpenTownModal(TownModalKind.Settings);
            }, 15, 48f, 2.5f);
            var rkrt = rstKeysBtn.GetComponent<RectTransform>(); rkrt.anchorMin = new Vector2(0f, 0f); rkrt.anchorMax = new Vector2(1f, 0f);
            rkrt.offsetMin = new Vector2(44f, 36f); rkrt.offsetMax = new Vector2(-44f, 84f);
        }

        private void BuildVolumeControlRow(Transform parent, string label, float curVal, Color col, Action<float> onChanged)
        {
            var box = MakeSolid(parent, "Vol_" + label, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(600f, 76f), new Color(0.08f, 0.04f, 0.16f, 0.88f));
            var bLe = box.AddComponent<LayoutElement>(); bLe.minHeight = 76f; bLe.preferredHeight = 76f; bLe.flexibleHeight = 0f;
            MakeSolid(box.transform, "Acc", new Vector2(0f, 0.12f), new Vector2(0f, 0.88f), new Vector2(3f, 0f), new Vector2(4f, 0f), col);

            var t = MakeText(box.transform, "L", $"{label}   <color=#F6D17A>{Mathf.RoundToInt(curVal * 100f)}%</color>", 15, TextAnchor.MiddleLeft, ColIvory,
                new Vector2(0f, 0.50f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
            t.supportRichText = true; t.fontStyle = FontStyle.Bold; t.rectTransform.offsetMin = new Vector2(18f, 0f);

            var mBtn = MakeButton(box.transform, "－", false, () => onChanged(Mathf.Clamp01(curVal - 0.10f)), 18, 30f, 3.0f);
            var mrt = mBtn.GetComponent<RectTransform>(); mrt.anchorMin = mrt.anchorMax = new Vector2(0f, 0f); mrt.anchoredPosition = new Vector2(44f, 22f); mrt.sizeDelta = new Vector2(52f, 30f);

            var pBtn = MakeButton(box.transform, "＋", false, () => onChanged(Mathf.Clamp01(curVal + 0.10f)), 18, 30f, 3.0f);
            var prt = pBtn.GetComponent<RectTransform>(); prt.anchorMin = prt.anchorMax = new Vector2(1f, 0f); prt.anchoredPosition = new Vector2(-44f, 22f); prt.sizeDelta = new Vector2(52f, 30f);

            var barBg = MakeSolid(box.transform, "BarBg", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.02f, 0.09f, 0.96f));
            barBg.GetComponent<RectTransform>().offsetMin = new Vector2(82f, 14f); barBg.GetComponent<RectTransform>().offsetMax = new Vector2(-82f, 30f);
            var fill = MakeFillBar(barBg.transform, "F", Vector2.zero, Vector2.one, col);
            fill.fillAmount = Mathf.Clamp01(curVal);
        }

        // =========================================================================
        // 4. IN-STAGE COMBAT HUD + CLASSIC 《造梦西游》 BOTTOM SKILL DOCK!
        // =========================================================================
        private Sprite GetHeroAvatarSprite(bool hurtExpr, bool smileExpr)
        {
            var ar = _gm.Save != null ? MusouSaveSystem.GetEquipped(_gm.Save, EquipSlot.Armor) : null;
            string arSkin = (_gm.Save != null && !string.IsNullOrEmpty(_gm.Save.transmogArmorSkin)) ? _gm.Save.transmogArmorSkin
                          : ((ar != null && !string.IsNullOrEmpty(ar.skinKey)) ? ar.skinKey : "sakura");
            string hair = arSkin == "gothic" ? "obsidian_gold" : (arSkin == "sakura" || arSkin == "paladin" ? "sakura_azure" : "silver_crimson");
            string expr = hurtExpr ? "hurt" : (smileExpr ? "neutral" : "battle");
            return _gm.Visuals.LoadSprite($"Art/Portraits/yukine_{hair}_head_{expr}")
                ?? _gm.Visuals.LoadSprite("Art/Portraits/yukine_sakura_azure_head_battle");
        }

        private void BuildCircularAvatarMedallion(Transform parent, Vector2 anchorTopLeftPos, float size, out Image avatarImg, out Text lvlBadgeTxt)
        {
            var med = new GameObject("HeroAvatarMedallion", typeof(RectTransform)); med.transform.SetParent(parent, false);
            var mrt = med.GetComponent<RectTransform>(); mrt.anchorMin = mrt.anchorMax = new Vector2(0f, 1f);
            mrt.anchoredPosition = anchorTopLeftPos; mrt.sizeDelta = new Vector2(size, size);

            // Circular dark twilight interior backdrop + smooth circular mask!
            var maskGo = new GameObject("CircleMask", typeof(RectTransform)); maskGo.transform.SetParent(med.transform, false);
            var mkrt = maskGo.GetComponent<RectTransform>(); mkrt.anchorMin = mkrt.anchorMax = Vector2.one * 0.5f;
            mkrt.sizeDelta = new Vector2(size * 0.84f, size * 0.84f);
            var mki = maskGo.AddComponent<Image>(); mki.sprite = _spCircleMask; mki.color = new Color(0.14f, 0.08f, 0.24f, 1f);
            var mask = maskGo.AddComponent<Mask>(); mask.showMaskGraphic = true;

            var avGo = new GameObject("Avatar", typeof(RectTransform)); avGo.transform.SetParent(maskGo.transform, false);
            var avrt = avGo.GetComponent<RectTransform>(); avrt.anchorMin = avrt.anchorMax = Vector2.one * 0.5f;
            avrt.anchoredPosition = new Vector2(0f, -size * 0.03f); avrt.sizeDelta = new Vector2(size * 0.88f, size * 0.88f);
            avatarImg = avGo.AddComponent<Image>(); avatarImg.preserveAspect = true;
            avatarImg.sprite = GetHeroAvatarSprite(false, false);

            // Ornate Burnished Gold + Ruby Diamond Circular Ring on top!
            var ringGo = new GameObject("GoldRing", typeof(RectTransform)); ringGo.transform.SetParent(med.transform, false);
            var rrt = ringGo.GetComponent<RectTransform>(); rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            var ri = ringGo.AddComponent<Image>(); ri.sprite = _spAvatarRing; ri.raycastTarget = false;

            // Crimson-Gold Level Crest Pill tucked neatly at bottom of the medallion!
            var lvPill = MakeSolid(med.transform, "LvlCrest", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(72f, 24f), new Color(0.58f, 0.10f, 0.20f, 0.96f));
            MakeSolid(lvPill.transform, "TopL", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), ColGold);
            MakeSolid(lvPill.transform, "BotL", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), ColGold);
            lvlBadgeTxt = MakeText(lvPill.transform, "Lv", "Lv.1", 14, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            lvlBadgeTxt.fontStyle = FontStyle.Bold; AddCrispOutline(lvlBadgeTxt.gameObject, 1.3f);
        }

        private Image MakeGlossFillBar(Transform p, string name, Sprite glossSprite, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = glossSprite != null ? glossSprite : MusouGameManager.WhitePixel;
            img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillOrigin = 0; img.fillAmount = 1f;
            img.color = tint;
            return img;
        }

        private void BuildCombatHUD()
        {
            _combatRoot = MakeFullScreen(_canvas.transform, "CombatHUD");

            // === TOP-LEFT COMMERCIAL ARPG HERO STATUS CLUSTER (CIRCULAR LIVE AVATAR + GLOSSY BEVELED HP/MP/EXP!) ===
            var barDeck = MakeSolid(_combatRoot.transform, "HeroBarDeck", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(314f, -80f), new Vector2(444f, 118f), new Color(0.06f, 0.03f, 0.13f, 0.82f));
            MakeSolid(barDeck.transform, "TopTrim", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), new Color(0.94f, 0.76f, 0.40f, 0.88f));
            MakeSolid(barDeck.transform, "BotTrim", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), new Color(0.94f, 0.76f, 0.40f, 0.60f));
            MakeSolid(barDeck.transform, "RightTrim", new Vector2(1f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(3f, 0f), new Color(0.94f, 0.76f, 0.40f, 0.80f));

            // Row 1: Hero Name + Combat Power (Cleanly Inside Top Edge — ZERO Clipping!)
            var heroNm = MakeText(barDeck.transform, "HName", "星见·雪音", 17, TextAnchor.MiddleLeft, ColIvory, new Vector2(0f, 1f), new Vector2(0.50f, 1f), Vector2.zero, Vector2.zero);
            heroNm.fontStyle = FontStyle.Bold; heroNm.rectTransform.offsetMin = new Vector2(62f, -30f); heroNm.rectTransform.offsetMax = new Vector2(0f, -4f); AddCrispOutline(heroNm.gameObject, 1.4f);

            _lvlPowerTxt = MakeText(barDeck.transform, "LvlPwr", "★ 战力 620", 16, TextAnchor.MiddleRight, ColGold, new Vector2(0.42f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _lvlPowerTxt.fontStyle = FontStyle.Bold; _lvlPowerTxt.rectTransform.offsetMin = Vector2.zero; _lvlPowerTxt.rectTransform.offsetMax = new Vector2(-16f, -4f);
            _lvlPowerTxt.rectTransform.offsetMin = new Vector2(0f, -30f); AddCrispOutline(_lvlPowerTxt.gameObject, 1.4f);

            // Row 2: Glossy Beveled Crimson HP Bar (366 x 28)
            var hpRim = MakeSolid(barDeck.transform, "HpRim", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.90f, 0.72f, 0.36f, 0.90f));
            hpRim.GetComponent<RectTransform>().offsetMin = new Vector2(60f, -64f); hpRim.GetComponent<RectTransform>().offsetMax = new Vector2(-16f, -36f);
            var hpTrack = MakeSolid(hpRim.transform, "Track", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.08f, 0.02f, 0.06f, 0.96f));
            hpTrack.GetComponent<RectTransform>().offsetMin = new Vector2(2f, 2f); hpTrack.GetComponent<RectTransform>().offsetMax = new Vector2(-2f, -2f);
            _hpFill = MakeGlossFillBar(hpTrack.transform, "Hp", _spBarHp, Color.white);
            var hpTag = MakeText(hpTrack.transform, "Tag", "HP", 12, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.92f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hpTag.fontStyle = FontStyle.Bold; hpTag.rectTransform.offsetMin = new Vector2(8f, 0f); AddCrispOutline(hpTag.gameObject, 1.3f);
            _hpTxt = MakeText(hpTrack.transform, "HpT", "459 / 459", 15, TextAnchor.MiddleRight, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _hpTxt.fontStyle = FontStyle.Bold; _hpTxt.rectTransform.offsetMax = new Vector2(-10f, 0f); AddCrispOutline(_hpTxt.gameObject, 1.5f);

            // Row 3: Glossy Beveled Sapphire-Cyan MP Bar (334 x 22)
            var mpRim = MakeSolid(barDeck.transform, "MpRim", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.66f, 0.84f, 0.96f, 0.88f));
            mpRim.GetComponent<RectTransform>().offsetMin = new Vector2(60f, -92f); mpRim.GetComponent<RectTransform>().offsetMax = new Vector2(-46f, -70f);
            var mpTrack = MakeSolid(mpRim.transform, "Track", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.06f, 0.14f, 0.96f));
            mpTrack.GetComponent<RectTransform>().offsetMin = new Vector2(2f, 2f); mpTrack.GetComponent<RectTransform>().offsetMax = new Vector2(-2f, -2f);
            _mpFill = MakeGlossFillBar(mpTrack.transform, "Mp", _spBarMp, Color.white);
            var mpTag = MakeText(mpTrack.transform, "Tag", "MP", 11, TextAnchor.MiddleLeft, new Color(0.88f, 0.98f, 1f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            mpTag.fontStyle = FontStyle.Bold; mpTag.rectTransform.offsetMin = new Vector2(8f, 0f); AddCrispOutline(mpTag.gameObject, 1.3f);
            _mpTxt = MakeText(mpTrack.transform, "MpT", "142 / 142", 13, TextAnchor.MiddleRight, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _mpTxt.fontStyle = FontStyle.Bold; _mpTxt.rectTransform.offsetMax = new Vector2(-10f, 0f); AddCrispOutline(_mpTxt.gameObject, 1.6f);

            // Row 4: Integrated Slim Golden EXP Strip (Cleanly Embedded Inside Card Bottom!)
            var expRim = MakeSolid(barDeck.transform, "ExpRim", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.75f, 0.60f, 0.28f, 0.75f));
            expRim.GetComponent<RectTransform>().offsetMin = new Vector2(60f, -108f); expRim.GetComponent<RectTransform>().offsetMax = new Vector2(-72f, -98f);
            var expTrack = MakeSolid(expRim.transform, "Track", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.03f, 0.08f, 0.96f));
            expTrack.GetComponent<RectTransform>().offsetMin = new Vector2(1f, 1f); expTrack.GetComponent<RectTransform>().offsetMax = new Vector2(-1f, -1f);
            _expFill = MakeGlossFillBar(expTrack.transform, "ExpFill", _spBarExp, Color.white);

            // Circular Ornate Gold Medallion w/ Live Yukine Battle/Hurt Avatar & Lv Crest!
            BuildCircularAvatarMedallion(_combatRoot.transform, new Vector2(86f, -80f), 126f, out _combatAvatarImg, out _combatLvlBadgeTxt);

            // Compact Sub-Telemetry Strip (Flasks + Real Icon Currency Pills!)
            var subStrip = MakeSolid(_combatRoot.transform, "SubTelemetry", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(304f, -162f), new Vector2(414f, 36f), new Color(0.06f, 0.03f, 0.12f, 0.78f));
            MakeSolid(subStrip.transform, "BotLine", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), new Color(0.86f, 0.68f, 0.34f, 0.45f));

            var fr = new GameObject("Flasks", typeof(RectTransform)); fr.transform.SetParent(subStrip.transform, false);
            var frrt = fr.GetComponent<RectTransform>(); frrt.anchorMin = frrt.anchorMax = new Vector2(0f, 0.5f); frrt.anchoredPosition = new Vector2(54f, 0f); frrt.sizeDelta = new Vector2(96f, 34f);
            var fhl = fr.AddComponent<HorizontalLayoutGroup>(); fhl.spacing = 4f; fhl.childAlignment = TextAnchor.MiddleCenter; fhl.childControlWidth = false; fhl.childControlHeight = false;
            _flaskRow = fr.transform;

            MakeSolid(subStrip.transform, "Sep", new Vector2(0f, 0.18f), new Vector2(0f, 0.82f), new Vector2(106f, 0f), new Vector2(2f, 0f), new Color(0.90f, 0.74f, 0.40f, 0.40f));

            // Real Icon Soul Counter
            var sIco = new GameObject("SIco", typeof(RectTransform)); sIco.transform.SetParent(subStrip.transform, false);
            var sirt = sIco.GetComponent<RectTransform>(); sirt.anchorMin = sirt.anchorMax = new Vector2(0f, 0.5f); sirt.anchoredPosition = new Vector2(130f, 0f); sirt.sizeDelta = new Vector2(24f, 24f);
            var si = sIco.AddComponent<Image>(); si.sprite = _spSoulIcon; si.preserveAspect = true;
            _combatSoulsValTxt = MakeText(subStrip.transform, "SV", "0", 16, TextAnchor.MiddleLeft, ColGold, new Vector2(0f, 0f), new Vector2(0.64f, 1f), Vector2.zero, Vector2.zero);
            _combatSoulsValTxt.fontStyle = FontStyle.Bold; _combatSoulsValTxt.rectTransform.offsetMin = new Vector2(148f, 0f); AddCrispOutline(_combatSoulsValTxt.gameObject, 1.3f);

            // Real Icon Forge Stone Counter
            var stIco = new GameObject("StIco", typeof(RectTransform)); stIco.transform.SetParent(subStrip.transform, false);
            var stirt = stIco.GetComponent<RectTransform>(); stirt.anchorMin = stirt.anchorMax = new Vector2(0f, 0.5f); stirt.anchoredPosition = new Vector2(276f, 0f); stirt.sizeDelta = new Vector2(24f, 24f);
            var sti = stIco.AddComponent<Image>(); sti.sprite = _gm.Visuals.LoadSprite("Art/MusouUI/icon_cur_stone"); sti.preserveAspect = true;
            _combatStonesValTxt = MakeText(subStrip.transform, "StV", "0", 16, TextAnchor.MiddleLeft, ColCyan, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _combatStonesValTxt.fontStyle = FontStyle.Bold; _combatStonesValTxt.rectTransform.offsetMin = new Vector2(294f, 0f); AddCrispOutline(_combatStonesValTxt.gameObject, 1.3f);

            _bossBarRoot = new GameObject("BossBar", typeof(RectTransform)); _bossBarRoot.transform.SetParent(_combatRoot.transform, false);
            var bbrt = _bossBarRoot.GetComponent<RectTransform>(); bbrt.anchorMin = bbrt.anchorMax = new Vector2(0.5f, 1f); bbrt.anchoredPosition = new Vector2(0f, -104f); bbrt.sizeDelta = new Vector2(680f, 146f);
            var bbimg = _bossBarRoot.AddComponent<Image>(); bbimg.sprite = _spBossFrame; bbimg.preserveAspect = true;
            _bossHpFill = MakeGlossFillBar(_bossBarRoot.transform, "BHp", _spBarHp, new Color(1.05f, 0.85f, 0.90f, 1f));
            var bhRt = _bossHpFill.GetComponent<RectTransform>(); bhRt.anchorMin = new Vector2(0.155f, 0.378f); bhRt.anchorMax = new Vector2(0.875f, 0.542f);

            // Boss Guard / Break Stagger Bar right below Boss HP!
            var stRim = MakeSolid(_bossBarRoot.transform, "BStagRim", new Vector2(0.18f, 0.215f), new Vector2(0.85f, 0.345f), Vector2.zero, Vector2.zero, new Color(0.90f, 0.72f, 0.34f, 0.90f));
            var stTrack = MakeSolid(stRim.transform, "T", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.12f, 0.96f));
            stTrack.GetComponent<RectTransform>().offsetMin = new Vector2(1.5f, 1.5f); stTrack.GetComponent<RectTransform>().offsetMax = new Vector2(-1.5f, -1.5f);
            _bossStaggerFill = MakeGlossFillBar(stTrack.transform, "BStagFill", _spBarExp, Color.white);
            _bossStaggerTxt = MakeText(stTrack.transform, "BStagTxt", "护盾韧性 100%", 11, TextAnchor.MiddleCenter, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _bossStaggerTxt.fontStyle = FontStyle.Bold; AddCrispOutline(_bossStaggerTxt.gameObject, 1.3f);

            var bnPill = MakeSolid(_bossBarRoot.transform, "BNPill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 6f), new Vector2(400f, 36f), new Color(0.04f, 0.02f, 0.08f, 0.74f));
            _bossNameTxt = MakeText(bnPill.transform, "BNm", "", 22, TextAnchor.MiddleCenter, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _bossNameTxt.fontStyle = FontStyle.Bold; AddCrispOutline(_bossNameTxt.gameObject, 1.5f);
            var bpPill = MakeSolid(_bossBarRoot.transform, "BPPill", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(468f, 24f), new Color(0.04f, 0.02f, 0.08f, 0.80f));
            _bossPhaseTxt = MakeText(bpPill.transform, "BPh", "", 13, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _bossBarRoot.SetActive(false);

            _stageWaveTxt = MakeText(_combatRoot.transform, "StWave", "第一关 · 区域 1 / 3", 19, TextAnchor.MiddleRight, ColIvory, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-210f, -44f), new Vector2(360f, 32f));
            _stageWaveTxt.fontStyle = FontStyle.Bold; AddCrispOutline(_stageWaveTxt.gameObject, 1.4f);
            var pauseBtn = MakeButton(_combatRoot.transform, "暂停 / 回主城 [Esc]", false, TogglePause, 14, 38f, 2.85f);
            var pbrt = pauseBtn.GetComponent<RectTransform>(); pbrt.anchorMin = pbrt.anchorMax = new Vector2(1f, 1f); pbrt.anchoredPosition = new Vector2(-128f, -92f); pbrt.sizeDelta = new Vector2(188f, 38f);

            _comboTxt = MakeText(_combatRoot.transform, "Combo", "", 38, TextAnchor.MiddleRight, ColGold, new Vector2(1f, 0.72f), new Vector2(1f, 0.72f), new Vector2(-160f, 0f), new Vector2(260f, 54f));
            _comboTxt.fontStyle = FontStyle.Bold; AddCrispOutline(_comboTxt.gameObject, 1.8f);

            _goArrowRoot = new GameObject("GoArrow", typeof(RectTransform)); _goArrowRoot.transform.SetParent(_combatRoot.transform, false);
            var gart = _goArrowRoot.GetComponent<RectTransform>(); gart.anchorMin = gart.anchorMax = new Vector2(1f, 0.62f); gart.anchoredPosition = new Vector2(-135f, 0f); gart.sizeDelta = new Vector2(210f, 60f);
            var gaCg = _goArrowRoot.AddComponent<CanvasGroup>(); gaCg.blocksRaycasts = false; gaCg.interactable = false;
            _goArrowImg = _goArrowRoot.AddComponent<Image>(); _goArrowImg.sprite = _spBtnActive; _goArrowImg.type = Image.Type.Sliced; _goArrowImg.pixelsPerUnitMultiplier = 2.4f; _goArrowImg.raycastTarget = false;
            var got = MakeText(_goArrowRoot.transform, "T", "GO ▶ 前进", 24, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            got.fontStyle = FontStyle.Bold; got.raycastTarget = false; AddCrispOutline(got.gameObject, 1.5f);
            _goArrowRoot.SetActive(false);

            // === BOTTOM COMMERCIAL GLOWING JEWEL SKILL DOCK (7 SLOTS: [U][I][O][Q][H][L 见切][E]) ===
            var rail = MakeSolid(_combatRoot.transform, "SkillDockRail", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(884f, 60f), new Color(0.06f, 0.03f, 0.12f, 0.76f));
            MakeSolid(rail.transform, "TopGold", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 2f), new Color(0.94f, 0.76f, 0.40f, 0.78f));
            MakeSolid(rail.transform, "BotGold", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), new Color(0.94f, 0.76f, 0.40f, 0.52f));

            var slotRow = new GameObject("SkillJewelRow", typeof(RectTransform)); slotRow.transform.SetParent(_combatRoot.transform, false);
            var slrt = slotRow.GetComponent<RectTransform>(); slrt.anchorMin = slrt.anchorMax = new Vector2(0.5f, 0f);
            slrt.anchoredPosition = new Vector2(0f, 102f); slrt.sizeDelta = new Vector2(822f, 134f);
            var shl = slotRow.AddComponent<HorizontalLayoutGroup>(); shl.spacing = 12f; shl.childAlignment = TextAnchor.LowerCenter;
            shl.childControlWidth = false; shl.childControlHeight = false; shl.childForceExpandWidth = false; shl.childForceExpandHeight = false;

            var dockDefs = new[]
            {
                ("U", "升龙斩",   "Art/MusouUI/skill_dragon",     1, ColCyan),
                ("I", "火魔闪",   "Art/MusouUI/skill_blazedash",  3, ColGold),
                ("O", "樱刃雨",   "Art/MusouUI/skill_sakurarain", 2, ColSakura),
                ("Q", "法宝",     "Art/UI/charm_bell",            2, new Color(0.75f, 0.62f, 1f, 1f)),
                ("H", "无双爆",   "Art/MusouUI/skill_musou",      4, ColGold),
                ("L", "见切架势", "Art/UI/charm_iai",             1, ColCyan),
                ("E", "回血瓶",   "Art/UI/hud_flask_full",        1, ColGreen),
            };
            for (int i = 0; i < 7; i++)
            {
                bool isMusou = (i == 4);
                bool isParry = (i == 5);
                bool isFlask = (i == 6);
                float slotSz = isMusou ? 102f : 94f;
                var cell = new GameObject("Dock_" + i, typeof(RectTransform)); cell.transform.SetParent(slotRow.transform, false);
                cell.GetComponent<RectTransform>().sizeDelta = new Vector2(106f, 134f);

                // Spinning Golden Sunburst behind [H] 无双爆 when 100% Ready, or Cyan-Gold Burst behind [L] 见切 while Holding Stance!
                if (isMusou)
                {
                    _dockMusouGlow = SpawnSunburst(cell.transform, new Vector2(0f, 6f), 156f, new Color(1f, 0.72f, 0.25f, 0.92f), 28f);
                    if (_dockMusouGlow != null) _dockMusouGlow.SetActive(false);

                    // Dedicated Slim Golden Charge Bar cleanly perched ABOVE the [H] jewel frame (ZERO text overlap!)
                    var mRim = MakeSolid(cell.transform, "MRim", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -5f), new Vector2(98f, 11f), new Color(0.94f, 0.76f, 0.36f, 0.92f));
                    var mbg = MakeSolid(mRim.transform, "MBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.11f, 0.96f));
                    mbg.GetComponent<RectTransform>().offsetMin = new Vector2(1.5f, 1.5f); mbg.GetComponent<RectTransform>().offsetMax = new Vector2(-1.5f, -1.5f);
                    _musouFill = MakeGlossFillBar(mbg.transform, "MFill", _spBarExp, Color.white);
                }
                else if (isParry)
                {
                    _dockParryGlow = SpawnSunburst(cell.transform, new Vector2(0f, 4f), 146f, new Color(0.45f, 0.94f, 1.00f, 0.92f), -32f);
                    if (_dockParryGlow != null) _dockParryGlow.SetActive(false);
                }

                // Glowing Square Rarity Jewel Frame!
                var jewel = new GameObject("Jewel", typeof(RectTransform)); jewel.transform.SetParent(cell.transform, false);
                var jrt = jewel.GetComponent<RectTransform>(); jrt.anchorMin = jrt.anchorMax = new Vector2(0.5f, 0f);
                jrt.anchoredPosition = new Vector2(0f, 24f + slotSz * 0.5f); jrt.sizeDelta = new Vector2(slotSz, slotSz);
                var jImg = jewel.AddComponent<Image>();
                jImg.sprite = _spRaritySlots[dockDefs[i].Item4];
                if (isMusou) _dockMusouBg = jImg;
                if (isParry) _dockParryBg = jImg;

                // Inner Vibrant Skill Icon (fills cleanly inside the jewel border!)
                float innerSz = slotSz * 0.77f;
                var ico = new GameObject("Ico", typeof(RectTransform)); ico.transform.SetParent(jewel.transform, false);
                var irt = ico.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = Vector2.one * 0.5f; irt.sizeDelta = new Vector2(innerSz, innerSz);
                var im = ico.AddComponent<Image>(); im.sprite = _gm.Visuals.LoadSprite(dockDefs[i].Item3); im.preserveAspect = true;
                _dockSkillIcons[i] = im;
                if (i == 3) _dockTalismanIcon = im;

                // Vertical Cooldown Curtain strictly inside the inner icon square!
                var cdGo = MakeSolid(jewel.transform, "CdMask", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(innerSz, innerSz), new Color(0.02f, 0.01f, 0.06f, 0.74f));
                var cdImg = cdGo.GetComponent<Image>(); cdImg.type = Image.Type.Filled; cdImg.fillMethod = Image.FillMethod.Vertical; cdImg.fillOrigin = 0; cdImg.fillAmount = 0f;
                _dockCdOverlays[i] = cdImg;

                // Cooldown / Status Text (For Flask [E], neatly tucked into bottom-right corner badge so it never covers the gourd!)
                if (isFlask)
                {
                    var cntPill = MakeSolid(jewel.transform, "CntBadge", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 18f), new Vector2(36f, 22f), new Color(0.07f, 0.24f, 0.18f, 0.94f));
                    var cntT = MakeText(cntPill.transform, "CdT", "×2", 14, TextAnchor.MiddleCenter, ColGreen, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    cntT.fontStyle = FontStyle.Bold; AddCrispOutline(cntT.gameObject, 1.3f);
                    _dockCdTexts[i] = cntT;
                }
                else
                {
                    var cdTxt = MakeText(jewel.transform, "CdT", "", isMusou ? 19 : 22, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    cdTxt.fontStyle = FontStyle.Bold; AddCrispOutline(cdTxt.gameObject, 1.8f);
                    _dockCdTexts[i] = cdTxt;
                }

                // Crisp Top-Left Gilded Keycap Badge ([U] [I] [O] [Q] [H] [E])!
                var kcRim = MakeSolid(jewel.transform, "Keycap", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -13f), new Vector2(30f, 24f), new Color(0.92f, 0.74f, 0.36f, 0.95f));
                var kcIn = MakeSolid(kcRim.transform, "In", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.10f, 0.05f, 0.18f, 0.96f));
                kcIn.GetComponent<RectTransform>().offsetMin = new Vector2(1.5f, 1.5f); kcIn.GetComponent<RectTransform>().offsetMax = new Vector2(-1.5f, -1.5f);
                var kb = MakeText(kcIn.transform, "Key", dockDefs[i].Item1, 12, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                kb.fontStyle = FontStyle.Bold; AddCrispOutline(kb.gameObject, 1.1f);
                _dockKeycapTxts[i] = kb;

                // Clean Dedicated Nameplate Pill Strictly BELOW Jewel Frame (ZERO Overlap Forever!)
                var nmPill = MakeSolid(cell.transform, "NamePill", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 11f), new Vector2(104f, 22f), new Color(0.06f, 0.03f, 0.13f, 0.90f));
                var lbl = MakeText(nmPill.transform, "Lbl", dockDefs[i].Item2, 12, TextAnchor.MiddleCenter, isMusou ? ColGold : ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                lbl.fontStyle = FontStyle.Bold; AddCrispOutline(lbl.gameObject, 1.2f);
                _dockSkillLbls[i] = lbl;
                if (i == 3) _dockTalismanLbl = lbl;
            }

            var legendPill = MakeSolid(_combatRoot.transform, "KeyLegendPill", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(920f, 24f), new Color(0.04f, 0.02f, 0.09f, 0.76f));
            _combatKeyLegendTxt = MakeText(legendPill.transform, "KeyLegend",
                "<color=#F6D17A>[A/D]</color> 移动   <color=#F6D17A>[W/Space]</color> 二段跳   <color=#F6D17A>[J]</color> 连斩/空连   <color=#F6D17A>[S+J]</color> 坠地重劈   <color=#F6D17A>[长按 L]</color> 见切架势(1s/冷却3s)   <color=#F6D17A>[Shift]</color> 瞬步",
                13, TextAnchor.MiddleCenter, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _combatKeyLegendTxt.supportRichText = true; AddCrispOutline(_combatKeyLegendTxt.gameObject, 1.1f);

            // === SPIRIT PET CAPTURE REALM [C] GOLDEN GOURD PROMPT (Cleanly Perched ABOVE Skill Dock!) ===
            _capturePromptRoot = new GameObject("CaptureGourdPrompt", typeof(RectTransform));
            _capturePromptRoot.transform.SetParent(_combatRoot.transform, false);
            var cprt = _capturePromptRoot.GetComponent<RectTransform>();
            cprt.anchorMin = cprt.anchorMax = new Vector2(0.5f, 0f);
            cprt.anchoredPosition = new Vector2(0f, 206f);
            cprt.sizeDelta = new Vector2(560f, 68f);

            _capturePromptSunburst = SpawnSunburst(_capturePromptRoot.transform, new Vector2(-218f, 0f), 146f, new Color(1.0f, 0.84f, 0.30f, 0.95f), 34f);

            _capturePromptBg = _capturePromptRoot.AddComponent<Image>();
            _capturePromptBg.sprite = _spBtnActive;
            _capturePromptBg.type = Image.Type.Sliced;
            _capturePromptBg.pixelsPerUnitMultiplier = 2.25f;
            var capBtn = _capturePromptRoot.AddComponent<Button>();
            capBtn.targetGraphic = _capturePromptBg;
            capBtn.onClick.AddListener(() => _gm.TryThrowCaptureGourd());

            var cgIco = new GameObject("GourdIcon", typeof(RectTransform)); cgIco.transform.SetParent(_capturePromptRoot.transform, false);
            var cgirt = cgIco.GetComponent<RectTransform>(); cgirt.anchorMin = cgirt.anchorMax = new Vector2(0f, 0.5f);
            cgirt.anchoredPosition = new Vector2(52f, 2f); cgirt.sizeDelta = new Vector2(56f, 64f);
            var cgi = cgIco.AddComponent<Image>(); cgi.sprite = _gm.Visuals.LoadSprite("Art/MusouUI/icon_capture_gourd"); cgi.preserveAspect = true; cgi.raycastTarget = false;

            _capturePromptTxt = MakeText(_capturePromptRoot.transform, "CapT", "★ [C] 祭出御灵金葫芦收服！（剩余 ×3） ★", 19, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _capturePromptTxt.fontStyle = FontStyle.Bold; _capturePromptTxt.raycastTarget = false;
            _capturePromptTxt.rectTransform.offsetMin = new Vector2(82f, 4f); _capturePromptTxt.rectTransform.offsetMax = new Vector2(-24f, -4f);
            AddCrispOutline(_capturePromptTxt.gameObject, 1.6f);
            _capturePromptRoot.SetActive(false);

            _combatRoot.SetActive(false);
        }

        public void ShowStageCombatHUD()
        {
            _titleRoot.SetActive(false);
            _townRoot.SetActive(false);
            _modalRoot.SetActive(false);
            _pauseRoot.SetActive(false);
            _resultRoot.SetActive(false);
            if (_vnRoot != null) _vnRoot.SetActive(false);
            if (_cutInAnimRoutine != null) { StopCoroutine(_cutInAnimRoutine); _cutInAnimRoutine = null; }
            if (_cutInRoot != null) { _cutInRoot.SetActive(false); _cutInTimer = 0f; }
            if (_toastRoot != null) { _toastRoot.SetActive(false); _toastTimer = 0f; }
            _activeModal = TownModalKind.None;
            _combatRoot.SetActive(true);
            SetCombatBottomDockVisible(true);
            SetGoArrowVisible(false);

            SyncCombatSkillDock();
        }

        public void SyncCombatSkillDock()
        {
            if (_gm == null || _gm.Save == null) return;
            int[] dockIndices = { 0, 1, 2, 4 };
            for (int slotIdx = 0; slotIdx < 4; slotIdx++)
            {
                int di = dockIndices[slotIdx];
                var sk = MusouSaveSystem.GetEquippedSkill(_gm.Save, slotIdx);
                if (_dockSkillIcons[di] != null) _dockSkillIcons[di].sprite = _gm.Visuals.LoadSprite(sk.iconRes);
                if (_dockSkillLbls[di] != null)
                {
                    _dockSkillLbls[di].text = MusouLoc.T(sk.name);
                    _dockSkillLbls[di].color = slotIdx == 3 ? ColGold : sk.elemCol;
                }
            }
            var tal = MusouSaveSystem.GetEquipped(_gm.Save, EquipSlot.Talisman);
            if (_dockTalismanIcon != null && tal != null) _dockTalismanIcon.sprite = _gm.Visuals.LoadSprite(tal.iconRes);
            if (_dockTalismanLbl != null) _dockTalismanLbl.text = MusouLoc.T(tal != null ? tal.name : "法宝");

            // Sync dynamic rebound keycaps on the Combat Skill Dock & Legend!
            string[] dockActIds = { "skill_u", "skill_i", "skill_o", "talisman", "ultimate", "parry", "flask" };
            for (int i = 0; i < 7; i++)
                if (_dockKeycapTxts[i] != null)
                    _dockKeycapTxts[i].text = MusouSaveSystem.KeyShortLabel(MusouSaveSystem.GetKey(_gm.Save, dockActIds[i]));
            if (_combatKeyLegendTxt != null)
            {
                string kAtk = MusouSaveSystem.KeyShortLabel(MusouSaveSystem.GetKey(_gm.Save, "attack"));
                string kPar = MusouSaveSystem.KeyShortLabel(MusouSaveSystem.GetKey(_gm.Save, "parry"));
                string kDsh = MusouSaveSystem.KeyShortLabel(MusouSaveSystem.GetKey(_gm.Save, "dash"));
                _combatKeyLegendTxt.text = MusouLoc.T(
                    $"<color=#F6D17A>[A/D]</color> 移动   <color=#F6D17A>[W/Space]</color> 二段跳   <color=#F6D17A>[{kAtk}]</color> 连斩/空连   <color=#F6D17A>[S+{kAtk}]</color> 坠地重劈   <color=#F6D17A>[长按 {kPar}]</color> 见切架势(1s/冷却3s)   <color=#F6D17A>[{kDsh}]</color> 瞬步");
            }
        }

        public void SetGoArrowVisible(bool v) { if (_goArrowRoot) _goArrowRoot.SetActive(v); }

        // =========================================================================
        // 5. PAUSE MODAL, STAGE RESULT MODAL, BANNERS & TOAST
        // =========================================================================
        private void BuildPauseModal()
        {
            _pauseRoot = MakeFullScreen(_canvas.transform, "PauseModal");
            MakeSolid(_pauseRoot.transform, "Veil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ColVeil);
            var win = Make9Slice(_pauseRoot.transform, "PWin", Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(560f, 410f), 1.65f);
            AddMaskedBackdrop(win.transform, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.68f, 0.52f, 0.64f, 0.42f), 20f);
            var hdr = MakeText(win.transform, "H", "闯关暂停", 30, TextAnchor.MiddleCenter, ColGold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(400f, 42f));
            hdr.fontStyle = FontStyle.Bold; AddCrispOutline(hdr.gameObject, 1.5f);

            var st = new GameObject("Btns", typeof(RectTransform)); st.transform.SetParent(win.transform, false);
            var srt = st.GetComponent<RectTransform>(); srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = new Vector2(84f, 48f); srt.offsetMax = new Vector2(-84f, -116f);
            var vl = st.AddComponent<VerticalLayoutGroup>(); vl.spacing = 14f; vl.childAlignment = TextAnchor.MiddleCenter; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;

            MakeButton(st.transform, "继续战斗 [Esc]", true, TogglePause, 19, 52f, 2.5f);
            MakeButton(st.transform, "重新挑战本关", false, () =>
            {
                _pauseRoot.SetActive(false);
                if (_gm.CurrentStage.isBossRush) _gm.StartBossRush(_gm.CurrentStage.bossRushTier);
                else if (_gm.CurrentStage.isPetRealm) _gm.StartPetRealm(_gm.CurrentStage.petRealmPetId);
                else if (_gm.CurrentStage.isTowerFloor) _gm.StartTowerFloor(_gm.CurrentStage.towerFloor);
                else _gm.StartStage(_gm.CurrentStage.stageIndex, _gm.IsHellMode);
            }, 19, 52f, 2.5f);
            MakeButton(st.transform, "撤回樱花主城（保留已捡装备）", false, () => { _pauseRoot.SetActive(false); _gm.EnterMainTown(); }, 18, 52f, 2.5f);
            _pauseRoot.SetActive(false);
        }

        private void TogglePause()
        {
            if (_gm.Flow != MusouFlow.InStage || (_resultRoot != null && _resultRoot.activeSelf)) return;
            _pauseRoot.SetActive(!_pauseRoot.activeSelf);
        }

        private void BuildResultModalShell()
        {
            _resultRoot = MakeFullScreen(_canvas.transform, "StageResultModal");
            MakeSolid(_resultRoot.transform, "Veil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.05f, 0.82f));
            var win = Make9Slice(_resultRoot.transform, "RWin", Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1380f, 760f), 1.45f);
            _resultBody = win.transform;
            _resultRoot.SetActive(false);
        }

        public void ShowStageResultModal(bool victory, string rank, StageDef stage, float timeSec, int exp, int souls, int stones, List<EquipItem> loots)
        {
            if (_bannerRoot != null) { _bannerRoot.SetActive(false); _bannerTimer = 0f; }
            if (_toastRoot != null) { _toastRoot.SetActive(false); _toastTimer = 0f; }
            foreach (Transform c in _resultBody) Destroy(c.gameObject);
            _resultRoot.SetActive(true);

            // Warm celebratory shrine backdrop spanning whole victory window!
            AddMaskedBackdrop(_resultBody, victory ? "Art/MusouUI/bg_talisman_sanctuary" : "Art/MusouUI/bg_demon_tower",
                victory ? new Color(0.76f, 0.60f, 0.68f, 0.48f) : new Color(0.46f, 0.36f, 0.52f, 0.48f), 24f);

            // === LEFT 34%: YUKINE PAPER-DOLL CELEBRATION + GIANT STAMPED RANK EMBLEM! ===
            var leftPane = MakeSolid(_resultBody, "LeftHero", new Vector2(0f, 0f), new Vector2(0.34f, 1f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.03f, 0.12f, 0.52f));
            leftPane.GetComponent<RectTransform>().offsetMin = new Vector2(28f, 28f); leftPane.GetComponent<RectTransform>().offsetMax = new Vector2(-6f, -28f);

            Color rankCol = rank == "S" ? ColGold : (rank == "A" ? ColSakura : (victory ? ColCyan : ColCrimson));
            SpawnSunburst(leftPane.transform, new Vector2(0f, 20f), 380f, new Color(rankCol.r, rankCol.g, rankCol.b, 0.68f), 18f);

            if (_spPaperDoll != null)
            {
                var pd = new GameObject("VicYukine", typeof(RectTransform)); pd.transform.SetParent(leftPane.transform, false);
                var pdrt = pd.GetComponent<RectTransform>(); pdrt.anchorMin = pdrt.anchorMax = new Vector2(0.5f, 0.48f); pdrt.sizeDelta = new Vector2(360f, 520f);
                var pdi = pd.AddComponent<Image>(); pdi.sprite = _spPaperDoll; pdi.preserveAspect = true;
                if (!victory) pdi.color = new Color(0.78f, 0.72f, 0.85f, 1f);
            }

            // Giant Spinning Stamped Rank Emblem (S / A / B / C)!
            var rankBadge = new GameObject("RankStamp", typeof(RectTransform)); rankBadge.transform.SetParent(leftPane.transform, false);
            var rbrt = rankBadge.GetComponent<RectTransform>(); rbrt.anchorMin = rbrt.anchorMax = new Vector2(1f, 1f);
            rbrt.anchoredPosition = new Vector2(-78f, -86f); rbrt.sizeDelta = new Vector2(138f, 138f);
            SpawnSunburst(rankBadge.transform, Vector2.zero, 200f, new Color(rankCol.r, rankCol.g, rankCol.b, 0.95f), 30f);
            var rbSlot = rankBadge.AddComponent<Image>(); rbSlot.sprite = _spRaritySlots[rank == "S" ? 3 : (rank == "A" ? 2 : (victory ? 1 : 4))];
            var rbPulse = rankBadge.AddComponent<UiSpinAndPulse>(); rbPulse.SpinSpeed = 0f; rbPulse.PulseAmp = 0.05f; rbPulse.PulseFreq = 3.2f;
            var rTxt = MakeText(rankBadge.transform, "R", rank, 74, TextAnchor.MiddleCenter, rankCol, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rTxt.fontStyle = FontStyle.Bold; AddCrispOutline(rTxt.gameObject, 2.5f);

            var lFoot = MakeSolid(leftPane.transform, "LFoot", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero,
                victory ? new Color(0.62f, 0.12f, 0.22f, 0.90f) : new Color(0.18f, 0.08f, 0.16f, 0.90f));
            lFoot.GetComponent<RectTransform>().offsetMin = new Vector2(16f, 18f); lFoot.GetComponent<RectTransform>().offsetMax = new Vector2(-16f, 64f);
            var lft = MakeText(lFoot.transform, "T", victory ? $"★  评级 {rank} · 凯旋而归  ★" : "整军强化 · 再战强敌！", 20, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            lft.fontStyle = FontStyle.Bold; AddCrispOutline(lft.gameObject, 1.3f);

            // === RIGHT 66%: CELEBRATION BANNER + 3 ICON REWARD CHIPS + GLOWING JEWEL SQUARE LOOT GRID! ===
            var rightPane = new GameObject("RightRewards", typeof(RectTransform)); rightPane.transform.SetParent(_resultBody, false);
            var rprt = rightPane.GetComponent<RectTransform>(); rprt.anchorMin = new Vector2(0.34f, 0f); rprt.anchorMax = new Vector2(1f, 1f);
            rprt.offsetMin = new Vector2(16f, 28f); rprt.offsetMax = new Vector2(-34f, -28f);

            var hdrBg = MakeSolid(rightPane.transform, "HdrBg", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                victory ? new Color(0.42f, 0.08f, 0.16f, 0.86f) : new Color(0.18f, 0.06f, 0.14f, 0.86f));
            hdrBg.GetComponent<RectTransform>().offsetMin = new Vector2(0f, -104f); hdrBg.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            var hdr = MakeText(hdrBg.transform, "Hdr", victory ? "★  通关大捷 · 百鬼伏诛！  ★" : "败退主城 · 强化再战！", 34, TextAnchor.MiddleCenter,
                victory ? ColGold : ColCrimson, new Vector2(0f, 0.40f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            hdr.fontStyle = FontStyle.Bold; AddCrispOutline(hdr.gameObject, 1.8f);
            var meta = MakeText(hdrBg.transform, "Meta", $"{stage.code} · {stage.title}     |     通关用时 {timeSec:F1} 秒", 16, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 0f), new Vector2(1f, 0.42f), Vector2.zero, Vector2.zero);

            // 3 Juicy Icon Reward Chips!
            var curRow = new GameObject("CurRewards", typeof(RectTransform)); curRow.transform.SetParent(rightPane.transform, false);
            var crrt = curRow.GetComponent<RectTransform>(); crrt.anchorMin = new Vector2(0f, 1f); crrt.anchorMax = new Vector2(1f, 1f);
            crrt.offsetMin = new Vector2(0f, -172f); crrt.offsetMax = new Vector2(0f, -116f);
            var crhl = curRow.AddComponent<HorizontalLayoutGroup>(); crhl.spacing = 14f; crhl.childControlWidth = true; crhl.childControlHeight = true; crhl.childForceExpandWidth = true;
            MakeIconRewardPill(curRow.transform, "Art/MusouUI/icon_act_skills", $"经验  +{exp}",     ColSakura);
            MakeIconRewardPill(curRow.transform, "Art/UI/hud_soul_icon",        $"樱魂  +{souls}",   ColGold);
            MakeIconRewardPill(curRow.transform, "Art/MusouUI/icon_cur_stone",  $"强化石  +{stones}", ColCyan);

            // Glowing Jewel Square Loot Tray!
            var lootTray = MakeSolid(rightPane.transform, "LootTray", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.03f, 0.11f, 0.78f));
            lootTray.GetComponent<RectTransform>().offsetMin = new Vector2(0f, 90f); lootTray.GetComponent<RectTransform>().offsetMax = new Vector2(0f, -186f);

            string hint = loots.Count > 0
                ? $"★ 本关满屏爆装战利品（共 {loots.Count} 件，已全部自动收入行囊）："
                : (victory ? "通关奖励已全部发放！回樱花主城炼器强化或祈愿抽装战力飙升！" : "提示：回主城强化神兵、点高技能或祈愿抽装后再来挑战！");
            var lHdr = MakeText(lootTray.transform, "LHdr", hint, 16, TextAnchor.MiddleLeft, ColGold, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            lHdr.fontStyle = FontStyle.Bold; lHdr.rectTransform.offsetMin = new Vector2(22f, -44f); lHdr.rectTransform.offsetMax = new Vector2(-22f, -10f);

            var grid = new GameObject("LootJewelGrid", typeof(RectTransform)); grid.transform.SetParent(lootTray.transform, false);
            var grt = grid.GetComponent<RectTransform>(); grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(26f, 16f); grt.offsetMax = new Vector2(-26f, -52f);
            var gl = grid.AddComponent<GridLayoutGroup>(); gl.cellSize = new Vector2(152f, 166f); gl.spacing = new Vector2(12f, 10f);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 5;

            int lim = Mathf.Min(10, loots.Count);
            for (int i = 0; i < lim; i++)
            {
                var it = loots[i];
                var wrap = new GameObject("LW_" + i, typeof(RectTransform)); wrap.transform.SetParent(grid.transform, false);
                if (it.rarity >= ItemRarity.Legendary)
                {
                    Color rc = MusouDatabase.GetRarityColor(it.rarity);
                    SpawnSunburst(wrap.transform, new Vector2(0f, 16f), 172f, new Color(rc.r, rc.g, rc.b, 0.90f), 26f);
                }
                var slot = CreateJewelSlotCell(wrap.transform, it, false, showEquipTag: false, slotSize: 120f, emptyHint: "", onClick: null);
                var srt = slot.GetComponent<RectTransform>(); srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f); srt.anchoredPosition = new Vector2(0f, -64f);

                var nm = MakeText(wrap.transform, "Nm", it.name, 13, TextAnchor.MiddleCenter, MusouDatabase.GetRarityColor(it.rarity), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 18f), new Vector2(0f, 34f));
                nm.fontStyle = FontStyle.Bold; nm.horizontalOverflow = HorizontalWrapMode.Wrap;
                AddCrispOutline(nm.gameObject, 1.0f);
            }

            // Bottom Action Buttons Row
            var btnRow = new GameObject("Btns", typeof(RectTransform)); btnRow.transform.SetParent(rightPane.transform, false);
            var brt = btnRow.GetComponent<RectTransform>(); brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f);
            brt.offsetMin = new Vector2(0f, 12f); brt.offsetMax = new Vector2(0f, 70f);
            var bhl = btnRow.AddComponent<HorizontalLayoutGroup>(); bhl.spacing = 16f; bhl.childControlWidth = true; bhl.childControlHeight = true; bhl.childForceExpandWidth = true;

            MakeButton(btnRow.transform, "返回樱花主城（换装/活动）", true, () => { _resultRoot.SetActive(false); _gm.EnterMainTown(); }, 17, 56f, 2.4f);
            MakeButton(btnRow.transform, "再刷一遍本关！", false, () =>
            {
                _resultRoot.SetActive(false);
                if (stage.isBossRush) _gm.StartBossRush(stage.bossRushTier);
                else if (stage.isPetRealm) _gm.StartPetRealm(stage.petRealmPetId);
                else if (stage.isTowerFloor) _gm.StartTowerFloor(stage.towerFloor);
                else _gm.StartStage(stage.stageIndex, _gm.IsHellMode);
            }, 17, 56f, 2.4f);
            if (victory && stage.isTowerFloor)
            {
                int nf = stage.towerFloor + 1;
                MakeButton(btnRow.transform, $"继续登塔 · 第 {nf} 层 ▶", false, () => { _resultRoot.SetActive(false); _gm.StartTowerFloor(nf); }, 17, 56f, 2.4f);
            }
            else if (victory && !stage.isTowerFloor && stage.stageIndex + 1 < MusouDatabase.Stages.Length)
            {
                int nextIdx = stage.stageIndex + 1;
                MakeButton(btnRow.transform, "直接挑战下一关 ▶", false, () => { _resultRoot.SetActive(false); _gm.StartStage(nextIdx, _gm.IsHellMode); }, 17, 56f, 2.4f);
            }
        }

        // --- CELEBRATORY SPIRIT PET CAPTURE VICTORY MODAL ---
        public void ShowPetCaptureResultModal(MusouDatabase.PetDef pet, bool isFirstCapture, int bonusEssence, int bonusSouls, int exp, int stones, float timeSec)
        {
            if (_bannerRoot != null) { _bannerRoot.SetActive(false); _bannerTimer = 0f; }
            if (_toastRoot != null) { _toastRoot.SetActive(false); _toastTimer = 0f; }
            foreach (Transform c in _resultBody) Destroy(c.gameObject);
            _resultRoot.SetActive(true);
            AddMaskedBackdrop(_resultBody, "Art/MusouUI/bg_talisman_sanctuary", new Color(0.86f, 0.74f, 0.88f, 0.56f), 24f);

            var leftPane = MakeSolid(_resultBody, "CapPetLeft", new Vector2(0f, 0f), new Vector2(0.40f, 1f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.03f, 0.14f, 0.58f));
            leftPane.GetComponent<RectTransform>().offsetMin = new Vector2(28f, 28f); leftPane.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, -28f);
            SpawnSunburst(leftPane.transform, new Vector2(0f, 28f), 420f, new Color(pet.elemCol.r, pet.elemCol.g, pet.elemCol.b, 0.86f), 24f);
            var pArt = new GameObject("CapPetArt", typeof(RectTransform)); pArt.transform.SetParent(leftPane.transform, false);
            var partRt = pArt.GetComponent<RectTransform>(); partRt.anchorMin = partRt.anchorMax = new Vector2(0.5f, 0.55f); partRt.sizeDelta = new Vector2(360f, 360f);
            var pi = pArt.AddComponent<Image>(); pi.sprite = _gm.Visuals.LoadSprite(pet.iconRes); pi.preserveAspect = true;
            var bob = pArt.AddComponent<UiFloatBob>(); bob.Amp = 8f; bob.Freq = 2.4f;

            var tagBar = MakeSolid(leftPane.transform, "TagB", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero, new Color(0.62f, 0.12f, 0.22f, 0.94f));
            tagBar.GetComponent<RectTransform>().offsetMin = new Vector2(20f, 22f); tagBar.GetComponent<RectTransform>().offsetMax = new Vector2(-20f, 74f);
            var tt = MakeText(tagBar.transform, "T", isFirstCapture ? $"★ 新收服灵宠 · {pet.name} ★" : $"★ 灵气共鸣 · {pet.name} ★", 20, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            tt.fontStyle = FontStyle.Bold; AddCrispOutline(tt.gameObject, 1.4f);

            var rightPane = new GameObject("CapRight", typeof(RectTransform)); rightPane.transform.SetParent(_resultBody, false);
            var rprt = rightPane.GetComponent<RectTransform>(); rprt.anchorMin = new Vector2(0.40f, 0f); rprt.anchorMax = new Vector2(1f, 1f);
            rprt.offsetMin = new Vector2(18f, 28f); rprt.offsetMax = new Vector2(-34f, -28f);

            var hdrBg = MakeSolid(rightPane.transform, "Hdr", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.48f, 0.10f, 0.18f, 0.90f));
            hdrBg.GetComponent<RectTransform>().offsetMin = new Vector2(0f, -112f); hdrBg.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            var hT = MakeText(hdrBg.transform, "T", isFirstCapture ? "★  御灵金葫芦 · 收服大成功！  ★" : "★  灵气共鸣 · 炼成进化丹！  ★", 34, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.38f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            hT.fontStyle = FontStyle.Bold; AddCrispOutline(hT.gameObject, 1.8f);
            MakeText(hdrBg.transform, "Sub", $"灵兽秘境 · {pet.realmTitle}     |     收服用时 {timeSec:F1} 秒     |     剩余御灵金葫芦 ×{_gm.Save.captureGourds}", 15, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 0f), new Vector2(1f, 0.40f), Vector2.zero, Vector2.zero);

            var curRow = new GameObject("Cur", typeof(RectTransform)); curRow.transform.SetParent(rightPane.transform, false);
            var crrt = curRow.GetComponent<RectTransform>(); crrt.anchorMin = new Vector2(0f, 1f); crrt.anchorMax = new Vector2(1f, 1f);
            crrt.offsetMin = new Vector2(0f, -184f); crrt.offsetMax = new Vector2(0f, -126f);
            var hl = curRow.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 12f; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true;
            MakeIconRewardPill(curRow.transform, "Art/MusouUI/icon_capture_gourd", $"进化丹  +{bonusEssence}", ColCyan);
            MakeIconRewardPill(curRow.transform, "Art/UI/hud_soul_icon",           $"樱魂  +{bonusSouls}",     ColGold);
            MakeIconRewardPill(curRow.transform, "Art/MusouUI/icon_act_skills",    $"经验  +{exp}",            ColSakura);

            // Evolution Goal Preview Card!
            var evoBox = MakePlaque(rightPane.transform, "EvoGoal", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 2.2f, new Color(0.96f, 0.92f, 1.0f, 0.96f));
            evoBox.GetComponent<RectTransform>().offsetMin = new Vector2(0f, 96f); evoBox.GetComponent<RectTransform>().offsetMax = new Vector2(0f, -200f);
            var evoImgGo = new GameObject("EvoPreview", typeof(RectTransform)); evoImgGo.transform.SetParent(evoBox.transform, false);
            var evrt = evoImgGo.GetComponent<RectTransform>(); evrt.anchorMin = evrt.anchorMax = new Vector2(1f, 0.5f); evrt.anchoredPosition = new Vector2(-148f, 0f); evrt.sizeDelta = new Vector2(240f, 220f);
            var evi = evoImgGo.AddComponent<Image>(); evi.sprite = _gm.Visuals.LoadSprite(pet.evolvedIconRes); evi.preserveAspect = true;
            var evoTxt = MakeText(evoBox.transform, "ET",
                $"<color=#F6D17A>【进化预告：Lv.5 仙灵蜕变】</color>\n" +
                $"在主城【灵宠仙苑】喂养【{pet.name}】升至 Lv.5，\n即可彻底蜕变进化为二阶真身：\n" +
                $"<color=#FF9CC8>★ {pet.evolvedName} ★</color>\n" +
                $"（消耗 1 颗灵宠进化丹享半价升级优惠！）",
                18, TextAnchor.MiddleLeft, ColIvory, Vector2.zero, new Vector2(0.68f, 1f), Vector2.zero, Vector2.zero);
            evoTxt.supportRichText = true; evoTxt.lineSpacing = 1.38f;
            evoTxt.rectTransform.offsetMin = new Vector2(36f, 20f); evoTxt.rectTransform.offsetMax = new Vector2(-10f, -20f); AddCrispOutline(evoTxt.gameObject, 1.3f);

            var btnRow = new GameObject("Btns", typeof(RectTransform)); btnRow.transform.SetParent(rightPane.transform, false);
            var brt = btnRow.GetComponent<RectTransform>(); brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f);
            brt.offsetMin = new Vector2(0f, 12f); brt.offsetMax = new Vector2(0f, 74f);
            var bhl = btnRow.AddComponent<HorizontalLayoutGroup>(); bhl.spacing = 14f; bhl.childControlWidth = true; bhl.childControlHeight = true; bhl.childForceExpandWidth = true;

            MakeButton(btnRow.transform, "前往灵宠仙苑查看 / 进化 ▶", true, () =>
            {
                _resultRoot.SetActive(false);
                _gm.EnterMainTown();
                OpenTownModal(TownModalKind.Pets);
            }, 17, 58f, 2.35f);
            MakeButton(btnRow.transform, "再闯本秘境刷进化丹", false, () => { _resultRoot.SetActive(false); _gm.StartPetRealm(pet.id); }, 17, 58f, 2.4f);
            MakeButton(btnRow.transform, "返回樱花主城", false, () => { _resultRoot.SetActive(false); _gm.EnterMainTown(); }, 17, 58f, 2.4f);
        }

        // =========================================================================
        // 5B. ANIME ULTIMATE CUT-IN & BOSS PRE-FIGHT VN DIALOGUE OVERLAYS!
        // =========================================================================
        private void BuildUltimateCutInOverlay()
        {
            _cutInRoot = MakeFullScreen(_canvas.transform, "UltimateCutInOverlay");
            _cutInCg = _cutInRoot.AddComponent<CanvasGroup>();
            _cutInCg.blocksRaycasts = false;
            _cutInCg.interactable = false;
            _cutInRoot.SetActive(false);
        }

        public void ShowUltimateCutIn(string title, string sub, Color themeCol)
        {
            if (_cutInRoot == null) return;
            if (_cutInAnimRoutine != null) { StopCoroutine(_cutInAnimRoutine); _cutInAnimRoutine = null; }
            _cutInAnimRoutine = StartCoroutine(UltimateCutInCoroutine(title, sub, themeCol));
        }

        private IEnumerator UltimateCutInCoroutine(string title, string sub, Color themeCol)
        {
            foreach (Transform c in _cutInRoot.transform) Destroy(c.gameObject);
            _cutInRoot.SetActive(true);
            _cutInRoot.transform.SetAsLastSibling();
            _cutInCg.alpha = 1f;
            _cutInTimer = 0f;

            // Sleek Horizontal Masked Anime Cut-In Strip (Zero RectMask2D angle mismatch, frames Yukine's ears, eyes & blazing sword 100%!)
            var strip = new GameObject("CutInStrip", typeof(RectTransform)); strip.transform.SetParent(_cutInRoot.transform, false);
            var srt = strip.GetComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.58f);
            srt.sizeDelta = new Vector2(1960f, 10f);
            strip.AddComponent<RectMask2D>();

            var stripBg = MakeSolid(strip.transform, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.08f, 0.02f, 0.11f, 0.96f));
            stripBg.GetComponent<Image>().raycastTarget = false;

            // Brand-New Dynamic Action Close-Up Illustration framed squarely on Yukine's fox ears, glowing eyes & iai katana!
            var artGo = new GameObject("CutInActionArt", typeof(RectTransform)); artGo.transform.SetParent(strip.transform, false);
            var artRt = artGo.GetComponent<RectTransform>(); artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.sizeDelta = new Vector2(1060f, 420f);
            artRt.anchoredPosition = new Vector2(-620f, -24f);
            var artImg = artGo.AddComponent<Image>();
            artImg.sprite = _spCutInUltimate != null ? _spCutInUltimate : _spPaperDoll;
            artImg.preserveAspect = true;
            artImg.color = Color.white;
            artImg.raycastTarget = false;

            // Right-Side Soft Crimson-Indigo Vignette so Golden Ultimate Calligraphy Pops with 100% Contrast!
            var rScrim = MakeSolid(strip.transform, "RightScrim", new Vector2(0.45f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.01f, 0.10f, 0.52f));
            rScrim.GetComponent<Image>().raycastTarget = false;

            // 14 High-Speed Animated Anime Speedlines streaking furiously right-to-left!
            var speedLines = new List<(RectTransform rt, float spd)>();
            for (int i = 0; i < 14; i++)
            {
                var sl = MakeSolid(strip.transform, "Speed_" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(UnityEngine.Random.Range(-800f, 900f), UnityEngine.Random.Range(-130f, 130f)),
                    new Vector2(UnityEngine.Random.Range(220f, 560f), UnityEngine.Random.Range(2.5f, 6.0f)),
                    i % 2 == 0 ? new Color(1f, 0.88f, 0.55f, 0.65f) : new Color(themeCol.r, themeCol.g, themeCol.b, 0.65f));
                sl.GetComponent<Image>().raycastTarget = false;
                speedLines.Add((sl.GetComponent<RectTransform>(), UnityEngine.Random.Range(1500f, 2600f)));
            }

            // 16 Whipping Glowing Sakura Petals rushing across the cut-in!
            var spPetal = _gm.Visuals.LoadSprite("Art/VFX/vfx_sakura_petal");
            var cutPetals = new List<(RectTransform rt, float spd, float spin)>();
            if (spPetal != null)
            {
                for (int i = 0; i < 16; i++)
                {
                    var pg = new GameObject("CPet_" + i, typeof(RectTransform)); pg.transform.SetParent(strip.transform, false);
                    var prt = pg.GetComponent<RectTransform>(); prt.anchorMin = prt.anchorMax = Vector2.one * 0.5f;
                    prt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-900f, 950f), UnityEngine.Random.Range(-135f, 135f));
                    float sz = UnityEngine.Random.Range(22f, 44f);
                    prt.sizeDelta = new Vector2(sz, sz);
                    var pi = pg.AddComponent<Image>(); pi.sprite = spPetal; pi.color = new Color(1f, 0.78f, 0.90f, 0.92f); pi.raycastTarget = false;
                    cutPetals.Add((prt, UnityEngine.Random.Range(950f, 1750f), UnityEngine.Random.Range(-360f, 360f)));
                }
            }

            // Blazing Double Crimson-Gold Energy Blade Borders Top & Bottom!
            MakeSolid(strip.transform, "TopBlade", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -4f), new Vector2(0f, 8f), themeCol).GetComponent<Image>().raycastTarget = false;
            MakeSolid(strip.transform, "TopCore",  new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -4f), new Vector2(0f, 2.5f), Color.white).GetComponent<Image>().raycastTarget = false;
            MakeSolid(strip.transform, "BotBlade", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f,  4f), new Vector2(0f, 8f), ColGold).GetComponent<Image>().raycastTarget = false;
            MakeSolid(strip.transform, "BotCore",  new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f,  4f), new Vector2(0f, 2.5f), Color.white).GetComponent<Image>().raycastTarget = false;

            // Radiant Sunburst Behind Right-Side Calligraphy Title!
            var burst = SpawnSunburst(strip.transform, new Vector2(390f, 10f), 390f, new Color(themeCol.r, themeCol.g, themeCol.b, 0.55f), 38f);
            if (burst != null) { var bi = burst.GetComponent<Image>(); if (bi != null) bi.raycastTarget = false; }

            // Slamming Calligraphy Ultimate Title + Subtitle Cleanly Centered Vertically on Right Half!
            var titleBox = new GameObject("TitleSlam", typeof(RectTransform)); titleBox.transform.SetParent(strip.transform, false);
            var tbrt = titleBox.GetComponent<RectTransform>(); tbrt.anchorMin = tbrt.anchorMax = new Vector2(0.5f, 0.5f);
            tbrt.anchoredPosition = new Vector2(360f, 4f); tbrt.sizeDelta = new Vector2(960f, 196f);
            var tbCg = titleBox.AddComponent<CanvasGroup>(); tbCg.alpha = 0f; tbCg.blocksRaycasts = false;

            var tt = MakeText(titleBox.transform, "CutT", $"★  {title}  ★", 48, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.42f), new Vector2(1f, 0.94f), Vector2.zero, Vector2.zero);
            tt.fontStyle = FontStyle.Bold; tt.raycastTarget = false; AddCrispOutline(tt.gameObject, 2.8f);
            var st = MakeText(titleBox.transform, "CutS", sub, 22, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 0.08f), new Vector2(1f, 0.44f), Vector2.zero, Vector2.zero);
            st.fontStyle = FontStyle.Bold; st.raycastTarget = false; AddCrispOutline(st.gameObject, 1.8f);

            // Blazing Initial Sword-Slash Light Beam ripping across the cut-in seam!
            var slashBeam = MakeSolid(_cutInRoot.transform, "SlashBeam", new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(2040f, 22f), new Color(1f, 0.96f, 0.85f, 0.96f));
            var sbRt = slashBeam.GetComponent<RectTransform>();
            var sbImg = slashBeam.GetComponent<Image>(); sbImg.raycastTarget = false;

            float t = 0f;
            float totalDur = 1.32f;
            while (t < totalDur)
            {
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                t += dt;

                // 0.00..0.14s: Explosive Katana Slash-Open!
                float openP = Mathf.Clamp01(t / 0.14f);
                float openEase = 1f - Mathf.Pow(1f - openP, 3f);
                float closeP = t > 1.02f ? Mathf.Clamp01((t - 1.02f) / 0.30f) : 0f;
                float closeEase = closeP * closeP;

                float targetH = Mathf.Lerp(324f, 0f, closeEase) * openEase;
                srt.sizeDelta = new Vector2(1960f, Mathf.Max(2f, targetH));

                // Initial white-gold katana flash beam flares and fades!
                float beamA = t < 0.22f ? (1f - t / 0.22f) : 0f;
                sbImg.color = new Color(1f, 0.94f, 0.82f, beamA);
                sbRt.sizeDelta = new Vector2(2040f * Mathf.Clamp01(t / 0.08f), Mathf.Lerp(26f, 4f, Mathf.Clamp01(t / 0.22f)));

                // Action Illustration high-speed slide-in from left + continuous dramatic camera zoom!
                float slideP = Mathf.Clamp01(t / 0.24f);
                float slideEase = 1f - Mathf.Pow(1f - slideP, 3f);
                artRt.anchoredPosition = new Vector2(Mathf.Lerp(-720f, -430f, slideEase), -24f);
                artRt.localScale = Vector3.one * Mathf.Lerp(1.00f, 1.09f, Mathf.Clamp01(t / totalDur));

                // Title Slam-In from Right with punchy overshoot!
                float titleP = Mathf.Clamp01((t - 0.08f) / 0.20f);
                float titleEase = 1f - Mathf.Pow(1f - titleP, 3f);
                tbCg.alpha = titleEase * (1f - closeEase);
                tbrt.anchoredPosition = new Vector2(Mathf.Lerp(660f, 360f, titleEase), 4f);
                tbrt.localScale = Vector3.one * Mathf.Lerp(1.55f, 1.0f, titleEase);

                // Animate high-speed anime speedlines & whipping sakura petals!
                for (int i = 0; i < speedLines.Count; i++)
                {
                    var sl = speedLines[i];
                    var pos = sl.rt.anchoredPosition; pos.x -= sl.spd * dt;
                    if (pos.x < -1250f) pos.x = 1250f;
                    sl.rt.anchoredPosition = pos;
                }
                for (int i = 0; i < cutPetals.Count; i++)
                {
                    var cp = cutPetals[i];
                    var pos = cp.rt.anchoredPosition; pos.x += cp.spd * dt; pos.y -= 90f * dt;
                    if (pos.x > 1200f) { pos.x = -1150f; pos.y = UnityEngine.Random.Range(-115f, 115f); }
                    cp.rt.anchoredPosition = pos;
                    cp.rt.Rotate(0f, 0f, cp.spin * dt);
                }

                _cutInCg.alpha = 1f - closeEase;
                yield return null;
            }

            _cutInRoot.SetActive(false);
            _cutInAnimRoutine = null;
        }

        private void BuildBossDialogueOverlay()
        {
            _vnRoot = MakeFullScreen(_canvas.transform, "BossVNDialogue");
            MakeSolid(_vnRoot.transform, "Veil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.06f, 0.52f));

            // Full-screen invisible click-to-advance backdrop button
            var advBtn = _vnRoot.AddComponent<Button>();
            advBtn.onClick.AddListener(AdvanceBossDialogue);

            // Heroine Portrait (Left)
            var hGo = new GameObject("VNHero", typeof(RectTransform)); hGo.transform.SetParent(_vnRoot.transform, false);
            var hrt = hGo.GetComponent<RectTransform>(); hrt.anchorMin = hrt.anchorMax = new Vector2(0f, 0f);
            hrt.anchoredPosition = new Vector2(280f, 340f); hrt.sizeDelta = new Vector2(340f, 440f);
            _vnHeroImg = hGo.AddComponent<Image>(); _vnHeroImg.sprite = _spPaperDoll; _vnHeroImg.preserveAspect = true; _vnHeroImg.raycastTarget = false;

            // Boss Portrait (Right)
            var bGo = new GameObject("VNBoss", typeof(RectTransform)); bGo.transform.SetParent(_vnRoot.transform, false);
            var brt = bGo.GetComponent<RectTransform>(); brt.anchorMin = brt.anchorMax = new Vector2(1f, 0f);
            brt.anchoredPosition = new Vector2(-280f, 330f); brt.sizeDelta = new Vector2(360f, 380f);
            _vnBossImg = bGo.AddComponent<Image>(); _vnBossImg.preserveAspect = true; _vnBossImg.raycastTarget = false;

            // Bottom Ornate Lacquer VN Dialogue Box
            var box = Make9Slice(_vnRoot.transform, "VNBox", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 136f), new Vector2(1380f, 212f), 1.65f);
            var nameTag = MakeSolid(box.transform, "SpeakerTag", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(204f, -12f), new Vector2(320f, 42f), new Color(0.62f, 0.12f, 0.22f, 0.96f));
            MakeSolid(nameTag.transform, "Line", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), ColGold);
            _vnSpeakerTxt = MakeText(nameTag.transform, "ST", "", 20, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _vnSpeakerTxt.fontStyle = FontStyle.Bold; AddCrispOutline(_vnSpeakerTxt.gameObject, 1.4f);

            _vnBodyTxt = MakeText(box.transform, "BT", "", 22, TextAnchor.UpperLeft, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _vnBodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap; _vnBodyTxt.lineSpacing = 1.42f;
            _vnBodyTxt.rectTransform.offsetMin = new Vector2(56f, 44f); _vnBodyTxt.rectTransform.offsetMax = new Vector2(-56f, -52f);
            AddCrispOutline(_vnBodyTxt.gameObject, 1.3f);

            var tip = MakeText(box.transform, "Tip", "✦  点击画面或按 [空格 / Enter] 继续对话    ·    [Esc] 跳过  ✦", 14, TextAnchor.MiddleRight, ColGold, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
            tip.fontStyle = FontStyle.Bold; tip.rectTransform.offsetMin = new Vector2(40f, 18f); tip.rectTransform.offsetMax = new Vector2(-46f, 44f);

            _vnRoot.SetActive(false);
        }

        public void ShowBossDialogue(MusouDatabase.BossDialogueLine[] lines, string bossPortraitRes)
        {
            if (lines == null || lines.Length == 0 || _vnRoot == null) return;
            // Cleanly dismiss active cut-in, center banner, and bottom combat dock during cinematic VN confrontation!
            if (_cutInAnimRoutine != null) { StopCoroutine(_cutInAnimRoutine); _cutInAnimRoutine = null; }
            if (_cutInRoot != null) { _cutInRoot.SetActive(false); _cutInTimer = 0f; }
            if (_bannerRoot != null) { _bannerRoot.SetActive(false); _bannerTimer = 0f; }
            SetCombatBottomDockVisible(false);

            _vnLines = lines; _vnIdx = 0; _vnBossPortraitRes = bossPortraitRes;
            if (_vnBossImg != null) _vnBossImg.sprite = _gm.Visuals.LoadSprite(bossPortraitRes);
            _vnRoot.SetActive(true);
            RefreshBossDialogueStep();
        }

        private void CloseBossDialogue()
        {
            if (_vnRoot != null) _vnRoot.SetActive(false);
            SetCombatBottomDockVisible(true);
        }

        private void SetCombatBottomDockVisible(bool visible)
        {
            if (_combatRoot == null) return;
            var rail = _combatRoot.transform.Find("SkillDockRail"); if (rail != null) rail.gameObject.SetActive(visible);
            var row = _combatRoot.transform.Find("SkillJewelRow"); if (row != null) row.gameObject.SetActive(visible);
            var leg = _combatRoot.transform.Find("KeyLegendPill"); if (leg != null) leg.gameObject.SetActive(visible);
        }

        private void RefreshBossDialogueStep()
        {
            if (_vnLines == null || _vnIdx >= _vnLines.Length) { CloseBossDialogue(); return; }
            var ln = _vnLines[_vnIdx];
            _vnSpeakerTxt.text = MusouLoc.T(ln.speaker);
            _vnBodyTxt.text = $"“{MusouLoc.T(ln.text)}”";
            if (_vnHeroImg != null) _vnHeroImg.color = ln.isHero ? Color.white : new Color(0.45f, 0.42f, 0.52f, 0.85f);
            if (_vnBossImg != null) _vnBossImg.color = ln.isHero ? new Color(0.45f, 0.42f, 0.52f, 0.85f) : Color.white;
        }

        private void AdvanceBossDialogue()
        {
            if (_vnRoot == null || !_vnRoot.activeSelf) return;
            _gm.Sfx.Play("soul", 0.40f);
            _vnIdx++;
            if (_vnLines == null || _vnIdx >= _vnLines.Length) CloseBossDialogue();
            else RefreshBossDialogueStep();
        }

        private void BuildBannerAndToast()
        {
            // === 1. UPPER-SKY SUMI-E INK & GOLD COMBAT BANNER (100% CLICK-THROUGH, NEVER BLOCKS ACTION!) ===
            _bannerRoot = new GameObject("CenterBanner", typeof(RectTransform)); _bannerRoot.transform.SetParent(_canvas.transform, false);
            _bannerRt = _bannerRoot.GetComponent<RectTransform>();
            _bannerRt.anchorMin = _bannerRt.anchorMax = new Vector2(0.5f, 0.835f);
            _bannerRt.sizeDelta = new Vector2(790f, 118f);
            _bannerCg = _bannerRoot.AddComponent<CanvasGroup>();
            _bannerCg.blocksRaycasts = false;
            _bannerCg.interactable = false;

            var bSp = _gm.Visuals.LoadSprite("Art/MusouUI/ui_banner_brush");
            if (bSp != null)
            {
                var bgGo = new GameObject("BrushBg", typeof(RectTransform)); bgGo.transform.SetParent(_bannerRoot.transform, false);
                var bgRt = bgGo.GetComponent<RectTransform>(); bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = new Vector2(-46f, -24f); bgRt.offsetMax = new Vector2(46f, 24f);
                var bImg = bgGo.AddComponent<Image>(); bImg.sprite = bSp; bImg.color = new Color(1f, 1f, 1f, 0.94f); bImg.raycastTarget = false;
            }
            _bannerTitle = MakeText(_bannerRoot.transform, "BT", "", 34, TextAnchor.MiddleCenter, ColGold, new Vector2(0f, 0.44f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
            _bannerTitle.fontStyle = FontStyle.Bold; _bannerTitle.raycastTarget = false; AddCrispOutline(_bannerTitle.gameObject, 2.0f);
            _bannerSub = MakeText(_bannerRoot.transform, "BS", "", 16, TextAnchor.MiddleCenter, ColIvory, new Vector2(0f, 0.08f), new Vector2(1f, 0.46f), Vector2.zero, Vector2.zero);
            _bannerSub.fontStyle = FontStyle.Bold; _bannerSub.raycastTarget = false; AddCrispOutline(_bannerSub.gameObject, 1.4f);
            _bannerRoot.SetActive(false);

            // === 2. LUXURY TOP-FLOATING GILDED SAKURA TOAST RIBBON (HIGH SAFE ZONE, 100% CLICK-THROUGH!) ===
            _toastRoot = new GameObject("Toast", typeof(RectTransform)); _toastRoot.transform.SetParent(_canvas.transform, false);
            _toastRt = _toastRoot.GetComponent<RectTransform>();
            _toastRt.anchorMin = _toastRt.anchorMax = new Vector2(0.5f, 0.892f);
            _toastRt.sizeDelta = new Vector2(640f, 64f);
            _toastCg = _toastRoot.AddComponent<CanvasGroup>();
            _toastCg.blocksRaycasts = false;
            _toastCg.interactable = false;

            var tSp = _gm.Visuals.LoadSprite("Art/MusouUI/ui_toast_ribbon");
            var timg = _toastRoot.AddComponent<Image>();
            timg.sprite = tSp != null ? tSp : _spBtnActive;
            timg.type = Image.Type.Sliced;
            timg.pixelsPerUnitMultiplier = tSp != null ? 2.15f : 2.8f;
            timg.raycastTarget = false;

            _toastTxt = MakeText(_toastRoot.transform, "TT", "", 18, TextAnchor.MiddleCenter, ColGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _toastTxt.fontStyle = FontStyle.Bold;
            _toastTxt.raycastTarget = false;
            _toastTxt.rectTransform.offsetMin = new Vector2(76f, 6f);
            _toastTxt.rectTransform.offsetMax = new Vector2(-76f, -6f);
            AddCrispOutline(_toastTxt.gameObject, 1.5f);
            _toastRoot.SetActive(false);
        }

        public void ShowCenterBanner(string title, string sub)
        {
            // Dismiss any lingering minor toast so the dramatic sumi-e banner never overlaps another notification!
            if (_toastRoot != null) { _toastRoot.SetActive(false); _toastTimer = 0f; }
            _bannerTitle.text = MusouLoc.T(title); _bannerSub.text = MusouLoc.T(sub);
            // Auto-dodge Boss HP bar when active so the banner sits cleanly below it and still well above enemies!
            bool bossVis = _bossBarRoot != null && _bossBarRoot.activeSelf;
            float ay = bossVis ? 0.765f : 0.845f;
            _bannerRt.anchorMin = _bannerRt.anchorMax = new Vector2(0.5f, ay);
            _bannerRt.anchoredPosition = new Vector2(0f, -14f);
            _bannerRoot.SetActive(true);
            _bannerRoot.transform.SetAsLastSibling();
            _bannerTotalDur = 2.0f;
            _bannerTimer = _bannerTotalDur;
            _bannerCg.alpha = 0f;
        }

        public void ShowToast(string msg)
        {
            if (_toastRoot == null) return;
            string locMsg = MusouLoc.T(msg);
            _toastTxt.text = $"✦  {locMsg}  ✦";
            // Auto-size cleanly to message length so short toasts stay sleek & long toasts never clip!
            float charW = MusouLoc.IsEn ? 11.5f : 18.5f;
            float w = Mathf.Clamp(220f + locMsg.Length * charW, 440f, 880f);
            _toastRt.sizeDelta = new Vector2(w, 62f);

            // High safe zone: right below the modal top bar in Town/Modals, or auto-dodging Boss Bar / Sumi-e Banner in Combat!
            bool inCombat = _combatRoot != null && _combatRoot.activeSelf;
            bool bossVis = inCombat && _bossBarRoot != null && _bossBarRoot.activeSelf;
            bool bannerVis = _bannerRoot != null && _bannerRoot.activeSelf;
            float ay = bossVis ? 0.765f : (bannerVis ? 0.942f : 0.892f);
            _toastRt.anchorMin = _toastRt.anchorMax = new Vector2(0.5f, ay);
            _toastRt.anchoredPosition = new Vector2(0f, -16f);
            _toastRoot.SetActive(true);
            _toastRoot.transform.SetAsLastSibling();
            _toastTotalDur = 2.05f;
            _toastTimer = _toastTotalDur;
            _toastCg.alpha = 0f;
        }

        public void SpawnFloatText(Vector3 wpos, string text, Color col, int size = 24)
        {
            var go = new GameObject("FT", typeof(RectTransform)); go.transform.SetParent(_floatRoot, false);
            var t = go.AddComponent<Text>(); t.font = _font; t.fontSize = size; t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter; t.color = col; t.text = MusouLoc.T(text); t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            AddCrispOutline(go, 1.8f);
            var ft = go.AddComponent<MusouFloatText>();
            ft.WorldPos = wpos; ft.Life = ft.MaxLife = 0.85f; ft.Label = t; ft.Rt = go.GetComponent<RectTransform>(); ft.BaseColor = col;
            if (Camera.main != null) ft.Rt.position = Camera.main.WorldToScreenPoint(wpos);
        }

        // =========================================================================
        // LIVE TICK
        // =========================================================================
        public void TickHUD(float dt)
        {
            if (_vnRoot != null && _vnRoot.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) AdvanceBossDialogue();
                else if (Input.GetKeyDown(KeyCode.Escape)) CloseBossDialogue();
                return;
            }
            if (!string.IsNullOrEmpty(_rebindingKeyAction) && _activeModal == TownModalKind.Settings)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    _rebindingKeyAction = ""; OpenTownModal(TownModalKind.Settings); return;
                }
                if (Input.anyKeyDown)
                {
                    foreach (KeyCode kc in Enum.GetValues(typeof(KeyCode)))
                    {
                        if (kc == KeyCode.None || kc >= KeyCode.Mouse0 || kc == KeyCode.Escape) continue;
                        if (Input.GetKeyDown(kc))
                        {
                            MusouSaveSystem.SetKey(_gm.Save, _rebindingKeyAction, kc);
                            _rebindingKeyAction = "";
                            SyncCombatSkillDock();
                            _gm.Sfx.Play("parry", 0.65f);
                            ShowToast($"已绑定新按键：[ {MusouSaveSystem.KeyShortLabel(kc)} ]！");
                            OpenTownModal(TownModalKind.Settings);
                            return;
                        }
                    }
                }
                return;
            }
            if (_cutInTimer > 0f && _cutInRoot != null)
            {
                _cutInTimer -= dt;
                if (_cutInTimer < 0.35f) _cutInCg.alpha = Mathf.Clamp01(_cutInTimer / 0.35f);
                if (_cutInTimer <= 0f) _cutInRoot.SetActive(false);
            }
            if (_gm.Flow == MusouFlow.Title)
            {
                if (_saveArchiveRoot != null && _saveArchiveRoot.activeSelf)
                {
                    if (Input.GetKeyDown(KeyCode.Escape)) { CloseSaveArchiveOverlay(); RefreshTitleSaveSummaryCard(); }
                    return;
                }
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    _gm.Sfx.Play("kanji", 0.55f);
                    if (_gm.Save == null) _gm.ResetFreshSave();
                    _gm.EnterMainTown();
                }
                return;
            }
            if (_gm.Flow == MusouFlow.InStage && Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            else if (_saveArchiveRoot != null && _saveArchiveRoot.activeSelf && Input.GetKeyDown(KeyCode.Escape)) CloseSaveArchiveOverlay();
            else if (_petEvoRoot != null && _petEvoRoot.activeSelf && Input.GetKeyDown(KeyCode.Escape)) { ClosePetEvolutionOverlay(); OpenTownModal(TownModalKind.Pets); }
            else if (_gachaFxRoot != null && _gachaFxRoot.activeSelf && Input.GetKeyDown(KeyCode.Escape))
            {
                if (_gachaAnimRoutine != null) _gachaSkipRequested = true;
                else CloseGachaOverlay();
            }
            else if (_gm.Flow == MusouFlow.MainTown && IsTownModalOpen && Input.GetKeyDown(KeyCode.Escape)) CloseTownModal();

            if (_bannerTimer > 0f && _bannerRoot != null)
            {
                _bannerTimer -= dt;
                float elapsed = _bannerTotalDur - _bannerTimer;
                if (elapsed < 0.20f)
                {
                    float p = Mathf.Clamp01(elapsed / 0.20f);
                    float ease = 1f - (1f - p) * (1f - p);
                    _bannerCg.alpha = ease;
                    _bannerRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-16f, 0f, ease));
                }
                else if (_bannerTimer < 0.45f)
                {
                    float p = Mathf.Clamp01(_bannerTimer / 0.45f);
                    _bannerCg.alpha = p;
                    _bannerRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(14f, 0f, p));
                }
                else
                {
                    _bannerCg.alpha = 1f;
                    _bannerRt.anchoredPosition = Vector2.zero;
                }
                if (_bannerTimer <= 0f) _bannerRoot.SetActive(false);
            }
            if (_toastTimer > 0f && _toastRoot != null)
            {
                _toastTimer -= dt;
                float elapsed = _toastTotalDur - _toastTimer;
                if (elapsed < 0.16f)
                {
                    float p = Mathf.Clamp01(elapsed / 0.16f);
                    float ease = 1f - (1f - p) * (1f - p);
                    _toastCg.alpha = ease;
                    _toastRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-16f, 0f, ease));
                }
                else if (_toastTimer < 0.42f)
                {
                    float p = Mathf.Clamp01(_toastTimer / 0.42f);
                    _toastCg.alpha = p;
                    _toastRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(16f, 0f, p));
                }
                else
                {
                    _toastCg.alpha = 1f;
                    _toastRt.anchoredPosition = Vector2.zero;
                }
                if (_toastTimer <= 0f) _toastRoot.SetActive(false);
            }

            if (_goArrowRoot != null && _goArrowRoot.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.08f;
                _goArrowRoot.transform.localScale = new Vector3(pulse, pulse, 1f);
            }

            if (_townRoot != null && _townRoot.activeSelf)
            {
                float dotPulse = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.14f;
                if (_dotSignIn != null && _dotSignIn.activeSelf) _dotSignIn.transform.localScale = Vector3.one * dotPulse;
                if (_dotQuests != null && _dotQuests.activeSelf) _dotQuests.transform.localScale = Vector3.one * dotPulse;
                if (_dotGacha  != null && _dotGacha.activeSelf)  _dotGacha.transform.localScale  = Vector3.one * dotPulse;
                UpdateTownNpcOverlays();
            }

            // Live 1Hz Real-World Calendar Midnight Check & Countdown Refresh!
            _dailyClockTimer += dt;
            if (_dailyClockTimer >= 1.0f)
            {
                _dailyClockTimer = 0f;
                if (_gm.Save != null)
                {
                    bool rolledOver = MusouSaveSystem.EnsureDailyCalendarSync(_gm.Save);
                    if (rolledOver)
                    {
                        _shopOffers = null;
                        RefreshMainTownHUD();
                        ShowToast("★ 新的一天（00:00）已到！每日签到、悬赏与万宝阁免费刷新已重置！ ★");
                        if (_activeModal == TownModalKind.SignIn || _activeModal == TownModalKind.Quests || _activeModal == TownModalKind.Shop)
                            OpenTownModal(_activeModal);
                    }
                    else
                    {
                        string todayStr = MusouSaveSystem.GetTodayDateKey();
                        string remStr = MusouSaveSystem.GetTimeUntilMidnightText();
                        if (_activeModal == TownModalKind.SignIn && _signInCountdownTxt != null)
                        {
                            bool signed = MusouSaveSystem.HasSignedInToday(_gm.Save);
                            int nd = _gm.Save.signInClaimedCount >= MusouDatabase.SignInRewards.Length ? 1 : (_gm.Save.signInClaimedCount + 1);
                            _signInCountdownTxt.text = MusouLoc.T(signed
                                ? $"今日 ({todayStr}) 已签领！距明日 00:00 解锁第 {nd} 日还剩 {remStr}"
                                : $"今日日期：{todayStr}  ·  距次日 00:00 刷新还剩 {remStr}");
                        }
                        if (_activeModal == TownModalKind.Quests && _bountyCountdownTxt != null)
                            _bountyCountdownTxt.text = MusouLoc.T($"今日 {todayStr} · 00:00 重置 ({remStr})");
                    }
                }
            }

            if (_combatRoot != null && _combatRoot.activeSelf) RefreshCombatHUD();
        }

        private void RefreshCombatHUD()
        {
            var h = _gm.Hero; var s = _gm.Save; var st = MusouSaveSystem.ComputeHeroStats(s);
            float hpPct = Mathf.Clamp01(h.Hp / Mathf.Max(1f, h.MaxHp));
            _hpFill.fillAmount = hpPct;
            _mpFill.fillAmount = Mathf.Clamp01(h.Mp / Mathf.Max(1f, h.MaxMp));
            _expFill.fillAmount = Mathf.Clamp01(s.exp / (float)Mathf.Max(1, MusouSaveSystem.ExpNeededForLevel(s.level)));
            _hpTxt.text = $"{Mathf.CeilToInt(h.Hp)} / {Mathf.CeilToInt(h.MaxHp)}";
            _mpTxt.text = $"{Mathf.FloorToInt(h.Mp)} / {Mathf.CeilToInt(h.MaxMp)}";
            _lvlPowerTxt.text = MusouLoc.T($"★ 战力 {st.CombatPower}");
            if (_combatLvlBadgeTxt != null) _combatLvlBadgeTxt.text = $"Lv.{s.level}";
            if (_combatAvatarImg != null) _combatAvatarImg.sprite = GetHeroAvatarSprite(hurtExpr: h.FlashTimer > 0f || hpPct < 0.35f, smileExpr: false);
            if (_combatSoulsValTxt != null) _combatSoulsValTxt.text = $"{s.souls}";
            if (_combatStonesValTxt != null) _combatStonesValTxt.text = $"{s.forgeStones}";

            while (_flaskImgs.Count < h.MaxFlasks)
            {
                var fg = new GameObject("Fl", typeof(RectTransform)); fg.transform.SetParent(_flaskRow, false);
                fg.GetComponent<RectTransform>().sizeDelta = new Vector2(28f, 32f);
                var fi = fg.AddComponent<Image>(); fi.preserveAspect = true; _flaskImgs.Add(fi);
            }
            for (int i = 0; i < _flaskImgs.Count; i++) _flaskImgs[i].sprite = i < h.Flasks ? _spFlaskFull : _spFlaskEmpty;

            if (_gm.CurrentStage != null)
            {
                int zShow = Mathf.Min(_gm.CurrentZoneIndex + 1, _gm.CurrentStage.zones.Length);
                _stageWaveTxt.text = MusouLoc.T(_gm.CurrentStage.isBossRush
                    ? $"{_gm.CurrentStage.code}  ·  第 {zShow}/{_gm.CurrentStage.zones.Length} 战"
                    : $"{_gm.CurrentStage.code} {_gm.CurrentStage.title}  ·  区域 {zShow}/{_gm.CurrentStage.zones.Length}");
            }
            _comboTxt.text = _gm.ComboCount > 1 ? MusouLoc.T($"{_gm.ComboCount} 连击!") : "";

            var boss = _gm.GetActiveBoss();
            bool hasBoss = boss != null;
            _bossBarRoot.SetActive(hasBoss);
            if (hasBoss && _bannerRoot != null && _bannerRoot.activeSelf && _bannerRt != null)
                _bannerRt.anchorMin = _bannerRt.anchorMax = new Vector2(0.5f, 0.748f);
            if (hasBoss)
            {
                _bossNameTxt.text = MusouLoc.T(boss.DisplayName);
                if (boss.IsWildPet)
                {
                    _bossPhaseTxt.text = MusouLoc.T(boss.IsCapturable
                        ? "【★ 虚弱可收服！立即按 [C] 祭出御灵金葫芦！ ★】"
                        : "【灵兽秘境 · 削弱至 35% 血量以下按 [C] 收服】");
                }
                else
                {
                    int armP = Mathf.RoundToInt(boss.BaseArmorMitigationPct * 100f);
                    string woundStr = boss.HasGrievousWounds ? " · 妖气重伤(-45%吸血)" : "";
                    _bossPhaseTxt.text = MusouLoc.T(boss.IsBroken ? $"【★ 破防眩晕 {boss.BreakTimer:F1}s · 破甲75% 全伤×1.55！ ★】"
                                       : (boss.Enraged ? $"【妖气暴走 · 护甲 {armP}%{woundStr}】"
                                       : (_gm.CurrentStage.isBossRush ? $"【{_gm.CurrentStage.code}妖王 · 护甲 {armP}%{woundStr}】"
                                       : (_gm.CurrentStage.isTowerFloor ? $"【镇塔妖王 · 护甲 {armP}%{woundStr}】"
                                       : (_gm.IsHellMode ? $"【炼狱 Boss · 护甲 {armP}%{woundStr}】" : $"【守关 Boss · 护甲 {armP}%】")))));
                }
                _bossHpFill.fillAmount = Mathf.Clamp01(boss.Hp / Mathf.Max(1f, boss.MaxHp));
                if (_bossStaggerFill != null)
                {
                    float sr = boss.IsBroken ? Mathf.Clamp01(boss.BreakTimer / 4.2f) : Mathf.Clamp01(boss.Stagger / Mathf.Max(1f, boss.MaxStagger));
                    _bossStaggerFill.fillAmount = sr;
                    _bossStaggerFill.color = boss.IsBroken ? ColCrimson : Color.white;
                }
                if (_bossStaggerTxt != null)
                {
                    _bossStaggerTxt.text = MusouLoc.T(boss.IsWildPet
                        ? (boss.IsCapturable ? "★ 野生灵兽已陷入虚弱！按 [C] 祭出御灵金葫芦收服！ ★" : $"野生灵兽剩余血量 {Mathf.CeilToInt((boss.Hp / Mathf.Max(1f, boss.MaxHp)) * 100f)}%（≤35% 可收服）")
                        : (boss.IsBroken ? $"★ 护盾碎裂！眩晕倒计时 {boss.BreakTimer:F1}s ★" : $"护盾韧性 {Mathf.RoundToInt((boss.Stagger / Mathf.Max(1f, boss.MaxStagger)) * 100f)}%（见切/技能可破防）"));
                }
            }

            // Update Spirit Pet Capture Realm [C] Golden Gourd Prompt Button!
            if (_capturePromptRoot != null)
            {
                var wild = _gm.GetActiveWildPet();
                bool showCap = _gm.CurrentStage != null && _gm.CurrentStage.isPetRealm && wild != null && !_gm.IsCaptureInProgress;
                _capturePromptRoot.SetActive(showCap);
                if (showCap)
                {
                    bool ready = wild.IsCapturable;
                    _capturePromptBg.sprite = ready ? _spBtnActive : _spBtnNormal;
                    if (_capturePromptSunburst != null) _capturePromptSunburst.SetActive(ready);
                    _capturePromptTxt.color = ready ? ColGold : ColIvory;
                    _capturePromptTxt.text = MusouLoc.T(ready
                        ? $"★ [C] 祭出御灵金葫芦收服！（剩余 ×{s.captureGourds}） ★"
                        : $"御灵金葫芦 ×{s.captureGourds}  ·  将灵兽打至 35% 血以下按 [C] 收服");
                    float scP = ready ? (1f + Mathf.Sin(Time.unscaledTime * 7.5f) * 0.045f) : 0.92f;
                    _capturePromptRoot.transform.localScale = new Vector3(scP, scP, 1f);
                }
            }

            for (int i = 0; i < 3; i++)
            {
                float cd = h.SkillCooldowns[i];
                float maxCd = MusouSaveSystem.GetEquippedSkill(s, i).cooldown;
                _dockCdOverlays[i].fillAmount = Mathf.Clamp01(cd / Mathf.Max(0.1f, maxCd));
                _dockCdTexts[i].text = cd > 0.05f ? $"{cd:F1}" : "";
            }
            _dockCdOverlays[3].fillAmount = Mathf.Clamp01(h.TalismanCooldown / Mathf.Max(0.1f, h.TalismanMaxCooldown));
            _dockCdTexts[3].text = h.TalismanCooldown > 0.05f ? $"{h.TalismanCooldown:F0}" : "";

            float mRatio = Mathf.Clamp01(h.Musou / Mathf.Max(1f, h.MaxMusou));
            _musouFill.fillAmount = mRatio;
            bool musouReady = mRatio >= 0.99f || h.IsMusouActive;
            _dockCdOverlays[4].fillAmount = musouReady ? 0f : (1f - mRatio) * 0.65f;
            _dockCdTexts[4].text = h.IsMusouActive ? $"{h.MusouActiveTimer:F0}s" : (musouReady ? MusouLoc.T("满怒!") : $"{Mathf.FloorToInt(mRatio * 100f)}%");
            if (_dockMusouBg != null) _dockMusouBg.color = musouReady ? new Color(1.22f, 1.06f, 0.85f, 1f) : Color.white;
            if (_dockMusouGlow != null) _dockMusouGlow.SetActive(musouReady);

            // Slot 5: [L] Hold-to-Parry Stance (1.0s live stance gauge / 3.0s cooldown curtain!)
            bool holdingParry = h.IsHoldingParry;
            if (holdingParry)
            {
                _dockCdOverlays[5].fillAmount = 0f;
                _dockCdTexts[5].text = $"{h.ParryHoldRemaining:F1}s";
                _dockCdTexts[5].color = ColCyan;
            }
            else if (h.ParryCooldown > 0.05f)
            {
                _dockCdOverlays[5].fillAmount = Mathf.Clamp01(h.ParryCooldown / MusouPlayerController.ParryCooldownDur);
                _dockCdTexts[5].text = $"{h.ParryCooldown:F1}";
                _dockCdTexts[5].color = ColGold;
            }
            else
            {
                _dockCdOverlays[5].fillAmount = 0f;
                _dockCdTexts[5].text = "";
            }
            if (_dockParryBg != null) _dockParryBg.color = holdingParry ? new Color(0.72f, 1.25f, 1.35f, 1f) : Color.white;
            if (_dockParryGlow != null) _dockParryGlow.SetActive(holdingParry);

            // Slot 6: [E] Healing Gourd Flask
            _dockCdOverlays[6].fillAmount = h.Flasks > 0 ? 0f : 1f;
            _dockCdTexts[6].text = $"×{h.Flasks}";
        }

        // =========================================================================
        // UI FACTORY HELPERS
        // =========================================================================
        private static string FormatItemShortStats(EquipItem it)
        {
            var parts = new List<string>();
            if (it.EffectiveAtk > 0) parts.Add($"攻+{it.EffectiveAtk}");
            if (it.EffectiveHp > 0) parts.Add($"血+{it.EffectiveHp}");
            if (it.EffectiveMp > 0) parts.Add($"蓝+{it.EffectiveMp}");
            if (it.EffectiveCrit > 0.005f) parts.Add($"暴+{Mathf.RoundToInt(it.EffectiveCrit * 100f)}%");
            return string.Join("  ", parts);
        }

        private static string FormatItemLongStats(EquipItem it)
        {
            var lines = new List<string>();
            if (it.EffectiveAtk > 0) lines.Add($"· 攻击力：+{it.EffectiveAtk}");
            if (it.EffectiveHp > 0) lines.Add($"· 生命上限：+{it.EffectiveHp}");
            if (it.EffectiveMp > 0) lines.Add($"· 灵力上限：+{it.EffectiveMp}");
            if (it.EffectiveCrit > 0.005f) lines.Add($"· 暴击率：+{Mathf.RoundToInt(it.EffectiveCrit * 100f)}%");
            if (it.mpRegen > 0.1f) lines.Add($"· 灵力回复：+{it.mpRegen:F1}/秒");
            return string.Join("\n", lines);
        }

        private static void AddCrispOutline(GameObject go, float dist)
        {
            var ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.90f);
            ol.effectDistance = new Vector2(dist, -dist);
        }

        private void DrawLine(Transform parent, Vector2 a, Vector2 b, Color col)
        {
            var go = new GameObject("PathLine", typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = Vector2.one * 0.5f;
            Vector2 d = b - a; rt.anchoredPosition = (a + b) * 0.5f; rt.sizeDelta = new Vector2(d.magnitude, 6f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            go.AddComponent<Image>().color = col;
        }

        private GameObject MakeFullScreen(Transform p, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return go;
        }

        private GameObject MakeSolid(Transform p, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sz, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.anchoredPosition = pos; rt.sizeDelta = sz;
            go.AddComponent<Image>().color = col;
            return go;
        }

        private GameObject MakePlaque(Transform p, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sz, float ppu = 2.2f, Color? tint = null)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.anchoredPosition = pos; rt.sizeDelta = sz;
            var img = go.AddComponent<Image>(); img.sprite = _spCardPlaque != null ? _spCardPlaque : _spPanel9;
            img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = ppu;
            if (tint.HasValue) img.color = tint.Value;
            return go;
        }

        private GameObject Make9Slice(Transform p, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sz, float ppu = 1.55f)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.anchoredPosition = pos; rt.sizeDelta = sz;
            var img = go.AddComponent<Image>(); img.sprite = _spPanel9; img.type = Image.Type.Sliced;
            // Scale 512px warm lacquer corner border (116px) crisply so filigree corners stay sleek & refined!
            img.pixelsPerUnitMultiplier = ppu * 1.42f;
            return go;
        }

        private Image MakeFillBar(Transform p, string name, Vector2 aMin, Vector2 aMax, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>(); img.sprite = MusouGameManager.WhitePixel; img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillOrigin = 0; img.fillAmount = 1f; img.color = col;
            return img;
        }

        private Image MakeButton(Transform p, string label, bool crimson, Action onClick, int fontSize, float h, float ppu = 2.5f)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform)); go.transform.SetParent(p, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, h);
            var img = go.AddComponent<Image>(); img.sprite = crimson ? _spBtnActive : _spBtnNormal; img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Mathf.Max(ppu, 154f / Mathf.Max(34f, h));
            go.AddComponent<LayoutElement>().preferredHeight = h;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
            var cb = btn.colors; cb.highlightedColor = new Color(1.16f, 1.08f, 1.04f, 1f); cb.pressedColor = new Color(0.86f, 0.80f, 0.84f, 1f); btn.colors = cb;
            btn.onClick.AddListener(() => { _gm.Sfx.Play("soul", 0.35f); onClick?.Invoke(); });
            var t = MakeText(go.transform, "L", label, fontSize, TextAnchor.MiddleCenter, ColIvory, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            t.rectTransform.offsetMin = new Vector2(14f, 4f); t.rectTransform.offsetMax = new Vector2(-14f, -4f);
            return img;
        }

        private Text MakeText(Transform p, string name, string content, int size, TextAnchor align, Color col, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 dim)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.anchoredPosition = pos; rt.sizeDelta = dim;
            var t = go.AddComponent<Text>(); t.font = _font; t.text = MusouLoc.T(content); t.fontSize = size; t.alignment = align; t.color = col;
            if (!MusouLoc.IsZh && !string.IsNullOrEmpty(t.text) && !t.text.Contains("\n"))
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = Mathf.Max(9, size - 5);
                t.resizeTextMaxSize = size;
            }
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.86f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }
}
