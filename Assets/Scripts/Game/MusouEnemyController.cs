using UnityEngine;
using UnityEngine.Rendering.Universal;
using Yukine.SpineRuntime;

namespace Yukine.Game
{
    public enum MEnemyState { Idle, Move, Windup, Attack, Special, Guard, Recover, Hurt, Stunned, Dead }

    /// <summary>
    /// Articulated Yukine-Grade Spine 3.8.75 Enemy & Boss Controller (10 Unique Skeletons, 12 Combat Archetypes!):
    /// - 4 BRAND-NEW Yokai Species (`ninja`, `kitsune`, `oni_bomber`, `wraith`) + 6 Upgraded Classics & Bosses!
    /// - Every single monster now boasts distinct Mobility (shadow-blink, backflip, spear rush, dragoon leap,
    ///   frog-hop, phase-swoop, guard stance, aerial dive) AND tactical Skills (shuriken fans, homing reflectable
    ///   foxfire, ally healing/shielding, arcing firebombs, boomerang scythes, soul-pull vortex, seismic shockwaves)!
    /// </summary>
    public class MusouEnemyController : MonoBehaviour
    {
        public string TypeId;
        public string DisplayName;
        public string EliteAffix = ""; // 狂暴 / 雷盾 / 嗜血 / 疾风
        public bool IsElite;
        public bool IsBoss;
        public bool IsRanged;
        public bool IsFlying;
        public bool IsWildPet;
        public string WildPetId;
        public bool IsBeingCaptured { get; private set; }
        public bool IsCapturable => IsWildPet && State != MEnemyState.Dead && !IsBeingCaptured && Hp <= MaxHp * 0.35f;

        public float X, Y, Vx, Vy;
        public float Facing = -1f;
        public float Hp, MaxHp, ArmorDef;
        public float BaseArmorMitigationPct { get; private set; }
        public bool HasGrievousWounds { get; private set; }
        public float Stagger = 100f, MaxStagger = 100f, BreakTimer;
        public bool IsBroken => BreakTimer > 0f;
        public float AtkDmg, MoveSpeed, AttackRange, BodyRadius, VisualHeight;
        public int ExpValue, SoulValue;

        public MEnemyState State = MEnemyState.Idle;
        public float StateTime;
        public float AttackCd;
        public int PatternIdx;
        public bool Enraged;
        public bool ReadyToDespawn { get; private set; }

        private MusouGameManager _gm;
        private Spine38SkeletonRenderer _rig;
        private float _rigScale = 0.78f;
        private Color _baseTint = Color.white;
        private float _flashTimer, _deathTimer, _seed, _telegraphTargetX;
        private float _evadeCd, _hopCd, _shieldBuffTimer, _ghostTimer, _specialDur;
        private float _captureMercyTimer;
        public float FrostTimer { get; private set; }
        public float BurnTimer { get; private set; }
        private float _burnTickTimer, _burnDps;

        public void ApplyFrost(float dur = 3.0f) { FrostTimer = Mathf.Max(FrostTimer, dur); }
        public void ApplyBurn(float dur, float dps) { BurnTimer = Mathf.Max(BurnTimer, dur); _burnDps = Mathf.Max(_burnDps, dps); }
        private bool _captureHintShown;
        private int _activeSkillId;
        private bool _specialImpactDone;
        private string _curAnim = "";
        private Transform _miniHpFill;
        private GameObject _miniBarRoot;

        public void GrantTemporaryShield(float duration) => _shieldBuffTimer = Mathf.Max(_shieldBuffTimer, duration);
        public void FreezeForCapture() { IsBeingCaptured = true; Vx = 0f; Vy = 0f; EnterState(MEnemyState.Hurt); }
        public void SetCaptureVisualScale(float mul) { if (_rig != null) _rig.UniformScale = _rigScale * mul; }
        public void ForceSetWeakenedForShowcase() { Hp = Mathf.Max(1f, MaxHp * 0.24f); _captureMercyTimer = 15f; _captureHintShown = true; }

