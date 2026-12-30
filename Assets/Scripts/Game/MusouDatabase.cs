using System;
using System.Collections.Generic;
using UnityEngine;

namespace Yukine.Game
{
    public enum EquipSlot { Weapon, Armor, Accessory, Talisman }
    public enum ItemRarity
    {
        Common = 0,     // 凡品 (白)
        Rare = 1,       // 精良 (蓝)
        Epic = 2,       // 秘宝 (紫)
        Legendary = 3,  // 史诗 (橙)
        Mythic = 4,     // 神器 (红)
        Immortal = 5,   // 仙器 (青玉)
        Divine = 6,     // 圣器 (曜金)
        Chaos = 7,      // 混沌 (暗紫金)
        Primordial = 8, // 鸿蒙 (七彩仙光 · 可无限破界升阶!)
    }

    [Serializable]
    public class EquipSubStat
    {
        public string statId;   // atk_pct, hp_pct, def_flat, crit_rate, crit_dmg, armor_pen, skill_dmg, cdr, lifesteal, dodge, stagger_dmg, final_dmg, soul_luck
        public float value;
        public int rollGrade;   // 0=C, 1=B, 2=A, 3=S (Max Roll!)
        public bool locked;     // Lock this individual sub-stat line during reforging!
    }

    [Serializable]
    public class EquipItem
    {
        public string uid;
        public string templateId;
        public string name;
        public EquipSlot slot;
        public ItemRarity rarity;
        public int enhanceLevel;      // +0 .. +10 / +15 / +20
        public int ascensionTier;     // Endless Zao Meng Ascension (+0 .. +∞, every tier +22% base power!)
        public bool isLocked;         // Padlock protection against batch smelt & synthesis!
        public string iconRes;
        public string skinKey;        // For Weapon/Armor -> live Spine appearance! (academy/sakura/gothic/cyber/paladin)
        public string bonusEarKey;    // Optional ears on Legendary/Mythic Armor!
        public string talismanId;     // For Talisman slot -> bell / fan / gong / gourd
        public int atk;
        public int def;               // Base Armor DEF (physical & elemental damage mitigation!)
        public int maxHp;
        public int maxMp;
        public float critRate;        // 0.05 = 5%
        public float mpRegen;
        public string flavor;
        public string affixId;        // Unique Combat Legendary Passive on Epic+ gear (12 distinct passives!)
        public float affixRoll = 1f;  // Rolled passive potency multiplier (0.74..1.36, graded C/B/A/★S!)
        public int affixGrade = 1;    // 0=C, 1=B, 2=A, 3=★S
        public float baseQualityPct = 1f; // Average rolled base-stat quality (0.78..1.26!)
        public List<EquipSubStat> subStats = new List<EquipSubStat>(); // Multi-line graded C..S sub-stats (1..5 lines!)
        public string gemType;        // Legacy single-gem field (auto-migrated into the 4 independent slots below!)
        public int gemLevel;          // Legacy level (auto-migrated once)
        public int gemRubyLv;         // Independent Socket 1: 赤炎玉 (0..5) -> +10 ATK & +2% Gear ATK / Lv
        public int gemEmeraldLv;      // Independent Socket 2: 翠灵玉 (0..5) -> +65 HP & +10 DEF / Lv
        public int gemAmethystLv;     // Independent Socket 3: 紫电玉 (0..5) -> +1.5% Crit & +4% Crit DMG / Lv
        public int gemSapphireLv;     // Independent Socket 4: 玄冰玉 (0..5) -> +0.7 MP/s & +2% Skill DMG / Lv

        public void MigrateLegacyGem()
        {
            if (gemLevel > 0 && !string.IsNullOrEmpty(gemType))
            {
                int lv = Mathf.Clamp(gemLevel, 0, 5);
                switch (gemType)
                {
                    case "ruby":     gemRubyLv     = Mathf.Max(gemRubyLv, lv); break;
                    case "emerald":  gemEmeraldLv  = Mathf.Max(gemEmeraldLv, lv); break;
                    case "amethyst": gemAmethystLv = Mathf.Max(gemAmethystLv, lv); break;
                    case "sapphire": gemSapphireLv = Mathf.Max(gemSapphireLv, lv); break;
                }
                gemType = "";
                gemLevel = 0;
            }
            if (affixRoll <= 0.01f) affixRoll = 1f;
            if (baseQualityPct <= 0.01f) baseQualityPct = 1f;
        }

        public int GetGemLevel(string type)
        {
            MigrateLegacyGem();
            switch (type)
            {
                case "ruby":     return Mathf.Clamp(gemRubyLv, 0, 5);
                case "emerald":  return Mathf.Clamp(gemEmeraldLv, 0, 5);
                case "amethyst": return Mathf.Clamp(gemAmethystLv, 0, 5);
                case "sapphire": return Mathf.Clamp(gemSapphireLv, 0, 5);
                default: return 0;
            }
        }

        public void SetGemLevel(string type, int lv)
        {
            MigrateLegacyGem();
            lv = Mathf.Clamp(lv, 0, 5);
            switch (type)
            {
                case "ruby":     gemRubyLv = lv; break;
                case "emerald":  gemEmeraldLv = lv; break;
                case "amethyst": gemAmethystLv = lv; break;
                case "sapphire": gemSapphireLv = lv; break;
            }
        }

        public int TotalGemLevels { get { MigrateLegacyGem(); return gemRubyLv + gemEmeraldLv + gemAmethystLv + gemSapphireLv; } }

        public int GetGemInvestedSouls()
        {
            MigrateLegacyGem();
            int sum = 0;
            int[] lvs = { gemRubyLv, gemEmeraldLv, gemAmethystLv, gemSapphireLv };
            int[] costs = { 140, 260, 420, 640, 920 };
            for (int g = 0; g < 4; g++)
                for (int i = 0; i < Mathf.Clamp(lvs[g], 0, 5); i++) sum += costs[i];
            return sum;
        }

        public int MaxEnhanceLevel => rarity >= ItemRarity.Chaos ? 20 : (rarity >= ItemRarity.Immortal ? 15 : 10);
        public float EnhanceMult => 1f + enhanceLevel * 0.16f;
        public float AscensionMult => 1f + Mathf.Max(0, ascensionTier) * 0.22f;
        public float SafeAffixRoll => affixRoll > 0.01f ? affixRoll : 1f;
        public float SafeQualityPct => baseQualityPct > 0.01f ? baseQualityPct : 1f;
        public int ScaledBaseAtk => Mathf.RoundToInt(atk * EnhanceMult * AscensionMult);
        public int GemBonusAtk { get { MigrateLegacyGem(); return gemRubyLv * 10 + Mathf.RoundToInt(ScaledBaseAtk * (gemRubyLv * 0.02f)); } }
        public int GemBonusDef { get { MigrateLegacyGem(); return gemEmeraldLv * 10; } }
        public int GemBonusHp { get { MigrateLegacyGem(); return gemEmeraldLv * 65; } }
        public float GemBonusCrit { get { MigrateLegacyGem(); return gemAmethystLv * 0.015f; } }
        public float GemBonusCritDmg { get { MigrateLegacyGem(); return gemAmethystLv * 0.04f; } }
        public float GemBonusMpRegen { get { MigrateLegacyGem(); return gemSapphireLv * 0.7f; } }
        public float GemBonusSkillDmg { get { MigrateLegacyGem(); return gemSapphireLv * 0.02f; } }

        public int EffectiveAtk => ScaledBaseAtk + GemBonusAtk;
        public int EffectiveDef => Mathf.RoundToInt(def * EnhanceMult * AscensionMult) + GemBonusDef;
        public int EffectiveHp => Mathf.RoundToInt(maxHp * EnhanceMult * AscensionMult) + GemBonusHp;
        public int EffectiveMp => Mathf.RoundToInt(maxMp * EnhanceMult * AscensionMult);
        public float EffectiveCrit => Mathf.Clamp(critRate + enhanceLevel * 0.007f + ascensionTier * 0.014f + GemBonusCrit, 0f, 0.55f);
        public float EffectiveMpRegen => mpRegen * AscensionMult + GemBonusMpRegen;

        public string QualityTag => SafeQualityPct >= 1.16f ? "★神胚" : (SafeQualityPct >= 1.06f ? "极品胚" : (SafeQualityPct >= 0.94f ? "精良胚" : "凡胚"));

        public int GetPowerScore()
        {
            MigrateLegacyGem();
            int affixVal = string.IsNullOrEmpty(affixId) ? 0 : Mathf.RoundToInt((180 + (int)rarity * 65) * SafeAffixRoll);
            int subVal = 0;
            if (subStats != null)
                foreach (var ss in subStats)
                    subVal += 85 + ss.rollGrade * 75 + (int)rarity * 25;
            int gemExtraPwr = Mathf.RoundToInt(GemBonusCritDmg * 750f + GemBonusSkillDmg * 900f + GemBonusMpRegen * 36f);
            return EffectiveAtk * 8 + EffectiveDef * 5 + EffectiveHp * 2 + EffectiveMp * 3 + Mathf.RoundToInt(EffectiveCrit * 1200f)
                 + gemExtraPwr + (int)rarity * 120 + enhanceLevel * 65 + ascensionTier * 420 + affixVal + subVal;
        }

        public int GetSmeltStones() => 2 + (int)rarity * 3 + enhanceLevel * 2 + ascensionTier * 6;
        public int GetSmeltSouls() => 14 + (int)rarity * 22 + enhanceLevel * 16 + ascensionTier * 70 + Mathf.RoundToInt(GetGemInvestedSouls() * 0.50f);
        public int GetSmeltDust()
        {
            int baseD = rarity == ItemRarity.Common ? 0
                      : rarity == ItemRarity.Rare ? 3
                      : rarity == ItemRarity.Epic ? 7
                      : rarity == ItemRarity.Legendary ? 14
                      : rarity == ItemRarity.Mythic ? 24
                      : 34 + ((int)rarity - 5) * 12;
            return baseD + ascensionTier * 14;
        }

        public string DisplayTitle
        {
            get
            {
                string asc = ascensionTier > 0 ? $" [破界·{ascensionTier}阶]" : "";
                string enh = enhanceLevel > 0 ? $" +{enhanceLevel}" : "";
                return $"{name}{asc}{enh}";
            }
        }
    }

    [Serializable]
    public class SkillDef
    {
        public string id;
        public string classId;
        public int index;            // 0=U, 1=I, 2=O, 3=H
        public string keyLabel;
        public string name;
        public string iconRes;
        public float mpCost;
        public float cooldown;
        public string desc;
        public Color elemCol;
    }

    public struct JobClassDef
    {
        public string id;
        public string name;
        public string title;
        public string badgeIconRes;
        public Color themeCol;
        public int unlockSouls;
        public int unlockScrolls;
        public int reqClearStageIdx; // -1 = no gate, 2 = clear Stage 3, 5 = clear Stage 6 (or Hell/Tower F8)
        public string unlockGateDesc;
        public string passiveTitle;
        public string passiveDesc;
        public string[] defaultSkillIds; // [U, I, O, H]
    }

    [Serializable]
    public class PlatformSpec
    {
        public float x0, x1, y;
        public bool isPagoda;
    }

    [Serializable]
    public class StageEnemySpec
    {
        public string type;
        public float offsetX;
        public bool isElite;
        public bool isBoss;
        public string customName;
    }

    [Serializable]
    public class StageZoneSpec
    {
        public float triggerX;
        public float lockMinX, lockMaxX;
        public string bannerTitle;
        public StageEnemySpec[] enemies;
    }

    [Serializable]
    public class StageDef
    {
        public int stageIndex;       // 0..8 (9 Chapters across 3 Acts!)
        public string actName;       // "第一幕 · 苇原古都" / "第二幕 · 鬼界深渊" / "第三幕 · 妖皇天守"
        public string code;          // "第一关"
        public string title;         // "千本鸟居参道"
        public string subtitle;
        public string nativeEcology; // Strict biome-native yokai species in this realm!
        public string loreSummary;   // Worldbuilding chapter story hook!
        public string theme;         // torii / rooftops / bridge / well / volcano / snow / thunder / summit / higanbana
        public string bgResource;
        public Color lightColor;
        public float lightIntensity;
        public bool isDarkCavern;
        public int recLevel;
        public int recPower;
        public float stageLength;
        public bool isTowerFloor;
        public int towerFloor;
        public bool isPetRealm;
        public string petRealmPetId;
        public bool isBossRush;
        public int bossRushTier;     // 0=修罗 / 1=炼狱 / 2=鸿蒙绝境
        public string bossDisplayName;
        public string bossPortraitRes;
        public string dropSummary;
        public Vector2 mapCoord;     // Position on World Map canvas
        public PlatformSpec[] platforms;
        public StageZoneSpec[] zones;
        public string signatureTalismanId;
        public int baseSoulReward;
        public int baseExpReward;
        public int baseStoneReward;
    }

    /// <summary>
    /// Complete 《造梦西游》-Style Stage-Select Action RPG Database:
    /// - 6 Handcrafted Stages across 6 Distinct Japanese Dark-Fantasy Biomes
    /// - 5-Tier Randomized Loot Generator (Common -> Mythic) with live Yukine Spine Skin bindings!
    /// - 4 Upgradeable Active Skills (Lv.1-Lv.5) + 4 Active Boss Talismans [Q]
    /// </summary>
    public static class MusouDatabase
    {
        public static readonly Color[] RarityColors =
        {
            new Color(0.92f, 0.92f, 0.95f, 1f), // 0 Common     (凡品 · 白)
            new Color(0.38f, 0.78f, 1.00f, 1f), // 1 Rare       (精良 · 蓝)
            new Color(0.84f, 0.45f, 1.00f, 1f), // 2 Epic       (秘宝 · 紫)
            new Color(1.00f, 0.68f, 0.22f, 1f), // 3 Legendary  (史诗 · 橙)
            new Color(1.00f, 0.28f, 0.42f, 1f), // 4 Mythic     (神器 · 红)
            new Color(0.24f, 0.96f, 0.84f, 1f), // 5 Immortal   (仙器 · 青玉)
            new Color(1.00f, 0.92f, 0.42f, 1f), // 6 Divine     (圣器 · 曜金)
            new Color(0.78f, 0.34f, 1.00f, 1f), // 7 Chaos      (混沌 · 紫金)
            new Color(1.00f, 0.56f, 0.92f, 1f), // 8 Primordial (鸿蒙 · 七彩)
        };

        public static readonly string[] RarityNames = { "凡品", "精良", "秘宝", "史诗", "神器", "仙器", "圣器", "混沌", "鸿蒙" };

        public static readonly JobClassDef[] JobClasses =
        {
            new JobClassDef {
                id = "class_sakura", name = "绯樱剑姬", title = "樱舞宗师 · 初始流派",
                badgeIconRes = "Art/MusouUI/skill_dragon", themeCol = new Color(1.00f, 0.56f, 0.78f, 1f),
                unlockSouls = 0, unlockScrolls = 0, reqClearStageIdx = -1, unlockGateDesc = "初始流派 · 免费开放",
                passiveTitle = "【流派被动 · 樱舞连心】",
                passiveDesc = "所有主动技能伤害 +15% · 灵力上限 +15 · 轻灵多段空中连斩！",
                defaultSkillIds = new[] { "sk_u_dragon", "sk_i_blazedash", "sk_o_sakurarain", "sk_h_musou" }
            },
            new JobClassDef {
                id = "class_thunder", name = "九霄雷刃", title = "苍雷剑豪 · 转职流派",
                badgeIconRes = "Art/MusouUI/skill_thunder_god", themeCol = new Color(0.38f, 0.90f, 1.00f, 1f),
                unlockSouls = 2200, unlockScrolls = 6, reqClearStageIdx = 2, unlockGateDesc = "需通关【第三关·月影朱红水廊】",
                passiveTitle = "【流派被动 · 雷鸣神速】",
                passiveDesc = "暴击率 +12% · 全技能冷却缩短 15% · 瞬移突进与高额天雷破防！",
                defaultSkillIds = new[] { "sk_u_thunderblink", "sk_i_thunderdrop", "sk_o_thundercage", "sk_h_thundergod" }
            },
            new JobClassDef {
                id = "class_shura", name = "幽冥鬼斩", title = "血月修罗 · 转职流派",
                badgeIconRes = "Art/MusouUI/skill_shura_domain", themeCol = new Color(1.00f, 0.28f, 0.42f, 1f),
                unlockSouls = 4800, unlockScrolls = 12, reqClearStageIdx = 5, unlockGateDesc = "需通关【第六关】或炼狱/妖塔8层",
                passiveTitle = "【流派被动 · 修罗血誓】",
                passiveDesc = "生命上限 +20% · 暴击伤害 +35% · 全技能命中自带 8% 强力吸血！",
                defaultSkillIds = new[] { "sk_u_bloodspin", "sk_i_shuraslam", "sk_o_higanblades", "sk_h_shuradomain" }
            },
        };

