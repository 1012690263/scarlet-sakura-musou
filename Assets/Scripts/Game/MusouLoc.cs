using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Yukine.Game
{
    public enum GameLang
    {
        Zh = 0, // 简体中文
        En = 1, // English
        Ja = 2, // 日本語
    }

    /// <summary>
    /// Real-time 3-Language Localization Engine (简体中文 / English / 日本語) for 《绯樱无双传》:
    /// - Persists choice in PlayerPrefs ("MusouQuest_Lang") so even Title Screen remembers language across sessions.
    /// - Protects Unity rich-text tags (<color=#...>) while translating exact UI strings, dynamic formatted strings,
    ///   equipment prefixes/names, skills, job classes, stages, quests, shop offers, Boss HUD & combat callouts.
    /// </summary>
    public static partial class MusouLoc
    {
        private const string PrefKey = "MusouQuest_Lang";
        private static bool _loaded;
        private static GameLang _lang = GameLang.Zh;

        public static GameLang CurrentLang
        {
            get
            {
                if (!_loaded)
                {
                    _loaded = true;
                    int saved = PlayerPrefs.GetInt(PrefKey, 0);
                    _lang = (saved >= 0 && saved <= 2) ? (GameLang)saved : GameLang.Zh;
                }
                return _lang;
            }
        }

        public static bool IsZh => CurrentLang == GameLang.Zh;
        public static bool IsEn => CurrentLang == GameLang.En;
        public static bool IsJa => CurrentLang == GameLang.Ja;

        public static void SetLanguage(GameLang lang, bool persist = true)
        {
            _loaded = true;
            _lang = lang;
            if (persist)
            {
                PlayerPrefs.SetInt(PrefKey, (int)lang);
                PlayerPrefs.Save();
            }
        }

        public static string GetLangNativeName(GameLang l) => l == GameLang.En ? "English" : (l == GameLang.Ja ? "日本語" : "简体中文");

        public static string[] GetPreferredOsFonts()
        {
            switch (CurrentLang)
            {
                case GameLang.Ja:
                    return new[] { "Yu Gothic UI", "Yu Gothic", "Meiryo", "MS Gothic", "Microsoft YaHei", "Arial" };
                case GameLang.En:
                    return new[] { "Segoe UI", "Microsoft YaHei", "Arial", "Yu Gothic UI" };
                default:
                    return new[] { "Microsoft YaHei", "Yu Gothic UI", "SimHei", "Arial" };
            }
        }

        /// <summary>Shortcut for direct 3-way inline strings.</summary>
        public static string Pick(string zh, string en, string ja) => CurrentLang == GameLang.En ? en : (CurrentLang == GameLang.Ja ? ja : zh);

        /// <summary>Main localization entry point: translates any Chinese UI/combat/system text cleanly into active language.</summary>
        public static string T(string src)
        {
            if (string.IsNullOrEmpty(src) || CurrentLang == GameLang.Zh) return src;
            EnsureBuilt();

            var exact = CurrentLang == GameLang.En ? _exactEn : _exactJa;
            if (exact.TryGetValue(src, out string direct)) return direct;

            // Translate line-by-line while preserving rich-text tags intact!
            string[] lines = src.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = TranslateSegment(lines[i], exact);
            return string.Join("\n", lines);
        }

        private static string TranslateSegment(string line, Dictionary<string, string> exact)
        {
            if (string.IsNullOrEmpty(line)) return line;
            if (exact.TryGetValue(line, out string direct)) return direct;

            // Split around rich-text tags so <color=#...> never gets touched
            var parts = Regex.Split(line, "(<[^>]+>)");
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i];
                if (string.IsNullOrEmpty(p) || (p.StartsWith("<") && p.EndsWith(">"))) continue;
                if (exact.TryGetValue(p, out string dp)) { parts[i] = dp; continue; }
                parts[i] = TranslateDynamicChunk(p);
            }
            return string.Concat(parts);
        }

        private static string TranslateDynamicChunk(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            bool en = CurrentLang == GameLang.En;

            // 0. Pre-regex long-sentence pass (>= 6 chars) so fixed-number sentences match cleanly before numeric regexes!
            var longPairs = en ? _orderedLongEn : _orderedLongJa;
            for (int i = 0; i < longPairs.Length; i++)
            {
                if (s.Contains(longPairs[i].Key))
                    s = s.Replace(longPairs[i].Key, longPairs[i].Value);
            }

            // 1. High-value dynamic structural templates (Regex — carefully ordered longest/most-specific first!)
            if (en)
            {
                s = Regex.Replace(s, @"第\s*(\d+)\s*/\s*(\d+)\s*战", "Battle $1/$2");
                s = Regex.Replace(s, @"第\s*(\d+)\s*~\s*(\d+)\s*关", "Stages $1-$2");
                s = Regex.Replace(s, @"前\s*(\d+)\s*关", "Stages 1-$1");
                s = Regex.Replace(s, @"(\d+)\s*-\s*(\d+)\s*关", "Stages $1-$2");
                s = Regex.Replace(s, @"第\s*(\d+)\s*关", "Stage $1");
                s = Regex.Replace(s, @"第\s*(\d+)\s*-\s*(\d+)\s*层", "Floors $1-$2");
                s = Regex.Replace(s, @"第\s*(\d+)\s*层", "Floor $1");
                s = Regex.Replace(s, @"妖塔\s*(\d+)\s*层", "Tower Floor $1");
                s = Regex.Replace(s, @"第\s*(\d+)\s*劫", "Trial $1");
                s = Regex.Replace(s, @"第\s*(\d+)\s*日", "Day $1");
                s = Regex.Replace(s, @"第\s*(\d+)\s*战", "Battle $1");
                s = Regex.Replace(s, @"第\s*(\d+)\s*区域", "Zone $1");
                s = Regex.Replace(s, @"第\s*(\d+)\s*抽", "Pull #$1");
                s = Regex.Replace(s, @"第\s*(\d+)\s*/\s*(\d+)\s*页", "Page $1 / $2");
                s = Regex.Replace(s, @"第\s*(\d+)\s*轮庆典", "Cycle $1");
                s = Regex.Replace(s, @"第\s*(\d+)\s*轮", "Cycle $1");
                s = Regex.Replace(s, @"\[破界·(\d+)阶\]", "[Ascend +$1]");
                s = Regex.Replace(s, @"(?<![\u4e00-\u9fff])破(\d+)", "A$1");
                s = Regex.Replace(s, @"(?<![\u4e00-\u9fff])战\s+(\d+)", "PWR $1");
                s = Regex.Replace(s, @"(\d+)\s*连击!", "$1 COMBO!");
                s = Regex.Replace(s, @"再(?:抽|祈愿)\s*(\d+)\s*抽必出", "$1 pulls to guaranteed ");
                s = Regex.Replace(s, @"再(?:抽|祈愿)\s*(\d+)\s*抽", "$1 pulls left");
                s = Regex.Replace(s, @"(\d+)\s*抽必出", "Guaranteed in $1");
                s = Regex.Replace(s, @"祈愿\s*(\d+)\s*次", "Wish ×$1");
                s = Regex.Replace(s, @"消耗\s*(\d+)\s*樱魂", "Cost $1 Souls");
                s = Regex.Replace(s, @"消耗\s*(\d+)\s*灵玉", "Cost $1 Jade");
                s = Regex.Replace(s, @"消耗\s*(\d+)\s*洗炼玄砂", "Cost $1 Dust");
                s = Regex.Replace(s, @"再升\s*(\d+)\s*级", "$1 more Lv to ");
                s = Regex.Replace(s, @"(?<!还)剩\s*(\d+)", "$1 left");
                s = Regex.Replace(s, @"共\s*(\d+)\s*件", "$1 total");
                s = Regex.Replace(s, @"(\d+)\s*张祈愿符", "$1 Wish Tickets");
                s = Regex.Replace(s, @"(\d+)\s*绯月灵玉", "$1 Spirit Jade");
                s = Regex.Replace(s, @"(\d+)\s*进化丹", "$1 Evo Essence");
                s = Regex.Replace(s, @"(\d+)\s*颗", "$1 ");
                s = Regex.Replace(s, @"(\d+)\s*名妖鬼", "$1 Yokai");
                s = Regex.Replace(s, @"(\d+)\s*残卷", "$1 Scrolls");
                s = Regex.Replace(s, @"(\d+)\s*卷", "$1 Scr");
                s = Regex.Replace(s, @"(\d+)\s*砂", "$1 Dst");
                s = Regex.Replace(s, @"(\d+)\s*石", "$1 Stn");
                s = Regex.Replace(s, @"(\d+)\s*魂", "$1 Sl");
                s = Regex.Replace(s, @"(\d+)\s*血", "$1 HP");
                s = Regex.Replace(s, @"(\d+)\s*蓝", "$1 MP");
                s = Regex.Replace(s, @"(\d+)\s*抽", "$1 pulls");
                s = Regex.Replace(s, @"(\d+)\s*层", "Floor $1");
                s = Regex.Replace(s, @"(\d+)\s*次", "$1×");
                s = Regex.Replace(s, @"(\d+)\s*张", "$1");
                s = Regex.Replace(s, @"(\d+)\s*件", "$1");
                s = Regex.Replace(s, @"(\d+)\s*秒", "$1s");
                s = Regex.Replace(s, @"(\d+)\s*天", "$1d");
                s = Regex.Replace(s, @"(\d+)\s*段", "$1 hits");
                s = Regex.Replace(s, @"(\d+)\s*条", "$1 lines");
                s = Regex.Replace(s, @"(\d+)\s*级", "Lv.$1");
                s = Regex.Replace(s, @"(\d+)\s*阶", "Tier $1");
                s = Regex.Replace(s, @"([SABCD]+)\s*级", "Rank $1");
            }
            else // Japanese
            {
                s = Regex.Replace(s, @"第\s*(\d+)\s*/\s*(\d+)\s*战", "第$1/$2戦");
                s = Regex.Replace(s, @"第\s*(\d+)\s*~\s*(\d+)\s*关", "第$1~$2関");
                s = Regex.Replace(s, @"前\s*(\d+)\s*关", "第1~$1関");
                s = Regex.Replace(s, @"(\d+)\s*-\s*(\d+)\s*关", "$1-$2関");
                s = Regex.Replace(s, @"第\s*(\d+)\s*关", "第$1関");
                s = Regex.Replace(s, @"第\s*(\d+)\s*-\s*(\d+)\s*层", "第$1-$2層");
                s = Regex.Replace(s, @"第\s*(\d+)\s*层", "第$1層");
                s = Regex.Replace(s, @"妖塔\s*(\d+)\s*层", "妖塔$1層");
                s = Regex.Replace(s, @"第\s*(\d+)\s*劫", "第$1劫");
                s = Regex.Replace(s, @"第\s*(\d+)\s*日", "$1日目");
                s = Regex.Replace(s, @"第\s*(\d+)\s*战", "第$1戦");
                s = Regex.Replace(s, @"第\s*(\d+)\s*区域", "エリア$1");
                s = Regex.Replace(s, @"第\s*(\d+)\s*抽", "$1回目");
                s = Regex.Replace(s, @"第\s*(\d+)\s*/\s*(\d+)\s*页", "$1 / $2 頁");
                s = Regex.Replace(s, @"第\s*(\d+)\s*轮庆典", "第$1周祭典");
                s = Regex.Replace(s, @"第\s*(\d+)\s*轮", "第$1周");
                s = Regex.Replace(s, @"\[破界·(\d+)阶\]", "[破界+$1]");
                s = Regex.Replace(s, @"(?<![\u4e00-\u9fff])战\s+(\d+)", "戦 $1");
                s = Regex.Replace(s, @"(\d+)\s*连击!", "$1 コンボ!");
                s = Regex.Replace(s, @"再(?:抽|祈愿)\s*(\d+)\s*抽必出", "あと$1回で確定：");
                s = Regex.Replace(s, @"再(?:抽|祈愿)\s*(\d+)\s*抽", "あと$1回");
                s = Regex.Replace(s, @"(\d+)\s*抽必出", "$1回で確定");
                s = Regex.Replace(s, @"祈愿\s*(\d+)\s*次", "$1回祈願");
                s = Regex.Replace(s, @"再升\s*(\d+)\s*级", "あとLv.$1で");
                s = Regex.Replace(s, @"(?<!还)剩\s*(\d+)", "残$1");
                s = Regex.Replace(s, @"共\s*(\d+)\s*件", "計$1個");
                s = Regex.Replace(s, @"(\d+)\s*张祈愿符", "祈願符$1枚");
                s = Regex.Replace(s, @"(\d+)\s*绯月灵玉", "緋月霊玉$1");
                s = Regex.Replace(s, @"(\d+)\s*进化丹", "進化丹×$1");
                s = Regex.Replace(s, @"(\d+)\s*颗", "$1個");
                s = Regex.Replace(s, @"(\d+)\s*名妖鬼", "妖鬼$1体");
                s = Regex.Replace(s, @"(\d+)\s*残卷", "$1巻");
                s = Regex.Replace(s, @"(\d+)\s*卷", "$1巻");
                s = Regex.Replace(s, @"(\d+)\s*砂", "$1砂");
                s = Regex.Replace(s, @"(\d+)\s*石", "$1石");
                s = Regex.Replace(s, @"(\d+)\s*魂", "$1魂");
                s = Regex.Replace(s, @"(\d+)\s*血", "$1HP");
                s = Regex.Replace(s, @"(\d+)\s*蓝", "$1MP");
                s = Regex.Replace(s, @"(\d+)\s*抽", "$1回");
                s = Regex.Replace(s, @"(\d+)\s*层", "$1層");
                s = Regex.Replace(s, @"(\d+)\s*张", "$1枚");
                s = Regex.Replace(s, @"(\d+)\s*秒", "$1秒");
                s = Regex.Replace(s, @"(\d+)\s*天", "$1日");
                s = Regex.Replace(s, @"(\d+)\s*件", "$1個");
                s = Regex.Replace(s, @"(\d+)\s*条", "$1枠");
                s = Regex.Replace(s, @"(\d+)\s*级", "Lv.$1");
                s = Regex.Replace(s, @"(\d+)\s*阶", "$1階");
                s = Regex.Replace(s, @"([SABCD]+)\s*级", "ランク$1");
            }

            // 2. Ordered longest-first dictionary replacement (guarantees compound terms match before short tokens!)
            var pairs = en ? _orderedEn : _orderedJa;
            for (int i = 0; i < pairs.Length; i++)
            {
                if (s.Contains(pairs[i].Key))
                    s = s.Replace(pairs[i].Key, pairs[i].Value);
            }
            return s;
        }

        private delegate void LocAdder(string zh, string en, string ja, bool exactOnly = false);

        private static bool _built;
        private static Dictionary<string, string> _exactEn;
        private static Dictionary<string, string> _exactJa;
        private static KeyValuePair<string, string>[] _orderedEn;
        private static KeyValuePair<string, string>[] _orderedJa;
        private static KeyValuePair<string, string>[] _orderedLongEn;
        private static KeyValuePair<string, string>[] _orderedLongJa;

        private static void EnsureBuilt()
        {
            if (_built) return;
            _built = true;
            _exactEn = new Dictionary<string, string>(StringComparer.Ordinal);
            _exactJa = new Dictionary<string, string>(StringComparer.Ordinal);
            var mapEn = new Dictionary<string, string>(StringComparer.Ordinal);
            var mapJa = new Dictionary<string, string>(StringComparer.Ordinal);

            void Add(string zh, string en, string ja, bool exactOnly = false)
            {
                if (!_exactEn.ContainsKey(zh)) _exactEn[zh] = en;
                if (!_exactJa.ContainsKey(zh)) _exactJa[zh] = ja;
                if (!exactOnly)
                {
                    if (!mapEn.ContainsKey(zh)) mapEn[zh] = en;
                    if (!mapJa.ContainsKey(zh)) mapJa[zh] = ja;
                }
            }

            // =========================================================================
            // 1. GAME TITLE, TITLE SCREEN & SAVE SLOTS
            // =========================================================================
            Add("绯樱无双传", "Scarlet Sakura Musou", "緋桜無双伝");
            Add("星见 · 雪音", "Yukine Hoshimi", "星見・雪音");
            Add("星见·雪音", "Yukine Hoshimi", "星見・雪音");
            Add("星见雪音", "Yukine Hoshimi", "星見雪音");
            Add("星见雪音百鬼讨伐录  ·  横版闯关刷装动作 RPG",
                "Yukine Hoshimi Yokai Chronicles · Side-Scrolling Loot ARPG",
                "星見雪音 百鬼討伐録 · 横スクロールハクスラRPG", true);
            Add("星见雪音百鬼讨伐录 · 横版闯关刷装动作 RPG",
                "Yukine Hoshimi Yokai Chronicles · Side-Scrolling Loot ARPG",
                "星見雪音 百鬼討伐録 · 横スクロールハクスラRPG", true);
            Add("▶   继 续 冒 险", "▶  CONTINUE", "▶  冒 険 を 続 け る", true);
            Add("▶   开 始 冒 险", "▶  START GAME", "▶  冒 険 を 始 め る", true);
            Add("选择 / 新建存档（3 档位）", "Saves / New (3 Slots)", "セーブ選択 / 新規 (3枠)", true);
            Add("退 出 游 戏", "QUIT GAME", "ゲーム終了", true);
            Add("退出游戏", "Quit Game", "ゲーム終了");
            Add("点击切换档位 ▸", "Switch Slot ▸", "スロット切替 ▸");
            Add("绯樱档案 · 壹", "Sakura Archive I", "緋桜記録・壱");
            Add("绯樱档案 · 贰", "Sakura Archive II", "緋桜記録・弐");
            Add("绯樱档案 · 叁", "Sakura Archive III", "緋桜記録・参");
            Add("载入", "Load ", "ロード：");
            Add("✦  按 [Enter / 空格] 或点击按钮启程   ·   [A/D] 移动  [W] 二段跳  [J/K/L] 连斩反击  [U/I/O/Q/H] 绝技",
                "✦ Press [Enter/Space] to Start · [A/D] Move [W] Jump [J] Slash [Hold L] Parry [U/I/O/Q/H] Skills",
                "✦ [Enter/Space] で開始 · [A/D]移動 [W]二段跳躍 [J]連斬 [長押しL]見切り [U/I/O/Q/H]奥義", true);
            Add("绯樱无双传  v2.0 典藏版  ·  Unity URP 2D + Spine 实时换装",
                "Scarlet Sakura Musou v2.0 · Unity URP 2D + Live Spine Skins",
                "緋桜無双伝 v2.0 豪華版 · Unity URP 2D + Spine リアルタイム着せ替え", true);
            Add("三档位独立存档管理", "3-Slot Save Archive Manager", "3スロット独立セーブ管理");
            Add("手动保存当前进度", "Save Current Progress", "現在の進行を保存");
            Add("载入此存档", "Load Save", "この記録をロード");
            Add("新建空白档", "Start New Save", "新規セーブ開始");
            Add("备份至此档", "Backup Here", "ここにバックアップ");
            Add("清空此档", "Delete Slot", "スロット削除");
            Add("确认覆盖", "Confirm Overwrite", "上書き確認");
            Add("确认删除", "Confirm Delete", "削除確認");
            Add("当前使用中", "Active Slot", "使用中");
            Add("空存档位", "Empty Slot", "空きスロット");
            Add("关闭", "Close", "閉じる");

            // =========================================================================
            // 2. MAIN TOWN LOBBY, CURRENCIES & TOP/BOTTOM ICON DOCKS
            // =========================================================================
            Add("★ 绯樱祭典城下町 · [A/D] 逛街 · 点击或靠近 NPC 按 [F] 购物/强化/出征 ★",
                "★ Sakura Festival Town · [A/D] Walk · Click or press [F] near NPCs to Shop / Forge / Deploy ★",
                "★ 緋桜祭りの城下町 · [A/D]散策 · NPCをクリックか[F]キーで商店・鍛冶・出陣 ★", true);
            Add("免费新手豪礼", "Starter Gift", "初心者特典");
            Add("限领!", "FREE!", "限定!");
            Add("七日签到", "7-Day Sign", "7日ログイン");
            Add("每日悬赏", "Bounties", "毎日懸賞");
            Add("妖玉祈愿", "Wish Gacha", "妖玉祈願");
            Add("无尽妖塔", "Endless Tower", "無尽妖塔");
            Add("妖鬼图鉴", "Bestiary", "百鬼図鑑");
            Add("系统设置", "Settings", "システム設定");
            Add("行囊炼器", "Bag & Forge", "装備・鍛冶");
            Add("神秘商店", "Mystic Shop", "万宝閣商店");
            Add("灵宠助战", "Spirit Pets", "霊獣仙苑");
            Add("转职技能", "Class & Skills", "転職・絶技");
            Add("法宝阁", "Talismans", "鎮魂法宝閣");
            Add("成就里程", "Milestones", "実績・懸賞");
            Add("出征 · 闯关地图 ▶", "DEPLOY · WORLD MAP ▶", "出陣 · 征伐マップ ▶");
            Add("挑战百鬼关卡 · 爆神装", "Battle Yokai · Loot Mythic Gear", "百鬼を討ち極上神装を獲得");
            Add("✕ 返回主城", "✕ Return Town", "✕ 城下町へ");
            Add("【灵力演武木桩 · 测秒伤 DPS】", "[Training Dummy · Live DPS]", "【演武木人・DPS計測】");
            Add("靠近按 [J/U/I/O/H] 随时试招！", "Test combos [J/U/I/O/H] here!", "近づいて[J/U/I/O/H]で試し斬り！");
            Add("演武测伤", "Dummy DPS", "演武計測");
            Add("秒伤 DPS：", "DPS: ", "秒間DPS：");
            Add("最高暴击：", "Max Crit: ", "最大会心：");
            Add("总伤害：", "Total Dmg: ", "総ダメージ：");
            Add("命中连击：", "Hits: ", "命中数：");
            Add("（停手 4.5 秒自动归零）", "(Resets after 4.5s idle)", "（4.5秒静止でリセット）");

            // NPC Plaques
            Add("【绯樱万宝阁 · 神秘商店】", "[Sakura Emporium · Shop]", "【緋桜万宝閣・神秘商店】");
            Add("狐铃娘", "Korin (Merchant)", "狐鈴娘");
            Add("【烈火炼器坊 · 神兵锻造】", "[Blazing Forge · Smith]", "【烈火鍛冶場・神兵錬成】");
            Add("炎铁师傅", "Master Entetsu", "炎鉄親方");
            Add("【樱花神龛 · 祈愿与灵宠】", "[Sakura Shrine · Wish]", "【桜花神龕・祈願と霊獣】");
            Add("白狐仙翁", "Elder White Fox", "白狐仙翁");
            Add("【征伐营门 · 闯关与妖塔】", "[War Gate · Expeditions]", "【征伐営門・出陣と妖塔】");
            Add("星见副将", "Captain Hoshimi", "星見副将");

            // Currencies & Short Tokens
            Add("绯月灵玉", "Spirit Jade", "緋月霊玉");
            Add("洗炼玄砂", "Reforge Dust", "洗錬玄砂");
            Add("悟道残卷", "Mastery Scroll", "悟道残巻");
            Add("灵宠进化丹", "Evo Essence", "霊獣進化丹");
            Add("御灵金葫芦", "Capture Gourd", "御霊金瓢箪");
            Add("御灵葫芦", "Capture Gourd", "御霊瓢箪");
            Add("祈愿符", "Tickets", "祈願符");
            Add("强化石", "Stones", "強化石");
            Add("樱魂", "Souls", "桜魂");
            Add("灵玉", "Jade", "霊玉");
            Add("玄砂", "Dust", "玄砂");
            Add("残卷", "Scrolls", "残巻");
            Add("经验", "EXP", "経験値");
            Add("天狗雷羽", "Tengu Plume", "天狗雷羽");
            Add("炎狱鬼角", "Oni Horn", "炎獄鬼角");
            Add("苍穹雷核", "Thunder Core", "蒼穹雷核");
            Add("妖皇血玉", "Emperor Ruby", "妖皇血玉");

            // =========================================================================
            // 3. MODAL HEADERS & TAB TITLES
            // =========================================================================
            Add("百鬼征伐 · 闯关大地图", "Yokai Crusade · World Map", "百鬼征伐 · ワールドマップ");
            Add("装备行囊 · +20 无尽炼器 / 升品锻造 / 幻化衣橱", "Gear Bag · +20 Forge / Synthesis / Transmog", "装備行嚢 · +20錬器 / 昇品鍛造 / 幻化衣裳");
            Add("流派转职 · 绝学自由装配 & 樱魂修炼", "Job Classes · Custom Skills & Cultivation", "流派転職 · 絶技編成 & 桜魂修練");
            Add("活动 · 七日樱花庆典签到", "Event · 7-Day Sakura Festival Sign-In", "イベント · 7日間桜祭りログイン");
            Add("绯樱万宝阁 · 狐铃娘神秘商店", "Sakura Emporium · Korin's Mystic Shop", "緋桜万宝閣 · 狐鈴娘の神秘商店");
            Add("灵宠仙苑 · 秘境御灵收服 & 二阶蜕变进化", "Spirit Pet Sanctuary · Capture & Evolution", "霊獣仙苑 · 秘境捕獲 & 二段階進化");
            Add("活动 · 每日悬赏 & 成就里程", "Event · Daily Bounties & Milestones", "イベント · 毎日懸賞 & 討伐実績");
            Add("活动 · 樱花神龛 妖玉祈愿", "Event · Sakura Shrine Wish Gacha", "イベント · 桜花神龕 妖玉祈願");
            Add("挑战 · 无尽妖塔（无限重天试炼）", "Challenge · Endless Demon Tower (∞)", "挑戦 · 無尽妖塔（無限重天試練）");
            Add("镇魂法宝阁（Boss 专属主动法宝）", "Talisman Hall (Boss Signature Relics)", "鎮魂法宝閣（ボス専用発動法宝）");
            Add("百鬼妖录 · 妖鬼图鉴（永久战力加成）", "Yokai Bestiary (Permanent Stat Bonuses)", "百鬼妖録 · 妖怪図鑑（永続戦力強化）");
            Add("系统设置与存档管理", "System Settings & Save Archives", "システム設定・セーブ管理");
            Add("★  神兵行囊 & +20 炼器强化", "★ Bag & +20 Forge", "★ 神兵行嚢 & +20錬器", true);
            Add("✦  无尽升品合成 & Boss 图纸锻造（仙/圣/混沌/鸿蒙）", "✦ Endless Synthesis & Blueprints", "✦ 無尽昇品合成 & 設計図鍛造", true);
            Add("✿  外观幻化衣橱（属性颜值解绑）", "✿ Transmog Wardrobe", "✿ 外観幻化衣裳（見た目自由）", true);
            Add("◆  详细属性拆解面板", "◆ 14-Stat & Passive Sheet", "◆ 14種詳細ステータス解析", true);
            Add("★ 神兵行囊 & +20 炼器强化", "★ Bag & +20 Forge", "★ 神兵行嚢 & +20錬器");
            Add("✦ 无尽升品合成 & Boss 图纸锻造（仙/圣/混沌/鸿蒙）", "✦ Endless Synthesis & Blueprints", "✦ 無尽昇品合成 & 設計図鍛造");
            Add("✿ 外观幻化衣橱（属性颜值解绑）", "✿ Transmog Wardrobe", "✿ 外観幻化衣裳（見た目自由）");
            Add("◆ 详细属性拆解面板", "◆ 14-Stat & Passive Sheet", "◆ 14種詳細ステータス解析");

            // =========================================================================
            // 4. WORLD MAP, 9 STAGES, 3 ACTS, BOSS RUSH & ENDLESS TOWER
            // =========================================================================
            Add("绯樱百鬼录 · 三大妖域九重劫（9 大原生生态关卡）", "Scarlet Yokai Chronicles · 3 Realms, 9 Chapters", "緋桜百鬼録 · 三大妖域九重劫（全9章）");
            Add("第一关", "Stage 1", "第一関");
            Add("第二关", "Stage 2", "第二関");
            Add("第三关", "Stage 3", "第三関");
            Add("第四关", "Stage 4", "第四関");
            Add("第五关", "Stage 5", "第五関");
            Add("第六关", "Stage 6", "第六関");
            Add("第七关", "Stage 7", "第七関");
            Add("第八关", "Stage 8", "第八関");
            Add("第九关", "Stage 9", "第九関");
            Add("妖塔", "Tower ", "妖塔");
            Add("第一幕 · 苇原古都", "Act I · Ancient Capital", "第一幕 · 葦原古都");
            Add("第二幕 · 鬼界深渊", "Act II · Oni Abyss", "第二幕 · 鬼界深淵");
            Add("第三幕 · 妖皇天守", "Act III · Emperor Keep", "第三幕 · 妖皇天守");
            Add("千本鸟居参道", "Crimson Torii Path", "千本鳥居参道");
            Add("城下町飞檐街", "Moonlit Rooftops", "城下町飛檐街");
            Add("月影朱红水廊", "Vermilion Bridge", "月影朱紅水廊");
            Add("枯樱幽冥古井", "Abyssal Crypt Well", "枯桜幽冥古井");
            Add("焦炎鬼火山窟", "Scorching Oni Volcano", "焦炎鬼火山窟");
            Add("苍雪冰封妖祠", "Frozen Aurora Shrine", "蒼雪氷封妖祠");
            Add("雷鸣浮空神殿", "Celestial Thunder Temple", "雷鳴浮空神殿");
            Add("血月天守阁绝顶", "Blood Moon Summit", "血月天守閣絶頂");
            Add("彼岸花妖皇神座", "Higanbana Emperor Throne", "彼岸花妖皇神座");
            Add("百鬼修罗场 · 九大妖王连战", "9-Boss Rush Gauntlet", "百鬼修羅場 · 九大妖王連戦");
            Add("百鬼修罗场", "9-Boss Rush", "百鬼修羅場");
            Add("迎战九大妖王 ▶", "Fight 9 Bosses ▶", "九大妖王へ挑む ▶");
            Add("鸿蒙绝境", "Primordial", "鴻蒙絶境");
            Add("炼狱模式 (高难 · 2×橙装)", "Hell Mode (Hard · 2× Drops)", "煉獄モード (高難度・2倍報酬)");
            Add("普通模式", "Normal Mode", "通常モード");
            Add("出征闯关！ ▶", "DEPLOY! ▶", "出陣する！ ▶");
            Add("请先通关上一关解锁", "Clear Previous Stage First", "前ステージクリアで解放");
            Add("守关 Boss：", "Boss: ", "守護ボス：");
            Add("推荐战力", "Rec. Power", "推奨戦力");
            Add("综合总战力", "Total Power", "総合総戦力");
            Add("综合战力", "Combat Power", "総合戦力");
            Add("总战力", "Power", "総戦力");
            Add("战力充沛", "Power Ready", "戦力充実");
            Add("战力接近", "Close Match", "戦力拮抗");
            Add("战力不足", "Underpowered", "戦力不足");
            Add("妖王极强", "Extreme Threat", "妖王極強");
            Add("考验闪避与弹反", "Dodge & Parry Key!", "回避と見切りが鍵");
            Add("建议先炼器洗词条", "Forge & Reforge First!", "錬器と洗錬を推奨");
            Add("Boss 极其凶险！", "Lethal Boss Ahead!", "ボス極めて危険！");
            Add("【Boss 特性】", "[Boss Traits] ", "【ボス特性】");
            Add("【妖王特性】", "[Overlord Traits] ", "【妖王特性】");
            Add("【爆装掉落】", "[Loot Drops] ", "【ドロップ報酬】");
            Add("护甲减伤", "Armor Mitigation", "装甲軽減");
            Add("妖气重伤(-45%吸血)", "Grievous Wounds (-45% Leech)", "妖気重傷(-45%吸血)");
            Add("炼狱全程妖气重伤(-45%吸血)", "Hell Grievous Wounds (-45% Leech)", "煉獄常時・妖気重傷(-45%吸血)");
            Add("暴走后开启妖气重伤", "Enrage Grievous Wounds", "暴走時・妖気重傷発動");
            Add("◀ 上重天", "◀ Prev 20", "◀ 前の重天");
            Add("下重天 ▶", "Next 20 ▶", "次の重天 ▶");
            Add("通关解锁 ▶", "Clear to Unlock ▶", "突破で解放 ▶");
            Add("★ 已破劫", "★ Cleared", "★ 破劫済");
            Add("可战 · 赠祈愿符", "Open · +1 Ticket", "挑戦可・祈願符");
            Add("可挑战", "Available", "挑戦可能");
            Add("未解锁", "Locked", "未解放");
            Add("登塔迎战", "Ascend Tower", "登塔出陣");
            Add("镇塔妖王：", "Guardian: ", "鎮塔妖王：");

            // Bosses & Monsters
            Add("绯月妖皇 · 鬼神无惨", "Demon Emperor Muzan", "緋月妖皇・鬼神無惨");
            Add("绯樱剑鬼 · 胧月", "Sword Demon Oborozuki", "緋桜剣鬼・朧月");
            Add("雷部大将 · 苍穹雷神", "Thunder General Raijin", "雷部大将・蒼穹雷神");
            Add("雪原冰姬 · 苍月雪女", "Frost Empress Yukionna", "雪原氷姫・蒼月雪女");
            Add("炎狱鬼王 · 酒吞赤童", "Flame Oni Shuten", "炎獄鬼王・酒呑赤童");
            Add("冥渊鬼武者 · 骸炎", "Abyss Warlord Gaien", "冥淵鬼武者・骸炎");
            Add("鬼火天狗 · 雷鸣", "Storm Tengu Raimei", "鬼火天狗・雷鳴");
            Add("绯枪统领 · 红莲", "Crimson Lancer Guren", "緋槍統領・紅蓮");
            Add("赤甲鬼武者 · 影牙", "Crimson Oni Kagekiba", "赤甲鬼武者・影牙");
            Add("赤甲鬼武者影牙", "Oni Kagekiba", "赤甲鬼武者影牙");
            Add("影武者浪人", "Shadow Ronin", "影武者浪人");
            Add("斗笠妖弓", "Strawhat Archer", "編笠妖弓");
            Add("影流妖忍 · 疾风", "Shadow Ninja Hayate", "影流妖忍・疾風");
            Add("妖狐术士 · 玉藻", "Fox Mage Tamamo", "妖狐術士・玉藻");
            Add("爆炎火童 · 赤鬼", "Blaze Bomber Imp", "爆炎火童・赤鬼");
            Add("幽冥镰灵 · 噬魂", "Phantom Reaper", "幽冥鎌霊・噬魂");

            // =========================================================================
            // 5. JOB CLASSES, 12 SKILLS, CULTIVATION & TALISMANS
            // =========================================================================
            Add("绯樱剑姬", "Sakura Blade", "緋桜剣姫");
            Add("九霄雷刃", "Thunder Edge", "九霄雷刃");
            Add("幽冥鬼斩", "Blood Shura", "幽冥鬼斬");
            Add("樱舞宗师 · 初始流派", "Starter Class · Aerial Combo", "桜舞宗師・初期流派");
            Add("苍雷剑豪 · 转职流派", "Adv. Class · Lightning Crit", "蒼雷剣豪・転職流派");
            Add("血月修罗 · 转职流派", "Adv. Class · Crimson Leech", "血月修羅・転職流派");
            Add("★ 当前流派", "★ ACTIVE", "★ 現在の流派");
            Add("✓ 已解锁", "✓ UNLOCKED", "✓ 解放済");
            Add("未转职", "Locked", "未転職");
            Add("装配中", "Equipped", "装備中");
            Add("绝学自由混搭装配（点击图标任意替换 [U][I][O][H] 技能 · 槽位等级全流派通用！）",
                "Mix & Match 12 Skills across [U][I][O][H] (Slot Levels carry over all classes!)",
                "絶技自由編成（アイコンで [U][I][O][H] 切替・スロットLvは全流派共通！）", true);
            Add("绝学自由混搭配（点击图标任意替换 [U][I][O][H] 技能 · 槽位等级全流派通用！）",
                "Mix & Match 12 Skills across [U][I][O][H] (Slot Levels carry over all classes!)",
                "絶技自由編成（アイコンで [U][I][O][H] 切替・スロットLvは全流派共通！）", true);
            Add("当前激活", "ACTIVE", "発動中");
            Add("绝学", "Skill", "絶技");
            Add("奥义", "Ult", "奥義");
            Add("绯樱", "Sakura", "緋桜");
            Add("雷刃", "Thunder", "雷刃");
            Add("锁", "LK", "錠", true);
            Add("樱魂修炼（永久增幅基础属性）", "Soul Cultivation (Permanent Stats)", "桜魂修練（基礎能力を永続強化）");
            Add("剑意淬魂", "Blade Spirit", "剣意淬魂");
            Add("古樱护体", "Sakura Vitality", "古桜護体");
            Add("残月破绽", "Crescent Focus", "残月破綻");
            Add("灵脉引泉", "Spirit Flow", "霊脈引泉");
            Add("绯樱升龙斩", "Sakura Rising", "緋桜昇龍斬");
            Add("烈樱火魔闪", "Blaze Dash", "烈桜火魔閃");
            Add("千本樱刃雨", "Sakura Rain", "千本桜刃雨");
            Add("绯月无双爆", "Sakura Musou", "緋月無双爆");
            Add("苍雷瞬狱闪", "Thunder Blink", "蒼雷瞬獄閃");
            Add("九天雷龙坠", "Thunder Drop", "九天雷龍墜");
            Add("万雷天牢阵", "Thunder Cage", "万雷天牢陣");
            Add("天罚雷神降", "Thunder God", "天罰雷神降");
            Add("血月旋风斩", "Blood Vortex", "血月旋風斬");
            Add("修罗碎地波", "Shura Tremor", "修羅砕地波");
            Add("彼岸万剑狱", "Higan Blades", "彼岸万剣獄");
            Add("血月修罗狱", "Shura Domain", "血月修羅獄");
            Add("净魂樱铃", "Sakura Bell", "浄魂桜鈴");
            Add("雷鸣天狗扇", "Tengu Fan", "雷鳴天狗扇");
            Add("冥渊镇魂钟", "Abyssal Gong", "冥淵鎮魂鐘");
            Add("绯月妖葫芦", "Crimson Gourd", "緋月妖瓢箪");
            Add("突破", "Upgrade", "突破");
            Add("修炼", "Train", "修練");
            Add("满阶 ✓", "MAX ✓", "最大 ✓");
            Add("极境 ✓", "MAX ✓", "極境 ✓");

            // =========================================================================
            // 6. GEAR RARITIES, 13 SUB-STATS, 12 PASSIVES, 14-STAT SHEET & FORGE
            // =========================================================================
            Add("鸿蒙", "Primordial", "鴻蒙");
            Add("混沌", "Chaos", "混沌");
            Add("圣器", "Divine", "聖器");
            Add("仙器", "Immortal", "仙器");
            Add("神器", "Mythic", "神器");
            Add("史诗", "Legendary", "史詩");
            Add("秘宝", "Epic", "秘宝");
            Add("精良", "Rare", "精良");
            Add("凡品", "Common", "凡品");
            Add("全部", "All", "全て");
            Add("太刀武器", "Katana", "太刀武器");
            Add("羽织防具", "Armor", "羽織防具");
            Add("妖力饰品", "Accessory", "妖力飾品");
            Add("主动法宝", "Talisman", "発動法宝");
            Add("太刀", "Blade", "太刀");
            Add("羽织", "Armor", "羽織");
            Add("饰品", "Charm", "飾品");
            Add("法宝", "Relic", "法宝");
            Add("已穿戴", "Equipped", "装備中");
            Add("已穿", "EQ", "装");
            Add("穿戴此装备", "Equip Gear", "この装備を着装");
            Add("锁定防误熔", "Lock Gear", "誤熔錬ロック");
            Add("解锁防误熔", "Unlock Gear", "ロック解除");
            Add("炼器强化", "Enhance", "錬器強化");
            Add("已达上限", "Max Enhanced", "強化上限");
            Add("上一页", "Prev", "前頁");
            Add("下一页", "Next", "次頁");
            Add("一键智能熔炼多余低阶装（产出强化石 + 洗炼玄砂！）",
                "Smart Smelt Low Gear (Yields Stones + Reforge Dust!)",
                "不要な低階装備を一括熔錬（強化石＋洗錬玄砂を獲得！）", true);
            Add("随机副词条", "Sub-Stats", "ランダム副詞条");
            Add("点击锁保底重铸", "Lock Lines to Keep", "ロックで保持洗錬");
            Add("重铸", "Roll", "洗錬");
            Add("已锁", "Locked", "固定済", true);
            Add("已锁定", "Locked", "固定済");
            Add("锁定", "Lock", "固定", true);
            Add("传奇神通", "Legendary Passive", "伝説神通");
            Add("洗神通", "Reroll", "神通洗錬");
            Add("妖玉宝石槽", "Jade Socket", "妖玉宝石枠");
            Add("赤炎玉", "Ruby", "赤炎玉");
            Add("翠灵玉", "Emerald", "翠霊玉");
            Add("紫电玉", "Amethyst", "紫電玉");
            Add("玄冰玉", "Sapphire", "玄氷玉");
            Add("攻 +18/级", "ATK +18/Lv", "攻 +18/Lv");
            Add("血 +95/级", "HP +95/Lv", "HP +95/Lv");
            Add("暴 +3%/级", "Crit +3%/Lv", "会心 +3%/Lv");
            Add("回蓝 +1/级", "MP/s +1/Lv", "MP回復 +1/Lv");
            Add("/级", "/Lv", "/Lv");
            Add("回蓝", "MP/s", "MP回復");

            // 13 Sub-Stats
            Add("攻击增幅", "ATK %", "攻撃増幅");
            Add("气血增幅", "HP %", "気血増幅");
            Add("护甲防御", "Armor DEF", "装甲防御");
            Add("会心暴击", "Crit Rate", "会心率");
            Add("暴击伤害", "Crit DMG", "会心ダメ");
            Add("破甲穿透", "Armor Pen", "破甲貫通");
            Add("绝学增伤", "Skill DMG", "絶技増傷");
            Add("神速冷却", "Skill CDR", "神速冷却");
            Add("饮血续航", "Lifesteal", "吸血続航");
            Add("身法闪避", "Dodge %", "身法回避");
            Add("碎盾破韧", "Stagger+", "破靭効率");
            Add("终伤增幅", "Final DMG", "最終増傷");
            Add("聚灵福缘", "Soul Luck", "聚霊福縁");

            // 12 Legendary Passives
            Add("太虚回响", "Primordial Echo", "太虚回響");
            Add("幻影流光", "Phantom Dodge", "幻影流光");
            Add("绝命斩杀", "Executioner", "絶命斬殺");
            Add("红莲业火", "Crimson Burn", "紅蓮業火");
            Add("极寒霜印", "Frostbite", "極寒霜印");
            Add("碎岳破盾", "Shield Breaker", "砕岳破盾");
            Add("修罗狂战", "Shura Berserk", "修羅狂戦");
            Add("雷殛", "Thunderbolt", "雷撃");
            Add("嗜血", "Bloodthirst", "嗜血");
            Add("疾风", "Gale Haste", "疾風");
            Add("狂怒", "Fury Surge", "狂怒");
            Add("樱爆", "Sakura Nova", "桜爆");

            // 14-Stat Sheet Headers
            Add("14 项全维战斗属性", "14 Combat Attributes", "14種全戦闘ステータス");
            Add("基础攻防与生存面板", "Core Offense & Defense", "基礎攻防・生存能力");
            Add("爆发、破甲与终伤输出", "Crit, Armor Pen & Damage", "爆発・破甲・最終出力");
            Add("福缘羁绊 & 当前激活传奇神通", "Luck, Sets & Active Passives", "福縁・セット & 発動中神通");
            Add("总攻击力（含装备/副词条%）", "Total ATK (Gear & Sub%)", "総攻撃力（装備・副詞条込）");
            Add("总护甲防御（减伤上限 60%）", "Total Armor DEF (Max 60%)", "総装甲防御（軽減上限60%）");
            Add("生命上限（含套装/修罗加成）", "Max HP (Set & Class)", "最大HP（セット・流派込）");
            Add("灵力上限 / 每秒回蓝", "Max MP / MP Regen", "最大MP / 毎秒回復");
            Add("身法闪避率（上限 42%）", "Dodge Rate (Max 42%)", "身法回避率（上限42%）");
            Add("全攻击吸血续航", "Omni Lifesteal", "全攻撃吸血");
            Add("灵宠 + 图鉴 + 修炼攻击", "Pet + Codex + Cult ATK", "霊獣＋図鑑＋修練攻撃");
            Add("会心暴击率（上限 95%）", "Crit Rate (Max 95%)", "会心率（上限95%）");
            Add("暴击伤害倍率", "Crit DMG Multiplier", "会心ダメージ倍率");
            Add("破甲穿透（无视 Boss 护甲）", "Armor Pen (Ignores Boss DEF)", "破甲貫通（ボス装甲無視）");
            Add("主动绝学增伤倍率", "Active Skill DMG Mult", "発動絶技ダメ倍率");
            Add("最终伤害总倍率", "Final DMG Multiplier", "最終ダメージ総倍率");
            Add("Boss 破防削韧效率", "Boss Stagger Efficiency", "ボス破靭削り効率");
            Add("技能冷却缩减（上限 62%）", "Skill CDR (Max 62%)", "スキル冷却短縮（上限62%）");
            Add("攻击力", "ATK", "攻撃力");
            Add("生命上限", "Max HP", "最大HP");
            Add("暴击率", "Crit Rate", "会心率");
            Add("回蓝速度", "MP Regen", "MP回復");
            Add("激活神通", "Active Passive", "発動神通");

            // =========================================================================
            // 7. GACHA, SHOP, SIGN-IN, BOUNTIES, PETS & SETTINGS
            // =========================================================================
            Add("樱花狐火神龛 · 妖玉祈愿神坛", "Sakura Foxfire Shrine · Wish Altar", "桜花狐火神龕 · 妖玉祈願祭壇");
            Add("★  祈愿保底与统计  ★", "★ Pity & Wish Stats ★", "★ 祈願天井・統計 ★");
            Add("红品神器 · 大保底进度", "Mythic Hard Pity", "神器・大天井進捗");
            Add("紫品秘宝以上 · 小保底", "Epic+ Pity", "秘宝以上・小天井");
            Add("历史累计祈愿：", "Lifetime Wishes: ", "累計祈願回数：");
            Add("当前祈愿符：", "Wish Tickets: ", "所持祈願符：");
            Add("祈愿记录", "History", "祈願履歴");
            Add("概率公示", "Drop Rates", "確率詳細");
            Add("★  终极红品神器一览  ★", "★ Featured Mythic Relic ★", "★ 注目レッド神器 ★");
            Add("十连必出秘宝+", "10x Epic+ Guar.", "10連秘宝以上確定");
            Add("祈愿符不足 · 绯月灵玉补差确认", "Use Spirit Jade for Missing Tickets?", "祈願符不足・緋月霊玉で補充確認");
            Add("取消", "Cancel", "キャンセル");
            Add("确认补", "Confirm +", "確認・補充 ");
            Add("并祈愿 ▶", " & Wish ▶", " で祈願 ▶");
            Add("跳过动画 ▶▶", "Skip ▶▶", "スキップ ▶▶");

            // Shop
            Add("★  绯樱万宝阁 · 掌柜狐铃娘  ★", "★ Sakura Emporium · Korin ★", "★ 緋桜万宝閣・女将 狐鈴娘 ★");
            Add("日用耗樱魂 / 稀世耗灵玉！", "Daily: Souls / Rare: Spirit Jade!", "日用品は桜魂 / 稀世品は霊玉！");
            Add("立即购买", "Buy Now", "購入する");
            Add("樱魂不足", "Need Souls", "桜魂不足");
            Add("灵玉不足", "Need Jade", "霊玉不足");
            Add("已售罄", "SOLD OUT", "売切");
            Add("樱魂日用", "Souls Deal", "桜魂日用");
            Add("词条燃料", "Affix Fuel", "洗錬燃料");
            Add("御灵必备", "Pet Catch", "御霊必須");
            Add("灵玉特惠", "Jade Deal", "霊玉特価");
            Add("武道珍品", "Class Rare", "武道珍品");
            Add("镇店灵宝", "Featured", "目玉霊宝");
            Add("掌柜力荐", "Top Pick", "店長推薦");
            Add("秘银强化石礼袋", "Mithril Stone Pouch", "秘銀強化石袋");
            Add("洗炼玄砂炼金匣", "Reforge Dust Vial Box", "洗錬玄砂錬金箱");
            Add("狐火祈愿灵符", "Foxfire Wish Tickets", "狐火祈願霊符");
            Add("星见悟道残卷", "Hoshimi Mastery Scrolls", "星見悟道残巻");
            Add("今日免费刷新货架", "Free Daily Restock", "本日無料更新");
            Add("刷新全部货架", "Restock Shop", "商品棚を更新");

            // Settings & Language
            Add("视听音量 · 剧情回放 & 存档操作", "Language · Audio · Story & Saves", "言語・音量・物語回想・セーブ");
            Add("游戏语言 / Language / 言語", "Language / 游戏语言 / 言語", "言語設定 / Language / 游戏语言");
            Add("背景音乐 (BGM · 分区主题旋律)", "Music (BGM · Biome Themes)", "BGM音量（エリア別テーマ曲）");
            Add("战斗音效 (SFX · 刀光与技能)", "Sound FX (SFX · Combat & Skills)", "SE音量（斬撃・スキル効果音）");
            Add("总声音：", "Master Audio: ", "全体音声：");
            Add("开启 ✓", "ON ✓", "オン ✓");
            Add("已静音", "MUTED", "ミュート");
            Add("显示：", "Display: ", "画面表示：");
            Add("全屏", "Fullscreen", "フルスクリーン", true);
            Add("窗口", "Windowed", "ウィンドウ", true);
            Add("✿  剧情回放卷轴（随时重温主线序章与凯旋大结局）", "✿ Story Replay Scroll (Prologue & Finale)", "✿ 物語回想巻物（序章・終章をいつでも再生）", true);
            Add("回看【序章 · 血月初现】", "Replay Prologue", "【序章・血月初現】回想");
            Add("回看【终章 · 樱海凯旋】", "Replay Finale", "【終章・桜海凱旋】回想");
            Add("★  三档位存档管理（手动存 / 备份 / 切换 / 新建）", "★ 3-Slot Save Archive Manager", "★ 3スロットセーブ管理（保存・切替・新規）");
            Add("立即保存至当前", "Quick Save to ", "今すぐ保存：");
            Add("保存并返回标题封面", "Save & Title Screen", "保存してタイトルへ");
            Add("自定义战斗按键映射（点击右侧键位 → 按下新按键即可改键！）",
                "Custom Keybindings (Click a key → Press any new key to rebind!)",
                "戦闘キー設定（右のキーをクリック → 新しいキーを押して変更！）", true);
            Add("一键恢复全部默认按键（J / U / I / O / Q / H / L / Shift / E / C）",
                "Reset All Default Keys (J / U / I / O / Q / H / L / Shift / E / C)",
                "デフォルトキーに一括復元（J/U/I/O/Q/H/L/Shift/E/C）", true);
            Add("普攻 / 空连 / 下劈", "Attack / Air / Plunge", "通常斬・空連・兜割");
            Add("主动绝学槽 1 [U]", "Active Skill 1 [U]", "発動絶技 1 [U]");
            Add("主动绝学槽 2 [I]", "Active Skill 2 [I]", "発動絶技 2 [I]");
            Add("主动绝学槽 3 [O]", "Active Skill 3 [O]", "発動絶技 3 [O]");
            Add("主动法宝大招 [Q]", "Boss Talisman [Q]", "鎮魂法宝 [Q]");
            Add("无双奥义觉醒 [H]", "Musou Ultimate [H]", "無双奥義 [H]");
            Add("见切架势 [L]", "Parry Stance [L]", "見切り構え [L]");
            Add("瞬步闪避 [Shift]", "Shadow Dash [Shift]", "瞬歩回避 [Shift]");
            Add("回复生命葫芦 [E]", "Heal Flask [E]", "回復瓢箪 [E]");
            Add("御灵金葫芦 [C]", "Capture Gourd [C]", "御霊瓢箪 [C]");
            Add("请按新键...", "Press key...", "キー入力...");

            // Quests & Sign-In
            Add("每日悬赏令", "Daily Bounties", "毎日懸賞令");
            Add("百鬼讨伐成就里程碑", "Yokai Crusade Milestones", "百鬼討伐・実績マイルストーン");
            Add("立即领取!", "Claim!", "受け取る!");
            Add("进行中", "Active", "進行中");
            Add("✓ 已领取", "✓ Claimed", "✓ 受取済");
            Add("✓ 已签领", "✓ Signed", "✓ 受取済");
            Add("★ 今日可签领！", "★ Claim Today!", "★ 本日受取可!");
            Add("明日 00:00 可领", "Tomorrow 00:00", "明日 00:00 解放");

            // =========================================================================
            // 8. IN-STAGE COMBAT HUD, PAUSE, VICTORY & FLOATING COMBAT TEXT
            // =========================================================================
            Add("暂停 / 回主城 [Esc]", "Pause / Town [Esc]", "一時停止 / 帰還 [Esc]");
            Add("闯关暂停", "PAUSED", "一時停止");
            Add("继续战斗 [Esc]", "Resume Combat [Esc]", "戦闘を再開 [Esc]");
            Add("重新挑战本关", "Restart Stage", "ステージをやり直す");
            Add("撤回樱花主城（保留已捡装备）", "Return to Town (Keep Loot)", "城下町へ撤退（戦利品保持）");
            Add("★  通关大捷 · 百鬼伏诛！  ★", "★  VICTORY · YOKAI VANQUISHED!  ★", "★  討伐大捷・百鬼伏誅！  ★");
            Add("败退主城 · 强化再战！", "DEFEATED · FORGE & RETURN!", "撤退・強化して再戦！");
            Add("返回樱花主城（换装/活动）", "Return to Town", "桜花城下町へ戻る");
            Add("再刷一遍本关！", "Replay Stage", "もう一度挑戦");
            Add("直接挑战下一关 ▶", "Next Stage ▶", "次の関へ挑む ▶");
            Add("继续登塔", "Next Floor", "次の層へ");
            Add("见切架势", "Parry Stance", "見切り構え");
            Add("回血瓶", "Heal Flask", "回復瓢箪");
            Add("满怒!", "READY!", "満怒!");
            Add("区域", "Zone ", "エリア ");
            Add("护盾韧性", "Stagger Shield", "護盾靭性");
            Add("（见切/技能可破防）", " (Parry/Skills Break)", "（見切り・絶技で破防）");
            Add("★ 护盾碎裂！眩晕倒计时", "★ GUARD BROKEN! Stun ", "★ 破防気絶！残り ");
            Add("★ 破防眩晕", "★ BROKEN", "★ 破防気絶");
            Add("破甲75% 全伤×1.55！", "-75% Armor · DMG ×1.55!", "破甲75% 全ダメ×1.55!");
            Add("妖气暴走", "ENRAGED", "妖気暴走");
            Add("守关 Boss", "Stage Boss", "守護ボス");
            Add("炼狱 Boss", "Hell Boss", "煉獄ボス");
            Add("镇塔妖王", "Tower Boss", "鎮塔妖王");
            Add("移动", "Move", "移動");
            Add("二段跳", "Double Jump", "二段跳躍");
            Add("连斩/空连", "Slash/Air", "連斬/空連");
            Add("坠地重劈", "Plunge", "兜割り");
            Add("长按", "Hold ", "長押し ");
            Add("冷却", "CD ", "冷却");
            Add("瞬步", "Dash", "瞬歩");
            Add("GO ▶ 前进", "GO ▶ ADVANCE", "GO ▶ 前進");
            Add("清空当前区域妖鬼继续前进！", "Defeat all Yokai in this zone to advance!", "このエリアの妖鬼を一掃して進め！");
            Add("击破守关 Boss 赢取满屏爆装！", "Defeat the Stage Boss for Mythic Loot!", "守護ボスを撃破して極上神装を奪え！");
            Add("★ 完美见切！重破护盾 +24无双 ★", "★ PERFECT PARRY! +24 Musou ★", "★ 完璧見切り！大破防 +24無双 ★");
            Add("★ 见切反弹!! ★", "★ PARRY REFLECT!! ★", "★ 見切り弾き返し!! ★");
            Add("✦ 幻影闪避 · 反斩! ✦", "✦ PHANTOM COUNTER! ✦", "✦ 幻影回避・反斬! ✦");
            Add("✦ 身法闪避! ✦", "✦ DODGE! ✦", "✦ 身法回避! ✦");
            Add("✦ 太虚回响 · 冷却刷新! ✦", "✦ ECHO · CD RESET! ✦", "✦ 太虚回響・冷却刷新! ✦");
            Add("❄ 霜冻易伤!", "❄ CHILLED +20%!", "❄ 霜凍・被ダメ+20%!");
            Add("业火", "Burn", "業火", true);
            Add("暴击", "CRIT", "会心", true);
            Add("斩杀", "EXEC", "斬殺", true);
            Add("破防", "BREAK", "破防", true);
            Add("格挡", "BLOCK", "防御", true);
            Add("嗜血", "LEECH", "吸血", true);
            Add("升级！", "LEVEL UP! ", "レベルアップ！");
            Add("秘宝补给！", "Treasure! ", "秘宝補給！");
            Add("居合突进!", "Iai Dash!", "居合突進!");
            Add("三连散射!", "Tri-Shot!", "三連散射!");
            Add("残心格挡!", "Guard!", "残心防御!");
            Add("★ 破防击溃！", "★ GUARD CRUSH!", "★ 破防撃破！");
            Add("战力", "PWR", "戦力");
            Add("攻+", "ATK+", "攻+");
            Add("防+", "DEF+", "防+");
            Add("血+", "HP+", "血+");
            Add("暴+", "CRIT+", "暴+");
            Add("蓝+", "MP+", "藍+");
            Add("护甲", "Armor", "装甲");
            Add("炼器", "Forge", "錬器");
            Add("上限", "Cap", "上限");
            Add("当前", "Now", "現在");
            Add("推荐", "Rec", "推奨");
            Add("进度：", "Progress: ", "進行度：");
            Add("需通关", "Requires ", "要クリア：");
            Add("转职", "Unlock ", "転職");
            Add("伤)", " DMG)", "軽減)");
            Add("未激活", "Inactive", "未発動");
            Add("聚灵福缘（樱魂/经验获取）：", "Soul Luck (Souls/EXP): ", "聚霊福縁（桜魂・経験値）：");
            Add("当前 2 件套羁绊：", "Active 2pc Set: ", "2点部位セット：");
            Add("未镶嵌", "Empty", "未装着");
            Add("已嵌", "Socketed", "装着済");
            Add("满Lv.5", "MAX Lv.5", "最大Lv.5");
            Add("无传奇神通", "No Passive", "神通なし");

            // Weapon/Armor/Item Prefixes & Names
            Add("鸿蒙·", "Primordial ", "鴻蒙・");
            Add("混沌·", "Chaos ", "混沌・");
            Add("圣陨·", "Divine ", "聖隕・");
            Add("仙铸·", "Immortal ", "仙鋳・");
            Add("绝世·", "Mythic ", "絶世・");
            Add("妖斩·", "Legendary ", "妖斬・");
            Add("秘炼·", "Epic ", "秘錬・");
            Add("精锻·", "Rare ", "精鍛・");
            Add("创世太虚剑", "Genesis Blade", "創世太虚剣");
            Add("冥渊吞天刃", "Abyssal Devourer", "冥淵呑天刃");
            Add("九曜天照刃", "Amaterasu Edge", "九曜天照刃");
            Add("青霄落樱剑", "Azure Sakura", "青霄落桜剣");
            Add("星见神刀·残月", "Crescent Katana", "星見神刀・残月");
            Add("霓虹苍雷光刃", "Neon Thunderblade", "ネオン蒼雷光刃");
            Add("猩红妖刀·村正", "Muramasa Crimson", "猩紅妖刀・村正");
            Add("寒霜樱影太刀", "Frost Sakura Blade", "寒霜桜影太刀");
            Add("星见初心太刀", "Novice Katana", "星見初心太刀");
            Add("星见制式打刀", "Dojo Uchigatana", "星見制式打刀");
            Add("星穹无极神装", "Astral Sovereign", "星穹無極神装");
            Add("冥渊太虚战袍", "Void War Robe", "冥淵太虚戦袍");
            Add("炽阳天照圣铠", "Solar Paladin Mail", "熾陽天照聖鎧");
            Add("九天青霓仙衣", "Celestial Kimono", "九天青霓仙衣");
            Add("白金绯月圣铠", "Platinum Aegis", "白金緋月聖鎧");
            Add("苍月机能战衣", "Cyber Suit", "蒼月機能戦衣");
            Add("暗夜哥特灵装", "Gothic Dress", "暗夜ゴシック装");
            Add("绯樱祭礼和服", "Sakura Kimono", "緋桜祭礼着物");
            Add("绯樱见习羽织", "Novice Haori", "緋桜見習羽織");
            Add("星见见习羽织", "Academy Uniform", "星見見習羽織");
            Add("无极创世圣珠", "Genesis Orb", "無極創世聖珠");
            Add("虚空魔核灵印", "Void Core Seal", "虚空魔核霊印");
            Add("日冕圣光神印", "Solar Crest", "日冕聖光神印");
            Add("太清青霄仙佩", "Immortal Jade", "太清青霄仙佩");
            Add("绯月妖核灵佩", "Blood Moon Core", "緋月妖核霊佩");
            Add("碎岳赤金战印", "Titan Gold Seal", "砕岳赤金戦印");
            Add("千年古樱魂玉", "Ancient Sakura Orb", "千年古桜魂玉");
            Add("疾风灵羽坠饰", "Gale Feather Charm", "疾風霊羽飾");
            Add("翡翠樱纹勾玉", "Emerald Magatama", "翡翠桜紋勾玉");
            Add("青铜镜花玉佩", "Bronze Mirror Jade", "青銅鏡花玉佩");

            // Pets
            Add("炎尾小狐", "Ember Fox", "炎尾小狐");
            Add("九尾天狐 · 绯炎", "Nine-Tail Celestial Fox", "九尾天狐・緋炎");
            Add("樱露小灵", "Sakura Sprite", "桜露小霊");
            Add("花神樱灵 · 辉夜", "Sakura Goddess Kaguya", "花神桜霊・輝夜");
            Add("雷羽小鸮", "Thunder Owl", "雷羽小梟");
            Add("苍穹雷隼 · 迦楼罗", "Storm Falcon Garuda", "蒼穹雷隼・迦楼羅");

            // =========================================================================
            // 9. COMPLETE SENTENCE / DESCRIPTION TRANSLATIONS (ZERO LEAKED HANZI IN EN/JA!)
            // =========================================================================
            // Class Passives & Action Labels
            Add("【流派被动 · 樱舞连心】", "[Class Passive · Sakura Harmony]", "【流派パッシブ・桜舞連心】");
            Add("所有主动技能伤害 +15% · 灵力上限 +15 · 轻灵多段空中连斩！",
                "Active Skill DMG +15% · Max MP +15 · Agile multi-hit aerial combos!",
                "全発動絶技ダメージ+15% · 最大MP+15 · 軽やかな空中多段連斬！");
            Add("【流派被动 · 雷鸣神速】", "[Class Passive · Storm Reflex]", "【流派パッシブ・雷鳴神速】");
            Add("暴击率 +12% · 全技能冷却缩短 15% · 瞬移突进与高额天雷破防！",
                "Crit Rate +12% · Skill CDR -15% · Blink strikes & heavy thunder guard-break!",
                "会心率+12% · 全スキル冷却-15% · 瞬移突進と強力な天雷破防！");
            Add("【流派被动 · 修罗血誓】", "[Class Passive · Shura Blood Oath]", "【流派パッシブ・修羅血誓】");
            Add("生命上限 +20% · 暴击伤害 +35% · 全技能命中自带 8% 强力吸血！",
                "Max HP +20% · Crit DMG +35% · All skills grant 8% omni lifesteal!",
                "最大HP+20% · 会心ダメ+35% · 全絶技命中で8%強力吸血！");
            Add("一键重配", "Equip Preset ", "一括編成 ");
            Add("4 绝学", "4 Skills", "4絶技");
            Add("自由切换至", "Switch to ", "流派切替：");
            Add("并装配全套绝学 ▶", " & Equip All Skills ▶", " ＆全絶技装備 ▶");
            Add("无双满怒 100% 释放  ·  点击左侧图标可自由替换流派奥义！",
                "Cast at 100% Musou · Click left icons to swap Class Ultimates!",
                "無双100%で発動 · 左のアイコンで流派奥義を自由切替！");
            Add("点击左侧图标随时换技！", "Click left icons to swap!", "左アイコンでいつでも技切替！");
            Add("基础冷却", "Base CD", "基礎冷却");
            Add("耗蓝", "MP", "消費MP");
            Add("每阶永久攻击", "Perm ATK / Lv", "永続攻撃");
            Add("每阶永久生命", "Perm HP / Lv", "永続HP");
            Add("每阶永久暴击", "Perm Crit / Lv", "永続会心");
            Add("每阶永久回蓝", "Perm MP/s / Lv", "永続MP回復");
            Add("或炼狱/妖塔8层", " or Hell / Tower F8", " または煉獄/妖塔8層");

            // 12 Skill Descriptions
            Add("腾空旋转挑飞妖群并连斩多段，空中可接连招！升级提升段数与爆发伤害。",
                "Launch upward spinning through foes; chains cleanly into air combos.",
                "宙へ飛び上がり妖群を斬り上げる多段連斬。空中コンボへ連携可能！");
            Add("化作无敌绯影向前高速穿梭连斩 4 刀并留落樱爆痕（造梦火魔斩手感）！",
                "Become an invulnerable crimson blur slashing 4× with exploding sakura trails!",
                "無敵の緋影となり前方へ高速4連斬！桜の爆痕を残す突進奥義！");
            Add("向前方倾泻漫天穿透落樱剑气清屏！等级越高剑气数量越多、范围越广。",
                "Unleash a screen-clearing storm of piercing sakura sword waves!",
                "前方へ貫通する桜剣気の嵐を放ち画面を一掃する広範囲絶技！");
            Add("无双满 100% 释放！爆发绯金气场 8.5 秒：攻 +50%、暴 +25%、耗蓝减半！",
                "At 100% Musou: ignite 8.5s aura (+50% ATK, +25% Crit, -50% MP cost)!",
                "無双100%発動！8.5秒間、攻撃+50%・会心+25%・消費MP半減！");
            Add("化作青雷瞬移至最近妖鬼身后斩出十字雷光劈，高额破防韧性并短暂无敌！",
                "Blink behind the nearest foe with a lightning X-slash; high guard-break!",
                "蒼雷と化し敵背後へ瞬移し十字雷光斬！高破防＆短時間無敵！");
            Add("跃空引青雷重砸大地，向左右炸裂双道穿透雷龙波并大幅削碎 Boss 护盾！",
                "Leap & slam twin piercing thunder dragon waves; shreds Boss shields!",
                "跳躍から天雷を叩きつけ左右へ貫通雷龍波！ボス護盾を大幅粉砕！");
            Add("锁定全场妖鬼连续降下 6 道九天青雷天柱，大范围感电重创并狂削破防条！",
                "Call down 6 heavenly lightning pillars across the arena; massive AoE break!",
                "場内の全妖鬼へ6条の蒼雷天柱を連続降下させ広範囲感電＆破防！");
            Add("无双满怒化身【苍雷剑神】9 秒：攻+45%、暴+35%，每 0.85 秒自动降天雷轰杀周围敌人！",
                "Transform into Thunder God for 9s: +45% ATK, +35% Crit, auto-lightning strikes!",
                "9秒間【蒼雷剣神】覚醒：攻撃+45%・会心+35%、0.85秒毎に自動落雷！");
            Add("霸体原地高速旋转猩红刀轮，吸附周围妖群持续 5 段疯狂割裂并强力吸血！",
                "Super-armor crimson vortex pulling foes in for 5 leeching slashes!",
                "スーパーアーマーで周囲を引き寄せ5段猩紅連斬＆強力吸血！");
            Add("重踏大地挥出巨型穿透血月剑气，并沿前方连锁引爆 3 道血焰裂地冲击！",
                "Unleash a giant piercing blood crescent followed by 3 ground shockwaves!",
                "巨大な貫通血月剣気を放ち、前方へ3連血焔衝撃波を炸裂！");
            Add("召唤 10 柄猩红彼岸妖剑悬空齐射追踪全场妖魔，每一剑附带高额吸血斩杀！",
                "Summon 10 homing crimson phantom blades that execute & leech HP!",
                "10柄の彼岸妖剣を召喚し全敵へ追尾斉射！高吸血＆斬殺効果！");
            Add("瞬间引爆全屏猩红血月重创妖群并回血 35%！随后 9 秒攻+65%、全程霸体且普攻自带血月剑波！",
                "Detonate Blood Moon healing 35% HP, then 9s Super-Armor, +65% ATK & wave attacks!",
                "全画面血月爆裂＆HP35%回復！以後9秒間、攻撃+65%・完全剛体＆剣波！");

            // 12 Legendary Passive Descriptions
            Add("攻击命中 25% 召青雷追加 55% 攻范围雷伤与破防", "Hits have 25% chance to call azure lightning (55% ATK AoE + break).", "攻撃命中時25%で蒼雷を召喚し55%攻撃範囲雷ダメ＆破防");
            Add("暴击命中立刻回复 6% 最大生命值，高暴击续航极强", "Critical hits restore 6% Max HP for powerful combat sustain.", "会心命中時に最大HP6%を即時回復、高会心ビルドに最適");
            Add("所有主动技能与法宝冷却时间额外缩短 18%", "Reduces all Active Skill & Talisman cooldowns by an extra 18%.", "全発動絶技と法宝のクールタイムをさらに18%短縮");
            Add("无双怒气积攒速度大幅提升 +35%，极速开启奥义觉醒", "Boosts Musou gauge gain by +35% for rapid Ultimate bursts.", "無双ゲージ蓄積速度+35%、超高速で奥義覚醒を発動");
            Add("每 4 次命中触发绯樱爆裂（85% 攻范围爆伤 + 破防）", "Every 4th hit triggers a Sakura Nova (85% ATK AoE + guard break).", "4回命中ごとに緋桜爆裂（85%攻撃範囲爆傷＋破防）発動");
            Add("对生命低于 35% 的妖魔与 Boss 造成 +45% 终结暴伤！", "Deals +45% bonus damage to enemies & Bosses below 35% HP!", "HP35%以下の妖魔とボスに対し＋45%の終結ダメージ！");
            Add("攻击 30% 冻结减速敌人 35%（3 秒内受击伤害 +20%！）", "30% chance to chill foes (-35% speed, +20% damage taken for 3s)!", "攻撃時30%で3秒間霜凍付与（速度-35%・被ダメージ+20%）！");
            Add("技能命中引燃业火，3 秒持续灼烧 65% 攻无视护甲真伤！", "Skills ignite armor-ignoring burn (65% ATK/s true damage for 3s)!", "絶技命中で3秒間業火燃焼（毎秒65%攻撃の装甲無視真ダメ）！");
            Add("Boss 破防效率 +65%，且破防眩晕期间暴击率直接 +30%！", "+65% Boss stagger break & +30% Crit Rate against broken Bosses!", "ボス破防効率+65%、さらに破防気絶中は会心率+30%！");
            Add("闪避率 +10%；闪避或见切成功自动反斩樱月波并回蓝 15！", "+10% Dodge; dodging or parrying fires a homing wave & restores 15 MP!", "回避率+10%；回避か見切り成功で追尾桜月波反撃＆MP15回復！");
            Add("每损失 10% 生命，额外获得 +8% 最终伤害与 +3% 吸血！", "Gain +8% Final DMG & +3% Lifesteal per 10% missing HP!", "失ったHP10%ごとに最終ダメージ+8%＆吸血+3%獲得！");
            Add("施放 [U/I/O] 绝学 28% 概率立刻返还 50% 灵力并刷新冷却！", "28% chance on [U/I/O] skills to refund 50% MP & reset cooldown!", "[U/I/O]絶技発動時28%でMP50%返還＆クールタイム即時リセット！");

            // Keybinding Descriptions
            Add("三连斩、空中 2 连及 [S+攻击] 坠地重劈", "3-hit ground combo, 2-hit air juggle & [S+ATK] plunge slam", "地上3連斬・空中2連・[S+攻撃]兜割り");
            Add("当前流派/混搭的 1 号主动技能", "Equipped Active Skill Slot 1", "編成中の発動絶技スロット1");
            Add("当前流派/混搭的 2 号主动技能", "Equipped Active Skill Slot 2", "編成中の発動絶技スロット2");
            Add("当前流派/混搭的 3 号主动技能", "Equipped Active Skill Slot 3", "編成中の発動絶技スロット3");
            Add("释放当前穿戴 Boss 镇魂法宝", "Activate equipped Boss Signature Talisman", "装備中のボス鎮魂法宝を発動");
            Add("无双满怒释放流派终极奥义", "Unleash Class Ultimate at 100% Musou", "無双100%で流派終極奥義を解放");
            Add("长按最多 1 秒保持见切架势弹反破防（冷却 3 秒）", "Hold up to 1.0s Parry Stance to deflect & break (3.0s CD)", "最大1秒長押しで見切り構えを維持し弾き返し＆破防（冷却3秒）");
            Add("高速位移躲避红圈与全屏大招", "High-speed invulnerable evade dash", "高速無敵ダッシュで赤予告と大技を回避");
            Add("闯关中回复 35% 血量与 25% 蓝量", "Restore 35% HP & 25% MP during stages", "戦闘中にHP35%＆MP25%を回復");
            Add("灵兽秘境中收服虚弱野生灵兽", "Throw Golden Gourd at weakened wild Spirit Pets", "霊獣秘境で弱った野生霊獣を捕獲");

            // Shop, Gacha & Forge Sentences
            Add("“客官里边请！刚从天守阁淘来的高阶神兵、强化石礼袋与修炼丹，全按您当前进度特供，童叟无欺哦～”",
                "\"Welcome! Freshly stocked stones, arcane reforge dust, mastery scrolls & rare relics scaled to your rank!\"",
                "「いらっしゃいませ！強化石や洗錬玄砂、悟道残巻に極上神装まで、進行度に合わせた逸品揃いですよ～！」");
            Add("10 抽必出【紫品秘宝】以上 · 50 抽大保底必出【红品神器】（出红清零）· 每抽附赠 2~4 强化石",
                "10-Pull Epic+ Pity · 50-Pull Mythic Hard Pity (Resets on Mythic) · +2~4 Forge Stones per Wish",
                "10連で秘宝以上確定 · 50連大天井で神器確定（獲得でリセット）· 毎回強化石2~4個おまけ");
            Add("（38 抽起概率飙升，出红品后保底清零）", "(Soft pity ramps from 38; resets on Mythic)", "（38回目から確率上昇、神器獲得でリセット）");
            Add("（符不够时耗 160 绯月灵玉 / 抽补差）", "(Short tickets auto-fill at 160 Spirit Jade each)", "（祈願符不足時は1回160緋月霊玉で補充）");
            Add("（换装实时变外观）", "(Live Spine Skin)", "（リアルタイム着替）");
            Add("提示：穿戴同系列太刀 + 羽织可激活【2件套羁绊】！", "Tip: Equip matching Blade + Armor to activate a 2-Piece Set Bonus!", "ヒント：同シリーズの太刀＋羽織で【2点部位セット】発動！");
            Add("点击下方镶嵌，380 樱魂起", "Click below to socket, from 380 Souls", "下で装着、380桜魂より");
            Add("点击同玉升级，满Lv.5", "Click same gem to upgrade, Max Lv.5", "同玉クリックで強化、最大Lv.5");
            Add("凡品白装无随机副词条（精良 1 条 → 混沌/鸿蒙 5 条满词条！）", "Common gear has 0 sub-stats (Rare 1 → Chaos/Primordial 5 lines!)", "凡品は副詞条なし（精良1枠→混沌/鴻蒙は5枠満開！）");
            Add("紫品秘宝以上装备自带 12 大战斗神通特技！", "Epic+ gear rolls 1 of 12 unique Legendary Combat Passives!", "秘宝以上の装備は12種の伝説戦闘神通を宿す！");
            Add("已穿戴", "Equipped", "装備中");
            Add("未解锁", "Locked", "未解放");
            Add("剩余", "Left", "残り");
            Add("重置", "Reset", "更新");
            Add("按战力排序", "By Power", "戦力順");
            Add("神兵行囊", "Gear Bag", "神兵行嚢");
            Add("可用闲置未锁：", "Available Unlocked: ", "利用可能(未ロック)：");
            Add("无尽神兵 · 三合一升品合成（凡品→仙/圣/混沌→鸿蒙无限破界！）", "Endless 3-in-1 Gear Synthesis (Common → Primordial ∞ Ascension!)", "無尽神兵・三合一昇品合成（凡品→仙/聖/混沌→鴻蒙無限破界！）");
            Add("Boss 圣材神兵图纸锻造（击败各关 Boss / 妖塔 / 修罗连战必掉神材！）", "Boss Material Blueprint Forge (Farm Bosses, Tower & Boss Rush!)", "ボス聖材・神兵設計図鍛造（ボス・妖塔・修羅連戦で獲得！）");
            Add("立即升品!", "Synthesize!", "昇品実行!");
            Add("缺材料", "Need 3", "素材不足");
            Add("本关满屏爆装战利品", "Stage Loot Drops", "獲得した戦利品");
            Add("通关用时", "Clear Time", "クリア時間");
            Add("万宝阁奇珍特惠", "Emporium Specials", "万宝閣・特選品");
            Add("立即获得", "Grants ", "即時獲得：");
            Add("颗炼器强化石，冲刺 +10/+15 神兵必备！", " Forge Stones for +10/+15 upgrades!", "個の強化石。+10/+15神兵鍛造の必需品！");
            Add("装满", "Contains ", "封入：");
            Add("份星光洗炼玄砂，用于在炼器炉锁定重铸 ★S 极品词条！", " Reforge Dust for locking & rolling ★S sub-stats!", "個の洗錬玄砂。錬器炉で★S極上詞条を洗錬！");
            Add("闯入【灵兽秘境】压低野生灵兽血量后按 [C] 祭出收服，重复收服炼进化丹！", "Enter Pet Realms, weaken wild pets & press [C] to capture!", "【霊獣秘境】で弱らせた野生霊獣を[C]で捕獲！重複捕獲で進化丹！");
            Add("前往樱花神龛进行 2 次高阶祈愿（特惠 260 灵玉，原价 320 灵玉）！", "2 Shrine Wishes at a discount (260 Jade vs 320 regular)!", "桜花神龕で2回祈願（特価260霊玉・通常320霊玉）！");
            Add("蕴含剑道真意的武学残卷 ×4，用于解锁转职流派与突破 Lv.1→5 绝学！", "4 Martial Scrolls for unlocking Job Classes & Lv.1→5 Skills!", "転職流派解放と絶技Lv.1→5突破に使う悟道残巻×4！");
            Add("自带多条随机副词条与神通！", "Rolls multiple graded sub-stats & Legendary Passive!", "複数のランダム副詞条と伝説神通を付属！");
            Add("确认覆盖", "Confirm", "上書き確認");
            Add("历史最佳", "Best Record", "自己ベスト");
            Add("最佳", "Best", "最高");
            Add("必掉圣/混沌/鸿蒙神装 · 圣材×5", "Guar. Divine/Chaos/Primordial · Mats ×5", "聖/混沌/鴻蒙確定・聖材×5");
            Add("必掉仙/圣/混沌神装 · 圣材×3", "Guar. Immortal/Divine/Chaos · Mats ×3", "仙/聖/混沌確定・聖材×3");
            Add("必掉神器/仙器 · 圣材×2", "Guar. Mythic/Immortal · Mats ×2", "神器/仙器確定・聖材×2");
            Add("修罗", "Shura", "修羅");
            Add("炼狱", "Hell", "煉獄");
            Add("无尽深渊·", "Abyss ", "無尽深淵・");
            Add("秒", "s", "秒");

            RegisterExtraEntries((zh, en, ja, ex) => Add(zh, en, ja, ex));

            // Sort phrase replacement tables longest-key-first so compound phrases ALWAYS match before short substrings!
            var listEn = new List<KeyValuePair<string, string>>(mapEn);
            listEn.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            _orderedEn = listEn.ToArray();
            _orderedLongEn = listEn.FindAll(kv => kv.Key.Length >= 6).ToArray();

            var listJa = new List<KeyValuePair<string, string>>(mapJa);
            listJa.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            _orderedJa = listJa.ToArray();
            _orderedLongJa = listJa.FindAll(kv => kv.Key.Length >= 6).ToArray();
        }
    }
}