        public void Initialize(MusouGameManager gm, StageEnemySpec spec, int stageIdx, bool isHell, int towerFloor = 0, int bossRushTier = -1, int bossRushWaveIdx = 0)
        {
            _gm = gm;
            TypeId = spec.type;
            IsElite = spec.isElite;
            IsBoss = spec.isBoss;
            X = spec.offsetX; Y = 0f; Facing = -1f;
            _seed = Random.Range(0f, 6.28f);

            bool isTower = towerFloor > 0;
            bool isBossRush = bossRushTier >= 0;
            // Piecewise curve: Acts 1-2 remain smooth for onboarding, Acts 3-9 + Hell + Endless Tower + 3-Tier Boss Rush scale aggressively!
            float[] stageHpCurve  = { 1.00f, 1.58f, 2.75f, 4.90f, 8.80f, 15.8f, 28.5f, 52.0f, 96.0f };
            float[] stageAtkCurve = { 1.00f, 1.32f, 1.80f, 2.48f, 3.45f, 4.85f, 6.90f, 9.80f, 14.2f };
            int clStage = Mathf.Clamp(stageIdx, 0, stageHpCurve.Length - 1);

            float hpScale, atkScale;
            if (isBossRush)
            {
                // Wave 0..8 escalates across the 9 Bosses; Tier 0=修罗, Tier 1=炼狱, Tier 2=鸿蒙绝境!
                float waveHp  = Mathf.Lerp(0.42f, 1.25f, bossRushWaveIdx / 8f);
                float waveAtk = Mathf.Lerp(0.58f, 1.15f, bossRushWaveIdx / 8f);
                float tierHp  = bossRushTier == 2 ? 520f : (bossRushTier == 1 ? 195f : 72f);
                float tierAtk = bossRushTier == 2 ? 32.0f : (bossRushTier == 1 ? 21.5f : 13.5f);
                hpScale = tierHp * waveHp;
                atkScale = tierAtk * waveAtk;
            }
            else if (isTower)
            {
                hpScale = 1.45f * Mathf.Pow(1.31f, Mathf.Min(towerFloor - 1, 19))
                        * (towerFloor > 20 ? Mathf.Pow(1.23f, Mathf.Min(towerFloor - 20, 60)) : 1f);
                atkScale = 1.30f * Mathf.Pow(1.18f, Mathf.Min(towerFloor - 1, 19))
                         * (towerFloor > 20 ? Mathf.Pow(1.13f, Mathf.Min(towerFloor - 20, 60)) : 1f);
            }
            else
            {
                hpScale = stageHpCurve[clStage];
                atkScale = stageAtkCurve[clStage];
            }

            float hellHp = (!isTower && !isBossRush && isHell) ? 2.65f : 1f;
            float hellAtk = (!isTower && !isBossRush && isHell) ? 1.68f : 1f;
            float hpMult = IsBoss ? 8.2f : (IsElite ? 2.85f : 1.25f);
            float dmgMult = IsBoss ? 1.72f : (IsElite ? 1.35f : 1.08f);

            string spineId = "samurai";
            string spineFolder = "Spine/Enemies";
            switch (spec.type)
            {
                // === 3 WILD SPIRIT PET BOSSES (SPIRIT PET CAPTURE REALMS!) ===
                case "wild_pet_fox":
                    IsWildPet = true; WildPetId = "pet_fox"; spineFolder = "Spine/Pets"; spineId = "pet_fox_s1";
                    DisplayName = "野生灵兽 · 炎尾小狐"; _rigScale = 0.72f; IsRanged = true; IsFlying = true;
                    MaxHp = 195f; AtkDmg = 18f; MoveSpeed = 4.6f; AttackRange = 8.2f; BodyRadius = 0.95f; VisualHeight = 3.20f; ExpValue = 65; SoulValue = 55;
                    break;
                case "wild_pet_sakura":
                    IsWildPet = true; WildPetId = "pet_sakura"; spineFolder = "Spine/Pets"; spineId = "pet_sakura_s1";
                    DisplayName = "野生灵兽 · 樱露小灵"; _rigScale = 0.72f; IsRanged = true; IsFlying = true;
                    MaxHp = 225f; AtkDmg = 20f; MoveSpeed = 4.2f; AttackRange = 8.6f; BodyRadius = 0.95f; VisualHeight = 3.25f; ExpValue = 85; SoulValue = 70;
                    break;
                case "wild_pet_thunder":
                    IsWildPet = true; WildPetId = "pet_thunder"; spineFolder = "Spine/Pets"; spineId = "pet_thunder_s1";
                    DisplayName = "野生灵兽 · 雷羽小鸮"; _rigScale = 0.74f; IsRanged = true; IsFlying = true;
                    MaxHp = 255f; AtkDmg = 23f; MoveSpeed = 4.9f; AttackRange = 8.8f; BodyRadius = 0.98f; VisualHeight = 3.30f; ExpValue = 110; SoulValue = 95;
                    break;

                // === 5 BRAND-NEW EXPANSION BIOME-NATIVE SPINE 3.8.75 MONSTERS & FINAL BOSS! ===
                case "flame_oni":
                    DisplayName = "业火大鬼 · 金棒炎魔"; spineId = "flame_oni"; _rigScale = 0.86f;
                    MaxHp = 390f; AtkDmg = 30f; MoveSpeed = 3.5f; AttackRange = 4.2f; BodyRadius = 1.15f; VisualHeight = 4.45f; ExpValue = 68; SoulValue = 48;
                    break;
                case "yukionna":
                    DisplayName = "寒霜雪女 · 冰灵巫女"; spineId = "yukionna"; _rigScale = 0.80f; IsRanged = true; IsFlying = true;
                    MaxHp = 310f; AtkDmg = 27f; MoveSpeed = 3.7f; AttackRange = 10.4f; BodyRadius = 0.92f; VisualHeight = 4.10f; ExpValue = 74; SoulValue = 54;
                    break;
                case "frost_wolf":
                    DisplayName = "极寒妖狼 · 霜牙剑灵"; spineId = "frost_wolf"; _rigScale = 0.78f;
                    MaxHp = 325f; AtkDmg = 28f; MoveSpeed = 5.4f; AttackRange = 4.6f; BodyRadius = 0.94f; VisualHeight = 3.90f; ExpValue = 66; SoulValue = 46;
                    break;
                case "thunder_guard":
                    DisplayName = "九霄雷神卫 · 雷戟天将"; spineId = "thunder_guard"; _rigScale = 0.82f;
                    MaxHp = 380f; AtkDmg = 31f; MoveSpeed = 4.7f; AttackRange = 5.4f; BodyRadius = 1.02f; VisualHeight = 4.25f; ExpValue = 88; SoulValue = 64;
                    break;
                case "demon_emperor":
                    DisplayName = "绯月妖皇 · 鬼神无惨"; spineId = "demon_emperor"; _rigScale = 0.98f; IsFlying = true;
                    MaxHp = 580f; AtkDmg = 35f; MoveSpeed = 4.8f; AttackRange = 6.2f; BodyRadius = 1.32f; VisualHeight = 5.20f; ExpValue = 280; SoulValue = 240;
                    break;

                // === 4 BRAND-NEW ORIGINAL ARTICULATED SPINE YOKAI! ===
                case "ninja":
                    DisplayName = "影流妖忍 · 疾风"; spineId = "ninja"; _rigScale = 0.76f;
                    MaxHp = 215f; AtkDmg = 22f; MoveSpeed = 5.3f; AttackRange = 4.6f; BodyRadius = 0.85f; VisualHeight = 3.70f; ExpValue = 36; SoulValue = 24;
                    break;
                case "kitsune":
                    DisplayName = "妖狐术士 · 玉藻"; spineId = "kitsune"; _rigScale = 0.78f; IsRanged = true; IsFlying = true;
                    MaxHp = 250f; AtkDmg = 24f; MoveSpeed = 3.3f; AttackRange = 10.2f; BodyRadius = 0.90f; VisualHeight = 4.05f; ExpValue = 44; SoulValue = 30;
                    break;
                case "oni_bomber":
                    DisplayName = "爆炎火童 · 赤鬼"; spineId = "oni_bomber"; _rigScale = 0.74f; IsRanged = true;
                    MaxHp = 235f; AtkDmg = 25f; MoveSpeed = 4.6f; AttackRange = 8.4f; BodyRadius = 0.88f; VisualHeight = 3.45f; ExpValue = 38; SoulValue = 26;
                    break;
                case "wraith":
                    DisplayName = "幽冥镰灵 · 噬魂"; spineId = "wraith"; _rigScale = 0.80f; IsFlying = true;
                    MaxHp = 310f; AtkDmg = 27f; MoveSpeed = 4.4f; AttackRange = 5.8f; BodyRadius = 0.98f; VisualHeight = 4.20f; ExpValue = 48; SoulValue = 32;
                    break;

                // === 6 UPGRADED CLASSICS & STAGE BOSSES! ===
                case "archer":
                    DisplayName = "斗笠妖弓"; spineId = "archer"; _rigScale = 0.75f; IsRanged = true;
                    MaxHp = 195f; AtkDmg = 19f; MoveSpeed = 3.0f; AttackRange = 9.4f; BodyRadius = 0.85f; VisualHeight = 3.65f; ExpValue = 28; SoulValue = 18;
                    break;
                case "onmyoji":
                    DisplayName = "怨灵阴阳师"; spineId = "archer"; _rigScale = 0.79f; IsRanged = true; IsFlying = true;
                    _baseTint = new Color(0.78f, 0.94f, 1.18f, 1f);
                    MaxHp = 260f; AtkDmg = 24f; MoveSpeed = 2.9f; AttackRange = 9.8f; BodyRadius = 0.90f; VisualHeight = 3.85f; ExpValue = 40; SoulValue = 26;
                    break;
                case "lancer":
                    DisplayName = "绯枪妖兵"; spineId = "lancer"; _rigScale = 0.80f;
                    MaxHp = 290f; AtkDmg = 24f; MoveSpeed = 4.2f; AttackRange = 4.4f; BodyRadius = 0.95f; VisualHeight = 3.95f; ExpValue = 36; SoulValue = 22;
                    break;
                case "brute":
                    DisplayName = "鬼面重甲"; spineId = "brute"; _rigScale = 0.86f;
                    _baseTint = new Color(1.14f, 1.10f, 1.12f, 1f);
                    MaxHp = 420f; AtkDmg = 31f; MoveSpeed = 2.8f; AttackRange = 3.6f; BodyRadius = 1.15f; VisualHeight = 4.45f; ExpValue = 50; SoulValue = 32;
                    break;
                case "elite_ronin":
                    DisplayName = "赤甲鬼武者"; spineId = "samurai"; _rigScale = 0.86f;
                    _baseTint = new Color(1.16f, 0.78f, 0.84f, 1f);
                    MaxHp = 335f; AtkDmg = 25f; MoveSpeed = 4.3f; AttackRange = 3.6f; BodyRadius = 1.0f; VisualHeight = 4.20f; ExpValue = 55; SoulValue = 36;
                    break;
                case "boss_tengu":
                    DisplayName = "鬼火天狗 · 雷鸣"; spineId = "boss_tengu"; _rigScale = 0.94f; IsRanged = true; IsFlying = true;
                    MaxHp = 445f; AtkDmg = 28f; MoveSpeed = 4.4f; AttackRange = 9.6f; BodyRadius = 1.25f; VisualHeight = 4.95f; ExpValue = 120; SoulValue = 90;
                    break;
                case "boss_well":
                    DisplayName = "冥渊鬼武者 · 骸炎"; spineId = "brute"; _rigScale = 1.00f;
                    _baseTint = new Color(1.16f, 0.74f, 0.88f, 1f);
                    MaxHp = 510f; AtkDmg = 32f; MoveSpeed = 3.8f; AttackRange = 4.4f; BodyRadius = 1.32f; VisualHeight = 5.15f; ExpValue = 140; SoulValue = 110;
                    break;
                case "boss_ronin":
                    DisplayName = "绯樱剑鬼 · 胧月"; spineId = "boss_ronin"; _rigScale = 1.00f;
                    MaxHp = 540f; AtkDmg = 33f; MoveSpeed = 5.0f; AttackRange = 5.2f; BodyRadius = 1.28f; VisualHeight = 5.20f; ExpValue = 220; SoulValue = 180;
                    break;
                default:
                    DisplayName = "影武者浪人"; spineId = "samurai"; _rigScale = 0.78f;
                    _baseTint = new Color(1.18f, 1.14f, 1.22f, 1f);
                    MaxHp = 230f; AtkDmg = 20f; MoveSpeed = 3.7f; AttackRange = 3.4f; BodyRadius = 0.92f; VisualHeight = 3.85f; ExpValue = 26; SoulValue = 16;
                    break;
            }

            if (!string.IsNullOrEmpty(spec.customName)) DisplayName = spec.customName;
            if (IsBoss && _rigScale < 0.92f) _rigScale *= 1.14f;
            if (IsElite) _rigScale *= 1.07f;

            // Roll Tactical Elite Monster Affixes (狂暴 / 雷盾 / 嗜血 / 疾风)!
            if (IsElite && !IsBoss && !IsWildPet)
            {
                string[] affs = { "狂暴", "雷盾", "嗜血", "疾风" };
                EliteAffix = affs[Random.Range(0, affs.Length)];
                DisplayName = $"【{EliteAffix}】{DisplayName}";
                if (EliteAffix == "狂暴") { AtkDmg *= 1.24f; _baseTint = new Color(1.22f, 0.78f, 0.82f, 1f); }
                else if (EliteAffix == "雷盾") { _shieldBuffTimer = 5.0f; _baseTint = new Color(0.84f, 1.12f, 1.25f, 1f); }
                else if (EliteAffix == "嗜血") { _baseTint = new Color(1.18f, 0.72f, 0.88f, 1f); }
                else if (EliteAffix == "疾风") { MoveSpeed *= 1.32f; _baseTint = new Color(0.86f, 1.22f, 1.04f, 1f); }
            }

            MaxHp = Mathf.Round(MaxHp * hpScale * hellHp * hpMult);
            Hp = MaxHp;
            MaxStagger = IsBoss ? (110f + clStage * 28f + (isTower ? towerFloor * 12f : 0f) + (isBossRush ? 140f + bossRushTier * 110f : 0f) + (isHell ? 45f : 0f)) : 0f;
            Stagger = MaxStagger; BreakTimer = 0f;
            AtkDmg = Mathf.Round(AtkDmg * atkScale * hellAtk * dmgMult);

            // Real Percentage Monster Armor (makes 破甲穿透% & 红莲业火 true damage vital on mid/late Bosses!)
            float baseArm;
            if (isBossRush) baseArm = bossRushTier == 2 ? 0.68f : (bossRushTier == 1 ? 0.58f : 0.45f);
            else if (isTower) baseArm = Mathf.Clamp(0.14f + towerFloor * 0.022f + (IsBoss ? 0.08f : 0f), 0.14f, 0.68f);
            else baseArm = Mathf.Clamp(0.05f + clStage * 0.056f + (IsBoss ? 0.08f : (IsElite ? 0.04f : 0f)) + (isHell ? 0.09f : 0f), 0.05f, 0.65f);
            if (IsWildPet) baseArm = 0.08f;
            BaseArmorMitigationPct = baseArm;
            ArmorDef = Mathf.Round(baseArm * 100f);
            HasGrievousWounds = !IsWildPet && (isHell || isBossRush || (isTower && towerFloor >= 6));

            float expRwScale = (1f + clStage * 0.48f + (isTower ? towerFloor * 0.30f : 0f) + (isBossRush ? 1.5f + bossRushTier * 1.2f : 0f)) * (isHell ? 1.50f : 1f);
            float soulRwScale = (0.40f + clStage * 0.14f + (isTower ? towerFloor * 0.08f : 0f) + (isBossRush ? 0.50f + bossRushTier * 0.35f : 0f)) * (isHell ? 1.35f : 1f);
            ExpValue = Mathf.RoundToInt(ExpValue * expRwScale * (IsBoss ? 3.5f : (IsElite ? 1.8f : 1f)));
            SoulValue = Mathf.Max(4, Mathf.RoundToInt(SoulValue * soulRwScale * (IsBoss ? 3.2f : (IsElite ? 1.6f : 1f))));
            AttackCd = Random.Range(0.35f, 0.80f);
            _evadeCd = Random.Range(0.8f, 1.6f);
            _hopCd = Random.Range(0.7f, 1.4f);

            var rigGo = new GameObject($"Spine_{spineId}");
            rigGo.transform.SetParent(transform, false);
            _rig = rigGo.AddComponent<Spine38SkeletonRenderer>();
            _rig.InitializeFromResources($"{spineFolder}/{spineId}_json", $"{spineFolder}/{spineId}_atlas", $"{spineFolder}/{spineId}",
                sortingOrder: IsBoss ? 24 : 21, initialSkins: new[] { "default" });
            _rig.UniformScale = _rigScale;
            _rig.FacingSign = -1f;
            _rig.GlobalTint = _baseTint;
            PlayAnim("idle", true, 0f, Random.Range(0f, 0.5f));
            _rig.StepAnimation(0.001f);

            var shGo = new GameObject("Shadow");
            shGo.transform.SetParent(transform, false);
            shGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            shGo.transform.localScale = new Vector3(IsBoss ? 1.15f : 0.78f, IsBoss ? 0.90f : 0.70f, 1f);
            var shSr = shGo.AddComponent<SpriteRenderer>();
            shSr.sprite = gm.Visuals.LoadSprite("Art/VFX/vfx_ground_shadow") ?? MusouGameManager.WhitePixel;
            shSr.color = new Color(1f, 1f, 1f, 0.85f); shSr.sortingOrder = 19;

            if (IsBoss || IsElite || TypeId == "kitsune" || TypeId == "wraith" || TypeId == "yukionna" || TypeId == "flame_oni" || TypeId == "thunder_guard" || TypeId == "demon_emperor")
            {
                Color aCol = (TypeId == "boss_tengu" || TypeId == "wraith" || TypeId == "yukionna" || TypeId == "thunder_guard") ? new Color(0.32f, 0.92f, 1f)
                           : TypeId == "flame_oni" ? new Color(1.0f, 0.45f, 0.14f)
                           : TypeId == "kitsune" ? new Color(1f, 0.52f, 0.76f)
                           : new Color(1f, 0.22f, 0.36f);
                gm.Visuals.AddPointLight2D(transform, new Vector3(0f, 2.2f, 0f), aCol, IsBoss ? 1.25f : 0.65f, IsBoss ? 5.8f : 3.8f, 0.16f);
            }

            if (!IsBoss) BuildMiniHpBar();
            SyncVisuals(0.001f);
        }

        private void BuildMiniHpBar()
        {
            _miniBarRoot = new GameObject("MiniHp");
            _miniBarRoot.transform.SetParent(transform, false);
            _miniBarRoot.transform.localPosition = new Vector3(0f, VisualHeight + 0.30f, 0f);
            var bg = new GameObject("Bg"); bg.transform.SetParent(_miniBarRoot.transform, false);
            var bsr = bg.AddComponent<SpriteRenderer>(); bsr.sprite = MusouGameManager.WhitePixel;
            bsr.color = new Color(0.06f, 0.04f, 0.10f, 0.88f); bsr.sortingOrder = 44;
            bg.transform.localScale = new Vector3(1.66f, 0.16f, 1f);

            var fl = new GameObject("Fill"); fl.transform.SetParent(_miniBarRoot.transform, false);
            var fsr = fl.AddComponent<SpriteRenderer>(); fsr.sprite = MusouGameManager.WhitePixel;
            fsr.color = IsElite ? new Color(1f, 0.65f, 0.20f, 1f) : new Color(0.94f, 0.22f, 0.38f, 1f);
            fsr.sortingOrder = 45; fl.transform.localScale = new Vector3(1.60f, 0.10f, 1f);
            _miniHpFill = fl.transform;
        }