        public static JobClassDef GetJobClass(string classId)
        {
            foreach (var c in JobClasses) if (c.id == classId) return c;
            return JobClasses[0];
        }

        // Legacy default 4 skills array preserved for compatibility
        public static readonly SkillDef[] ActiveSkills =
        {
            new SkillDef { id = "sk_u_dragon",     classId = "class_sakura", index = 0, keyLabel = "U", name = "绯樱升龙斩", iconRes = "Art/MusouUI/skill_dragon",     mpCost = 24f, cooldown = 4.5f, elemCol = new Color(1.00f, 0.62f, 0.84f, 1f), desc = "腾空旋转挑飞妖群并连斩多段，空中可接连招！升级提升段数与爆发伤害。" },
            new SkillDef { id = "sk_i_blazedash",  classId = "class_sakura", index = 1, keyLabel = "I", name = "烈樱火魔闪", iconRes = "Art/MusouUI/skill_blazedash",  mpCost = 34f, cooldown = 7.2f, elemCol = new Color(1.00f, 0.56f, 0.36f, 1f), desc = "化作无敌绯影向前高速穿梭连斩 4 刀并留落樱爆痕（造梦火魔斩手感）！" },
            new SkillDef { id = "sk_o_sakurarain", classId = "class_sakura", index = 2, keyLabel = "O", name = "千本樱刃雨", iconRes = "Art/MusouUI/skill_sakurarain", mpCost = 42f, cooldown = 9.0f, elemCol = new Color(1.00f, 0.68f, 0.88f, 1f), desc = "向前方倾泻漫天穿透落樱剑气清屏！等级越高剑气数量越多、范围越广。" },
            new SkillDef { id = "sk_h_musou",      classId = "class_sakura", index = 3, keyLabel = "H", name = "绯月无双爆", iconRes = "Art/MusouUI/skill_musou",      mpCost = 0f,  cooldown = 1.0f, elemCol = new Color(1.00f, 0.78f, 0.32f, 1f), desc = "无双满 100% 释放！爆发绯金气场 8.5 秒：攻 +50%、暴 +25%、耗蓝减半！" },
        };

        // Complete 12-Skill Interchangeable Pool across ALL 3 Job Classes (3 choices per [U]/[I]/[O]/[H] slot!)
        public static readonly SkillDef[] AllSkills =
        {
            // --- SLOT 0 [U] ---
            ActiveSkills[0],
            new SkillDef { id = "sk_u_thunderblink", classId = "class_thunder", index = 0, keyLabel = "U", name = "苍雷瞬狱闪", iconRes = "Art/MusouUI/skill_thunder_blink", mpCost = 22f, cooldown = 4.2f, elemCol = new Color(0.40f, 0.92f, 1.00f, 1f), desc = "化作青雷瞬移至最近妖鬼身后斩出十字雷光劈，高额破防韧性并短暂无敌！" },
            new SkillDef { id = "sk_u_bloodspin",    classId = "class_shura",   index = 0, keyLabel = "U", name = "血月旋风斩", iconRes = "Art/MusouUI/skill_shura_spin",    mpCost = 26f, cooldown = 4.8f, elemCol = new Color(1.00f, 0.30f, 0.44f, 1f), desc = "霸体原地高速旋转猩红刀轮，吸附周围妖群持续 5 段疯狂割裂并强力吸血！" },

            // --- SLOT 1 [I] ---
            ActiveSkills[1],
            new SkillDef { id = "sk_i_thunderdrop",  classId = "class_thunder", index = 1, keyLabel = "I", name = "九天雷龙坠", iconRes = "Art/MusouUI/skill_thunder_drop",  mpCost = 32f, cooldown = 6.8f, elemCol = new Color(0.38f, 0.88f, 1.00f, 1f), desc = "跃空引青雷重砸大地，向左右炸裂双道穿透雷龙波并大幅削碎 Boss 护盾！" },
            new SkillDef { id = "sk_i_shuraslam",    classId = "class_shura",   index = 1, keyLabel = "I", name = "修罗碎地波", iconRes = "Art/MusouUI/skill_shura_slam",    mpCost = 36f, cooldown = 7.4f, elemCol = new Color(1.00f, 0.28f, 0.38f, 1f), desc = "重踏大地挥出巨型穿透血月剑气，并沿前方连锁引爆 3 道血焰裂地冲击！" },

            // --- SLOT 2 [O] ---
            ActiveSkills[2],
            new SkillDef { id = "sk_o_thundercage",  classId = "class_thunder", index = 2, keyLabel = "O", name = "万雷天牢阵", iconRes = "Art/MusouUI/skill_thunder_cage",  mpCost = 44f, cooldown = 9.2f, elemCol = new Color(0.42f, 0.94f, 1.00f, 1f), desc = "锁定全场妖鬼连续降下 6 道九天青雷天柱，大范围感电重创并狂削破防条！" },
            new SkillDef { id = "sk_o_higanblades",  classId = "class_shura",   index = 2, keyLabel = "O", name = "彼岸万剑狱", iconRes = "Art/MusouUI/skill_shura_blades",  mpCost = 44f, cooldown = 9.4f, elemCol = new Color(1.00f, 0.26f, 0.46f, 1f), desc = "召唤 10 柄猩红彼岸妖剑悬空齐射追踪全场妖魔，每一剑附带高额吸血斩杀！" },

            // --- SLOT 3 [H] ULTIMATES ---
            ActiveSkills[3],
            new SkillDef { id = "sk_h_thundergod",   classId = "class_thunder", index = 3, keyLabel = "H", name = "天罚雷神降", iconRes = "Art/MusouUI/skill_thunder_god",   mpCost = 0f,  cooldown = 1.0f, elemCol = new Color(0.38f, 0.94f, 1.00f, 1f), desc = "无双满怒化身【苍雷剑神】9 秒：攻+45%、暴+35%，每 0.85 秒自动降天雷轰杀周围敌人！" },
            new SkillDef { id = "sk_h_shuradomain",  classId = "class_shura",   index = 3, keyLabel = "H", name = "血月修罗狱", iconRes = "Art/MusouUI/skill_shura_domain",  mpCost = 0f,  cooldown = 1.0f, elemCol = new Color(1.00f, 0.24f, 0.38f, 1f), desc = "瞬间引爆全屏猩红血月重创妖群并回血 35%！随后 9 秒攻+65%、全程霸体且普攻自带血月剑波！" },
        };

        public static SkillDef GetSkillById(string skillId, int fallbackSlotIdx = 0)
        {
            if (!string.IsNullOrEmpty(skillId))
                foreach (var sk in AllSkills) if (sk.id == skillId) return sk;
            return ActiveSkills[Mathf.Clamp(fallbackSlotIdx, 0, ActiveSkills.Length - 1)];
        }

        public static List<SkillDef> GetSkillsForSlot(int slotIdx)
        {
            var list = new List<SkillDef>();
            foreach (var sk in AllSkills) if (sk.index == slotIdx) list.Add(sk);
            return list;
        }

