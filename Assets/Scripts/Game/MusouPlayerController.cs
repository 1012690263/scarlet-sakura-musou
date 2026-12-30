using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Yukine.SpineRuntime;

namespace Yukine.Game
{
    public enum HeroAction { Idle, Run, Jump, Fall, Combo, PlungeSlam, SkillDragon, SkillBlazeDash, SkillRain, Dash, Parry, Hurt, Death, Victory }

    /// <summary>
    /// 《造梦西游》-Style Musou Yukine Controller (Spine 3.8.75 Live Equipment Skin-Swapping!):
    /// - [J] 3-Hit Combo (MP + Musou gen)
    /// - [U] 绯樱升龙斩 (Rising Dragon launch + multi-hit)
    /// - [I] 烈樱火魔闪 (Classic 火魔斩! Invulnerable blazing multi-slash dash)
    /// - [O] 千本樱刃雨 (Piercing sakura blade storm)
    /// - [Q] Active Boss Talisman Ultimate (Bell / Tengu Fan / Soul Gong / Blood Gourd)
    /// - [H] Musou Awakening Burst (10s gold-crimson power overdrive!)
    /// - [L] Optional High-Reward Parry Counter
    /// </summary>
    public class MusouPlayerController : MonoBehaviour
    {
        public Spine38SkeletonRenderer Rig { get; private set; }

        public float X, Y, Vx, Vy;
        public float Facing = 1f;
        public bool Grounded = true;
        public bool CanDoubleJump = true;

        public float Hp = 180f, MaxHp = 180f;
        public float Mp = 100f, MaxMp = 100f;
        public float Musou = 0f, MaxMusou = 100f;
        public float MusouActiveTimer;
        public float GoldenShieldTimer; // From 冥渊镇魂钟!
        public bool IsMusouActive => MusouActiveTimer > 0f;
        public string ActiveSkillId { get; private set; } = "";
        public string ActiveUltimateId { get; private set; } = "sk_h_musou";

        public int Flasks = 2, MaxFlasks = 2;
        public float[] SkillCooldowns = new float[4];
        public float TalismanCooldown;
        public float TalismanMaxCooldown = 22f;
        private float _dashCd;

        public const float ParryMaxHold = 1.0f;
        public const float ParryCooldownDur = 3.0f;
        public const float ParryMinTapHold = 0.22f;

        public HeroAction Action = HeroAction.Idle;
        public float ActionTime;
        public int ComboStep;
        public float InvulnTimer;
        public float ParryWindow;
        public float ParryCooldown;
        public bool IsHoldingParry => Action == HeroAction.Parry && !_parryCountered && ParryWindow > 0f;
        public float ParryHoldRemaining => IsHoldingParry ? Mathf.Clamp(ParryMaxHold - ActionTime, 0f, ParryMaxHold) : 0f;
        public float FlashTimer;

        private MusouGameManager _gm;
        private Light2D _heroLight;
        private Light2D _musouLight;
        private float _ghostCd;
        private float _skillTickTimer;
        private int _skillTicksLeft;
        private float _musouMaxDuration = 8.5f;
        private float _ultPulseTimer;
        private bool _thunderDropSlammed;
        private int _airComboCount;
        private float _classAuraTimer;
        private float _jumpPadCd;
        private bool _comboHitDone;
        private bool _comboQueued;
        private bool _parryCountered;
        private bool _parryReflectedProj;
        private float _parryAuraTimer;
        private bool _showcaseForceHoldParry;

        public void Initialize(MusouGameManager gm)
        {
            _gm = gm;
            var rigGo = new GameObject("YukineSpineRig");
            rigGo.transform.SetParent(transform, false);
            Rig = rigGo.AddComponent<Spine38SkeletonRenderer>();
            Rig.InitializeFromResources("Spine/yukine_json", "Spine/yukine_atlas", "Spine/yukine", sortingOrder: 26,
                initialSkins: new[] { "default", "full/08_sakura_kitsune" });
            Rig.UniformScale = 0.72f;
            Rig.OnAnimComplete += OnRigAnimComplete;

            _heroLight = gm.Visuals.AddPointLight2D(transform, new Vector3(0f, 1.9f, 0f), new Color(1f, 0.85f, 0.94f), 0.36f, 4.2f, 0f);
            _musouLight = gm.Visuals.AddPointLight2D(transform, new Vector3(0f, 1.9f, 0f), new Color(1f, 0.58f, 0.22f), 0f, 6.2f, 0.25f);
            ApplyEquipmentSkins();
        }

        /// <summary>Automatically swaps Yukine's live Spine weapon & outfit (respecting Transmog Wardrobe locks!)</summary>
        public void ApplyEquipmentSkins()
        {
            if (Rig == null || _gm.Save == null) return;
            var wp = MusouSaveSystem.GetEquipped(_gm.Save, EquipSlot.Weapon);
            var ar = MusouSaveSystem.GetEquipped(_gm.Save, EquipSlot.Armor);
            string wpSkin = !string.IsNullOrEmpty(_gm.Save.transmogWeaponSkin) ? _gm.Save.transmogWeaponSkin
                          : ((wp != null && !string.IsNullOrEmpty(wp.skinKey)) ? wp.skinKey : "sakura");
            string arSkin = !string.IsNullOrEmpty(_gm.Save.transmogArmorSkin) ? _gm.Save.transmogArmorSkin
                          : ((ar != null && !string.IsNullOrEmpty(ar.skinKey)) ? ar.skinKey : "sakura");
            string earSkin = !string.IsNullOrEmpty(_gm.Save.transmogArmorSkin) ? _gm.Save.transmogEarSkin
                           : ((ar != null && !string.IsNullOrEmpty(ar.bonusEarKey)) ? ar.bonusEarKey : "sakura");
            string hairSkin = arSkin == "gothic" ? "obsidian_gold" : (arSkin == "sakura" || arSkin == "paladin" ? "sakura_azure" : "silver_crimson");
            string headSkin = arSkin == "academy" ? "none" : arSkin;

            var skins = new List<string> { "default", $"parts/outfit_{arSkin}", $"parts/weapon_{wpSkin}", $"parts/hair_{hairSkin}" };
            if (headSkin != "none") skins.Add($"parts/headwear_{headSkin}");
            if (!string.IsNullOrEmpty(earSkin) && earSkin != "none") skins.Add($"parts/ears_{earSkin}");
            Rig.SetCombinedSkins(skins);
        }

        public void ResetForStage(float startX, bool isHub)
        {
            var st = MusouSaveSystem.ComputeHeroStats(_gm.Save);
            MaxHp = st.MaxHp; Hp = MaxHp;
            MaxMp = st.MaxMp; Mp = MaxMp;
            if (isHub) Musou = 0f;
            MusouActiveTimer = 0f; GoldenShieldTimer = 0f;
            Flasks = MaxFlasks;
            for (int i = 0; i < 4; i++) SkillCooldowns[i] = 0f;
            TalismanCooldown = 0f;
            X = startX; Y = 0f; Vx = 0f; Vy = 0f; Facing = 1f;
            Grounded = true; CanDoubleJump = true;
            InvulnTimer = 0f; ParryWindow = 0f; ParryCooldown = 0f; FlashTimer = 0f;
            _parryCountered = false; _parryReflectedProj = false; _showcaseForceHoldParry = false;
            ApplyEquipmentSkins();
            EnterAction(HeroAction.Idle, true);
        }

        public void RefreshMaxStatsKeepRatio(bool refillAll = false)
        {
            var st = MusouSaveSystem.ComputeHeroStats(_gm.Save);
            MaxHp = st.MaxHp; MaxMp = st.MaxMp;
            if (refillAll) { Hp = MaxHp; Mp = MaxMp; }
            else { Hp = Mathf.Min(Hp, MaxHp); Mp = Mathf.Min(Mp, MaxMp); }
            ApplyEquipmentSkins();
        }