        private void PlayAnim(string name, bool loop, float mix = 0.08f, float t = 0f)
        {
            if (_rig == null || !_rig.HasAnimation(name)) return;
            if (_curAnim == name && loop) return;
            _curAnim = name;
            _rig.SetAnimation(name, loop, mix, t);
        }

        private void CalloutSkill(string label, Color col)
        {
            _gm.HUD.SpawnFloatText(new Vector3(X, Y + VisualHeight + 0.35f, 0f), label, col, IsBoss ? 24 : 19);
        }

        public void StepAI(float dt, MusouPlayerController hero)
        {
            if (IsBeingCaptured)
            {
                if (_rig != null) { _rig.GlobalTint = new Color(1.38f, 1.18f, 0.55f, 1f); _rig.StepAnimation(dt); }
                return;
            }
            if (State == MEnemyState.Dead)
            {
                _deathTimer += dt;
                if (_flashTimer > 0f) _flashTimer = Mathf.Max(0f, _flashTimer - dt);
                X += Vx * dt; Vx = Mathf.Lerp(Vx, 0f, dt * 7f);
                if (Y > 0.01f || Vy > 0f) { Vy -= 26f * dt; Y = Mathf.Max(0f, Y + Vy * dt); }
                SyncVisuals(dt);
                if (_deathTimer >= 0.60f) ReadyToDespawn = true;
                return;
            }

            if (FrostTimer > 0f) { FrostTimer = Mathf.Max(0f, FrostTimer - dt); dt *= 0.65f; }
            if (BurnTimer > 0f)
            {
                BurnTimer = Mathf.Max(0f, BurnTimer - dt);
                _burnTickTimer -= dt;
                if (_burnTickTimer <= 0f)
                {
                    _burnTickTimer = 0.50f;
                    float bDmg = Mathf.Max(2f, _burnDps * 0.50f);
                    Hp -= bDmg;
                    _gm.Visuals.SpawnSparkBurst(new Vector3(X, Y + 1.6f, 0f), new Color(2.6f, 0.72f, 0.18f), 6, 4.5f, 0.24f);
                    _gm.HUD.SpawnFloatText(new Vector3(X + Random.Range(-0.35f, 0.35f), Y + VisualHeight * 0.65f, 0f), $"业火 -{Mathf.RoundToInt(bDmg)}", new Color(1.00f, 0.54f, 0.18f), 19);
                    if (IsWildPet && _captureMercyTimer > 0f && Hp <= 1f) Hp = 1f;
                    if (Hp <= 0f)
                    {
                        Hp = 0f; _deathTimer = 0f; BreakTimer = 0f;
                        if (_miniBarRoot != null) _miniBarRoot.SetActive(false);
                        EnterState(MEnemyState.Dead);
                        _gm.OnEnemyKilled(this);
                        return;
                    }
                }
            }
            StateTime += dt;
            if (_flashTimer > 0f) _flashTimer = Mathf.Max(0f, _flashTimer - dt);
            if (_shieldBuffTimer > 0f) _shieldBuffTimer = Mathf.Max(0f, _shieldBuffTimer - dt);
            if (_captureMercyTimer > 0f) _captureMercyTimer = Mathf.Max(0f, _captureMercyTimer - dt);
            if (AttackCd > 0f) AttackCd = Mathf.Max(0f, AttackCd - dt);
            if (_evadeCd > 0f) _evadeCd = Mathf.Max(0f, _evadeCd - dt);
            if (_hopCd > 0f) _hopCd = Mathf.Max(0f, _hopCd - dt);

            if (IsBoss && !IsWildPet && !Enraged && Hp <= MaxHp * 0.55f)
            {
                Enraged = true;
                HasGrievousWounds = true;
                _gm.Sfx.Play("kanji");
                _gm.HUD.ShowCenterBanner($"{DisplayName} · 妖气暴走！", "攻速飙升 · 开启【妖气重伤】压制 45% 吸血，注意走位与 [L] 见切！");
                _gm.Visuals.PulseImpact(0.75f, 1.2f);
            }

            // Vertical kinematics (flying hover vs active aerial leaps/dives!)
            bool inAerialSkill = (State == MEnemyState.Special && (_activeSkillId == 102 || _activeSkillId == 104 || _activeSkillId == 108 || _activeSkillId == 110));
            if (IsFlying && !inAerialSkill)
            {
                float hoverBase = TypeId == "boss_tengu" ? 1.05f : (TypeId == "wraith" ? 0.65f : 0.45f);
                float hover = hoverBase + Mathf.Sin(Time.time * 2.8f + _seed) * 0.28f;
                Y = Mathf.Lerp(Y, hover, dt * 4f);
            }
            else if (Y > 0.01f || Vy > 0f || inAerialSkill)
            {
                if (!IsFlying) Vy -= 28f * dt;
                Y += Vy * dt;
                if (Y < 0f) { Y = 0f; Vy = 0f; }
            }

            float drag = (State == MEnemyState.Special) ? 1.8f : 7.5f;
            X += Vx * dt; Vx = Mathf.Lerp(Vx, 0f, dt * drag);
            X = Mathf.Clamp(X, _gm.ActiveMinX + 0.6f, _gm.ActiveMaxX - 0.6f);

            float dx = hero.X - X; float dist = Mathf.Abs(dx);

            if (State == MEnemyState.Stunned)
            {
                BreakTimer -= dt;
                if (BreakTimer <= 0f) { BreakTimer = 0f; Stagger = MaxStagger; EnterState(MEnemyState.Idle); }
            }
            else if (State == MEnemyState.Hurt)
            {
                if (StateTime >= 0.24f) EnterState(MEnemyState.Idle);
            }
            else if (State == MEnemyState.Guard)
            {
                if (dist > 0.15f) Facing = dx >= 0f ? 1f : -1f;
                if (StateTime >= 0.92f) { AttackCd = 0.45f; EnterState(MEnemyState.Idle); }
            }
            else if (State == MEnemyState.Special)
            {
                StepActiveSpecial(dt, hero);
            }
            else if (State == MEnemyState.Recover)
            {
                if (StateTime >= (Enraged ? 0.20f : 0.32f)) EnterState(MEnemyState.Idle);
            }
            else if (State == MEnemyState.Windup)
            {
                float wd = GetWindupDuration();
                // Wraith Soul-Pull Vortex actively tugs Yukine during windup!
                if (TypeId == "wraith" && PatternIdx == 2)
                    _gm.PullHeroToward(X, 4.4f, dt);

                if (StateTime >= wd) { ExecutePattern(hero); }
            }
            else if (State == MEnemyState.Attack)
            {
                if (StateTime >= 0.28f)
                {
                    AttackCd = IsBoss ? (Enraged ? 0.50f : 0.74f) : (TypeId == "ninja" ? 0.62f : 0.85f);
                    EnterState(MEnemyState.Recover);
                }
            }
            else
            {
                if (dist > 0.15f) Facing = dx >= 0f ? 1f : -1f;

                // Reactive Evasive Mobility for Ranged / Agile Archetypes when Hero crowds them!
                if (_evadeCd <= 0f && hero.Action != HeroAction.Death)
                {
                    if (TypeId == "archer" && dist < 4.2f)
                    {
                        TriggerArcherBackhop(hero);
                        SyncVisuals(dt);
                        return;
                    }
                    if (TypeId == "kitsune" && dist < 4.4f)
                    {
                        TriggerKitsunePhantomWarp(hero);
                        SyncVisuals(dt);
                        return;
                    }
                    if (TypeId == "yukionna" && dist < 4.5f)
                    {
                        TriggerYukionnaIceBlink(hero);
                        SyncVisuals(dt);
                        return;
                    }
                    if (TypeId == "onmyoji" && dist < 4.0f)
                    {
                        TriggerOnmyojiBlink(hero);
                        SyncVisuals(dt);
                        return;
                    }
                }

                // Erratic Frog-Hop Mobility for Oni Bomber while repositioning!
                if (TypeId == "oni_bomber" && Y <= 0.05f && _hopCd <= 0f && dist > 3.2f && dist < 11f)
                {
                    _hopCd = Random.Range(1.4f, 2.2f);
                    float hopDir = dist < 5.0f ? -Facing : Facing;
                    Vy = 11.2f; Vx = hopDir * 7.8f;
                    _gm.Sfx.Play("jump", 0.55f);
                }

                if (dist <= AttackRange && AttackCd <= 0f && hero.Action != HeroAction.Death)
                {
                    PatternIdx = (PatternIdx + 1) % 3;
                    // Oni Bomber low-HP Kamikaze override!
                    if (TypeId == "oni_bomber" && Hp <= MaxHp * 0.42f && Random.value < 0.60f) PatternIdx = 2;

                    // Samurai / Elite Ronin Guard Stance chance on Pattern 2!
                    if ((TypeId == "samurai" || TypeId == "elite_ronin") && !IsBoss && PatternIdx == 2 && dist < 4.0f)
                    {
                        EnterState(MEnemyState.Guard);
                        CalloutSkill("残心格挡!", new Color(1.0f, 0.86f, 0.36f));
                        _gm.Sfx.Play("glint", 0.65f);
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X + Facing * 0.7f, Y + 1.8f, 0f), 0.12f, 0.26f, 0.40f, new Color(1.8f, 1.4f, 0.45f, 0.82f), 110f, order: 26);
                    }
                    else
                    {
                        EnterState(MEnemyState.Windup);
                        SpawnAttackTelegraph(hero);
                    }
                }
                else if (dist > AttackRange * 0.78f && hero.Action != HeroAction.Death)
                {
                    if (State != MEnemyState.Move) EnterState(MEnemyState.Move);
                    float dir = dx >= 0f ? 1f : -1f;
                    if (IsRanged && dist < 4.2f) dir = -dir;
                    X += dir * MoveSpeed * (Enraged ? 1.25f : 1f) * dt;
                }
                else if (State != MEnemyState.Idle) EnterState(MEnemyState.Idle);
            }