        public static readonly StageDef[] Stages =
        {
            // =========================================================================
            // 第一幕 · 苇原古都篇（Acts 1-3：人间神社沦陷，武者妖兵、城下忍枪与水廊狐妖！）
            // =========================================================================

            // STAGE 1: 千本鸟居参道 — 原生生态：神社浪人武者 + 斗笠妖弓（绝不提前混入后图高阶怪！）
            new StageDef
            {
                stageIndex = 0, actName = "第一幕 · 苇原古都", code = "第一关", title = "千本鸟居参道", subtitle = "CRIMSON TORII PATH",
                nativeEcology = "原生妖众：影武者浪人 · 斗笠妖弓 · 赤甲鬼武者",
                loreSummary = "血月异变初现，千本鸟居被腐化武者占领，雪音拔刀踏出除妖第一步。",
                theme = "torii", bgResource = "Art/Backgrounds/bg_act1_torii",
                lightColor = new Color(0.88f, 0.80f, 0.96f), lightIntensity = 0.80f,
                recLevel = 1, recPower = 620, stageLength = 46f,
                bossDisplayName = "赤甲鬼武者 · 影牙", bossPortraitRes = "Art/Enemies/samurai",
                dropSummary = "精良/秘宝太刀 · 绯樱羽织 · 法宝【净魂樱铃】",
                mapCoord = new Vector2(-332f, 65f),
                signatureTalismanId = "bell",
                baseSoulReward = 80, baseExpReward = 140, baseStoneReward = 4,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 8f,  x1 = 13f, y = 2.25f },
                    new PlatformSpec { x0 = 22f, x1 = 27f, y = 2.45f },
                    new PlatformSpec { x0 = 36f, x1 = 41f, y = 2.25f },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 4f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = "第 1 区域 · 参道武者哨岗",
                        enemies = new[] {
                            new StageEnemySpec { type = "samurai", offsetX = 10.2f },
                            new StageEnemySpec { type = "samurai", offsetX = 12.8f },
                            new StageEnemySpec { type = "archer",  offsetX = 14.8f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 19f, lockMinX = 15f, lockMaxX = 31f, bannerTitle = "第 2 区域 · 鸟居箭阵伏兵",
                        enemies = new[] {
                            new StageEnemySpec { type = "samurai",     offsetX = 23.6f },
                            new StageEnemySpec { type = "archer",      offsetX = 26.8f },
                            new StageEnemySpec { type = "archer",      offsetX = 28.8f },
                            new StageEnemySpec { type = "elite_ronin", offsetX = 29.8f, isElite = true, customName = "参道鬼武队长" },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 34f, lockMinX = 30f, lockMaxX = 46f, bannerTitle = "关底决战 · 赤甲鬼武者",
                        enemies = new[] {
                            new StageEnemySpec { type = "archer",      offsetX = 43.2f },
                            new StageEnemySpec { type = "elite_ronin", offsetX = 41.0f, isBoss = true, customName = "赤甲鬼武者 · 影牙" },
                        }
                    },
                },
            },

            // STAGE 2: 城下町飞檐街 — 原生生态（新怪首次登场）：影流妖忍 + 绯枪妖兵！
            new StageDef
            {
                stageIndex = 1, actName = "第一幕 · 苇原古都", code = "第二关", title = "城下町飞檐街", subtitle = "MOONLIT ROOFTOPS",
                nativeEcology = "原生妖众：影流妖忍（新） · 绯枪妖兵（新）",
                loreSummary = "越过参道步入城下町屋脊，暗影忍军与赤枪巡卫已在月下设下天罗地网。",
                theme = "rooftops", bgResource = "Art/Backgrounds/bg_act2_rooftops",
                lightColor = new Color(0.80f, 0.82f, 0.98f), lightIntensity = 0.78f,
                recLevel = 3, recPower = 1450, stageLength = 48f,
                bossDisplayName = "绯枪统领 · 红莲", bossPortraitRes = "Art/Enemies/lancer",
                dropSummary = "秘宝妖刀/哥特羽织 · 高爆暴击饰品 · 法宝【净魂樱铃】",
                mapCoord = new Vector2(-252f, -32f),
                signatureTalismanId = "bell",
                baseSoulReward = 125, baseExpReward = 235, baseStoneReward = 6,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 7f,  x1 = 12f, y = 2.35f },
                    new PlatformSpec { x0 = 20f, x1 = 26f, y = 2.65f, isPagoda = true },
                    new PlatformSpec { x0 = 35f, x1 = 40f, y = 2.35f },
                    new PlatformSpec { x0 = 41f, x1 = 45f, y = 4.10f, isPagoda = true },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 4f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = "第 1 区域 · 飞檐忍军奇袭",
                        enemies = new[] {
                            new StageEnemySpec { type = "ninja",  offsetX = 10.4f },
                            new StageEnemySpec { type = "ninja",  offsetX = 12.8f },
                            new StageEnemySpec { type = "lancer", offsetX = 14.6f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 19f, lockMinX = 15f, lockMaxX = 32f, bannerTitle = "第 2 区域 · 望月阁枪忍合阵",
                        enemies = new[] {
                            new StageEnemySpec { type = "lancer", offsetX = 23.6f },
                            new StageEnemySpec { type = "ninja",  offsetX = 26.8f, isElite = true, customName = "城下暗忍上忍" },
                            new StageEnemySpec { type = "lancer", offsetX = 28.8f },
                            new StageEnemySpec { type = "ninja",  offsetX = 30.2f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 35f, lockMinX = 31f, lockMaxX = 48f, bannerTitle = "关底决战 · 绯枪统领红莲",
                        enemies = new[] {
                            new StageEnemySpec { type = "ninja",  offsetX = 45.2f },
                            new StageEnemySpec { type = "lancer", offsetX = 42.6f, isBoss = true, customName = "绯枪统领 · 红莲" },
                        }
                    },
                },
            },

            // STAGE 3: 月影朱红水廊 — 原生生态（新怪首次登场）：妖狐术士 + 怨灵阴阳师 + 鬼火天狗！
            new StageDef
            {
                stageIndex = 2, actName = "第一幕 · 苇原古都", code = "第三关", title = "月影朱红水廊", subtitle = "VERMILION BRIDGE · RAIMEI",
                nativeEcology = "原生妖众：妖狐术士（新） · 怨灵阴阳师（新） · 鬼火天狗",
                loreSummary = "城池尽头的朱红莲池被妖雾笼罩，狐妖术士与天狗雷鸣镇守着通往鬼界深渊的封印。",
                theme = "bridge", bgResource = "Art/Backgrounds/bg_act3_bridge",
                lightColor = new Color(0.84f, 0.88f, 1.00f), lightIntensity = 0.82f,
                recLevel = 6, recPower = 3100, stageLength = 48f,
                bossDisplayName = "鬼火天狗 · 雷鸣", bossPortraitRes = "Art/Portraits/boss_tengu",
                dropSummary = "秘宝/史诗赛博太刀 · 法宝【雷鸣天狗扇】",
                mapCoord = new Vector2(-200f, -152f),
                signatureTalismanId = "fan",
                baseSoulReward = 185, baseExpReward = 370, baseStoneReward = 9,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 9f,  x1 = 14f, y = 2.30f },
                    new PlatformSpec { x0 = 23f, x1 = 28f, y = 2.40f },
                    new PlatformSpec { x0 = 36f, x1 = 41f, y = 2.40f },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 4f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = "第 1 区域 · 水月狐火阵",
                        enemies = new[] {
                            new StageEnemySpec { type = "kitsune", offsetX = 10.8f },
                            new StageEnemySpec { type = "onmyoji", offsetX = 13.4f },
                            new StageEnemySpec { type = "kitsune", offsetX = 15.0f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 19f, lockMinX = 15f, lockMaxX = 32f, bannerTitle = "第 2 区域 · 妖雾阴阳结界",
                        enemies = new[] {
                            new StageEnemySpec { type = "onmyoji", offsetX = 24.0f, isElite = true, customName = "水廊大阴阳师" },
                            new StageEnemySpec { type = "kitsune", offsetX = 27.0f, isElite = true, customName = "玉藻九尾祭司" },
                            new StageEnemySpec { type = "onmyoji", offsetX = 29.8f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 35f, lockMinX = 31f, lockMaxX = 48f, bannerTitle = "关底决战 · 鬼火天狗雷鸣",
                        enemies = new[] {
                            new StageEnemySpec { type = "kitsune",    offsetX = 45.2f },
                            new StageEnemySpec { type = "boss_tengu", offsetX = 42.6f, isBoss = true, customName = "鬼火天狗 · 雷鸣" },
                        }
                    },
                },
            },

            // =========================================================================
            // 第二幕 · 鬼界深渊篇（Acts 4-6：三大全新手绘元素妖域 + 原生新怪登场！）
            // =========================================================================

            // STAGE 4: 枯樱幽冥古井 — NEW BACKDROP! 原生生态（新怪首次登场）：幽冥镰灵 + 鬼面重甲！
            new StageDef
            {
                stageIndex = 3, actName = "第二幕 · 鬼界深渊", code = "第四关", title = "枯樱幽冥古井", subtitle = "ABYSSAL CRYPT · GAIEN",
                nativeEcology = "原生妖众：幽冥镰灵（新） · 鬼面重甲（新）",
                loreSummary = "坠入古井深处的幽冥枯樱地宫，失魂镰灵与沉睡百年的鬼面重甲守卫着黄泉裂隙。",
                theme = "well", bgResource = "Art/Backgrounds/bg_act4_abyss_well",
                lightColor = new Color(0.76f, 0.80f, 0.98f), lightIntensity = 0.78f, isDarkCavern = false,
                recLevel = 9, recPower = 5800, stageLength = 48f,
                bossDisplayName = "冥渊鬼武者 · 骸炎", bossPortraitRes = "Art/Enemies/brute",
                dropSummary = "史诗重甲羽织/猩红妖刀 · 法宝【冥渊镇魂钟】",
                mapCoord = new Vector2(0f, -192f),
                signatureTalismanId = "gong",
                baseSoulReward = 255, baseExpReward = 520, baseStoneReward = 12,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 8f,  x1 = 13f, y = 2.40f },
                    new PlatformSpec { x0 = 22f, x1 = 27f, y = 2.60f },
                    new PlatformSpec { x0 = 36f, x1 = 42f, y = 2.50f },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 4f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = "第 1 区域 · 枯井引魂道",
                        enemies = new[] {
                            new StageEnemySpec { type = "wraith", offsetX = 11.0f },
                            new StageEnemySpec { type = "brute",  offsetX = 13.2f },
                            new StageEnemySpec { type = "wraith", offsetX = 15.0f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 19f, lockMinX = 15f, lockMaxX = 32f, bannerTitle = "第 2 区域 · 幽冥重铠墓廊",
                        enemies = new[] {
                            new StageEnemySpec { type = "brute",  offsetX = 24.2f, isElite = true, customName = "冥渊铁壁鬼卫" },
                            new StageEnemySpec { type = "wraith", offsetX = 26.8f, isElite = true, customName = "噬魂镰王" },
                            new StageEnemySpec { type = "brute",  offsetX = 29.4f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 35f, lockMinX = 31f, lockMaxX = 48f, bannerTitle = "关底决战 · 冥渊鬼武者骸炎",
                        enemies = new[] {
                            new StageEnemySpec { type = "wraith",    offsetX = 45.4f },
                            new StageEnemySpec { type = "boss_well", offsetX = 42.8f, isBoss = true, customName = "冥渊鬼武者 · 骸炎" },
                        }
                    },
                },
            },

            // STAGE 5: 焦炎鬼火山窟 — NEW BACKDROP! 原生生态（新怪首次登场）：爆炎火童 + 业火大鬼（全新骨骼）！
            new StageDef
            {
                stageIndex = 4, actName = "第二幕 · 鬼界深渊", code = "第五关", title = "焦炎鬼火山窟", subtitle = "SCORCHING ONI VOLCANO",
                nativeEcology = "原生妖众：爆炎火童（新） · 业火大鬼（全新 Spine 炎魔）",
                loreSummary = "穿过地宫熔岩裂口踏入鬼族炼狱火山，赤炎火童与抡动熔岩金棒的业火大鬼在此锻造妖兵！",
                theme = "volcano", bgResource = "Art/Backgrounds/bg_act5_volcano",
                lightColor = new Color(1.00f, 0.80f, 0.68f), lightIntensity = 0.84f,
                recLevel = 12, recPower = 10500, stageLength = 48f,
                bossDisplayName = "炎狱鬼王 · 酒吞赤童", bossPortraitRes = "Art/Enemies/flame_oni",
                dropSummary = "高爆史诗橙装 · 大量炼器强化石 · 业火神兵",
                mapCoord = new Vector2(32f, -16f),
                signatureTalismanId = "gong",
                baseSoulReward = 340, baseExpReward = 750, baseStoneReward = 16,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 8f,  x1 = 14f, y = 2.40f },
                    new PlatformSpec { x0 = 21f, x1 = 27f, y = 2.55f },
                    new PlatformSpec { x0 = 35f, x1 = 41f, y = 2.45f },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 4f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = "第 1 区域 · 硫磺爆炎崖",
                        enemies = new[] {
                            new StageEnemySpec { type = "oni_bomber", offsetX = 10.2f },
                            new StageEnemySpec { type = "flame_oni",  offsetX = 12.6f },
                            new StageEnemySpec { type = "oni_bomber", offsetX = 14.8f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 19f, lockMinX = 15f, lockMaxX = 32f, bannerTitle = "第 2 区域 · 熔岩铁链鬼炉",
                        enemies = new[] {
                            new StageEnemySpec { type = "flame_oni",  offsetX = 23.6f, isElite = true, customName = "熔岩铸造鬼将" },
                            new StageEnemySpec { type = "oni_bomber", offsetX = 26.4f, isElite = true, customName = "爆裂赤炎童" },
                            new StageEnemySpec { type = "flame_oni",  offsetX = 29.2f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 35f, lockMinX = 31f, lockMaxX = 48f, bannerTitle = "关底决战 · 炎狱鬼王酒吞赤童",
                        enemies = new[] {
                            new StageEnemySpec { type = "oni_bomber", offsetX = 45.2f },
                            new StageEnemySpec { type = "flame_oni",  offsetX = 42.2f, isBoss = true, customName = "炎狱鬼王 · 酒吞赤童" },
                        }
                    },
                },
            },

            // STAGE 6: 苍雪冰封妖祠 — NEW BACKDROP! 原生生态（双全新骨骼怪！）：极寒妖狼 + 寒霜雪女！
            new StageDef
            {
                stageIndex = 5, actName = "第二幕 · 鬼界深渊", code = "第六关", title = "苍雪冰封妖祠", subtitle = "FROZEN AURORA SHRINE",
                nativeEcology = "原生妖众：极寒妖狼（全新） · 寒霜雪女（全新 Spine 冰灵）",
                loreSummary = "极光寒月笼罩北境冻土古祠，霜牙妖狼成群巡猎，冰姬雪女正用极寒法阵冰封神域通道。",
                theme = "snow", bgResource = "Art/Backgrounds/bg_act6_snow_shrine",
                lightColor = new Color(0.76f, 0.90f, 1.00f), lightIntensity = 0.86f,
                recLevel = 15, recPower = 18000, stageLength = 48f,
                bossDisplayName = "雪原冰姬 · 苍月雪女", bossPortraitRes = "Art/Enemies/yukionna",
                dropSummary = "史诗/红品冰霜神装 · 苍月机能战衣 · 极品暴击饰品",
                mapCoord = new Vector2(-46f, 156f),
                signatureTalismanId = "fan",
                baseSoulReward = 450, baseExpReward = 1000, baseStoneReward = 20,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 8f,  x1 = 13f, y = 2.35f },
                    new PlatformSpec { x0 = 22f, x1 = 27f, y = 2.50f },
                    new PlatformSpec { x0 = 36f, x1 = 41f, y = 2.40f },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 4f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = "第 1 区域 · 霜牙雪林前哨",
                        enemies = new[] {
                            new StageEnemySpec { type = "frost_wolf", offsetX = 10.4f },
                            new StageEnemySpec { type = "frost_wolf", offsetX = 12.8f },
                            new StageEnemySpec { type = "yukionna",   offsetX = 14.8f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 19f, lockMinX = 15f, lockMaxX = 32f, bannerTitle = "第 2 区域 · 极光冰晶祭坛",
                        enemies = new[] {
                            new StageEnemySpec { type = "frost_wolf", offsetX = 23.8f, isElite = true, customName = "白银狼牙首领" },
                            new StageEnemySpec { type = "yukionna",   offsetX = 27.0f, isElite = true, customName = "冰华霜女祭司" },
                            new StageEnemySpec { type = "frost_wolf", offsetX = 29.4f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 35f, lockMinX = 31f, lockMaxX = 48f, bannerTitle = "关底决战 · 雪原冰姬苍月雪女",
                        enemies = new[] {
                            new StageEnemySpec { type = "frost_wolf", offsetX = 45.4f },
                            new StageEnemySpec { type = "yukionna",   offsetX = 42.4f, isBoss = true, customName = "雪原冰姬 · 苍月雪女" },
                        }
                    },
                },
            },

            // =========================================================================
            // 第三幕 · 妖皇天守篇（Acts 7-9：登临九霄雷殿、天守血月，决战彼岸妖皇！）
            // =========================================================================

            // STAGE 7: 雷鸣浮空神殿 — NEW BACKDROP! 原生生态（全新骨骼怪！）：九霄雷神卫！
            new StageDef
            {
                stageIndex = 6, actName = "第三幕 · 妖皇天守", code = "第七关", title = "雷鸣浮空神殿", subtitle = "CELESTIAL THUNDER TEMPLE",
                nativeEcology = "原生妖众：九霄雷神卫（全新 Spine 雷戟天将）",
                loreSummary = "乘霜风跃上雷云之巅的浮空金瓦神殿，掌管天罚雷戟的九霄神卫已全数被血月魔化！",
                theme = "thunder", bgResource = "Art/Backgrounds/bg_act7_thunder_temple",
                lightColor = new Color(0.80f, 0.88f, 1.00f), lightIntensity = 0.86f,
                recLevel = 18, recPower = 29000, stageLength = 46f,
                bossDisplayName = "雷部大将 · 苍穹雷神", bossPortraitRes = "Art/Enemies/thunder_guard",
                dropSummary = "高爆红品神器/史诗橙装 · 法宝【雷鸣天狗扇（红品）】",
                mapCoord = new Vector2(278f, -56f),
                signatureTalismanId = "fan",
                baseSoulReward = 580, baseExpReward = 1380, baseStoneReward = 26,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 8f,  x1 = 13f, y = 2.40f },
                    new PlatformSpec { x0 = 21f, x1 = 27f, y = 2.60f, isPagoda = true },
                    new PlatformSpec { x0 = 35f, x1 = 41f, y = 2.40f },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 4f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = "第 1 区域 · 雷桥镇殿卫",
                        enemies = new[] {
                            new StageEnemySpec { type = "thunder_guard", offsetX = 10.6f },
                            new StageEnemySpec { type = "thunder_guard", offsetX = 14.2f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 19f, lockMinX = 15f, lockMaxX = 31f, bannerTitle = "第 2 区域 · 雷鼓金瓦神阶",
                        enemies = new[] {
                            new StageEnemySpec { type = "thunder_guard", offsetX = 23.4f, isElite = true, customName = "雷部先锋天将" },
                            new StageEnemySpec { type = "thunder_guard", offsetX = 27.6f, isElite = true, customName = "天罚雷戟使" },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 34f, lockMinX = 30f, lockMaxX = 46f, bannerTitle = "关底决战 · 雷部大将苍穹雷神",
                        enemies = new[] {
                            new StageEnemySpec { type = "thunder_guard", offsetX = 41.8f, isBoss = true, customName = "雷部大将 · 苍穹雷神" },
                        }
                    },
                },
            },

            // STAGE 8: 血月天守阁绝顶 — 血月禁卫剑豪 + 绯樱剑鬼 · 胧月！
            new StageDef
            {
                stageIndex = 7, actName = "第三幕 · 妖皇天守", code = "第八关", title = "血月天守阁绝顶", subtitle = "BLOOD MOON SUMMIT · OBOROZUKI",
                nativeEcology = "原生妖众：天守血月禁卫 · 绯樱剑鬼 · 胧月",
                loreSummary = "攻破雷殿直抵血月笼罩的天守金瓦绝顶，曾守护星见流的剑鬼胧月在此挡住通往彼岸神座的最后阶梯！",
                theme = "summit", bgResource = "Art/Backgrounds/bg_act4_summit",
                lightColor = new Color(0.98f, 0.74f, 0.80f), lightIntensity = 0.82f,
                recLevel = 21, recPower = 44000, stageLength = 46f,
                bossDisplayName = "绯樱剑鬼 · 胧月", bossPortraitRes = "Art/Portraits/boss_oborozuki",
                dropSummary = "红品神器【星见神刀·残月】【白金绯月圣铠】· 终极法宝【绯月妖葫芦】",
                mapCoord = new Vector2(176f, 158f),
                signatureTalismanId = "gourd",
                baseSoulReward = 740, baseExpReward = 1860, baseStoneReward = 34,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 8f,  x1 = 13f, y = 2.35f },
                    new PlatformSpec { x0 = 22f, x1 = 27f, y = 2.40f },
                    new PlatformSpec { x0 = 33f, x1 = 37f, y = 2.25f },
                    new PlatformSpec { x0 = 40f, x1 = 44f, y = 2.25f },
                    new PlatformSpec { x0 = 36.5f, x1 = 41.0f, y = 4.15f, isPagoda = true },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 4f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = "登城回廊 · 血月禁卫队",
                        enemies = new[] {
                            new StageEnemySpec { type = "elite_ronin",   offsetX = 10.8f, isElite = true, customName = "天守血月剑士" },
                            new StageEnemySpec { type = "elite_ronin",   offsetX = 13.8f, isElite = true, customName = "天守绯刃侍" },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 19f, lockMinX = 15f, lockMaxX = 30f, bannerTitle = "天守前阶 · 胧月亲卫",
                        enemies = new[] {
                            new StageEnemySpec { type = "elite_ronin",   offsetX = 23.6f, isElite = true, customName = "胧月影侍" },
                            new StageEnemySpec { type = "thunder_guard", offsetX = 27.8f, isElite = true, customName = "天守金甲雷将" },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 33f, lockMinX = 29f, lockMaxX = 46f, bannerTitle = "宿命之战 · 绯樱剑鬼胧月",
                        enemies = new[] {
                            new StageEnemySpec { type = "boss_ronin", offsetX = 42.2f, isBoss = true, customName = "绯樱剑鬼 · 胧月" },
                        }
                    },
                },
            },

            // STAGE 9: 彼岸花妖皇神座 — NEW FINAL BOSS REALM! 原生终极 Boss：绯月妖皇 · 鬼神无惨！
            new StageDef
            {
                stageIndex = 8, actName = "第三幕 · 妖皇天守", code = "第九关", title = "彼岸花妖皇神座", subtitle = "HIGANBANA DEMON EMPEROR THRONE",
                nativeEcology = "终极神域：彼岸血月魔影 · 绯月妖皇 · 鬼神无惨（全新终极 Spine Boss！）",
                loreSummary = "斩破血月裂隙踏入漫天红莲彼岸花的妖皇神座——百鬼夜行真正的幕后主宰「鬼神无惨」正端坐破碎血月之下！",
                theme = "higanbana", bgResource = "Art/Backgrounds/bg_act9_higanbana",
                lightColor = new Color(1.00f, 0.72f, 0.76f), lightIntensity = 0.86f,
                recLevel = 25, recPower = 65000, stageLength = 42f,
                bossDisplayName = "绯月妖皇 · 鬼神无惨", bossPortraitRes = "Art/Enemies/demon_emperor",
                dropSummary = "必掉红品终极神器 + 大量强化石与樱魂 · 终结百鬼夜行！",
                mapCoord = new Vector2(348f, 124f),
                signatureTalismanId = "gourd",
                baseSoulReward = 1050, baseExpReward = 2850, baseStoneReward = 48,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 7f,  x1 = 12f, y = 2.40f },
                    new PlatformSpec { x0 = 23f, x1 = 28f, y = 2.45f },
                    new PlatformSpec { x0 = 33f, x1 = 38f, y = 2.45f },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 4f, lockMinX = 0f, lockMaxX = 17f, bannerTitle = "彼岸花海 · 妖皇魔影护法",
                        enemies = new[] {
                            new StageEnemySpec { type = "demon_emperor", offsetX = 13.8f, isElite = true, customName = "彼岸妖皇 · 血月分身" },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 21f, lockMinX = 18f, lockMaxX = 42f, bannerTitle = "★ 最终决战 · 绯月妖皇鬼神无惨 ★",
                        enemies = new[] {
                            new StageEnemySpec { type = "demon_emperor", offsetX = 36.2f, isBoss = true, customName = "绯月妖皇 · 鬼神无惨" },
                        }
                    },
                },
            },
        };

        // =========================================================================
        // RANDOMIZED LOOT GENERATOR (WEAPONS / ARMORS / ACCESSORIES / TALISMANS!)
        // =========================================================================
        private static readonly (string name, string skin, string icon)[] WeaponPool =
        {
            ("星见制式打刀",   "academy", "Art/MusouUI/icon_wp_sakura"),
            ("寒霜樱影太刀",   "sakura",  "Art/MusouUI/icon_wp_sakura"),
            ("猩红妖刀·村正",  "gothic",  "Art/MusouUI/icon_wp_mythic"),
            ("霓虹苍雷光刃",   "cyber",   "Art/MusouUI/icon_wp_cyber"),
            ("星见神刀·残月",  "paladin", "Art/MusouUI/icon_wp_mythic"),
            ("青霄落樱剑",     "sakura",  "Art/MusouUI/icon_wp_cyber"),
            ("九曜天照刃",     "paladin", "Art/MusouUI/icon_wp_mythic"),
            ("冥渊吞天刃",     "gothic",  "Art/MusouUI/icon_wp_mythic"),
            ("创世太虚剑",     "cyber",   "Art/MusouUI/icon_wp_cyber"),
        };

        private static readonly (string name, string skin, string ear, string icon)[] ArmorPool =
        {
            ("星见见习羽织",   "academy", "none",     "Art/MusouUI/icon_ar_kimono"),
            ("绯樱祭礼和服",   "sakura",  "sakura",   "Art/MusouUI/icon_ar_kimono"),
            ("暗夜哥特灵装",   "gothic",  "obsidian", "Art/MusouUI/icon_ar_kimono"),
            ("苍月机能战衣",   "cyber",   "silver",   "Art/MusouUI/icon_ar_paladin"),
            ("白金绯月圣铠",   "paladin", "sakura",   "Art/MusouUI/icon_ar_paladin"),
            ("九天青霓仙衣",   "sakura",  "sakura",   "Art/MusouUI/icon_ar_kimono"),
            ("炽阳天照圣铠",   "paladin", "silver",   "Art/MusouUI/icon_ar_paladin"),
            ("冥渊太虚战袍",   "gothic",  "obsidian", "Art/MusouUI/icon_ar_kimono"),
            ("星穹无极神装",   "cyber",   "sakura",   "Art/MusouUI/icon_ar_paladin"),
        };

        private static readonly (string name, string icon)[] AccPool =
        {
            ("青铜镜花玉佩", "Art/MusouUI/icon_acc_jade"),
            ("疾风灵羽坠饰", "Art/MusouUI/icon_acc_jade"),
            ("千年古樱魂玉", "Art/MusouUI/icon_acc_jade"),
            ("碎岳赤金战印", "Art/MusouUI/icon_acc_jade"),
            ("绯月妖核灵佩", "Art/MusouUI/icon_acc_jade"),
            ("太清青霄仙佩", "Art/MusouUI/icon_acc_jade"),
            ("日冕圣光神印", "Art/MusouUI/icon_acc_jade"),
            ("虚空魔核灵印", "Art/MusouUI/icon_acc_jade"),
            ("无极创世圣珠", "Art/MusouUI/icon_acc_jade"),
        };

        public static EquipItem CreateStarterWeapon() => new EquipItem
        {
            uid = Guid.NewGuid().ToString("N").Substring(0, 10),
            templateId = "wp_starter", name = "星见初心太刀", slot = EquipSlot.Weapon, rarity = ItemRarity.Common,
            iconRes = "Art/MusouUI/icon_wp_sakura", skinKey = "sakura", atk = 14, critRate = 0.04f, flavor = "雪音初入星见道场时佩带的樱纹打刀。"
        };

        public static EquipItem CreateStarterArmor() => new EquipItem
        {
            uid = Guid.NewGuid().ToString("N").Substring(0, 10),
            templateId = "ar_starter", name = "绯樱见习羽织", slot = EquipSlot.Armor, rarity = ItemRarity.Common,
            iconRes = "Art/MusouUI/icon_ar_kimono", skinKey = "sakura", bonusEarKey = "sakura", def = 14, maxHp = 40, maxMp = 10, mpRegen = 0.6f, flavor = "绣有绯樱家纹的轻便巫女羽织。"
        };

        public static EquipItem CreateTalisman(string talismanId, ItemRarity rarity, float minQuality = 0.80f)
        {
            int tier = (int)rarity + 1;
            float j1 = UnityEngine.Random.Range(minQuality, 1.25f);
            float j2 = UnityEngine.Random.Range(minQuality, 1.25f);
            float j3 = UnityEngine.Random.Range(minQuality, 1.25f);
            float j4 = UnityEngine.Random.Range(minQuality, 1.25f);
            float avgQ = (j1 + j2 + j3 + j4) * 0.25f;
            RollAffixWithPotency(rarity, out string afId, out float afRoll, out int afGrade);
            EquipItem tal;
            switch (talismanId)
            {
                case "fan":
                    tal = new EquipItem {
                        uid = Guid.NewGuid().ToString("N").Substring(0, 10), templateId = "tal_fan",
                        name = "雷鸣天狗扇", slot = EquipSlot.Talisman, rarity = rarity, talismanId = "fan",
                        iconRes = "Art/UI/charm_thunder", affixId = afId, affixRoll = afRoll, affixGrade = afGrade, baseQualityPct = avgQ,
                        atk = Mathf.RoundToInt(14f * tier * j1), def = Mathf.RoundToInt(8f * tier * j2),
                        maxMp = Mathf.RoundToInt(14f * tier * j3), critRate = Mathf.Clamp(0.022f * tier * j4, 0.02f, 0.24f),
                        flavor = "[Q] 召唤九天青雷轰击全场妖鬼并造成麻痹硬直！（冷却 22s）"
                    }; break;
                case "gong":
                    tal = new EquipItem {
                        uid = Guid.NewGuid().ToString("N").Substring(0, 10), templateId = "tal_gong",
                        name = "冥渊镇魂钟", slot = EquipSlot.Talisman, rarity = rarity, talismanId = "gong",
                        iconRes = "Art/UI/charm_mirror", affixId = afId, affixRoll = afRoll, affixGrade = afGrade, baseQualityPct = avgQ,
                        maxHp = Mathf.RoundToInt(48f * tier * j1), def = Mathf.RoundToInt(22f * tier * j2),
                        atk = Mathf.RoundToInt(10f * tier * j3), mpRegen = Mathf.Round(1.0f * tier * j4 * 10f) / 10f,
                        flavor = "[Q] 展开金钟罩护体（4秒减伤75%）并震飞重创周围强敌！（冷却 22s）"
                    }; break;
                case "gourd":
                    tal = new EquipItem {
                        uid = Guid.NewGuid().ToString("N").Substring(0, 10), templateId = "tal_gourd",
                        name = "绯月妖葫芦", slot = EquipSlot.Talisman, rarity = rarity, talismanId = "gourd",
                        iconRes = "Art/UI/charm_eclipse", affixId = afId, affixRoll = afRoll, affixGrade = afGrade, baseQualityPct = avgQ,
                        atk = Mathf.RoundToInt(20f * tier * j1), def = Mathf.RoundToInt(12f * tier * j2),
                        maxHp = Mathf.RoundToInt(35f * tier * j3), critRate = Mathf.Clamp(0.032f * tier * j4, 0.03f, 0.30f),
                        flavor = "[Q] 倾泻 8 道追踪绯月妖刃吸魂重创并按伤害 20% 吸血！（冷却 22s）"
                    }; break;
                default:
                    tal = new EquipItem {
                        uid = Guid.NewGuid().ToString("N").Substring(0, 10), templateId = "tal_bell",
                        name = "净魂樱铃", slot = EquipSlot.Talisman, rarity = rarity, talismanId = "bell",
                        iconRes = "Art/UI/charm_bell", affixId = afId, affixRoll = afRoll, affixGrade = afGrade, baseQualityPct = avgQ,
                        maxHp = Mathf.RoundToInt(28f * tier * j1), def = Mathf.RoundToInt(12f * tier * j2),
                        maxMp = Mathf.RoundToInt(12f * tier * j3), mpRegen = Mathf.Round(0.75f * tier * j4 * 10f) / 10f,
                        flavor = "[Q] 摇响清越神铃，回复 22% 生命与 18% 灵力并震退妖群！（冷却 22s）"
                    }; break;
            }
            RollSubStatsForItem(tal);
            return tal;
        }

        public static EquipItem RollRandomEquipment(int stageIndex, bool isHell, bool fromBoss, int towerFloor = 0, bool isBossRush = false, int bossRushTier = 0)
        {
            float roll = UnityEngine.Random.value + stageIndex * 0.11f + (isHell ? 0.28f : 0f) + (fromBoss ? 0.25f : 0f)
                       + (towerFloor * 0.042f) + (isBossRush ? (0.62f + bossRushTier * 0.34f) : 0f);
            ItemRarity rar = roll >= 2.60f ? ItemRarity.Primordial
                           : roll >= 2.26f ? ItemRarity.Chaos
                           : roll >= 1.94f ? ItemRarity.Divine
                           : roll >= 1.66f ? ItemRarity.Immortal
                           : roll >= 1.42f ? ItemRarity.Mythic
                           : roll >= 1.08f ? ItemRarity.Legendary
                           : roll >= 0.76f ? ItemRarity.Epic
                           : roll >= 0.44f ? ItemRarity.Rare
                           : ItemRarity.Common;
            if (fromBoss && rar < ItemRarity.Rare) rar = ItemRarity.Rare;
            if (isBossRush)
            {
                ItemRarity minBr = bossRushTier >= 2 ? ItemRarity.Divine : (bossRushTier == 1 ? ItemRarity.Immortal : ItemRarity.Mythic);
                if (rar < minBr) rar = minBr;
            }
            if (towerFloor >= 28 && rar < ItemRarity.Divine) rar = ItemRarity.Divine;
            else if (towerFloor >= 18 && rar < ItemRarity.Immortal) rar = ItemRarity.Immortal;
            if (!isBossRush && towerFloor == 0)
            {
                if (stageIndex < 2 && rar > ItemRarity.Epic) rar = ItemRarity.Epic;
                if (stageIndex < 4 && rar > ItemRarity.Legendary) rar = ItemRarity.Legendary;
                if (stageIndex < 6 && rar > ItemRarity.Mythic) rar = ItemRarity.Mythic;
                if (stageIndex < 7 && rar > ItemRarity.Immortal) rar = ItemRarity.Immortal;
                if (stageIndex < 8 && rar > ItemRarity.Divine) rar = ItemRarity.Divine;
            }
            int ascBonus = (towerFloor >= 35 ? (towerFloor - 30) / 10 : 0) + (isBossRush && bossRushTier >= 2 && rar == ItemRarity.Primordial ? 1 : 0);
            return CreateEquipmentOfRarity(stageIndex, rar, isHell || isBossRush || towerFloor >= 8, allowTalisman: fromBoss, ascensionTier: ascBonus);
        }

        /// <summary>
        /// Creates a genuine stage-scaled item of an EXACT rarity tier across all 9 Zao Meng tiers (Common -> Primordial!).
        /// </summary>
        public static EquipItem CreateEquipmentOfRarity(int stageIndex, ItemRarity rar, bool isHell = true, bool allowTalisman = true, EquipSlot? forcedSlot = null, int ascensionTier = 0, float minQuality = 0.78f)
        {
            int rInt = Mathf.Clamp((int)rar, 0, 8);
            // Smooth exponential scaling across Immortal (5) -> Divine (6) -> Chaos (7) -> Primordial (8)!
            float rarMult = rInt <= 4 ? (1f + rInt * 0.48f) : (2.92f * Mathf.Pow(1.42f, rInt - 4));
            float scale = (1f + Mathf.Max(0, stageIndex) * 0.30f) * rarMult * (isHell ? 1.20f : 1f);
            float maxQ = 1.26f;

            // Independent per-stat rolls + subtle random gear archetype skew so every drop feels unique!
            float jA = UnityEngine.Random.Range(minQuality, maxQ);
            float jB = UnityEngine.Random.Range(minQuality, maxQ);
            float jC = UnityEngine.Random.Range(minQuality, maxQ);
            float jD = UnityEngine.Random.Range(minQuality, maxQ);
            int arch = UnityEngine.Random.Range(0, 4); // 0=Balanced, 1=Heavy Primary, 2=Crit/Secondary Focus, 3=Spirit/Defense Focus
            if (arch == 1) { jA = Mathf.Min(1.30f, jA * 1.12f); jB *= 0.90f; }
            else if (arch == 2) { jA *= 0.92f; jB = Mathf.Min(1.30f, jB * 1.16f); }
            else if (arch == 3) { jC = Mathf.Min(1.30f, jC * 1.16f); jD = Mathf.Min(1.30f, jD * 1.14f); }

            EquipSlot pickedSlot;
            if (forcedSlot.HasValue) pickedSlot = forcedSlot.Value;
            else
            {
                int slotRoll = UnityEngine.Random.Range(0, 100);
                pickedSlot = (allowTalisman && slotRoll < 20) ? EquipSlot.Talisman
                           : slotRoll < 52 ? EquipSlot.Weapon
                           : slotRoll < 82 ? EquipSlot.Armor : EquipSlot.Accessory;
            }

            RollAffixWithPotency(rar, out string rolledAffix, out float rolledAffixPotency, out int rolledAffixGrade);
            string prefix = rar == ItemRarity.Primordial ? "鸿蒙·"
                          : rar == ItemRarity.Chaos      ? "混沌·"
                          : rar == ItemRarity.Divine     ? "圣陨·"
                          : rar == ItemRarity.Immortal   ? "仙铸·"
                          : rar == ItemRarity.Mythic     ? "绝世·"
                          : rar == ItemRarity.Legendary  ? "妖斩·"
                          : rar == ItemRarity.Epic       ? "秘炼·"
                          : rar == ItemRarity.Rare       ? "精锻·" : "";

            if (pickedSlot == EquipSlot.Talisman)
            {
                string[] talIds = { "bell", "fan", "gong", "gourd" };
                string tid = rar >= ItemRarity.Mythic ? talIds[UnityEngine.Random.Range(1, 4)] : (rar == ItemRarity.Legendary ? talIds[UnityEngine.Random.Range(1, 4)] : talIds[UnityEngine.Random.Range(0, 3)]);
                var tal = CreateTalisman(tid, rar, minQuality);
                tal.name = prefix + tal.name;
                tal.ascensionTier = ascensionTier;
                return tal;
            }
            if (pickedSlot == EquipSlot.Weapon)
            {
                var wp = WeaponPool[rInt];
                float avgQ = (jA * 0.55f + jB * 0.30f + jC * 0.15f);
                var item = new EquipItem
                {
                    uid = Guid.NewGuid().ToString("N").Substring(0, 10),
                    templateId = $"wp_{rInt}", name = prefix + wp.name, slot = EquipSlot.Weapon, rarity = rar,
                    ascensionTier = ascensionTier, iconRes = wp.icon, skinKey = wp.skin,
                    affixId = rolledAffix, affixRoll = rolledAffixPotency, affixGrade = rolledAffixGrade, baseQualityPct = avgQ,
                    atk = Mathf.RoundToInt(22f * scale * jA),
                    critRate = Mathf.Clamp((0.035f + rInt * 0.026f) * jB, 0.03f, 0.30f),
                    maxMp = Mathf.RoundToInt((8f + rInt * 11f) * jC),
                    flavor = "装备后立即更换雪音手中太刀外观，更高品阶解锁 +15/+20 强化上限与多词条洗炼！"
                };
                RollSubStatsForItem(item);
                return item;
            }
            if (pickedSlot == EquipSlot.Armor)
            {
                var ar = ArmorPool[rInt];
                float avgQ = (jA * 0.35f + jB * 0.35f + jC * 0.15f + jD * 0.15f);
                var item = new EquipItem
                {
                    uid = Guid.NewGuid().ToString("N").Substring(0, 10),
                    templateId = $"ar_{rInt}", name = prefix + ar.name, slot = EquipSlot.Armor, rarity = rar,
                    ascensionTier = ascensionTier, iconRes = ar.icon, skinKey = ar.skin, bonusEarKey = ar.ear,
                    affixId = rolledAffix, affixRoll = rolledAffixPotency, affixGrade = rolledAffixGrade, baseQualityPct = avgQ,
                    def = Mathf.RoundToInt(16f * scale * jA),
                    maxHp = Mathf.RoundToInt(55f * scale * jB),
                    maxMp = Mathf.RoundToInt(16f * scale * jC),
                    mpRegen = Mathf.Round((0.85f + rInt * 0.68f) * jD * 10f) / 10f,
                    flavor = "提供高额护甲防御与生命上限，也可在【外观幻化衣橱】中自由锁定心仪造型！"
                };
                RollSubStatsForItem(item);
                return item;
            }
            var ac = AccPool[rInt];
            float avgAccQ = (jA + jB + jC + jD) * 0.25f;
            var accItem = new EquipItem
            {
                uid = Guid.NewGuid().ToString("N").Substring(0, 10),
                templateId = $"ac_{rInt}", name = prefix + ac.name, slot = EquipSlot.Accessory, rarity = rar,
                ascensionTier = ascensionTier, iconRes = ac.icon,
                affixId = rolledAffix, affixRoll = rolledAffixPotency, affixGrade = rolledAffixGrade, baseQualityPct = avgAccQ,
                atk = Mathf.RoundToInt(12f * scale * jA),
                def = Mathf.RoundToInt(9f * scale * jB),
                maxHp = Mathf.RoundToInt(32f * scale * jC),
                critRate = Mathf.Clamp((0.025f + rInt * 0.022f) * jD, 0.02f, 0.24f),
                mpRegen = Mathf.Round((0.9f + rInt * 0.58f) * jC * 10f) / 10f,
                flavor = "蕴含无尽妖力的神品灵饰，拥有多条可独立锁定洗炼的极品副词条！"
            };
            RollSubStatsForItem(accItem);
            return accItem;
        }

        public static Color GetRarityColor(ItemRarity r) => RarityColors[Mathf.Clamp((int)r, 0, RarityColors.Length - 1)];
        public static string GetRarityName(ItemRarity r) => RarityNames[Mathf.Clamp((int)r, 0, RarityNames.Length - 1)];

        // =========================================================================
        // MAIN TOWN ACTIVITIES: 7-DAY SIGN-IN, DAILY BOUNTIES, ACHIEVEMENTS, BESTIARY & TOWER!
        // =========================================================================
        public struct SignInRewardDef
        {
            public int day;
            public string title;
            public string desc;
            public string iconRes;
            public int souls;
            public int spiritJade;
            public int stones;
            public int reforgeDust;
            public int masteryScrolls;
            public int wishTickets;
            public string bonusEquipCode; // wp_rare / acc_epic / tal_fan / ar_legend
        }

        public static readonly SignInRewardDef[] SignInRewards =
        {
            new SignInRewardDef { day = 1, title = "初阵灵玉匣", desc = "80 灵玉 + 100 樱魂 + 6 强化石 + 1 祈愿符", iconRes = "Art/MusouUI/icon_cur_jade",   souls = 100, spiritJade = 80,  stones = 6,  reforgeDust = 4,  masteryScrolls = 1, wishTickets = 1 },
            new SignInRewardDef { day = 2, title = "精锻寒霜刀", desc = "精良【寒霜樱影太刀】+ 60 灵玉 + 6 玄砂",   iconRes = "Art/MusouUI/icon_wp_sakura",  souls = 80,  spiritJade = 60,  stones = 4,  reforgeDust = 6,  masteryScrolls = 0, wishTickets = 0, bonusEquipCode = "wp_rare" },
            new SignInRewardDef { day = 3, title = "炼器玄砂匣", desc = "80 灵玉 + 10 强化石 + 10 洗炼玄砂 + 2 残卷",iconRes = "Art/MusouUI/icon_cur_dust",   souls = 140, spiritJade = 80,  stones = 10, reforgeDust = 10, masteryScrolls = 2, wishTickets = 0 },
            new SignInRewardDef { day = 4, title = "翡翠灵勾玉", desc = "秘宝【疾风灵羽坠饰】+ 100 灵玉 + 2 残卷",   iconRes = "Art/MusouUI/icon_acc_jade",   souls = 120, spiritJade = 100, stones = 6,  reforgeDust = 8,  masteryScrolls = 2, wishTickets = 0, bonusEquipCode = "acc_epic" },
            new SignInRewardDef { day = 5, title = "神龛祈愿礼", desc = "160 灵玉 + 2 祈愿符 + 12 洗炼玄砂",         iconRes = "Art/MusouUI/icon_cur_ticket", souls = 180, spiritJade = 160, stones = 12, reforgeDust = 12, masteryScrolls = 2, wishTickets = 2 },
            new SignInRewardDef { day = 6, title = "天狗雷鸣扇", desc = "秘宝法宝【雷鸣天狗扇】+ 120 灵玉 + 3 残卷", iconRes = "Art/UI/charm_thunder",        souls = 180, spiritJade = 120, stones = 10, reforgeDust = 10, masteryScrolls = 3, wishTickets = 0, bonusEquipCode = "tal_fan" },
            new SignInRewardDef { day = 7, title = "绯樱圣女装", desc = "史诗【绯樱祭礼和服】+ 240 灵玉 + 2 祈愿符", iconRes = "Art/MusouUI/icon_ar_kimono",  souls = 320, spiritJade = 240, stones = 18, reforgeDust = 16, masteryScrolls = 4, wishTickets = 2, bonusEquipCode = "ar_legend" },
        };

        public struct QuestDef
        {
            public string id;
            public string title;
            public string desc;
            public string iconRes;
            public int target;
            public int rewardSouls;
            public int rewardJade;
            public int rewardStones;
            public int rewardDust;
            public int rewardScrolls;
            public int rewardTickets;
        }

        public static readonly QuestDef[] DailyBounties =
        {
            new QuestDef { id = "b_kill",  title = "除魔卫道", desc = "今日斩杀 15 名妖鬼",           iconRes = "Art/MusouUI/icon_act_bounty", target = 15, rewardSouls = 90,  rewardJade = 40,  rewardStones = 5,  rewardDust = 5,  rewardScrolls = 1, rewardTickets = 0 },
            new QuestDef { id = "b_clear", title = "沙场凯旋", desc = "今日通关任意关卡 1 次",         iconRes = "Art/MusouUI/icon_wp_sakura",  target = 1,  rewardSouls = 110, rewardJade = 50,  rewardStones = 6,  rewardDust = 6,  rewardScrolls = 1, rewardTickets = 0 },
            new QuestDef { id = "b_forge", title = "百炼成钢", desc = "今日炼器强化任意装备 2 次",     iconRes = "Art/MusouUI/icon_act_forge",  target = 2,  rewardSouls = 80,  rewardJade = 40,  rewardStones = 8,  rewardDust = 8,  rewardScrolls = 0, rewardTickets = 0 },
            new QuestDef { id = "b_hard",  title = "勇闯绝境", desc = "今日通关炼狱难度或妖塔 1 层",   iconRes = "Art/MusouUI/icon_act_tower",  target = 1,  rewardSouls = 180, rewardJade = 80,  rewardStones = 10, rewardDust = 10, rewardScrolls = 2, rewardTickets = 1 },
        };

        public static readonly QuestDef[] Achievements =
        {
            new QuestDef { id = "a_s1",    title = "初入鸟居", desc = "击败第一关 Boss 赤甲鬼武者",    iconRes = "Art/MusouUI/icon_wp_sakura",   target = 1,    rewardSouls = 120, rewardJade = 120, rewardStones = 6,  rewardDust = 6,  rewardScrolls = 2, rewardTickets = 1 },
            new QuestDef { id = "a_pwr2k", title = "剑气初成", desc = "综合战力突破 2000",             iconRes = "Art/MusouUI/icon_wp_cyber",    target = 2000, rewardSouls = 180, rewardJade = 160, rewardStones = 10, rewardDust = 10, rewardScrolls = 2, rewardTickets = 1 },
            new QuestDef { id = "a_s3",    title = "雷鸣伏诛", desc = "击败第三关 Boss 鬼火天狗·雷鸣", iconRes = "Art/UI/charm_thunder",         target = 3,    rewardSouls = 260, rewardJade = 200, rewardStones = 14, rewardDust = 12, rewardScrolls = 4, rewardTickets = 1 },
            new QuestDef { id = "a_kill60",title = "百鬼夜斩", desc = "累计斩杀 60 名妖鬼",            iconRes = "Art/MusouUI/icon_act_codex",   target = 60,   rewardSouls = 240, rewardJade = 180, rewardStones = 12, rewardDust = 14, rewardScrolls = 3, rewardTickets = 1 },
            new QuestDef { id = "a_tower5",title = "登塔破霄", desc = "攻克无尽妖塔第 5 层",           iconRes = "Art/MusouUI/icon_act_tower",   target = 5,    rewardSouls = 360, rewardJade = 260, rewardStones = 18, rewardDust = 18, rewardScrolls = 4, rewardTickets = 2 },
            new QuestDef { id = "a_s6",    title = "天守剑尊", desc = "击败终局 Boss 绯樱剑鬼·胧月",   iconRes = "Art/MusouUI/icon_wp_mythic",   target = 6,    rewardSouls = 600, rewardJade = 400, rewardStones = 28, rewardDust = 26, rewardScrolls = 6, rewardTickets = 3 },
        };

        public struct BestiaryDef
        {
            public string typeId;
            public string name;
            public string title;
            public string skills;
            public string portraitRes;
            public string drops;
            public int bonusAtk;
            public int bonusHp;
        }

        public static readonly BestiaryDef[] BestiaryList =
        {
            new BestiaryDef { typeId = "ninja",      name = "影流妖忍 · 疾风", title = "瞬移刺客",     skills = "影遁背刺 · 后翻三连手里剑",       portraitRes = "Art/Enemies/ninja",          drops = "秘宝太刀、强化石",               bonusAtk = 8,  bonusHp = 30 },
            new BestiaryDef { typeId = "kitsune",    name = "妖狐术士 · 玉藻", title = "浮空辅助法师", skills = "追踪狐火 · 群体治愈庇护 · 折跃雷", portraitRes = "Art/Enemies/kitsune",        drops = "暴击饰品、樱魂、强化石",         bonusAtk = 9,  bonusHp = 42 },
            new BestiaryDef { typeId = "oni_bomber", name = "爆炎火童 · 赤鬼", title = "跃跳爆破兵",   skills = "疯魔高跳 · 抛物线火弹 · 自爆冲锋", portraitRes = "Art/Enemies/oni_bomber",     drops = "火系强化石、精良装备",           bonusAtk = 8,  bonusHp = 36 },
            new BestiaryDef { typeId = "wraith",     name = "幽冥镰灵 · 噬魂", title = "悬浮死神镰",   skills = "幽魂俯冲 · 回旋飞镰 · 噬魂拉扯",   portraitRes = "Art/Enemies/wraith",         drops = "史诗羽织、秘宝武器",             bonusAtk = 12, bonusHp = 52 },
            new BestiaryDef { typeId = "samurai",    name = "影武者浪人",      title = "参道剑客",     skills = "居合拔刀突进 · 残心格挡反击",     portraitRes = "Art/Enemies/samurai",        drops = "凡品/精良打刀、强化石",           bonusAtk = 4,  bonusHp = 18 },
            new BestiaryDef { typeId = "archer",     name = "斗笠妖弓 / 阴阳师",title = "远程机动妖众", skills = "后跳撤步射 · 三连散射 · 贯日狙击", portraitRes = "Art/Enemies/archer",         drops = "暴击饰品玉佩、樱魂",             bonusAtk = 5,  bonusHp = 20 },
            new BestiaryDef { typeId = "lancer",     name = "绯枪统领 · 红莲", title = "第二关 Boss",  skills = "绯枪龙卷冲锋 · 龙骑跃空砸地",     portraitRes = "Art/Enemies/lancer",         drops = "秘宝哥特灵装、净魂樱铃",         bonusAtk = 7,  bonusHp = 32 },
            new BestiaryDef { typeId = "boss_tengu", name = "鬼火天狗 · 雷鸣", title = "第三关 Boss",  skills = "高空雷霆俯冲 · 九天落雷阵",       portraitRes = "Art/Portraits/boss_tengu",   drops = "史诗霓虹光刃、雷鸣天狗扇",       bonusAtk = 11, bonusHp = 48 },
            new BestiaryDef { typeId = "boss_well",     name = "冥渊鬼武者 · 骸炎",title = "第四关 Boss",  skills = "铁壁霸体冲撞 · 碎地双震荡波",      portraitRes = "Art/Enemies/brute",          drops = "史诗重甲羽织、冥渊镇魂钟",     bonusAtk = 14, bonusHp = 68 },
            new BestiaryDef { typeId = "flame_oni",     name = "业火大鬼 · 酒吞",  title = "第五关炎魔",   skills = "熔岩狂暴冲锋 · 炼狱金棒砸地火柱",  portraitRes = "Art/Enemies/flame_oni",      drops = "史诗业火神兵、大量强化石",     bonusAtk = 18, bonusHp = 88 },
            new BestiaryDef { typeId = "frost_wolf",    name = "极寒妖狼 · 霜牙",  title = "第六关狼妖",   skills = "极寒狼跃扑杀 · 霜月瞬斩冰刃",      portraitRes = "Art/Enemies/frost_wolf",     drops = "苍月机能战衣、暴击冰玉",       bonusAtk = 16, bonusHp = 78 },
            new BestiaryDef { typeId = "yukionna",      name = "寒霜雪女 · 苍月",  title = "第六关冰姬",   skills = "冰雾闪现 · 三连晶矛 · 极光冰柱阵", portraitRes = "Art/Enemies/yukionna",       drops = "红品冰霜神装、极品灵饰",       bonusAtk = 20, bonusHp = 96 },
            new BestiaryDef { typeId = "thunder_guard", name = "九霄雷神卫 · 苍穹",title = "第七关雷将",   skills = "雷戟突刺 · 回旋雷戟 · 九霄天罚阵", portraitRes = "Art/Enemies/thunder_guard",  drops = "红品雷鸣天狗扇、高阶神兵",     bonusAtk = 24, bonusHp = 115 },
            new BestiaryDef { typeId = "boss_ronin",    name = "绯樱剑鬼 · 胧月",  title = "第八关剑尊",   skills = "瞬狱影杀 · 跨屏残樱居合 · 剑雨",   portraitRes = "Art/Portraits/boss_oborozuki",drops = "红品神器残月、绯月妖葫芦",    bonusAtk = 26, bonusHp = 128 },
            new BestiaryDef { typeId = "demon_emperor", name = "绯月妖皇 · 鬼神无惨",title = "第九关终极Boss",skills = "彼岸瞬斩 · 血月陨星阵 · 终焉居合", portraitRes = "Art/Enemies/demon_emperor",  drops = "必掉红品终极神器、海量樱魂",   bonusAtk = 36, bonusHp = 180 },
        };

        public static EquipItem CreateFixedSignInItem(string code)
        {
            EquipItem it = null;
            float j1 = UnityEngine.Random.Range(0.92f, 1.18f);
            float j2 = UnityEngine.Random.Range(0.92f, 1.18f);
            float j3 = UnityEngine.Random.Range(0.92f, 1.18f);
            float avgQ = (j1 + j2 + j3) / 3f;
            switch (code)
            {
                case "wp_rare":
                    it = new EquipItem { uid = Guid.NewGuid().ToString("N").Substring(0, 10), templateId = "wp_1", name = "精锻·寒霜樱影太刀", slot = EquipSlot.Weapon, rarity = ItemRarity.Rare, iconRes = "Art/MusouUI/icon_wp_sakura", skinKey = "sakura", baseQualityPct = avgQ, atk = Mathf.RoundToInt(34f * j1), critRate = Mathf.Round(0.085f * j2 * 1000f) / 1000f, maxMp = Mathf.RoundToInt(12f * j3), flavor = "签到赠礼名刀，大幅提升前中期斩杀能力！" };
                    break;
                case "acc_epic":
                    it = new EquipItem { uid = Guid.NewGuid().ToString("N").Substring(0, 10), templateId = "ac_2", name = "秘炼·疾风灵羽坠饰", slot = EquipSlot.Accessory, rarity = ItemRarity.Epic, iconRes = "Art/MusouUI/icon_acc_jade", baseQualityPct = avgQ, atk = Mathf.RoundToInt(26f * j1), def = Mathf.RoundToInt(18f * j2), maxHp = Mathf.RoundToInt(85f * j2), critRate = Mathf.Round(0.095f * j3 * 1000f) / 1000f, mpRegen = Mathf.Round(2.0f * j1 * 10f) / 10f, flavor = "天狗风羽凝结的灵饰，令连招回蓝如行云流水。" };
                    break;
                case "tal_fan":
                    return CreateTalisman("fan", ItemRarity.Epic, 0.94f);
                case "ar_legend":
                    it = new EquipItem { uid = Guid.NewGuid().ToString("N").Substring(0, 10), templateId = "ar_3", name = "妖斩·绯樱祭礼和服", slot = EquipSlot.Armor, rarity = ItemRarity.Legendary, iconRes = "Art/MusouUI/icon_ar_kimono", skinKey = "sakura", bonusEarKey = "sakura", baseQualityPct = avgQ, def = Mathf.RoundToInt(64f * j1), maxHp = Mathf.RoundToInt(235f * j2), maxMp = Mathf.RoundToInt(55f * j3), mpRegen = Mathf.Round(2.6f * j1 * 10f) / 10f, flavor = "七日庆典史诗神装，兼顾高血量与灵力续航！" };
                    break;
                case "starter_jade":
                    it = new EquipItem { uid = Guid.NewGuid().ToString("N").Substring(0, 10), templateId = "ac_1", name = "精锻·翡翠樱纹勾玉", slot = EquipSlot.Accessory, rarity = ItemRarity.Rare, iconRes = "Art/MusouUI/icon_acc_jade", baseQualityPct = avgQ, atk = Mathf.RoundToInt(16f * j1), def = Mathf.RoundToInt(11f * j2), maxHp = Mathf.RoundToInt(58f * j2), critRate = Mathf.Round(0.055f * j3 * 1000f) / 1000f, mpRegen = Mathf.Round(1.2f * j1 * 10f) / 10f, flavor = "新手福利大礼包特赠！蕴含古樱灵力的温润勾玉。" };
                    break;
                default: return null;
            }
            if (it != null)
            {
                if (it.rarity >= ItemRarity.Epic)
                {
                    RollAffixWithPotency(it.rarity, out string afId, out float afRoll, out int afGrade);
                    it.affixId = afId; it.affixRoll = afRoll; it.affixGrade = afGrade;
                }
                RollSubStatsForItem(it);
            }
            return it;
        }

        /// <summary>Builds a truly Endless Demon Tower challenge floor (Floors 1..∞) with escalating armor & rewards!</summary>
        public static StageDef CreateTowerFloorStage(int floor)
        {
            floor = Mathf.Max(1, floor);
            int biomeIdx = (floor - 1) % Stages.Length;
            var tpl = Stages[biomeIdx];
            string bossType = (floor % 10 == 0) ? "demon_emperor"
                            : (floor % 6 == 0 ? "boss_ronin"
                            : (floor % 5 == 0 ? "thunder_guard"
                            : (floor % 4 == 0 ? "yukionna"
                            : (floor % 3 == 0 ? "flame_oni"
                            : (floor % 2 == 0 ? "boss_tengu" : "elite_ronin")))));
            string realmTierTag = floor > 40 ? "鸿蒙绝境·" : (floor > 20 ? "无尽深渊·" : "");
            string bossNm = $"{realmTierTag}妖塔第 {floor} 层镇守 · " + (bossType == "demon_emperor" ? "绯月妖皇幻影"
                          : bossType == "boss_ronin" ? "胧月剑影"
                          : bossType == "thunder_guard" ? "苍穹雷神卫"
                          : bossType == "yukionna" ? "苍月雪女"
                          : bossType == "flame_oni" ? "炎狱鬼王"
                          : bossType == "boss_tengu" ? "雷鸣天狗" : "赤甲鬼将");
            string bossPort = bossType == "demon_emperor" ? "Art/Enemies/demon_emperor"
                            : bossType == "boss_ronin"    ? "Art/Portraits/boss_oborozuki"
                            : bossType == "thunder_guard" ? "Art/Enemies/thunder_guard"
                            : bossType == "yukionna"      ? "Art/Enemies/yukionna"
                            : bossType == "flame_oni"     ? "Art/Enemies/flame_oni"
                            : bossType == "boss_tengu"    ? "Art/Portraits/boss_tengu"
                            : "Art/Enemies/samurai";

            float recPwrF = 1050f * Mathf.Pow(1.27f, Mathf.Min(floor - 1, 19))
                          * (floor > 20 ? Mathf.Pow(1.18f, Mathf.Min(floor - 20, 60)) : 1f);
            int recPwr = Mathf.Clamp(Mathf.RoundToInt(recPwrF), 1050, 99999999);

            return new StageDef
            {
                stageIndex = Mathf.Min(Stages.Length - 1, (floor - 1) / 2),
                isTowerFloor = true,
                towerFloor = floor,
                code = $"妖塔 {floor} 层",
                title = $"无尽妖塔 · 第 {floor} 劫",
                subtitle = $"ENDLESS DEMON TOWER · F{floor}",
                theme = tpl.theme,
                bgResource = tpl.bgResource,
                lightColor = tpl.lightColor,
                lightIntensity = tpl.lightIntensity,
                isDarkCavern = tpl.isDarkCavern,
                recLevel = Mathf.Min(45, 2 + floor),
                recPower = recPwr,
                stageLength = 34f,
                bossDisplayName = bossNm,
                bossPortraitRes = bossPort,
                signatureTalismanId = tpl.signatureTalismanId,
                baseSoulReward = 95 + floor * 42,
                baseExpReward = 220 + floor * 130,
                baseStoneReward = 6 + floor * 3,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 6f,  x1 = 11f, y = 2.35f },
                    new PlatformSpec { x0 = 21f, x1 = 27f, y = 2.45f },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 3f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = $"妖塔第 {floor} 层 · 试炼前阵",
                        enemies = new[] {
                            new StageEnemySpec { type = floor % 2 == 1 ? "ninja" : "lancer",       offsetX = 10.2f, isElite = floor >= 3 },
                            new StageEnemySpec { type = floor % 3 == 0 ? "wraith" : "oni_bomber",  offsetX = 12.6f, isElite = floor >= 5 },
                            new StageEnemySpec { type = floor % 2 == 0 ? "kitsune" : "onmyoji",    offsetX = 14.6f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 18f, lockMinX = 15f, lockMaxX = 34f, bannerTitle = $"妖塔第 {floor} 层 · 镇塔妖王",
                        enemies = new[] {
                            new StageEnemySpec { type = floor % 3 == 1 ? "kitsune" : (floor >= 6 ? "wraith" : "ninja"), offsetX = 27.4f, isElite = floor >= 7 },
                            new StageEnemySpec { type = bossType, offsetX = 29.8f, isBoss = true, customName = bossNm },
                        }
                    },
                },
            };
        }

        // =========================================================================
        // DEEP ARPG MULTI-LINE GRADED SUB-STATS (13 TYPES, C/B/A/S ROLLS) + 12 LEGENDARY PASSIVES!
        // =========================================================================
        public struct SubStatDef
        {
            public string id;
            public string label;
            public bool isPercent;
            public float minBase; // Base roll min at Rare (rarity 1)
            public float maxBase; // Base roll max at Rare (rarity 1)
            public Color col;
        }

        public static readonly SubStatDef[] SubStatPool =
        {
            new SubStatDef { id = "atk_pct",     label = "攻击增幅", isPercent = true,  minBase = 0.025f,maxBase = 0.078f,col = new Color(1.00f, 0.78f, 0.36f, 1f) },
            new SubStatDef { id = "hp_pct",      label = "气血增幅", isPercent = true,  minBase = 0.032f,maxBase = 0.098f,col = new Color(1.00f, 0.56f, 0.78f, 1f) },
            new SubStatDef { id = "def_flat",    label = "护甲防御", isPercent = false, minBase = 12f,   maxBase = 38f,   col = new Color(0.56f, 0.86f, 1.00f, 1f) },
            new SubStatDef { id = "crit_rate",   label = "会心暴击", isPercent = true,  minBase = 0.015f,maxBase = 0.048f,col = new Color(1.00f, 0.38f, 0.48f, 1f) },
            new SubStatDef { id = "crit_dmg",    label = "暴击伤害", isPercent = true,  minBase = 0.050f,maxBase = 0.155f,col = new Color(1.00f, 0.52f, 0.28f, 1f) },
            new SubStatDef { id = "armor_pen",   label = "破甲穿透", isPercent = true,  minBase = 0.035f,maxBase = 0.110f,col = new Color(0.92f, 0.62f, 1.00f, 1f) },
            new SubStatDef { id = "skill_dmg",   label = "绝学增伤", isPercent = true,  minBase = 0.035f,maxBase = 0.105f,col = new Color(0.45f, 0.94f, 1.00f, 1f) },
            new SubStatDef { id = "cdr",         label = "神速冷却", isPercent = true,  minBase = 0.020f,maxBase = 0.065f,col = new Color(0.38f, 0.96f, 0.74f, 1f) },
            new SubStatDef { id = "lifesteal",   label = "饮血续航", isPercent = true,  minBase = 0.008f,maxBase = 0.028f,col = new Color(1.00f, 0.32f, 0.52f, 1f) },
            new SubStatDef { id = "dodge",       label = "身法闪避", isPercent = true,  minBase = 0.012f,maxBase = 0.042f,col = new Color(0.58f, 0.98f, 0.86f, 1f) },
            new SubStatDef { id = "stagger_dmg", label = "碎盾破韧", isPercent = true,  minBase = 0.045f,maxBase = 0.140f,col = new Color(1.00f, 0.84f, 0.34f, 1f) },
            new SubStatDef { id = "final_dmg",   label = "终伤增幅", isPercent = true,  minBase = 0.018f,maxBase = 0.056f,col = new Color(0.44f, 0.84f, 1.00f, 1f) },
            new SubStatDef { id = "soul_luck",   label = "聚灵福缘", isPercent = true,  minBase = 0.045f,maxBase = 0.150f,col = new Color(0.96f, 0.88f, 0.54f, 1f) },
        };

        public static SubStatDef? GetSubStatDef(string id)
        {
            foreach (var s in SubStatPool) if (s.id == id) return s;
            return null;
        }

        public static int GetSubStatCountForRarity(ItemRarity r)
        {
            switch (r)
            {
                case ItemRarity.Common:     return 0;
                case ItemRarity.Rare:       return 1;
                case ItemRarity.Epic:       return 2;
                case ItemRarity.Legendary:
                case ItemRarity.Mythic:     return 3;
                case ItemRarity.Immortal:
                case ItemRarity.Divine:     return 4;
                default:                    return 5; // Chaos & Primordial -> 5 sub-stat lines!
            }
        }

        public static string GetRollGradeTag(int grade) => grade >= 3 ? "★S" : (grade == 2 ? "A" : (grade == 1 ? "B" : "C"));

        public static Color GetRollGradeColor(int grade) => grade >= 3 ? new Color(1.00f, 0.88f, 0.32f, 1f)
            : (grade == 2 ? new Color(0.88f, 0.54f, 1.00f, 1f)
            : (grade == 1 ? new Color(0.42f, 0.84f, 1.00f, 1f) : new Color(0.76f, 0.74f, 0.84f, 1f)));

        public static string FormatSubStatLine(EquipSubStat ss)
        {
            var def = GetSubStatDef(ss.statId);
            string lbl = def.HasValue ? def.Value.label : ss.statId;
            string valStr = (def.HasValue && !def.Value.isPercent) ? $"+{Mathf.RoundToInt(ss.value)}" : $"+{ss.value * 100f:F1}%";
            return $"[{GetRollGradeTag(ss.rollGrade)}] {lbl} {valStr}";
        }

        public static void RollSubStatsForItem(EquipItem item, bool preserveLocked = false)
        {
            if (item == null) return;
            if (item.subStats == null) item.subStats = new List<EquipSubStat>();
            int wantCount = GetSubStatCountForRarity(item.rarity);
            if (wantCount <= 0) { item.subStats.Clear(); return; }

            var kept = new List<EquipSubStat>();
            var usedIds = new HashSet<string>();
            if (preserveLocked)
            {
                foreach (var ss in item.subStats)
                    if (ss != null && ss.locked && kept.Count < wantCount) { kept.Add(ss); usedIds.Add(ss.statId); }
            }

            // Balanced tier scaling from Rare (1.0x) to Primordial (2.12x) + Ascension bonus!
            int rInt = Mathf.Clamp((int)item.rarity, 1, 8);
            float tierMult = (1f + (rInt - 1) * 0.16f) * (1f + item.ascensionTier * 0.08f);

            // Slot-weighted pool bias: Weapons favor offensive stats, Armors favor defensive/survival, Accessories/Talismans roll everything!
            while (kept.Count < wantCount)
            {
                SubStatDef pick = SubStatPool[UnityEngine.Random.Range(0, SubStatPool.Length)];
                for (int tries = 0; tries < 14; tries++)
                {
                    var cand = SubStatPool[UnityEngine.Random.Range(0, SubStatPool.Length)];
                    if (usedIds.Contains(cand.id)) continue;
                    // Gate rare endgame stats slightly toward higher tiers
                    if (cand.id == "final_dmg" && rInt < 3 && tries < 8) continue;
                    if (item.slot == EquipSlot.Weapon && (cand.id == "def_flat" || cand.id == "hp_pct") && tries < 4) continue;
                    if (item.slot == EquipSlot.Armor && (cand.id == "armor_pen" || cand.id == "crit_dmg") && tries < 3) continue;
                    pick = cand; break;
                }
                usedIds.Add(pick.id);

                // Quality roll t in [0..1] (higher rarities have slightly better S-roll chance!)
                float t = Mathf.Clamp01(UnityEngine.Random.value + (rInt >= 5 ? 0.10f : 0f) + (rInt >= 7 ? 0.08f : 0f));
                int grade = t >= 0.86f ? 3 : (t >= 0.58f ? 2 : (t >= 0.28f ? 1 : 0));
                float rawVal = Mathf.Lerp(pick.minBase, pick.maxBase, t) * tierMult;
                if (!pick.isPercent) rawVal = Mathf.Round(rawVal);
                else rawVal = Mathf.Round(rawVal * 1000f) / 1000f;

                kept.Add(new EquipSubStat { statId = pick.id, value = rawVal, rollGrade = grade, locked = false });
            }
            item.subStats = kept;
        }

        public struct AffixDef
        {
            public string id;
            public string tag;
            public string desc;
            public Color col;
        }

        public static readonly AffixDef[] AffixList =
        {
            new AffixDef { id = "thunder",         tag = "雷殛",     desc = "攻击命中 25% 召青雷追加 55% 攻范围雷伤与破防",             col = new Color(0.42f, 0.92f, 1.00f, 1f) },
            new AffixDef { id = "lifesteal",       tag = "嗜血",     desc = "暴击命中立刻回复 6% 最大生命值，高暴击续航极强",           col = new Color(1.00f, 0.36f, 0.52f, 1f) },
            new AffixDef { id = "haste",           tag = "疾风",     desc = "所有主动技能与法宝冷却时间额外缩短 18%",                   col = new Color(0.45f, 0.98f, 0.65f, 1f) },
            new AffixDef { id = "musou",           tag = "狂怒",     desc = "无双怒气积攒速度大幅提升 +35%，极速开启奥义觉醒",          col = new Color(1.00f, 0.78f, 0.28f, 1f) },
            new AffixDef { id = "nova",            tag = "樱爆",     desc = "每 4 次命中触发绯樱爆裂（85% 攻范围爆伤 + 破防）",         col = new Color(1.00f, 0.64f, 0.88f, 1f) },
            new AffixDef { id = "execute",         tag = "绝命斩杀", desc = "对生命低于 35% 的妖魔与 Boss 造成 +45% 终结暴伤！",       col = new Color(1.00f, 0.26f, 0.36f, 1f) },
            new AffixDef { id = "frostbite",       tag = "极寒霜印", desc = "攻击 30% 冻结减速敌人 35%（3 秒内受击伤害 +20%！）",       col = new Color(0.54f, 0.92f, 1.00f, 1f) },
            new AffixDef { id = "burn",            tag = "红莲业火", desc = "技能命中引燃业火，3 秒持续灼烧 65% 攻无视护甲真伤！",      col = new Color(1.00f, 0.52f, 0.18f, 1f) },
            new AffixDef { id = "shield_breaker",  tag = "碎岳破盾", desc = "Boss 破防效率 +65%，且破防眩晕期间暴击率直接 +30%！",     col = new Color(1.00f, 0.86f, 0.34f, 1f) },
            new AffixDef { id = "phantom_dodge",   tag = "幻影流光", desc = "闪避率 +10%；闪避或见切成功自动反斩樱月波并回蓝 15！",     col = new Color(0.62f, 0.98f, 0.84f, 1f) },
            new AffixDef { id = "berserk",         tag = "修罗狂战", desc = "每损失 10% 生命，额外获得 +8% 最终伤害与 +3% 吸血！",     col = new Color(0.96f, 0.22f, 0.44f, 1f) },
            new AffixDef { id = "primordial_echo", tag = "太虚回响", desc = "施放 [U/I/O] 绝学 28% 概率立刻返还 50% 灵力并刷新冷却！", col = new Color(0.86f, 0.48f, 1.00f, 1f) },
        };

        public static AffixDef? GetAffix(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var a in AffixList) if (a.id == id) return a;
            return null;
        }