        public void StepPlayer(float dt, bool inputBlocked, bool townOnly = false)
        {
            ActionTime += dt;
            if (InvulnTimer > 0f) InvulnTimer = Mathf.Max(0f, InvulnTimer - dt);
            if (ParryWindow > 0f) ParryWindow = Mathf.Max(0f, ParryWindow - dt);
            if (ParryCooldown > 0f && !IsHoldingParry) ParryCooldown = Mathf.Max(0f, ParryCooldown - dt);
            if (FlashTimer > 0f) FlashTimer = Mathf.Max(0f, FlashTimer - dt);
            if (GoldenShieldTimer > 0f) GoldenShieldTimer = Mathf.Max(0f, GoldenShieldTimer - dt);
            if (_dashCd > 0f) _dashCd = Mathf.Max(0f, _dashCd - dt);
            if (_jumpPadCd > 0f) _jumpPadCd = Mathf.Max(0f, _jumpPadCd - dt);
            for (int i = 0; i < 4; i++) if (SkillCooldowns[i] > 0f) SkillCooldowns[i] = Mathf.Max(0f, SkillCooldowns[i] - dt);
            if (TalismanCooldown > 0f) TalismanCooldown = Mathf.Max(0f, TalismanCooldown - dt);

            var stats = MusouSaveSystem.ComputeHeroStats(_gm.Save);
            if (!inputBlocked && Action != HeroAction.Death)
            {
                float townBoost = townOnly ? 6.0f : 1.0f;
                Mp = Mathf.Min(MaxMp, Mp + stats.MpRegen * (IsMusouActive ? 1.55f : 1f) * townBoost * dt);
            }

            // Permanent Job Class Ambient Visual Aura & Hero Light Color!
            string clsId = _gm.Save != null ? _gm.Save.activeClassId : "class_sakura";
            if (_heroLight != null)
            {
                if (IsHoldingParry)
                {
                    _heroLight.color = new Color(0.55f, 0.96f, 1.00f);
                    _heroLight.intensity = 1.20f;
                }
                else
                {
                    _heroLight.color = clsId == "class_thunder" ? new Color(0.45f, 0.92f, 1.00f)
                                     : clsId == "class_shura"   ? new Color(1.00f, 0.34f, 0.46f)
                                     : new Color(1.00f, 0.85f, 0.94f);
                    _heroLight.intensity = clsId == "class_sakura" ? 0.38f : 0.62f;
                }
            }
            if (Action != HeroAction.Death)
            {
                _classAuraTimer -= dt;
                if (_classAuraTimer <= 0f)
                {
                    _classAuraTimer = clsId == "class_sakura" ? 0.42f : 0.24f;
                    Color auraCol = clsId == "class_thunder" ? new Color(0.28f, 1.95f, 2.65f, 0.9f)
                                  : clsId == "class_shura"   ? new Color(2.40f, 0.22f, 0.38f, 0.9f)
                                  : new Color(1.00f, 0.68f, 0.88f, 0.85f);
                    _gm.Visuals.SpawnSparkBurst(new Vector3(X + Random.Range(-0.55f, 0.55f), Y + Random.Range(0.7f, 2.3f), 0f),
                        auraCol, clsId == "class_sakura" ? 2 : 3, clsId == "class_thunder" ? 3.2f : 2.0f, 0.26f);
                }
            }

            if (MusouActiveTimer > 0f)
            {
                MusouActiveTimer -= dt;
                Musou = Mathf.Clamp01(MusouActiveTimer / Mathf.Max(0.1f, _musouMaxDuration)) * MaxMusou;
                _ghostCd -= dt;
                if (_ghostCd <= 0f)
                {
                    _ghostCd = 0.08f;
                    Color ghostCol = ActiveUltimateId == "sk_h_thundergod" ? new Color(0.45f, 2.3f, 3.0f, 0.88f)
                                   : ActiveUltimateId == "sk_h_shuradomain" ? new Color(2.8f, 0.25f, 0.42f, 0.90f)
                                   : new Color(2.4f, 0.85f, 0.35f, 0.85f);
                    _gm.Visuals.SpawnSpineGhost(Rig, ghostCol, 0.26f);
                }
                // [H] 天罚雷神降: Periodic auto-lightning every 0.85s!
                if (ActiveUltimateId == "sk_h_thundergod" && !inputBlocked && Action != HeroAction.Death)
                {
                    _ultPulseTimer -= dt;
                    if (_ultPulseTimer <= 0f)
                    {
                        _ultPulseTimer = 0.85f;
                        _gm.TriggerThunderGodAutoBolt();
                    }
                }
            }
            if (_musouLight != null) _musouLight.intensity = IsMusouActive ? 1.85f : (GoldenShieldTimer > 0f ? 1.3f : 0f);
            if (_musouLight != null)
            {
                _musouLight.color = IsMusouActive
                    ? (ActiveUltimateId == "sk_h_thundergod" ? new Color(0.35f, 0.88f, 1.0f) : ActiveUltimateId == "sk_h_shuradomain" ? new Color(1.0f, 0.18f, 0.34f) : new Color(1f, 0.45f, 0.25f))
                    : new Color(1f, 0.88f, 0.32f);
            }

            if (!inputBlocked && Action != HeroAction.Death && Action != HeroAction.Victory)
            {
                HandleInput(dt, townOnly);
            }

            // Active Skill Multi-Hit Ticks!
            StepActiveSkillLogic(dt);

            // Physics & Platforms
            float prevY = Y;
            bool lockZeroGravity = Action == HeroAction.Dash
                || (Action == HeroAction.SkillBlazeDash && ActiveSkillId == "sk_i_blazedash")
                || (Action == HeroAction.SkillDragon && ActiveSkillId == "sk_u_thunderblink");
            if (lockZeroGravity)
            {
                Vy = 0f;
            }
            else if (!Grounded || Vy > 0f)
            {
                Vy -= 28f * dt;
                Y += Vy * dt;
            }

            X += Vx * dt;
            if (Action == HeroAction.Idle || Action == HeroAction.Hurt || Action == HeroAction.Combo || Action == HeroAction.SkillRain || Action == HeroAction.Parry
                || (Action == HeroAction.SkillDragon && (ActiveSkillId == "sk_u_bloodspin" || ActiveSkillId == "sk_u_thunderblink"))
                || (Action == HeroAction.SkillBlazeDash && ActiveSkillId == "sk_i_shuraslam"))
                Vx = Mathf.Lerp(Vx, 0f, dt * 11f);
            X = Mathf.Clamp(X, _gm.ActiveMinX + 0.6f, _gm.ActiveMaxX - 0.6f);

            // Ground & Platform Landing
            bool landed = false;
            if (Vy <= 0f && _gm.CurrentStage != null && _gm.CurrentStage.platforms != null && !Input.GetKey(KeyCode.S))
            {
                foreach (var p in _gm.CurrentStage.platforms)
                {
                    if (X >= p.x0 - 0.2f && X <= p.x1 + 0.2f && prevY >= p.y - 0.12f && Y <= p.y + 0.12f)
                    { Y = p.y; Vy = 0f; landed = true; break; }
                }
            }
            if (!landed && Y <= 0f) { Y = 0f; Vy = 0f; landed = true; }

            if (landed)
            {
                if (!Grounded)
                {
                    Grounded = true; CanDoubleJump = true; _airComboCount = 0;
                    if (Action == HeroAction.PlungeSlam)
                    {
                        // [S+J] Plunging Meteor Slam Impact Shockwave!
                        Vx = 0f; Vy = 0f;
                        _gm.Sfx.Play("thunder", 0.72f); _gm.Sfx.Play("land", 0.85f);
                        _gm.AddCameraShake(0.24f);
                        Color slamCol = clsId == "class_thunder" ? new Color(0.25f, 2.25f, 3.0f, 1f)
                                      : clsId == "class_shura"   ? new Color(2.7f, 0.24f, 0.42f, 1f)
                                      : new Color(2.4f, 0.65f, 1.05f, 1f);
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X, Y + 0.55f, 0f), 0.40f, 1.65f, 0.34f, slamCol, 160f, null, 1.8f, 5.2f, order: 36);
                        _gm.Visuals.SpawnSparkBurst(new Vector3(X, Y + 0.4f, 0f), slamCol, 22, 8.5f, 0.35f);
                        int hits = _gm.DealHeroAoeDamage(X, Y + 0.9f, 4.2f, 1.48f, 5.5f, true, slamCol, launchVy: 4.5f, staggerDmg: 22f);
                        if (hits > 0) AddMusou(6.0f * hits);
                        EnterAction(HeroAction.Idle, true);
                    }
                    else if (Action == HeroAction.Jump || Action == HeroAction.Fall) EnterAction(HeroAction.Idle);
                }
            }
            else
            {
                Grounded = false;
                if (Action == HeroAction.Idle || Action == HeroAction.Run) EnterAction(HeroAction.Fall);
            }