            SyncVisuals(dt);
        }

        private float GetWindupDuration()
        {
            if (IsBoss && PatternIdx >= 1) return Enraged ? 0.44f : 0.54f;
            if (TypeId == "lancer" && PatternIdx >= 1) return 0.48f;
            if (TypeId == "brute" && PatternIdx >= 1) return 0.52f;
            if (TypeId == "wraith" && PatternIdx == 2) return 0.52f;
            if (TypeId == "ninja" && PatternIdx == 1) return 0.34f;
            if (TypeId == "oni_bomber" && PatternIdx == 2) return 0.46f;
            if (TypeId == "onmyoji" && PatternIdx == 2) return 0.54f;
            return IsBoss ? (Enraged ? 0.32f : 0.40f) : 0.38f;
        }

        private void SpawnAttackTelegraph(MusouPlayerController hero)
        {
            _telegraphTargetX = hero.X;
            bool majorTel = false;

            if (TypeId == "ninja")
            {
                if (PatternIdx == 1)
                {
                    CalloutSkill("影遁背刺!", new Color(0.76f, 0.48f, 1.0f));
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.6f, 0f), 0.14f, 0.34f, 0.32f, new Color(1.2f, 0.38f, 2.0f, 0.78f), 180f, order: 18);
                }
                else if (PatternIdx == 0)
                {
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 2.4f, 0.06f, 0f), 4.8f, 0.34f, 0.36f, new Color(0.85f, 0.22f, 1.0f, 0.72f));
                }
            }
            else if (TypeId == "kitsune")
            {
                if (PatternIdx == 1)
                {
                    CalloutSkill("妖灵治愈阵!", new Color(0.45f, 0.98f, 0.68f));
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.6f, 0f), 0.16f, 0.38f, 0.45f, new Color(0.38f, 1.8f, 1.0f, 0.78f), 120f, order: 18);
                }
            }
            else if (TypeId == "oni_bomber" && PatternIdx == 2)
            {
                CalloutSkill("自爆突袭!!", new Color(1.0f, 0.42f, 0.18f));
                _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 3.0f, 0.08f, 0f), 6.0f, 0.42f, 0.46f, new Color(1.0f, 0.30f, 0.12f, 0.85f));
                majorTel = true;
            }
            else if (TypeId == "wraith")
            {
                if (PatternIdx == 0)
                {
                    CalloutSkill("幽魂俯冲!", new Color(0.42f, 0.92f, 1.0f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 3.2f, 0.08f, 0f), 6.4f, 0.40f, 0.40f, new Color(0.32f, 0.86f, 1.0f, 0.78f));
                }
                else if (PatternIdx == 2)
                {
                    CalloutSkill("噬魂引力!", new Color(0.76f, 0.48f, 1.0f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 2.1f, 0.08f, 0f), 4.6f, 0.46f, 0.52f, new Color(0.88f, 0.18f, 0.92f, 0.85f));
                    majorTel = true;
                }
            }
            else if (TypeId == "lancer")
            {
                if (PatternIdx == 1)
                {
                    CalloutSkill("绯枪冲锋!", new Color(1.0f, 0.36f, 0.46f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 3.8f, 0.08f, 0f), 7.6f, 0.42f, 0.48f, new Color(1.0f, 0.16f, 0.28f, 0.85f));
                    majorTel = true;
                }
                else if (PatternIdx == 2)
                {
                    CalloutSkill("龙骑落枪!", new Color(1.0f, 0.52f, 0.32f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(_telegraphTargetX, 0.08f, 0f), 3.4f, 0.44f, 0.82f, new Color(1.0f, 0.20f, 0.24f, 0.85f));
                    majorTel = true;
                }
            }
            else if (TypeId == "brute" || TypeId == "boss_well")
            {
                if (PatternIdx == 1)
                {
                    CalloutSkill("铁壁冲撞!", new Color(1.0f, 0.58f, 0.24f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 3.4f, 0.08f, 0f), 6.8f, 0.46f, 0.52f, new Color(1.0f, 0.22f, 0.18f, 0.85f));
                    majorTel = true;
                }
                else if (PatternIdx == 2)
                {
                    CalloutSkill("碎地震荡波!", new Color(1.0f, 0.32f, 0.38f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(X, 0.08f, 0f), IsBoss ? 11.0f : 7.8f, 0.50f, 0.72f, new Color(1.0f, 0.16f, 0.24f, 0.88f));
                    majorTel = true;
                }
            }
            else if (TypeId == "samurai" || TypeId == "elite_ronin")
            {
                if (PatternIdx == 1)
                {
                    CalloutSkill("居合突进!", new Color(1.0f, 0.78f, 0.34f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 3.0f, 0.07f, 0f), 6.0f, 0.36f, 0.40f, new Color(1.0f, 0.22f, 0.36f, 0.78f));
                    majorTel = true;
                }
            }
            else if (TypeId == "archer" && PatternIdx == 2)
            {
                CalloutSkill("贯日狙击!", new Color(1.0f, 0.38f, 0.46f));
                _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 5.0f, 0.10f, 0f), 10.0f, 0.26f, 0.46f, new Color(1.0f, 0.18f, 0.28f, 0.78f));
            }
            else if (TypeId == "onmyoji" && PatternIdx == 2)
            {
                CalloutSkill("五芒天雷!", new Color(0.45f, 0.92f, 1.0f));
                _gm.Visuals.SpawnGroundTelegraph(new Vector3(_telegraphTargetX, 0.08f, 0f), 2.8f, 0.42f, 0.54f, new Color(1.0f, 0.16f, 0.28f, 0.86f));
                majorTel = true;
            }
            else if (TypeId == "boss_tengu")
            {
                if (PatternIdx == 1)
                {
                    CalloutSkill("高空雷霆俯冲!", new Color(0.42f, 0.92f, 1.0f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 4.5f, 0.08f, 0f), 9.4f, 0.48f, 0.54f, new Color(0.30f, 0.86f, 1.0f, 0.88f));
                    majorTel = true;
                }
                else if (PatternIdx == 2)
                {
                    CalloutSkill("九天雷罚阵!", new Color(0.42f, 0.92f, 1.0f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(_telegraphTargetX, 0.08f, 0f), 3.3f, 0.46f, 0.54f, new Color(1.0f, 0.16f, 0.28f, 0.88f));
                    if (Enraged)
                    {
                        _gm.Visuals.SpawnGroundTelegraph(new Vector3(_telegraphTargetX - 2.6f, 0.08f, 0f), 2.3f, 0.42f, 0.54f, new Color(1.0f, 0.16f, 0.28f, 0.82f));
                        _gm.Visuals.SpawnGroundTelegraph(new Vector3(_telegraphTargetX + 2.6f, 0.08f, 0f), 2.3f, 0.42f, 0.54f, new Color(1.0f, 0.16f, 0.28f, 0.82f));
                    }
                    majorTel = true;
                }
            }
            else if (TypeId == "boss_ronin")
            {
                if (PatternIdx == 0)
                {
                    CalloutSkill("瞬狱影杀!", new Color(1.0f, 0.42f, 0.65f));
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.8f, 0f), 0.18f, 0.42f, 0.38f, new Color(1.8f, 0.28f, 0.48f, 0.78f), 180f, order: 18);
                }
                else if (PatternIdx == 1)
                {
                    CalloutSkill("绯月跨屏居合!", new Color(1.0f, 0.28f, 0.46f));
                    _gm.Visuals.SpawnGroundTelegraph(new Vector3(X + Facing * 4.8f, 0.08f, 0f), 9.6f, 0.48f, 0.54f, new Color(1.0f, 0.16f, 0.32f, 0.90f));
                    majorTel = true;
                }
                else
                {
                    CalloutSkill("空蝉绯月剑雨!", new Color(1.0f, 0.62f, 0.88f));
                    majorTel = true;
                }
            }

            if (majorTel) _gm.Sfx.Play("telegraph", 0.68f);
        }

        private void EnterState(MEnemyState s)
        {
            State = s; StateTime = 0f;
            switch (s)
            {
                case MEnemyState.Idle:    PlayAnim("idle", true, 0.10f); break;
                case MEnemyState.Move:    PlayAnim("walk", true, 0.08f); break;
                case MEnemyState.Windup:  _curAnim = ""; PlayAnim("windup", false, 0.06f); break;
                case MEnemyState.Attack:  _curAnim = ""; PlayAnim(PatternIdx == 2 ? "attack_heavy" : "attack", false, 0.04f); break;
                case MEnemyState.Special: _curAnim = ""; PlayAnim("attack_heavy", false, 0.04f); break;
                case MEnemyState.Guard:   _curAnim = ""; PlayAnim("windup", false, 0.05f); break;
                case MEnemyState.Recover: PlayAnim("idle", true, 0.12f); break;
                case MEnemyState.Hurt:    _curAnim = ""; PlayAnim("hurt", false, 0.04f); break;
                case MEnemyState.Stunned: _curAnim = ""; PlayAnim("hurt", true, 0.06f); break;
                case MEnemyState.Dead:    _curAnim = ""; PlayAnim("death", false, 0.05f); break;
            }
        }

        // =========================================================================
        // REACTIVE EVASIVE MOBILITY MOVES (BACKHOP / PHANTOM WARP / BLINK!)
        // =========================================================================
        private void TriggerArcherBackhop(MusouPlayerController hero)
        {
            _evadeCd = 3.2f;
            Facing = hero.X >= X ? 1f : -1f;
            Vy = 9.0f; Vx = -Facing * 10.6f;
            CalloutSkill("撤步跳射!", new Color(1.0f, 0.68f, 0.56f));
            _gm.Sfx.Play("jump", 0.62f);
            _gm.SpawnEnemyProjectile(X + Facing * 0.8f, Y + 2.2f, Facing * 11.5f, -3.2f, AtkDmg * 0.90f,
                "Art/VFX/vfx_arrow_crimson", new Color(2.5f, 0.50f, 0.62f, 1f), 0.44f);
            EnterState(MEnemyState.Recover);
        }

        private void TriggerKitsunePhantomWarp(MusouPlayerController hero)
        {
            _evadeCd = 4.2f;
            float oldX = X;
            CalloutSkill("幻影折跃!", new Color(1.0f, 0.58f, 0.84f));
            _gm.Sfx.Play("dash", 0.70f);
            _gm.Visuals.SpawnSpineGhost(_rig, new Color(2.4f, 0.65f, 1.15f, 0.95f), 0.32f);
            // Leave an explosive foxfire decoy bomb where she stood!
            _gm.SpawnDelayedGroundBlast(oldX, 2.15f, 0.62f, AtkDmg * 1.10f, new Color(2.8f, 0.65f, 1.05f, 1f));
            // Blink away to safe casting distance!
            float away = (X < (_gm.ActiveMinX + _gm.ActiveMaxX) * 0.5f) ? 6.2f : -6.2f;
            X = Mathf.Clamp(X + away, _gm.ActiveMinX + 1.2f, _gm.ActiveMaxX - 1.2f);
            Facing = hero.X >= X ? 1f : -1f;
            _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.6f, 0f), 0.14f, 0.34f, 0.35f, new Color(1.8f, 0.48f, 1.0f, 0.78f), 140f, order: 18);
            EnterState(MEnemyState.Recover);
        }

        private void TriggerYukionnaIceBlink(MusouPlayerController hero)
        {
            _evadeCd = 4.0f;
            float oldX = X;
            CalloutSkill("冰雾闪现!", new Color(0.55f, 0.94f, 1.0f));
            _gm.Sfx.Play("dash", 0.72f);
            _gm.Visuals.SpawnSpineGhost(_rig, new Color(0.55f, 2.2f, 3.0f, 0.92f), 0.34f);
            _gm.SpawnDelayedGroundBlast(oldX, 2.25f, 0.58f, AtkDmg * 1.10f, new Color(0.55f, 2.4f, 3.2f, 1f));
            float away = (X < (_gm.ActiveMinX + _gm.ActiveMaxX) * 0.5f) ? 6.4f : -6.4f;
            X = Mathf.Clamp(X + away, _gm.ActiveMinX + 1.2f, _gm.ActiveMaxX - 1.2f);
            Facing = hero.X >= X ? 1f : -1f;
            _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.6f, 0f), 0.14f, 0.36f, 0.35f, new Color(0.45f, 2.1f, 3.0f, 0.80f), 140f, order: 18);
            EnterState(MEnemyState.Recover);
        }

        private void TriggerOnmyojiBlink(MusouPlayerController hero)
        {
            _evadeCd = 4.5f;
            CalloutSkill("灵符瞬移!", new Color(0.45f, 0.92f, 1.0f));
            _gm.Sfx.Play("dash", 0.65f);
            _gm.Visuals.SpawnSpineGhost(_rig, new Color(0.45f, 2.2f, 2.8f, 0.9f), 0.28f);
            float away = (X < (_gm.ActiveMinX + _gm.ActiveMaxX) * 0.5f) ? 6.0f : -6.0f;
            X = Mathf.Clamp(X + away, _gm.ActiveMinX + 1.2f, _gm.ActiveMaxX - 1.2f);
            Facing = hero.X >= X ? 1f : -1f;
            _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.6f, 0f), 0.14f, 0.34f, 0.32f, new Color(0.38f, 1.7f, 2.2f, 0.78f), 140f, order: 18);
            EnterState(MEnemyState.Recover);
        }

        // =========================================================================
        // PATTERN EXECUTION — EVERY MONSTER HAS SIGNATURE SKILLS & MOBILITY!
        // =========================================================================
        private void ExecutePattern(MusouPlayerController hero)
        {
            bool flipL = Facing < 0f;

            // --- 0. WILD SPIRIT PET BOSSES (SPIRIT PET CAPTURE REALMS!) ---
            if (IsWildPet)
            {
                if (WildPetId == "pet_fox")
                {
                    if (PatternIdx == 1) { StartSpecial(106, 0.42f); return; }
                    if (PatternIdx == 2)
                    {
                        CalloutSkill("野狐炼狱火!", new Color(1.0f, 0.55f, 0.22f));
                        EnterState(MEnemyState.Attack);
                        _gm.Sfx.Play("pet_cast", 0.78f);
                        _gm.SpawnDelayedGroundBlast(hero.X, 2.0f, 0.68f, AtkDmg * 1.10f, new Color(2.8f, 0.72f, 0.24f, 1f));
                        _gm.SpawnDelayedGroundBlast(hero.X + Facing * 2.5f, 1.8f, 0.85f, AtkDmg * 0.95f, new Color(2.8f, 0.72f, 0.24f, 1f));
                        return;
                    }
                    CalloutSkill("狐火连弹!", new Color(1.0f, 0.62f, 0.28f));
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("pet_cast", 0.74f);
                    for (int k = -1; k <= 1; k++)
                        _gm.SpawnEnemyProjectile(X + Facing * 0.8f, Y + 1.55f, Facing * 9.5f, k * 2.1f, AtkDmg * 0.80f,
                            "Art/VFX/vfx_wave_crimson", new Color(2.8f, 0.82f, 0.28f, 1f), scale: 0.48f, homing: k == 0, reflectable: true, owner: this);
                    return;
                }
                if (WildPetId == "pet_sakura")
                {
                    if (PatternIdx == 1 && !IsCapturable)
                    {
                        CalloutSkill("樱露甘霖!", new Color(0.45f, 0.98f, 0.72f));
                        EnterState(MEnemyState.Attack);
                        Hp = Mathf.Min(MaxHp, Hp + MaxHp * 0.08f);
                        _gm.Sfx.Play("heal", 0.70f);
                        _gm.Visuals.SpawnSparkBurst(new Vector3(X, Y + 1.5f, 0f), new Color(0.45f, 1.0f, 0.72f) * 2.2f, 18, 6.5f, 0.42f);
                        return;
                    }
                    CalloutSkill("花舞灵针!", new Color(1.0f, 0.68f, 0.88f));
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("pet_cast", 0.72f);
                    for (int k = -1; k <= 2; k++)
                        _gm.SpawnEnemyProjectile(X + Facing * 0.8f, Y + 1.55f, Facing * 10.2f, (k - 0.5f) * 1.9f, AtkDmg * 0.76f,
                            "Art/VFX/vfx_wave_sakura", new Color(1.5f, 2.5f, 1.9f, 1f), scale: 0.46f, reflectable: true, owner: this);
                    return;
                }
                // Wild Thunder Owl
                if (PatternIdx == 1) { StartSpecial(108, 0.44f); return; }
                if (PatternIdx == 2)
                {
                    CalloutSkill("九霄落雷!", new Color(0.42f, 0.92f, 1.0f));
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("thunder", 0.78f);
                    _gm.SpawnDelayedGroundBlast(hero.X, 2.2f, 0.65f, AtkDmg * 1.15f, new Color(0.52f, 2.4f, 3.0f, 1f));
                    _gm.SpawnDelayedGroundBlast(hero.X - 2.6f, 1.8f, 0.82f, AtkDmg * 0.95f, new Color(0.52f, 2.4f, 3.0f, 1f));
                    return;
                }
                CalloutSkill("雷羽电矢!", new Color(0.45f, 0.94f, 1.0f));
                EnterState(MEnemyState.Attack);
                _gm.Sfx.Play("thunder", 0.60f);
                for (int k = -1; k <= 1; k++)
                    _gm.SpawnEnemyProjectile(X + Facing * 0.8f, Y + 1.65f, Facing * 11.4f, k * 1.8f, AtkDmg * 0.82f,
                        "Art/VFX/vfx_wave_sakura", new Color(0.55f, 2.3f, 3.0f, 1f), scale: 0.46f, reflectable: true, owner: this);
                return;
            }

            // --- 0B. 5 BRAND-NEW EXPANSION BIOME-NATIVE MONSTERS & FINAL BOSS! ---
            if (TypeId == "flame_oni")
            {
                if (PatternIdx == 1) { CalloutSkill("熔岩狂暴冲锋!", new Color(1.0f, 0.52f, 0.18f)); StartSpecial(103, 0.56f); return; }
                if (PatternIdx == 2)
                {
                    CalloutSkill("炼狱岩浆砸地!", new Color(1.0f, 0.36f, 0.14f));
                    _gm.SpawnDelayedGroundBlast(hero.X, 2.2f, 0.72f, AtkDmg * 1.15f, new Color(3.0f, 0.82f, 0.22f, 1f));
                    if (IsBoss) _gm.SpawnDelayedGroundBlast(hero.X + Facing * 3.0f, 2.0f, 0.92f, AtkDmg * 1.05f, new Color(3.0f, 0.72f, 0.20f, 1f));
                    StartSpecial(104, 0.70f);
                    return;
                }
                EnterState(MEnemyState.Attack);
                Vx = Facing * 8.5f;
                _gm.Sfx.Play("ultimate", 0.76f);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_crimson", new Vector3(X + Facing * 1.5f, Y + 1.75f, 0f),
                    0.56f, 1.25f, 0.26f, new Color(3.0f, 0.78f, 0.20f, 1f), 0f, new Vector3(Facing * 3f, 0f, 0f), 1.6f, 4.8f, 38, flipX: flipL);
                if (Mathf.Abs(hero.X - X) <= 4.4f && Mathf.Abs(hero.Y - Y) < 2.5f) hero.ReceiveHit(AtkDmg * 1.12f, Facing, this);
                return;
            }
            if (TypeId == "yukionna")
            {
                if (PatternIdx == 1)
                {
                    CalloutSkill("极光冰柱阵!", new Color(0.50f, 0.95f, 1.0f));
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("pet_cast", 0.78f);
                    int pillars = IsBoss ? 3 : 2;
                    for (int k = 0; k < pillars; k++)
                        _gm.SpawnDelayedGroundBlast(hero.X + (k - (pillars - 1) * 0.5f) * 2.8f, 2.05f, 0.58f + k * 0.14f, AtkDmg * 1.08f, new Color(0.55f, 2.4f, 3.2f, 1f));
                    return;
                }
                if (PatternIdx == 2)
                {
                    CalloutSkill("霜月寒冰扇!", new Color(0.68f, 0.96f, 1.0f));
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("pet_cast", 0.80f);
                    int cnt = IsBoss ? 5 : 3;
                    for (int k = 0; k < cnt; k++)
                    {
                        float vy = (k - (cnt - 1) * 0.5f) * 2.0f;
                        _gm.SpawnEnemyProjectile(X + Facing * 0.9f, Y + 1.8f, Facing * 11.8f, vy, AtkDmg * 0.85f,
                            "Art/VFX/vfx_ice_shard", Color.white, scale: 0.48f, homing: k == cnt / 2, reflectable: true, additive: false, owner: this);
                    }
                    return;
                }
                CalloutSkill("三连冰晶矛!", new Color(0.55f, 0.94f, 1.0f));
                EnterState(MEnemyState.Attack);
                _gm.Sfx.Play("slash", 0.72f);
                for (int k = -1; k <= 1; k++)
                    _gm.SpawnEnemyProjectile(X + Facing * 0.9f, Y + 1.85f, Facing * 12.6f, k * 1.6f, AtkDmg * 0.82f,
                        "Art/VFX/vfx_ice_shard", Color.white, scale: 0.46f, reflectable: true, additive: false, owner: this);
                return;
            }
            if (TypeId == "frost_wolf")
            {
                if (PatternIdx == 1) { CalloutSkill("极寒狼跃扑杀!", new Color(0.58f, 0.94f, 1.0f)); StartSpecial(102, 0.64f); return; }
                if (PatternIdx == 2)
                {
                    CalloutSkill("霜牙冰刃瞬斩!", new Color(0.50f, 0.96f, 1.0f));
                    _gm.SpawnEnemyProjectile(X + Facing * 1.0f, Y + 1.55f, Facing * 13.8f, 0f, AtkDmg * 0.95f,
                        "Art/VFX/vfx_ice_shard", Color.white, scale: 0.50f, reflectable: true, additive: false, owner: this);
                    StartSpecial(107, 0.42f);
                    return;
                }
                EnterState(MEnemyState.Attack);
                Vx = Facing * 13.5f;
                _gm.Sfx.Play("slash", 0.76f);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_sakura", new Vector3(X + Facing * 1.3f, Y + 1.65f, 0f),
                    0.46f, 1.05f, 0.22f, new Color(0.52f, 2.3f, 3.0f, 1f), 0f, new Vector3(Facing * 3f, 0f, 0f), 1.4f, 4.2f, 38, flipX: flipL);
                if (Mathf.Abs(hero.X - X) <= 3.9f && Mathf.Abs(hero.Y - Y) < 2.2f) hero.ReceiveHit(AtkDmg, Facing, this);
                return;
            }
            if (TypeId == "thunder_guard")
            {
                if (PatternIdx == 1)
                {
                    CalloutSkill("回旋雷戟投掷!", new Color(0.45f, 0.94f, 1.0f));
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("thunder", 0.72f);
                    _gm.SpawnEnemyProjectile(X + Facing * 1.0f, Y + 1.85f, Facing * 14.5f, 0f, AtkDmg * 1.05f,
                        "Art/VFX/vfx_thunder_trident", Color.white, scale: 0.54f, boomerang: true, spinSpeed: 720f, reflectable: true, additive: false, owner: this, life: 2.8f);
                    return;
                }
                if (PatternIdx == 2)
                {
                    CalloutSkill("九霄天罚雷阵!", new Color(0.42f, 0.92f, 1.0f));
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("thunder", 0.85f);
                    int bolts = IsBoss ? 4 : 3;
                    for (int k = 0; k < bolts; k++)
                    {
                        float bx = hero.X + (k - (bolts - 1) * 0.5f) * 2.6f;
                        _gm.SpawnDelayedGroundBlast(bx, 1.95f, 0.54f + k * 0.14f, AtkDmg * 1.12f, new Color(0.55f, 2.4f, 3.2f, 1f));
                    }
                    return;
                }
                CalloutSkill("瞬雷戟冲锋!", new Color(0.48f, 0.94f, 1.0f));
                StartSpecial(101, 0.46f);
                return;
            }
            if (TypeId == "demon_emperor")
            {
                if (PatternIdx == 0)
                {
                    CalloutSkill("彼岸瞬狱血斩!", new Color(1.0f, 0.24f, 0.40f));
                    _gm.Visuals.SpawnSpineGhost(_rig, new Color(2.8f, 0.28f, 0.44f, 0.95f), 0.36f);
                    _gm.Sfx.Play("dash", 0.86f);
                    X = Mathf.Clamp(hero.X - hero.Facing * 2.4f, _gm.ActiveMinX + 1.4f, _gm.ActiveMaxX - 1.4f);
                    Facing = hero.X >= X ? 1f : -1f;
                    EnterState(MEnemyState.Attack);
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_crimson", new Vector3(X + Facing * 1.6f, Y + 1.9f, 0f),
                        0.65f, 1.45f, 0.28f, new Color(3.0f, 0.28f, 0.44f, 1f), 0f, null, 2.0f, 5.8f, 38, flipX: Facing < 0f);
                    _gm.SpawnEnemyProjectile(X + Facing * 1.2f, Y + 1.75f, Facing * 14.2f, 0f, AtkDmg * 1.08f,
                        "Art/VFX/vfx_wave_crimson", new Color(3.0f, 0.30f, 0.48f, 1f), scale: 0.78f, owner: this);
                    if (Mathf.Abs(hero.X - X) <= 3.8f && Mathf.Abs(hero.Y - Y) < 2.5f) hero.ReceiveHit(AtkDmg * 1.15f, Facing, this);
                    return;
                }
                if (PatternIdx == 1)
                {
                    CalloutSkill("血月彼岸陨星阵!", new Color(1.0f, 0.36f, 0.44f));
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("ultimate", 0.90f);
                    int n = Enraged ? 5 : 4;
                    for (int k = 0; k < n; k++)
                        _gm.SpawnDelayedGroundBlast(hero.X + (k - (n - 1) * 0.5f) * 2.7f, 2.1f, 0.56f + k * 0.14f, AtkDmg * 1.18f, new Color(3.0f, 0.26f, 0.44f, 1f));
                    return;
                }
                CalloutSkill("鬼神无惨 · 终焉血月斩!!", new Color(1.0f, 0.22f, 0.38f));
                for (int k = -2; k <= 2; k++)
                    _gm.SpawnEnemyProjectile(X + Facing * 1.0f, Y + 1.85f, Facing * 13.4f, k * 1.8f, AtkDmg * 0.95f,
                        "Art/VFX/vfx_wave_crimson", new Color(3.0f, 0.28f, 0.52f, 1f), scale: 0.62f, owner: this);
                StartSpecial(109, 0.54f);
                return;
            }

            // --- 1. SHADOW NINJA (`ninja`): Dash Cross-Slash / Shadow-Step Blink Behind / Backflip 3-Shuriken Fan ---
            if (TypeId == "ninja")
            {
                if (PatternIdx == 1)
                {
                    // Shadow-Step Teleport Behind Yukine + Instant Ambush Cross-Slash!
                    _gm.Visuals.SpawnSpineGhost(_rig, new Color(1.5f, 0.45f, 2.8f, 0.95f), 0.32f);
                    _gm.Sfx.Play("dash", 0.78f);
                    float destX = Mathf.Clamp(hero.X - hero.Facing * 2.0f, _gm.ActiveMinX + 1.0f, _gm.ActiveMaxX - 1.0f);
                    X = destX;
                    Facing = hero.X >= X ? 1f : -1f;
                    EnterState(MEnemyState.Attack);
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_sakura", new Vector3(X + Facing * 1.1f, Y + 1.6f, 0f),
                        0.45f, 1.05f, 0.24f, new Color(1.8f, 0.45f, 2.8f, 1f), 0f, null, 1.4f, 4.2f, 38, flipX: Facing < 0f);
                    if (Mathf.Abs(hero.X - X) <= 2.9f && Mathf.Abs(hero.Y - Y) < 2.2f)
                        hero.ReceiveHit(AtkDmg * 1.12f, Facing, this);
                    return;
                }
                if (PatternIdx == 2)
                {
                    // Acrobatic High Backflip + 3-Way Spinning Shuriken Fan!
                    CalloutSkill("手里剑三连!", new Color(0.82f, 0.52f, 1.0f));
                    Vy = 11.4f; Vx = -Facing * 7.6f;
                    _gm.Sfx.Play("jump", 0.65f); _gm.Sfx.Play("slash", 0.72f);
                    for (int k = -1; k <= 1; k++)
                        _gm.SpawnEnemyProjectile(X + Facing * 0.7f, Y + 2.1f, Facing * 12.6f, -1.6f + k * 2.2f, AtkDmg * 0.78f,
                            "Art/VFX/vfx_shuriken", Color.white, scale: 0.42f, spinSpeed: 760f, reflectable: true, additive: false, owner: this);
                    EnterState(MEnemyState.Attack);
                    return;
                }
                // Pattern 0: Fast Dash Slash!
                Vx = Facing * 14.5f;
                _gm.Visuals.SpawnSpineGhost(_rig, new Color(1.4f, 0.45f, 2.6f, 0.85f), 0.24f);
                EnterState(MEnemyState.Attack);
                _gm.Sfx.Play("slash", 0.75f);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_crimson", new Vector3(X + Facing * 1.3f, Y + 1.55f, 0f),
                    0.44f, 0.96f, 0.22f, new Color(1.8f, 0.42f, 2.8f, 1f), 0f, new Vector3(Facing * 3f, 0f, 0f), 1.2f, 3.8f, 38, flipX: flipL);
                if ((hero.X - X) * Facing >= -0.8f && Mathf.Abs(hero.X - X) <= 3.6f && Mathf.Abs(hero.Y - Y) < 2.2f)
                    hero.ReceiveHit(AtkDmg, Facing, this);
                return;
            }

            // --- 2. KITSUNE MAGE (`kitsune`): 3 Homing Foxfire Orbs / Ally Heal & Shield / Phantom Warp Bomb ---
            if (TypeId == "kitsune")
            {
                if (PatternIdx == 1)
                {
                    EnterState(MEnemyState.Attack);
                    _gm.HealNearbyEnemies(this, 11.5f, 0.16f);
                    return;
                }
                if (PatternIdx == 2)
                {
                    TriggerKitsunePhantomWarp(hero);
                    return;
                }
                // Pattern 0: Trio of Homing Reflectable Foxfire Wisps!
                CalloutSkill("追踪狐火!", new Color(1.0f, 0.56f, 0.86f));
                EnterState(MEnemyState.Attack);
                _gm.Sfx.Play("pet_cast", 0.72f);
                for (int k = -1; k <= 1; k++)
                    _gm.SpawnEnemyProjectile(X + Facing * 0.9f, Y + 2.1f + k * 0.45f, Facing * 6.8f, k * 2.8f, AtkDmg * 0.82f,
                        "Art/VFX/vfx_parry_star", new Color(2.6f, 0.58f, 1.35f, 1f), scale: 0.40f,
                        homing: true, spinSpeed: 280f, reflectable: true, additive: true, owner: this, life: 3.1f);
                return;
            }

            // --- 3. ONI FIRE BOMBER (`oni_bomber`): Arcing Gravity Bombs / Triple Spread / Kamikaze Charge ---
            if (TypeId == "oni_bomber")
            {
                if (PatternIdx == 2)
                {
                    StartSpecial(105, 0.72f); // Blazing Kamikaze Charge!
                    return;
                }
                EnterState(MEnemyState.Attack);
                _gm.Sfx.Play("slash", 0.70f);
                int cnt = PatternIdx == 1 ? 3 : 2;
                if (PatternIdx == 1) { CalloutSkill("三连爆炎弹!", new Color(1.0f, 0.62f, 0.24f)); Vy = 8.5f; Vx = -Facing * 5.2f; }
                for (int i = 0; i < cnt; i++)
                {
                    float speedX = Facing * (5.6f + i * 2.8f + Mathf.Clamp(Mathf.Abs(hero.X - X) * 0.35f, 0f, 3.2f));
                    float speedY = 9.4f + i * 1.4f;
                    _gm.SpawnEnemyProjectile(X + Facing * 0.7f, Y + 2.1f, speedX, speedY, AtkDmg * 0.95f,
                        "Art/VFX/vfx_oni_bomb", Color.white, scale: 0.44f, gravity: 22f, spinSpeed: 460f,
                        explodeOnGround: true, explodeRadius: 2.15f, reflectable: true, additive: false, owner: this, life: 3.2f);
                }
                return;
            }

            // --- 4. SPECTRAL SCYTHE WRAITH (`wraith`): Phase-Swoop Dive / Boomerang Scythe / Soul-Vortex Cleave ---
            if (TypeId == "wraith")
            {
                if (PatternIdx == 0)
                {
                    StartSpecial(106, 0.46f); // Ghostly Phase-Swoop Slash!
                    return;
                }
                if (PatternIdx == 1)
                {
                    CalloutSkill("回旋死神镰!", new Color(0.45f, 0.95f, 1.0f));
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("ultimate", 0.72f);
                    _gm.SpawnEnemyProjectile(X + Facing * 1.1f, Y + 1.9f, Facing * 14.5f, 0f, AtkDmg * 1.05f,
                        "Art/VFX/vfx_wraith_scythe", Color.white, scale: 0.56f, boomerang: true, spinSpeed: 960f,
                        reflectable: false, additive: false, owner: this, life: 2.4f, radius: 0.95f);
                    return;
                }
                // Pattern 2: Soul-Pull Heavy Crescent Reap!
                EnterState(MEnemyState.Attack);
                _gm.Sfx.Play("ultimate", 0.78f);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_sakura", new Vector3(X + Facing * 1.6f, Y + 1.7f, 0f),
                    0.65f, 1.48f, 0.28f, new Color(0.55f, 2.4f, 3.0f, 1f), 0f, Vector3.zero, 2.0f, 5.5f, 38, flipX: flipL);
                if (Mathf.Abs(hero.X - (X + Facing * 1.8f)) <= 3.1f && Mathf.Abs(hero.Y - Y) < 2.6f)
                    hero.ReceiveHit(AtkDmg * 1.28f, Facing, this);
                return;
            }

            // --- 5. LANCER (`lancer`): Spear Thrust / Charging Spear Rush / Dragoon Leap Slam ---
            if (TypeId == "lancer")
            {
                if (PatternIdx == 1) { StartSpecial(101, 0.46f); return; } // Spear Rush Charge!
                if (PatternIdx == 2) { StartSpecial(102, 0.72f); return; } // Dragoon Leap Slam!
            }

            // --- 6. BRUTE / BOSS WELL (`brute` / `boss_well`): Heavy Cleave / Bull Charge / Seismic Leap Shockwaves ---
            if (TypeId == "brute" || TypeId == "boss_well")
            {
                if (PatternIdx == 1) { StartSpecial(103, 0.54f); return; } // Juggernaut Bull Charge!
                if (PatternIdx == 2) { StartSpecial(104, 0.76f); return; } // Seismic Leap Slam + Twin Shockwaves!
            }

            // --- 7. SAMURAI / ELITE RONIN: Katana Slash / Iai Flash Dash ---
            if ((TypeId == "samurai" || TypeId == "elite_ronin") && PatternIdx == 1)
            {
                StartSpecial(107, 0.36f); // Blazing Iai Dash!
                return;
            }

            // --- 8. ARCHER: Single Arrow / 3-Arrow Spread / Piercing Sniper Arrow ---
            if (TypeId == "archer")
            {
                EnterState(MEnemyState.Attack);
                _gm.Sfx.Play("slash", 0.65f);
                if (PatternIdx == 1)
                {
                    CalloutSkill("三连散射!", new Color(1.0f, 0.56f, 0.62f));
                    for (int k = -1; k <= 1; k++)
                        _gm.SpawnEnemyProjectile(X + Facing * 0.9f, Y + 1.85f, Facing * 11.8f, k * 2.1f, AtkDmg * 0.85f,
                            "Art/VFX/vfx_arrow_crimson", new Color(2.5f, 0.55f, 0.65f, 1f), 0.44f, owner: this);
                }
                else if (PatternIdx == 2)
                {
                    _gm.Sfx.Play("ultimate", 0.58f);
                    _gm.SpawnEnemyProjectile(X + Facing * 1.0f, Y + 1.85f, Facing * 19.5f, 0f, AtkDmg * 1.25f,
                        "Art/VFX/vfx_arrow_crimson", new Color(3.0f, 0.35f, 0.45f, 1f), 0.62f, owner: this);
                }
                else
                {
                    _gm.SpawnEnemyProjectile(X + Facing * 0.9f, Y + 1.85f, Facing * 12.6f, 0f, AtkDmg,
                        "Art/VFX/vfx_arrow_crimson", new Color(2.5f, 0.55f, 0.65f, 1f), 0.46f, owner: this);
                }
                return;
            }

            // --- 9. ONMYOJI: 3-Talisman Fan / Targeted Sky Thunder ---
            if (TypeId == "onmyoji")
            {
                EnterState(MEnemyState.Attack);
                if (PatternIdx == 2)
                {
                    _gm.Sfx.Play("thunder", 0.72f);
                    float tx = _telegraphTargetX;
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(tx, 4.1f, 0f), 0.82f, 1.12f, 0.40f, new Color(0.55f, 2.2f, 3.0f, 1f), 0f, null, 1.8f, 5.5f);
                    if (Mathf.Abs(hero.X - tx) < 1.50f) hero.ReceiveHit(AtkDmg * 1.22f, Facing, this);
                }
                else
                {
                    _gm.Sfx.Play("slash", 0.65f);
                    for (int k = -1; k <= 1; k++)
                        _gm.SpawnEnemyProjectile(X + Facing * 0.9f, Y + 1.9f, Facing * 10.6f, k * 1.9f, AtkDmg * 0.84f,
                            "Art/VFX/vfx_arrow_cyan", new Color(0.55f, 2.2f, 2.8f, 1f), 0.44f, homing: PatternIdx == 1, owner: this);
                }
                return;
            }

            // --- 10. BOSS TENGU: Spread Feathers / Sky Dive Swoop / Multi-Pillar Sky Thunder ---
            if (TypeId == "boss_tengu")
            {
                if (PatternIdx == 1) { StartSpecial(108, 0.62f); return; } // Aerial Thunder Dive Swoop!
                EnterState(MEnemyState.Attack);
                if (PatternIdx == 2)
                {
                    _gm.Sfx.Play("thunder");
                    float tx = _telegraphTargetX;
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(tx, 4.1f, 0f), 0.95f, 1.32f, 0.45f, new Color(0.55f, 2.2f, 3.0f, 1f), 0f, null, 2.2f, 7f);
                    if (Mathf.Abs(hero.X - tx) < 1.65f) hero.ReceiveHit(AtkDmg * 1.25f, Facing, this);
                    if (Enraged)
                    {
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(tx - 2.6f, 4.1f, 0f), 0.85f, 1.15f, 0.42f, new Color(0.55f, 2.2f, 3.0f, 1f));
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(tx + 2.6f, 4.1f, 0f), 0.85f, 1.15f, 0.42f, new Color(0.55f, 2.2f, 3.0f, 1f));
                        if (Mathf.Abs(hero.X - (tx - 2.6f)) < 1.25f || Mathf.Abs(hero.X - (tx + 2.6f)) < 1.25f) hero.ReceiveHit(AtkDmg, Facing, this);
                    }
                }
                else
                {
                    _gm.Sfx.Play("slash", 0.72f);
                    int spread = Enraged ? 2 : 1;
                    for (int k = -spread; k <= spread; k++)
                        _gm.SpawnEnemyProjectile(X + Facing * 1.1f, Y + 2.1f, Facing * 12.2f, k * 2.1f, AtkDmg,
                            "Art/VFX/vfx_arrow_cyan", new Color(0.55f, 2.3f, 2.9f, 1f), 0.48f, owner: this);
                }
                return;
            }

            // --- 11. FINAL BOSS OBOROZUKI (`boss_ronin`): Blink Behind / Cross-Screen Iai / Aerial Crescent Rain ---
            if (TypeId == "boss_ronin")
            {
                if (PatternIdx == 0)
                {
                    // Shadow-Step Teleport Behind Yukine + Instant Duel Slash!
                    _gm.Visuals.SpawnSpineGhost(_rig, new Color(2.8f, 0.35f, 0.60f, 0.95f), 0.36f);
                    _gm.Sfx.Play("dash", 0.85f);
                    X = Mathf.Clamp(hero.X - hero.Facing * 2.2f, _gm.ActiveMinX + 1.2f, _gm.ActiveMaxX - 1.2f);
                    Facing = hero.X >= X ? 1f : -1f;
                    EnterState(MEnemyState.Attack);
                    _gm.Sfx.Play("ultimate", 0.80f);
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_crimson", new Vector3(X + Facing * 1.5f, Y + 1.75f, 0f),
                        0.58f, 1.38f, 0.26f, new Color(2.8f, 0.35f, 0.58f, 1f), 0f, null, 1.8f, 5.2f, 38, flipX: Facing < 0f);
                    if (Mathf.Abs(hero.X - X) <= 3.6f && Mathf.Abs(hero.Y - Y) < 2.5f)
                        hero.ReceiveHit(AtkDmg * 1.15f, Facing, this);
                    return;
                }
                if (PatternIdx == 1) { StartSpecial(109, 0.48f); return; } // Cross-Screen Flash Iai w/ Delayed Sakura Blasts!
                StartSpecial(110, 0.66f); // Aerial Crescent Rain!
                return;
            }

            // --- DEFAULT MELEE ATTACK ---
            EnterState(MEnemyState.Attack);
            Vx = Facing * (IsBoss ? 10.2f : 6.2f);
            _gm.Sfx.Play(IsBoss ? "ultimate" : "slash", 0.75f);
            _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_crimson", new Vector3(X + Facing * 1.4f, Y + 1.65f, 0f),
                0.48f, IsBoss ? 1.25f : 0.85f, 0.24f, new Color(2.5f, 0.35f, 0.50f, 1f), 0f, new Vector3(Facing * 2.5f, 0f, 0f), 1.4f, 4.2f, 38, flipX: flipL);

            if (IsBoss && PatternIdx == 2)
                _gm.SpawnEnemyProjectile(X + Facing * 1.2f, Y + 1.55f, Facing * 13.5f, 0f, AtkDmg * 1.05f, "Art/VFX/vfx_wave_crimson", new Color(2.6f, 0.35f, 0.60f, 1f), 0.76f, owner: this);

            float dx = hero.X - X;
            if ((dx * Facing) >= -0.8f && Mathf.Abs(dx) <= AttackRange + 0.6f && Mathf.Abs(hero.Y - Y) < 2.3f)
            {
                hero.ReceiveHit(AtkDmg, Facing, this);
                if (EliteAffix == "嗜血" && Hp < MaxHp)
                {
                    float leach = MaxHp * 0.08f;
                    Hp = Mathf.Min(MaxHp, Hp + leach);
                    _gm.HUD.SpawnFloatText(new Vector3(X, Y + VisualHeight * 0.85f, 0f), $"嗜血 +{Mathf.RoundToInt(leach)}", new Color(1f, 0.34f, 0.48f), 18);
                }
            }
        }

        // =========================================================================
        // MULTI-FRAME ACTIVE MOBILITY SPECIALS (CHARGES / LEAPS / DIVES / RAINS!)
        // =========================================================================
        private void StartSpecial(int id, float duration)
        {
            _activeSkillId = id;
            _specialDur = duration;
            _specialImpactDone = false;
            _ghostTimer = 0f;
            EnterState(MEnemyState.Special);

            switch (id)
            {
                case 101: // Lancer Spear Rush Charge
                    Vx = Facing * 18.2f; _gm.Sfx.Play("dash", 0.80f);
                    break;
                case 102: // Lancer Dragoon Leap Slam
                    Vy = 15.8f; Vx = Mathf.Clamp((_telegraphTargetX - X) * 1.75f, -12f, 12f);
                    _gm.Sfx.Play("jump", 0.80f);
                    break;
                case 103: // Brute Juggernaut Bull Charge
                    Vx = Facing * 14.5f; _gm.Sfx.Play("ultimate", 0.72f);
                    break;
                case 104: // Brute / Boss Well Seismic Leap Slam
                    Vy = 13.6f; Vx = Facing * 3.8f; _gm.Sfx.Play("jump", 0.78f);
                    break;
                case 105: // Oni Bomber Kamikaze Rush
                    Vx = Facing * 13.5f; _gm.Sfx.Play("dash", 0.82f);
                    break;
                case 106: // Wraith Phase-Swoop Dive
                    Vx = Facing * 16.5f; _gm.Sfx.Play("dash", 0.75f);
                    break;
                case 107: // Samurai Iai Flash Dash
                    Vx = Facing * 16.8f; _gm.Sfx.Play("dash", 0.78f);
                    break;
                case 108: // Boss Tengu Sky Dive Swoop
                    Y = 3.8f; Vx = Facing * 18.5f; Vy = -5.8f; _gm.Sfx.Play("ultimate", 0.85f);
                    break;
                case 109: // Boss Oborozuki Cross-Screen Flash Iai
                    Vx = Facing * 22.0f; _gm.Sfx.Play("ultimate", 0.90f);
                    // Spawn 3 delayed crimson sakura explosions along his dash lane!
                    for (int k = 1; k <= 3; k++)
                        _gm.SpawnDelayedGroundBlast(X + Facing * (k * 2.8f), 1.95f, 0.35f + k * 0.14f, AtkDmg * 0.95f, new Color(2.8f, 0.35f, 0.65f, 1f));
                    break;
                case 110: // Boss Oborozuki Aerial Crescent Rain
                    Vy = 14.5f; Vx = -Facing * 4.2f; _gm.Sfx.Play("jump", 0.82f);
                    break;
            }
        }

        private void StepActiveSpecial(float dt, MusouPlayerController hero)
        {
            _ghostTimer -= dt;
            if (_ghostTimer <= 0f)
            {
                _ghostTimer = 0.08f;
                Color gCol = _activeSkillId == 106 || _activeSkillId == 108 ? new Color(0.45f, 2.2f, 2.8f, 0.85f)
                           : _activeSkillId == 105 ? new Color(2.8f, 0.95f, 0.28f, 0.90f)
                           : new Color(2.5f, 0.42f, 0.62f, 0.85f);
                _gm.Visuals.SpawnSpineGhost(_rig, gCol, 0.22f);
            }

            // Continuous horizontal charge / swoop hitbox checks!
            if (_activeSkillId == 101 || _activeSkillId == 103 || _activeSkillId == 106 || _activeSkillId == 107 || _activeSkillId == 108 || _activeSkillId == 109)
            {
                if (!_specialImpactDone && Mathf.Abs(hero.X - X) <= BodyRadius + 1.35f && Mathf.Abs(hero.Y - Y) < 2.2f)
                {
                    _specialImpactDone = true;
                    float mult = (_activeSkillId == 109 || _activeSkillId == 108) ? 1.30f : 1.12f;
                    hero.ReceiveHit(AtkDmg * mult, Facing, this);
                }
            }
            // Oni Bomber Blazing Kamikaze Detonation on contact or end of rush!
            else if (_activeSkillId == 105)
            {
                if (!_specialImpactDone && (Mathf.Abs(hero.X - X) <= 2.2f || StateTime >= _specialDur - 0.06f))
                {
                    _specialImpactDone = true;
                    _gm.Sfx.Play("thunder", 0.72f);
                    _gm.AddCameraShake(0.24f);
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X, Y + 1.4f, 0f), 0.45f, 2.1f, 0.38f, new Color(2.9f, 0.85f, 0.25f, 1f), 180f, null, 2.2f, 5.8f);
                    _gm.Visuals.SpawnSparkBurst(new Vector3(X, Y + 1.2f, 0f), new Color(2.8f, 0.75f, 0.25f), 22, 9.5f, 0.42f);
                    if (Mathf.Abs(hero.X - X) <= 2.75f && Mathf.Abs(hero.Y - Y) < 2.4f)
                        hero.ReceiveHit(AtkDmg * 1.28f, Facing, this);
                    Vx = -Facing * 6.5f; Vy = 7.5f;
                }
            }
            // Lancer Dragoon Leap Slam / Brute Seismic Leap Slam impact on landing!
            else if ((_activeSkillId == 102 || _activeSkillId == 104) && StateTime > 0.22f && Y <= 0.10f && !_specialImpactDone)
            {
                _specialImpactDone = true;
                _gm.Sfx.Play("thunder", 0.78f);
                _gm.AddCameraShake(_activeSkillId == 104 ? 0.32f : 0.22f);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X, 0.65f, 0f), 0.40f, 1.95f, 0.36f, new Color(2.8f, 0.45f, 0.45f, 1f), 160f, null, 2.0f, 5.8f);
                if (Mathf.Abs(hero.X - X) <= 2.9f && hero.Y < 2.1f)
                    hero.ReceiveHit(AtkDmg * 1.25f, Mathf.Sign(hero.X - X + 0.01f), this);
                if (_activeSkillId == 104)
                {
                    // Twin ground shockwaves in both directions -> player jumps cleanly over!
                    _gm.SpawnEnemyProjectile(X + 1.0f, 0.75f,  12.2f, 0f, AtkDmg * 1.05f, "Art/VFX/vfx_wave_crimson", new Color(2.8f, 0.35f, 0.45f, 1f), IsBoss ? 0.78f : 0.56f, owner: this);
                    _gm.SpawnEnemyProjectile(X - 1.0f, 0.75f, -12.2f, 0f, AtkDmg * 1.05f, "Art/VFX/vfx_wave_crimson", new Color(2.8f, 0.35f, 0.45f, 1f), IsBoss ? 0.78f : 0.56f, owner: this);
                }
                StateTime = _specialDur;
            }
            // Boss Oborozuki Aerial Crescent Rain at apex!
            else if (_activeSkillId == 110 && !_specialImpactDone && StateTime >= 0.24f)
            {
                _specialImpactDone = true;
                Facing = hero.X >= X ? 1f : -1f;
                _gm.Sfx.Play("ultimate", 0.80f);
                int waves = Enraged ? 5 : 4;
                for (int i = 0; i < waves; i++)
                {
                    float ang = Mathf.Lerp(-44f, -8f, i / (float)(waves - 1)) * Mathf.Deg2Rad;
                    float spd = 13.8f;
                    _gm.SpawnEnemyProjectile(X + Facing * 0.9f, Y + 1.6f, Facing * Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd,
                        AtkDmg * 0.95f, "Art/VFX/vfx_wave_sakura", new Color(2.8f, 0.42f, 0.82f, 1f), 0.66f, owner: this);
                }
            }

            if (StateTime >= _specialDur)
            {
                Vx *= 0.25f;
                AttackCd = IsBoss ? (Enraged ? 0.56f : 0.82f) : 0.98f;
                EnterState(MEnemyState.Recover);
            }
        }

        public void TakeDamage(float dmg, bool isCrit, float knockVx, float launchVy, float staggerDmg = 8f)
        {
            if (State == MEnemyState.Dead) return;

            // Samurai / Elite Ronin Guard Stance Counterplay!
            if (State == MEnemyState.Guard)
            {
                bool guardBreak = staggerDmg >= 10f || launchVy > 2f;
                if (!guardBreak)
                {
                    float chip = Mathf.Max(1f, dmg * 0.28f);
                    Hp -= chip;
                    _gm.Sfx.Play("parry", 0.68f);
                    _gm.Visuals.SpawnSparkBurst(new Vector3(X + Facing * 0.7f, Y + 1.8f, 0f), new Color(2.6f, 2.1f, 0.65f), 10, 6f, 0.25f);
                    _gm.HUD.SpawnFloatText(new Vector3(X, Y + VisualHeight * 0.78f, 0f), $"格挡 -{Mathf.RoundToInt(chip)}", new Color(1.0f, 0.88f, 0.45f), 20);
                    if (Hp > 0f) return;
                }
                else
                {
                    _gm.HUD.SpawnFloatText(new Vector3(X, Y + VisualHeight * 0.85f, 0f), "★ 破防击溃！", new Color(1.0f, 0.65f, 0.22f), 24);
                    EnterState(MEnemyState.Hurt);
                }
            }

            var hStats = MusouSaveSystem.ComputeHeroStats(_gm.Save);
            // Real Percentage Armor Mitigation (countered directly by Hero's 破甲穿透% and Guard Break!)
            float rawArmorMit = BaseArmorMitigationPct * (IsBroken ? 0.25f : 1f);
            float effMit = Mathf.Clamp(rawArmorMit * (1f - hStats.ArmorPenPct), 0f, 0.72f);
            float finalDmg = Mathf.Max(1f, dmg * (1f - effMit));
            if (_shieldBuffTimer > 0f) finalDmg *= 0.72f;
            if (FrostTimer > 0f) finalDmg *= (1f + Mathf.Max(0.15f, hStats.FrostVuln));
            bool execProc = hStats.HasExecuteAffix && Hp <= MaxHp * 0.35f;
            if (execProc) finalDmg *= (1f + Mathf.Max(0.30f, hStats.ExecuteBonus));
            if (IsBroken) finalDmg *= 1.55f;
            Hp -= finalDmg;
            _flashTimer = 0.12f;

            // Boss Stagger / Guard Break Bar Drain (boosted by StaggerDmgMult & 碎岳破盾!)
            float effStagger = staggerDmg * hStats.StaggerDmgMult;
            if (IsBoss && !IsBroken && MaxStagger > 0f && effStagger > 0f)
            {
                Stagger = Mathf.Max(0f, Stagger - effStagger);
                if (Stagger <= 0f)
                {
                    BreakTimer = 4.2f;
                    EnterState(MEnemyState.Stunned);
                    _gm.Sfx.Play("posture_break", 0.95f);
                    _gm.TriggerHitStop(0.10f);
                    _gm.AddCameraShake(0.36f);
                    _gm.Visuals.PulseImpact(0.85f, 1.35f);
                    _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X, Y + VisualHeight * 0.6f, 0f), 0.5f, 2.2f, 0.55f, new Color(2.8f, 2.1f, 0.45f, 1f), 200f, null, 2.4f, 7f);
                    _gm.HUD.ShowCenterBanner("★  破 防 眩 晕 ！  ★", $"{DisplayName} 护盾碎裂！护甲骤降 75% 且全伤害 ×1.55 爆发输出！");
                }
            }

            bool superArmor = (IsBoss && !IsBroken) || _shieldBuffTimer > 0f || State == MEnemyState.Special
                            || (IsElite && (State == MEnemyState.Windup || State == MEnemyState.Attack));
            Vx += knockVx * (IsBoss ? 0.18f : (superArmor ? 0.25f : 0.82f));
            if (!IsBoss && !IsFlying && launchVy > 0.5f && State != MEnemyState.Special)
                Vy = Mathf.Max(Vy, launchVy * (IsElite ? 0.50f : 1f));

            string fStr = execProc ? $"斩杀 -{Mathf.RoundToInt(finalDmg)}!!" : (IsBroken ? $"破防 -{Mathf.RoundToInt(finalDmg)}!!" : (isCrit ? $"暴击 -{Mathf.RoundToInt(finalDmg)}!" : $"-{Mathf.RoundToInt(finalDmg)}"));
            Color fCol = execProc ? new Color(1.00f, 0.24f, 0.38f) : (IsBroken ? new Color(1.00f, 0.72f, 0.18f) : (isCrit ? new Color(1f, 0.84f, 0.22f) : new Color(1f, 0.92f, 0.95f)));
            _gm.HUD.SpawnFloatText(new Vector3(X + Random.Range(-0.4f, 0.4f), Y + VisualHeight * 0.72f, 0f), fStr, fCol, IsBroken ? 34 : (isCrit ? 30 : 23));

            // Wild Spirit Pet Mercy Gate: NEVER let high-level players accidentally one-shot kill a Wild Spirit Pet!
            if (IsWildPet && !_captureHintShown && Hp <= MaxHp * 0.35f)
            {
                Hp = Mathf.Max(1f, Mathf.Min(Hp, MaxHp * 0.25f));
                _captureMercyTimer = 9.5f;
                _captureHintShown = true;
                CalloutSkill("★ 虚弱可收服！按 [C] 祭出御灵葫芦！ ★", new Color(1.0f, 0.88f, 0.32f));
                _gm.Sfx.Play("posture_break", 0.85f);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X, Y + 1.5f, 0f), 0.36f, 1.6f, 0.48f, new Color(3.0f, 2.3f, 0.55f, 1f), 160f, null, 2.0f, 6.0f);
                _gm.HUD.ShowCenterBanner("★  野生灵兽陷入虚弱！  ★", "快按 [C] 键（或点击下方按钮）祭出【御灵金葫芦】收服！");
            }
            else if (IsWildPet && _captureMercyTimer > 0f && Hp <= 1f)
            {
                Hp = 1f;
            }

            if (Hp <= 0f)
            {
                Hp = 0f; _deathTimer = 0f; BreakTimer = 0f;
                if (_miniBarRoot != null) _miniBarRoot.SetActive(false);
                EnterState(MEnemyState.Dead);
                _gm.OnEnemyKilled(this);
                return;
            }
            if (!superArmor && State != MEnemyState.Stunned) EnterState(MEnemyState.Hurt);
        }

        private void SyncVisuals(float dt)
        {
            transform.position = new Vector3(X, Y, 0f);
            if (_rig != null)
            {
                _rig.FacingSign = Facing >= 0f ? 1f : -1f;
                _rig.UniformScale = _rigScale;
                _rig.FlashWhiteAmount = _flashTimer > 0f ? 0.88f : 0f;
                Color tint = IsCapturable ? Color.Lerp(_baseTint, new Color(1.42f, 1.22f, 0.58f, 1f), 0.45f + 0.55f * Mathf.Sin(Time.time * 9.5f))
                           : (IsBroken ? new Color(1.22f, 1.06f, 0.62f, 1f)
                           : (FrostTimer > 0f ? new Color(0.62f, 1.05f, 1.32f, 1f)
                           : (State == MEnemyState.Guard ? new Color(1.25f, 1.12f, 0.68f, 1f)
                           : (_shieldBuffTimer > 0f ? new Color(0.75f, 1.25f, 0.95f, 1f)
                           : (TypeId == "oni_bomber" && State == MEnemyState.Special ? new Color(1.45f, 0.78f, 0.42f, 1f)
                           : (TypeId == "wraith" && State == MEnemyState.Special ? new Color(0.72f, 1.15f, 1.35f, 0.62f)
                           : (Enraged ? new Color(1.22f, 0.78f, 0.84f, 1f) : _baseTint)))))));
                if (State == MEnemyState.Dead) tint.a = Mathf.Clamp01(1f - Mathf.Max(0f, _deathTimer - 0.34f) / 0.26f);
                _rig.GlobalTint = tint;
                _rig.StepAnimation(IsBroken ? dt * 0.35f : dt);
            }
            if (_miniHpFill != null)
            {
                float r = Mathf.Clamp01(Hp / Mathf.Max(1f, MaxHp));
                _miniHpFill.localScale = new Vector3(1.60f * r, 0.10f, 1f);
                _miniHpFill.localPosition = new Vector3(-0.80f * (1f - r), 0f, 0f);
            }
        }
    }
}