        public static string RollAffixForRarity(ItemRarity rar, string excludeId = null)
        {
            if (rar < ItemRarity.Epic) return "";
            for (int t = 0; t < 8; t++)
            {
                var pick = AffixList[UnityEngine.Random.Range(0, AffixList.Length)].id;
                if (pick != excludeId) return pick;
            }
            return AffixList[0].id;
        }

        /// <summary>Rolls a Legendary Passive WITH fluctuating potency (0.74x..1.36x) & grade (C/B/A/★S)!</summary>
        public static void RollAffixWithPotency(ItemRarity rar, out string affixId, out float affixRoll, out int affixGrade, string excludeId = null)
        {
            affixId = RollAffixForRarity(rar, excludeId);
            if (string.IsNullOrEmpty(affixId)) { affixRoll = 1f; affixGrade = 1; return; }
            int rInt = Mathf.Clamp((int)rar, 2, 8);
            float t = Mathf.Clamp01(UnityEngine.Random.value + (rInt >= 5 ? 0.08f : 0f) + (rInt >= 7 ? 0.08f : 0f));
            affixRoll = Mathf.Round(Mathf.Lerp(0.74f, 1.36f, t) * 100f) / 100f;
            affixGrade = t >= 0.85f ? 3 : (t >= 0.56f ? 2 : (t >= 0.26f ? 1 : 0));
        }

