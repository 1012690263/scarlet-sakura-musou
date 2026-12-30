using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Yukine.SpineRuntime;

namespace Yukine.Game
{
    public enum MusouFlow { Title, MainTown, InStage }

    public class LiveProj
    {
        public GameObject Go;
        public float X, Y, Vx, Vy, Dmg, Life, Radius;
        public float Gravity, SpinSpeed, Elapsed, ExplodeRadius;
        public bool FromHero, Homing, Lifesteal, Boomerang, ExplodeOnGround, Reflectable;
        public MusouEnemyController Owner;
    }

    public class LiveDelayedBlast
    {
        public float X, Radius, Timer, Dmg;
        public Color Hdr;
        public bool FromHero;
        public bool Lifesteal;
    }

    public class LiveLootBeam
    {
        public GameObject Go;
        public EquipItem Item;
        public float X, Y, Vx, Vy, Life;
        public bool Collected;
    }

    public class LiveBreakable
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public float X, Y, Hp;
        public bool Broken;
        public bool IsChest;
    }

    /// <summary>
    /// Master 《造梦西游》-Style Stage-Progression Action RPG Controller:
    /// - Hub World-Map Camp (Select Stage 1-6, Normal/Hell, Equip Loot, Forge +1..+10, Upgrade Skills)
    /// - Horizontal 3-Zone Stage Progression (Wave 1 -> GO! -> Wave 2 Elite -> GO! -> Stage Boss!)
    /// - Dramatic Rarity Loot Light Pillars bursting out on Boss Kill + Auto-Pickup + Victory Summary!
    /// </summary>
    public class MusouGameManager : MonoBehaviour
    {
        public static Sprite WhitePixel { get; private set; }

        public ProceduralSfx Sfx { get; private set; }
        public MusouVisualFactory Visuals { get; private set; }
        public MusouPlayerController Hero { get; private set; }
        public MusouHUDManager HUD { get; private set; }
        public MusouSaveData Save { get; private set; }

        public MusouFlow Flow { get; private set; } = MusouFlow.Title;
        public StageDef CurrentStage { get; private set; }
        public bool IsHellMode { get; set; }
        public int CurrentZoneIndex { get; private set; }
        public bool ZoneLocked { get; private set; }
        public float ActiveMinX { get; private set; } = -2f;
        public float ActiveMaxX { get; private set; } = 46f;

        // Per-Run Telemetry
        public float RunTimer { get; private set; }
        public int RunKills, RunExp, RunSouls, RunStones, RunJade, RunDust, RunScrolls;
        public int ComboCount;
        private float _comboDecay;
        public readonly List<EquipItem> RunLootedItems = new List<EquipItem>();

        private readonly List<MusouEnemyController> _enemies = new List<MusouEnemyController>();
        private readonly List<LiveProj> _projs = new List<LiveProj>();
        private readonly List<LiveDelayedBlast> _delayedBlasts = new List<LiveDelayedBlast>();
        private readonly List<LiveLootBeam> _loots = new List<LiveLootBeam>();
        private readonly List<LiveBreakable> _breakables = new List<LiveBreakable>();

        // Live Articulated Spine 3.8.75 Floating Spirit Pet Companion (follows Yukine in BOTH Main Town & Combat!)
        private GameObject _petGo;
        private Spine38SkeletonRenderer _petRig;
        private string _petRigSpineId = "";
        private string _petCurAnim = "";
        private float _petCastAnimTimer;
        private GameObject _petAwakenHalo;
        private float _petX, _petY, _petSkillCd;
        private int _heroHitCounter;
        private bool _captureInProgress;
        public bool IsCaptureInProgress => _captureInProgress;

        // Main Town Live Training Dummy DPS Telemetry + Stage Environmental Hazard Clock!
        public bool DummyDpsActive => _dummyIdleTimer > 0f;
        public float DummyTotalDmg { get; private set; }
        public float DummyDps { get; private set; }
        public float DummyMaxCrit { get; private set; }
        public int DummyHits { get; private set; }
        private float _dummyIdleTimer, _dummyStartTime, _dummyShakeTimer;
        private float _stageHazardTimer;
        private bool _isShowcaseCaptureRun;

        private Camera _cam;
        private float _camX, _camY = 2.75f, _camShake, _hitStop, _slowMo;
        private bool _stageCleared;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            if (!string.IsNullOrEmpty(GetCliArg("--capture-preview")) || !string.IsNullOrEmpty(GetCliArg("--capture-gifs")))
                MusouSaveSystem.SuppressDiskSave = true;
            BuildWhitePixel();
            Save = MusouSaveSystem.LoadOrCreate();

            _cam = Camera.main;
            if (_cam == null)
            {
                var cgo = new GameObject("Main Camera"); cgo.tag = "MainCamera";
                _cam = cgo.AddComponent<Camera>(); cgo.AddComponent<AudioListener>();
            }
            _cam.orthographic = true; _cam.orthographicSize = 6.2f;
            _cam.backgroundColor = new Color(0.05f, 0.05f, 0.10f, 1f);
            var uac = _cam.GetComponent<UniversalAdditionalCameraData>() ?? _cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;

            Sfx = gameObject.AddComponent<ProceduralSfx>(); Sfx.Initialize();
            ApplyAudioSettingsFromSave();
            Visuals = gameObject.AddComponent<MusouVisualFactory>(); Visuals.Initialize();

            var hgo = new GameObject("Yukine_Hero");
            Hero = hgo.AddComponent<MusouPlayerController>();
            Hero.Initialize(this);

            HUD = gameObject.AddComponent<MusouHUDManager>();
            HUD.Initialize(this);
        }

        public void ApplyAudioSettingsFromSave()
        {
            if (Sfx == null || Save == null) return;
            Sfx.Enabled = Save.audioEnabled;
            Sfx.BgmVolume = Mathf.Clamp01(Save.bgmVolume);
            Sfx.SfxVolume = Mathf.Clamp01(Save.sfxVolume);
        }

        private void Start()
        {
            string gifDir = GetCliArg("--capture-gifs");
            if (!string.IsNullOrEmpty(gifDir))
            {
                _isShowcaseCaptureRun = true;
                StartCoroutine(CaptureGameplayGifFrames(gifDir));
                return;
            }
            string prevDir = GetCliArg("--capture-preview");
            if (!string.IsNullOrEmpty(prevDir))
            {
                _isShowcaseCaptureRun = true;
                StartCoroutine(CaptureMusouShowcase(prevDir));
                return;
            }
            EnterTitleScreen();
        }

        private static string GetCliArg(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        private static void BuildWhitePixel()
        {
            if (WhitePixel != null) return;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); tex.Apply();
            WhitePixel = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }

        // =========================================================================
        // TITLE <-> LIVE OPEN MAIN TOWN <-> STAGE / TOWER FLOW
        // =========================================================================
        public void ResetFreshSave()
        {
            Save = MusouSaveSystem.CreateFreshSave();
            Hero.RefreshMaxStatsKeepRatio(true);
            SyncActivePetVisual(snapToHero: true);
        }

        public void LoadSaveSlotAndEnterTown(int slotIndex)
        {
            Save = MusouSaveSystem.LoadSlot(slotIndex);
            ApplyAudioSettingsFromSave();
            Hero.RefreshMaxStatsKeepRatio(true);
            EnterMainTown();
            HUD.ShowToast($"已载入【{Save.slotName}】· Lv.{Save.level}！");
        }

        public void CreateNewSaveInSlotAndEnterTown(int slotIndex)
        {
            Save = MusouSaveSystem.CreateFreshSaveInSlot(slotIndex);
            ApplyAudioSettingsFromSave();
            Hero.RefreshMaxStatsKeepRatio(true);
            EnterMainTown();
            HUD.ShowToast($"已在【{Save.slotName}】开启全新冒险！原其他档位安全保留！");
        }

        public void RefreshActiveSaveFromDiskIfDeleted(int deletedSlot)
        {
            if (MusouSaveSystem.ActiveSlotIndex == deletedSlot)
            {
                for (int i = 1; i <= MusouSaveSystem.MaxSaveSlots; i++)
                {
                    if (MusouSaveSystem.SlotExists(i))
                    {
                        Save = MusouSaveSystem.LoadSlot(i);
                        Hero.RefreshMaxStatsKeepRatio(true);
                        return;
                    }
                }
                Save = null;
            }
        }

        public void EnterTitleScreen()
        {
            Flow = MusouFlow.Title;
            ClearCombatEntities();
            CurrentStage = null;
            Sfx.SetCombatMusicIntensity(0f);
            Visuals.BuildHubCampWorld();
            ActiveMinX = 0f; ActiveMaxX = 18f;
            Hero.ResetForStage(5.0f, isHub: true);
            Hero.Facing = 1f;
            _camX = 7.4f; _camY = 2.85f;
            _cam.transform.position = new Vector3(_camX, _camY, -10f);
            HUD.ShowTitleScreen();
        }

        public void EnterMainTown()
        {
            Flow = MusouFlow.MainTown;
            ClearCombatEntities();
            CurrentStage = null;
            ResetDummyDps();
            Sfx.SetCombatMusicIntensity(0f, "town");
            Visuals.BuildHubCampWorld();
            ActiveMinX = 0.0f; ActiveMaxX = 54.0f;
            Hero.ResetForStage(21.8f, isHub: true);
            Hero.Facing = 1f;
            SyncActivePetVisual(snapToHero: true);
            _camX = 24.5f; _camY = 2.75f;
            _cam.transform.position = new Vector3(_camX, _camY, -10f);
            HUD.ShowMainTownLobby();

            // Play Opening Story Prologue once on fresh save!
            if (Save != null && !Save.seenPrologue && !_isShowcaseCaptureRun)
            {
                Save.seenPrologue = true;
                MusouSaveSystem.Save(Save);
                HUD.ShowBossDialogue(MusouDatabase.GetPrologueDialogue(), "Art/MusouUI/npc_shrine_priest");
            }
        }

        public void StartBossRush(int tier = 0)
        {
            BeginStageRun(MusouDatabase.CreateBossRushStage(tier), hellMode: tier >= 1);
        }

        public void EnterHubCamp() => EnterMainTown();

        public void StartStage(int stageIndex, bool hellMode)
        {
            stageIndex = Mathf.Clamp(stageIndex, 0, MusouDatabase.Stages.Length - 1);
            BeginStageRun(MusouDatabase.Stages[stageIndex], hellMode);
        }

        public void StartTowerFloor(int floor)
        {
            var def = MusouDatabase.CreateTowerFloorStage(floor);
            BeginStageRun(def, hellMode: false);
        }

        public void StartPetRealm(string petId)
        {
            var def = MusouDatabase.CreatePetRealmStage(petId);
            BeginStageRun(def, hellMode: false);
        }

        private void BeginStageRun(StageDef def, bool hellMode)
        {
            CurrentStage = def;
            IsHellMode = hellMode;
            Flow = MusouFlow.InStage;
            ClearCombatEntities();

            CurrentZoneIndex = 0;
            ZoneLocked = false;
            _stageCleared = false;
            _captureInProgress = false;
            ActiveMinX = 0f; ActiveMaxX = CurrentStage.stageLength;
            RunTimer = 0f; RunKills = 0; RunExp = 0; RunSouls = 0; RunStones = 0; RunJade = 0; RunDust = 0; RunScrolls = 0;
            ComboCount = 0; RunLootedItems.Clear();

            Visuals.BuildStageWorld(CurrentStage);
            SpawnStageBreakables(CurrentStage);
            Hero.ResetForStage(2.2f, isHub: false);
            SyncActivePetVisual(snapToHero: true);
            _camX = 7.5f; _camY = 2.75f;
            _cam.transform.position = new Vector3(_camX, _camY, -10f);

            HUD.ShowStageCombatHUD();
            if (CurrentStage.isPetRealm)
            {
                var pdef = MusouDatabase.GetPet(CurrentStage.petRealmPetId);
                HUD.ShowCenterBanner($"灵兽秘境 · {pdef.realmTitle}", $"击败守林妖群后将【{pdef.name}】打至 35% 血以下，按 [C] 祭出御灵金葫芦收服！");
            }
            else if (CurrentStage.isBossRush)
            {
                string tLbl = CurrentStage.bossRushTier == 2 ? "鸿蒙绝境" : (CurrentStage.bossRushTier == 1 ? "炼狱" : "修罗");
                HUD.ShowCenterBanner($"★  百鬼修罗场 · {tLbl}九大妖王  ★", "高甲妖王连战开启【妖气重伤】！考验破甲穿透、走位与 [L] 见切，必掉高阶神装与全套圣材！");
            }
            else
            {
                string diffTag = CurrentStage.isTowerFloor ? "【无尽妖塔 · 高难试炼】" : (hellMode ? "【炼狱难度 · 双倍高阶爆率】" : "【普通难度】");
                HUD.ShowCenterBanner($"{CurrentStage.code} · {CurrentStage.title}", $"{diffTag}  向右推进击破守关 Boss！");
            }
            _stageHazardTimer = 5.0f;
            Sfx.SetCombatMusicIntensity(1f, CurrentStage.theme);
        }

        private void ClearCombatEntities()
        {
            foreach (var fx in FindObjectsOfType<TimedFxObject>()) if (fx != null) Destroy(fx.gameObject);
            foreach (var e in _enemies) if (e != null) Destroy(e.gameObject);
            foreach (var p in _projs) if (p.Go != null) Destroy(p.Go);
            foreach (var l in _loots) if (l.Go != null) Destroy(l.Go);
            foreach (var b in _breakables) if (b.Go != null) Destroy(b.Go);
            _enemies.Clear(); _projs.Clear(); _delayedBlasts.Clear(); _loots.Clear(); _breakables.Clear();
        }

        public void SyncActivePetVisual(bool snapToHero = false)
        {
            bool hasActivePet = Save != null && !string.IsNullOrEmpty(Save.activePetId) && MusouSaveSystem.IsPetUnlocked(Save, Save.activePetId);
            if (!hasActivePet || Flow == MusouFlow.Title)
            {
                if (_petGo != null) _petGo.SetActive(false);
                return;
            }

            var pet = MusouDatabase.GetPet(Save.activePetId);
            int lv = MusouSaveSystem.GetPetLevel(Save, pet.id);
            bool evolved = lv >= 5;
            string wantSpineId = MusouDatabase.GetPetSpineId(pet, lv);

            if (_petGo == null || _petRig == null || _petRigSpineId != wantSpineId)
            {
                if (_petGo != null) Destroy(_petGo);
                _petGo = new GameObject($"LiveSpinePet_{wantSpineId}");
                _petRig = _petGo.AddComponent<Spine38SkeletonRenderer>();
                _petRig.InitializeFromResources($"Spine/Pets/{wantSpineId}_json", $"Spine/Pets/{wantSpineId}_atlas", $"Spine/Pets/{wantSpineId}",
                    sortingOrder: 25, initialSkins: new[] { "default" });
                _petRig.UniformScale = evolved ? 0.56f : 0.44f;
                _petRig.FacingSign = Hero != null && Hero.Facing < 0f ? -1f : 1f;
                _petRig.SetAnimation("idle", true, 0f, 0f);
                _petRig.StepAnimation(0.001f);
                _petRigSpineId = wantSpineId;
                _petCurAnim = "idle";

                _petAwakenHalo = new GameObject("PetEvolvedAura");
                _petAwakenHalo.transform.SetParent(_petGo.transform, false);
                _petAwakenHalo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                var hsr = _petAwakenHalo.AddComponent<SpriteRenderer>();
                hsr.sprite = Visuals.LoadSprite("Art/MusouUI/ui_sunburst_glow");
                hsr.sharedMaterial = Visuals.AdditiveHdrMaterial;
                hsr.sortingOrder = 23;
                _petAwakenHalo.transform.localScale = Vector3.one * 0.42f;
                var sp = _petAwakenHalo.AddComponent<UiSpinAndPulse>(); sp.SpinSpeed = 28f; sp.PulseAmp = 0.08f; sp.PulseFreq = 3.0f;
            }

            _petRig.UniformScale = evolved ? 0.56f : 0.44f;
            if (_petAwakenHalo != null)
            {
                _petAwakenHalo.SetActive(evolved);
                var hsr = _petAwakenHalo.GetComponent<SpriteRenderer>();
                if (hsr != null) hsr.color = new Color(pet.elemCol.r * 1.15f, pet.elemCol.g * 1.15f, pet.elemCol.b * 1.15f, 0.56f);
            }
            _petGo.SetActive(true);
            if (snapToHero && Hero != null)
            {
                _petX = Hero.X - Hero.Facing * 1.75f;
                _petY = Hero.Y + 1.45f;
                _petGo.transform.position = new Vector3(_petX, _petY, 0f);
                _petSkillCd = 1.4f;
            }
        }

        private void StepSpiritPet(float dt, bool inCombat)
        {
            if (_petGo == null || !_petGo.activeSelf || _petRig == null || Hero == null) return;
            if (string.IsNullOrEmpty(Save.activePetId) || !MusouSaveSystem.IsPetUnlocked(Save, Save.activePetId))
            {
                _petGo.SetActive(false);
                return;
            }

            float targetX = Hero.X - Hero.Facing * 1.85f;
            float targetY = Hero.Y + 1.55f + Mathf.Sin(Time.time * 3.2f) * 0.20f;
            _petX = Mathf.Lerp(_petX, targetX, Mathf.Clamp01(dt * 5.0f));
            _petY = Mathf.Lerp(_petY, targetY, Mathf.Clamp01(dt * 5.0f));
            _petGo.transform.position = new Vector3(_petX, _petY, 0f);
            _petRig.FacingSign = Hero.Facing >= 0f ? 1f : -1f;

            if (_petCastAnimTimer > 0f)
            {
                _petCastAnimTimer = Mathf.Max(0f, _petCastAnimTimer - dt);
            }
            else
            {
                bool movingFast = Mathf.Abs(targetX - _petX) > 0.45f || Mathf.Abs(Hero.Vx) > 1.0f;
                string wantAnim = movingFast ? "fly" : "idle";
                if (_petCurAnim != wantAnim && _petRig.HasAnimation(wantAnim))
                {
                    _petCurAnim = wantAnim;
                    _petRig.SetAnimation(wantAnim, true, 0.10f);
                }
            }
            _petRig.StepAnimation(dt);

            if (!inCombat || _captureInProgress || Hero.Action == HeroAction.Death) return;
            _petSkillCd -= dt;
            if (_petSkillCd > 0f) return;

            var pet = MusouDatabase.GetPet(Save.activePetId);
            int lv = MusouSaveSystem.GetPetLevel(Save, pet.id);
            bool awakened = lv >= 5;
            string dispName = MusouDatabase.GetPetDisplayName(pet, lv);
            var tgt = FindNearestAliveEnemy(_petX, _petY);
            // Don't let companion pet accidentally finish off a weakened Wild Spirit Pet ready to be captured!
            if (tgt != null && tgt.IsCapturable) return;

            if (pet.id == "pet_sakura")
            {
                _petSkillCd = awakened ? 5.2f : 6.2f;
                TriggerPetCastAnim();
                float healHp = Hero.MaxHp * (0.06f + lv * 0.006f);
                Hero.Hp = Mathf.Min(Hero.MaxHp, Hero.Hp + healHp);
                Hero.Mp = Mathf.Min(Hero.MaxMp, Hero.Mp + 12f);
                Sfx.Play("pet_cast", 0.50f);
                Visuals.SpawnSparkBurst(new Vector3(Hero.X, Hero.Y + 1.8f, 0f), new Color(0.45f, 1.0f, 0.72f) * 2.0f, 12, 5.2f, 0.36f);
                HUD.SpawnFloatText(new Vector3(_petX, _petY + 1.8f, 0f), $"{dispName} · 仙露 +{Mathf.RoundToInt(healHp)}", new Color(0.45f, 0.98f, 0.72f), 19);
                if (tgt != null)
                {
                    Vector2 d = new Vector2(tgt.X - _petX, (tgt.Y + 1.6f) - (_petY + 1.0f)).normalized;
                    SpawnHeroBladeProjectile(_petX, _petY + 1.0f, d.x * 13.5f, d.y * 13.5f, 0.60f + lv * 0.10f, "Art/VFX/vfx_wave_sakura", new Color(1.4f, 2.4f, 1.8f, 1f), 0.46f, homing: true);
                }
            }
            else if (tgt != null && Mathf.Abs(tgt.X - Hero.X) < 12.5f)
            {
                Sfx.Play("pet_cast", 0.55f);
                TriggerPetCastAnim();
                if (pet.id == "pet_thunder")
                {
                    _petSkillCd = awakened ? 2.5f : 3.1f;
                    Sfx.Play("thunder", 0.50f);
                    float mult = (0.95f + lv * 0.15f) * (awakened ? 1.25f : 1f);
                    Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(tgt.X, 4.1f, 0f), 0.72f, 0.98f, 0.36f, new Color(0.55f, 2.3f, 3.0f, 1f), 0f, null, 1.6f, 5.5f);
                    float dmg = RollHeroDamage(mult, out bool crit, isSkill: true);
                    tgt.TakeDamage(dmg, crit, Hero.Facing * 2.5f, 0f, staggerDmg: awakened ? 24f : 16f);
                    HUD.SpawnFloatText(new Vector3(_petX, _petY + 1.8f, 0f), awakened ? "雷神天罚!!" : "雷羽青雷!", new Color(0.45f, 0.94f, 1f), 18);
                }
                else // pet_fox
                {
                    _petSkillCd = awakened ? 2.1f : 2.6f;
                    int shots = awakened ? 2 : 1;
                    float mult = (0.75f + lv * 0.12f) * (awakened ? 1.20f : 1f);
                    for (int k = 0; k < shots; k++)
                    {
                        Vector2 d = new Vector2(tgt.X - _petX, (tgt.Y + 1.6f + k * 0.6f) - (_petY + 1.0f)).normalized;
                        SpawnHeroBladeProjectile(_petX, _petY + 1.0f + k * 0.3f, d.x * 13.5f, d.y * 13.5f, mult, "Art/VFX/vfx_wave_crimson", new Color(2.8f, 0.78f, 0.30f, 1f), 0.48f, homing: true);
                    }
                    HUD.SpawnFloatText(new Vector3(_petX, _petY + 1.8f, 0f), awakened ? "九尾双狐火!!" : "炎尾狐火!", new Color(1f, 0.64f, 0.28f), 18);
                }
            }
        }

        private void TriggerPetCastAnim()
        {
            if (_petRig == null || !_petRig.HasAnimation("cast")) return;
            _petCastAnimTimer = 0.50f;
            _petCurAnim = "cast";
            _petRig.SetAnimation("cast", false, 0.05f);
        }

        // =========================================================================
        // SPIRIT PET CAPTURE REALM — [C] GOLDEN CAPTURE GOURD VORTEX SEQUENCE!
        // =========================================================================
        public MusouEnemyController GetActiveWildPet()
        {
            foreach (var e in _enemies) if (e != null && e.IsWildPet && e.State != MEnemyState.Dead) return e;
            return null;
        }

        public bool TryThrowCaptureGourd()
        {
            if (Flow != MusouFlow.InStage || CurrentStage == null || !CurrentStage.isPetRealm || _stageCleared || _captureInProgress) return false;
            var wild = GetActiveWildPet();
            if (wild == null) { HUD.ShowToast("野生灵兽尚未现身，先清空前方守林妖群！"); return false; }
            if (!wild.IsCapturable)
            {
                int pct = Mathf.CeilToInt((wild.Hp / Mathf.Max(1f, wild.MaxHp)) * 100f);
                HUD.ShowToast($"野生灵兽灵力尚足（当前 {pct}% 血）！请先削弱至 35% 血以下再按 [C] 收服！");
                return false;
            }
            if (Save.captureGourds <= 0)
            {
                HUD.ShowToast("御灵金葫芦已用完！请回主城【神秘商店 · 狐铃娘】补充御灵葫芦！");
                return false;
            }
            StartCoroutine(CapturePetCoroutine(wild));
            return true;
        }

        private IEnumerator CapturePetCoroutine(MusouEnemyController wild)
        {
            _captureInProgress = true;
            wild.FreezeForCapture();
            Sfx.Play("ultimate", 0.85f);
            AddCameraShake(0.18f);

            Vector3 heroHand = new Vector3(Hero.X + Hero.Facing * 0.9f, Hero.Y + 2.0f, 0f);
            Vector3 petPos = new Vector3(wild.X, wild.Y + 1.55f, 0f);
            Vector3 gourdHover = Vector3.Lerp(heroHand, petPos, 0.62f) + new Vector3(0f, 2.35f, 0f);

            // Spawn spinning Golden Capture Gourd (御灵金葫芦)!
            var gourdGo = new GameObject("FlyingCaptureGourd");
            gourdGo.transform.position = heroHand;
            var gsr = gourdGo.AddComponent<SpriteRenderer>();
            gsr.sprite = Visuals.LoadSprite("Art/MusouUI/icon_capture_gourd");
            gsr.sortingOrder = 42;
            float baseScale = (gsr.sprite != null && gsr.sprite.bounds.size.y > 0.01f) ? (1.45f / gsr.sprite.bounds.size.y) : 0.6f;
            gourdGo.transform.localScale = Vector3.one * baseScale;
            Visuals.AddPointLight2D(gourdGo.transform, Vector3.zero, new Color(1f, 0.84f, 0.34f), 2.2f, 6.0f, 0.25f);

            HUD.ShowCenterBanner("★  御灵金葫芦 · 收妖结界展开！  ★", $"金色灵气漩涡正在收服【{wild.DisplayName}】……");

            // Phase 1 (0.34s): Arc throw the spinning gourd high above the wild pet!
            float t = 0f;
            while (t < 0.34f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.34f);
                Vector3 pos = Vector3.Lerp(heroHand, gourdHover, p);
                pos.y += Mathf.Sin(p * Mathf.PI) * 1.45f;
                gourdGo.transform.position = pos;
                gourdGo.transform.Rotate(0f, 0f, -680f * Time.deltaTime);
                yield return null;
            }

            // Phase 2 (0.78s): Swirling Golden Vortex Suction pulling the wild spirit pet into the gourd!
            Sfx.Play("kanji", 0.85f);
            Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", gourdHover, 0.25f, 0.85f, 0.88f, new Color(3.0f, 2.2f, 0.55f, 0.95f), 220f, null, 2.4f, 7.2f, order: 40);
            Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", petPos, 0.35f, 1.85f, 0.75f, new Color(3.0f, 2.3f, 0.65f, 0.92f), -190f, null, 2.2f, 6.5f, order: 41);

            Vector3 startPetPos = wild.transform.position;
            t = 0f;
            while (t < 0.78f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.78f);
                float ease = p * p;
                gourdGo.transform.position = gourdHover + new Vector3(Mathf.Sin(t * 28f) * 0.12f, Mathf.Cos(t * 24f) * 0.10f, 0f);
                gourdGo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 22f) * 18f);
                float spiral = (1f - ease) * 0.65f;
                wild.transform.position = Vector3.Lerp(startPetPos, gourdHover + new Vector3(0f, -0.45f, 0f), ease)
                                        + new Vector3(Mathf.Cos(t * 20f) * spiral, Mathf.Sin(t * 20f) * spiral * 0.5f, 0f);
                wild.SetCaptureVisualScale(Mathf.Lerp(1.0f, 0.10f, ease));
                if (UnityEngine.Random.value < 0.45f)
                    Visuals.SpawnSparkBurst(Vector3.Lerp(wild.transform.position, gourdHover, 0.5f), new Color(1f, 0.86f, 0.35f) * 2.5f, 4, 4.5f, 0.25f);
                yield return null;
            }

            // Phase 3: Dramatic Golden Capture Seal Flash + Commit Save!
            Sfx.Play("victory", 0.95f);
            AddCameraShake(0.28f);
            Visuals.PulseImpact(0.85f, 1.35f);
            Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", gourdHover, 0.45f, 2.4f, 0.55f, new Color(3.2f, 2.4f, 0.60f, 1f), 220f, null, 2.8f, 8.0f, order: 44);
            Visuals.SpawnSparkBurst(gourdHover, new Color(1f, 0.85f, 0.35f) * 2.8f, 42, 10.5f, 0.55f);

            string capturedId = wild.WildPetId;
            _enemies.Remove(wild);
            Destroy(wild.gameObject);
            Destroy(gourdGo);

            MusouSaveSystem.TryCaptureWildPet(Save, capturedId, out bool isFirst, out int bonusEss, out int bonusSouls, out string capMsg);
            RunSouls += bonusSouls;
            Hero.RefreshMaxStatsKeepRatio(false);
            SyncActivePetVisual(snapToHero: true);
            HUD.ShowToast(capMsg);
            yield return new WaitForSeconds(0.55f);

            _captureInProgress = false;
            _stageCleared = true;
            Hero.EnterAction(HeroAction.Victory, true);
            GrantHeroExp(CurrentStage.baseExpReward);
            Save.forgeStones += CurrentStage.baseStoneReward; RunStones += CurrentStage.baseStoneReward;
            MusouSaveSystem.Save(Save);
            HUD.ShowPetCaptureResultModal(MusouDatabase.GetPet(capturedId), isFirst, bonusEss, bonusSouls, CurrentStage.baseExpReward, CurrentStage.baseStoneReward, RunTimer);
        }

        private void SpawnStageBreakables(StageDef stage)
        {
            if (stage == null) return;
            float[] xs = stage.isTowerFloor ? new[] { 9.5f, 23.5f } : new[] { 12.5f, 26.5f, 38.5f };
            for (int i = 0; i < xs.Length; i++)
            {
                if (xs[i] >= stage.stageLength - 3f) continue;
                bool isChest = (i % 2 == 0);
                var go = new GameObject($"Breakable_{i}");
                go.transform.position = new Vector3(xs[i], 0.58f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Visuals.LoadSprite(isChest ? "Art/Props/chest_closed" : "Art/Props/stone_toro_lantern");
                sr.sharedMaterial = Visuals.LitSpriteMaterial;
                sr.color = isChest ? new Color(1.12f, 1.04f, 0.92f, 1f) : new Color(1.15f, 0.85f, 0.72f, 1f);
                sr.sortingOrder = 15;
                if (sr.sprite != null && sr.sprite.bounds.size.y > 0.01f)
                {
                    float s = (isChest ? 1.38f : 1.75f) / sr.sprite.bounds.size.y;
                    go.transform.localScale = new Vector3(s, s, 1f);
                }
                Visuals.AddPointLight2D(go.transform, new Vector3(0f, 0.3f, 0f), new Color(1f, 0.78f, 0.30f), 0.75f, 3.2f, 0.14f);
                _breakables.Add(new LiveBreakable { Go = go, Sr = sr, X = xs[i], Y = 0f, Hp = 1f, IsChest = isChest });
            }
        }

        private void CheckSmashBreakables(float cx, float cy, float radius)
        {
            foreach (var b in _breakables)
            {
                if (b.Broken || b.Go == null) continue;
                if (Mathf.Abs(b.X - cx) <= radius + 1.1f && Mathf.Abs(b.Y - cy) < 2.6f)
                {
                    b.Broken = true;
                    Sfx.Play("chest", 0.78f);
                    Visuals.SpawnSparkBurst(new Vector3(b.X, b.Y + 0.9f, 0f), new Color(1f, 0.82f, 0.30f) * 2.4f, 24, 7.5f, 0.45f);
                    if (b.IsChest && b.Sr != null) b.Sr.sprite = Visuals.LoadSprite("Art/Props/chest_open");
                    else if (b.Go != null) b.Go.SetActive(false);

                    float healHp = Hero.MaxHp * 0.16f;
                    float healMp = Hero.MaxMp * 0.22f;
                    Hero.Hp = Mathf.Min(Hero.MaxHp, Hero.Hp + healHp);
                    Hero.Mp = Mathf.Min(Hero.MaxMp, Hero.Mp + healMp);
                    int souls = UnityEngine.Random.Range(16, 36) + (CurrentStage != null ? CurrentStage.stageIndex * 7 : 0);
                    int stones = UnityEngine.Random.Range(1, 3);
                    int dust = b.IsChest ? UnityEngine.Random.Range(1, 3) : 0;
                    Save.souls += souls; RunSouls += souls;
                    Save.forgeStones += stones; RunStones += stones;
                    if (dust > 0) { Save.reforgeDust += dust; RunDust += dust; }
                    string dTxt = dust > 0 ? $" +{dust}玄砂" : "";
                    HUD.SpawnFloatText(new Vector3(b.X, b.Y + 2.0f, 0f), $"★ 秘宝补给！+{Mathf.RoundToInt(healHp)}血 +{souls}魂 +{stones}石{dTxt}", new Color(1f, 0.88f, 0.35f), 21);
                }
            }
        }

        // =========================================================================
        // MAIN LOOP
        // =========================================================================
        private void Update()
        {
            float rawDt = Mathf.Min(0.05f, Time.deltaTime);
            HUD.TickHUD(rawDt);

            if (Flow == MusouFlow.Title)
            {
                if (_petGo != null) _petGo.SetActive(false);
                Hero.StepPlayer(rawDt, inputBlocked: true);
                Visuals.UpdateAtmosphere(_cam.transform.position, rawDt, false);
                return;
            }

            if (Flow == MusouFlow.MainTown)
            {
                bool townBlocked = HUD.IsTownModalOpen || HUD.IsModalBlockingCombat;
                Hero.StepPlayer(rawDt, inputBlocked: townBlocked, townOnly: true);
                StepSpiritPet(rawDt, inCombat: false);
                if (!townBlocked)
                {
                    HandleMainTownNpcInteraction();
                    StepProjectiles(rawDt);
                    StepDelayedBlasts(rawDt);
                    StepTownDummy(rawDt);
                }
                UpdateCamera(rawDt);
                Visuals.UpdateAtmosphere(_cam.transform.position, rawDt, Hero.IsMusouActive);
                return;
            }

            if (_hitStop > 0f) { _hitStop -= rawDt; UpdateCamera(rawDt); return; }
            float dt = rawDt;
            if (_slowMo > 0f) { _slowMo -= rawDt; dt *= 0.30f; }

            bool blocked = HUD.IsModalBlockingCombat || _captureInProgress;
            if (!blocked && !_stageCleared)
            {
                RunTimer += dt;
                if (CurrentStage != null && CurrentStage.isPetRealm && Input.GetKeyDown(MusouSaveSystem.GetKey(Save, "capture")))
                    TryThrowCaptureGourd();
                StepStageHazards(dt);
            }

            Hero.StepPlayer(dt, blocked);
            StepSpiritPet(dt, inCombat: !blocked && !_stageCleared);
            if (!blocked)
            {
                StepStageProgression();
                StepEnemies(dt);
                StepProjectiles(dt);
                StepDelayedBlasts(dt);
                StepLootBeams(dt);
            }

            if (_comboDecay > 0f) { _comboDecay -= dt; if (_comboDecay <= 0f) ComboCount = 0; }
            UpdateCamera(rawDt);
            Visuals.UpdateAtmosphere(_cam.transform.position, rawDt, Hero.IsMusouActive);
        }

        public void ResetDummyDps()
        {
            DummyTotalDmg = 0f; DummyDps = 0f; DummyMaxCrit = 0f; DummyHits = 0;
            _dummyIdleTimer = 0f; _dummyShakeTimer = 0f;
            if (Visuals != null && Visuals.TownDummyTf != null)
                Visuals.TownDummyTf.position = new Vector3(Visuals.TownDummyX, 0f, 0f);
        }

        private void StepTownDummy(float dt)
        {
            if (_dummyIdleTimer > 0f)
            {
                _dummyIdleTimer -= dt;
                float elapsed = Mathf.Max(0.45f, Time.unscaledTime - _dummyStartTime);
                DummyDps = DummyTotalDmg / elapsed;
                if (_dummyIdleTimer <= 0f) ResetDummyDps();
            }
            if (_dummyShakeTimer > 0f && Visuals.TownDummyTf != null)
            {
                _dummyShakeTimer = Mathf.Max(0f, _dummyShakeTimer - dt);
                float off = _dummyShakeTimer > 0f ? Mathf.Sin(Time.unscaledTime * 72f) * (_dummyShakeTimer * 0.85f) : 0f;
                Visuals.TownDummyTf.position = new Vector3(Visuals.TownDummyX + off, 0f, 0f);
            }
        }

        public void RegisterTownDummyHit(float dmg, bool isCrit)
        {
            if (_dummyIdleTimer <= 0f) { DummyTotalDmg = 0f; DummyMaxCrit = 0f; DummyHits = 0; _dummyStartTime = Time.unscaledTime; }
            _dummyIdleTimer = 4.5f;
            _dummyShakeTimer = 0.22f;
            DummyHits++;
            DummyTotalDmg += dmg;
            if (dmg > DummyMaxCrit) DummyMaxCrit = dmg;
            float elapsed = Mathf.Max(0.45f, Time.unscaledTime - _dummyStartTime);
            DummyDps = DummyTotalDmg / elapsed;
            Hero.AddMusou(8f);
            Visuals.SpawnSparkBurst(new Vector3(Visuals.TownDummyX, 1.85f, 0f), isCrit ? new Color(1f, 0.86f, 0.30f) * 2.4f : new Color(1f, 0.68f, 0.86f) * 2.0f, 12, 6.8f, 0.30f);
            HUD.SpawnFloatText(new Vector3(Visuals.TownDummyX + UnityEngine.Random.Range(-0.55f, 0.55f), 2.85f + UnityEngine.Random.Range(-0.25f, 0.45f), 0f),
                isCrit ? $"暴击 {Mathf.RoundToInt(dmg)}!" : $"{Mathf.RoundToInt(dmg)}",
                isCrit ? new Color(1f, 0.86f, 0.30f) : Color.white, isCrit ? 28 : 22);
            Sfx.Play("hit", 0.62f);
        }

        private void StepStageHazards(float dt)
        {
            if (CurrentStage == null || !ZoneLocked || CurrentStage.isPetRealm) return;
            bool hasHazard = CurrentStage.theme == "volcano" || CurrentStage.theme == "thunder" || CurrentStage.theme == "higanbana";
            if (!hasHazard) return;
            _stageHazardTimer -= dt;
            if (_stageHazardTimer > 0f) return;
            _stageHazardTimer = CurrentStage.theme == "higanbana" ? 5.8f : 6.8f;
            float hx = Mathf.Clamp(Hero.X + UnityEngine.Random.Range(-1.8f, 1.8f), ActiveMinX + 1.2f, ActiveMaxX - 1.2f);
            float dmg = Hero.MaxHp * 0.14f;
            Color hdr = CurrentStage.theme == "thunder" ? new Color(0.22f, 1.95f, 2.85f, 1f)
                      : CurrentStage.theme == "volcano" ? new Color(2.85f, 0.82f, 0.18f, 1f)
                      : new Color(2.65f, 0.22f, 0.42f, 1f);
            SpawnDelayedGroundBlast(hx, 2.05f, 1.05f, dmg, hdr);
        }

        private void StepStageProgression()
        {
            if (CurrentStage == null || _stageCleared) return;
            if (!ZoneLocked && CurrentZoneIndex < CurrentStage.zones.Length)
            {
                var z = CurrentStage.zones[CurrentZoneIndex];
                if (Hero.X >= z.triggerX)
                {
                    ZoneLocked = true;
                    ActiveMinX = z.lockMinX;
                    ActiveMaxX = z.lockMaxX;
                    HUD.SetGoArrowVisible(false);
                    bool isBossZone = (CurrentZoneIndex == CurrentStage.zones.Length - 1);
                    if (CurrentStage.isPetRealm && isBossZone)
                        HUD.ShowCenterBanner(z.bannerTitle, "削弱血量至 35% 以下，按 [C] 祭出【御灵金葫芦】即可收服！");
                    else
                        HUD.ShowCenterBanner(z.bannerTitle, isBossZone ? "击破守关 Boss 赢取满屏爆装！" : "清空当前区域妖鬼继续前进！");
                    Sfx.Play("kanji", 0.7f);
                    foreach (var sp in z.enemies) SpawnEnemy(sp);
                    if (isBossZone)
                    {
                        if (CurrentStage.isPetRealm)
                        {
                            var pdef = MusouDatabase.GetPet(CurrentStage.petRealmPetId);
                            int introKey = 300 + pdef.index;
                            if (!Save.seenBossIntros.Contains(introKey))
                            {
                                Save.seenBossIntros.Add(introKey);
                                MusouSaveSystem.Save(Save);
                                HUD.ShowBossDialogue(MusouDatabase.GetPetRealmIntroDialogue(pdef), pdef.iconRes);
                            }
                        }
                        else
                        {
                            var lines = MusouDatabase.GetBossIntroDialogue(CurrentStage.stageIndex, CurrentStage.isTowerFloor, CurrentStage.towerFloor);
                            int introKey = CurrentStage.isTowerFloor ? (100 + CurrentStage.towerFloor) : CurrentStage.stageIndex;
                            if (lines != null && !Save.seenBossIntros.Contains(introKey))
                            {
                                Save.seenBossIntros.Add(introKey);
                                MusouSaveSystem.Save(Save);
                                HUD.ShowBossDialogue(lines, CurrentStage.bossPortraitRes);
                            }
                        }
                    }
                }
            }
            else if (ZoneLocked)
            {
                bool anyAlive = false;
                foreach (var e in _enemies) if (e != null && e.State != MEnemyState.Dead) { anyAlive = true; break; }
                if (!anyAlive)
                {
                    ZoneLocked = false;
                    CurrentZoneIndex++;
                    if (CurrentZoneIndex >= CurrentStage.zones.Length)
                    {
                        StartCoroutine(TriggerStageClearSequence());
                    }
                    else if (CurrentStage.isBossRush)
                    {
                        // Auto-heal between Boss Rush waves and seamlessly summon the next Act Boss!
                        float healHp = Hero.MaxHp * 0.25f;
                        float healMp = Hero.MaxMp * 0.35f;
                        Hero.Hp = Mathf.Min(Hero.MaxHp, Hero.Hp + healHp);
                        Hero.Mp = Mathf.Min(Hero.MaxMp, Hero.Mp + healMp);
                        Sfx.Play("heal", 0.72f);
                        HUD.SpawnFloatText(new Vector3(Hero.X, Hero.Y + 3.0f, 0f), $"修罗回气 +{Mathf.RoundToInt(healHp)}血 +{Mathf.RoundToInt(healMp)}蓝!", new Color(0.42f, 0.98f, 0.68f), 22);
                    }
                    else
                    {
                        ActiveMinX = 0f; ActiveMaxX = CurrentStage.stageLength;
                        Sfx.Play("victory", 0.55f);
                        HUD.SetGoArrowVisible(true);
                        HUD.ShowToast("区域肃清！向右前进 ▶");
                    }
                }
            }
        }

        private IEnumerator TriggerStageClearSequence()
        {
            _stageCleared = true;
            _slowMo = 0.65f;
            Sfx.Play("victory");
            HUD.SetGoArrowVisible(false);
            Hero.EnterAction(HeroAction.Victory, true);

            // Auto-magnet all uncollected loot beams into hero's bag cleanly!
            yield return new WaitForSeconds(1.1f);
            foreach (var l in _loots) if (!l.Collected) CollectLoot(l);

            int bonusSouls = Mathf.RoundToInt(CurrentStage.baseSoulReward * (IsHellMode ? 1.65f : 1f));
            int bonusExp = Mathf.RoundToInt(CurrentStage.baseExpReward * (IsHellMode ? 1.55f : 1f));
            int bonusStones = Mathf.RoundToInt(CurrentStage.baseStoneReward * (IsHellMode ? 1.75f : 1f));
            Save.souls += bonusSouls; RunSouls += bonusSouls;
            Save.forgeStones += bonusStones; RunStones += bonusStones;
            GrantHeroExp(bonusExp);

            string rank = RunTimer <= 65f ? "S" : (RunTimer <= 115f ? "A" : "B");
            if (CurrentStage.isPetRealm)
            {
                // Player defeated the Wild Pet instead of capturing it -> still award clear loot + 1 free Capture Gourd so they can retry!
                Save.captureGourds++;
                MusouSaveSystem.Save(Save);
                HUD.ShowToast("野生灵兽逃脱了！已补发御灵金葫芦 +1，下次打至 35% 以下按 [C] 收服！");
                HUD.ShowStageResultModal(true, rank, CurrentStage, RunTimer, RunExp, RunSouls, RunStones, RunLootedItems);
                yield break;
            }
            if (CurrentStage.isBossRush)
            {
                MusouSaveSystem.RecordBossRushClear(Save, RunTimer, out string brRank);
                rank = brRank;
                int matQty = CurrentStage.bossRushTier == 2 ? 5 : (CurrentStage.bossRushTier == 1 ? 3 : 2);
                int brJade = CurrentStage.bossRushTier == 2 ? 500 : (CurrentStage.bossRushTier == 1 ? 300 : 150);
                int brDust = CurrentStage.bossRushTier == 2 ? 22 : (CurrentStage.bossRushTier == 1 ? 14 : 8);
                int brScrolls = CurrentStage.bossRushTier == 2 ? 6 : (CurrentStage.bossRushTier == 1 ? 4 : 2);
                Save.matEmperor += matQty; Save.matThunder += matQty; Save.matOni += matQty; Save.matTengu += matQty;
                Save.spiritJade += brJade; RunJade += brJade;
                Save.reforgeDust += brDust; RunDust += brDust;
                Save.masteryScrolls += brScrolls; RunScrolls += brScrolls;
                MusouSaveSystem.Save(Save);
                HUD.ShowToast($"★ 通关{CurrentStage.code}！+{brJade} 灵玉 · +{brDust} 玄砂 · +{brScrolls} 残卷 · 全套圣材 ×{matQty}！ ★");
            }
            else if (CurrentStage.isTowerFloor)
            {
                int tJade = MusouSaveSystem.RecordTowerClear(Save, CurrentStage.towerFloor);
                if (tJade > 0) { RunJade += tJade; HUD.ShowToast($"★ 首次破劫第 {CurrentStage.towerFloor} 层！获【绯月灵玉 +{tJade}】！ ★"); }
            }
            else
            {
                int fJade = MusouSaveSystem.RecordStageClear(Save, CurrentStage.stageIndex, rank, IsHellMode);
                if (fJade > 0) { RunJade += fJade; HUD.ShowToast($"★ 首次通关奖赏！获稀有【绯月灵玉 +{fJade}】！ ★"); }
            }

            // Trigger Grand Finale Epilogue once on defeating Act 9 Final Boss!
            if (!CurrentStage.isTowerFloor && !CurrentStage.isBossRush && CurrentStage.stageIndex == 8 && !Save.seenEpilogue && !_isShowcaseCaptureRun)
            {
                Save.seenEpilogue = true;
                MusouSaveSystem.Save(Save);
                HUD.ShowBossDialogue(MusouDatabase.GetEpilogueDialogue(), "Art/Enemies/demon_emperor");
            }
            HUD.ShowStageResultModal(true, rank, CurrentStage, RunTimer, RunExp, RunSouls, RunStones, RunLootedItems);
        }

        public void OnPlayerDefeated()
        {
            Sfx.Play("hurt");
            MusouSaveSystem.Save(Save);
            HUD.ShowStageResultModal(false, "C", CurrentStage, RunTimer, RunExp, RunSouls, RunStones, RunLootedItems);
        }

        private void SpawnEnemy(StageEnemySpec spec)
        {
            var go = new GameObject($"Enemy_{spec.type}");
            var ai = go.AddComponent<MusouEnemyController>();
            ai.Initialize(this, spec, CurrentStage.stageIndex, IsHellMode,
                CurrentStage.isTowerFloor ? CurrentStage.towerFloor : 0,
                CurrentStage.isBossRush ? CurrentStage.bossRushTier : -1,
                CurrentZoneIndex);
            _enemies.Add(ai);
            Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(ai.X, ai.Y + 1.4f, 0f), 0.14f, 0.34f, 0.34f, new Color(1.55f, 0.28f, 0.48f, 0.72f), 140f, null, 0.9f, 3.6f, order: 18);
        }

        private void StepEnemies(float dt)
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                var e = _enemies[i];
                if (e == null) { _enemies.RemoveAt(i); continue; }
                e.StepAI(dt, Hero);
                if (e.ReadyToDespawn) { Destroy(e.gameObject); _enemies.RemoveAt(i); }
            }
        }

        // =========================================================================
        // COMBAT DAMAGE, AFFIX PROCS, SET BONUSES, SKILLS, TALISMANS & LOOT BEAMS!
        // =========================================================================
        private float RollHeroDamage(float skillMult, out bool isCrit, bool isSkill = false, MusouEnemyController target = null)
        {
            var st = MusouSaveSystem.ComputeHeroStats(Save);
            float ultAtkMult = 1f;
            float ultCritBonus = 0f;
            if (Hero.IsMusouActive)
            {
                if (Hero.ActiveUltimateId == "sk_h_shuradomain") { ultAtkMult = 1.65f; ultCritBonus = 0.15f; }
                else if (Hero.ActiveUltimateId == "sk_h_thundergod") { ultAtkMult = 1.45f; ultCritBonus = 0.35f; }
                else { ultAtkMult = 1.50f; ultCritBonus = 0.25f; }
            }
            float atk = st.Atk * ultAtkMult;
            float critRate = st.CritRate + ultCritBonus + (st.HasBreakerAffix && target != null && target.IsBroken ? st.BreakerCritBonus : 0f);
            isCrit = UnityEngine.Random.value < critRate;
            float berserkMult = 1f;
            if (st.HasBerserkAffix && Hero != null && Hero.MaxHp > 1f)
                berserkMult = 1f + Mathf.Clamp01(1f - Hero.Hp / Hero.MaxHp) * st.BerserkDmgMax;
            float dmg = atk * skillMult * (isSkill ? st.SkillDmgMult : 1f) * st.FinalDmgMult * berserkMult
                      * UnityEngine.Random.Range(0.92f, 1.08f) * (isCrit ? st.CritDmgMult : 1f);
            return Mathf.Max(1f, dmg);
        }

        private void TriggerAffixProcsOnHit(MusouEnemyController target, float dmgDealt, bool isCrit, bool isSkill = false)
        {
            if (target == null || target.State == MEnemyState.Dead) return;
            var st = MusouSaveSystem.ComputeHeroStats(Save);
            _heroHitCounter++;

            // Passive lifesteal + 【嗜血】Crit Lifesteal + 【修罗狂战】Missing-HP Lifesteal!
            // Anti-facetank cap: per-hit lifesteal capped at 5.5% MaxHP (7% w/ 嗜血) and reduced 45% under Boss/Hell Grievous Wounds (妖气重伤)!
            float heal = 0f;
            float totalLifesteal = st.LifestealPct;
            if (st.HasBerserkAffix && Hero != null && Hero.MaxHp > 1f)
                totalLifesteal += Mathf.Clamp01(1f - Hero.Hp / Hero.MaxHp) * st.BerserkLeechMax;
            if (totalLifesteal > 0.001f) heal += dmgDealt * totalLifesteal;
            if (isCrit && st.HasLifestealAffix) heal += Hero.MaxHp * st.LifestealHealPct;
            float perHitCap = Hero.MaxHp * (st.HasLifestealAffix ? 0.075f : 0.055f);
            heal = Mathf.Min(heal, perHitCap);
            if (target.HasGrievousWounds) heal *= 0.55f;
            if (heal >= 2f)
            {
                Hero.Hp = Mathf.Min(Hero.MaxHp, Hero.Hp + heal);
                if (isCrit && st.HasLifestealAffix)
                    HUD.SpawnFloatText(new Vector3(Hero.X, Hero.Y + 2.7f, 0f), $"嗜血 +{Mathf.RoundToInt(heal)}", new Color(1f, 0.42f, 0.58f), 19);
            }

            // 【雷殛】Affix: Rolled chance & ATK% azure lightning!
            if (st.HasThunderAffix && UnityEngine.Random.value < st.ThunderChance)
            {
                Sfx.Play("thunder", 0.42f);
                Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(target.X, 4.0f, 0f), 0.65f, 0.88f, 0.30f, new Color(0.10f, 1.45f, 2.75f, 0.85f), 0f, null, 1.4f, 4.8f);
                target.TakeDamage(st.Atk * st.ThunderAtkMult, false, 0f, 0f, staggerDmg: 6f);
            }

            // 【极寒霜印】Affix: Rolled chance to chill enemy (-35% speed, +rolled% damage taken for 3s)!
            if (st.HasFrostAffix && UnityEngine.Random.value < st.FrostChance)
            {
                target.ApplyFrost(3.0f);
                Visuals.SpawnSparkBurst(new Vector3(target.X, target.Y + 1.6f, 0f), new Color(0.45f, 1.8f, 2.6f), 8, 5.2f, 0.28f);
                HUD.SpawnFloatText(new Vector3(target.X, target.Y + target.VisualHeight * 0.9f, 0f), "❄ 霜冻易伤!", new Color(0.54f, 0.94f, 1f), 18);
            }

            // 【红莲业火】Affix: Skill hits ignite enemy for 3s rolled armor-ignoring burn!
            if (st.HasBurnAffix && isSkill)
            {
                target.ApplyBurn(3.0f, st.Atk * st.BurnAtkPerSec);
            }

            // 【樱爆】Affix: Every 4th hit triggers crimson sakura nova with rolled ATK%!
            if (st.HasNovaAffix && _heroHitCounter % 4 == 0)
            {
                Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(target.X, target.Y + 1.7f, 0f), 0.32f, 1.45f, 0.32f, new Color(2.6f, 0.52f, 1.15f, 1f), 180f, null, 1.6f, 5.0f);
                target.TakeDamage(st.Atk * st.NovaAtkMult, true, Hero.Facing * 2.5f, 0f, staggerDmg: 14f);
            }
        }

        public int DealHeroMeleeDamage(float hx, float hy, float facing, float reach, float skillMult, float knockVx)
        {
            if (Flow == MusouFlow.MainTown)
            {
                float ddx = Visuals.TownDummyX - hx;
                if ((ddx * facing) >= -0.9f && Mathf.Abs(ddx) <= reach + 1.25f && hy < 3.4f)
                {
                    float dmg = RollHeroDamage(skillMult, out bool crit, isSkill: false);
                    RegisterTownDummyHit(dmg, crit);
                    return 1;
                }
                return 0;
            }
            CheckSmashBreakables(hx + facing * 1.4f, hy, reach);
            int hits = 0;
            foreach (var e in _enemies.ToArray())
            {
                if (e == null || e.State == MEnemyState.Dead) continue;
                float dx = e.X - hx;
                if ((dx * facing) >= -0.8f && Mathf.Abs(dx) <= reach + e.BodyRadius && Mathf.Abs(e.Y - hy) < 2.5f)
                {
                    float dmg = RollHeroDamage(skillMult, out bool crit, isSkill: false, target: e);
                    e.TakeDamage(dmg, crit, facing * knockVx, 0f, staggerDmg: skillMult >= 1.15f ? 12f : 6f);
                    TriggerAffixProcsOnHit(e, dmg, crit, isSkill: false);
                    Visuals.SpawnSparkBurst(new Vector3(e.X, e.Y + 1.8f, 0f), new Color(1f, 0.65f, 0.85f) * 2.2f, 12, 6.8f, 0.30f);
                    hits++; ComboCount++; _comboDecay = 3.5f;
                }
            }
            if (hits > 0) { Sfx.Play("hit"); TriggerHitStop(0.032f); AddCameraShake(0.10f); }
            return hits;
        }

        public int DealHeroAoeDamage(float cx, float cy, float radius, float skillMult, float knockX, bool heavyShake, Color sparkCol, float launchVy = 0f, float staggerDmg = 10f)
        {
            if (Flow == MusouFlow.MainTown)
            {
                if (Mathf.Abs(Visuals.TownDummyX - cx) <= radius + 1.25f && Mathf.Abs(1.6f - cy) <= radius + 2.2f)
                {
                    float dmg = RollHeroDamage(skillMult, out bool crit, isSkill: true);
                    RegisterTownDummyHit(dmg, crit);
                    return 1;
                }
                return 0;
            }
            CheckSmashBreakables(cx, cy, radius);
            int hits = 0;
            foreach (var e in _enemies.ToArray())
            {
                if (e == null || e.State == MEnemyState.Dead) continue;
                if (Mathf.Abs(e.X - cx) <= radius + e.BodyRadius && Mathf.Abs((e.Y + 1.5f) - cy) <= radius + 1.5f)
                {
                    float dmg = RollHeroDamage(skillMult, out bool crit, isSkill: true, target: e);
                    float dir = Mathf.Sign(e.X - cx); if (Mathf.Abs(dir) < 0.1f) dir = Hero.Facing;
                    e.TakeDamage(dmg, crit, dir * Mathf.Abs(knockX), launchVy, staggerDmg: staggerDmg);
                    TriggerAffixProcsOnHit(e, dmg, crit, isSkill: true);
                    Visuals.SpawnSparkBurst(new Vector3(e.X, e.Y + 1.8f, 0f), sparkCol * 2.3f, 14, 7.5f, 0.34f);
                    hits++; ComboCount++; _comboDecay = 3.5f;
                }
            }
            if (hits > 0) { Sfx.Play("hit"); TriggerHitStop(heavyShake ? 0.065f : 0.035f); AddCameraShake(heavyShake ? 0.25f : 0.12f); }
            return hits;
        }

        public void TriggerTalismanLightningStorm(float tierMult)
        {
            Sfx.Play("thunder");
            int struck = 0;
            foreach (var e in _enemies.ToArray())
            {
                if (e == null || e.State == MEnemyState.Dead) continue;
                Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(e.X, 4.2f, 0f), 0.95f, 1.25f, 0.42f, new Color(0.65f, 2.4f, 3.2f, 1f), 0f, null, 2.2f, 7f);
                float dmg = RollHeroDamage(2.6f * tierMult, out bool crit, isSkill: true);
                e.TakeDamage(dmg, crit, Hero.Facing * 4f, 5.5f, staggerDmg: 32f);
                TriggerAffixProcsOnHit(e, dmg, crit);
                struck++; ComboCount++; _comboDecay = 3.5f;
            }
            if (struck == 0)
            {
                for (int i = 0; i < 4; i++)
                    Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(Hero.X + Hero.Facing * (2f + i * 2.2f), 4.2f, 0f), 0.9f, 1.15f, 0.40f, new Color(0.65f, 2.4f, 3.2f, 1f), 0f, null, 1.8f, 6f);
            }
        }

        public void TriggerTalismanBloodGourd(float tierMult)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * 360f * Mathf.Deg2Rad;
                SpawnHeroBladeProjectile(Hero.X + Mathf.Cos(a) * 0.8f, Hero.Y + 1.8f + Mathf.Sin(a) * 0.8f,
                    Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f, 1.15f * tierMult,
                    "Art/VFX/vfx_wave_crimson", new Color(2.8f, 0.35f, 0.55f, 1f), 0.60f, homing: true, lifesteal: true);
            }
        }

        public void SpawnHeroBladeProjectile(float x, float y, float vx, float vy, float skillMult, string res, Color hdr, float scale, bool homing = false, bool lifesteal = false)
        {
            var go = new GameObject("HeroProj");
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(scale, vx < 0f ? -scale : scale, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vy, vx) * Mathf.Rad2Deg);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Visuals.LoadSprite(res); sr.sharedMaterial = Visuals.AdditiveHdrMaterial; sr.color = hdr; sr.sortingOrder = 36;
            _projs.Add(new LiveProj { Go = go, X = x, Y = y, Vx = vx, Vy = vy, Dmg = skillMult, Life = 2.0f, Radius = 0.75f, FromHero = true, Homing = homing, Lifesteal = lifesteal });
        }

        public void SpawnEnemyProjectile(float x, float y, float vx, float vy, float dmg, string res, Color hdr, float scale = 0.46f,
            float gravity = 0f, bool homing = false, bool boomerang = false, float spinSpeed = 0f,
            bool explodeOnGround = false, float explodeRadius = 2.2f, bool reflectable = true, bool additive = true,
            MusouEnemyController owner = null, float life = 2.6f, float radius = 0.65f)
        {
            var go = new GameObject("EnemyProj");
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(scale, (vx < 0f && Mathf.Abs(spinSpeed) < 1f) ? -scale : scale, 1f);
            if (Mathf.Abs(spinSpeed) < 1f) go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vy, vx) * Mathf.Rad2Deg);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Visuals.LoadSprite(res);
            sr.sharedMaterial = additive ? Visuals.AdditiveHdrMaterial : Visuals.LitSpriteMaterial;
            sr.color = hdr; sr.sortingOrder = 36;
            _projs.Add(new LiveProj {
                Go = go, X = x, Y = y, Vx = vx, Vy = vy, Dmg = dmg, Life = life, Radius = radius,
                FromHero = false, Homing = homing, Gravity = gravity, Boomerang = boomerang,
                SpinSpeed = spinSpeed, ExplodeOnGround = explodeOnGround, ExplodeRadius = explodeRadius,
                Reflectable = reflectable, Owner = owner
            });
        }

        public void HealNearbyEnemies(MusouEnemyController caster, float radius, float pctHp)
        {
            if (caster == null) return;
            int healed = 0;
            foreach (var e in _enemies)
            {
                if (e == null || e.State == MEnemyState.Dead) continue;
                if (Mathf.Abs(e.X - caster.X) <= radius)
                {
                    float amt = e.MaxHp * pctHp;
                    if (e.Hp < e.MaxHp - 1f || e == caster)
                    {
                        e.Hp = Mathf.Min(e.MaxHp, e.Hp + amt);
                        e.GrantTemporaryShield(2.8f);
                        Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(e.X, e.Y + 1.4f, 0f), 0.14f, 0.32f, 0.42f, new Color(0.38f, 1.8f, 1.0f, 0.78f), 110f, null, 0.8f, 3.4f, order: 18);
                        HUD.SpawnFloatText(new Vector3(e.X, e.Y + e.VisualHeight * 0.8f, 0f), $"+{Mathf.RoundToInt(amt)} 妖狐庇护", new Color(0.45f, 0.98f, 0.68f), 19);
                        healed++;
                    }
                }
            }
            if (healed > 0) Sfx.Play("pet_cast", 0.72f);
        }

        public void PullEnemiesToward(float targetX, float radius, float pullSpeed, float dt)
        {
            foreach (var e in _enemies)
            {
                if (e == null || e.State == MEnemyState.Dead) continue;
                float dx = targetX - e.X;
                if (Mathf.Abs(dx) > 0.9f && Mathf.Abs(dx) <= radius)
                {
                    float resistance = e.IsBoss ? 0.42f : 1.0f;
                    e.X = Mathf.Clamp(e.X + Mathf.Sign(dx) * pullSpeed * resistance * dt, ActiveMinX + 0.6f, ActiveMaxX - 0.6f);
                }
            }
        }

        public void TriggerSkyThunderCage(int lv, int waveIdx = 0)
        {
            Sfx.Play("thunder", 0.85f);
            AddCameraShake(0.22f);
            var alive = new List<MusouEnemyController>();
            foreach (var e in _enemies) if (e != null && e.State != MEnemyState.Dead) alive.Add(e);

            // Clean crisp volley: 1 distinct electric-azure bolt per enemy (up to 4) + subtle offset spread so bolts never stack into a white blob!
            int boltCount = alive.Count > 0 ? Mathf.Min(4, Mathf.Max(2, alive.Count + 1)) : 3;
            float mult = 0.68f + lv * 0.12f;
            for (int i = 0; i < boltCount; i++)
            {
                float px;
                if (alive.Count > 0)
                {
                    var tgt = alive[i % alive.Count];
                    float spread = i < alive.Count ? ((waveIdx - 1) * 0.45f) : (i % 2 == 0 ? 1.85f : -1.85f);
                    px = Mathf.Clamp(tgt.X + spread, ActiveMinX + 1f, ActiveMaxX - 1f);
                }
                else
                {
                    px = Mathf.Clamp(Hero.X + Hero.Facing * (2.6f + i * 2.4f + waveIdx * 0.7f), ActiveMinX + 1f, ActiveMaxX - 1f);
                }
                Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(px, 4.15f, 0f), 0.78f, 1.08f, 0.36f, new Color(0.08f, 1.38f, 2.65f, 0.88f), 0f, null, 1.8f, 6.2f, order: 34);
                Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(px, 0.45f, 0f), 0.22f, 0.56f, 0.36f, new Color(0.08f, 1.15f, 2.35f, 0.65f), 150f, null, 1.0f, 3.8f, order: 18);
                int hits = DealHeroAoeDamage(px, 1.6f, 2.35f, mult, 2.2f, i == 0, new Color(0.18f, 0.85f, 1f), launchVy: 3.0f, staggerDmg: 14f + lv * 2f);
                if (hits > 0) Hero.AddMusou(2.2f * hits);
            }
        }

        public void TriggerHiganbanaBladeBarrage(int lv)
        {
            Sfx.Play("ultimate", 0.88f);
            AddCameraShake(0.22f);
            int bladeCount = 8 + lv; // Lv.1 -> 9 blades, Lv.5 -> 13 blades!
            float mult = 0.72f + lv * 0.13f;
            for (int i = 0; i < bladeCount; i++)
            {
                float frac = (i / (float)Mathf.Max(1, bladeCount - 1)) - 0.5f;
                float sx = Hero.X - Hero.Facing * 0.4f + frac * 3.6f;
                float sy = Hero.Y + 2.65f + Mathf.Abs(frac) * 1.35f;
                float ang = (Hero.Facing > 0f ? 28f : 152f) + frac * 42f;
                float rad = ang * Mathf.Deg2Rad;
                SpawnHeroBladeProjectile(sx, sy, Mathf.Cos(rad) * 13.5f, Mathf.Sin(rad) * 10.5f, mult,
                    "Art/VFX/vfx_wave_crimson", new Color(2.4f, 0.18f, 0.36f, 1f), 0.66f, homing: true, lifesteal: true);
            }
        }

        public void TriggerThunderGodAutoBolt()
        {
            var tgt = FindNearestAliveEnemy(Hero.X, Hero.Y);
            if (tgt != null && (tgt.IsCapturable || Mathf.Abs(tgt.X - Hero.X) > 13.5f)) tgt = null;
            float px = tgt != null ? tgt.X : Mathf.Clamp(Hero.X + Hero.Facing * 4.2f, ActiveMinX + 1f, ActiveMaxX - 1f);
            Sfx.Play("thunder", 0.62f);
            Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(px, 4.15f, 0f), 0.76f, 1.06f, 0.36f, new Color(0.08f, 1.42f, 2.75f, 0.90f), 0f, null, 1.8f, 6.2f, order: 34);
            int hits = DealHeroAoeDamage(px, 1.6f, 2.6f, 1.22f, 3.5f, false, new Color(0.20f, 0.88f, 1f), launchVy: 3.5f, staggerDmg: 20f);
            if (hits > 0 && tgt != null)
                HUD.SpawnFloatText(new Vector3(px, tgt.Y + 3.0f, 0f), "⚡ 天罚神雷!", new Color(0.42f, 0.94f, 1f), 20);
        }

        public void SpawnHeroDelayedBloodBlast(float x, float delay, float skillMult)
        {
            x = Mathf.Clamp(x, ActiveMinX + 0.8f, ActiveMaxX - 0.8f);
            Visuals.SpawnGroundTelegraph(new Vector3(x, 0.08f, 0f), 4.6f, 0.42f, delay, new Color(1.0f, 0.22f, 0.40f, 0.88f));
            _delayedBlasts.Add(new LiveDelayedBlast { X = x, Radius = 2.6f, Timer = delay, Dmg = skillMult, Hdr = new Color(2.8f, 0.28f, 0.46f, 1f), FromHero = true, Lifesteal = true });
        }

        public void SpawnDelayedGroundBlast(float x, float radius, float delay, float dmg, Color hdr)
        {
            x = Mathf.Clamp(x, ActiveMinX + 0.8f, ActiveMaxX - 0.8f);
            Visuals.SpawnGroundTelegraph(new Vector3(x, 0.08f, 0f), radius * 2.0f, 0.46f, delay, new Color(1.0f, 0.16f, 0.28f, 0.88f));
            _delayedBlasts.Add(new LiveDelayedBlast { X = x, Radius = radius, Timer = delay, Dmg = dmg, Hdr = hdr, FromHero = false });
        }

        public void PullHeroToward(float targetX, float strength, float dt)
        {
            if (Hero == null || Hero.Action == HeroAction.Death || Hero.Action == HeroAction.Dash || Hero.Action == HeroAction.SkillBlazeDash) return;
            float dx = targetX - Hero.X;
            if (Mathf.Abs(dx) > 1.2f && Mathf.Abs(dx) < 11f)
                Hero.X = Mathf.Clamp(Hero.X + Mathf.Sign(dx) * strength * dt, ActiveMinX + 0.5f, ActiveMaxX - 0.5f);
        }

        private void StepDelayedBlasts(float dt)
        {
            for (int i = _delayedBlasts.Count - 1; i >= 0; i--)
            {
                var b = _delayedBlasts[i];
                b.Timer -= dt;
                if (b.Timer <= 0f)
                {
                    Sfx.Play("thunder", 0.62f);
                    AddCameraShake(0.22f);
                    Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(b.X, 1.35f, 0f), 0.45f, b.Radius * 0.85f, 0.36f, b.Hdr, 160f, null, 2.0f, 5.5f);
                    Visuals.SpawnSparkBurst(new Vector3(b.X, 0.9f, 0f), b.Hdr, 18, 8.5f, 0.38f);
                    if (b.FromHero)
                    {
                        Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_crimson", new Vector3(b.X, 1.45f, 0f), 0.55f, 1.45f, 0.30f, b.Hdr, 90f, Vector3.up * 2.5f, 1.8f, 5.4f, 36);
                        int hits = DealHeroAoeDamage(b.X, 1.4f, b.Radius, b.Dmg, 4.5f, true, new Color(1f, 0.30f, 0.46f), launchVy: 5.5f, staggerDmg: 22f);
                        if (hits > 0 && b.Lifesteal)
                            Hero.Hp = Mathf.Min(Hero.MaxHp, Hero.Hp + Hero.MaxHp * 0.045f * hits);
                    }
                    else if (Hero.Action != HeroAction.Death && Mathf.Abs(Hero.X - b.X) <= b.Radius && Hero.Y < 2.4f)
                    {
                        Hero.ReceiveHit(b.Dmg, Mathf.Sign(Hero.X - b.X + 0.01f));
                    }
                    _delayedBlasts.RemoveAt(i);
                }
            }
        }

        private void StepProjectiles(float dt)
        {
            for (int i = _projs.Count - 1; i >= 0; i--)
            {
                var p = _projs[i]; p.Life -= dt; p.Elapsed += dt;
                if (Mathf.Abs(p.Gravity) > 0.01f) p.Vy -= p.Gravity * dt;

                if (p.FromHero && p.Homing)
                {
                    MusouEnemyController tgt = FindNearestAliveEnemy(p.X, p.Y);
                    if (tgt != null)
                    {
                        Vector2 dir = new Vector2(tgt.X - p.X, (tgt.Y + 1.6f) - p.Y).normalized;
                        p.Vx = Mathf.Lerp(p.Vx, dir.x * 15.5f, dt * 8f);
                        p.Vy = Mathf.Lerp(p.Vy, dir.y * 15.5f, dt * 8f);
                    }
                }
                else if (!p.FromHero && p.Homing && Hero.Action != HeroAction.Death)
                {
                    Vector2 dir = new Vector2(Hero.X - p.X, (Hero.Y + 1.55f) - p.Y).normalized;
                    p.Vx = Mathf.Lerp(p.Vx, dir.x * 8.4f, dt * 3.2f);
                    p.Vy = Mathf.Lerp(p.Vy, dir.y * 8.4f, dt * 3.2f);
                }
                else if (!p.FromHero && p.Boomerang && p.Elapsed > 0.62f)
                {
                    float tx = (p.Owner != null && p.Owner.State != MEnemyState.Dead) ? p.Owner.X : (p.X - Mathf.Sign(p.Vx) * 6f);
                    float ty = (p.Owner != null && p.Owner.State != MEnemyState.Dead) ? (p.Owner.Y + 1.9f) : p.Y;
                    Vector2 back = new Vector2(tx - p.X, ty - p.Y);
                    if (back.magnitude < 1.15f && p.Elapsed > 0.95f) p.Life = 0f;
                    else
                    {
                        Vector2 bn = back.normalized;
                        p.Vx = Mathf.Lerp(p.Vx, bn.x * 14.5f, dt * 6.5f);
                        p.Vy = Mathf.Lerp(p.Vy, bn.y * 14.5f, dt * 6.5f);
                    }
                }

                p.X += p.Vx * dt; p.Y += p.Vy * dt;
                if (p.Go != null)
                {
                    p.Go.transform.position = new Vector3(p.X, p.Y, 0f);
                    if (Mathf.Abs(p.SpinSpeed) > 1f) p.Go.transform.Rotate(0f, 0f, p.SpinSpeed * dt);
                    else p.Go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p.Vy, p.Vx) * Mathf.Rad2Deg);
                }

                bool hit = false;
                if (!p.FromHero && p.ExplodeOnGround && p.Y <= 0.22f)
                {
                    Sfx.Play("thunder", 0.55f);
                    AddCameraShake(0.18f);
                    Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(p.X, 0.85f, 0f), 0.35f, p.ExplodeRadius * 0.72f, 0.34f, new Color(2.8f, 0.92f, 0.28f, 1f), 180f, null, 1.8f, 4.8f);
                    Visuals.SpawnSparkBurst(new Vector3(p.X, 0.65f, 0f), new Color(2.6f, 0.85f, 0.25f), 16, 7.8f, 0.36f);
                    if (Hero.Action != HeroAction.Death && Mathf.Abs(Hero.X - p.X) <= p.ExplodeRadius && Hero.Y < 2.2f)
                        Hero.ReceiveHit(p.Dmg, Mathf.Sign(Hero.X - p.X + 0.01f), p.Owner);
                    hit = true;
                }
                else if (p.FromHero)
                {
                    if (Flow == MusouFlow.MainTown && Mathf.Abs(Visuals.TownDummyX - p.X) < 1.35f && p.Y >= 0f && p.Y < 3.5f)
                    {
                        float dmg = RollHeroDamage(p.Dmg, out bool crit, isSkill: true);
                        RegisterTownDummyHit(dmg, crit);
                        hit = true;
                    }
                    else foreach (var e in _enemies.ToArray())
                    {
                        if (e == null || e.State == MEnemyState.Dead) continue;
                        if (Mathf.Abs(e.X - p.X) < e.BodyRadius + p.Radius && Mathf.Abs((e.Y + e.VisualHeight * 0.45f) - p.Y) < 1.9f)
                        {
                            float dmg = RollHeroDamage(p.Dmg, out bool crit, isSkill: true, target: e);
                            e.TakeDamage(dmg, crit, Mathf.Sign(p.Vx) * 3f, 0f, staggerDmg: 10f);
                            TriggerAffixProcsOnHit(e, dmg, crit, isSkill: true);
                            if (p.Lifesteal) Hero.Hp = Mathf.Min(Hero.MaxHp, Hero.Hp + Mathf.Max(3f, dmg * 0.16f));
                            Hero.AddMusou(3.5f); ComboCount++; _comboDecay = 3.5f;
                            Visuals.SpawnSparkBurst(new Vector3(p.X, p.Y, 0f), new Color(1f, 0.6f, 0.88f) * 2.2f, 10, 6f, 0.28f);
                            Sfx.Play("hit", 0.55f);
                            hit = true; break;
                        }
                    }
                }
                else if (Hero.Action != HeroAction.Death)
                {
                    if (Mathf.Abs(Hero.X - p.X) < 0.90f + p.Radius * 0.4f && Mathf.Abs((Hero.Y + 1.6f) - p.Y) < 1.55f)
                    {
                        if (Hero.ParryWindow > 0f && p.Reflectable)
                        {
                            // PERFECT [L] PARRY PROJECTILE REFLECTION!!
                            Hero.OnParryProjectileSuccess();
                            p.FromHero = true; p.Homing = true; p.Gravity = 0f; p.Boomerang = false; p.ExplodeOnGround = false;
                            p.Vx = -p.Vx * 1.45f; p.Vy = Mathf.Clamp(-p.Vy * 0.4f, -3f, 3f);
                            p.Dmg = 1.65f; p.Life = 2.0f;
                            Hero.InvulnTimer = Mathf.Max(Hero.InvulnTimer, 0.35f);
                            Hero.Mp = Mathf.Min(Hero.MaxMp, Hero.Mp + 15f);
                            Hero.AddMusou(16f);
                            Sfx.Play("parry", 0.92f);
                            TriggerHitStop(0.06f);
                            Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(p.X, p.Y, 0f), 0.30f, 1.45f, 0.32f, new Color(2.8f, 2.2f, 0.65f, 1f), 200f, null, 1.8f, 5.2f);
                            HUD.SpawnFloatText(new Vector3(Hero.X, Hero.Y + 3.0f, 0f), "★ 见切反弹!! ★", new Color(1f, 0.90f, 0.35f), 26);
                        }
                        else
                        {
                            Hero.ReceiveHit(p.Dmg, Mathf.Sign(p.Vx), p.Owner);
                            if (!p.Boomerang) hit = true;
                        }
                    }
                }
                if (hit || p.Life <= 0f) { if (p.Go != null) Destroy(p.Go); _projs.RemoveAt(i); }
            }
        }

        public void OnEnemyKilled(MusouEnemyController e)
        {
            RunKills++;
            MusouSaveSystem.RecordDefeatedType(Save, e.TypeId);
            var st = MusouSaveSystem.ComputeHeroStats(Save);
            int gainedSouls = Mathf.RoundToInt(e.SoulValue * st.SoulLuckMult);
            int gainedExp = Mathf.RoundToInt(e.ExpValue * st.SoulLuckMult);
            Save.souls += gainedSouls; RunSouls += gainedSouls;
            GrantHeroExp(gainedExp);
            Hero.AddMusou(e.IsBoss ? 24f : 8f);

            Sfx.Play(e.IsBoss ? "victory" : "hit");
            Visuals.SpawnSparkBurst(new Vector3(e.X, e.Y + 1.8f, 0f), new Color(1f, 0.55f, 0.78f) * 2.4f, e.IsBoss ? 48 : 20, 9.5f, 0.55f);
            HUD.SpawnFloatText(new Vector3(e.X, e.Y + 2.8f, 0f), $"+{gainedExp} EXP  +{gainedSouls} 魂", new Color(1f, 0.88f, 0.45f), 20);

            // ZAO MENG XI YOU SIGNATURE LOOT FOUNTAIN + BOSS CRAFTING MATERIALS!
            int tf = CurrentStage != null && CurrentStage.isTowerFloor ? CurrentStage.towerFloor : 0;
            bool isBr = CurrentStage != null && CurrentStage.isBossRush;
            int brTier = isBr ? CurrentStage.bossRushTier : 0;
            if (e.IsBoss)
            {
                int dropCount = isBr ? (2 + brTier) : (IsHellMode ? 3 : 2);
                for (int i = 0; i < dropCount; i++)
                    SpawnLootBeam(e.X + UnityEngine.Random.Range(-1.5f, 1.5f), e.Y + 1.2f,
                        MusouDatabase.RollRandomEquipment(CurrentStage.stageIndex, IsHellMode, fromBoss: true, towerFloor: tf, isBossRush: isBr, bossRushTier: brTier));
                Save.forgeStones += (IsHellMode ? 5 : 2) + brTier * 3; RunStones += (IsHellMode ? 5 : 2) + brTier * 3;

                // Drop Arcane Reforge Dust (洗炼玄砂) & Martial Mastery Scrolls (悟道残卷) from Boss kills!
                int bossDust = (IsHellMode || tf > 0 ? 5 : 3) + brTier * 2;
                int bossScrolls = (IsHellMode || tf >= 5 || isBr) ? 2 : 1;
                Save.reforgeDust += bossDust; RunDust += bossDust;
                Save.masteryScrolls += bossScrolls; RunScrolls += bossScrolls;

                // Drop Signature Boss Crafting Material (天狗雷羽 / 炎狱鬼角 / 苍穹雷核 / 妖皇血玉)!
                int matQty = (IsHellMode ? 2 : 1) + brTier;
                string matName;
                if (isBr || CurrentStage.stageIndex >= 8 || tf >= 15) { Save.matEmperor += matQty; matName = "妖皇血玉"; }
                else if (CurrentStage.stageIndex >= 6 || tf >= 10)    { Save.matThunder += matQty; matName = "苍穹雷核"; }
                else if (CurrentStage.stageIndex >= 3 || tf >= 5)     { Save.matOni += matQty;     matName = "炎狱鬼角"; }
                else                                                  { Save.matTengu += matQty;   matName = "天狗雷羽"; }
                HUD.SpawnFloatText(new Vector3(e.X, e.Y + 3.45f, 0f), $"★ 掉落【{matName}×{matQty}】+{bossDust}玄砂 +{bossScrolls}残卷", new Color(0.28f, 0.96f, 0.84f), 21);
            }
            else if (e.IsElite || UnityEngine.Random.value < (IsHellMode ? 0.45f : 0.28f))
            {
                if (e.IsElite) { int ed = IsHellMode ? 2 : 1; Save.reforgeDust += ed; RunDust += ed; }
                SpawnLootBeam(e.X, e.Y + 1.0f, MusouDatabase.RollRandomEquipment(CurrentStage.stageIndex, IsHellMode, fromBoss: false, towerFloor: tf, isBossRush: isBr, bossRushTier: brTier));
            }
        }

        private void GrantHeroExp(int exp)
        {
            RunExp += exp;
            int ups = MusouSaveSystem.AddExpAndCheckLevelUp(Save, exp);
            if (ups > 0)
            {
                Hero.RefreshMaxStatsKeepRatio(refillAll: true);
                Sfx.Play("victory");
                Visuals.PulseImpact(0.75f, 1.3f);
                Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(Hero.X, Hero.Y + 1.8f, 0f), 0.4f, 2.0f, 0.60f, new Color(3.0f, 2.2f, 0.5f, 1f), 180f, null, 2.2f, 6.8f);
                HUD.ShowCenterBanner($"升级！Lv.{Save.level}", "生命与灵力已全部回满 · 基础战力永久提升！");
            }
        }

        public void SpawnLootBeam(float x, float y, EquipItem item)
        {
            Color col = MusouDatabase.GetRarityColor(item.rarity);
            var go = new GameObject("Loot_" + item.name);
            go.transform.position = new Vector3(x, y, 0f);

            // Sleek, focused vertical Rarity Light Pillar normalized to exact world-unit dimensions!
            var beam = new GameObject("Beam");
            beam.transform.SetParent(go.transform, false);
            var bsr = beam.AddComponent<SpriteRenderer>();
            bsr.sprite = Visuals.LoadSprite("Art/VFX/vfx_barrier_wall") ?? WhitePixel;
            bsr.sharedMaterial = Visuals.AdditiveHdrMaterial;
            bsr.color = new Color(col.r * 1.65f, col.g * 1.65f, col.b * 1.65f, 0.76f);
            bsr.sortingOrder = 24;
            float desiredW = 0.62f + (int)item.rarity * 0.12f;
            float desiredH = 2.35f + (int)item.rarity * 0.42f;
            Vector2 bsz = bsr.sprite != null ? (Vector2)bsr.sprite.bounds.size : Vector2.one;
            beam.transform.localScale = new Vector3(desiredW / Mathf.Max(0.01f, bsz.x), desiredH / Mathf.Max(0.01f, bsz.y), 1f);
            beam.transform.localPosition = new Vector3(0f, desiredH * 0.48f, 0f);

            // Soft glowing base ring right on the floor deck
            var ring = new GameObject("BaseGlow");
            ring.transform.SetParent(go.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            ring.transform.localScale = new Vector3(0.55f, 0.20f, 1f);
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = Visuals.LoadSprite("Art/VFX/vfx_parry_star") ?? WhitePixel;
            rsr.sharedMaterial = Visuals.AdditiveHdrMaterial;
            rsr.color = new Color(col.r * 1.8f, col.g * 1.8f, col.b * 1.8f, 0.72f);
            rsr.sortingOrder = 25;

            // Crisp floating Equipment Icon Orb at base of pillar
            var ico = new GameObject("Icon");
            ico.transform.SetParent(go.transform, false);
            ico.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            ico.transform.localScale = Vector3.one * 0.28f;
            var isr = ico.AddComponent<SpriteRenderer>();
            isr.sprite = Visuals.LoadSprite(item.iconRes) ?? Visuals.LoadSprite("Art/VFX/vfx_parry_star");
            isr.sortingOrder = 34;

            Visuals.AddPointLight2D(go.transform, new Vector3(0f, 0.8f, 0f), col, 1.35f, 3.8f, 0.2f);
            _loots.Add(new LiveLootBeam { Go = go, Item = item, X = x, Y = y, Vx = UnityEngine.Random.Range(-2.6f, 2.6f), Vy = UnityEngine.Random.Range(5.5f, 8.2f), Life = 45f });
        }

        private void StepLootBeams(float dt)
        {
            for (int i = _loots.Count - 1; i >= 0; i--)
            {
                var l = _loots[i];
                if (l.Collected) { _loots.RemoveAt(i); continue; }
                l.Life -= dt;
                if (l.Y > 0.05f || l.Vy > 0f)
                {
                    l.Vy -= 22f * dt; l.Y += l.Vy * dt; l.X += l.Vx * dt;
                    if (l.Y <= 0.05f) { l.Y = 0.05f; l.Vy = 0f; l.Vx = 0f; }
                }
                l.X = Mathf.Clamp(l.X, ActiveMinX + 0.8f, ActiveMaxX - 0.8f);
                if (l.Go != null) l.Go.transform.position = new Vector3(l.X, l.Y, 0f);

                if (Mathf.Abs(Hero.X - l.X) < 1.55f && Mathf.Abs(Hero.Y - l.Y) < 2.2f && l.Vy <= 0.1f)
                {
                    CollectLoot(l);
                    _loots.RemoveAt(i);
                }
            }
        }

        private void CollectLoot(LiveLootBeam l)
        {
            l.Collected = true;
            if (l.Go != null) Destroy(l.Go);
            Save.inventory.Add(l.Item);
            MusouSaveSystem.RegisterItemSkinUnlocked(Save, l.Item);
            RunLootedItems.Add(l.Item);
            MusouSaveSystem.Save(Save);
            Sfx.Play("chest", 0.75f);
            Color col = MusouDatabase.GetRarityColor(l.Item.rarity);
            HUD.SpawnFloatText(new Vector3(Hero.X, Hero.Y + 3.1f, 0f), $"获得【{MusouDatabase.GetRarityName(l.Item.rarity)}】{l.Item.name}!", col, 24);
            HUD.ShowToast($"爆出装备：【{MusouDatabase.GetRarityName(l.Item.rarity)}】{l.Item.name}（战力 +{l.Item.GetPowerScore()}）");
        }

        public void TryUseFlask()
        {
            if (Hero.Action == HeroAction.Death || Hero.Flasks <= 0) return;
            Hero.Flasks--;
            float h = Hero.MaxHp * 0.35f; float m = Hero.MaxMp * 0.25f;
            Hero.Hp = Mathf.Min(Hero.MaxHp, Hero.Hp + h); Hero.Mp = Mathf.Min(Hero.MaxMp, Hero.Mp + m);
            Sfx.Play("heal");
            Visuals.SpawnSparkBurst(new Vector3(Hero.X, Hero.Y + 1.6f, 0f), new Color(0.35f, 1f, 0.58f) * 2.2f, 20, 6f, 0.4f);
            HUD.SpawnFloatText(new Vector3(Hero.X, Hero.Y + 2.8f, 0f), $"+{Mathf.RoundToInt(h)} HP", new Color(0.35f, 1f, 0.58f), 25);
        }

        public TownNpcActor GetNearestTownNpc(float maxDist = 3.2f)
        {
            TownNpcActor best = null;
            float bestD = maxDist;
            foreach (var npc in Visuals.TownNpcs)
            {
                float d = Mathf.Abs(Hero.X - npc.WorldPos.x);
                if (d < bestD) { bestD = d; best = npc; }
            }
            return best;
        }

        public void InteractWithTownNpc(TownNpcActor npc)
        {
            if (npc == null) return;
            Sfx.Play("soul", 0.55f);
            HUD.ShowToast(npc.GreetingLine);
            HUD.OpenTownModal(npc.TargetModal);
        }

        private void HandleMainTownNpcInteraction()
        {
            // Press [F] near any Town NPC to open their shop / forge / shrine / expedition!
            if (Input.GetKeyDown(KeyCode.F))
            {
                var near = GetNearestTownNpc(3.3f);
                if (near != null) { InteractWithTownNpc(near); return; }
            }

            // Direct mouse click on any NPC or Shop Stall in the world!
            if (Input.GetMouseButtonDown(0) && _cam != null)
            {
                if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                    return;
                Vector3 wp = _cam.ScreenToWorldPoint(Input.mousePosition);
                foreach (var npc in Visuals.TownNpcs)
                {
                    if (Mathf.Abs(wp.x - npc.WorldPos.x) <= npc.ClickHalfW && wp.y >= -0.3f && wp.y <= npc.ClickHeight)
                    {
                        InteractWithTownNpc(npc);
                        return;
                    }
                }
            }
        }

        public MusouEnemyController GetActiveBoss()
        {
            foreach (var e in _enemies) if (e != null && e.IsBoss && e.State != MEnemyState.Dead) return e;
            return null;
        }

        public MusouEnemyController FindNearestAliveEnemy(float x, float y)
        {
            MusouEnemyController best = null; float bd = 999f;
            foreach (var e in _enemies)
            {
                if (e == null || e.State == MEnemyState.Dead) continue;
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(e.X, e.Y + 1.5f));
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        public void TriggerHitStop(float s) => _hitStop = Mathf.Max(_hitStop, s);
        public void AddCameraShake(float a) => _camShake = Mathf.Max(_camShake, a);

        private void UpdateCamera(float dt)
        {
            float halfW = _cam.orthographicSize * _cam.aspect;
            float minC = ActiveMinX + halfW - 1.0f;
            float maxC = ActiveMaxX - halfW + 1.0f;
            float tx = minC < maxC ? Mathf.Clamp(Hero.X + Hero.Facing * 1.6f, minC, maxC) : (ActiveMinX + ActiveMaxX) * 0.5f;
            float ty = 2.75f + Mathf.Clamp(Hero.Y * 0.45f, 0f, 3.5f);
            _camX = Mathf.Lerp(_camX, tx, Mathf.Clamp01(dt * 6.5f));
            _camY = Mathf.Lerp(_camY, ty, Mathf.Clamp01(dt * 5.0f));
            Vector3 sh = Vector3.zero;
            if (_camShake > 0.005f) { sh = new Vector3(UnityEngine.Random.Range(-_camShake, _camShake), UnityEngine.Random.Range(-_camShake, _camShake), 0f); _camShake = Mathf.Max(0f, _camShake - dt * 1.8f); }
            _cam.transform.position = new Vector3(_camX, _camY, -10f) + sh;
        }

        // =========================================================================
        // AUTOMATED QA SHOWCASE FOR ALL 6 NEW ZAO MENG XI YOU SCREENS!
        // =========================================================================
        private IEnumerator CaptureMusouShowcase(string outDir)
        {
            Directory.CreateDirectory(outDir);
            Save = MusouSaveSystem.CreateFreshSave();
            Save.level = 5; Save.souls = 680; Save.forgeStones = 18; Save.wishTickets = 3; Save.highestUnlockedStage = 2;
            Save.totalKills = 22; Save.totalStageClears = 2; Save.totalForges = 2; Save.highestTowerFloor = 2;
            Save.defeatedTypes.Add("ninja"); Save.defeatedTypes.Add("kitsune"); Save.defeatedTypes.Add("oni_bomber"); Save.defeatedTypes.Add("wraith");
            Save.defeatedTypes.Add("samurai"); Save.defeatedTypes.Add("lancer"); Save.defeatedTypes.Add("archer"); Save.defeatedTypes.Add("boss_tengu");
            MusouSaveSystem.RecordStageClear(Save, 0, "A", false);
            MusouSaveSystem.RecordStageClear(Save, 1, "S", false);
            var cyberWp = MusouDatabase.RollRandomEquipment(3, true, true); cyberWp.slot = EquipSlot.Weapon; cyberWp.rarity = ItemRarity.Legendary; cyberWp.name = "妖斩·霓虹苍雷光刃"; cyberWp.iconRes = "Art/MusouUI/icon_wp_cyber"; cyberWp.skinKey = "cyber"; cyberWp.atk = 72; cyberWp.enhanceLevel = 4; cyberWp.flavor = "雷鸣天狗淬炼的霓虹太刀，斩击自带电弧破甲！";
            var epicAr = MusouDatabase.RollRandomEquipment(2, true, true); epicAr.slot = EquipSlot.Armor; epicAr.rarity = ItemRarity.Epic; epicAr.name = "秘炼·绯樱祭礼和服"; epicAr.iconRes = "Art/MusouUI/icon_ar_kimono"; epicAr.skinKey = "sakura"; epicAr.bonusEarKey = "sakura"; epicAr.enhanceLevel = 3;
            var jadeAcc = MusouDatabase.CreateFixedSignInItem("starter_jade");
            Save.inventory.Add(cyberWp); Save.inventory.Add(epicAr); Save.inventory.Add(jadeAcc);
            MusouSaveSystem.Equip(Save, cyberWp); MusouSaveSystem.Equip(Save, epicAr); MusouSaveSystem.Equip(Save, jadeAcc);
            // Showcase 4-Socket Independent Gems + Fluctuating Gear/Passive Rolls + Rebalanced Shop Economy!
            GameLang prevLang = MusouLoc.CurrentLang;
            Save.level = 12; Save.souls = 2250; Save.spiritJade = 1180; Save.forgeStones = 48; Save.reforgeDust = 34; Save.masteryScrolls = 9; Save.wishTickets = 2;
            Save.highestUnlockedStage = 4; Save.highestTowerFloor = 6;
            Save.unlockedPets.Clear(); Save.unlockedPets.Add("pet_fox"); Save.petLevels[0] = 5; Save.activePetId = "pet_fox";
            var epWp = MusouDatabase.CreateEquipmentOfRarity(4, ItemRarity.Legendary, true, false, EquipSlot.Weapon, minQuality: 1.18f);
            epWp.enhanceLevel = 6; epWp.affixId = "burn"; epWp.affixRoll = 1.31f; epWp.affixGrade = 3;
            epWp.gemRubyLv = 3; epWp.gemEmeraldLv = 2; epWp.gemAmethystLv = 2; epWp.gemSapphireLv = 1;
            var epAr = MusouDatabase.CreateEquipmentOfRarity(4, ItemRarity.Epic, true, false, EquipSlot.Armor, minQuality: 1.09f);
            epAr.enhanceLevel = 5; epAr.affixId = "shield_breaker"; epAr.affixRoll = 1.14f; epAr.affixGrade = 2;
            epAr.gemEmeraldLv = 2; epAr.gemRubyLv = 1;
            Save.inventory.Add(epWp); Save.inventory.Add(epAr);
            MusouSaveSystem.Equip(Save, epWp); MusouSaveSystem.Equip(Save, epAr);
            Hero.RefreshMaxStatsKeepRatio(true);

            // 1. BAG & FORGE (ZH) — 4 Independent Gems (Lv.3/Lv.2/Lv.2/Lv.1) + ★神胚 + [★S 131%] Rolled Passive!
            EnterMainTown();
            MusouLoc.SetLanguage(GameLang.Zh, persist: false);
            HUD.ApplyLanguageChange(GameLang.Zh, showToast: false);
            HUD.SetBagSubTabAndOpen(0);
            yield return new WaitForSeconds(0.28f);
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "mq27_01_forge_4gems_rolled_zh.png"));
            yield return new WaitForSeconds(0.12f);

            // 2. 14-STAT SHEET (ZH) — Rolled Passives + 4-Socket Gem Contributions!
            HUD.SetBagSubTabAndOpen(3);
            yield return new WaitForSeconds(0.26f);
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "mq27_02_stats_rolled_zh.png"));
            yield return new WaitForSeconds(0.12f);

            // 3. MYSTIC SHOP (ZH) — Rebalanced Soul & Spirit Jade Purchasing Power!
            HUD.OpenTownModal(TownModalKind.Shop);
            yield return new WaitForSeconds(0.26f);
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "mq27_03_shop_economy_zh.png"));
            yield return new WaitForSeconds(0.12f);

            // 4. BAG & FORGE (EN) — Verify Clean English Localization of New 4-Gem & Rolled Passive UI!
            MusouLoc.SetLanguage(GameLang.En, persist: false);
            HUD.ApplyLanguageChange(GameLang.En, showToast: false);
            HUD.SetBagSubTabAndOpen(0);
            yield return new WaitForSeconds(0.28f);
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "mq27_04_forge_4gems_rolled_en.png"));
            yield return new WaitForSeconds(0.12f);

            // Restore user's persisted language cleanly before quitting showcase!
            MusouLoc.SetLanguage(prevLang, persist: true);
            Application.Quit();
        }

        private IEnumerator CaptureGameplayGifFrames(string outDir)
        {
            Directory.CreateDirectory(outDir);
            GameLang prevLang = MusouLoc.CurrentLang;
            Save = MusouSaveSystem.CreateFreshSave();
            Save.level = 12; Save.souls = 2250; Save.spiritJade = 1180; Save.forgeStones = 48; Save.reforgeDust = 34; Save.masteryScrolls = 9; Save.wishTickets = 2;
            Save.highestUnlockedStage = 4; Save.highestTowerFloor = 6;
            Save.unlockedPets.Clear(); Save.unlockedPets.Add("pet_fox"); Save.petLevels[0] = 5; Save.activePetId = "pet_fox";
            var wp = MusouDatabase.CreateEquipmentOfRarity(4, ItemRarity.Legendary, true, false, EquipSlot.Weapon, minQuality: 1.16f);
            wp.skinKey = "cyber"; wp.enhanceLevel = 6; wp.affixId = "burn"; wp.affixRoll = 1.28f; wp.affixGrade = 3;
            var ar = MusouDatabase.CreateEquipmentOfRarity(4, ItemRarity.Epic, true, false, EquipSlot.Armor, minQuality: 1.08f);
            ar.skinKey = "sakura"; ar.bonusEarKey = "sakura"; ar.enhanceLevel = 5;
            Save.inventory.Add(wp); Save.inventory.Add(ar);
            MusouSaveSystem.Equip(Save, wp); MusouSaveSystem.Equip(Save, ar);
            Hero.RefreshMaxStatsKeepRatio(true);

            // --- SEQUENCE 1: LIVE COMBAT ACTION GIF (44 frames @ ~12 FPS) ---
            MusouLoc.SetLanguage(GameLang.En, persist: false);
            HUD.ApplyLanguageChange(GameLang.En, showToast: false);
            StartStage(0, false);
            Hero.X = 7.4f; Hero.Facing = 1f; Hero.Mp = Hero.MaxMp;
            yield return new WaitForSeconds(0.55f); // let Zone 1 enemies spawn & rush in!

            for (int f = 0; f < 44; f++)
            {
                Hero.Mp = Hero.MaxMp;
                Hero.Hp = Hero.MaxHp;
                if (f == 1)  Hero.StartEquippedSlotI();                // Blaze Dash 4-hit crimson combo!
                if (f == 13) Hero.ForceStartParryForShowcase(true);    // Hold-to-Parry golden pentagram!
                if (f == 23) Hero.StartEquippedSlotU();                // Sakura Rising aerial combo!
                if (f == 33) Hero.StartEquippedSlotO();                // Sakura Blade Rain!
                ScreenCapture.CaptureScreenshot(Path.Combine(outDir, $"combat_{f:D2}.png"));
                yield return new WaitForSeconds(0.085f);
            }

            // --- SEQUENCE 2: LIVE SAKURA TOWN + SPINE SKIN SWAP + 3-LANGUAGE HOT-SWAP GIF (36 frames @ ~10 FPS) ---
            EnterMainTown();
            Hero.X = 0.0f; Hero.Facing = 1f;
            MusouLoc.SetLanguage(GameLang.Zh, persist: false);
            HUD.ApplyLanguageChange(GameLang.Zh, showToast: false);
            Save.transmogWeaponSkin = "sakura"; Save.transmogArmorSkin = "sakura"; Hero.ApplyEquipmentSkins();
            yield return new WaitForSeconds(0.35f);

            for (int f = 0; f < 36; f++)
            {
                if (f == 9)
                {
                    Save.transmogWeaponSkin = "cyber"; Save.transmogArmorSkin = "gothic";
                    Hero.ApplyEquipmentSkins(); HUD.RefreshMainTownHUD();
                }
                else if (f == 18)
                {
                    Save.transmogWeaponSkin = "mythic"; Save.transmogArmorSkin = "paladin";
                    Hero.ApplyEquipmentSkins();
                    MusouLoc.SetLanguage(GameLang.En, persist: false);
                    HUD.ApplyLanguageChange(GameLang.En, showToast: false);
                }
                else if (f == 27)
                {
                    Save.transmogWeaponSkin = "sakura"; Save.transmogArmorSkin = "sakura";
                    Hero.ApplyEquipmentSkins();
                    MusouLoc.SetLanguage(GameLang.Ja, persist: false);
                    HUD.ApplyLanguageChange(GameLang.Ja, showToast: false);
                }
                ScreenCapture.CaptureScreenshot(Path.Combine(outDir, $"town_{f:D2}.png"));
                yield return new WaitForSeconds(0.095f);
            }

            MusouLoc.SetLanguage(prevLang, persist: true);
            Application.Quit();
        }
    }
}