            // Interactive Stage Sakura Wind Jump Pads (弹跳樱风阵)!
            if (_jumpPadCd <= 0f && Action != HeroAction.Death && Action != HeroAction.PlungeSlam && Y < 0.75f && _gm.Visuals.StageJumpPads.Count > 0)
            {
                foreach (var pad in _gm.Visuals.StageJumpPads)
                {
                    if (Mathf.Abs(X - pad.x) <= 1.25f)
                    {
                        _jumpPadCd = 0.55f;
                        Grounded = false; CanDoubleJump = true; _airComboCount = 0;
                        Vy = 17.6f;
                        EnterAction(HeroAction.Jump, true);
                        _gm.Sfx.Play("bounce", 0.82f);
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(pad.x, 0.65f, 0f), 0.35f, 1.45f, 0.35f, new Color(0.35f, 2.4f, 1.8f, 0.95f), 190f, Vector3.up * 3.5f, 1.5f, 4.5f, order: 35);
                        _gm.Visuals.SpawnSparkBurst(new Vector3(pad.x, 0.4f, 0f), new Color(0.42f, 1.0f, 0.80f) * 2.2f, 16, 7.5f, 0.36f);
                        break;
                    }
                }
            }

            // Sync Transform & Spine Rig!
            transform.position = new Vector3(X, Y, 0f);
            Rig.FacingSign = Facing;
            Rig.IsAirborne = !Grounded;
            Rig.FlashWhiteAmount = FlashTimer > 0f ? 0.85f : 0f;
            Color musouTint = ActiveUltimateId == "sk_h_thundergod" ? new Color(0.86f, 1.16f, 1.28f, 1f)
                            : ActiveUltimateId == "sk_h_shuradomain" ? new Color(1.28f, 0.86f, 0.94f, 1f)
                            : new Color(1.22f, 1.04f, 0.92f, 1f);
            Rig.GlobalTint = IsMusouActive ? musouTint
                           : (IsHoldingParry ? new Color(0.92f, 1.16f, 1.26f, 1f)
                           : (GoldenShieldTimer > 0f ? new Color(1.15f, 1.12f, 0.82f, 1f) : Color.white));
            Rig.StepAnimation(dt * (IsMusouActive ? 1.25f : 1f));
        }

        private void HandleInput(float dt, bool townOnly)
        {
            float moveX = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;

            bool busy = Action == HeroAction.SkillBlazeDash || Action == HeroAction.SkillDragon || Action == HeroAction.SkillRain || Action == HeroAction.Dash || Action == HeroAction.Hurt || Action == HeroAction.PlungeSlam || Action == HeroAction.Parry;

            KeyCode kAtk  = MusouSaveSystem.GetKey(_gm.Save, "attack");
            KeyCode kU    = MusouSaveSystem.GetKey(_gm.Save, "skill_u");
            KeyCode kI    = MusouSaveSystem.GetKey(_gm.Save, "skill_i");
            KeyCode kO    = MusouSaveSystem.GetKey(_gm.Save, "skill_o");
            KeyCode kQ    = MusouSaveSystem.GetKey(_gm.Save, "talisman");
            KeyCode kH    = MusouSaveSystem.GetKey(_gm.Save, "ultimate");
            KeyCode kL    = MusouSaveSystem.GetKey(_gm.Save, "parry");
            KeyCode kDash = MusouSaveSystem.GetKey(_gm.Save, "dash");
            KeyCode kE    = MusouSaveSystem.GetKey(_gm.Save, "flask");

            // Allow testing combat combos & skills in Main Town too (for live Training Dummy DPS testing!)
            bool allowSkills = !townOnly || Mathf.Abs(X - _gm.Visuals.TownDummyX) < 12.5f;
            if (allowSkills)
            {
                // [H] MUSOU AWAKENING BURST!
                if (Input.GetKeyDown(kH) && Musou >= MaxMusou - 0.5f && !IsMusouActive) { TriggerMusouBurst(); return; }
                // [E] Healing Gourd Flask (combat only)
                if (!townOnly && Input.GetKeyDown(kE)) _gm.TryUseFlask();
                // [Q] Equipped Boss Talisman Ultimate!
                if (Input.GetKeyDown(kQ) && TalismanCooldown <= 0f && !busy) { TriggerTalisman(); return; }
                // [U] Equipped Slot 0 Skill
                if (Input.GetKeyDown(kU) && TryConsumeSkill(0) && !busy) { StartEquippedSlotU(); return; }
                // [I] Equipped Slot 1 Skill
                if (Input.GetKeyDown(kI) && TryConsumeSkill(1) && !busy) { StartEquippedSlotI(); return; }
                // [O] Equipped Slot 2 Skill
                if (Input.GetKeyDown(kO) && TryConsumeSkill(2) && !busy) { StartEquippedSlotO(); return; }
                // [Shift] Fast Dash (canceling Parry stance with Dash still enforces the 3.0s Parry cooldown!)
                bool dashPressed = Input.GetKeyDown(kDash) || (kDash == KeyCode.LeftShift && Input.GetKeyDown(KeyCode.RightShift));
                if (dashPressed && _dashCd <= 0f && Action != HeroAction.Dash && Action != HeroAction.SkillBlazeDash && Action != HeroAction.PlungeSlam)
                {
                    if (Action == HeroAction.Parry) EndParryStance();
                    if (Mathf.Abs(moveX) > 0.1f) Facing = moveX > 0f ? 1f : -1f;
                    _dashCd = 0.85f;
                    Vx = Facing * 17.5f; Vy = 0f; InvulnTimer = Mathf.Max(InvulnTimer, 0.22f);
                    EnterAction(HeroAction.Dash, true);
                    _gm.Sfx.Play("dash");
                    _gm.Visuals.SpawnSpineGhost(Rig, new Color(0.55f, 2.2f, 2.8f, 0.9f), 0.24f);
                    return;
                }
                // [L] Hold-to-Parry Stance (Hold up to 1.0s, 3.0s Cooldown!)
                if (Input.GetKeyDown(kL) && !busy && Action != HeroAction.Parry && ParryCooldown <= 0f)
                {
                    if (Mathf.Abs(moveX) > 0.1f) Facing = moveX > 0f ? 1f : -1f;
                    BeginParryStance();
                    return;
                }
                // [J] 3-Hit Ground Combo OR Air 2-Hit Juggle Combo OR [S + J] Plunging Meteor Slam!
                if (Input.GetKeyDown(kAtk))
                {
                    if (!Grounded && !busy && (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) && Y > 0.55f)
                    {
                        Vx = Facing * 3.0f; Vy = -26.5f;
                        EnterAction(HeroAction.PlungeSlam, true);
                        _gm.Sfx.Play("dash", 0.9f);
                        _gm.Visuals.SpawnSpineGhost(Rig, new Color(2.6f, 0.72f, 0.95f, 0.9f), 0.22f);
                        return;
                    }
                    if (!Grounded && Action != HeroAction.Combo && !busy && _airComboCount < 2)
                    {
                        if (Mathf.Abs(moveX) > 0.1f) Facing = moveX > 0f ? 1f : -1f;
                        _airComboCount++;
                        Vy = Mathf.Max(Vy, 3.8f); // Crisp air-juggle stall!
                        ComboStep = _airComboCount; _comboQueued = false; _comboHitDone = false;
                        EnterAction(HeroAction.Combo, true);
                        PlayClassSlashSfx(0.9f);
                        return;
                    }
                    if (Action == HeroAction.Combo) _comboQueued = true;
                    else if (!busy)
                    {
                        if (Mathf.Abs(moveX) > 0.1f) Facing = moveX > 0f ? 1f : -1f;
                        ComboStep = 1; _comboQueued = false; _comboHitDone = false;
                        EnterAction(HeroAction.Combo, true);
                        PlayClassSlashSfx(0.85f);
                    }
                }
            }

            // [W / Space] Jump & 360° Double Jump
            if ((Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) && !busy)
            {
                if (Grounded)
                {
                    Grounded = false; Vy = 12.6f;
                    EnterAction(HeroAction.Jump, true);
                    _gm.Sfx.Play("jump");
                }
                else if (CanDoubleJump)
                {
                    CanDoubleJump = false; Vy = 11.8f;
                    EnterAction(HeroAction.Jump, true);
                    Rig.SetAnimation(Rig.HasAnimation("double_jump") ? "double_jump" : "air_flip", false, 0.04f);
                    _gm.Sfx.Play("jump");
                    _gm.Visuals.SpawnSparkBurst(new Vector3(X, Y + 0.4f, 0f), new Color(1f, 0.72f, 0.90f) * 2.0f, 12, 5.5f, 0.3f);
                }
            }

            // Movement (slightly brisker stroll speed across spacious 3-screen Main Town!)
            if (!busy && Action != HeroAction.Parry)
            {
                float spd = townOnly ? 9.6f : (IsMusouActive ? 9.4f : 7.8f) * (Action == HeroAction.Combo ? 0.35f : 1f);
                if (Mathf.Abs(moveX) > 0.05f)
                {
                    Facing = moveX > 0f ? 1f : -1f;
                    Vx = Mathf.Lerp(Vx, moveX * spd, dt * 16f);
                    if (Grounded && Action == HeroAction.Idle) EnterAction(HeroAction.Run);
                }
                else
                {
                    Vx = Mathf.Lerp(Vx, 0f, dt * 14f);
                    if (Grounded && Action == HeroAction.Run) EnterAction(HeroAction.Idle);
                }
            }
        }

        private bool TryConsumeSkill(int idx)
        {
            var def = MusouSaveSystem.GetEquippedSkill(_gm.Save, idx);
            if (SkillCooldowns[idx] > 0f) return false;
            float mpCost = def.mpCost * (IsMusouActive ? 0.5f : 1f);
            if (Mp < mpCost) { _gm.HUD.ShowToast($"灵力不足（需要 {Mathf.CeilToInt(mpCost)} MP）"); return false; }
            var st = MusouSaveSystem.ComputeHeroStats(_gm.Save);
            if (st.HasEchoAffix && Random.value < st.EchoChance)
            {
                // 【太虚回响】Legendary Passive: refund 50% MP and instantly reset this skill's cooldown!
                Mp -= mpCost * 0.5f;
                SkillCooldowns[idx] = 0f;
                _gm.HUD.SpawnFloatText(new Vector3(X, Y + 3.0f, 0f), "✦ 太虚回响 · 冷却刷新! ✦", new Color(0.86f, 0.48f, 1.00f), 23);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.6f, 0f), 0.25f, 1.05f, 0.36f, new Color(1.8f, 0.55f, 2.6f, 0.80f), 160f, null, 1.2f, 4.2f, order: 20);
                return true;
            }
            Mp -= mpCost;
            SkillCooldowns[idx] = def.cooldown * (IsMusouActive ? 0.65f : 1f) * st.CdMult;
            return true;
        }

        public void StartEquippedSlotU()
        {
            var sk = MusouSaveSystem.GetEquippedSkill(_gm.Save, 0);
            ActiveSkillId = sk.id;
            int lv = _gm.Save.skillLevels[0];
            if (sk.id == "sk_u_thunderblink")
            {
                // 苍雷瞬狱闪: Blink behind nearest enemy + blazing cyan X-cross slash!
                _gm.Visuals.SpawnSpineGhost(Rig, new Color(0.45f, 2.3f, 3.0f, 0.92f), 0.30f);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X, Y + 1.6f, 0f), 0.35f, 1.35f, 0.28f, new Color(0.45f, 2.3f, 3.0f, 1f), 200f, null, 1.6f, 4.8f, order: 36);
                var tgt = _gm.FindNearestAliveEnemy(X, Y);
                if (tgt != null && Mathf.Abs(tgt.X - X) <= 12.0f)
                {
                    float behindSign = tgt.X >= X ? 1f : -1f;
                    X = Mathf.Clamp(tgt.X + behindSign * 1.85f, _gm.ActiveMinX + 0.8f, _gm.ActiveMaxX - 0.8f);
                    Facing = -behindSign;
                }
                else
                {
                    X = Mathf.Clamp(X + Facing * 5.2f, _gm.ActiveMinX + 0.8f, _gm.ActiveMaxX - 0.8f);
                }
                Vx = 0f; Vy = 0f;
                InvulnTimer = Mathf.Max(InvulnTimer, 0.38f);
                _skillTicksLeft = 2 + (lv >= 4 ? 1 : 0);
                _skillTickTimer = 0.02f;
                EnterAction(HeroAction.SkillDragon, true);
                Rig.SetAnimation(Rig.HasAnimation("skill_iai_ultimate") ? "skill_iai_ultimate" : "attack_slash", false, 0.02f);
                _gm.Sfx.Play("thunder", 0.85f); _gm.Sfx.Play("dash");
                _gm.Visuals.PulseImpact(0.55f, 0.9f);
            }
            else if (sk.id == "sk_u_bloodspin")
            {
                // 血月旋风斩: Super-armor crimson vortex pulling nearby foes in & slicing 5+ times with lifesteal!
                Vx = 0f;
                InvulnTimer = Mathf.Max(InvulnTimer, 0.22f);
                GoldenShieldTimer = Mathf.Max(GoldenShieldTimer, 0.65f);
                _skillTicksLeft = 5 + (lv >= 4 ? 1 : 0);
                _skillTickTimer = 0.02f;
                EnterAction(HeroAction.SkillDragon, true);
                Rig.SetAnimation(Rig.HasAnimation("attack_combo") ? "attack_combo" : "attack_slash", true, 0.03f);
                _gm.Sfx.Play("ultimate", 0.72f);
                _gm.Visuals.PulseImpact(0.52f, 0.85f);
            }
            else
            {
                StartSkillDragon();
            }
        }

        public void StartEquippedSlotI()
        {
            var sk = MusouSaveSystem.GetEquippedSkill(_gm.Save, 1);
            ActiveSkillId = sk.id;
            int lv = _gm.Save.skillLevels[1];
            if (sk.id == "sk_i_thunderdrop")
            {
                // 九天雷龙坠: High leap -> thunderous meteor slam erupting twin azure lightning waves!
                Grounded = false; Vy = 12.6f; Vx = Facing * 5.4f;
                InvulnTimer = Mathf.Max(InvulnTimer, 0.45f);
                _thunderDropSlammed = false;
                _skillTicksLeft = 1;
                _skillTickTimer = 0.16f;
                EnterAction(HeroAction.SkillBlazeDash, true);
                Rig.SetAnimation(Rig.HasAnimation("air_flip") ? "air_flip" : "jump", true, 0.03f);
                _gm.Sfx.Play("jump"); _gm.Sfx.Play("thunder", 0.55f);
                _gm.Visuals.PulseImpact(0.55f, 0.95f);
            }
            else if (sk.id == "sk_i_shuraslam")
            {
                // 修罗碎地波: Heavy stomp + giant piercing blood crescent + 3 cascading ground detonations!
                Vx = 0f;
                InvulnTimer = Mathf.Max(InvulnTimer, 0.34f);
                _skillTicksLeft = 1;
                _skillTickTimer = 0.06f;
                EnterAction(HeroAction.SkillBlazeDash, true);
                Rig.SetAnimation(Rig.HasAnimation("skill_iai_ultimate") ? "skill_iai_ultimate" : "attack_slash", false, 0.03f);
                _gm.Sfx.Play("ultimate", 0.82f);
                _gm.Visuals.PulseImpact(0.65f, 1.05f);
            }
            else
            {
                StartSkillBlazeDash();
            }
        }

        public void StartEquippedSlotO()
        {
            var sk = MusouSaveSystem.GetEquippedSkill(_gm.Save, 2);
            ActiveSkillId = sk.id;
            if (sk.id == "sk_o_thundercage")
            {
                // 万雷天牢阵: 3 rhythmic staggered sky lightning waves across the battlefield!
                Vx = 0f;
                InvulnTimer = Mathf.Max(InvulnTimer, 0.36f);
                _skillTicksLeft = 3;
                _skillTickTimer = 0.04f;
                EnterAction(HeroAction.SkillRain, true);
                _gm.Sfx.Play("ultimate", 0.88f);
                _gm.Visuals.PulseImpact(0.55f, 0.95f);
            }
            else if (sk.id == "sk_o_higanblades")
            {
                // 彼岸万剑狱: Summons 9-13 homing crimson vampire blades!
                Vx = 0f;
                InvulnTimer = Mathf.Max(InvulnTimer, 0.32f);
                _skillTicksLeft = 1;
                _skillTickTimer = 0.05f;
                EnterAction(HeroAction.SkillRain, true);
                _gm.Sfx.Play("ultimate", 0.88f);
                _gm.Visuals.PulseImpact(0.62f, 1.05f);
            }
            else
            {
                StartSkillRain();
            }
        }

        private void StartSkillDragon()
        {
            ActiveSkillId = "sk_u_dragon";
            int lv = _gm.Save.skillLevels[0];
            Grounded = false; Vy = 12.2f + lv * 0.45f; Vx = Facing * 4.5f;
            InvulnTimer = Mathf.Max(InvulnTimer, 0.26f);
            _skillTicksLeft = 3 + (lv >= 3 ? 1 : 0) + (lv >= 5 ? 1 : 0);
            _skillTickTimer = 0.02f;
            EnterAction(HeroAction.SkillDragon, true);
            _gm.Sfx.Play("ultimate", 0.75f);
            _gm.Visuals.PulseImpact(0.45f, 0.7f);
        }

        private void StartSkillBlazeDash()
        {
            ActiveSkillId = "sk_i_blazedash";
            int lv = _gm.Save.skillLevels[1];
            Vx = Facing * 17.6f; Vy = 0f;
            InvulnTimer = Mathf.Max(InvulnTimer, 0.42f);
            _skillTicksLeft = 3 + (lv >= 2 ? 1 : 0) + (lv >= 4 ? 1 : 0);
            _skillTickTimer = 0.02f;
            EnterAction(HeroAction.SkillBlazeDash, true);
            _gm.Sfx.Play("dash"); _gm.Sfx.Play("slash");
            _gm.Visuals.PulseImpact(0.60f, 1.0f);
        }

        private void StartSkillRain()
        {
            ActiveSkillId = "sk_o_sakurarain";
            int lv = _gm.Save.skillLevels[2];
            Vx = 0f;
            _skillTicksLeft = 3 + lv; // Lv.1 -> 4 waves, Lv.5 -> 8 waves!
            _skillTickTimer = 0.04f;
            EnterAction(HeroAction.SkillRain, true);
            _gm.Sfx.Play("ultimate");
            _gm.Visuals.PulseImpact(0.55f, 0.9f);
        }

        public void TriggerMusouBurst()
        {
            var ult = MusouSaveSystem.GetEquippedSkill(_gm.Save, 3);
            ActiveUltimateId = ult.id;
            Musou = MaxMusou;
            InvulnTimer = Mathf.Max(InvulnTimer, 0.72f);
            _gm.Sfx.Play("cutin", 0.88f); _gm.Sfx.Play("ultimate");
            _gm.TriggerHitStop(0.16f);
            _gm.Visuals.PulseImpact(0.95f, 1.55f);
            _gm.AddCameraShake(0.40f);

            if (ult.id == "sk_h_thundergod")
            {
                _musouMaxDuration = 9.0f;
                MusouActiveTimer = 9.0f;
                _ultPulseTimer = 0.45f;
                _gm.Sfx.Play("thunder", 0.95f);
                _gm.HUD.ShowUltimateCutIn("奥义 · 天罚雷神降！", "9 秒化身苍雷剑神：攻 +45% · 暴 +35% · 每 0.85 秒自动天雷轰杀！", new Color(0.32f, 0.88f, 1.00f, 1f));
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(X, 4.15f, 0f), 0.90f, 1.28f, 0.50f, new Color(0.10f, 1.45f, 2.75f, 0.90f), 0f, null, 2.0f, 6.8f, order: 20);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.55f, 0f), 0.40f, 1.65f, 0.62f, new Color(0.08f, 1.15f, 2.25f, 0.62f), 140f, null, 1.5f, 5.8f, order: 18);
                _gm.DealHeroAoeDamage(X, Y + 1.5f, 7.5f, 1.85f, 7.0f, true, new Color(0.22f, 0.88f, 1f), launchVy: 5.5f, staggerDmg: 36f);
            }
            else if (ult.id == "sk_h_shuradomain")
            {
                _musouMaxDuration = 9.0f;
                MusouActiveTimer = 9.0f;
                _ultPulseTimer = 99f;
                float healAmt = MaxHp * 0.35f;
                Hp = Mathf.Min(MaxHp, Hp + healAmt);
                _gm.HUD.ShowUltimateCutIn("奥义 · 血月修罗狱！", $"全屏血月爆破回血 +{Mathf.RoundToInt(healAmt)}！9 秒攻 +65% · 全程霸体 · 普攻附带血月剑波！", new Color(1.00f, 0.18f, 0.34f, 1f));
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.50f, 0f), 0.42f, 1.82f, 0.68f, new Color(1.55f, 0.14f, 0.28f, 0.72f), -120f, null, 1.6f, 6.6f, order: 18);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X, Y + 1.65f, 0f), 0.35f, 1.55f, 0.52f, new Color(1.75f, 0.18f, 0.34f, 0.72f), 190f, null, 1.8f, 6.2f, order: 19);
                _gm.Visuals.SpawnSparkBurst(new Vector3(X, Y + 1.8f, 0f), new Color(1f, 0.22f, 0.38f) * 2.2f, 38, 11.0f, 0.52f);
                _gm.DealHeroAoeDamage(X, Y + 1.5f, 10.5f, 2.35f, 8.5f, true, new Color(1f, 0.24f, 0.40f), launchVy: 6.2f, staggerDmg: 38f);
            }
            else
            {
                _musouMaxDuration = 8.5f;
                MusouActiveTimer = 8.5f;
                _ultPulseTimer = 99f;
                _gm.HUD.ShowUltimateCutIn("绯月无双 · 剑意觉醒！", "8.5 秒内攻击 +50% · 暴击 +25% · 耗蓝减半！", new Color(1.00f, 0.28f, 0.42f, 1f));
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.55f, 0f), 0.45f, 1.85f, 0.65f, new Color(1.55f, 0.42f, 0.25f, 0.78f), 110f, null, 1.4f, 6.0f, order: 19);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X, Y + 1.65f, 0f), 0.35f, 1.42f, 0.55f, new Color(1.75f, 0.68f, 0.26f, 0.76f), 180f, null, 1.6f, 6.2f, order: 20);
                _gm.DealHeroAoeDamage(X, Y + 1.5f, 6.2f, 1.65f, 7.5f, true, new Color(1f, 0.68f, 0.25f), staggerDmg: 28f);
            }
        }

        private void TriggerTalisman()
        {
            var tal = MusouSaveSystem.GetEquipped(_gm.Save, EquipSlot.Talisman);
            if (tal == null) { _gm.HUD.ShowToast("尚未装备法宝（击败 Boss 掉落）"); return; }
            var st = MusouSaveSystem.ComputeHeroStats(_gm.Save);
            TalismanCooldown = TalismanMaxCooldown * st.CdMult;
            float tierMult = (1f + (int)tal.rarity * 0.35f + tal.enhanceLevel * 0.14f) * st.SkillDmgMult;
            _gm.Sfx.Play("cutin", 0.80f); _gm.Sfx.Play("victory", 0.72f);
            _gm.TriggerHitStop(0.12f);
            _gm.Visuals.PulseImpact(0.75f, 1.2f);
            _gm.AddCameraShake(0.28f);

            if (tal.talismanId == "fan")
            {
                _gm.HUD.ShowUltimateCutIn("法宝奥义 · 雷鸣天狗扇！", "九天青雷轰击全场妖鬼并重创破防！", new Color(0.32f, 0.86f, 1.00f, 1f));
                _gm.TriggerTalismanLightningStorm(tierMult);
            }
            else if (tal.talismanId == "gong")
            {
                GoldenShieldTimer = 4.0f;
                _gm.HUD.ShowUltimateCutIn("法宝奥义 · 冥渊镇魂钟！", "金钟护体 4 秒减伤 75% · 震碎敌阵护盾！", new Color(1.00f, 0.76f, 0.28f, 1f));
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.6f, 0f), 0.4f, 2.4f, 0.55f, new Color(2.6f, 2.0f, 0.5f, 1f), 160f, null, 2.2f, 7f);
                _gm.DealHeroAoeDamage(X, Y + 1.5f, 7.2f, 1.55f * tierMult, 9f, true, new Color(1f, 0.85f, 0.32f), staggerDmg: 34f);
            }
            else if (tal.talismanId == "gourd")
            {
                _gm.HUD.ShowUltimateCutIn("法宝奥义 · 绯月妖葫芦！", "万刃吸魂 · 追踪重创并汲取生命！", new Color(1.00f, 0.32f, 0.52f, 1f));
                _gm.TriggerTalismanBloodGourd(tierMult);
            }
            else // bell
            {
                float healHp = MaxHp * 0.24f;
                float healMp = MaxMp * 0.20f;
                Hp = Mathf.Min(MaxHp, Hp + healHp); Mp = Mathf.Min(MaxMp, Mp + healMp);
                _gm.HUD.ShowUltimateCutIn("法宝奥义 · 净魂樱铃！", $"清越神铃回复 +{Mathf.RoundToInt(healHp)} HP · +{Mathf.RoundToInt(healMp)} MP！", new Color(0.42f, 0.96f, 0.78f, 1f));
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X, Y + 1.8f, 0f), 0.35f, 1.9f, 0.45f, new Color(0.55f, 2.5f, 2.8f, 1f), 180f, null, 2.0f, 6.5f);
                _gm.DealHeroAoeDamage(X, Y + 1.5f, 5.8f, 0.95f * tierMult, 7f, false, new Color(0.45f, 0.96f, 1f), staggerDmg: 22f);
            }
        }

        private void StepActiveSkillLogic(float dt)
        {
            if (Action == HeroAction.PlungeSlam)
            {
                _ghostCd -= dt;
                if (_ghostCd <= 0f) { _ghostCd = 0.05f; _gm.Visuals.SpawnSpineGhost(Rig, new Color(2.4f, 0.72f, 0.96f, 0.78f), 0.16f); }
                return;
            }
            if (Action == HeroAction.Combo)
            {
                if (!_comboHitDone && ActionTime >= 0.08f)
                {
                    _comboHitDone = true;
                    float mult = ComboStep == 3 ? 1.28f : (ComboStep == 2 ? 0.94f : 0.78f);
                    string clsId = _gm.Save != null ? _gm.Save.activeClassId : "class_sakura";
                    string waveRes = (clsId == "class_shura" || (IsMusouActive && ActiveUltimateId == "sk_h_shuradomain")) ? "Art/VFX/vfx_wave_crimson" : "Art/VFX/vfx_wave_sakura";
                    Color slashCol = (clsId == "class_thunder" || (IsMusouActive && ActiveUltimateId == "sk_h_thundergod")) ? new Color(0.28f, 2.25f, 3.0f, 1f)
                                   : (clsId == "class_shura" || (IsMusouActive && ActiveUltimateId == "sk_h_shuradomain")) ? new Color(2.7f, 0.22f, 0.38f, 1f)
                                   : new Color(2.4f, 0.65f, 1.05f, 1f);
                    _gm.Visuals.SpawnAdditiveFx(waveRes, new Vector3(X + Facing * 1.45f, Y + 1.65f, 0f),
                        0.45f, ComboStep == 3 ? 1.15f : 0.82f, 0.22f, slashCol, 0f,
                        new Vector3(Facing * 2.5f, 0f, 0f), 1.3f, 4.0f, 38, flipX: Facing < 0f);
                    if (IsMusouActive && ActiveUltimateId == "sk_h_shuradomain")
                    {
                        _gm.SpawnHeroBladeProjectile(X + Facing * 1.2f, Y + 1.65f, Facing * 16.5f, 0f, 0.82f,
                            "Art/VFX/vfx_wave_crimson", new Color(2.8f, 0.26f, 0.44f, 1f), 0.72f, homing: false, lifesteal: true);
                    }
                    int hits = _gm.DealHeroMeleeDamage(X, Y, Facing, 3.2f, mult, ComboStep == 3 ? 5.0f : 2.0f);
                    if (hits > 0)
                    {
                        Mp = Mathf.Min(MaxMp, Mp + 4.2f * hits);
                        AddMusou(4.5f * hits);
                    }
                }
                if (ActionTime >= 0.24f)
                {
                    if (_comboQueued && ComboStep < 3 && (Grounded || _airComboCount < 2))
                    {
                        if (!Grounded) { _airComboCount++; Vy = Mathf.Max(Vy, 3.5f); }
                        ComboStep++; _comboQueued = false; _comboHitDone = false;
                        EnterAction(HeroAction.Combo, true);
                        PlayClassSlashSfx(ComboStep == 3 ? 1.0f : 0.82f);
                    }
                    else EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
                }
            }
            else if (Action == HeroAction.SkillDragon)
            {
                int lv = _gm.Save.skillLevels[0];
                _skillTickTimer -= dt;
                if (ActiveSkillId == "sk_u_thunderblink")
                {
                    if (_skillTicksLeft > 0 && _skillTickTimer <= 0f)
                    {
                        _skillTicksLeft--; _skillTickTimer = 0.085f;
                        _gm.Sfx.Play("slash", 0.92f);
                        float ang = (_skillTicksLeft % 2 == 0) ? 35f : -35f;
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_sakura", new Vector3(X + Facing * 1.25f, Y + 1.65f, 0f),
                            0.62f, 1.42f, 0.24f, new Color(0.42f, 2.35f, 3.2f, 1f), 0f, Vector3.zero, 1.8f, 5.4f, 38, flipX: Facing < 0f, angleDeg: ang);
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X + Facing * 1.3f, Y + 1.65f, 0f),
                            0.38f, 1.38f, 0.25f, new Color(0.55f, 2.4f, 3.2f, 1f), 220f, null, 1.8f, 5.2f, order: 39);
                        int hits = _gm.DealHeroAoeDamage(X + Facing * 1.2f, Y + 1.6f, 3.8f, 0.88f + lv * 0.16f, 3.0f, true, new Color(0.45f, 0.94f, 1f), launchVy: 3.0f, staggerDmg: 22f + lv * 2f);
                        if (hits > 0) AddMusou(4.8f * hits);
                    }
                    if (_skillTicksLeft <= 0 && ActionTime >= 0.34f) EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
                }
                else if (ActiveSkillId == "sk_u_bloodspin")
                {
                    _gm.PullEnemiesToward(X, 6.4f, 9.8f, dt);
                    if (_skillTicksLeft > 0 && _skillTickTimer <= 0f)
                    {
                        _skillTicksLeft--; _skillTickTimer = 0.10f;
                        _gm.Sfx.Play("slash", 0.82f);
                        bool flip = (_skillTicksLeft % 2 == 0);
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_crimson", new Vector3(X, Y + 1.55f, 0f),
                            0.72f, 1.62f, 0.22f, new Color(2.8f, 0.26f, 0.44f, 1f), flip ? 220f : -220f, Vector3.zero, 2.0f, 5.6f, 38, flipX: flip);
                        _gm.Visuals.SpawnSpineGhost(Rig, new Color(2.8f, 0.26f, 0.44f, 0.82f), 0.18f);
                        int hits = _gm.DealHeroAoeDamage(X, Y + 1.55f, 4.1f, 0.56f + lv * 0.10f, 1.2f, false, new Color(1f, 0.26f, 0.44f), staggerDmg: 8f);
                        if (hits > 0)
                        {
                            Hp = Mathf.Min(MaxHp, Hp + MaxHp * 0.025f * hits);
                            AddMusou(3.4f * hits);
                        }
                    }
                    if (_skillTicksLeft <= 0 && ActionTime >= 0.58f) EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
                }
                else
                {
                    if (_skillTicksLeft > 0 && _skillTickTimer <= 0f)
                    {
                        _skillTicksLeft--; _skillTickTimer = 0.09f;
                        _gm.Sfx.Play("slash", 0.75f);
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_sakura", new Vector3(X + Facing * 0.9f, Y + 1.6f, 0f),
                            0.55f, 1.20f, 0.24f, new Color(0.75f, 2.3f, 2.8f, 1f), 140f, Vector3.up * 3.5f, 1.4f, 4.5f, 38, flipX: Facing < 0f, angleDeg: 45f);
                        _gm.Visuals.SpawnSpineGhost(Rig, new Color(0.6f, 2.2f, 2.8f, 0.85f), 0.22f);
                        int hits = _gm.DealHeroAoeDamage(X + Facing * 0.8f, Y + 1.6f, 3.4f, (0.58f + lv * 0.11f), 2.5f, false, new Color(0.55f, 0.95f, 1f), launchVy: 7.2f);
                        if (hits > 0) AddMusou(3.5f * hits);
                    }
                    if (_skillTicksLeft <= 0 && ActionTime >= 0.42f) EnterAction(HeroAction.Fall);
                }
            }
            else if (Action == HeroAction.SkillBlazeDash)
            {
                int lv = _gm.Save.skillLevels[1];
                _skillTickTimer -= dt;
                if (ActiveSkillId == "sk_i_thunderdrop")
                {
                    if (!_thunderDropSlammed && ActionTime >= 0.16f)
                    {
                        Vy = -26.5f; Vx *= 0.25f;
                        _gm.Visuals.SpawnSpineGhost(Rig, new Color(0.45f, 2.3f, 3.1f, 0.90f), 0.20f);
                    }
                    if (!_thunderDropSlammed && (Grounded && ActionTime >= 0.16f || ActionTime >= 0.36f))
                    {
                        _thunderDropSlammed = true;
                        Y = Mathf.Max(0f, Y); Vx = 0f; Vy = 0f;
                        _gm.Sfx.Play("thunder", 0.95f);
                        _gm.AddCameraShake(0.32f);
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_thunder_pillar", new Vector3(X, 4.15f, 0f), 0.90f, 1.28f, 0.44f, new Color(0.08f, 1.42f, 2.75f, 0.90f), 0f, null, 2.0f, 6.8f, order: 34);
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 0.55f, 0f), 0.32f, 1.38f, 0.42f, new Color(0.08f, 1.15f, 2.35f, 0.62f), 160f, null, 1.4f, 5.2f, order: 18);
                        int hits = _gm.DealHeroAoeDamage(X, Y + 1.5f, 4.8f, 1.48f + lv * 0.22f, 6.5f, true, new Color(0.42f, 0.94f, 1f), launchVy: 6.5f, staggerDmg: 32f + lv * 3f);
                        if (hits > 0) AddMusou(6.5f * hits);
                        // Twin ground-rolling piercing cyan thunder waves left & right!
                        float waveMult = 0.85f + lv * 0.14f;
                        _gm.SpawnHeroBladeProjectile(X + 0.8f, Y + 1.15f,  15.5f, 0f, waveMult, "Art/VFX/vfx_wave_sakura", new Color(0.45f, 2.35f, 3.2f, 1f), 0.82f);
                        _gm.SpawnHeroBladeProjectile(X - 0.8f, Y + 1.15f, -15.5f, 0f, waveMult, "Art/VFX/vfx_wave_sakura", new Color(0.45f, 2.35f, 3.2f, 1f), 0.82f);
                    }
                    if (_thunderDropSlammed && ActionTime >= 0.48f) EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
                }
                else if (ActiveSkillId == "sk_i_shuraslam")
                {
                    if (_skillTicksLeft > 0 && _skillTickTimer <= 0f)
                    {
                        _skillTicksLeft--;
                        _gm.Sfx.Play("slash", 0.95f);
                        _gm.AddCameraShake(0.28f);
                        float mult = 1.15f + lv * 0.18f;
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_crimson", new Vector3(X + Facing * 1.4f, Y + 1.55f, 0f),
                            0.70f, 1.65f, 0.30f, new Color(2.9f, 0.26f, 0.42f, 1f), 0f, Vector3.zero, 2.2f, 6.2f, 38, flipX: Facing < 0f);
                        _gm.SpawnHeroBladeProjectile(X + Facing * 1.2f, Y + 1.5f, Facing * 16.0f, 0f, mult,
                            "Art/VFX/vfx_wave_crimson", new Color(2.9f, 0.28f, 0.44f, 1f), 0.96f, homing: false, lifesteal: true);
                        // 3 Cascading Crimson Blood-Flame Ground Detonations advancing forward!
                        for (int k = 0; k < 3; k++)
                            _gm.SpawnHeroDelayedBloodBlast(X + Facing * (3.0f + k * 2.85f), 0.12f + k * 0.13f, 0.82f + lv * 0.14f);
                        int hits = _gm.DealHeroAoeDamage(X + Facing * 1.6f, Y + 1.5f, 3.4f, 0.85f + lv * 0.12f, 5.0f, true, new Color(1f, 0.28f, 0.42f), staggerDmg: 18f);
                        if (hits > 0) AddMusou(5.0f * hits);
                    }
                    if (_skillTicksLeft <= 0 && ActionTime >= 0.44f) EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
                }
                else
                {
                    if (_skillTicksLeft > 0 && _skillTickTimer <= 0f)
                    {
                        _skillTicksLeft--; _skillTickTimer = 0.085f;
                        _gm.Sfx.Play("slash", 0.85f);
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_crimson", new Vector3(X + Facing * 1.2f, Y + 1.65f, 0f),
                            0.60f, 1.35f, 0.26f, new Color(2.8f, 0.55f, 0.45f, 1f), 0f, Vector3.zero, 1.8f, 5.2f, 38, flipX: Facing < 0f);
                        _gm.Visuals.SpawnSpineGhost(Rig, new Color(2.8f, 0.65f, 0.45f, 0.9f), 0.26f);
                        int hits = _gm.DealHeroAoeDamage(X, Y + 1.6f, 3.7f, (0.68f + lv * 0.13f), Facing * 4.0f, false, new Color(1f, 0.52f, 0.35f));
                        if (hits > 0) AddMusou(4.0f * hits);
                    }
                    if (ActionTime >= 0.42f) { Vx *= 0.25f; EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall); }
                }
            }
            else if (Action == HeroAction.SkillRain)
            {
                int lv = _gm.Save.skillLevels[2];
                _skillTickTimer -= dt;
                if (ActiveSkillId == "sk_o_thundercage")
                {
                    if (_skillTicksLeft > 0 && _skillTickTimer <= 0f)
                    {
                        int wave = 3 - _skillTicksLeft;
                        _skillTicksLeft--; _skillTickTimer = 0.18f;
                        if (wave == 0)
                            _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 1.65f, 0f), 0.30f, 1.15f, 0.42f, new Color(0.08f, 1.15f, 2.35f, 0.58f), 130f, null, 1.2f, 4.6f, order: 18);
                        _gm.TriggerSkyThunderCage(lv, wave);
                    }
                    if (_skillTicksLeft <= 0 && ActionTime >= 0.56f) EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
                }
                else if (ActiveSkillId == "sk_o_higanblades")
                {
                    if (_skillTicksLeft > 0 && _skillTickTimer <= 0f)
                    {
                        _skillTicksLeft--;
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X, Y + 2.0f, 0f), 0.40f, 1.85f, 0.48f, new Color(2.8f, 0.25f, 0.44f, 0.90f), -140f, null, 1.8f, 6.0f, order: 20);
                        _gm.TriggerHiganbanaBladeBarrage(lv);
                    }
                    if (_skillTicksLeft <= 0 && ActionTime >= 0.48f) EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
                }
                else
                {
                    if (_skillTicksLeft > 0 && _skillTickTimer <= 0f)
                    {
                        _skillTicksLeft--; _skillTickTimer = 0.07f;
                        _gm.Sfx.Play("slash", 0.65f);
                        float ang = Random.Range(-14f, 18f);
                        float rad = ang * Mathf.Deg2Rad;
                        float spd = 15.5f;
                        _gm.SpawnHeroBladeProjectile(X + Facing * 1.0f, Y + 1.2f + Random.Range(0f, 1.4f),
                            Facing * Mathf.Cos(rad) * spd, Mathf.Sin(rad) * spd, 0.54f + lv * 0.11f,
                            "Art/VFX/vfx_wave_sakura", new Color(2.5f, 0.58f, 1.15f, 1f), 0.62f);
                    }
                    if (_skillTicksLeft <= 0 && ActionTime >= 0.45f) EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
                }
            }
            else if (Action == HeroAction.Dash && ActionTime >= 0.24f)
            {
                Vx *= 0.35f; EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
            }
            else if (Action == HeroAction.Parry)
            {
                if (_parryCountered)
                {
                    if (ActionTime >= 0.26f)
                    {
                        _parryCountered = false;
                        EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
                    }
                }
                else
                {
                    KeyCode kL = MusouSaveSystem.GetKey(_gm.Save, "parry");
                    bool stillHeld = _showcaseForceHoldParry || Input.GetKey(kL);
                    Vx = Mathf.Lerp(Vx, 0f, dt * 16f);

                    if (!_parryReflectedProj)
                        ParryWindow = Mathf.Max(0f, ParryMaxHold - ActionTime);

                    _parryAuraTimer -= dt;
                    if (_parryAuraTimer <= 0f)
                    {
                        _parryAuraTimer = 0.20f;
                        _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X + Facing * 0.58f, Y + 1.68f, 0f), 0.24f, 0.58f, 0.24f, new Color(0.32f, 1.85f, 2.55f, 0.76f), -140f, null, 0.75f, 3.0f, order: 35);
                        _gm.Visuals.SpawnSparkBurst(new Vector3(X + Facing * 0.65f, Y + 1.72f, 0f), new Color(0.65f, 2.2f, 2.7f), 4, 3.6f, 0.20f);
                    }

                    bool reflectDone = _parryReflectedProj && ParryWindow <= 0f;
                    bool releasedEarly = !stillHeld && ActionTime >= ParryMinTapHold;
                    bool maxHoldReached = ActionTime >= ParryMaxHold;
                    if (reflectDone || releasedEarly || maxHoldReached)
                        EndParryStance();
                }
            }
            else if (Action == HeroAction.Hurt && ActionTime >= 0.26f)
            {
                EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
            }
        }

        private void BeginParryStance()
        {
            ParryWindow = ParryMaxHold;
            _parryCountered = false;
            _parryReflectedProj = false;
            _parryAuraTimer = 0.16f;
            Vx *= 0.2f;
            EnterAction(HeroAction.Parry, true);
            _gm.Sfx.Play("glint", 0.78f);
            _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X + Facing * 0.72f, Y + 1.72f, 0f), 0.22f, 0.96f, 0.28f, new Color(0.42f, 2.15f, 2.85f, 0.95f), 160f, null, 1.3f, 4.2f, order: 36);
            _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_magic_seal", new Vector3(X + Facing * 0.62f, Y + 1.65f, 0f), 0.26f, 0.68f, 0.34f, new Color(2.4f, 1.9f, 0.6f, 0.85f), -120f, null, 0.9f, 3.4f, order: 35);
        }

        private void EndParryStance()
        {
            ParryWindow = 0f;
            _parryReflectedProj = false;
            _showcaseForceHoldParry = false;
            ParryCooldown = ParryCooldownDur;
            EnterAction(Grounded ? HeroAction.Idle : HeroAction.Fall);
        }

        public void OnParryProjectileSuccess()
        {
            _parryReflectedProj = true;
            ParryWindow = Mathf.Min(ParryWindow, 0.18f); // Short multi-arrow grace window, then triggers full 3.0s CD!
        }

        public void ForceStartParryForShowcase(bool hold)
        {
            _showcaseForceHoldParry = hold;
            if (hold) { ParryCooldown = 0f; BeginParryStance(); }
            else if (Action == HeroAction.Parry) EndParryStance();
        }

        public void AddMusou(float amt)
        {
            if (IsMusouActive) return;
            var st = MusouSaveSystem.ComputeHeroStats(_gm.Save);
            Musou = Mathf.Min(MaxMusou, Musou + amt * st.MusouGainMult);
        }

        public void ReceiveHit(float rawDmg, float knockDir, MusouEnemyController attacker = null)
        {
            if (Action == HeroAction.Death || InvulnTimer > 0f) return;

            if (ParryWindow > 0f)
            {
                // High-reward Parry Counter -> Massive Boss Guard Break + Instant Counter Slash + 3.0s Cooldown!
                InvulnTimer = 0.48f;
                ParryWindow = 0f;
                _parryCountered = true;
                _parryReflectedProj = false;
                _showcaseForceHoldParry = false;
                ParryCooldown = ParryCooldownDur;
                Action = HeroAction.Parry;
                ActionTime = 0f;
                Mp = Mathf.Min(MaxMp, Mp + 22f);
                AddMusou(24f);
                _gm.Sfx.Play("parry", 0.95f);
                _gm.TriggerHitStop(0.09f);
                _gm.AddCameraShake(0.30f);
                _gm.Visuals.PulseImpact(0.85f, 1.35f);
                Rig.SetAnimation("attack_slash", false, 0.02f);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_parry_star", new Vector3(X + Facing * 0.85f, Y + 1.8f, 0f), 0.35f, 1.75f, 0.38f, new Color(2.8f, 2.2f, 0.7f, 1f), 220f, null, 2.2f, 6.5f);
                _gm.Visuals.SpawnAdditiveFx("Art/VFX/vfx_wave_sakura", new Vector3(X + Facing * 1.4f, Y + 1.7f, 0f), 0.5f, 1.35f, 0.26f, new Color(2.8f, 2.1f, 0.65f, 1f), 0f, new Vector3(Facing * 3f, 0f, 0f), 1.4f, 4.5f, 39, flipX: Facing < 0f);
                _gm.HUD.SpawnFloatText(new Vector3(X, Y + 3.1f, 0f), "★ 完美见切！重破护盾 +24无双 ★", new Color(1f, 0.88f, 0.32f), 27);
                if (attacker != null)
                {
                    var st = MusouSaveSystem.ComputeHeroStats(_gm.Save);
                    attacker.TakeDamage(st.Atk * 1.85f, true, -attacker.Facing * 6.0f, 0f, staggerDmg: 45f);
                    if (st.HasPhantomAffix)
                    {
                        Mp = Mathf.Min(MaxMp, Mp + st.PhantomMpGain);
                        _gm.SpawnHeroBladeProjectile(X + Facing * 0.9f, Y + 1.65f, Facing * 16.5f, 0f, 1.35f, "Art/VFX/vfx_wave_sakura", new Color(0.55f, 2.4f, 2.2f, 1f), 0.78f, homing: true);
                    }
                }
                return;
            }

            var stDef = MusouSaveSystem.ComputeHeroStats(_gm.Save);
            // Real 身法闪避 (Dodge Chance) + 【幻影流光】Counter Moon-Wave!
            if (Random.value < stDef.DodgePct)
            {
                InvulnTimer = 0.30f;
                _gm.Sfx.Play("dash", 0.65f);
                _gm.Visuals.SpawnSpineGhost(Rig, new Color(0.55f, 2.4f, 2.2f, 0.85f), 0.24f);
                _gm.HUD.SpawnFloatText(new Vector3(X, Y + 2.85f, 0f), stDef.HasPhantomAffix ? "✦ 幻影闪避 · 反斩! ✦" : "✦ 身法闪避! ✦", new Color(0.52f, 0.98f, 0.82f), 24);
                if (stDef.HasPhantomAffix)
                {
                    Mp = Mathf.Min(MaxMp, Mp + stDef.PhantomMpGain);
                    _gm.SpawnHeroBladeProjectile(X + Facing * 0.8f, Y + 1.65f, Facing * 16.0f, 0f, 1.25f, "Art/VFX/vfx_wave_sakura", new Color(0.55f, 2.4f, 2.2f, 1f), 0.72f, homing: true);
                }
                return;
            }

            float dmg = (GoldenShieldTimer > 0f ? rawDmg * 0.25f : rawDmg) * (1f - stDef.DefReductionPct) * stDef.DmgTakenMult;
            Hp = Mathf.Max(0f, Hp - dmg);
            InvulnTimer = 0.48f;
            FlashTimer = 0.20f;
            Vx = knockDir * 4.5f;
            _gm.Sfx.Play("hurt");
            _gm.AddCameraShake(0.20f);
            _gm.HUD.SpawnFloatText(new Vector3(X, Y + 2.6f, 0f), $"-{Mathf.RoundToInt(dmg)}", new Color(1f, 0.32f, 0.42f), 26);

            if (Hp <= 0f)
            {
                EnterAction(HeroAction.Death, true);
                _gm.OnPlayerDefeated();
            }
            else if (GoldenShieldTimer <= 0f && !IsMusouActive)
            {
                EnterAction(HeroAction.Hurt, true);
            }
        }

        private void PlayClassSlashSfx(float vol)
        {
            string cls = _gm.Save != null ? _gm.Save.activeClassId : "class_sakura";
            if (cls == "class_thunder") _gm.Sfx.Play("thunder_slash", vol);
            else if (cls == "class_shura") _gm.Sfx.Play("blood_slash", vol);
            else _gm.Sfx.Play("slash", vol);
        }

        public void EnterAction(HeroAction a, bool force = false)
        {
            if (Action == a && !force) return;
            Action = a; ActionTime = 0f;
            switch (a)
            {
                case HeroAction.Idle: Rig.SetAnimation("idle", true, 0.08f); break;
                case HeroAction.Run:  Rig.SetAnimation("run", true, 0.06f); break;
                case HeroAction.Jump: Rig.SetAnimation(Rig.HasAnimation("jump") ? "jump" : "air_rise", false, 0.04f); break;
                case HeroAction.Fall: Rig.SetAnimation(Rig.HasAnimation("air_fall") ? "air_fall" : "jump", true, 0.06f); break;
                case HeroAction.Combo:
                    string cname = ComboStep == 1 ? "attack_slash" : (ComboStep == 2 ? "attack_combo" : "skill_iai_ultimate");
                    Rig.SetAnimation(Rig.HasAnimation(cname) ? cname : "attack_slash", false, 0.04f);
                    break;
                case HeroAction.PlungeSlam:     Rig.SetAnimation(Rig.HasAnimation("air_flip") ? "air_flip" : "attack_slash", true, 0.03f); break;
                case HeroAction.SkillDragon:    Rig.SetAnimation(Rig.HasAnimation("air_flip") ? "air_flip" : "double_jump", true, 0.04f); break;
                case HeroAction.SkillBlazeDash: Rig.SetAnimation(Rig.HasAnimation("dash_evade") ? "dash_evade" : "attack_slash", false, 0.03f); break;
                case HeroAction.SkillRain:      Rig.SetAnimation(Rig.HasAnimation("skill_iai_ultimate") ? "skill_iai_ultimate" : "attack_combo", false, 0.04f); break;
                case HeroAction.Dash:           Rig.SetAnimation(Rig.HasAnimation("dash_evade") ? "dash_evade" : "run", false, 0.03f); break;
                case HeroAction.Parry:          Rig.SetAnimation(Rig.HasAnimation("guard_parry") ? "guard_parry" : "attack_slash", false, 0.03f); break;
                case HeroAction.Hurt:           Rig.SetAnimation("hurt", false, 0.04f); break;
                case HeroAction.Death:          Rig.SetAnimation("death", false, 0.06f); break;
                case HeroAction.Victory:        Rig.SetAnimation("victory", true, 0.10f); break;
            }
        }

        private void OnRigAnimComplete(string animName)
        {
            if (Action == HeroAction.Jump && !Grounded) EnterAction(HeroAction.Fall);
        }
    }
}