        /// <summary>Formats any of the 12 Legendary Passives with its exact rolled fluctuating values (ZH / EN / JA)!</summary>
        public static string FormatAffixDesc(string id, float roll)
        {
            float r = Mathf.Clamp(roll > 0.01f ? roll : 1f, 0.70f, 1.40f);
            switch (id)
            {
                case "thunder":
                    int tc = Mathf.RoundToInt(24f * r), td = Mathf.RoundToInt(55f * r);
                    return MusouLoc.Pick(
                        $"攻击命中 {tc}% 召青雷追加 {td}% 攻范围雷伤与破防",
                        $"Hits have {tc}% chance to call lightning ({td}% ATK AoE + break).",
                        $"攻撃命中時{tc}%で蒼雷召喚（{td}%攻撃範囲雷ダメ＆破防）");
                case "lifesteal":
                    float lh = Mathf.Round(5.5f * r * 10f) / 10f;
                    return MusouLoc.Pick(
                        $"暴击命中立刻回复 {lh:F1}% 最大生命值，高暴击续航极强",
                        $"Critical hits restore {lh:F1}% Max HP for strong sustain.",
                        $"会心命中時に最大HP{lh:F1}%を即時回復、高会心ビルドに最適");
                case "haste":
                    int hc = Mathf.RoundToInt(17f * r);
                    return MusouLoc.Pick(
                        $"所有主动技能与法宝冷却时间额外缩短 {hc}%",
                        $"Reduces all Active Skill & Talisman cooldowns by an extra {hc}%.",
                        $"全発動絶技と法宝のクールタイムをさらに{hc}%短縮");
                case "musou":
                    int mg = Mathf.RoundToInt(35f * r);
                    return MusouLoc.Pick(
                        $"无双怒气积攒速度大幅提升 +{mg}%，极速开启奥义觉醒",
                        $"Boosts Musou gauge gain by +{mg}% for rapid Ultimate bursts.",
                        $"無双ゲージ蓄積速度+{mg}%、超高速で奥義覚醒を発動");
                case "nova":
                    int nd = Mathf.RoundToInt(85f * r);
                    return MusouLoc.Pick(
                        $"每 4 次命中触发绯樱爆裂（{nd}% 攻范围爆伤 + 破防）",
                        $"Every 4th hit triggers Sakura Nova ({nd}% ATK AoE + guard break).",
                        $"4回命中ごとに緋桜爆裂（{nd}%攻撃範囲爆傷＋破防）発動");
                case "execute":
                    int ed = Mathf.RoundToInt(45f * r);
                    return MusouLoc.Pick(
                        $"对生命低于 35% 的妖魔与 Boss 造成 +{ed}% 终结暴伤！",
                        $"Deals +{ed}% bonus damage to enemies & Bosses below 35% HP!",
                        $"HP35%以下の妖魔とボスに対し＋{ed}%の終結ダメージ！");
                case "frostbite":
                    int fc = Mathf.RoundToInt(28f * r), fv = Mathf.RoundToInt(20f * r);
                    return MusouLoc.Pick(
                        $"攻击 {fc}% 冻结减速敌人 35%（3 秒内受击伤害 +{fv}%！）",
                        $"{fc}% chance to chill foes (-35% speed, +{fv}% damage taken for 3s)!",
                        $"攻撃時{fc}%で3秒間霜凍付与（速度-35%・被ダメ+{fv}%）！");
                case "burn":
                    int bd = Mathf.RoundToInt(65f * r);
                    return MusouLoc.Pick(
                        $"技能命中引燃业火，3 秒持续灼烧 {bd}% 攻无视护甲真伤！",
                        $"Skills ignite armor-ignoring burn ({bd}% ATK/s true damage for 3s)!",
                        $"絶技命中で3秒間業火燃焼（毎秒{bd}%攻撃の装甲無視真ダメ）！");
                case "shield_breaker":
                    int sb = Mathf.RoundToInt(65f * r), sc = Mathf.RoundToInt(28f * r);
                    return MusouLoc.Pick(
                        $"Boss 破防效率 +{sb}%，且破防眩晕期间暴击率直接 +{sc}%！",
                        $"+{sb}% Boss stagger break & +{sc}% Crit Rate against broken Bosses!",
                        $"ボス破防効率+{sb}%、さらに破防気絶中は会心率+{sc}%！");
                case "phantom_dodge":
                    int pd = Mathf.RoundToInt(9f * r), pm = Mathf.RoundToInt(15f * r);
                    return MusouLoc.Pick(
                        $"闪避率 +{pd}%；闪避或见切成功自动反斩樱月波并回蓝 {pm}！",
                        $"+{pd}% Dodge; dodging or parrying fires a homing wave & +{pm} MP!",
                        $"回避率+{pd}%；回避か見切り成功で追尾桜月波反撃＆MP{pm}回復！");
                case "berserk":
                    float bk = Mathf.Round(7.5f * r * 10f) / 10f;
                    float bl = Mathf.Round(2.4f * r * 10f) / 10f;
                    return MusouLoc.Pick(
                        $"每损失 10% 生命，额外获得 +{bk:F1}% 最终伤害与 +{bl:F1}% 吸血！",
                        $"Gain +{bk:F1}% Final DMG & +{bl:F1}% Lifesteal per 10% missing HP!",
                        $"失ったHP10%ごとに最終ダメ+{bk:F1}%＆吸血+{bl:F1}%獲得！");
                case "primordial_echo":
                    int ec = Mathf.RoundToInt(27f * r);
                    return MusouLoc.Pick(
                        $"施放 [U/I/O] 绝学 {ec}% 概率立刻返还 50% 灵力并刷新冷却！",
                        $"{ec}% chance on [U/I/O] skills to refund 50% MP & reset cooldown!",
                        $"[U/I/O]絶技発動時{ec}%でMP50%返還＆クールタイム即時リセット！");
                default:
                    var af = GetAffix(id);
                    return af.HasValue ? MusouLoc.T(af.Value.desc) : "";
            }
        }

