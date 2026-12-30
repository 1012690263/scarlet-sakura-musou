using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Yukine.Game
{
    [Serializable]
    public class StageClearRecord
    {
        public int stageIndex;
        public string bestRank = "B"; // S / A / B
        public bool hellCleared;
    }

    [Serializable]
    public class MusouSaveData
    {
        public int slotIndex = 1;
        public string slotName = "绯樱档案 · 壹";
        public string lastSavedTime = "";
        public int level = 1;
        public int exp = 0;
        public int souls = 80;
        public int spiritJade = 160;      // 绯月灵玉（稀有高级币：首通/成就/悬赏/签到/妖塔产出，专用于抽卡补票与稀世珍品！）
        public int forgeStones = 5;       // 炼器强化石（装备+1~+20强化专线）
        public int reforgeDust = 8;       // 洗炼玄砂（熔炼冗余装备/Boss掉落，专用于锁定重铸副词条与洗神通！）
        public int masteryScrolls = 2;    // 悟道残卷（Boss/悬赏/成就掉落，专用于流派转职与绝学Lv.1~5突破！）
        public int wishTickets = 1;
        public bool economyV2Migrated = false;
        public int highestUnlockedStage = 0; // 0..8

        public int[] skillLevels = { 1, 1, 1, 1 }; // U, I, O, H (Lv.1..5)
        public string activeClassId = "class_sakura";
        public List<string> unlockedClasses = new List<string>();
        public string[] equippedSkillIds = { "sk_u_dragon", "sk_i_blazedash", "sk_o_sakurarain", "sk_h_musou" };
        public int cultAtk = 0;
        public int cultHp = 0;
        public int cultCrit = 0;
        public int cultMpRegen = 0;

        public string equippedWeaponUid;
        public string equippedArmorUid;
        public string equippedAccessoryUid;
        public string equippedTalismanUid;

        // Main Town Activities, Quests, Tower & Bestiary Progress!
        public bool starterGiftClaimed = false;
        public int signInClaimedCount = 0;   // 0..7 within current 7-day cycle
        public string lastSignInDate = "";   // Real local calendar date "yyyy-MM-dd"
        public int signInTotalDays = 0;      // Total real days signed in across cycles
        public int signInCycle = 1;          // Current 7-day festival cycle (1, 2, 3...)
        public string lastDailyResetDate = ""; // Real local date "yyyy-MM-dd" for Daily Bounties & Shop reset!
        public int dailyKills = 0;
        public int dailyStageClears = 0;
        public int dailyForges = 0;
        public int dailyHardClears = 0;
        public int dailyFreeShopRefreshes = 1;
        public int totalKills = 0;
        public int totalStageClears = 0;
        public int totalForges = 0;
        public int totalHardClears = 0;
        public int highestTowerFloor = 0;    // 0..20
        public List<string> claimedBounties = new List<string>();
        public List<string> claimedAchievements = new List<string>();
        public List<string> defeatedTypes = new List<string>();

        // Commercial Wish Gacha Pity & Pull Log (Backwards-compatible!)
        public int gachaTotalPulls = 0;
        public int gachaMythicPity = 0; // 0..50 Hard Pity for Red Mythic (resets to 0 on Mythic!)
        public int gachaEpicPity = 0;   // 0..10 Small Pity for Epic+ (resets to 0 on Epic/Legendary/Mythic!)
        public List<string> gachaHistory = new List<string>();

        // Spirit Pet Companions, Capture Gourds & Boss Story Tracking (Backwards-compatible!)
        public string activePetId = "";
        public List<string> unlockedPets = new List<string>();
        public int[] petLevels = { 1, 1, 1 };
        public int captureGourds = 3;
        public int petEssence = 0;
        public bool petRealmV2Migrated = false;
        public List<int> seenBossIntros = new List<int>();

        public List<EquipItem> inventory = new List<EquipItem>();
        public List<StageClearRecord> clearRecords = new List<StageClearRecord>();
        public bool audioEnabled = true;
        public float bgmVolume = 0.72f;
        public float sfxVolume = 0.85f;

        // Boss Crafting Materials (for Immortal / Divine / Chaos / Primordial Blueprints!)
        public int matTengu = 0;    // 天狗雷羽
        public int matOni = 0;      // 炎狱鬼角
        public int matThunder = 0;  // 苍穹雷核
        public int matEmperor = 0;  // 妖皇血玉

        // Transmog Wardrobe (Cosmetic Skin Locks independent of equipped stats!)
        public List<string> unlockedWeaponSkins = new List<string>();
        public List<string> unlockedArmorSkins = new List<string>();
        public string transmogWeaponSkin = "";
        public string transmogArmorSkin = "";
        public string transmogEarSkin = "";

        // Boss Rush Records & Story Bookends
        public float bestBossRushSec = 0f;
        public string bestBossRushRank = "";
        public int bossRushClears = 0;
        public bool seenPrologue = false;
        public bool seenEpilogue = false;

        // Customizable Combat Keybindings (KeyCode stored as int!)
        public int keyAttack = (int)KeyCode.J;
        public int keySkillU = (int)KeyCode.U;
        public int keySkillI = (int)KeyCode.I;
        public int keySkillO = (int)KeyCode.O;
        public int keyTalisman = (int)KeyCode.Q;
        public int keyUltimate = (int)KeyCode.H;
        public int keyParry = (int)KeyCode.L;
        public int keyDash = (int)KeyCode.LeftShift;
        public int keyFlask = (int)KeyCode.E;
        public int keyCapture = (int)KeyCode.C;
    }

    public struct StatBreakdown
    {
        public int BaseAtk, CultAtk, GearAtk, GemAtk, PetAtk, BestiaryAtk;
        public int BaseHp, CultHp, GearHp, GemHp, PetHp, BestiaryHp, PctHpBonus;
        public float BaseCrit, CultCrit, GearCrit, GemCrit, PetCrit, SetCrit, ClassCrit;
    }

    public struct ComputedHeroStats
    {
        public int Atk;
        public int Def;
        public float DefReductionPct;
        public float MaxHp;
        public float MaxMp;
        public float CritRate;
        public float MpRegen;
        public int CombatPower;
        public string ActiveSetName;
        public string ActiveSetDesc;
        public float SkillDmgMult;
        public float CritDmgMult;
        public float DmgTakenMult;
        public float CdMult;
        public float MusouGainMult;
        public float LifestealPct;
        public float ArmorPenPct;
        public float DodgePct;
        public float StaggerDmgMult;
        public float FinalDmgMult;
        public float SoulLuckMult;
        public bool HasThunderAffix;
        public bool HasLifestealAffix;
        public bool HasNovaAffix;
        public bool HasExecuteAffix;
        public bool HasFrostAffix;
        public bool HasBurnAffix;
        public bool HasBreakerAffix;
        public bool HasPhantomAffix;
        public bool HasBerserkAffix;
        public bool HasEchoAffix;
        // Real rolled potency values from equipped Epic+ Legendary Passives (fluctuate 0.74x..1.36x!)
        public float ThunderChance;
        public float ThunderAtkMult;
        public float LifestealHealPct;
        public float NovaAtkMult;
        public float ExecuteBonus;
        public float FrostChance;
        public float FrostVuln;
        public float BurnAtkPerSec;
        public float BreakerCritBonus;
        public float PhantomMpGain;
        public float BerserkDmgMax;
        public float BerserkLeechMax;
        public float EchoChance;
        public List<string> ActiveAffixIds;
        public List<float> ActiveAffixRolls;
        public List<int> ActiveAffixGrades;
        public StatBreakdown Breakdown;
    }

    public struct SaveSlotSummary
    {
        public int slotIndex;
        public bool exists;
        public string slotName;
        public string lastSavedTime;
        public int level;
        public int combatPower;
        public int highestUnlockedStage;
        public int highestTowerFloor;
        public int petCount;
        public int souls;
        public string armorSkinKey;
        public string activePetId;
        public int activePetLv;
    }

    /// <summary>
    /// Persistent Multi-Slot (3-Slot) JSON Save, Non-Destructive Legacy Migration, Manual Backup/Switch,
    /// Rebalanced RPG Curve, Equipment/Forge +10, 7-Day Sign-In, Bounties, Achievements, Bestiary & Gacha!
    /// </summary>
    public static class MusouSaveSystem
    {
        public const int MaxSaveSlots = 3;
        public static bool SuppressDiskSave = false;
        public static int ActiveSlotIndex { get; private set; } = 1;
        public static SaveSlotSummary[] ShowcaseSlotOverrides = null;

        private static string SaveDir => Path.Combine(Application.persistentDataPath, "MusouQuestSaves");
        private static string LegacySaveFile => Path.Combine(SaveDir, "musou_save_v2.json");
        private static string LastSlotFile => Path.Combine(SaveDir, "musou_last_slot.txt");
        private static string GetSlotFile(int slot) => Path.Combine(SaveDir, $"musou_save_slot_{Mathf.Clamp(slot, 1, MaxSaveSlots)}.json");

        public static string GetDefaultSlotName(int slot) => slot == 1 ? "绯樱档案 · 壹" : (slot == 2 ? "绯樱档案 · 贰" : "绯樱档案 · 叁");

        public static void EnsureLegacyMigrated()
        {
            if (SuppressDiskSave) return;
            try
            {
                string s1 = GetSlotFile(1);
                if (!File.Exists(s1) && File.Exists(LegacySaveFile))
                {
                    Directory.CreateDirectory(SaveDir);
                    // Non-destructive copy: preserves legacy musou_save_v2.json untouched while seeding Slot 1!
                    File.Copy(LegacySaveFile, s1, overwrite: false);
                }
            }
            catch (Exception ex) { Debug.LogWarning($"[MusouSave] Legacy migration warning: {ex.Message}"); }
        }

        public static bool SlotExists(int slot)
        {
            if (ShowcaseSlotOverrides != null && slot >= 1 && slot <= ShowcaseSlotOverrides.Length)
                return ShowcaseSlotOverrides[slot - 1].exists;
            EnsureLegacyMigrated();
            return File.Exists(GetSlotFile(slot));
        }

        public static bool HasExistingSave()
        {
            for (int i = 1; i <= MaxSaveSlots; i++) if (SlotExists(i)) return true;
            return false;
        }

        public static int FindFirstEmptySlot()
        {
            for (int i = 1; i <= MaxSaveSlots; i++) if (!SlotExists(i)) return i;
            return -1;
        }

        private static int ReadLastUsedSlot()
        {
            try
            {
                if (File.Exists(LastSlotFile) && int.TryParse(File.ReadAllText(LastSlotFile).Trim(), out int s))
                    return Mathf.Clamp(s, 1, MaxSaveSlots);
            }
            catch { }
            return 1;
        }

        private static void WriteLastUsedSlot(int slot)
        {
            if (SuppressDiskSave) return;
            try { Directory.CreateDirectory(SaveDir); File.WriteAllText(LastSlotFile, Mathf.Clamp(slot, 1, MaxSaveSlots).ToString()); }
            catch { }
        }

        public static int ExpNeededForLevel(int lv) => Mathf.RoundToInt(115f * Mathf.Pow(1.30f, Mathf.Max(0, lv - 1)));

        public static MusouSaveData LoadOrCreate()
        {
            EnsureLegacyMigrated();
            int preferred = ReadLastUsedSlot();
            if (SlotExists(preferred))
            {
                var d = TryLoadSlotInternal(preferred);
                if (d != null) { ActiveSlotIndex = preferred; return d; }
            }
            for (int i = 1; i <= MaxSaveSlots; i++)
            {
                if (SlotExists(i))
                {
                    var d = TryLoadSlotInternal(i);
                    if (d != null) { ActiveSlotIndex = i; WriteLastUsedSlot(i); return d; }
                }
            }
            return CreateFreshSaveInSlot(1);
        }

        public static MusouSaveData LoadSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 1, MaxSaveSlots);
            EnsureLegacyMigrated();
            var d = TryLoadSlotInternal(slot);
            if (d != null)
            {
                ActiveSlotIndex = slot;
                WriteLastUsedSlot(slot);
                return d;
            }
            return CreateFreshSaveInSlot(slot);
        }

        private static MusouSaveData TryLoadSlotInternal(int slot)
        {
            try
            {
                string path = GetSlotFile(slot);
                if (File.Exists(path))
                {
                    var d = JsonUtility.FromJson<MusouSaveData>(File.ReadAllText(path));
                    if (d != null && d.inventory != null && d.inventory.Count > 0)
                    {
                        d.slotIndex = slot;
                        if (string.IsNullOrEmpty(d.slotName)) d.slotName = GetDefaultSlotName(slot);
                        if (string.IsNullOrEmpty(d.lastSavedTime)) d.lastSavedTime = File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm");
                        EnsureCollections(d);
                        EnsureDailyCalendarSync(d);
                        return d;
                    }
                }
            }
            catch (Exception ex) { Debug.LogWarning($"[MusouSave] Slot {slot} load failed: {ex.Message}"); }
            return null;
        }

        public static SaveSlotSummary GetSlotSummary(int slot)
        {
            slot = Mathf.Clamp(slot, 1, MaxSaveSlots);
            if (ShowcaseSlotOverrides != null && slot <= ShowcaseSlotOverrides.Length)
                return ShowcaseSlotOverrides[slot - 1];
            EnsureLegacyMigrated();
            var d = TryLoadSlotInternal(slot);
            if (d == null)
                return new SaveSlotSummary { slotIndex = slot, exists = false, slotName = GetDefaultSlotName(slot), lastSavedTime = "" };

            var st = ComputeHeroStats(d);
            var ar = GetEquipped(d, EquipSlot.Armor);
            return new SaveSlotSummary
            {
                slotIndex = slot,
                exists = true,
                slotName = string.IsNullOrEmpty(d.slotName) ? GetDefaultSlotName(slot) : d.slotName,
                lastSavedTime = d.lastSavedTime,
                level = d.level,
                combatPower = st.CombatPower,
                highestUnlockedStage = d.highestUnlockedStage,
                highestTowerFloor = d.highestTowerFloor,
                petCount = d.unlockedPets != null ? d.unlockedPets.Count : 0,
                souls = d.souls,
                armorSkinKey = (ar != null && !string.IsNullOrEmpty(ar.skinKey)) ? ar.skinKey : "sakura",
                activePetId = d.activePetId,
                activePetLv = !string.IsNullOrEmpty(d.activePetId) ? GetPetLevel(d, d.activePetId) : 0,
            };
        }

        public static SaveSlotSummary[] GetAllSlotSummaries()
        {
            var res = new SaveSlotSummary[MaxSaveSlots];
            for (int i = 0; i < MaxSaveSlots; i++) res[i] = GetSlotSummary(i + 1);
            return res;
        }

        public static MusouSaveData CreateFreshSave()
        {
            int empty = FindFirstEmptySlot();
            return CreateFreshSaveInSlot(empty > 0 ? empty : ActiveSlotIndex);
        }

        public static MusouSaveData CreateFreshSaveInSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 1, MaxSaveSlots);
            ActiveSlotIndex = slot;
            var d = new MusouSaveData
            {
                slotIndex = slot,
                slotName = GetDefaultSlotName(slot),
                lastSavedTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                lastDailyResetDate = GetTodayDateKey(),
                signInCycle = 1,
                dailyFreeShopRefreshes = 1,
                petRealmV2Migrated = true,
                captureGourds = 3,
                activePetId = ""
            };
            EnsureCollections(d);
            var wp = MusouDatabase.CreateStarterWeapon();
            var ar = MusouDatabase.CreateStarterArmor();
            var tal = MusouDatabase.CreateTalisman("bell", ItemRarity.Common);
            d.inventory.Add(wp);
            d.inventory.Add(ar);
            d.inventory.Add(tal);
            d.equippedWeaponUid = wp.uid;
            d.equippedArmorUid = ar.uid;
            d.equippedTalismanUid = tal.uid;
            Save(d);
            return d;
        }

        public static void Save(MusouSaveData d)
        {
            if (d == null || SuppressDiskSave) return;
            try
            {
                int slot = Mathf.Clamp(ActiveSlotIndex, 1, MaxSaveSlots);
                d.slotIndex = slot;
                if (string.IsNullOrEmpty(d.slotName)) d.slotName = GetDefaultSlotName(slot);
                d.lastSavedTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                Directory.CreateDirectory(SaveDir);
                File.WriteAllText(GetSlotFile(slot), JsonUtility.ToJson(d, true));
                WriteLastUsedSlot(slot);
            }
            catch (Exception ex) { Debug.LogWarning($"[MusouSave] Write failed: {ex.Message}"); }
        }

        public static bool SaveCopyToSlot(MusouSaveData d, int targetSlot, out string msg)
        {
            targetSlot = Mathf.Clamp(targetSlot, 1, MaxSaveSlots);
            if (d == null) { msg = "当前无有效进度"; return false; }
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            if (SuppressDiskSave) { msg = $"已保存至【{GetDefaultSlotName(targetSlot)}】· {now}"; return true; }
            try
            {
                var clone = JsonUtility.FromJson<MusouSaveData>(JsonUtility.ToJson(d));
                clone.slotIndex = targetSlot;
                clone.slotName = GetDefaultSlotName(targetSlot);
                clone.lastSavedTime = now;
                Directory.CreateDirectory(SaveDir);
                File.WriteAllText(GetSlotFile(targetSlot), JsonUtility.ToJson(clone, true));
                if (targetSlot == ActiveSlotIndex)
                {
                    d.lastSavedTime = now;
                    msg = $"★ 已手动保存至当前【{clone.slotName}】· {now}";
                }
                else
                {
                    msg = $"★ 已备份当前进度至【{clone.slotName}】· {now}（原档位安全保留！）";
                }
                return true;
            }
            catch (Exception ex) { msg = $"保存失败：{ex.Message}"; return false; }
        }

        public static bool DeleteSlot(int slot, out string msg)
        {
            slot = Mathf.Clamp(slot, 1, MaxSaveSlots);
            if (SuppressDiskSave) { msg = $"已清空【{GetDefaultSlotName(slot)}】"; return true; }
            try
            {
                string path = GetSlotFile(slot);
                if (File.Exists(path)) File.Delete(path);
                msg = $"已永久清空【{GetDefaultSlotName(slot)}】！";
                return true;
            }
            catch (Exception ex) { msg = $"删除失败：{ex.Message}"; return false; }
        }

        private static void EnsureCollections(MusouSaveData d)
        {
            if (d.skillLevels == null || d.skillLevels.Length < 4) d.skillLevels = new[] { 1, 1, 1, 1 };
            if (d.unlockedClasses == null) d.unlockedClasses = new List<string>();
            if (!d.unlockedClasses.Contains("class_sakura")) d.unlockedClasses.Add("class_sakura");
            if (string.IsNullOrEmpty(d.activeClassId) || !d.unlockedClasses.Contains(d.activeClassId)) d.activeClassId = "class_sakura";
            if (d.equippedSkillIds == null || d.equippedSkillIds.Length < 4)
                d.equippedSkillIds = new[] { "sk_u_dragon", "sk_i_blazedash", "sk_o_sakurarain", "sk_h_musou" };
            for (int i = 0; i < 4; i++)
                if (string.IsNullOrEmpty(d.equippedSkillIds[i])) d.equippedSkillIds[i] = MusouDatabase.ActiveSkills[i].id;
            if (d.claimedBounties == null) d.claimedBounties = new List<string>();
            if (d.claimedAchievements == null) d.claimedAchievements = new List<string>();
            if (d.defeatedTypes == null) d.defeatedTypes = new List<string>();
            if (d.clearRecords == null) d.clearRecords = new List<StageClearRecord>();
            if (d.gachaHistory == null) d.gachaHistory = new List<string>();
            if (d.unlockedPets == null) d.unlockedPets = new List<string>();
            if (d.petLevels == null || d.petLevels.Length < 3) d.petLevels = new[] { 1, 1, 1 };
            for (int i = 0; i < 3; i++) if (d.petLevels[i] < 1) d.petLevels[i] = 1;
            // One-time migration for legacy saves: remove old auto-granted Lv.1 pets so player can experience Capture Realms,
            // while 100% preserving any pet the player actively trained (Lv.2+) and gifting 4 starter Golden Capture Gourds!
            if (!d.petRealmV2Migrated)
            {
                d.petRealmV2Migrated = true;
                d.captureGourds = Mathf.Max(d.captureGourds, 4);
                var kept = new List<string>();
                foreach (var p in MusouDatabase.PetList)
                    if (d.unlockedPets.Contains(p.id) && d.petLevels[p.index] >= 2) kept.Add(p.id);
                d.unlockedPets = kept;
            }
            // One-time gentle 4-Currency Economy migration for existing local saves (preserves all gear & classes!)
            if (!d.economyV2Migrated)
            {
                d.economyV2Migrated = true;
                int cleared = d.clearRecords != null ? d.clearRecords.Count : 0;
                d.spiritJade = Mathf.Max(d.spiritJade, 180 + cleared * 90 + d.highestTowerFloor * 35);
                d.reforgeDust = Mathf.Max(d.reforgeDust, 10 + cleared * 6 + d.highestTowerFloor * 2);
                d.masteryScrolls = Mathf.Max(d.masteryScrolls, 3 + cleared * 2 + d.highestTowerFloor / 2);
            }
            if (!string.IsNullOrEmpty(d.activePetId) && !d.unlockedPets.Contains(d.activePetId))
                d.activePetId = d.unlockedPets.Count > 0 ? d.unlockedPets[0] : "";
            if (d.captureGourds < 0) d.captureGourds = 0;
            if (d.seenBossIntros == null) d.seenBossIntros = new List<int>();
            if (d.unlockedWeaponSkins == null) d.unlockedWeaponSkins = new List<string>();
            if (d.unlockedArmorSkins == null) d.unlockedArmorSkins = new List<string>();
            if (!d.unlockedWeaponSkins.Contains("sakura")) d.unlockedWeaponSkins.Add("sakura");
            if (!d.unlockedArmorSkins.Contains("sakura")) d.unlockedArmorSkins.Add("sakura");
            if (d.keyAttack == 0) ResetKeysToDefault(d, save: false);
            if (d.bgmVolume <= 0.001f && d.sfxVolume <= 0.001f && d.audioEnabled) { d.bgmVolume = 0.72f; d.sfxVolume = 0.85f; }
            if (d.inventory != null)
            {
                foreach (var it in d.inventory)
                {
                    if (it == null) continue;
                    it.MigrateLegacyGem();
                    if (it.def <= 0 && (it.slot == EquipSlot.Armor || it.slot == EquipSlot.Talisman || it.slot == EquipSlot.Accessory))
                        it.def = Mathf.Max(8, Mathf.RoundToInt(it.maxHp * 0.26f));
                    if (it.rarity >= ItemRarity.Epic && string.IsNullOrEmpty(it.affixId))
                    {
                        MusouDatabase.RollAffixWithPotency(it.rarity, out string afId, out float afRoll, out int afGrade);
                        it.affixId = afId; it.affixRoll = afRoll; it.affixGrade = afGrade;
                    }
                    if (it.subStats == null) it.subStats = new List<EquipSubStat>();
                    int wantSub = MusouDatabase.GetSubStatCountForRarity(it.rarity);
                    if (it.subStats.Count < wantSub)
                        MusouDatabase.RollSubStatsForItem(it, preserveLocked: true);
                    RegisterItemSkinUnlocked(d, it);
                }
            }
        }

        public static void RegisterItemSkinUnlocked(MusouSaveData d, EquipItem it)
        {
            if (d == null || it == null || string.IsNullOrEmpty(it.skinKey)) return;
            if (it.slot == EquipSlot.Weapon && !d.unlockedWeaponSkins.Contains(it.skinKey)) d.unlockedWeaponSkins.Add(it.skinKey);
            if (it.slot == EquipSlot.Armor && !d.unlockedArmorSkins.Contains(it.skinKey)) d.unlockedArmorSkins.Add(it.skinKey);
        }

        public static KeyCode GetKey(MusouSaveData d, string actionId)
        {
            if (d == null) return DefaultKeyFor(actionId);
            int code;
            switch (actionId)
            {
                case "attack":   code = d.keyAttack; break;
                case "skill_u":  code = d.keySkillU; break;
                case "skill_i":  code = d.keySkillI; break;
                case "skill_o":  code = d.keySkillO; break;
                case "talisman": code = d.keyTalisman; break;
                case "ultimate": code = d.keyUltimate; break;
                case "parry":    code = d.keyParry; break;
                case "dash":     code = d.keyDash; break;
                case "flask":    code = d.keyFlask; break;
                case "capture":  code = d.keyCapture; break;
                default:         return DefaultKeyFor(actionId);
            }
            return code != 0 ? (KeyCode)code : DefaultKeyFor(actionId);
        }

        public static KeyCode DefaultKeyFor(string actionId)
        {
            switch (actionId)
            {
                case "attack":   return KeyCode.J;
                case "skill_u":  return KeyCode.U;
                case "skill_i":  return KeyCode.I;
                case "skill_o":  return KeyCode.O;
                case "talisman": return KeyCode.Q;
                case "ultimate": return KeyCode.H;
                case "parry":    return KeyCode.L;
                case "dash":     return KeyCode.LeftShift;
                case "flask":    return KeyCode.E;
                case "capture":  return KeyCode.C;
                default:         return KeyCode.None;
            }
        }

        public static void SetKey(MusouSaveData d, string actionId, KeyCode code)
        {
            if (d == null) return;
            switch (actionId)
            {
                case "attack":   d.keyAttack = (int)code; break;
                case "skill_u":  d.keySkillU = (int)code; break;
                case "skill_i":  d.keySkillI = (int)code; break;
                case "skill_o":  d.keySkillO = (int)code; break;
                case "talisman": d.keyTalisman = (int)code; break;
                case "ultimate": d.keyUltimate = (int)code; break;
                case "parry":    d.keyParry = (int)code; break;
                case "dash":     d.keyDash = (int)code; break;
                case "flask":    d.keyFlask = (int)code; break;
                case "capture":  d.keyCapture = (int)code; break;
            }
            Save(d);
        }

        public static void ResetKeysToDefault(MusouSaveData d, bool save = true)
        {
            if (d == null) return;
            d.keyAttack = (int)KeyCode.J;
            d.keySkillU = (int)KeyCode.U;
            d.keySkillI = (int)KeyCode.I;
            d.keySkillO = (int)KeyCode.O;
            d.keyTalisman = (int)KeyCode.Q;
            d.keyUltimate = (int)KeyCode.H;
            d.keyParry = (int)KeyCode.L;
            d.keyDash = (int)KeyCode.LeftShift;
            d.keyFlask = (int)KeyCode.E;
            d.keyCapture = (int)KeyCode.C;
            if (save) Save(d);
        }

        public static string KeyShortLabel(KeyCode k)
        {
            if (k == KeyCode.LeftShift || k == KeyCode.RightShift) return "Shift";
            if (k == KeyCode.LeftControl || k == KeyCode.RightControl) return "Ctrl";
            if (k == KeyCode.LeftAlt || k == KeyCode.RightAlt) return "Alt";
            if (k == KeyCode.Space) return "Spc";
            string s = k.ToString();
            if (s.StartsWith("Alpha") && s.Length == 6) return s.Substring(5);
            return s.Length > 4 ? s.Substring(0, 4) : s;
        }

        public static EquipItem FindItem(MusouSaveData d, string uid)
        {
            if (d == null || string.IsNullOrEmpty(uid)) return null;
            foreach (var it in d.inventory) if (it.uid == uid) return it;
            return null;
        }

        public static EquipItem GetEquipped(MusouSaveData d, EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Weapon:    return FindItem(d, d.equippedWeaponUid);
                case EquipSlot.Armor:     return FindItem(d, d.equippedArmorUid);
                case EquipSlot.Accessory: return FindItem(d, d.equippedAccessoryUid);
                case EquipSlot.Talisman:  return FindItem(d, d.equippedTalismanUid);
                default: return null;
            }
        }

        public static bool IsEquipped(MusouSaveData d, EquipItem item)
        {
            if (d == null || item == null) return false;
            return item.uid == d.equippedWeaponUid || item.uid == d.equippedArmorUid
                || item.uid == d.equippedAccessoryUid || item.uid == d.equippedTalismanUid;
        }

        public static void Equip(MusouSaveData d, EquipItem item)
        {
            if (d == null || item == null) return;
            switch (item.slot)
            {
                case EquipSlot.Weapon:    d.equippedWeaponUid = item.uid; break;
                case EquipSlot.Armor:     d.equippedArmorUid = item.uid; break;
                case EquipSlot.Accessory: d.equippedAccessoryUid = item.uid; break;
                case EquipSlot.Talisman:  d.equippedTalismanUid = item.uid; break;
            }
            Save(d);
        }

        public static ComputedHeroStats ComputeHeroStats(MusouSaveData d)
        {
            int lv = d != null ? Mathf.Clamp(d.level, 1, 45) : 1;
            int bestAtk = 0, bestHp = 0;
            if (d != null && d.defeatedTypes != null)
            {
                foreach (var b in MusouDatabase.BestiaryList)
                    if (d.defeatedTypes.Contains(b.typeId)) { bestAtk += b.bonusAtk; bestHp += b.bonusHp; }
            }

            // Track itemized breakdown so [属性明细] displays every source accurately!
            var bd = new StatBreakdown
            {
                BaseAtk = 12 + (lv - 1) * 4,
                CultAtk = d != null ? d.cultAtk * 6 : 0,
                BestiaryAtk = bestAtk,
                BaseHp = 130 + (lv - 1) * 20,
                CultHp = d != null ? d.cultHp * 38 : 0,
                BestiaryHp = bestHp,
                BaseCrit = 0.05f + (lv - 1) * 0.004f,
                CultCrit = d != null ? d.cultCrit * 0.020f : 0f,
            };

            // Rebalanced deep ARPG stat computation (14 real combat stats + graded sub-stats + rolled 12 legendary passives + 4-socket gems!)
            int atk = bd.BaseAtk + bd.CultAtk + bd.BestiaryAtk;
            int def = 18 + (lv - 1) * 4;
            float hp = bd.BaseHp + bd.CultHp + bd.BestiaryHp;
            float mp = 70f + (lv - 1) * 6f;
            float crit = bd.BaseCrit + bd.CultCrit;
            float mpReg = 2.4f + (d != null ? d.cultMpRegen * 0.75f : 0f);

            float atkPctBonus = 0f, hpPctBonus = 0f;
            float skillDmgMult = 1f, critDmgMult = 1.65f, dmgTakenMult = 1f, cdMult = 1f, musouMult = 1f, lifestealPct = 0f;
            float armorPenPct = 0f, dodgePct = 0.03f, staggerDmgMult = 1f, finalDmgMult = 1f, soulLuckMult = 1f;
            bool hasThunder = false, hasLifesteal = false, hasNova = false, hasExecute = false, hasFrost = false, hasBurn = false;
            bool hasBreaker = false, hasPhantom = false, hasBerserk = false, hasEcho = false;
            float thunderCh = 0f, thunderAtk = 0f, lifeHeal = 0f, novaAtk = 0f, execBonus = 0f;
            float frostCh = 0f, frostVuln = 0f, burnAtk = 0f, breakCrit = 0f, phantomMp = 0f;
            float berserkDmg = 0f, berserkLeech = 0f, echoCh = 0f;
            var activeAffixes = new List<string>();
            var activeAffixRolls = new List<float>();
            var activeAffixGrades = new List<int>();
            string activeSetName = "", activeSetDesc = "";

            if (d != null)
            {
                EnsureCollections(d);
                foreach (EquipSlot sl in Enum.GetValues(typeof(EquipSlot)))
                {
                    var eq = GetEquipped(d, sl);
                    if (eq == null) continue;
                    eq.MigrateLegacyGem();
                    int eqBaseAtk = eq.EffectiveAtk - eq.GemBonusAtk;
                    int eqBaseHp = eq.EffectiveHp - eq.GemBonusHp;
                    float eqBaseCrit = eq.EffectiveCrit - eq.GemBonusCrit;
                    bd.GearAtk += eqBaseAtk; bd.GemAtk += eq.GemBonusAtk;
                    bd.GearHp += eqBaseHp; bd.GemHp += eq.GemBonusHp;
                    bd.GearCrit += eqBaseCrit; bd.GemCrit += eq.GemBonusCrit;

                    atk += eq.EffectiveAtk;
                    def += eq.EffectiveDef;
                    hp += eq.EffectiveHp;
                    mp += eq.EffectiveMp;
                    crit += eq.EffectiveCrit;
                    mpReg += eq.EffectiveMpRegen;
                    critDmgMult += eq.GemBonusCritDmg;
                    skillDmgMult += eq.GemBonusSkillDmg;

                    // Aggregate all multi-line graded sub-stats (C..S)!
                    if (eq.subStats != null)
                    {
                        foreach (var ss in eq.subStats)
                        {
                            if (ss == null) continue;
                            switch (ss.statId)
                            {
                                case "atk_pct":     atkPctBonus += ss.value; break;
                                case "hp_pct":      hpPctBonus += ss.value; break;
                                case "def_flat":    def += Mathf.RoundToInt(ss.value); break;
                                case "crit_rate":   crit += ss.value; bd.GearCrit += ss.value; break;
                                case "crit_dmg":    critDmgMult += ss.value; break;
                                case "armor_pen":   armorPenPct += ss.value; break;
                                case "skill_dmg":   skillDmgMult += ss.value; break;
                                case "cdr":         cdMult *= (1f - ss.value); break;
                                case "lifesteal":   lifestealPct += ss.value; break;
                                case "dodge":       dodgePct += ss.value; break;
                                case "stagger_dmg": staggerDmgMult += ss.value; break;
                                case "final_dmg":   finalDmgMult += ss.value; break;
                                case "soul_luck":   soulLuckMult += ss.value; break;
                            }
                        }
                    }

                    if (!string.IsNullOrEmpty(eq.affixId))
                    {
                        float r = eq.SafeAffixRoll;
                        int existingIdx = activeAffixes.IndexOf(eq.affixId);
                        if (existingIdx < 0)
                        {
                            activeAffixes.Add(eq.affixId);
                            activeAffixRolls.Add(r);
                            activeAffixGrades.Add(eq.affixGrade);
                        }
                        else if (r > activeAffixRolls[existingIdx])
                        {
                            activeAffixRolls[existingIdx] = r;
                            activeAffixGrades[existingIdx] = eq.affixGrade;
                        }
                        switch (eq.affixId)
                        {
                            case "thunder":
                                hasThunder = true;
                                thunderCh = Mathf.Max(thunderCh, 0.24f * r);
                                thunderAtk = Mathf.Max(thunderAtk, 0.55f * r);
                                break;
                            case "lifesteal":
                                hasLifesteal = true;
                                lifeHeal = Mathf.Max(lifeHeal, 0.055f * r);
                                break;
                            case "haste":
                                cdMult *= (1f - Mathf.Clamp(0.17f * r, 0.10f, 0.28f));
                                break;
                            case "musou":
                                musouMult = Mathf.Max(musouMult, 1f + 0.35f * r);
                                break;
                            case "nova":
                                hasNova = true;
                                novaAtk = Mathf.Max(novaAtk, 0.85f * r);
                                break;
                            case "execute":
                                hasExecute = true;
                                execBonus = Mathf.Max(execBonus, 0.45f * r);
                                break;
                            case "frostbite":
                                hasFrost = true;
                                frostCh = Mathf.Max(frostCh, 0.28f * r);
                                frostVuln = Mathf.Max(frostVuln, 0.20f * r);
                                break;
                            case "burn":
                                hasBurn = true;
                                burnAtk = Mathf.Max(burnAtk, 0.65f * r);
                                break;
                            case "shield_breaker":
                                hasBreaker = true;
                                staggerDmgMult += 0.65f * r;
                                breakCrit = Mathf.Max(breakCrit, 0.28f * r);
                                break;
                            case "phantom_dodge":
                                hasPhantom = true;
                                dodgePct += 0.09f * r;
                                phantomMp = Mathf.Max(phantomMp, 15f * r);
                                break;
                            case "berserk":
                                hasBerserk = true;
                                berserkDmg = Mathf.Max(berserkDmg, 0.75f * r);
                                berserkLeech = Mathf.Max(berserkLeech, 0.24f * r);
                                break;
                            case "primordial_echo":
                                hasEcho = true;
                                echoCh = Mathf.Max(echoCh, 0.27f * r);
                                break;
                        }
                    }
                }

                // Apply Sub-Stat Percentage Multipliers cleanly to ATK & HP!
                if (atkPctBonus > 0.001f)
                {
                    int addAtk = Mathf.RoundToInt(atk * atkPctBonus);
                    atk += addAtk;
                    bd.GearAtk += addAtk;
                }

                // 2-Piece Set Bonus (Weapon + Armor sharing skinKey!)
                var eqWp = GetEquipped(d, EquipSlot.Weapon);
                var eqAr = GetEquipped(d, EquipSlot.Armor);
                float prePctHp = hp;
                if (hpPctBonus > 0.001f) hp *= (1f + hpPctBonus);
                if (eqWp != null && eqAr != null && !string.IsNullOrEmpty(eqWp.skinKey) && eqWp.skinKey == eqAr.skinKey)
                {
                    var sb = MusouDatabase.GetSetBonus(eqWp.skinKey);
                    if (sb.HasValue)
                    {
                        activeSetName = sb.Value.name; activeSetDesc = sb.Value.desc;
                        switch (eqWp.skinKey)
                        {
                            case "sakura":  skillDmgMult += 0.25f; mpReg += 2.5f; break;
                            case "cyber":   crit += 0.12f; bd.SetCrit += 0.12f; critDmgMult += 0.30f; break;
                            case "gothic":  critDmgMult += 0.40f; lifestealPct += 0.04f; break;
                            case "paladin": hp *= 1.25f; dmgTakenMult *= 0.82f; break;
                        }
                    }
                }

                // Active Job Class Advancement Passive Bonuses!
                if (d.activeClassId == "class_sakura")
                {
                    skillDmgMult += 0.15f;
                    mp += 15f;
                }
                else if (d.activeClassId == "class_thunder")
                {
                    crit += 0.12f; bd.ClassCrit += 0.12f;
                    cdMult *= 0.85f;
                }
                else if (d.activeClassId == "class_shura")
                {
                    hp *= 1.20f;
                    critDmgMult += 0.35f;
                    lifestealPct += 0.08f;
                }
                bd.PctHpBonus = Mathf.RoundToInt(hp - prePctHp);

                // Active Spirit Pet Passive Stat Bonuses (only when player actually captured & equipped a pet!)
                if (!string.IsNullOrEmpty(d.activePetId) && d.unlockedPets.Contains(d.activePetId))
                {
                    var pet = MusouDatabase.GetPet(d.activePetId);
                    int pLv = GetPetLevel(d, pet.id);
                    float evoMult = pLv >= 5 ? 1.25f : 1.0f;
                    int pAtk = Mathf.RoundToInt(pet.atkPerLv * pLv * evoMult);
                    int pHp = Mathf.RoundToInt(pet.hpPerLv * pLv * evoMult);
                    float pCrit = pet.critPerLv * pLv * evoMult;
                    bd.PetAtk = pAtk; bd.PetHp = pHp; bd.PetCrit = pCrit;
                    atk += pAtk;
                    hp += pHp;
                    crit += pCrit;
                    mpReg += pet.mpRegenPerLv * pLv * evoMult;
                }
            }

            crit = Mathf.Clamp(crit, 0.05f, 0.95f);
            cdMult = Mathf.Clamp(cdMult, 0.38f, 1.0f);
            armorPenPct = Mathf.Clamp(armorPenPct, 0f, 0.85f);
            dodgePct = Mathf.Clamp(dodgePct, 0.03f, 0.42f);
            float defRed = Mathf.Clamp(def / (def + 1050f), 0f, 0.60f);

            int skillBonus = 0;
            if (d != null && d.skillLevels != null)
                foreach (int slv in d.skillLevels) skillBonus += (slv - 1) * 165;
            int setBonusPwr = string.IsNullOrEmpty(activeSetName) ? 0 : 420;
            int affixPwr = 0;
            for (int ai = 0; ai < activeAffixes.Count; ai++) affixPwr += Mathf.RoundToInt(240f * activeAffixRolls[ai]);
            int advStatPwr = def * 4 + Mathf.RoundToInt((critDmgMult - 1.65f) * 900f)
                           + Mathf.RoundToInt(armorPenPct * 1600f) + Mathf.RoundToInt((finalDmgMult - 1f) * 2400f)
                           + Mathf.RoundToInt(dodgePct * 1200f) + Mathf.RoundToInt((1f - cdMult) * 1400f);

            int power = atk * 10 + Mathf.RoundToInt(hp * 1.5f) + Mathf.RoundToInt(mp * 2.2f)
                      + Mathf.RoundToInt(crit * 1500f) + Mathf.RoundToInt(mpReg * 32f) + skillBonus + setBonusPwr + affixPwr + advStatPwr;

            return new ComputedHeroStats
            {
                Atk = atk, Def = def, DefReductionPct = defRed, MaxHp = hp, MaxMp = mp, CritRate = crit, MpRegen = mpReg, CombatPower = power,
                ActiveSetName = activeSetName, ActiveSetDesc = activeSetDesc,
                SkillDmgMult = skillDmgMult, CritDmgMult = critDmgMult, DmgTakenMult = dmgTakenMult,
                CdMult = cdMult, MusouGainMult = musouMult, LifestealPct = lifestealPct,
                ArmorPenPct = armorPenPct, DodgePct = dodgePct, StaggerDmgMult = staggerDmgMult,
                FinalDmgMult = finalDmgMult, SoulLuckMult = soulLuckMult,
                HasThunderAffix = hasThunder, HasLifestealAffix = hasLifesteal, HasNovaAffix = hasNova,
                HasExecuteAffix = hasExecute, HasFrostAffix = hasFrost, HasBurnAffix = hasBurn,
                HasBreakerAffix = hasBreaker, HasPhantomAffix = hasPhantom, HasBerserkAffix = hasBerserk, HasEchoAffix = hasEcho,
                ThunderChance = thunderCh, ThunderAtkMult = thunderAtk, LifestealHealPct = lifeHeal,
                NovaAtkMult = novaAtk, ExecuteBonus = execBonus, FrostChance = frostCh, FrostVuln = frostVuln,
                BurnAtkPerSec = burnAtk, BreakerCritBonus = breakCrit, PhantomMpGain = phantomMp,
                BerserkDmgMax = berserkDmg, BerserkLeechMax = berserkLeech, EchoChance = echoCh,
                ActiveAffixIds = activeAffixes, ActiveAffixRolls = activeAffixRolls, ActiveAffixGrades = activeAffixGrades,
                Breakdown = bd
            };
        }

        // =========================================================================
        // JOB CLASS ADVANCEMENT ("流派转职") & INTERCHANGEABLE SKILL LOADOUT!
        // =========================================================================
        public static bool IsClassUnlocked(MusouSaveData d, string classId)
        {
            if (d == null) return classId == "class_sakura";
            EnsureCollections(d);
            return d.unlockedClasses.Contains(classId);
        }

        public static SkillDef GetEquippedSkill(MusouSaveData d, int slotIdx)
        {
            slotIdx = Mathf.Clamp(slotIdx, 0, 3);
            if (d == null) return MusouDatabase.ActiveSkills[slotIdx];
            EnsureCollections(d);
            return MusouDatabase.GetSkillById(d.equippedSkillIds[slotIdx], slotIdx);
        }

        public static bool MeetsClassMilestoneGate(MusouSaveData d, JobClassDef cls)
        {
            if (cls.reqClearStageIdx < 0) return true;
            if (d == null) return false;
            if (GetClearRecord(d, cls.reqClearStageIdx) != null || d.highestUnlockedStage > cls.reqClearStageIdx) return true;
            // Alternate skill path for Shura: clearing any Hell stage or Tower Floor 8!
            if (cls.id == "class_shura" && (d.totalHardClears >= 1 || d.highestTowerFloor >= 8)) return true;
            return false;
        }

        public static bool TryUnlockOrSwitchClass(MusouSaveData d, string classId, bool applyPresetSkills, out string msg)
        {
            EnsureCollections(d);
            var cls = MusouDatabase.GetJobClass(classId);
            bool newlyUnlocked = false;
            if (!d.unlockedClasses.Contains(cls.id))
            {
                if (!MeetsClassMilestoneGate(d, cls))
                {
                    msg = $"转职前置未达成！解锁【{cls.name}】{cls.unlockGateDesc}";
                    return false;
                }
                if (d.masteryScrolls < cls.unlockScrolls)
                {
                    msg = $"悟道残卷不足！转职【{cls.name}】需 {cls.unlockScrolls} 卷（当前 {d.masteryScrolls}，击败 Boss / 悬赏获取）";
                    return false;
                }
                if (d.souls < cls.unlockSouls)
                {
                    msg = $"樱魂不足！解锁转职流派【{cls.name}】需 {cls.unlockSouls} 樱魂（当前 {d.souls}）";
                    return false;
                }
                d.masteryScrolls -= cls.unlockScrolls;
                d.souls -= cls.unlockSouls;
                d.unlockedClasses.Add(cls.id);
                newlyUnlocked = true;
            }
            d.activeClassId = cls.id;
            if (applyPresetSkills && cls.defaultSkillIds != null && cls.defaultSkillIds.Length >= 4)
                for (int i = 0; i < 4; i++) d.equippedSkillIds[i] = cls.defaultSkillIds[i];
            Save(d);
            msg = newlyUnlocked
                ? $"★ 转职成功！解锁新流派【{cls.name} · {cls.title}】并已装配全套专属绝学！ ★"
                : $"★ 已切换至【{cls.name}】流派！{cls.passiveTitle} 已激活！";
            return true;
        }

        public static bool TryEquipSkillToSlot(MusouSaveData d, int slotIdx, string skillId, out string msg)
        {
            EnsureCollections(d);
            slotIdx = Mathf.Clamp(slotIdx, 0, 3);
            var sk = MusouDatabase.GetSkillById(skillId, slotIdx);
            if (sk.index != slotIdx) { msg = "该技能无法装配至此槽位"; return false; }
            if (!IsClassUnlocked(d, sk.classId))
            {
                var reqCls = MusouDatabase.GetJobClass(sk.classId);
                msg = $"请先达成条件并转职【{reqCls.name}】（{reqCls.unlockScrolls} 悟道残卷 + {reqCls.unlockSouls} 樱魂）后即可自由装配【{sk.name}】！";
                return false;
            }
            d.equippedSkillIds[slotIdx] = sk.id;
            Save(d);
            msg = $"已将 [{sk.keyLabel}] 键绝学替换为【{sk.name}】！";
            return true;
        }

        public static int GetPetLevel(MusouSaveData d, string petId)
        {
            if (d == null) return 1;
            EnsureCollections(d);
            int idx = MusouDatabase.GetPet(petId).index;
            return Mathf.Clamp(d.petLevels[idx], 1, 10);
        }

        public static bool IsPetUnlocked(MusouSaveData d, string petId)
        {
            if (d == null) return false;
            EnsureCollections(d);
            return d.unlockedPets.Contains(petId);
        }

        public static int GetPetUpgradeCost(int curLv, bool hasEssence = false)
        {
            int raw = 240 + curLv * 220;
            return (curLv < 4 && hasEssence) ? Mathf.RoundToInt(raw * 0.60f) : raw;
        }

        public static bool PetUpgradeRequiresEssence(int curLv) => curLv >= 4;

        public static bool TryEquipPet(MusouSaveData d, string petId, out string msg)
        {
            EnsureCollections(d);
            var pet = MusouDatabase.GetPet(petId);
            if (!d.unlockedPets.Contains(pet.id))
            {
                msg = $"尚未收服【{pet.name}】！请先前往【{pet.realmTitle}】秘境削弱并用御灵葫芦收服！";
                return false;
            }
            d.activePetId = pet.id;
            Save(d);
            int lv = GetPetLevel(d, pet.id);
            msg = $"灵宠【{MusouDatabase.GetPetDisplayName(pet, lv)}】已伴随雪音出战！";
            return true;
        }

        public static bool TryCaptureWildPet(MusouSaveData d, string petId, out bool isFirstCapture, out int bonusEssence, out int bonusSouls, out string msg)
        {
            EnsureCollections(d);
            isFirstCapture = false; bonusEssence = 0; bonusSouls = 0;
            var pet = MusouDatabase.GetPet(petId);
            if (d.captureGourds <= 0)
            {
                msg = "御灵金葫芦已用完！请回主城【神秘商店 · 狐铃娘】补充御灵葫芦！";
                return false;
            }
            d.captureGourds--;
            if (!d.unlockedPets.Contains(pet.id))
            {
                isFirstCapture = true;
                d.unlockedPets.Add(pet.id);
                if (string.IsNullOrEmpty(d.activePetId)) d.activePetId = pet.id;
                bonusEssence = 1;
                bonusSouls = 120;
                d.petEssence += bonusEssence;
                d.souls += bonusSouls;
                Save(d);
                msg = $"★ 收服成功！野生灵兽【{pet.name}】已归入灵宠仙苑！（附赠灵宠进化丹 +1）";
                return true;
            }
            // Already owned -> refine duplicate wild spirit into Pet Evolution Essence + Souls!
            bonusEssence = 2;
            bonusSouls = 220 + pet.index * 80;
            d.petEssence += bonusEssence;
            d.souls += bonusSouls;
            Save(d);
            msg = $"★ 灵气共鸣收服！转化为【灵宠进化丹 +{bonusEssence}】与【樱魂 +{bonusSouls}】！";
            return true;
        }

        public static bool TryUpgradePet(MusouSaveData d, string petId, out bool didEvolve, out string msg)
        {
            EnsureCollections(d);
            didEvolve = false;
            var pet = MusouDatabase.GetPet(petId);
            if (!d.unlockedPets.Contains(pet.id)) { msg = $"请先前往【{pet.realmTitle}】收服该灵宠！"; return false; }
            int lv = GetPetLevel(d, pet.id);
            if (lv >= 10) { msg = $"【{pet.evolvedName}】已达满级 Lv.10 仙灵巅峰！"; return false; }
            bool needEssence = PetUpgradeRequiresEssence(lv);
            bool useEssence = needEssence || d.petEssence > 0;
            if (needEssence && d.petEssence <= 0)
            {
                msg = $"二阶蜕变/高阶突破必须消耗【灵宠进化丹 ×1】！请去灵兽秘境重复收服灵兽炼丹！";
                return false;
            }
            int cost = GetPetUpgradeCost(lv, useEssence);
            if (d.souls < cost) { msg = $"樱魂不足！喂养升级需要 {cost} 樱魂" + (needEssence ? " + 1 进化丹" : ""); return false; }
            d.souls -= cost;
            if (useEssence && d.petEssence > 0) d.petEssence--;
            d.petLevels[pet.index] = lv + 1;
            didEvolve = (lv + 1 == 5);
            Save(d);
            string dispName = MusouDatabase.GetPetDisplayName(pet, lv + 1);
            msg = didEvolve
                ? $"★ 仙灵蜕变进化！【{pet.name}】进化为二阶真身【{pet.evolvedName}】！全属性 ×1.25！"
                : $"【{dispName}】升至 Lv.{lv + 1}！" + (useEssence ? "（消耗 1 颗进化丹半价突破）" : "");
            return true;
        }

        private static readonly int[] GemLevelCosts = { 140, 260, 420, 640, 920 };
        public static int GetGemUpgradeCost(int curLv) => GemLevelCosts[Mathf.Clamp(curLv, 0, GemLevelCosts.Length - 1)];

        /// <summary>
        /// 4-Socket Independent Jade Gem Upgrade: upgrading Ruby / Emerald / Amethyst / Sapphire NEVER overwrites
        /// or resets any of the other 3 gem sockets on the item!
        /// </summary>
        public static bool TrySocketOrUpgradeGem(MusouSaveData d, EquipItem item, string gemType, out string msg)
        {
            if (item == null) { msg = "请先选择一件装备"; return false; }
            var gDef = MusouDatabase.GetGem(gemType);
            if (!gDef.HasValue) { msg = "无效妖玉类型"; return false; }
            int curLv = item.GetGemLevel(gemType);
            if (curLv >= 5) { msg = $"【{gDef.Value.name}】已强化至满级 Lv.5！"; return false; }
            int cost = GetGemUpgradeCost(curLv);
            if (d.souls < cost) { msg = $"樱魂不足（需要 {cost} 樱魂）"; return false; }
            d.souls -= cost;
            item.SetGemLevel(gemType, curLv + 1);
            Save(d);
            msg = curLv > 0
                ? $"【{item.name}】的【{gDef.Value.name}】独立升至 Lv.{curLv + 1}！（其他妖玉完全保留）"
                : $"已为【{item.name}】镶嵌【{gDef.Value.name} Lv.1】（{gDef.Value.statDesc}）！";
            return true;
        }

        public const int AffixReforgeDustCost = 6;
        public const int AffixReforgeSoulCost = 90;

        public static bool TryReforgeAffix(MusouSaveData d, EquipItem item, out string msg)
        {
            if (item == null) { msg = "请先选择一件装备"; return false; }
            if (item.rarity < ItemRarity.Epic) { msg = "仅【紫品秘宝】以上装备拥有专属传奇神通特技可洗炼！"; return false; }
            if (d.reforgeDust < AffixReforgeDustCost) { msg = $"洗炼玄砂不足（洗神通需 {AffixReforgeDustCost} 玄砂，熔炼多余装备或击杀 Boss 产出！）"; return false; }
            if (d.souls < AffixReforgeSoulCost) { msg = $"樱魂不足（洗神通需 {AffixReforgeSoulCost} 樱魂）"; return false; }
            d.reforgeDust -= AffixReforgeDustCost;
            d.souls -= AffixReforgeSoulCost;
            MusouDatabase.RollAffixWithPotency(item.rarity, out string newId, out float newRoll, out int newGrade, item.affixId);
            item.affixId = newId;
            item.affixRoll = newRoll;
            item.affixGrade = newGrade;
            Save(d);
            var af = MusouDatabase.GetAffix(item.affixId);
            string grTag = MusouDatabase.GetRollGradeTag(newGrade);
            msg = af.HasValue ? $"★ 神通洗炼成功！[{grTag} {Mathf.RoundToInt(newRoll * 100f)}%]【{af.Value.tag}】{MusouDatabase.FormatAffixDesc(newId, newRoll)}" : "特技已刷新！";
            return true;
        }

        public static int GetSubStatReforgeDustCost(EquipItem item)
        {
            if (item == null) return 3;
            int lockedCnt = 0;
            if (item.subStats != null) foreach (var ss in item.subStats) if (ss != null && ss.locked) lockedCnt++;
            return 3 + lockedCnt * 4 + (int)item.rarity;
        }

        public static int GetSubStatReforgeCost(EquipItem item)
        {
            if (item == null) return 55;
            int lockedCnt = 0;
            if (item.subStats != null) foreach (var ss in item.subStats) if (ss != null && ss.locked) lockedCnt++;
            return 50 + lockedCnt * 40 + (int)item.rarity * 18;
        }

        public static bool TryToggleSubStatLock(MusouSaveData d, EquipItem item, int subIdx, out string msg)
        {
            if (item == null || item.subStats == null || subIdx < 0 || subIdx >= item.subStats.Count)
            { msg = "无效词条槽位"; return false; }
            var target = item.subStats[subIdx];
            if (!target.locked)
            {
                int lockedCnt = 0;
                foreach (var ss in item.subStats) if (ss.locked) lockedCnt++;
                if (lockedCnt >= item.subStats.Count - 1)
                {
                    msg = "至少需保留 1 条未锁定副词条才能进行洗炼！";
                    return false;
                }
            }
            target.locked = !target.locked;
            Save(d);
            msg = target.locked ? $"🔒 已锁定副词条 {MusouDatabase.FormatSubStatLine(target)}（洗炼时永久保留！）" : "🔓 已解锁该条副词条";
            return true;
        }

        public static bool TryReforgeSubStats(MusouSaveData d, EquipItem item, out string msg)
        {
            if (item == null || item.rarity < ItemRarity.Rare) { msg = "仅【精良】以上装备拥有多条随机副词条！"; return false; }
            if (item.subStats == null || item.subStats.Count == 0) MusouDatabase.RollSubStatsForItem(item);
            int lockedCnt = 0;
            foreach (var ss in item.subStats) if (ss.locked) lockedCnt++;
            if (lockedCnt >= item.subStats.Count) { msg = "所有副词条均已锁定，请先解锁至少 1 条！"; return false; }
            int dustCost = GetSubStatReforgeDustCost(item);
            int soulCost = GetSubStatReforgeCost(item);
            if (d.reforgeDust < dustCost) { msg = $"洗炼玄砂不足（定向洗炼需 {dustCost} 玄砂，熔炼蓝紫以上冗余装备可大量获取！）"; return false; }
            if (d.souls < soulCost) { msg = $"樱魂不足（定向洗炼需 {soulCost} 樱魂）"; return false; }
            d.reforgeDust -= dustCost;
            d.souls -= soulCost;
            MusouDatabase.RollSubStatsForItem(item, preserveLocked: true);
            Save(d);
            msg = lockedCnt > 0
                ? $"★ 锁定洗炼成功！消耗 {dustCost} 玄砂保留 {lockedCnt} 条词条，其余 {item.subStats.Count - lockedCnt} 条已重铸！"
                : $"★ 副词条重铸完成！快看看是否洗出 ★S 极品满值！";
            return true;
        }

        public static int SmeltRedundantGear(MusouSaveData d, out int gainedStones, out int gainedSouls, out int gainedDust)
        {
            gainedStones = 0; gainedSouls = 0; gainedDust = 0;
            if (d == null || d.inventory == null) return 0;
            // Smart keep: keep all equipped items, all Legendary/Mythic items, and the strongest unequipped Epic per slot!
            var keep = new HashSet<string>();
            foreach (EquipSlot sl in Enum.GetValues(typeof(EquipSlot)))
            {
                var eq = GetEquipped(d, sl);
                if (eq != null) keep.Add(eq.uid);
                EquipItem bestUnequippedEpic = null;
                foreach (var it in d.inventory)
                    if (it.slot == sl && !IsEquipped(d, it) && it.rarity == ItemRarity.Epic && (bestUnequippedEpic == null || it.GetPowerScore() > bestUnequippedEpic.GetPowerScore()))
                        bestUnequippedEpic = it;
                if (bestUnequippedEpic != null) keep.Add(bestUnequippedEpic.uid);
            }
            int count = 0;
            for (int i = d.inventory.Count - 1; i >= 0; i--)
            {
                var it = d.inventory[i];
                if (keep.Contains(it.uid) || it.isLocked || it.rarity >= ItemRarity.Legendary) continue;
                gainedStones += it.GetSmeltStones();
                gainedSouls += it.GetSmeltSouls();
                gainedDust += it.GetSmeltDust();
                d.inventory.RemoveAt(i);
                count++;
            }
            if (count > 0) { d.forgeStones += gainedStones; d.souls += gainedSouls; d.reforgeDust += gainedDust; Save(d); }
            return count;
        }

        public static bool TryToggleItemLock(MusouSaveData d, EquipItem it, out string msg)
        {
            if (d == null || it == null) { msg = "请先选择一件装备"; return false; }
            it.isLocked = !it.isLocked;
            Save(d);
            msg = it.isLocked ? $"🔒 已锁定【{it.name}】（防一键熔炼与合成消耗）" : $"🔓 已解锁【{it.name}】";
            return true;
        }

        public static int CountSynthesizable(MusouSaveData d, ItemRarity rar)
        {
            if (d == null || d.inventory == null) return 0;
            int cnt = 0;
            foreach (var it in d.inventory)
                if (it != null && it.rarity == rar && !IsEquipped(d, it) && !it.isLocked) cnt++;
            return cnt;
        }

        /// <summary>
        /// Endless Zao Meng 3-in-1 Synthesis: 3 unequipped & unlocked items of same rarity -> 1 next-tier item
        /// (or Primordial +1 Endless Ascension Tier with NO UPPER CAP!).
        /// </summary>
        public static bool TrySynthesizeThreeInOne(MusouSaveData d, ItemRarity srcRarity, out EquipItem result, out string msg)
        {
            result = null;
            if (d == null) { msg = "存档无效"; return false; }
            EnsureCollections(d);
            var pool = new List<EquipItem>();
            foreach (var it in d.inventory)
                if (it != null && it.rarity == srcRarity && !IsEquipped(d, it) && !it.isLocked) pool.Add(it);
            if (pool.Count < 3)
            {
                msg = $"未穿戴且未锁定的【{MusouDatabase.GetRarityName(srcRarity)}】不足 3 件（当前 {pool.Count}/3）";
                return false;
            }
            int soulCost = 220 + (int)srcRarity * 340;
            int dustCost = srcRarity >= ItemRarity.Legendary ? ((int)srcRarity - 2) * 5 : 0;
            if (d.souls < soulCost)
            {
                msg = $"樱魂不足！三合一升品需 {soulCost} 樱魂（当前 {d.souls}）";
                return false;
            }
            if (dustCost > 0 && d.reforgeDust < dustCost)
            {
                msg = $"洗炼玄砂不足！高阶三合一升品需 {dustCost} 玄砂（当前 {d.reforgeDust}）";
                return false;
            }
            pool.Sort((a, b) => a.GetPowerScore().CompareTo(b.GetPowerScore()));
            int maxAsc = 0;
            for (int i = 0; i < 3; i++)
            {
                maxAsc = Mathf.Max(maxAsc, pool[i].ascensionTier);
                d.inventory.Remove(pool[i]);
            }
            d.souls -= soulCost;
            d.reforgeDust -= dustCost;
            int effStage = Mathf.Clamp(d.highestUnlockedStage, 0, MusouDatabase.Stages.Length - 1);
            bool endlessAscend = (srcRarity == ItemRarity.Primordial);
            ItemRarity outRar = endlessAscend ? ItemRarity.Primordial : (ItemRarity)((int)srcRarity + 1);
            int outAsc = endlessAscend ? (maxAsc + 1) : 0;
            result = MusouDatabase.CreateEquipmentOfRarity(effStage, outRar, isHell: true, allowTalisman: true, ascensionTier: outAsc);
            d.inventory.Add(result);
            RegisterItemSkinUnlocked(d, result);
            Save(d);
            msg = endlessAscend
                ? $"★ 鸿蒙无尽破界成功！合成【{result.DisplayTitle}】（战力 {result.GetPowerScore()}）！ ★"
                : $"★ 三合一升品大成！炼成【{MusouDatabase.GetRarityName(outRar)}】{result.DisplayTitle}（战力 {result.GetPowerScore()}）！ ★";
            return true;
        }

        public static bool TryCraftBlueprint(MusouSaveData d, MusouDatabase.BlueprintDef bp, out EquipItem crafted, out string msg)
        {
            crafted = null;
            if (d == null) { msg = "存档无效"; return false; }
            EnsureCollections(d);
            if (d.souls < bp.soulsCost) { msg = $"樱魂不足（需 {bp.soulsCost}）"; return false; }
            if (d.forgeStones < bp.stonesCost) { msg = $"强化石不足（需 {bp.stonesCost}）"; return false; }
            if (d.matTengu < bp.needTengu) { msg = $"【天狗雷羽】不足（需 {bp.needTengu}，击败前 3 关 Boss 或妖塔掉落）"; return false; }
            if (d.matOni < bp.needOni) { msg = $"【炎狱鬼角】不足（需 {bp.needOni}，击败第 4~6 关 Boss 或妖塔掉落）"; return false; }
            if (d.matThunder < bp.needThunder) { msg = $"【苍穹雷核】不足（需 {bp.needThunder}，击败第 7~8 关 Boss 或妖塔掉落）"; return false; }
            if (d.matEmperor < bp.needEmperor) { msg = $"【妖皇血玉】不足（需 {bp.needEmperor}，击败第 9 关妖皇或修罗连战掉落）"; return false; }

            d.souls -= bp.soulsCost;
            d.forgeStones -= bp.stonesCost;
            d.matTengu -= bp.needTengu;
            d.matOni -= bp.needOni;
            d.matThunder -= bp.needThunder;
            d.matEmperor -= bp.needEmperor;

            int effStage = Mathf.Max(6, d.highestUnlockedStage);
            crafted = MusouDatabase.CreateEquipmentOfRarity(effStage, bp.rarity, isHell: true, allowTalisman: bp.slot == EquipSlot.Talisman, forcedSlot: bp.slot, minQuality: 0.96f);
            crafted.name = bp.name;
            if (!string.IsNullOrEmpty(bp.skinKey)) crafted.skinKey = bp.skinKey;
            if (!string.IsNullOrEmpty(bp.earKey)) crafted.bonusEarKey = bp.earKey;
            if (!string.IsNullOrEmpty(bp.talismanId)) crafted.talismanId = bp.talismanId;
            if (!string.IsNullOrEmpty(bp.iconRes)) crafted.iconRes = bp.iconRes;
            crafted.flavor = bp.desc;

            d.inventory.Add(crafted);
            RegisterItemSkinUnlocked(d, crafted);
            Save(d);
            msg = $"★ 图纸锻造大成！铸就【{MusouDatabase.GetRarityName(bp.rarity)}】{crafted.name}（战力 {crafted.GetPowerScore()}）！ ★";
            return true;
        }

        public static void RecordBossRushClear(MusouSaveData d, float clearSec, out string rank)
        {
            EnsureCollections(d);
            EnsureDailyCalendarSync(d);
            rank = clearSec <= 75f ? "SSS" : (clearSec <= 115f ? "SS" : (clearSec <= 165f ? "S" : "A"));
            d.bossRushClears++;
            d.totalStageClears++; d.dailyStageClears++;
            d.totalHardClears++; d.dailyHardClears++;
            if (d.bestBossRushSec <= 0.1f || clearSec < d.bestBossRushSec)
            {
                d.bestBossRushSec = clearSec;
                d.bestBossRushRank = rank;
            }
            Save(d);
        }

        public static int AddExpAndCheckLevelUp(MusouSaveData d, int gainedExp)
        {
            if (d == null || d.level >= 45) return 0;
            d.exp += gainedExp;
            int ups = 0;
            while (d.level < 45 && d.exp >= ExpNeededForLevel(d.level))
            {
                d.exp -= ExpNeededForLevel(d.level);
                d.level++;
                ups++;
            }
            return ups;
        }

        public static void RecordDefeatedType(MusouSaveData d, string typeId)
        {
            if (d == null || string.IsNullOrEmpty(typeId)) return;
            EnsureCollections(d);
            EnsureDailyCalendarSync(d);
            d.totalKills++;
            d.dailyKills++;
            string norm = typeId == "onmyoji" ? "archer" : (typeId == "elite_ronin" ? "samurai" : typeId);
            if (!d.defeatedTypes.Contains(norm)) d.defeatedTypes.Add(norm);
        }

        public static int RecordStageClear(MusouSaveData d, int stageIdx, string rank, bool isHell)
        {
            if (d == null) return 0;
            EnsureCollections(d);
            EnsureDailyCalendarSync(d);
            d.totalStageClears++;
            d.dailyStageClears++;
            if (isHell) { d.totalHardClears++; d.dailyHardClears++; }
            if (stageIdx + 1 > d.highestUnlockedStage && stageIdx + 1 < MusouDatabase.Stages.Length)
                d.highestUnlockedStage = stageIdx + 1;

            int firstClearJade = 0;
            StageClearRecord rec = null;
            foreach (var r in d.clearRecords) if (r.stageIndex == stageIdx) { rec = r; break; }
            if (rec == null)
            {
                rec = new StageClearRecord { stageIndex = stageIdx, bestRank = rank, hellCleared = isHell };
                d.clearRecords.Add(rec);
                firstClearJade = isHell ? 360 : 120;
            }
            else
            {
                if (RankWeight(rank) > RankWeight(rec.bestRank)) rec.bestRank = rank;
                if (isHell && !rec.hellCleared) { rec.hellCleared = true; firstClearJade = 240; }
            }
            if (firstClearJade > 0) d.spiritJade += firstClearJade;
            Save(d);
            return firstClearJade;
        }

        public static int RecordTowerClear(MusouSaveData d, int floor)
        {
            if (d == null) return 0;
            EnsureCollections(d);
            EnsureDailyCalendarSync(d);
            d.totalStageClears++;
            d.dailyStageClears++;
            d.totalHardClears++;
            d.dailyHardClears++;
            int firstClearJade = 0;
            if (floor > d.highestTowerFloor)
            {
                d.highestTowerFloor = floor;
                firstClearJade = (floor % 5 == 0) ? 180 : 60;
                d.spiritJade += firstClearJade;
                if (floor % 2 == 1) d.wishTickets++;
            }
            Save(d);
            return firstClearJade;
        }

        public static StageClearRecord GetClearRecord(MusouSaveData d, int stageIdx)
        {
            if (d == null) return null;
            foreach (var r in d.clearRecords) if (r.stageIndex == stageIdx) return r;
            return null;
        }

        private static int RankWeight(string r) => r == "S" ? 3 : (r == "A" ? 2 : 1);

        public static int GetForgeStoneCost(EquipItem it)
        {
            int lv = it.enhanceLevel;
            return 2 + lv * 2 + (lv >= 6 ? (lv - 5) * 2 : 0) + (lv >= 11 ? (lv - 10) * 3 : 0) + (int)it.rarity;
        }
        public static int GetForgeSoulCost(EquipItem it)
        {
            int lv = it.enhanceLevel;
            return 55 + lv * 55 + lv * lv * 5 + (int)it.rarity * 40;
        }
        public static bool GetForgeBreakthroughMat(EquipItem it, out string matId, out string matName, out int matQty)
        {
            matId = ""; matName = ""; matQty = 0;
            if (it == null) return false;
            if (it.enhanceLevel == 10) { matId = "thunder"; matName = "苍穹雷核"; matQty = 2; return true; }
            if (it.enhanceLevel == 15) { matId = "emperor"; matName = "妖皇血玉"; matQty = 2; return true; }
            return false;
        }

        public static bool TryEnhance(MusouSaveData d, EquipItem it, out string msg)
        {
            if (it == null) { msg = "请先选择一件装备"; return false; }
            int cap = it.MaxEnhanceLevel;
            if (it.enhanceLevel >= cap) { msg = $"该装备已强化至当前品阶上限 +{cap}！（仙器+15 / 混沌鸿蒙+20）"; return false; }
            EnsureDailyCalendarSync(d);
            int sCost = GetForgeStoneCost(it);
            int soulCost = GetForgeSoulCost(it);
            if (d.forgeStones < sCost) { msg = $"强化石不足（需要 {sCost}）"; return false; }
            if (d.souls < soulCost) { msg = $"樱魂不足（需要 {soulCost}）"; return false; }
            if (GetForgeBreakthroughMat(it, out string mId, out string mName, out int mQty))
            {
                int have = mId == "emperor" ? d.matEmperor : d.matThunder;
                if (have < mQty) { msg = $"破境突破材料不足！+{it.enhanceLevel}→+{it.enhanceLevel + 1} 需【{mName} ×{mQty}】（当前 {have}）"; return false; }
                if (mId == "emperor") d.matEmperor -= mQty; else d.matThunder -= mQty;
            }
            d.forgeStones -= sCost;
            d.souls -= soulCost;
            it.enhanceLevel++;
            d.totalForges++;
            d.dailyForges++;
            Save(d);
            msg = $"炼器成功！{it.DisplayTitle} 战力飙升！";
            return true;
        }

        public static int SmeltLowRarityJunk(MusouSaveData d, out int gainedStones, out int gainedSouls)
        {
            gainedStones = 0; gainedSouls = 0;
            int removed = 0;
            for (int i = d.inventory.Count - 1; i >= 0; i--)
            {
                var it = d.inventory[i];
                if (IsEquipped(d, it)) continue;
                if (it.rarity <= ItemRarity.Rare)
                {
                    gainedStones += it.GetSmeltStones();
                    gainedSouls += it.GetSmeltSouls();
                    d.inventory.RemoveAt(i);
                    removed++;
                }
            }
            d.forgeStones += gainedStones;
            d.souls += gainedSouls;
            if (removed > 0) Save(d);
            return removed;
        }

        public static void GetSkillUpgradeCost(int curLv, out int scrollCost, out int soulCost)
        {
            int[] sc = { 1, 3, 5, 8, 8 };
            int[] so = { 160, 340, 620, 1050, 1050 };
            int idx = Mathf.Clamp(curLv - 1, 0, 4);
            scrollCost = sc[idx];
            soulCost = so[idx];
        }

        public static bool TryUpgradeSkill(MusouSaveData d, int skillIdx, out string msg)
        {
            EnsureCollections(d);
            int curLv = d.skillLevels[skillIdx];
            if (curLv >= 5) { msg = "该键位绝学已修炼至满阶 Lv.5！"; return false; }
            GetSkillUpgradeCost(curLv, out int scCost, out int soulCost);
            if (d.masteryScrolls < scCost) { msg = $"悟道残卷不足！突破 Lv.{curLv + 1} 需 {scCost} 卷（当前 {d.masteryScrolls}，击败 Boss / 每日悬赏产出）"; return false; }
            if (d.souls < soulCost) { msg = $"樱魂不足（需要 {soulCost} 樱魂）"; return false; }
            d.masteryScrolls -= scCost;
            d.souls -= soulCost;
            d.skillLevels[skillIdx]++;
            Save(d);
            var eq = GetEquippedSkill(d, skillIdx);
            msg = $"[{eq.keyLabel}] 槽位突破至 Lv.{d.skillLevels[skillIdx]}！当前【{eq.name}】及本槽全流派绝学同步强化！";
            return true;
        }

        public static int GetCultivationCost(int cur) => 120 + cur * 135 + cur * cur * 12;

        public static bool TryUpgradeCultivation(MusouSaveData d, string stat, out string msg)
        {
            int cur = stat == "atk" ? d.cultAtk : stat == "hp" ? d.cultHp : stat == "crit" ? d.cultCrit : d.cultMpRegen;
            if (cur >= 10) { msg = "此项修炼已达极境 Lv.10！"; return false; }
            int cost = GetCultivationCost(cur);
            if (d.souls < cost) { msg = $"樱魂不足（需要 {cost} 樱魂）"; return false; }
            d.souls -= cost;
            if (stat == "atk") d.cultAtk++;
            else if (stat == "hp") d.cultHp++;
            else if (stat == "crit") d.cultCrit++;
            else d.cultMpRegen++;
            Save(d);
            msg = "星见修炼突破，永久战力提升！";
            return true;
        }

        // =========================================================================
        // MAIN TOWN ACTIVITIES: SIGN-IN, BOUNTIES, ACHIEVEMENTS & SHRINE WISH GACHA!
        // =========================================================================
        public static bool TryClaimStarterGift(MusouSaveData d, out string msg)
        {
            if (d == null || d.starterGiftClaimed) { msg = "新手福利大礼包已领取过啦！"; return false; }
            d.starterGiftClaimed = true;
            d.souls += 120;
            d.spiritJade += 160;
            d.forgeStones += 6;
            d.reforgeDust += 6;
            d.masteryScrolls += 2;
            d.wishTickets += 1;
            var jade = MusouDatabase.CreateFixedSignInItem("starter_jade");
            if (jade != null) d.inventory.Add(jade);
            Save(d);
            msg = "领取新手豪礼！+160 灵玉 · +120 樱魂 · +6 强化石 · +6 洗炼玄砂 · +2 悟道残卷 · 精良勾玉！";
            return true;
        }

        // =========================================================================
        // REAL-WORLD CALENDAR DAILY SYSTEM (LOCAL MIDNIGHT 00:00 RESET!)
        // =========================================================================
        public static string GetTodayDateKey() => DateTime.Now.ToString("yyyy-MM-dd");

        public static string GetTimeUntilMidnightText()
        {
            var rem = DateTime.Today.AddDays(1) - DateTime.Now;
            if (rem.TotalSeconds < 0) rem = TimeSpan.Zero;
            return $"{(int)rem.TotalHours:D2}:{rem.Minutes:D2}:{rem.Seconds:D2}";
        }

        public static bool HasSignedInToday(MusouSaveData d) => d != null && d.lastSignInDate == GetTodayDateKey();

        /// <summary>
        /// Syncs Daily Bounties, 7-Day Sign-In Cycle Rollover & Shop Daily Free Refresh with real-world calendar date (DateTime.Now.Date).
        /// Returns true if a new real calendar day rollover just occurred.
        /// </summary>
        public static bool EnsureDailyCalendarSync(MusouSaveData d)
        {
            if (d == null) return false;
            EnsureCollections(d);
            bool changed = false;
            if (d.signInCycle < 1) { d.signInCycle = 1; changed = true; }
            if (d.signInTotalDays < d.signInClaimedCount) { d.signInTotalDays = d.signInClaimedCount; changed = true; }

            string today = GetTodayDateKey();
            if (d.lastDailyResetDate != today)
            {
                d.dailyKills = 0;
                d.dailyStageClears = 0;
                d.dailyForges = 0;
                d.dailyHardClears = 0;
                d.claimedBounties.Clear();
                d.dailyFreeShopRefreshes = 1;
                d.lastDailyResetDate = today;
                changed = true;
            }
            // After finishing Day 7, cleanly start the next 7-day cycle on the next real calendar day!
            if (d.signInClaimedCount >= MusouDatabase.SignInRewards.Length && d.lastSignInDate != today)
            {
                d.signInClaimedCount = 0;
                d.signInCycle++;
                changed = true;
            }
            if (changed) Save(d);
            return changed;
        }

        public static int GetUnlockedSignInDays(MusouSaveData d)
        {
            if (d == null) return 1;
            EnsureDailyCalendarSync(d);
            // Strictly 1 real calendar day unlocked per day!
            return Mathf.Clamp(d.signInClaimedCount + (HasSignedInToday(d) ? 0 : 1), 1, MusouDatabase.SignInRewards.Length);
        }

        public static bool CanClaimSignIn(MusouSaveData d)
        {
            if (d == null) return false;
            EnsureDailyCalendarSync(d);
            return !HasSignedInToday(d) && d.signInClaimedCount < MusouDatabase.SignInRewards.Length;
        }

        public static bool TryClaimNextSignIn(MusouSaveData d, out string msg)
        {
            EnsureDailyCalendarSync(d);
            if (!CanClaimSignIn(d))
            {
                msg = $"今日（{GetTodayDateKey()}）已完成签到！距明日 00:00 刷新还剩 {GetTimeUntilMidnightText()}";
                return false;
            }
            var rw = MusouDatabase.SignInRewards[d.signInClaimedCount];
            d.signInClaimedCount++;
            d.signInTotalDays++;
            d.lastSignInDate = GetTodayDateKey();
            d.souls += rw.souls;
            d.spiritJade += rw.spiritJade;
            d.forgeStones += rw.stones;
            d.reforgeDust += rw.reforgeDust;
            d.masteryScrolls += rw.masteryScrolls;
            d.wishTickets += rw.wishTickets;
            if (!string.IsNullOrEmpty(rw.bonusEquipCode))
            {
                var eq = MusouDatabase.CreateFixedSignInItem(rw.bonusEquipCode);
                if (eq != null) d.inventory.Add(eq);
            }
            Save(d);
            msg = $"★ 今日签到成功！领取第 {rw.day} 日豪礼【{rw.title}】（累计现实签到 {d.signInTotalDays} 天）";
            return true;
        }

        public static int GetQuestProgress(MusouSaveData d, string id)
        {
            if (d == null) return 0;
            EnsureDailyCalendarSync(d);
            switch (id)
            {
                // Daily Bounties strictly track TODAY's real-calendar progress (resets at 00:00)!
                case "b_kill":  return d.dailyKills;
                case "b_clear": return d.dailyStageClears;
                case "b_forge": return d.dailyForges;
                case "b_hard":  return d.dailyHardClears;
                // Lifetime Achievements track permanent account milestones!
                case "a_s1":    return GetClearRecord(d, 0) != null ? 1 : 0;
                case "a_pwr2k": return ComputeHeroStats(d).CombatPower;
                case "a_s3":    return d.clearRecords.Count;
                case "a_kill60":return d.totalKills;
                case "a_tower5":return d.highestTowerFloor;
                case "a_s6":    return GetClearRecord(d, 5) != null ? 6 : d.clearRecords.Count;
                default: return 0;
            }
        }

        public static bool CanClaimAnyBounty(MusouSaveData d)
        {
            if (d == null) return false;
            EnsureCollections(d);
            EnsureDailyCalendarSync(d);
            foreach (var q in MusouDatabase.DailyBounties)
                if (!d.claimedBounties.Contains(q.id) && GetQuestProgress(d, q.id) >= q.target) return true;
            return false;
        }

        public static bool CanClaimAnyAchievement(MusouSaveData d)
        {
            if (d == null) return false;
            EnsureCollections(d);
            foreach (var q in MusouDatabase.Achievements)
                if (!d.claimedAchievements.Contains(q.id) && GetQuestProgress(d, q.id) >= q.target) return true;
            return false;
        }

        public static bool TryClaimQuest(MusouSaveData d, MusouDatabase.QuestDef q, bool isAchievement, out string msg)
        {
            EnsureCollections(d);
            var list = isAchievement ? d.claimedAchievements : d.claimedBounties;
            if (list.Contains(q.id)) { msg = "奖励已领取"; return false; }
            if (GetQuestProgress(d, q.id) < q.target) { msg = "尚未达成目标条件"; return false; }
            list.Add(q.id);
            d.souls += q.rewardSouls;
            d.spiritJade += q.rewardJade;
            d.forgeStones += q.rewardStones;
            d.reforgeDust += q.rewardDust;
            d.masteryScrolls += q.rewardScrolls;
            d.wishTickets += q.rewardTickets;
            Save(d);
            msg = $"领取【{q.title}】：+{q.rewardJade} 灵玉、+{q.rewardSouls} 樱魂、+{q.rewardStones} 石"
                + (q.rewardDust > 0 ? $"、+{q.rewardDust} 玄砂" : "")
                + (q.rewardScrolls > 0 ? $"、+{q.rewardScrolls} 残卷" : "")
                + (q.rewardTickets > 0 ? $"、+{q.rewardTickets} 祈愿符！" : "！");
            return true;
        }

        // =========================================================================
        // GENSHIN / HONOR-OF-KINGS STYLE WISH GACHA (1x / 10x + DUAL PITY + 绯月灵玉补差!)
        // =========================================================================
        public const int GachaJadePerTicket = 160;
        public const int GachaMythicHardPity = 50;
        public const int GachaMythicSoftPityStart = 38;
        public const int GachaEpicHardPity = 10;

        public static void ComputeGachaCost(MusouSaveData d, int count, out int ticketsUsed, out int missingTickets, out int jadeNeeded)
        {
            int avail = d != null ? Mathf.Max(0, d.wishTickets) : 0;
            ticketsUsed = Mathf.Min(avail, count);
            missingTickets = Mathf.Max(0, count - ticketsUsed);
            jadeNeeded = missingTickets * GachaJadePerTicket;
        }

        public static bool TryPerformGachaPulls(MusouSaveData d, int count, bool allowJadeSupplement,
            out List<EquipItem> pulledItems, out int totalBonusStones, out bool hitMythic, out string msg)
        {
            pulledItems = new List<EquipItem>();
            totalBonusStones = 0;
            hitMythic = false;
            if (d == null || count <= 0) { msg = "祈愿参数无效"; return false; }
            EnsureCollections(d);

            ComputeGachaCost(d, count, out int tUsed, out int tMiss, out int jNeed);
            if (tMiss > 0 && !allowJadeSupplement)
            {
                msg = $"祈愿符不足，还差 {tMiss} 张（可用 {jNeed} 绯月灵玉补足）";
                return false;
            }
            if (jNeed > d.spiritJade)
            {
                msg = $"绯月灵玉不足！补足 {tMiss} 张祈愿符需 {jNeed} 灵玉（当前 {d.spiritJade}，通过首通/悬赏/签到/登塔获取！）";
                return false;
            }

            d.wishTickets -= tUsed;
            d.spiritJade -= jNeed;

            int effectiveStage = Mathf.Clamp(d.highestUnlockedStage, 0, MusouDatabase.Stages.Length - 1);
            for (int i = 0; i < count; i++)
            {
                d.gachaTotalPulls++;
                d.gachaMythicPity++;
                d.gachaEpicPity++;

                // Authentic Tiered Drop Curve: Mythic 1.2% (soft pity ramp 38+, 50 hard pity!), Legendary 5.8%, Epic 18.0% (10-pull pity!), Rare 75.0%
                float mythicProb = 0.012f;
                if (d.gachaMythicPity >= GachaMythicSoftPityStart)
                    mythicProb = Mathf.Min(1.0f, 0.012f + (d.gachaMythicPity - GachaMythicSoftPityStart + 1) * 0.075f);

                float roll = UnityEngine.Random.value;
                ItemRarity rar;
                if (d.gachaMythicPity >= GachaMythicHardPity || roll < mythicProb)
                {
                    // High-progress players (Act 8+ or Tower 12+) have a 22% jackpot upgrade from Mythic -> Immortal (仙器)!
                    rar = (effectiveStage >= 7 || d.highestTowerFloor >= 12) && UnityEngine.Random.value < 0.22f
                        ? ItemRarity.Immortal : ItemRarity.Mythic;
                    d.gachaMythicPity = 0; // Reset Mythic hard pity immediately!
                    d.gachaEpicPity = 0;
                    hitMythic = true;
                }
                else if (roll < mythicProb + 0.058f)
                {
                    rar = ItemRarity.Legendary;
                    d.gachaEpicPity = 0;
                }
                else if (d.gachaEpicPity >= GachaEpicHardPity || roll < mythicProb + 0.058f + 0.180f)
                {
                    rar = ItemRarity.Epic;
                    d.gachaEpicPity = 0;
                }
                else
                {
                    rar = ItemRarity.Rare;
                }

                var item = MusouDatabase.CreateEquipmentOfRarity(effectiveStage, rar, isHell: true, allowTalisman: true);
                d.inventory.Add(item);
                RegisterItemSkinUnlocked(d, item);
                pulledItems.Add(item);

                int st = UnityEngine.Random.Range(2, 5);
                totalBonusStones += st;
                d.forgeStones += st;

                // Record in persistent history (format: "rarityInt|entryText")
                string entry = $"{(int)rar}|第 {d.gachaTotalPulls} 抽  ·  【{MusouDatabase.GetRarityName(rar)}】{item.name}  (战力 {item.GetPowerScore()})";
                d.gachaHistory.Insert(0, entry);
                if (d.gachaHistory.Count > 60) d.gachaHistory.RemoveAt(d.gachaHistory.Count - 1);
            }

            Save(d);
            msg = count > 1
                ? $"十连祈愿完成！共获得 {pulledItems.Count} 件装备 + {totalBonusStones} 强化石！"
                : $"祈愿降神！获得【{MusouDatabase.GetRarityName(pulledItems[0].rarity)}】{pulledItems[0].name} + {totalBonusStones} 强化石！";
            return true;
        }

        public static bool TryRollShrineWish(MusouSaveData d, bool useSouls, out EquipItem dropped, out int bonusStones, out string msg)
        {
            bool ok = TryPerformGachaPulls(d, 1, allowJadeSupplement: useSouls, out var list, out bonusStones, out _, out msg);
            dropped = (ok && list.Count > 0) ? list[0] : null;
            return ok;
        }

        // =========================================================================
        // MYSTERY SHOP ("绯樱万宝阁 · 神秘商店") — DUAL-CURRENCY (樱魂日用 + 绯月灵玉珍品)!
        // =========================================================================
        public enum ShopOfferKind { ForgeStones, ReforgeDust, MasteryScrolls, WishTickets, CaptureGourds, CultAtkPill, CultHpPill, Equipment }

        public class ShopOffer
        {
            public string id;
            public ShopOfferKind kind;
            public string title;
            public string desc;
            public string badge;
            public string iconRes;
            public ItemRarity visualRarity;
            public int amount;
            public int soulCost;
            public bool payWithJade; // true = priced in 绯月灵玉; false = priced in 樱魂
            public EquipItem equipPreview;
            public bool soldOut;
        }

        public static List<ShopOffer> GenerateMysteryShopOffers(MusouSaveData d)
        {
            int stg = Mathf.Clamp(d != null ? d.highestUnlockedStage : 0, 0, MusouDatabase.Stages.Length - 1);
            var list = new List<ShopOffer>();

            // 1. Discounted Forge Stone Pouch (樱魂)
            int stoneQty = 12 + stg * 3;
            int stonePrice = 220 + stg * 55;
            list.Add(new ShopOffer
            {
                id = "shop_stones", kind = ShopOfferKind.ForgeStones,
                title = $"秘银强化石礼袋 ×{stoneQty}",
                desc = $"立刻获得 {stoneQty} 颗炼器强化石，冲刺 +10/+15 神兵必备！",
                badge = "樱魂日用", iconRes = "Art/MusouUI/icon_cur_stone",
                visualRarity = ItemRarity.Rare, amount = stoneQty, soulCost = stonePrice, payWithJade = false
            });

            // 2. Reforge Starlight Dust Vial Bundle (樱魂)
            int dustQty = 12 + stg * 2;
            list.Add(new ShopOffer
            {
                id = "shop_dust", kind = ShopOfferKind.ReforgeDust,
                title = $"洗炼玄砂炼金匣 ×{dustQty}",
                desc = $"装满 {dustQty} 份星光洗炼玄砂，用于在炼器炉锁定重铸 ★S 极品词条！",
                badge = "词条燃料", iconRes = "Art/MusouUI/icon_cur_dust",
                visualRarity = ItemRarity.Epic, amount = dustQty, soulCost = 260 + stg * 65, payWithJade = false
            });

            // 3. Golden Capture Gourds (樱魂)
            list.Add(new ShopOffer
            {
                id = "shop_gourds", kind = ShopOfferKind.CaptureGourds,
                title = "御灵金葫芦 ×3",
                desc = "闯入【灵兽秘境】压低野生灵兽血量后按 [C] 祭出收服，重复收服炼进化丹！",
                badge = "御灵必备", iconRes = "Art/MusouUI/icon_capture_gourd",
                visualRarity = ItemRarity.Legendary, amount = 3, soulCost = 320, payWithJade = false
            });

            // 4. Shrine Wish Ticket Bundle (绯月灵玉 — Discounted!)
            list.Add(new ShopOffer
            {
                id = "shop_tickets", kind = ShopOfferKind.WishTickets,
                title = "狐火祈愿灵符 ×2",
                desc = "前往樱花神龛进行 2 次高阶祈愿（特惠 260 灵玉，原价 320 灵玉）！",
                badge = "灵玉特惠", iconRes = "Art/MusouUI/icon_cur_ticket",
                visualRarity = ItemRarity.Epic, amount = 2, soulCost = 260, payWithJade = true
            });

            // 5. Mastery Scroll Tome (绯月灵玉)
            list.Add(new ShopOffer
            {
                id = "shop_scrolls", kind = ShopOfferKind.MasteryScrolls,
                title = "星见悟道残卷 ×4",
                desc = "蕴含剑道真意的武学残卷 ×4，用于解锁转职流派与突破 Lv.1→5 绝学！",
                badge = "武道珍品", iconRes = "Art/MusouUI/icon_cur_scroll",
                visualRarity = ItemRarity.Legendary, amount = 4, soulCost = 200, payWithJade = true
            });

            // 6. Featured High-Tier Rare Gear (绯月灵玉 — Guaranteed high base-roll quality!)
            var slotPick = (EquipSlot)UnityEngine.Random.Range(0, 3);
            var wp = RollShopEquipForSlot(stg, slotPick);
            list.Add(new ShopOffer
            {
                id = "shop_gear", kind = ShopOfferKind.Equipment,
                title = wp.name,
                desc = $"【{MusouDatabase.GetRarityName(wp.rarity)}·{wp.QualityTag} {Mathf.RoundToInt(wp.SafeQualityPct * 100f)}%】战力 {wp.GetPowerScore()}  |  高波动随机词条与神通！",
                badge = wp.rarity >= ItemRarity.Legendary ? "镇店灵宝" : "掌柜力荐",
                iconRes = wp.iconRes, visualRarity = wp.rarity,
                soulCost = ComputeEquipJadePrice(wp), payWithJade = true, equipPreview = wp
            });

            return list;
        }

        private static EquipItem RollShopEquipForSlot(int stg, EquipSlot slot)
        {
            ItemRarity minRar = stg >= 6 ? ItemRarity.Mythic : (stg >= 3 ? ItemRarity.Legendary : ItemRarity.Epic);
            ItemRarity maxRar = stg >= 7 ? ItemRarity.Immortal : (stg >= 4 ? ItemRarity.Mythic : ItemRarity.Legendary);
            ItemRarity pickRar = (ItemRarity)UnityEngine.Random.Range((int)minRar, (int)maxRar + 1);
            return MusouDatabase.CreateEquipmentOfRarity(stg, pickRar, isHell: true, allowTalisman: false, forcedSlot: slot, minQuality: 1.04f);
        }

        private static int ComputeEquipJadePrice(EquipItem it)
        {
            int r = (int)it.rarity;
            return 240 + r * 145;
        }

        public static bool TryBuyShopOffer(MusouSaveData d, ShopOffer offer, out string msg)
        {
            if (d == null || offer == null) { msg = "商品无效"; return false; }
            if (offer.soldOut) { msg = "该商品已售罄，可点击左侧刷新货架补货！"; return false; }
            if (offer.payWithJade)
            {
                if (d.spiritJade < offer.soulCost) { msg = $"绯月灵玉不足！需要 {offer.soulCost} 灵玉（当前 {d.spiritJade}）"; return false; }
                d.spiritJade -= offer.soulCost;
            }
            else
            {
                if (d.souls < offer.soulCost) { msg = $"樱魂不足！需要 {offer.soulCost} 樱魂（当前 {d.souls}）"; return false; }
                d.souls -= offer.soulCost;
            }

            offer.soldOut = true;
            switch (offer.kind)
            {
                case ShopOfferKind.ForgeStones:
                    d.forgeStones += offer.amount;
                    msg = $"购买成功！获得强化石 +{offer.amount}！";
                    break;
                case ShopOfferKind.ReforgeDust:
                    d.reforgeDust += offer.amount;
                    msg = $"购买成功！获得洗炼玄砂 +{offer.amount}，快去炼器炉洗 ★S 词条吧！";
                    break;
                case ShopOfferKind.MasteryScrolls:
                    d.masteryScrolls += offer.amount;
                    msg = $"购买成功！获得悟道残卷 +{offer.amount}，可用于转职与突破绝学！";
                    break;
                case ShopOfferKind.WishTickets:
                    d.wishTickets += offer.amount;
                    msg = $"购买成功！获得祈愿符 +{offer.amount}！";
                    break;
                case ShopOfferKind.CaptureGourds:
                    d.captureGourds += offer.amount;
                    msg = $"购买成功！获得【御灵金葫芦 +{offer.amount}】，快去灵兽秘境收服灵宠吧！";
                    break;
                case ShopOfferKind.CultAtkPill:
                    d.cultAtk += offer.amount;
                    msg = "服下赤樱剑意修炼丹！永久攻击修为 +1！";
                    break;
                case ShopOfferKind.CultHpPill:
                    d.cultHp += offer.amount;
                    msg = "服下翡翠长生筑基丹！永久气血修为 +1！";
                    break;
                case ShopOfferKind.Equipment:
                    if (offer.equipPreview != null) { d.inventory.Add(offer.equipPreview); RegisterItemSkinUnlocked(d, offer.equipPreview); }
                    msg = $"购得神装【{offer.title}】，已存入行囊，快去换装强化吧！";
                    break;
                default:
                    msg = "购买成功！";
                    break;
            }
            Save(d);
            return true;
        }
    }
}