        public struct SetBonusDef
        {
            public string skinKey;
            public string name;
            public string desc;
        }

        public static SetBonusDef? GetSetBonus(string skinKey)
        {
            switch (skinKey)
            {
                case "sakura":  return new SetBonusDef { skinKey = "sakura",  name = "绯樱祭礼 (2件套)", desc = "技能伤害 +25% · 灵力回复 +2.5/秒" };
                case "cyber":   return new SetBonusDef { skinKey = "cyber",   name = "苍雷机能 (2件套)", desc = "暴击率 +12% · 暴击伤害 +30%" };
                case "gothic":  return new SetBonusDef { skinKey = "gothic",  name = "暗夜绯月 (2件套)", desc = "暴击伤害 +40% · 攻击附带 4% 吸血" };
                case "paladin": return new SetBonusDef { skinKey = "paladin", name = "圣殿裁决 (2件套)", desc = "生命上限 +25% · 受到伤害 -18%" };
                default: return null;
            }
        }

        public struct GemDef
        {
            public string type;
            public string name;
            public string statDesc;
            public Color col;
        }

        public static readonly GemDef[] GemList =
        {
            new GemDef { type = "ruby",     name = "赤炎玉", statDesc = "攻+10/+2%",    col = new Color(1.00f, 0.36f, 0.44f, 1f) },
            new GemDef { type = "emerald",  name = "翠灵玉", statDesc = "血+65 防+10",  col = new Color(0.40f, 0.96f, 0.62f, 1f) },
            new GemDef { type = "amethyst", name = "紫电玉", statDesc = "暴+1.5/伤+4%", col = new Color(0.84f, 0.48f, 1.00f, 1f) },
            new GemDef { type = "sapphire", name = "玄冰玉", statDesc = "蓝+0.7 技+2%", col = new Color(0.42f, 0.88f, 1.00f, 1f) },
        };

        public static GemDef? GetGem(string type)
        {
            if (string.IsNullOrEmpty(type)) return null;
            foreach (var g in GemList) if (g.type == type) return g;
            return null;
        }

        public struct PetDef
        {
            public int index;
            public string id;
            public string name;
            public string title;
            public string iconRes;
            public string evolvedName;
            public string evolvedTitle;
            public string evolvedIconRes;
            public string s1SpineId;
            public string s2SpineId;
            public string realmTitle;
            public string realmSubtitle;
            public int realmRecLevel;
            public int realmRecPower;
            public string realmTheme;
            public string realmBgRes;
            public Color elemCol;
            public string unlockHint;
            public string skillTitle;
            public string skillDesc;
            public int atkPerLv;
            public int hpPerLv;
            public float critPerLv;
            public float mpRegenPerLv;
        }

        public static readonly PetDef[] PetList =
        {
            new PetDef {
                index = 0, id = "pet_fox",
                name = "炎尾小狐", title = "一阶幼态 · 赤焰灵狐", iconRes = "Art/MusouUI/pet_fox",
                evolvedName = "炽焰九尾仙狐", evolvedTitle = "二阶真身 · 九尾天狐", evolvedIconRes = "Art/MusouUI/pet_fox_s2",
                s1SpineId = "pet_fox_s1", s2SpineId = "pet_fox_s2",
                realmTitle = "烈焰狐谷", realmSubtitle = "FLAME FOX SANCTUARY",
                realmRecLevel = 3, realmRecPower = 1200, realmTheme = "torii", realmBgRes = "Art/Backgrounds/bg_act1_torii",
                elemCol = new Color(1.00f, 0.52f, 0.24f, 1f),
                unlockHint = "前往【烈焰狐谷】秘境削弱后用御灵葫芦收服",
                skillTitle = "【主动】狐火追魂弹",
                skillDesc = "每 2.6 秒喷射追踪绯红狐火轰击妖鬼（75% + 12%/级 攻击），Lv.5 蜕变进化为【炽焰九尾仙狐】并觉醒双发连弹！",
                atkPerLv = 12, hpPerLv = 24, critPerLv = 0.008f, mpRegenPerLv = 0.2f
            },
            new PetDef {
                index = 1, id = "pet_sakura",
                name = "樱露小灵", title = "一阶幼态 · 青樱花灵", iconRes = "Art/MusouUI/pet_sakura",
                evolvedName = "花神樱月仙姬", evolvedTitle = "二阶真身 · 樱月花神", evolvedIconRes = "Art/MusouUI/pet_sakura_s2",
                s1SpineId = "pet_sakura_s1", s2SpineId = "pet_sakura_s2",
                realmTitle = "青樱仙林", realmSubtitle = "BLOSSOM SPIRIT GROVE",
                realmRecLevel = 6, realmRecPower = 2800, realmTheme = "bridge", realmBgRes = "Art/Backgrounds/bg_act3_bridge",
                elemCol = new Color(0.45f, 0.96f, 0.72f, 1f),
                unlockHint = "前往【青樱仙林】秘境削弱后用御灵葫芦收服",
                skillTitle = "【主动】樱露治愈光",
                skillDesc = "每 6.2 秒为雪音回复 6%+0.6%/级 生命与 12 灵力，并齐射落樱灵针！Lv.5 蜕变进化为【花神樱月仙姬】大幅提速！",
                atkPerLv = 6, hpPerLv = 68, critPerLv = 0.005f, mpRegenPerLv = 0.55f
            },
            new PetDef {
                index = 2, id = "pet_thunder",
                name = "雷羽小鸮", title = "一阶幼态 · 雷翼灵鸮", iconRes = "Art/MusouUI/pet_thunder",
                evolvedName = "苍穹雷神雕", evolvedTitle = "二阶真身 · 雷鼓神雕", evolvedIconRes = "Art/MusouUI/pet_thunder_s2",
                s1SpineId = "pet_thunder_s1", s2SpineId = "pet_thunder_s2",
                realmTitle = "九霄雷崖", realmSubtitle = "THUNDER FALCON CLIFF",
                realmRecLevel = 10, realmRecPower = 5800, realmTheme = "summit", realmBgRes = "Art/Backgrounds/bg_act4_summit",
                elemCol = new Color(0.42f, 0.88f, 1.00f, 1f),
                unlockHint = "前往【九霄雷崖】秘境削弱后用御灵葫芦收服",
                skillTitle = "【主动】九天破防青雷",
                skillDesc = "每 3.0 秒劈落青雷重创敌群（95% + 15%/级 攻击）并大幅削减 Boss 护盾！Lv.5 蜕变进化为【苍穹雷神雕】双雷齐发！",
                atkPerLv = 10, hpPerLv = 30, critPerLv = 0.022f, mpRegenPerLv = 0.25f
            },
        };

        public static PetDef GetPet(string id)
        {
            foreach (var p in PetList) if (p.id == id) return p;
            return PetList[0];
        }

        public static string GetPetDisplayName(PetDef p, int lv) => lv >= 5 ? p.evolvedName : p.name;
        public static string GetPetDisplayTitle(PetDef p, int lv) => lv >= 5 ? p.evolvedTitle : p.title;
        public static string GetPetDisplayIcon(PetDef p, int lv) => lv >= 5 ? p.evolvedIconRes : p.iconRes;
        public static string GetPetSpineId(PetDef p, int lv) => lv >= 5 ? p.s2SpineId : p.s1SpineId;

        /// <summary>Builds a dedicated 《造梦西游》-style Spirit Pet Capture Realm (灵兽秘境)!</summary>
        public static StageDef CreatePetRealmStage(string petId)
        {
            var pet = GetPet(petId);
            int tier = pet.index; // 0=fox, 1=sakura, 2=thunder
            string g1 = tier == 0 ? "ninja" : (tier == 1 ? "kitsune" : "wraith");
            string g2 = tier == 0 ? "oni_bomber" : (tier == 1 ? "lancer" : "ninja");
            string g3 = tier == 0 ? "kitsune" : (tier == 1 ? "onmyoji" : "kitsune");

            return new StageDef
            {
                stageIndex = tier == 0 ? 1 : (tier == 1 ? 2 : 4),
                isPetRealm = true,
                petRealmPetId = pet.id,
                code = $"灵兽秘境",
                title = pet.realmTitle,
                subtitle = $"SPIRIT PET REALM · {pet.realmSubtitle}",
                theme = pet.realmTheme,
                bgResource = pet.realmBgRes,
                lightColor = Color.Lerp(Color.white, pet.elemCol, 0.26f),
                lightIntensity = 0.84f,
                recLevel = pet.realmRecLevel,
                recPower = pet.realmRecPower,
                stageLength = 34f,
                bossDisplayName = $"野生灵兽 · {pet.name}",
                bossPortraitRes = pet.iconRes,
                signatureTalismanId = "gourd",
                baseSoulReward = 85 + tier * 55,
                baseExpReward = 220 + tier * 140,
                baseStoneReward = 6 + tier * 4,
                platforms = new[]
                {
                    new PlatformSpec { x0 = 6f,  x1 = 11f, y = 2.35f },
                    new PlatformSpec { x0 = 21f, x1 = 27f, y = 2.45f },
                },
                zones = new[]
                {
                    new StageZoneSpec {
                        triggerX = 3f, lockMinX = 0f, lockMaxX = 16f, bannerTitle = $"【{pet.realmTitle}】 · 秘境守林妖群",
                        enemies = new[] {
                            new StageEnemySpec { type = g1, offsetX = 10.2f },
                            new StageEnemySpec { type = g2, offsetX = 12.6f, isElite = tier >= 1 },
                            new StageEnemySpec { type = g3, offsetX = 14.6f },
                        }
                    },
                    new StageZoneSpec {
                        triggerX = 18f, lockMinX = 15f, lockMaxX = 34f, bannerTitle = $"野生灵兽现身 · {pet.name}！",
                        enemies = new[] {
                            new StageEnemySpec { type = "wild_" + pet.id, offsetX = 28.8f, isBoss = true, customName = $"野生灵兽 · {pet.name}" },
                        }
                    },
                },
            };
        }

        public static BossDialogueLine[] GetPetRealmIntroDialogue(PetDef pet)
        {
            return new[]
            {
                new BossDialogueLine { isHero = false, speaker = $"野生灵兽 · {pet.name}", text = $"嗷呜～！人类闯入者，这里是【{pet.realmTitle}】，休想轻易让我臣服！" },
                new BossDialogueLine { isHero = true,  speaker = "星见·雪音", text = $"好有灵性的小家伙！先把它血量打到 35% 以下陷入【虚弱】，再按 [C] 祭出御灵金葫芦收服它！" },
            };
        }

        public struct BossDialogueLine
        {
            public bool isHero;
            public string speaker;
            public string text;
        }

        public static BossDialogueLine[] GetBossIntroDialogue(int stageIdx, bool isTower, int towerFloor)
        {
            if (isTower)
            {
                if (towerFloor % 5 != 0 && towerFloor != 1) return null;
                return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = $"妖塔第 {towerFloor} 层镇守", text = $"区区人类巫女，竟敢孤身闯入无尽妖塔第 {towerFloor} 劫？留下你的神兵吧！" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",              text = "正好拿你试试新炼的太刀与见切！看我破开你的护盾！" },
                };
            }
            switch (stageIdx)
            {
                case 0: return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = "赤甲鬼武者 · 影牙", text = "千本鸟居已被妖雾封锁！星见家的小丫头，休想再往前踏出半步！" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",        text = "占我神社、扰我主城祭典……看我用 [L] 见切与绯樱斩劈碎你的妖甲！" },
                };
                case 1: return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = "血枪统领 · 破军", text = "能过鸟居算你有点本事，但这条飞檐长街的血枪阵，还没人能活着闯过！" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",       text = "趁早把你们抢走的秘宝交出来，免得吃我一记烈樱火魔闪！" },
                };
                case 2: return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = "鬼火天狗 · 雷鸣", text = "桀桀桀！月影水廊之上，九天雷罚皆听吾号令！且看你往哪里躲！" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",       text = "地上亮红光就是落雷前兆对吧？接招吧，把你的雷鸣天狗扇爆出来！" },
                };
                case 3: return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = "冥渊鬼武者 · 骸炎", text = "枯井深渊沉睡百年的怨火已醒……你的灵力很快就会化为枯骨之灰！" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",        text = "装神弄鬼！趁破防眩晕一波带走，顺便收了你的冥渊镇魂钟！" },
                };
                case 4: return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = "炎狱鬼王 · 酒吞赤童", text = "哈哈哈！竟然闯进鬼族火山炼狱！尝尝我这根熔岩金棒的滋味吧！" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",           text = "好烫的熔岩热浪……但只要看准砸地红圈闪避见切，就能破开你的霸体！" },
                };
                case 5: return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = "雪原冰姬 · 苍月雪女", text = "凡人的呼吸太灼热了……留在极光古祠，化作永不融化的冰雕吧。" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",           text = "冰晶矛也能用 [L] 见切弹反回去！雪女，把前往九霄雷殿的路让开！" },
                };
                case 6: return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = "雷部大将 · 苍穹雷神", text = "血月降世，九霄神殿归顺妖皇！区区巫女，岂敢直面天罚雷戟！" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",           text = "连九霄雷部都被血月妖皇控制了吗……那我就一刀劈散你身上的妖气！" },
                };
                case 7: return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = "绯樱剑鬼 · 胧月", text = "雪音……你果然一路斩破炎狱、冻土与雷殿登上了天守绝顶。想见彼岸妖皇，先过我这柄残月！" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",       text = "胧月前辈！我会用星见流最强的剑意斩断束缚你的血月咒印！" },
                };
                default: return new[]
                {
                    new BossDialogueLine { isHero = false, speaker = "绯月妖皇 · 鬼神无惨", text = "区区星见流末裔，竟踏碎三界妖域直抵彼岸神座……那就连同这轮破碎血月一起，化作红莲灰烬吧！" },
                    new BossDialogueLine { isHero = true,  speaker = "星见·雪音",           text = "一切百鬼夜行的源头就在这里！集齐灵宠、法宝与无双剑意——今日彻底终结血月之劫！！" },
                };
            }
        }

        // =========================================================================
        // BOSS CRAFTING BLUEPRINTS, TRANSMOG WARDROBE, 9-BOSS RUSH & STORY BOOKENDS!
        // =========================================================================
        public struct BlueprintDef
        {
            public string id;
            public string name;
            public EquipSlot slot;
            public ItemRarity rarity;
            public string skinKey;
            public string earKey;
            public string talismanId;
            public string iconRes;
            public string desc;
            public int soulsCost;
            public int stonesCost;
            public int needTengu;
            public int needOni;
            public int needThunder;
            public int needEmperor;
        }

        public static readonly BlueprintDef[] Blueprints =
        {
            new BlueprintDef {
                id = "bp_immortal_blade", name = "仙铸·青霄落樱太刀", slot = EquipSlot.Weapon, rarity = ItemRarity.Immortal,
                skinKey = "sakura", iconRes = "Art/MusouUI/icon_wp_cyber",
                desc = "以天狗雷羽与炎狱鬼角淬炼的【仙器太刀】，强化上限提升至 +15！",
                soulsCost = 900, stonesCost = 24, needTengu = 2, needOni = 1
            },
            new BlueprintDef {
                id = "bp_immortal_robe", name = "仙铸·九天青霓仙衣", slot = EquipSlot.Armor, rarity = ItemRarity.Immortal,
                skinKey = "sakura", earKey = "sakura", iconRes = "Art/MusouUI/icon_ar_kimono",
                desc = "织入天狗风羽与古樱仙丝的【仙器羽织】，大幅增幅气血与回蓝！",
                soulsCost = 900, stonesCost = 24, needTengu = 1, needOni = 2
            },
            new BlueprintDef {
                id = "bp_divine_blade", name = "圣陨·九曜天照圣刃", slot = EquipSlot.Weapon, rarity = ItemRarity.Divine,
                skinKey = "paladin", iconRes = "Art/MusouUI/icon_wp_mythic",
                desc = "融合苍穹雷核锻成的【圣器神兵】，附带高阶词条与圣光破甲！",
                soulsCost = 1600, stonesCost = 42, needOni = 2, needThunder = 2
            },
            new BlueprintDef {
                id = "bp_divine_talisman", name = "圣陨·九霄太虚神葫芦", slot = EquipSlot.Talisman, rarity = ItemRarity.Divine,
                talismanId = "gourd", iconRes = "Art/UI/charm_eclipse",
                desc = "极致【圣器主动法宝】，[Q] 万刃追踪吸魂伤害与吸血量暴增！",
                soulsCost = 1600, stonesCost = 40, needTengu = 2, needThunder = 2
            },
            new BlueprintDef {
                id = "bp_chaos_armor", name = "混沌·冥渊太虚神铠", slot = EquipSlot.Armor, rarity = ItemRarity.Chaos,
                skinKey = "gothic", earKey = "obsidian", iconRes = "Art/MusouUI/icon_ar_paladin",
                desc = "凝聚妖皇血玉与苍穹雷核的【混沌战甲】，解锁 +20 极限炼器上限！",
                soulsCost = 2600, stonesCost = 64, needThunder = 2, needEmperor = 2
            },
            new BlueprintDef {
                id = "bp_primordial_blade", name = "鸿蒙·创世太虚剑", slot = EquipSlot.Weapon, rarity = ItemRarity.Primordial,
                skinKey = "cyber", iconRes = "Art/MusouUI/icon_wp_cyber",
                desc = "汇聚四界妖王圣材铸就的至高【鸿蒙太刀】，可继续无限三合一破界升阶！",
                soulsCost = 4200, stonesCost = 96, needTengu = 2, needOni = 2, needThunder = 2, needEmperor = 3
            },
        };

        public struct SkinOptionDef
        {
            public string key;
            public string name;
            public string iconRes;
            public string earKey;
        }

        public static readonly SkinOptionDef[] WeaponSkins =
        {
            new SkinOptionDef { key = "",        name = "跟随当前装备", iconRes = "Art/MusouUI/icon_act_bag" },
            new SkinOptionDef { key = "academy", name = "星见制式打刀", iconRes = "Art/MusouUI/icon_wp_sakura" },
            new SkinOptionDef { key = "sakura",  name = "绯樱寒霜太刀", iconRes = "Art/MusouUI/icon_wp_sakura" },
            new SkinOptionDef { key = "gothic",  name = "猩红妖刀·村正",iconRes = "Art/MusouUI/icon_wp_mythic" },
            new SkinOptionDef { key = "cyber",   name = "霓虹苍雷光刃", iconRes = "Art/MusouUI/icon_wp_cyber" },
            new SkinOptionDef { key = "paladin", name = "白金神刀·残月",iconRes = "Art/MusouUI/icon_wp_mythic" },
        };

        public static readonly SkinOptionDef[] ArmorSkins =
        {
            new SkinOptionDef { key = "",        name = "跟随当前装备", iconRes = "Art/MusouUI/icon_act_bag",    earKey = "" },
            new SkinOptionDef { key = "academy", name = "星见学院制服", iconRes = "Art/MusouUI/icon_ar_kimono",  earKey = "none" },
            new SkinOptionDef { key = "sakura",  name = "绯樱祭礼和服", iconRes = "Art/MusouUI/icon_ar_kimono",  earKey = "sakura" },
            new SkinOptionDef { key = "gothic",  name = "暗夜哥特灵装", iconRes = "Art/MusouUI/icon_ar_kimono",  earKey = "obsidian" },
            new SkinOptionDef { key = "cyber",   name = "苍月霓虹战衣", iconRes = "Art/MusouUI/icon_ar_paladin", earKey = "silver" },
            new SkinOptionDef { key = "paladin", name = "白金绯月圣铠", iconRes = "Art/MusouUI/icon_ar_paladin", earKey = "sakura" },
        };

        /// <summary>Builds the 3-Tier Endgame 9-Boss Rush Gauntlet (0=修罗 / 1=炼狱 / 2=鸿蒙绝境)!</summary>
        public static StageDef CreateBossRushStage(int tier = 0)
        {
            tier = Mathf.Clamp(tier, 0, 2);
            string tierName = tier == 2 ? "鸿蒙绝境" : (tier == 1 ? "炼狱" : "修罗");
            int recPwr = tier == 2 ? 185000 : (tier == 1 ? 95000 : 48000);
            var bossList = new[]
            {
                ("elite_ronin",   "第 1 战 · 赤甲鬼武者影牙",   1),
                ("lancer",        "第 2 战 · 绯枪统领红莲",     2),
                ("boss_tengu",    "第 3 战 · 鬼火天狗雷鸣",     3),
                ("boss_well",     "第 4 战 · 冥渊鬼武者骸炎",   4),
                ("flame_oni",     "第 5 战 · 炎狱鬼王酒吞赤童", 5),
                ("yukionna",      "第 6 战 · 雪原冰姬苍月雪女", 6),
                ("thunder_guard", "第 7 战 · 雷部大将苍穹雷神", 7),
                ("boss_ronin",    "第 8 战 · 绯樱剑鬼胧月",     8),
                ("demon_emperor", "最终战 · 绯月妖皇鬼神无惨",  9),
            };
            var zones = new StageZoneSpec[bossList.Length];
            for (int i = 0; i < bossList.Length; i++)
            {
                string shortBoss = bossList[i].Item2.Contains("· ") ? bossList[i].Item2.Substring(bossList[i].Item2.IndexOf("· ") + 2) : bossList[i].Item2;
                zones[i] = new StageZoneSpec
                {
                    triggerX = 0f, lockMinX = 0f, lockMaxX = 24f,
                    bannerTitle = $"★ {tierName} ({i + 1}/9) · {shortBoss} ★",
                    enemies = new[] {
                        new StageEnemySpec { type = bossList[i].Item1, offsetX = 18.2f, isBoss = true, customName = bossList[i].Item2 }
                    }
                };
            }
            return new StageDef
            {
                stageIndex = 8, isBossRush = true, bossRushTier = tier,
                code = $"修罗·{tierName}", title = $"百鬼修罗场 · {tierName}九大妖王", subtitle = $"NINE-BOSS GAUNTLET · TIER {tier + 1}",
                theme = "bossrush", bgResource = "Art/Backgrounds/bg_act9_higanbana",
                lightColor = new Color(0.95f, 0.72f, 0.80f), lightIntensity = 0.80f,
                recLevel = tier == 2 ? 35 : (tier == 1 ? 28 : 22), recPower = recPwr, stageLength = 24f,
                bossDisplayName = $"{tierName}·九大关底妖王连战", bossPortraitRes = "Art/Enemies/demon_emperor",
                signatureTalismanId = "gourd",
                baseSoulReward = tier == 2 ? 2800 : (tier == 1 ? 1650 : 950),
                baseExpReward  = tier == 2 ? 7200 : (tier == 1 ? 4500 : 2800),
                baseStoneReward = tier == 2 ? 120 : (tier == 1 ? 72 : 42),
                platforms = new[] { new PlatformSpec { x0 = 5f, x1 = 10f, y = 2.45f }, new PlatformSpec { x0 = 14f, x1 = 19f, y = 2.45f } },
                zones = zones
            };
        }

        public static BossDialogueLine[] GetPrologueDialogue() => new[]
        {
            new BossDialogueLine { isHero = false, speaker = "白狐仙翁 · 樱花神社长老", text = "血月凌空，百鬼夜行！九重妖域的封印已被彼岸深处的【绯月妖皇】冲破，连昔日守护古都的剑尊与雷部天将都陷入了狂乱！" },
            new BossDialogueLine { isHero = true,  speaker = "星见·雪音",              text = "仙翁放心，城下町与苇原神社由我来守护！无论是炼器锻刀、收服灵宠还是转职悟道——我都会一路杀上彼岸神座，斩碎血月！" },
            new BossDialogueLine { isHero = false, speaker = "炎铁师傅 · 烈火炼器坊",  text = "哈哈，好丫头！城东还有【灵力演武木桩】供你试招测伤，逛逛万宝阁、整备好神兵法宝就去城东营门出征吧！" },
        };

        public static BossDialogueLine[] GetEpilogueDialogue() => new[]
        {
            new BossDialogueLine { isHero = false, speaker = "绯月妖皇 · 鬼神无惨", text = "不可能……集樱舞、苍雷、修罗三流剑意于一身，竟真能斩碎本皇的彼岸血月……这片樱海，终究属于你了。" },
            new BossDialogueLine { isHero = true,  speaker = "星见·雪音",          text = "血月散尽，樱花再开！苇原古都的灯火、神社的钟声，还有一直陪我并肩作战的灵宠们——全都守护住了！" },
            new BossDialogueLine { isHero = false, speaker = "白狐仙翁 · 庆典祝贺", text = "★ 恭贺雪音平定三界百鬼之乱！现已开放终极试炼【九大妖王 · 百鬼修罗场】与无尽【仙/圣/混沌/鸿蒙】神兵破界锻造，传说才刚刚开始！ ★" },
        };
    }
}
