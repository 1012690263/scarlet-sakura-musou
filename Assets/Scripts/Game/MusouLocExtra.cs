using System;

namespace Yukine.Game
{
    /// <summary>
    /// Complete 100% EN / JA localization tables covering EVERY stage, zone, boss dialogue, story cutscene,
    /// bestiary entry, pet sanctuary, talisman hall, blueprint, transmog wardrobe, wish gacha, sign-in,
    /// bounty, save archive, enemy callout, town NPC and save-system toast across the entire game.
    /// </summary>
    public static partial class MusouLoc
    {
        private static void RegisterExtraEntries(LocAdder Add)
        {
            // =========================================================================
            // A. WORLD MAP, 9 STAGES (ECOLOGY, LORE, DROPS, ZONES, ELITES, BOSS TITLES)
            // =========================================================================
            Add("初始流派 · 免费开放", "Starter Class · Free", "初期流派・無料解放");
            Add("第一幕·苇原古都（1-3关）  ➔  第二幕·鬼界深渊（4-6关）  ➔  第三幕·妖皇天守（7-9关）  |  每图独立原生妖魔！",
                "Act I Ancient Capital (1-3) ➔ Act II Oni Abyss (4-6) ➔ Act III Emperor Keep (7-9) | Unique Yokai per Realm!",
                "第一幕・葦原古都(1-3関) ➔ 第二幕・鬼界深淵(4-6関) ➔ 第三幕・妖皇天守(7-9関) | 各章固有の妖魔！", true);

            // Stage 1
            Add("原生妖众：影武者浪人 · 斗笠妖弓 · 赤甲鬼武者",
                "Native Yokai: Shadow Ronin · Strawhat Archer · Crimson Oni",
                "固有妖魔：影武者浪人・編笠妖弓・赤甲鬼武者");
            Add("血月异变初现，千本鸟居被腐化武者占领，雪音拔刀踏出除妖第一步。",
                "As the Blood Moon rises, corrupted ronin overrun the Crimson Torii. Yukine draws her blade to strike back.",
                "血月の異変が現れ、千本鳥居が堕ちた武者に占拠された。雪音は抜刀し除妖の第一歩を踏み出す。");
            Add("第 1 区域 · 参道武者哨岗", "Zone 1 · Shrine Gate Outpost", "エリア1・参道武者哨戒");
            Add("第 2 区域 · 鸟居箭阵伏兵", "Zone 2 · Torii Archer Ambush", "エリア2・鳥居弓陣伏兵");
            Add("参道鬼武队长", "Shrine Oni Captain", "参道鬼武隊長");
            Add("关底决战 · 赤甲鬼武者", "Boss Battle · Crimson Oni Kagekiba", "決戦・赤甲鬼武者");

            // Stage 2
            Add("原生妖众：影流妖忍（新） · 绯枪妖兵（新）",
                "Native Yokai: Shadow Ninja (New) · Crimson Lancer (New)",
                "固有妖魔：影流妖忍（新）・緋槍妖兵（新）");
            Add("越过参道步入城下町屋脊，暗影忍军与赤枪巡卫已在月下设下天罗地网。",
                "Beyond the shrine path, shadow shinobi and crimson lancers lay an ambush across the moonlit rooftops.",
                "参道を越え城下町の屋根へ踏み入ると、影忍軍と緋槍兵が月下で包囲網を敷いていた。");
            Add("秘宝妖刀/哥特羽织 · 高爆暴击饰品 · 法宝【净魂樱铃】",
                "Epic Katana/Gothic Armor · High-Crit Charm · Talisman [Sakura Bell]",
                "秘宝妖刀/ゴシック羽織・高会心飾品・法宝【浄魂桜鈴】");
            Add("第 1 区域 · 飞檐忍军奇袭", "Zone 1 · Rooftop Shinobi Raid", "エリア1・飛檐忍軍奇襲");
            Add("第 2 区域 · 望月阁枪忍合阵", "Zone 2 · Moon Pavilion Ambush", "エリア2・望月閣槍忍合陣");
            Add("城下暗忍上忍", "Town Shadow Jonin", "城下暗忍上忍");
            Add("关底决战 · 绯枪统领红莲", "Boss Battle · Crimson Lancer Guren", "決戦・緋槍統領紅蓮");

            // Stage 3
            Add("原生妖众：妖狐术士（新） · 怨灵阴阳师（新） · 鬼火天狗",
                "Native Yokai: Fox Mage (New) · Cursed Onmyoji (New) · Storm Tengu",
                "固有妖魔：妖狐術士（新）・怨霊陰陽師（新）・鬼火天狗");
            Add("城池尽头的朱红莲池被妖雾笼罩，狐妖术士与天狗雷鸣镇守着通往鬼界深渊的封印。",
                "Demon mist shrouds the Vermilion Lotus Bridge. Fox mages and Storm Tengu Raimei guard the seal to the Abyss.",
                "城端の朱紅蓮池は妖霧に覆われ、狐術士と鬼火天狗・雷鳴が鬼界深淵への封印を守護している。");
            Add("秘宝/史诗赛博太刀 · 法宝【雷鸣天狗扇】",
                "Epic/Legendary Cyber Katana · Talisman [Tengu Fan]",
                "秘宝/史詩サイバー太刀・法宝【雷鳴天狗扇】");
            Add("第 1 区域 · 水月狐火阵", "Zone 1 · Lotus Foxfire Ward", "エリア1・水月狐火陣");
            Add("第 2 区域 · 妖雾阴阳结界", "Zone 2 · Cursed Onmyoji Barrier", "エリア2・妖霧陰陽結界");
            Add("水廊大阴阳师", "Bridge Grand Onmyoji", "水廊大陰陽師");
            Add("玉藻九尾祭司", "Tamamo Fox Priestess", "玉藻九尾祭司");
            Add("关底决战 · 鬼火天狗雷鸣", "Boss Battle · Storm Tengu Raimei", "決戦・鬼火天狗雷鳴");

            // Stage 4
            Add("原生妖众：幽冥镰灵（新） · 鬼面重甲（新）",
                "Native Yokai: Phantom Reaper (New) · Demon Heavy Guard (New)",
                "固有妖魔：幽冥鎌霊（新）・鬼面重甲（新）");
            Add("坠入古井深处的幽冥枯樱地宫，失魂镰灵与沉睡百年的鬼面重甲守卫着黄泉裂隙。",
                "Beneath the withered sakura well lies an abyssal crypt guarded by soul reapers and ancient armored oni.",
                "古井の底に広がる幽冥枯桜地宮。魂を刈る鎌霊と百年眠りし鬼面重甲が黄泉の裂け目を守る。");
            Add("史诗重甲羽织/猩红妖刀 · 法宝【冥渊镇魂钟】",
                "Legendary Heavy Armor / Muramasa · Talisman [Abyssal Gong]",
                "史詩重甲羽織/猩紅妖刀・法宝【冥淵鎮魂鐘】");
            Add("第 1 区域 · 枯井引魂道", "Zone 1 · Soul Crypt Passage", "エリア1・枯井引魂道");
            Add("第 2 区域 · 幽冥重铠墓廊", "Zone 2 · Armored Tomb Gallery", "エリア2・幽冥重鎧墓廊");
            Add("冥渊铁壁鬼卫", "Abyss Ironclad Guard", "冥淵鉄壁鬼衛");
            Add("噬魂镰王", "Soul-Eater Reaper Lord", "噬魂鎌王");
            Add("关底决战 · 冥渊鬼武者骸炎", "Boss Battle · Abyss Warlord Gaien", "決戦・冥淵鬼武者骸炎");

            // Stage 5
            Add("原生妖众：爆炎火童（新） · 业火大鬼（全新 Spine 炎魔）",
                "Native Yokai: Blaze Imp (New) · Inferno Great Oni (New Spine Boss)",
                "固有妖魔：爆炎火童（新）・業火大鬼（新Spine炎魔）");
            Add("穿过地宫熔岩裂口踏入鬼族炼狱火山，赤炎火童与抡动熔岩金棒的业火大鬼在此锻造妖兵！",
                "Through the magma rift lies the Oni Volcano, where Blaze Imps and magma-club Oni forge cursed weapons!",
                "地宮の溶岩裂け目を抜け鬼族の煉獄火山へ。爆炎火童と溶岩金棒を振るう業火大鬼が妖兵を鍛える！");
            Add("高爆史诗橙装 · 大量炼器强化石 · 业火神兵",
                "High-Drop Legendary Gear · Abundant Forge Stones · Inferno Blades",
                "高確率史詩装備・大量の強化石・業火神兵");
            Add("第 1 区域 · 硫磺爆炎崖", "Zone 1 · Sulfur Blast Cliff", "エリア1・硫黄爆炎崖");
            Add("第 2 区域 · 熔岩铁链鬼炉", "Zone 2 · Magma Chain Foundry", "エリア2・溶岩鉄鎖鬼炉");
            Add("熔岩铸造鬼将", "Magma Forge General", "溶岩鋳造鬼将");
            Add("爆裂赤炎童", "Explosive Crimson Imp", "爆裂赤炎童");
            Add("关底决战 · 炎狱鬼王酒吞赤童", "Boss Battle · Flame Oni Shuten", "決戦・炎獄鬼王酒呑赤童");

            // Stage 6
            Add("原生妖众：极寒妖狼（全新） · 寒霜雪女（全新 Spine 冰灵）",
                "Native Yokai: Frost Wolf (New) · Yuki-onna (New Spine Spirit)",
                "固有妖魔：極寒妖狼（新）・寒霜雪女（新Spine氷霊）");
            Add("极光寒月笼罩北境冻土古祠，霜牙妖狼成群巡猎，冰姬雪女正用极寒法阵冰封神域通道。",
                "Aurora light chills the northern shrine as Frost Wolves prowl and Empress Yukionna seals the celestial path in ice.",
                "極光寒月が北境の凍土古祠を照らす。霜牙妖狼が群れ、雪女が極寒法陣で神域への道を凍らせる。");
            Add("史诗/红品冰霜神装 · 苍月机能战衣 · 极品暴击饰品",
                "Legendary/Mythic Frost Gear · Cyber Suit · High-Crit Charms",
                "史詩/神器氷霜神装・蒼月機能戦衣・極上会心飾品");
            Add("第 1 区域 · 霜牙雪林前哨", "Zone 1 · Frostfang Snow Woods", "エリア1・霜牙雪林前哨");
            Add("第 2 区域 · 极光冰晶祭坛", "Zone 2 · Aurora Crystal Altar", "エリア2・極光氷晶祭壇");
            Add("白银狼牙首领", "Silver Frostwolf Alpha", "白銀狼牙首領");
            Add("冰华霜女祭司", "Frostblossom Priestess", "氷華霜女祭司");
            Add("关底决战 · 雪原冰姬苍月雪女", "Boss Battle · Frost Empress Yukionna", "決戦・雪原氷姫蒼月雪女");

            // Stage 7
            Add("原生妖众：九霄雷神卫（全新 Spine 雷戟天将）",
                "Native Yokai: Celestial Thunder Guard (New Spine Halberdier)",
                "固有妖魔：九霄雷神衛（新Spine雷戟天将）");
            Add("乘霜风跃上雷云之巅的浮空金瓦神殿，掌管天罚雷戟的九霄神卫已全数被血月魔化！",
                "Ascending into the floating Thunder Temple above the clouds, corrupted Celestial Guards wield heavenly halberds!",
                "霜風に乗り雷雲の頂に浮かぶ金瓦神殿へ。天罰雷戟を司る九霄神衛は全て血月に魔化されていた！");
            Add("高爆红品神器/史诗橙装 · 法宝【雷鸣天狗扇（红品）】",
                "High-Drop Mythic/Legendary Gear · Mythic Talisman [Tengu Fan]",
                "高確率神器/史詩装備・神器法宝【雷鳴天狗扇】");
            Add("第 1 区域 · 雷桥镇殿卫", "Zone 1 · Thunder Bridge Guards", "エリア1・雷橋鎮殿衛");
            Add("第 2 区域 · 雷鼓金瓦神阶", "Zone 2 · Storm Drum Sanctuary", "エリア2・雷鼓金瓦神階");
            Add("雷部先锋天将", "Thunder Vanguard General", "雷部先鋒天将");
            Add("天罚雷戟使", "Heavenly Halberd Enforcer", "天罰雷戟使");
            Add("关底决战 · 雷部大将苍穹雷神", "Boss Battle · Thunder General Raijin", "決戦・雷部大将蒼穹雷神");

            // Stage 8
            Add("原生妖众：天守血月禁卫 · 绯樱剑鬼 · 胧月",
                "Native Yokai: Blood Moon Keep Guards · Sword Demon Oborozuki",
                "固有妖魔：天守血月禁衛・緋桜剣鬼・朧月");
            Add("攻破雷殿直抵血月笼罩的天守金瓦绝顶，曾守护星见流的剑鬼胧月在此挡住通往彼岸神座的最后阶梯！",
                "At the Blood Moon Keep summit, former Hoshimi guardian Oborozuki blocks the final stairway to the Emperor's Throne!",
                "雷殿を突破し血月覆う天守絶頂へ。かつて星見流を守った剣鬼・朧月が彼岸神座への最後の階段を塞ぐ！");
            Add("红品神器【星见神刀·残月】【白金绯月圣铠】· 终极法宝【绯月妖葫芦】",
                "Mythic [Crescent Katana] [Platinum Aegis] · Ultimate [Crimson Gourd]",
                "神器【星見神刀・残月】【白金緋月聖鎧】・終極法宝【緋月妖瓢箪】");
            Add("登城回廊 · 血月禁卫队", "Keep Corridor · Blood Moon Guards", "登城回廊・血月禁衛隊");
            Add("天守血月剑士", "Blood Moon Keep Blademaster", "天守血月剣士");
            Add("天守绯刃侍", "Scarlet Keep Samurai", "天守緋刃侍");
            Add("天守前阶 · 胧月亲卫", "Summit Steps · Oborozuki Guard", "天守前階・朧月親衛");
            Add("胧月影侍", "Oborozuki Shadow Retainer", "朧月影侍");
            Add("天守金甲雷将", "Gilded Thunder Captain", "天守金甲雷将");
            Add("宿命之战 · 绯樱剑鬼胧月", "Fated Duel · Sword Demon Oborozuki", "宿命の決戦・緋桜剣鬼朧月");

            // Stage 9
            Add("终极神域：彼岸血月魔影 · 绯月妖皇 · 鬼神无惨（全新终极 Spine Boss！）",
                "Final Realm: Blood Moon Phantoms · Demon Emperor Muzan (Final Spine Boss!)",
                "終極神域：彼岸血月魔影・緋月妖皇・鬼神無惨（終極Spineボス！）");
            Add("斩破血月裂隙踏入漫天红莲彼岸花的妖皇神座——百鬼夜行真正的幕后主宰「鬼神无惨」正端坐破碎血月之下！",
                "Slice through the Blood Moon rift into the sea of spider lilies—Demon Emperor Muzan awaits beneath the shattered moon!",
                "血月の裂け目を斬り彼岸花舞う妖皇神座へ。百鬼夜行の黒幕「鬼神無惨」が砕けし血月の下に座す！");
            Add("必掉红品终极神器 + 大量强化石与樱魂 · 终结百鬼夜行！",
                "Guaranteed Mythic Relic + Massive Forge Stones & Souls · End the Demon Parade!",
                "終極神器確定ドロップ＋大量強化石・桜魂・百鬼夜行を終結せよ！");
            Add("彼岸花海 · 妖皇魔影护法", "Higanbana Sea · Emperor Phantoms", "彼岸花海・妖皇魔影護法");
            Add("彼岸妖皇 · 血月分身", "Emperor · Blood Moon Clone", "彼岸妖皇・血月分身");
            Add("★ 最终决战 · 绯月妖皇鬼神无惨 ★", "★ FINAL BATTLE · Demon Emperor Muzan ★", "★ 最終決戦・緋月妖皇鬼神無惨 ★");

            // =========================================================================
            // B. GEAR FLAVORS, TALISMANS, 7-DAY SIGN-IN, DAILY BOUNTIES & MILESTONES
            // =========================================================================
            Add("雪音初入星见道场时佩带的樱纹打刀。", "Yukine's sakura-crested starter blade from the Hoshimi Dojo.", "雪音が星見道場に入門した際に授かった桜紋の打刀。");
            Add("绣有绯樱家纹的轻便巫女羽织。", "Light shrine haori embroidered with the Hoshimi sakura crest.", "緋桜の家紋が刺繍された軽やかな巫女羽織。");
            Add("装备后立即更换雪音手中太刀外观，更高品阶解锁 +15/+20 强化上限与多词条洗炼！",
                "Live-swaps Yukine's Spine katana! Higher tiers unlock +15/+20 forging & multi-line sub-stat rerolling!",
                "装備で雪音の太刀外観がリアルタイム変化！上位品階で+15/+20強化と複数詞条洗錬を解放！");
            Add("提供高额护甲防御与生命上限，也可在【外观幻化衣橱】中自由锁定心仪造型！",
                "Grants high Armor DEF & Max HP. Lock any unlocked outfit look freely in the Transmog Wardrobe!",
                "高い装甲防御と最大HPを付与。【外観幻化衣裳】で好きな見た目に自由変更可能！");
            Add("蕴含无尽妖力的神品灵饰，拥有多条可独立锁定洗炼的极品副词条！",
                "An arcane charm imbued with yokai power and multiple individually lockable sub-stat lines!",
                "無尽の妖力を宿す神品霊飾。個別ロック可能な極上副詞条を複数付与！");
            Add("雷鸣天狗淬炼的霓虹太刀，斩击自带电弧破甲！", "Neon katana tempered by Storm Tengu; slashes arc with armor-piercing lightning!", "雷鳴天狗が鍛えたネオン太刀。斬撃に破甲電弧を纏う！");
            Add("签到赠礼名刀，大幅提升前中期斩杀能力！", "Sign-in reward katana that boosts early-to-midgame burst!", "ログイン特典の名刀。序盤〜中盤の斬撃火力を大幅強化！");
            Add("天狗风羽凝结的灵饰，令连招回蓝如行云流水。", "Tengu feather charm for effortless MP regeneration during combos.", "天狗の風羽を凝縮した霊飾。連撃中のMP回復が滑らかに。");
            Add("七日庆典史诗神装，兼顾高血量与灵力续航！", "7-Day Festival Legendary armor balancing high HP and MP sustain!", "7日祭典の史詩神装。高HPと霊力続航を両立！");
            Add("新手福利大礼包特赠！蕴含古樱灵力的温润勾玉。", "Starter Gift exclusive! A warm magatama glowing with ancient sakura spirit.", "初心者特典限定！古桜の霊力を宿す温かな勾玉。");

            // Talismans (both with and without "] " since TalismanHall calls .Replace("] ", "]"))
            Add("[Q] 召唤九天青雷轰击全场妖鬼并造成麻痹硬直！（冷却 22s）", "[Q] Calls azure lightning across the whole screen, stunning foes! (22s CD)", "[Q] 蒼雷を場内全域へ落とし妖鬼を麻痺硬直させる！（冷却22秒）");
            Add("[Q]召唤九天青雷轰击全场妖鬼并造成麻痹硬直！（冷却 22s）", "[Q] Calls azure lightning across the whole screen, stunning foes! (22s CD)", "[Q] 蒼雷を場内全域へ落とし妖鬼を麻痺硬直させる！（冷却22秒）");
            Add("[Q] 展开金钟罩护体（4秒减伤75%）并震飞重创周围强敌！（冷却 22s）", "[Q] Raises Golden Bell Shield (-75% DMG taken for 4s) & blasts foes! (22s CD)", "[Q] 金鐘護体を展開（4秒間被ダメ75%減）し周囲の敵を吹き飛ばす！（冷却22秒）");
            Add("[Q]展开金钟罩护体（4秒减伤75%）并震飞重创周围强敌！（冷却 22s）", "[Q] Raises Golden Bell Shield (-75% DMG taken for 4s) & blasts foes! (22s CD)", "[Q] 金鐘護体を展開（4秒間被ダメ75%減）し周囲の敵を吹き飛ばす！（冷却22秒）");
            Add("[Q] 倾泻 8 道追踪绯月妖刃吸魂重创并按伤害 20% 吸血！（冷却 22s）", "[Q] Launches 8 homing crimson blades dealing heavy damage & 20% leech! (22s CD)", "[Q] 8条の追尾緋月妖刃を放ち大ダメージ＋20%吸血！（冷却22秒）");
            Add("[Q]倾泻 8 道追踪绯月妖刃吸魂重创并按伤害 20% 吸血！（冷却 22s）", "[Q] Launches 8 homing crimson blades dealing heavy damage & 20% leech! (22s CD)", "[Q] 8条の追尾緋月妖刃を放ち大ダメージ＋20%吸血！（冷却22秒）");
            Add("[Q] 摇响清越神铃，回复 22% 生命与 18% 灵力并震退妖群！（冷却 22s）", "[Q] Rings the sacred bell to restore 22% HP & 18% MP and knock back foes! (22s CD)", "[Q] 清らかな神鈴を鳴らしHP22%・MP18%回復＆敵を撃退！（冷却22秒）");
            Add("[Q]摇响清越神铃，回复 22% 生命与 18% 灵力并震退妖群！（冷却 22s）", "[Q] Rings the sacred bell to restore 22% HP & 18% MP and knock back foes! (22s CD)", "[Q] 清らかな神鈴を鳴らしHP22%・MP18%回復＆敵を撃退！（冷却22秒）");

            // 7-Day Sign-in Reward Titles
            Add("初阵灵玉匣", "Starter Jade Box", "初陣霊玉箱");
            Add("精锻寒霜刀", "Frost Katana", "精鍛寒霜刀");
            Add("炼器玄砂匣", "Reforge Dust Box", "錬器玄砂箱");
            Add("翡翠灵勾玉", "Jade Magatama", "翡翠霊勾玉");
            Add("神龛祈愿礼", "Shrine Wish Pack", "神龕祈願礼");
            Add("天狗雷鸣扇", "Tengu Thunder Fan", "天狗雷鳴扇");
            Add("绯樱圣女装", "Sakura Saint Set", "緋桜聖女装");

            // Daily Bounties & Achievements
            Add("除魔卫道", "Yokai Hunter", "除魔衛道");
            Add("今日斩杀 15 名妖鬼", "Slay 15 Yokai today", "本日妖鬼を15体討伐");
            Add("沙场凯旋", "Battlefield Triumph", "沙場凱旋");
            Add("今日通关任意关卡 1 次", "Clear any stage 1 time today", "本日任意の関を1回クリア");
            Add("百炼成钢", "Master Smith", "百錬成鋼");
            Add("今日炼器强化任意装备 2 次", "Enhance any gear 2 times today", "本日装備を2回錬器強化");
            Add("勇闯绝境", "Brave the Abyss", "勇闖絶境");
            Add("今日通关炼狱难度或妖塔 1 层", "Clear 1 Hell Stage or Tower Floor today", "本日煉獄または妖塔1層クリア");
            Add("初入鸟居", "Torii Initiate", "初入鳥居");
            Add("击败第一关 Boss 赤甲鬼武者", "Defeat Stage 1 Boss Crimson Oni", "第一関ボス赤甲鬼武者を撃破");
            Add("剑气初成", "Rising Blade", "剣気初成");
            Add("综合战力突破 ", "Reach Combat Power ", "総合戦力突破 ");
            Add("秘宝法宝【", "Epic Relic [", "秘宝法宝【");
            Add("精良【", "Rare [", "精良【");
            Add("秘宝【", "Epic [", "秘宝【");
            Add("史诗【", "Legendary [", "史詩【");
            Add("秘宝太刀", "Epic Katana", "秘宝太刀");
            Add("雷鸣伏诛", "Storm Silenced", "雷鳴伏誅");
            Add("击败第三关 Boss 鬼火天狗·雷鸣", "Defeat Stage 3 Boss Storm Tengu", "第三関ボス鬼火天狗・雷鳴を撃破");
            Add("百鬼夜斩", "Demon Slayer", "百鬼夜斬");
            Add("累计斩杀 60 名妖鬼", "Slay 60 Yokai in total", "累計60体の妖鬼を討伐");
            Add("登塔破霄", "Tower Ascendant", "登塔破霄");
            Add("攻克无尽妖塔第 5 层", "Conquer Endless Tower Floor 5", "無尽妖塔第5層を突破");
            Add("天守剑尊", "Summit Sovereign", "天守剣尊");
            Add("击败终局 Boss 绯樱剑鬼·胧月", "Defeat Boss Sword Demon Oborozuki", "緋桜剣鬼・朧月を撃破");

            // =========================================================================
            // C. 16 BESTIARY ENTRIES & TOWER GUARDIANS
            // =========================================================================
            Add("瞬移刺客", "Blink Assassin", "瞬移暗殺者");
            Add("影遁背刺 · 后翻三连手里剑", "Shadow Backstab · Backflip Triple Shuriken", "影遁背刺・後方三連手裏剣");
            Add("浮空辅助法师", "Floating Support Mage", "浮遊支援術士");
            Add("追踪狐火 · 群体治愈庇护 · 折跃雷", "Homing Foxfire · AoE Heal Ward · Blink Bolt", "追尾狐火・全体治癒庇護・瞬移雷");
            Add("跃跳爆破兵", "Leaping Bomber", "跳躍爆破兵");
            Add("疯魔高跳 · 抛物线火弹 · 自爆冲锋", "Wild Leap · Arcing Firebombs · Suicide Charge", "狂乱大跳躍・放物線火弾・自爆突撃");
            Add("火系强化石、精良装备", "Forge Stones, Rare Gear", "強化石・精良装備");
            Add("悬浮死神镰", "Floating Grim Reaper", "浮遊死神鎌");
            Add("幽魂俯冲 · 回旋飞镰 · 噬魂拉扯", "Phantom Dive · Boomerang Scythe · Soul Pull", "幽魂急降下・旋回飛鎌・噬魂吸引");
            Add("史诗羽织、秘宝武器", "Legendary Armor, Epic Weapons", "史詩羽織・秘宝武器");
            Add("参道剑客", "Shrine Swordsman", "参道剣客");
            Add("居合拔刀突进 · 残心格挡反击", "Iai Dash Slash · Guard Counter", "居合抜刀突進・残心防御反撃");
            Add("凡品/精良打刀、强化石", "Common/Rare Katanas, Forge Stones", "凡品/精良打刀・強化石");
            Add("斗笠妖弓 / 阴阳师", "Strawhat Archer / Onmyoji", "編笠妖弓 / 陰陽師");
            Add("远程机动妖众", "Mobile Ranged Yokai", "遠距離機動妖魔");
            Add("后跳撤步射 · 三连散射 · 贯日狙击", "Backstep Shot · Triple Spread · Piercing Snipe", "後退跳躍射撃・三連散射・貫日狙撃");
            Add("暴击饰品玉佩、樱魂", "Crit Charms, Souls", "会心飾品玉佩・桜魂");
            Add("绯枪龙卷冲锋 · 龙骑跃空砸地", "Crimson Lance Charge · Dragoon Slam", "緋槍竜巻突撃・竜騎跳躍叩きつけ");
            Add("秘宝哥特灵装、净魂樱铃", "Epic Gothic Dress, Sakura Bell", "秘宝ゴシック装・浄魂桜鈴");
            Add("高空雷霆俯冲 · 九天落雷阵", "Sky Thunder Dive · Lightning Barrage", "高空雷霆急降下・九天落雷陣");
            Add("史诗霓虹光刃、雷鸣天狗扇", "Legendary Neon Blade, Tengu Fan", "史詩ネオン光刃・雷鳴天狗扇");
            Add("铁壁霸体冲撞 · 碎地双震荡波", "Ironclad Ram · Twin Earthshock Waves", "鉄壁剛体突進・砕地双衝撃波");
            Add("史诗重甲羽织、冥渊镇魂钟", "Legendary Heavy Armor, Abyssal Gong", "史詩重甲羽織・冥淵鎮魂鐘");
            Add("业火大鬼 · 酒吞", "Inferno Oni Shuten", "業火大鬼・酒呑");
            Add("第五关炎魔", "Stage 5 Magma Oni", "第五関炎魔");
            Add("熔岩狂暴冲锋 · 炼狱金棒砸地火柱", "Magma Rage Charge · Hell Club Lava Pillars", "溶岩狂暴突撃・煉獄金棒火柱");
            Add("史诗业火神兵、大量强化石", "Legendary Inferno Blades, Abundant Stones", "史詩業火神兵・大量強化石");
            Add("极寒妖狼 · 霜牙", "Frost Wolf Fang", "極寒妖狼・霜牙");
            Add("第六关狼妖", "Stage 6 Frost Wolf", "第六関狼妖");
            Add("极寒狼跃扑杀 · 霜月瞬斩冰刃", "Frost Pounce · Crescent Ice Slash", "極寒狼跳躍・霜月瞬斬氷刃");
            Add("苍月机能战衣、暴击冰玉", "Cyber Suit, Crit Ice Gem", "蒼月機能戦衣・会心氷玉");
            Add("寒霜雪女 · 苍月", "Frost Empress Yukionna", "寒霜雪女・蒼月");
            Add("第六关冰姬", "Stage 6 Frost Empress", "第六関氷姫");
            Add("冰雾闪现 · 三连晶矛 · 极光冰柱阵", "Frost Blink · Triple Ice Lances · Aurora Pillars", "氷霧閃現・三連晶矛・極光氷柱陣");
            Add("红品冰霜神装、极品灵饰", "Mythic Frost Gear, Top Charms", "神器氷霜神装・極上霊飾");
            Add("九霄雷神卫 · 苍穹", "Celestial Thunder Guard", "九霄雷神衛・蒼穹");
            Add("第七关雷将", "Stage 7 Thunder General", "第七関雷将");
            Add("雷戟突刺 · 回旋雷戟 · 九霄天罚阵", "Halberd Thrust · Boomerang Halberd · Heaven's Wrath", "雷戟突刺・旋回雷戟・九霄天罰陣");
            Add("红品雷鸣天狗扇、高阶神兵", "Mythic Tengu Fan, High-Tier Blades", "神器雷鳴天狗扇・高階神兵");
            Add("第八关剑尊", "Stage 8 Sword Sovereign", "第八関剣尊");
            Add("瞬狱影杀 · 跨屏残樱居合 · 剑雨", "Shadow Execution · Fullscreen Sakura Iai · Blade Rain", "瞬獄影殺・全画面残桜居合・剣雨");
            Add("红品神器残月、绯月妖葫芦", "Mythic Crescent Blade, Crimson Gourd", "神器残月・緋月妖瓢箪");
            Add("第九关终极Boss", "Stage 9 Final Boss", "第九関最終ボス");
            Add("彼岸瞬斩 · 血月陨星阵 · 终焉居合", "Higanbana Blink · Blood Meteor Array · Final Iai", "彼岸瞬斬・血月隕星陣・終焉居合");
            Add("必掉红品终极神器、海量樱魂", "Guaranteed Mythic Relic, Massive Souls", "終極神器確定・大量桜魂");

            // Tower Guardian Names
            Add("绯月妖皇幻影", "Emperor Muzan Phantom", "緋月妖皇幻影");
            Add("胧月剑影", "Oborozuki Shadow", "朧月剣影");
            Add("苍穹雷神卫", "Celestial Thunder Guard", "蒼穹雷神衛");
            Add("苍月雪女", "Frost Empress Yukionna", "蒼月雪女");
            Add("炎狱鬼王", "Flame Oni King", "炎獄鬼王");
            Add("雷鸣天狗", "Storm Tengu", "雷鳴天狗");
            Add("赤甲鬼将", "Crimson Oni Captain", "赤甲鬼将");
            Add("试炼前阵", "Vanguard Trial", "試練前陣");
            Add("镇守", " Guardian", "鎮守");

            // =========================================================================
            // D. 4 SET BONUSES, 3 SPIRIT PETS, EVOLUTIONS & BOSS / STORY DIALOGUES
            // =========================================================================
            Add("绯樱祭礼 (2件套)", "Sakura Festival (2pc)", "緋桜祭礼 (2部位)");
            Add("技能伤害 +25% · 灵力回复 +2.5/秒", "Skill DMG +25% · MP Regen +2.5/s", "絶技ダメ +25%・MP回復 +2.5/秒");
            Add("苍雷机能 (2件套)", "Azure Cyber (2pc)", "蒼雷機能 (2部位)");
            Add("暗夜绯月 (2件套)", "Blood Night (2pc)", "暗夜緋月 (2部位)");
            Add("暴击伤害 +40% · 攻击附带 4% 吸血", "Crit DMG +40% · 4% Omni Lifesteal", "会心ダメ +40%・全攻撃4%吸血");
            Add("圣殿裁决 (2件套)", "Paladin Judgment (2pc)", "聖殿裁決 (2部位)");
            Add("生命上限 +25% · 受到伤害 -18%", "Max HP +25% · Damage Taken -18%", "最大HP +25%・被ダメージ -18%");

            // Pets
            Add("一阶幼态 · 赤焰灵狐", "Stage 1 Cub · Flame Fox", "一段幼態・赤焔霊狐");
            Add("炽焰九尾仙狐", "Blazing Nine-Tail Fox", "熾焔九尾仙狐");
            Add("二阶真身 · 九尾天狐", "Stage 2 Awakened · Nine-Tail", "二段真身・九尾天狐");
            Add("烈焰狐谷", "Blazing Fox Valley", "烈焔狐谷");
            Add("前往【烈焰狐谷】秘境削弱后用御灵葫芦收服", "Weaken in [Blazing Fox Valley] & capture with Golden Gourd", "【烈焔狐谷】秘境で弱らせ御霊瓢箪で捕獲");
            Add("【主动】狐火追魂弹", "[Active] Homing Foxfire", "【発動】狐火追魂弾");
            Add("每 2.6 秒喷射追踪绯红狐火轰击妖鬼（75% + 12%/级 攻击），Lv.5 蜕变进化为【炽焰九尾仙狐】并觉醒双发连弹！",
                "Fires homing foxfire every 2.6s (75% + 12%/Lv ATK). Evolves at Lv.5 into [Blazing Nine-Tail Fox] with twin shots!",
                "2.6秒毎に追尾狐火を発射（75%+12%/Lv攻撃）。Lv.5で【熾焔九尾仙狐】へ進化し二連弾覚醒！");
            Add("一阶幼态 · 青樱花灵", "Stage 1 Sprite · Sakura Spirit", "一段幼態・青桜花霊");
            Add("花神樱月仙姬", "Sakura Goddess Kaguya", "花神桜月仙姫");
            Add("二阶真身 · 樱月花神", "Stage 2 Awakened · Blossom Goddess", "二段真身・桜月花神");
            Add("青樱仙林", "Azure Sakura Grove", "青桜仙林");
            Add("前往【青樱仙林】秘境削弱后用御灵葫芦收服", "Weaken in [Azure Sakura Grove] & capture with Golden Gourd", "【青桜仙林】秘境で弱らせ御霊瓢箪で捕獲");
            Add("【主动】樱露治愈光", "[Active] Sakura Healing Dew", "【発動】桜露治癒光");
            Add("每 6.2 秒为雪音回复 6%+0.6%/级 生命与 12 灵力，并齐射落樱灵针！Lv.5 蜕变进化为【花神樱月仙姬】大幅提速！",
                "Restores 6%+0.6%/Lv HP & 12 MP every 6.2s + fires petal needles! Evolves at Lv.5 into [Sakura Goddess Kaguya]!",
                "6.2秒毎にHP6%+0.6%/Lv・MP12回復＆落桜霊針斉射！Lv.5で【花神桜月仙姫】へ進化し大幅加速！");
            Add("一阶幼态 · 雷翼灵鸮", "Stage 1 Chick · Thunder Owl", "一段幼態・雷翼霊梟");
            Add("苍穹雷神雕", "Celestial Storm Falcon", "蒼穹雷神鷲");
            Add("二阶真身 · 雷鼓神雕", "Stage 2 Awakened · Storm Falcon", "二段真身・雷鼓神鷲");
            Add("九霄雷崖", "Celestial Thunder Cliff", "九霄雷崖");
            Add("前往【九霄雷崖】秘境削弱后用御灵葫芦收服", "Weaken in [Celestial Thunder Cliff] & capture with Golden Gourd", "【九霄雷崖】秘境で弱らせ御霊瓢箪で捕獲");
            Add("【主动】九天破防青雷", "[Active] Guard-Break Thunder", "【発動】九天破防蒼雷");
            Add("每 3.0 秒劈落青雷重创敌群（95% + 15%/级 攻击）并大幅削减 Boss 护盾！Lv.5 蜕变进化为【苍穹雷神雕】双雷齐发！",
                "Strikes foes with azure lightning every 3.0s (95% + 15%/Lv ATK), shredding Boss shields! Evolves at Lv.5 into twin strikes!",
                "3.0秒毎に蒼雷を落とし大ダメージ（95%+15%/Lv攻撃）＆ボス護盾大幅削り！Lv.5で【蒼穹雷神鷲】双雷覚醒！");
            Add("灵兽秘境", "Spirit Pet Realm", "霊獣秘境");
            Add("野生灵兽", "Wild Spirit Pet", "野生霊獣");
            Add("秘境守林妖群", "Realm Forest Guardians", "秘境の守林妖群");
            Add("野生灵兽现身", "Wild Spirit Appeared", "野生霊獣出現");

            // Boss Pre-Battle & Pet Dialogues
            Add("嗷呜～！人类闯入者，这里是【", "Awoo~! Human intruder, this is [", "ガオー！人間め、ここは【");
            Add("】，休想轻易让我臣服！", "]—you'll never tame me easily!", "】だ、そう簡単に従うものか！");
            Add("好有灵性的小家伙！先把它血量打到 35% 以下陷入【虚弱】，再按 [C] 祭出御灵金葫芦收服它！",
                "What a spirited creature! Lower its HP below 35% to Weaken it, then press [C] to throw a Golden Gourd!",
                "すごい霊気の子！まずHPを35%以下に削って【虚弱】にし、[C]で御霊金瓢箪を投げて捕獲しよう！");
            Add("区区人类巫女，竟敢孤身闯入无尽妖塔", "A mere shrine maiden daring to enter Endless Tower ", "たかが人間の巫女が一人で無尽妖塔");
            Add("？留下你的神兵吧！", "? Leave your mythic blade behind!", "へ挑むとは！その神兵を置いていけ！");
            Add("正好拿你试试新炼的太刀与见切！看我破开你的护盾！",
                "Perfect timing to test my newly forged katana and [L] Parry! Watch me shatter your guard!",
                "ちょうど新しく鍛えた太刀と見切りを試せる！その護盾を砕いてみせる！");
            Add("千本鸟居已被妖雾封锁！星见家的小丫头，休想再往前踏出半步！",
                "The Crimson Torii is sealed by demon mist! Little Hoshimi girl, you shall not take another step!",
                "千本鳥居は妖霧で封鎖した！星見家の小娘め、一歩たりとも先へは進ませぬ！");
            Add("占我神社、扰我主城祭典……看我用 [L] 见切与绯樱斩劈碎你的妖甲！",
                "Trespassing on our shrine and ruining the festival... Taste my [L] Parry and Sakura Slash!",
                "神社を荒らし城下町の祭りまで邪魔するとは……[L]見切りと緋桜斬で妖甲ごと斬り裂く！");
            Add("血枪统领 · 破军", "Blood Lancer Hajun", "血槍統領・破軍");
            Add("能过鸟居算你有点本事，但这条飞檐长街的血枪阵，还没人能活着闯过！",
                "Clearing the Torii takes skill, yet no one has ever survived our rooftop Blood Lance formation!",
                "鳥居を抜けた腕は認めよう。だがこの飛檐長街の血槍陣を生きて越えた者は一人もおらぬ！");
            Add("趁早把你们抢走的秘宝交出来，免得吃我一记烈樱火魔闪！",
                "Hand back the stolen relics now, unless you want a taste of Blaze Dash!",
                "奪った秘宝をさっさと返しなさい！さもないと烈桜火魔閃を食らわせるわよ！");
            Add("桀桀桀！月影水廊之上，九天雷罚皆听吾号令！且看你往哪里躲！",
                "Khehehe! Above this moonlit bridge, heavenly thunder obeys my command! Try dodging this!",
                "ケケケ！月影水廊の上では九天の雷罰も我が意のまま！逃げられるものなら逃げてみろ！");
            Add("地上亮红光就是落雷前兆对吧？接招吧，把你的雷鸣天狗扇爆出来！",
                "Red ground rings mean incoming lightning, right? Here I come—drop that Tengu Fan!",
                "地面の赤い予告が落雷の合図ね？行くわよ、その雷鳴天狗扇をいただき！");
            Add("枯井深渊沉睡百年的怨火已醒……你的灵力很快就会化为枯骨之灰！",
                "Centuries of abyssal wrath awaken in this well... Your spirit will soon turn to ash!",
                "古井の深淵に百年眠りし怨火が目覚めた……貴様の霊力もじきに枯骨の灰と化す！");
            Add("装神弄鬼！趁破防眩晕一波带走，顺便收了你的冥渊镇魂钟！",
                "Save the ghost act! I'll shatter your guard and claim your Abyssal Gong!",
                "こけおどしね！破防気絶させて一気に決めて、冥淵鎮魂鐘ももらっていくわ！");
            Add("哈哈哈！竟然闯进鬼族火山炼狱！尝尝我这根熔岩金棒的滋味吧！",
                "Hahaha! Bold enough to enter the Oni Volcano? Taste my molten iron kanabo!",
                "ガハハ！鬼族の煉獄火山へ踏み込むとは！この溶岩金棒の味をくらえ！");
            Add("好烫的熔岩热浪……但只要看准砸地红圈闪避见切，就能破开你的霸体！",
                "Scorching heatwaves... Still, dodging and parrying your red slam rings will break your armor!",
                "熱い溶岩の熱波……でも赤い叩きつけ予告を見切って回避すれば、剛体も砕けるはず！");
            Add("凡人的呼吸太灼热了……留在极光古祠，化作永不融化的冰雕吧。",
                "Mortal breath is far too warm... Stay in the Aurora Shrine as an eternal ice sculpture.",
                "人の息吹は熱すぎるわ……極光古祠に留まり、永遠に溶けぬ氷像となりなさい。");
            Add("冰晶矛也能用 [L] 见切弹反回去！雪女，把前往九霄雷殿的路让开！",
                "Even crystal spears can be reflected with [L] Parry! Step aside and open the way to the Thunder Temple!",
                "氷晶矛だって[L]見切りで弾き返せるわ！雪女、九霄雷殿への道を開けなさい！");
            Add("血月降世，九霄神殿归顺妖皇！区区巫女，岂敢直面天罚雷戟！",
                "Under the Blood Moon, the Thunder Temple serves the Demon Emperor! How dare a maiden face my halberd!",
                "血月降臨し九霄神殿は妖皇に帰順した！たかが巫女が天罰雷戟に抗うとは愚かな！");
            Add("连九霄雷部都被血月妖皇控制了吗……那我就一刀劈散你身上的妖气！",
                "Even the Thunder Legion fell under the Emperor's curse... Then I'll cut the corruption clean off you!",
                "九霄雷部まで血月妖皇に操られているのね……なら一刀でその妖気を断ち斬ってみせる！");
            Add("雪音……你果然一路斩破炎狱、冻土与雷殿登上了天守绝顶。想见彼岸妖皇，先过我这柄残月！",
                "Yukine... You truly fought through Volcano, Glacier, and Thunder Temple to reach the summit. To face the Emperor, first pass my Crescent Blade!",
                "雪音……炎獄、凍土、雷殿を斬り抜けて天守絶頂へ辿り着いたか。妖皇へ会いたくば、まず我が残月を越えよ！");
            Add("胧月前辈！我会用星见流最强的剑意斩断束缚你的血月咒印！",
                "Senior Oborozuki! I will sever the Blood Moon curse binding you with Hoshimi's truest blade!",
                "朧月先輩！星見流最強の剣意で、あなたを縛る血月の呪印を断ち斬ってみせます！");
            Add("区区星见流末裔，竟踏碎三界妖域直抵彼岸神座……那就连同这轮破碎血月一起，化作红莲灰烬吧！",
                "A mere descendant of Hoshimi shattered all three realms to reach my throne... Then burn to crimson ashes beneath this fractured Blood Moon!",
                "星見流の末裔ごときが三界妖域を砕き彼岸神座へ至るとは……砕けし血月ごと紅蓮の灰と化すがよい！");
            Add("一切百鬼夜行的源头就在这里！集齐灵宠、法宝与无双剑意——今日彻底终结血月之劫！！",
                "The source of the Night Parade ends right here! With Spirit Pet, Talisman, and Musou Blade united—this Blood Moon ends today!!",
                "百鬼夜行の元凶はここ！霊獣・法宝・無双剣意の全てを懸けて――今日、血月の災厄を終わらせる！！");

            // Story Prologue & Finale Cutscenes
            Add("白狐仙翁 · 樱花神社长老", "Elder White Fox · Sakura Shrine", "白狐仙翁・桜花神社の長老");
            Add("血月凌空，百鬼夜行！九重妖域的封印已被彼岸深处的【绯月妖皇】冲破，连昔日守护古都的剑尊与雷部天将都陷入了狂乱！",
                "The Blood Moon rises and the Night Parade begins! Demon Emperor Muzan shattered the seals of all Nine Realms, driving even our guardian generals mad!",
                "血月が空に昇り百鬼夜行が始まった！彼岸の【緋月妖皇】が九重妖域の封印を破り、古都を守った剣尊や雷部天将まで狂乱しておる！");
            Add("仙翁放心，城下町与苇原神社由我来守护！无论是炼器锻刀、收服灵宠还是转职悟道——我都会一路杀上彼岸神座，斩碎血月！",
                "Rest easy, Elder! I will protect the town and shrine—forging blades, taming spirits, and mastering every class until I shatter the Blood Moon!",
                "仙翁さまご安心を！城下町と葦原神社は私が守ります！鍛冶も霊獣捕獲も転職修練も極め、彼岸神座まで斬り上がって血月を砕いてみせます！");
            Add("炎铁师傅 · 烈火炼器坊", "Master Entetsu · Blazing Forge", "炎鉄親方・烈火鍛冶場");
            Add("哈哈，好丫头！城东还有【灵力演武木桩】供你试招测伤，逛逛万宝阁、整备好神兵法宝就去城东营门出征吧！",
                "Haha, that's the spirit! Try your combos on the Training Dummy out east, gear up at the Emporium, and deploy from the East War Gate!",
                "ハハッ、いい気迫だ！城東の【演武木人】で試し斬りをして、万宝閣で装備を整えたら東の営門から出陣しな！");
            Add("不可能……集樱舞、苍雷、修罗三流剑意于一身，竟真能斩碎本皇的彼岸血月……这片樱海，终究属于你了。",
                "Impossible... Mastering Sakura, Thunder, and Shura as one to shatter my Blood Moon... This sea of blossoms truly belongs to you.",
                "馬鹿な……桜舞・蒼雷・修羅の三流剣意を一つに極め、我が彼岸血月を斬り砕くとは……この桜海は貴様のものだ。");
            Add("血月散尽，樱花再开！苇原古都的灯火、神社的钟声，还有一直陪我并肩作战的灵宠们——全都守护住了！",
                "The Blood Moon fades and sakura blooms anew! The capital's lanterns, the shrine bells, and our faithful spirit companions—we saved them all!",
                "血月は晴れ、桜が再び咲いた！葦原古都の灯火も神社の鐘も、共に戦ってくれた霊獣たちも――みんな守り抜いたわ！");
            Add("白狐仙翁 · 庆典祝贺", "Elder White Fox · Grand Celebration", "白狐仙翁・凱旋祝賀");
            Add("★ 恭贺雪音平定三界百鬼之乱！现已开放终极试炼【九大妖王 · 百鬼修罗场】与无尽【仙/圣/混沌/鸿蒙】神兵破界锻造，传说才刚刚开始！ ★",
                "★ Congrats, Yukine! The Night Parade is quelled! Unlocked Endgame [9-Boss Rush] & Endless [Immortal/Divine/Chaos/Primordial] Gear Ascension—the legend begins! ★",
                "★ 雪音、三界百鬼の乱平定おめでとう！終極試練【九大妖王・百鬼修羅場】と無尽【仙/聖/混沌/鴻蒙】神兵破界鍛造が解放されたぞ！伝説はここからだ！ ★");

            // =========================================================================
            // E. BLUEPRINTS, TRANSMOG SKINS & BOSS RUSH WAVES
            // =========================================================================
            Add("仙铸·青霄落樱太刀", "Immortal Azure Sakura Katana", "仙鋳・青霄落桜太刀");
            Add("以天狗雷羽与炎狱鬼角淬炼的【仙器太刀】，强化上限提升至 +15！",
                "An [Immortal Katana] forged from Tengu Plumes & Oni Horns; raises Forge Cap to +15!",
                "天狗雷羽と炎獄鬼角で鍛えた【仙器太刀】、強化上限を+15へ引き上げ！");
            Add("织入天狗风羽与古樱仙丝的【仙器羽织】，大幅增幅气血与回蓝！",
                "An [Immortal Armor] woven with Tengu feathers & sakura silk; boosts HP & MP Regen!",
                "天狗風羽と古桜仙糸を織り込んだ【仙器羽織】、気血とMP回復を大幅強化！");
            Add("圣陨·九曜天照圣刃", "Divine Amaterasu Sacred Blade", "聖隕・九曜天照聖刃");
            Add("融合苍穹雷核锻成的【圣器神兵】，附带高阶词条与圣光破甲！",
                "A [Divine Blade] infused with Thunder Cores, rolling top sub-stats & radiant armor pen!",
                "蒼穹雷核を融合した【聖器神兵】、高階詞条と聖光破甲を付与！");
            Add("圣陨·九霄太虚神葫芦", "Divine Primordial Sacred Gourd", "聖隕・九霄太虚神瓢箪");
            Add("极致【圣器主动法宝】，[Q] 万刃追踪吸魂伤害与吸血量暴增！",
                "An ultimate [Divine Talisman] supercharging [Q] homing soul-blade damage & leech!",
                "究極の【聖器発動法宝】、[Q]万刃追尾の威力と吸血量が飛躍的上昇！");
            Add("混沌·冥渊太虚神铠", "Chaos Abyssal Void Mail", "混沌・冥淵太虚神鎧");
            Add("凝聚妖皇血玉与苍穹雷核的【混沌战甲】，解锁 +20 极限炼器上限！",
                "A [Chaos Armor] forged with Emperor Rubies & Thunder Cores; unlocks the +20 Forge Cap!",
                "妖皇血玉と蒼穹雷核を凝縮した【混沌戦甲】、+20極限錬器上限を解放！");
            Add("汇聚四界妖王圣材铸就的至高【鸿蒙太刀】，可继续无限三合一破界升阶！",
                "The supreme [Primordial Katana] forged from all 4 Boss relics—supports infinite 3-in-1 Ascension!",
                "四界妖王の聖材で鋳造された至高の【鴻蒙太刀】、無限三合一破界昇階に対応！");

            // Transmog Skin Names
            Add("跟随当前装备", "Match Equipped Gear", "現在装備に連動");
            Add("绯樱寒霜太刀", "Frost Sakura Katana", "緋桜寒霜太刀");
            Add("白金神刀·残月", "Platinum Crescent Blade", "白金神刀・残月");
            Add("星见学院制服", "Hoshimi Academy Uniform", "星見学院制服");
            Add("苍月霓虹战衣", "Azure Neon Battle Suit", "蒼月ネオン戦衣");

            // Boss Rush Wave Titles
            Add("第 2 战 · 绯枪统领红莲", "Battle 2 · Crimson Lancer Guren", "第2戦・緋槍統領紅蓮");
            Add("第 3 战 · 鬼火天狗雷鸣", "Battle 3 · Storm Tengu Raimei", "第3戦・鬼火天狗雷鳴");
            Add("第 4 战 · 冥渊鬼武者骸炎", "Battle 4 · Abyss Warlord Gaien", "第4戦・冥淵鬼武者骸炎");
            Add("第 5 战 · 炎狱鬼王酒吞赤童", "Battle 5 · Flame Oni Shuten", "第5戦・炎獄鬼王酒呑赤童");
            Add("第 6 战 · 雪原冰姬苍月雪女", "Battle 6 · Frost Empress Yukionna", "第6戦・雪原氷姫蒼月雪女");
            Add("第 7 战 · 雷部大将苍穹雷神", "Battle 7 · Thunder General Raijin", "第7戦・雷部大将蒼穹雷神");
            Add("第 8 战 · 绯樱剑鬼胧月", "Battle 8 · Sword Demon Oborozuki", "第8戦・緋桜剣鬼朧月");
            Add("最终战 · 绯月妖皇鬼神无惨", "Final Battle · Demon Emperor Muzan", "最終戦・緋月妖皇鬼神無惨");
            Add("九大关底妖王连战", "9-Boss Overlord Gauntlet", "九大妖王連戦");
            Add("九大妖王", "9 Demon Overlords", "九大妖王");

            // =========================================================================
            // F. ENEMIES, ELITE TRAITS, SKILL CALLOUTS & TOWN NPC PLAQUES/HINTS
            // =========================================================================
            Add("业火大鬼 · 金棒炎魔", "Inferno Oni · Magma Club", "業火大鬼・金棒炎魔");
            Add("寒霜雪女 · 冰灵巫女", "Frost Yuki-onna · Ice Maiden", "寒霜雪女・氷霊巫女");
            Add("极寒妖狼 · 霜牙剑灵", "Frost Wolf · Icefang Spirit", "極寒妖狼・霜牙剣霊");
            Add("九霄雷神卫 · 雷戟天将", "Thunder Guard · Sky Halberd", "九霄雷神衛・雷戟天将");
            Add("怨灵阴阳师", "Cursed Onmyoji", "怨霊陰陽師");
            Add("绯枪妖兵", "Crimson Lancer", "緋槍妖兵");
            Add("鬼面重甲", "Oni Heavy Guard", "鬼面重甲");
            Add("赤甲鬼武者", "Crimson Oni Samurai", "赤甲鬼武者");
            Add("狂暴", "Frenzy", "狂暴");
            Add("雷盾", "Storm Shield", "雷盾");
            Add("攻速飙升 · 开启【妖气重伤】压制 45% 吸血，注意走位与 [L] 见切！",
                "ATK Speed Surge · [Grievous Wounds] cuts Lifesteal by 45%! Dodge & [L] Parry!",
                "攻撃速度急上昇・【妖気重傷】発動（吸血45%減）！回避と[L]見切りで凌げ！");

            // Enemy Skill Callouts
            Add("影遁背刺!", "Shadow Backstab!", "影遁背刺!");
            Add("妖灵治愈阵!", "Spirit Heal Ward!", "妖霊治癒陣!");
            Add("自爆突袭!!", "Blast Charge!!", "自爆突襲!!");
            Add("幽魂俯冲!", "Phantom Dive!", "幽魂急降下!");
            Add("噬魂引力!", "Soul Pull!", "噬魂引力!");
            Add("绯枪冲锋!", "Crimson Charge!", "緋槍突撃!");
            Add("龙骑落枪!", "Dragoon Slam!", "竜騎落槍!");
            Add("铁壁冲撞!", "Ironclad Ram!", "鉄壁突進!");
            Add("碎地震荡波!", "Earthshock Wave!", "砕地衝撃波!");
            Add("贯日狙击!", "Piercing Snipe!", "貫日狙撃!");
            Add("五芒天雷!", "Pentagram Bolt!", "五芒天雷!");
            Add("高空雷霆俯冲!", "Sky Thunder Dive!", "高空雷霆急降下!");
            Add("九天雷罚阵!", "Thunder Wrath!", "九天雷罰陣!");
            Add("瞬狱影杀!", "Shadow Execution!", "瞬獄影殺!");
            Add("绯月跨屏居合!", "Blood Moon Iai!", "緋月全画面居合!");
            Add("空蝉绯月剑雨!", "Crimson Blade Rain!", "空蝉緋月剣雨!");
            Add("撤步跳射!", "Backstep Shot!", "後退跳躍射撃!");
            Add("幻影折跃!", "Phantom Blink!", "幻影瞬移!");
            Add("冰雾闪现!", "Frost Blink!", "氷霧閃現!");
            Add("灵符瞬移!", "Talisman Warp!", "霊符瞬移!");
            Add("野狐炼狱火!", "Wild Hellfire!", "野狐煉獄火!");
            Add("狐火连弹!", "Foxfire Volley!", "狐火連弾!");
            Add("樱露甘霖!", "Sakura Dew!", "桜露甘露!");
            Add("花舞灵针!", "Petal Needles!", "花舞霊針!");
            Add("九霄落雷!", "Sky Lightning!", "九霄落雷!");
            Add("雷羽电矢!", "Thunder Feathers!", "雷羽電矢!");
            Add("熔岩狂暴冲锋!", "Magma Rage Charge!", "溶岩狂暴突撃!");
            Add("炼狱岩浆砸地!", "Magma Hell Slam!", "煉獄溶岩叩きつけ!");
            Add("极光冰柱阵!", "Aurora Ice Pillars!", "極光氷柱陣!");
            Add("霜月寒冰扇!", "Frost Crescent Fan!", "霜月寒氷扇!");
            Add("三连冰晶矛!", "Triple Ice Lances!", "三連氷晶矛!");
            Add("极寒狼跃扑杀!", "Frost Wolf Pounce!", "極寒狼跳躍!");
            Add("霜牙冰刃瞬斩!", "Frostfang Slash!", "霜牙氷刃瞬斬!");
            Add("回旋雷戟投掷!", "Boomerang Halberd!", "旋回雷戟投擲!");
            Add("九霄天罚雷阵!", "Celestial Storm!", "九霄天罰雷陣!");
            Add("瞬雷戟冲锋!", "Flash Halberd Charge!", "瞬雷戟突撃!");
            Add("彼岸瞬狱血斩!", "Higanbana Slash!", "彼岸瞬獄血斬!");
            Add("血月彼岸陨星阵!", "Blood Meteor Array!", "血月彼岸隕星陣!");
            Add("鬼神无惨 · 终焉血月斩!!", "Muzan · Final Blood Slash!!", "鬼神無惨・終焉血月斬!!");
            Add("手里剑三连!", "Triple Shuriken!", "手裏剣三連!");
            Add("追踪狐火!", "Homing Foxfire!", "追尾狐火!");
            Add("三连爆炎弹!", "Triple Firebombs!", "三連爆炎弾!");
            Add("回旋死神镰!", "Boomerang Scythe!", "旋回死神鎌!");
            Add("雷神天罚!!", "Storm Wrath!!", "雷神天罰!!");
            Add("雷羽青雷!", "Azure Bolt!", "雷羽蒼雷!");
            Add("九尾双狐火!!", "Twin Foxfire!!", "九尾双狐火!!");
            Add("炎尾狐火!", "Ember Foxfire!", "炎尾狐火!");
            Add("⚡ 天罚神雷!", "⚡ Sky Thunder!", "⚡ 天罰神雷!");
            Add("妖狐庇护", "Fox Ward", "妖狐庇護");
            Add("仙露", "Dew", "仙露");

            // Break, Capture & Combat Player Banners
            Add("★  破 防 眩 晕 ！  ★", "★  GUARD BROKEN!  ★", "★  破 防 気 絶 ！  ★");
            Add("护盾碎裂！护甲骤降 75% 且全伤害 ×1.55 爆发输出！",
                "Guard shattered! Armor -75% & ALL Damage ×1.55—unleash everything!",
                "護盾粉砕！装甲75%低下＆全ダメージ×1.55！一気に叩き込め！");
            Add("★ 虚弱可收服！按 [C] 祭出御灵葫芦！ ★", "★ WEAKENED! Press [C] for Golden Gourd! ★", "★ 虚弱状態！[C]で御霊瓢箪を投げろ！ ★");
            Add("★  野生灵兽陷入虚弱！  ★", "★  WILD SPIRIT WEAKENED!  ★", "★  野生霊獣が虚弱状態に！  ★");
            Add("快按 [C] 键（或点击下方按钮）祭出【御灵金葫芦】收服！",
                "Press [C] (or click below) to throw the [Golden Gourd] and capture it!",
                "[C]キー（または下のボタン）で【御霊金瓢箪】を放ち捕獲せよ！");
            Add("击败守林妖群后将【", "Clear the forest guards, weaken [", "守林妖群を一掃し【");
            Add("】打至 35% 血以下，按 [C] 祭出御灵金葫芦收服！", "] below 35% HP, then press [C] to capture!", "】のHPを35%以下に削り[C]で捕獲！");
            Add("高甲妖王连战开启【妖气重伤】！考验破甲穿透、走位与 [L] 见切，必掉高阶神装与全套圣材！",
                "High-Armor Boss Rush with [Grievous Wounds]! Master Armor Pen, Dodge & [L] Parry for guaranteed relics & full Boss mats!",
                "高装甲妖王連戦＋【妖気重傷】発動！破甲貫通・回避・[L]見切りで極上神装＆全聖材を獲得せよ！");
            Add("【无尽妖塔 · 高难试炼】", "[Endless Tower · High Trial]", "【無尽妖塔・高難度試練】");
            Add("【炼狱难度 · 双倍高阶爆率】", "[Hell Mode · 2× Drop Rate]", "【煉獄難度・高階ドロップ2倍】");
            Add("【普通难度】", "[Normal Mode]", "【通常難度】");
            Add("向右推进击破守关 Boss！", "Advance right to defeat the Stage Boss!", "右へ進み守護ボスを撃破せよ！");
            Add("野生灵兽尚未现身，先清空前方守林妖群！", "Wild Spirit hasn't appeared yet—clear the forest guards first!", "野生霊獣はまだ未出現。先の守林妖群を一掃しよう！");
            Add("野生灵兽灵力尚足（当前 ", "Spirit is still too strong (HP ", "野生霊獣の霊力が十分（残りHP ");
            Add("% 血）！请先削弱至 35% 血以下再按 [C] 收服！", "%)! Lower HP below 35% before pressing [C]!", "%）！35%以下に削ってから[C]で捕獲しよう！");
            Add("御灵金葫芦已用完！请回主城【神秘商店 · 狐铃娘】补充御灵葫芦！",
                "Out of Golden Gourds! Buy more from Korin at the Town Mystic Shop!",
                "御霊金瓢箪が切れた！城下町の【神秘商店・狐鈴娘】で補充しよう！");
            Add("★  御灵金葫芦 · 收妖结界展开！  ★", "★  GOLDEN GOURD · CAPTURE SEAL!  ★", "★  御霊金瓢箪・捕獲結界展開！  ★");
            Add("金色灵气漩涡正在收服【", "Golden spirit vortex capturing [", "黄金の霊気渦が【");
            Add("削弱血量至 35% 以下，按 [C] 祭出【御灵金葫芦】即可收服！",
                "Lower HP below 35% and press [C] to capture with [Golden Gourd]!",
                "HPを35%以下に削り[C]で【御霊金瓢箪】を放ち捕獲せよ！");
            Add("修罗回气", "Shura Recovery", "修羅回復");
            Add("区域肃清！向右前进 ▶", "Zone Cleared! Advance Right ▶", "エリア制圧！右へ進め ▶");
            Add("野生灵兽逃脱了！已补发御灵金葫芦 +1，下次打至 35% 以下按 [C] 收服！",
                "The Spirit escaped! Refunded +1 Golden Gourd—weaken below 35% next time!",
                "野生霊獣が逃走！御霊金瓢箪+1を返還。次回はHP35%以下で[C]捕獲！");
            Add("全套圣材", "All Boss Mats", "全聖材");
            Add("★ 首次破劫", "★ First Clear ", "★ 初回破劫 ");
            Add("！获【", "! Earned [", "！獲得：【");
            Add("★ 首次通关奖赏！获稀有【", "★ First Clear Bonus! Earned Rare [", "★ 初回クリア報酬！希少【");
            Add("★ 掉落【", "★ Dropped [", "★ ドロップ：【");
            Add("生命与灵力已全部回满 · 基础战力永久提升！", "HP & MP Fully Restored · Permanent Base Power Up!", "HP・MP全回復・基礎戦力が永続上昇！");
            Add("爆出装备：【", "Looted Gear: [", "装備ドロップ：【");
            Add("获得【", "Obtained [", "獲得：【");

            // Player Skills / Ultimate / Talisman Combat Callouts
            Add("灵力不足（需要 ", "Low MP (Needs ", "霊力不足（必要 ");
            Add("9 秒化身苍雷剑神：攻 +45% · 暴 +35% · 每 0.85 秒自动天雷轰杀！",
                "9s Thunder God Form: +45% ATK · +35% Crit · Auto-Lightning every 0.85s!",
                "9秒間【蒼雷剣神】覚醒：攻+45%・会心+35%・0.85秒毎に自動落雷！");
            Add("全屏血月爆破回血 ", "Fullscreen Blood Moon Nova! Heal ", "全画面血月爆破・HP回復 ");
            Add("！9 秒攻 +65% · 全程霸体 · 普攻附带血月剑波！", "! 9s +65% ATK · Super-Armor · Crimson Wave Slashes!", "！9秒間攻+65%・完全剛体・通常斬に血月剣波！");
            Add("绯月无双 · 剑意觉醒！", "Scarlet Musou · Awakened!", "緋月無双・剣意覚醒！");
            Add("8.5 秒内攻击 +50% · 暴击 +25% · 耗蓝减半！", "8.5s Aura: +50% ATK · +25% Crit · -50% MP Cost!", "8.5秒間：攻撃+50%・会心+25%・消費MP半減！");
            Add("尚未装备法宝（击败 Boss 掉落）", "No Talisman Equipped (Farm Bosses)", "法宝未装備（ボス撃破で獲得）");
            Add("九天青雷轰击全场妖鬼并重创破防！", "Azure Lightning blasts the entire arena & shatters guard!", "九天蒼雷が場内の妖鬼全域を轟撃＆大破防！");
            Add("金钟护体 4 秒减伤 75% · 震碎敌阵护盾！", "Golden Bell Shield: -75% DMG Taken (4s) & Guard Crush!", "金鐘護体4秒被ダメ75%減・敵陣の護盾粉砕！");
            Add("万刃吸魂 · 追踪重创并汲取生命！", "Soul Blades · Homing Barrage & Heavy Lifesteal!", "万刃吸魂・追尾重創＆生命吸収！");
            Add("清越神铃回复 ", "Sacred Bell Restores ", "清越神鈴で回復 ");

            // Town NPCs (MusouVisualFactory)
            Add("【烈火炼器坊 · 神兵强化】", "[Blazing Forge · Gear Smith]", "【烈火鍛冶場・神兵強化】");
            Add("炎铁师傅：哈哈！灵火炉烧得正旺，把你的好刀拿来锤到 +10 劈山断岳！",
                "Master Entetsu: Haha! The spirit furnace burns bright—bring your blade to forge!",
                "炎鉄親方：ハハッ！霊火炉は絶好調だ、愛刀を持ってきな、極限まで鍛えてやる！");
            Add("打开炼器行囊", "Open Bag & Forge", "装備・鍛冶を開く");
            Add("狐铃娘：客官里边请！万宝阁今日刚到一批高阶神兵与特惠强化石，快挑挑看～",
                "Korin: Welcome! Fresh high-tier relics, forge stones & arcane dust just arrived~",
                "狐鈴娘：いらっしゃいませ！本日入荷の極上神装と特価強化石、ぜひご覧ください～");
            Add("逛逛神秘商店", "Browse Mystic Shop", "神秘商店を見る");
            Add("【狐火神龛 · 妖玉祈愿】", "[Foxfire Shrine · Wish Gacha]", "【狐火神龕・妖玉祈願】");
            Add("白狐仙翁：呵呵，诚心持祈愿符与樱魂一拜，红品神器自有缘分降临！",
                "Elder White Fox: Offer your Wish Tickets with sincerity, and Mythic Relics shall answer!",
                "白狐仙翁：ホホッ、祈願符を捧げて祈れば、神器との縁が必ず訪れようぞ！");
            Add("前往妖玉祈愿", "Visit Wish Shrine", "妖玉祈願へ");
            Add("【百鬼征伐 · 出征大营】", "[Yokai Crusade · War Gate]", "【百鬼征伐・出陣営門】");
            Add("苍虎统领", "Commander Souko", "蒼虎統領");
            Add("苍虎统领：百鬼夜行逼近天守阁！展开征伐大地图，随我出阵斩妖除魔！",
                "Commander Souko: The Night Parade nears the Keep! Open the World Map and march out!",
                "蒼虎統領：百鬼夜行が天守閣へ迫っておる！征伐マップを開き、いざ出陣だ！");
            Add("展开征伐大地图", "Open World Map", "征伐マップを開く");

            // =========================================================================
            // G. ALL REMAINING MODALS IN MusouHUDManager.cs
            // =========================================================================
            // Save Archive Overlay
            Add("绯 樱 无 双 传", "SCARLET SAKURA MUSOU", "緋 桜 無 双 伝", true);
            Add("绯樱卷轴  ·  三档位独立存档管理", "Sakura Scrolls · 3-Slot Save Archive Manager", "緋桜巻物・3スロット独立セーブ管理", true);
            Add("✕  关 闭", "✕  CLOSE", "✕  閉 じ る", true);
            Add("★  3 个卷轴档位完全独立！可在空白档位新建开荒，绝不覆盖旧进度；删除档位需二次确认防误触！",
                "★ All 3 save slots are completely independent! Start fresh in any empty slot without overwriting old saves!",
                "★ 3つの巻物枠は完全独立！空き枠で新規開始しても旧データは上書きされず安心です！", true);
            Add("★  当前游玩【", "★ Currently Playing [", "★ プレイ中【");
            Add("】· 可随时手动保存、备份至其他空白档位，或无缝切换存档！",
                "] · Save manually, back up to another slot, or switch archives anytime!",
                "】・手動保存・別枠バックアップ・瞬時切替がいつでも可能！");
            Add("★ 当前正在游玩 ★", "★ ACTIVE SLOT ★", "★ 現在プレイ中 ★");
            Add("妖塔尚未挑战", "Tower Untested", "妖塔未挑戦");
            Add("收服灵宠：", "Pets Caught: ", "捕獲霊獣：");
            Add("持有樱魂：", "Souls: ", "所持桜魂：");
            Add("上次保存：", "Last Saved: ", "最終保存：");
            Add("▶ 继续此存档", "▶ Continue Save", "▶ この記録を続ける");
            Add("▶ 读取此存档", "▶ Load Save", "▶ この記録をロード");
            Add("⚠ 再次点击确认永久清空！", "⚠ Click Again to Delete!", "⚠ もう一度押すと完全削除！");
            Add("清空此档位", "Delete Slot", "枠を削除");
            Add("★ 立即保存到此档位", "★ Save to This Slot Now", "★ 今すぐこの枠へ保存");
            Add("⚠ 确认备份覆盖此档？", "⚠ Confirm Overwrite Backup?", "⚠ 上書きバックアップ確認？");
            Add("备份当前进度到此档", "Backup Current Here", "現在進行をここへ複製");
            Add("切换读取", "Switch & Load", "切替ロード");
            Add("当前游玩中", "Active Now", "プレイ中");
            Add("清空档位", "Clear Slot", "枠を削除");
            Add("档位\n", "Slot\n", "枠\n");
            Add("【空白卷轴】", "[Empty Scroll]", "【空白巻物】");
            Add("此卷轴空置！点击右侧即可开启 Lv.1 全新冒险，绝不会覆盖已有老存档！",
                "Empty Scroll! Click right to begin a fresh Lv.1 journey without touching other saves!",
                "空き巻物です！右のボタンで他データを残したままLv.1から新規冒険を開始できます！");
            Add("此卷轴空置！可将当前进度一键备份至此，或在此新开 Lv.1 冒险！",
                "Empty Scroll! Back up your current run here in one click, or start a new Lv.1 run!",
                "空き巻物です！現在の進行をバックアップするか、Lv.1から新規冒険を開始できます！");
            Add("★ 备份当前进度到此档位", "★ Backup Current Save Here", "★ 現在の進行をここへ保存");
            Add("＋ 在此档位新建开荒 (Lv.1)", "+ New Journey Here (Lv.1)", "＋ この枠で新規開始 (Lv.1)");
            Add("[F] 点击 · ", "[F] Click · ", "[F] クリック・");
            Add("（停手 4.5 秒自动归零）", "(Resets after 4.5s idle)", "（4.5秒静止でリセット）");

            // Bag Sub-Tabs 0/1/2/3 (Smelt, Synthesis, Blueprints, Transmog, Stat Breakdown)
            Add("★ 通关 ", "★ Cleared ", "★ クリア ");
            Add("★ 套装：", "★ Set: ", "★ セット：");
            Add("智能熔炼 ", "Smart Smelted ", "一括熔錬：");
            Add("闲置装备 →", " unused gear →", "個の不要装備 →");
            Add("背包已很整洁，暂无多余低阶重复装", "Bag is already tidy—no excess low-tier gear to smelt.", "行嚢は整理済です。熔錬対象の余剰装備はありません。");
            Add("★ 已炼至本品阶上限 ", "★ Max Enhanced for Tier ", "★ この品階の強化上限到達 ");
            Add("！（仙器+15 / 混沌鸿蒙+20） ★", "! (Immortal +15 / Chaos+ +20) ★", "！（仙器+15 / 混沌・鴻蒙+20）★");
            Add("【鸿蒙 · 无限破界 +", "[Primordial · ∞ Ascend +", "【鴻蒙・無限破界 +");
            Add("】（全属性 +22% 无上限！）", "] (ALL Stats +22% Infinite!)", "】（全能力+22%・上限なし！）");
            Add("当前神材库存：", "Boss Materials Stock: ", "所持ボス聖材：");
            Add("雷羽×", "Plume×", "雷羽×");
            Add("鬼角×", "Horn×", "鬼角×");
            Add("雷核×", "Core×", "雷核×");
            Add("血玉×", "Ruby×", "血玉×");
            Add("石×", "Stn×", "石×");
            Add("魂×", "Sl×", "魂×");
            Add("配方：", "Recipe: ", "レシピ：");
            Add("★ 立即锻造【", "★ FORGE NOW [", "★ 今すぐ鍛造【");
            Add("神材 / 资源不足", "Need Mats / Res", "聖材・資源不足");
            Add("✿  幻化外观预览（只改颜值 · 不损属性！）", "✿ Live Transmog Preview (Look Only · Full Stats Kept!)", "✿ 外観幻化プレビュー（見た目のみ変更・能力維持！）", true);
            Add("当前幻化太刀：", "Transmog Katana: ", "幻化太刀：");
            Add("当前幻化羽织：", "Transmog Outfit: ", "幻化羽織：");
            Add("（凡曾获得的装备造型均永久免费收录！）", "(Every gear look you ever obtain is permanently unlocked free!)", "（一度入手した装備の外観は永続無料収録！）");
            Add("一键还原为跟随当前穿戴装备", "Reset to Match Equipped Gear", "現在装備の外観へ一括復元");
            Add("已还原外观为跟随当前穿戴装备！", "Appearance reset to match currently equipped gear!", "外観を現在装備連動へ復元しました！");
            Add("太刀幻化衣橱（点击即刻锁定实时 Spine 武器造型）", "Katana Transmog Wardrobe (Click to lock live Spine weapon look)", "太刀幻化衣裳（クリックでSpine武器外観を即時変更）");
            Add("羽织礼装幻化衣橱（同步切换实机 Spine 礼装、兽耳与头像！）", "Outfit Transmog Wardrobe (Swaps live Spine outfit, ears & portrait!)", "羽織礼装幻化衣裳（Spine衣装・獣耳・アイコンを連動切替！）");
            Add("尚未收录【", "Not yet unlocked [", "未収録【");
            Add("】，获取过对应太刀后自动解锁！", "]—obtain the matching Katana to unlock!", "】、対応太刀の獲得で自動解放！");
            Add("】，获取过对应羽织后自动解锁！", "]—obtain the matching Armor to unlock!", "】、対応羽織の獲得で自動解放！");
            Add("太刀外观已幻化为【", "Katana transmogged to [", "太刀外観を【");
            Add("服饰外观已幻化为【", "Outfit transmogged to [", "衣装外観を【");
            Add("★ 当前幻化中", "★ ACTIVE LOOK", "★ 幻化適用中");
            Add("使用此外观", "Apply Look", "この外観を使用");
            Add("未收录造型", "Locked Look", "未収録外観");
            Add("流派【", "Class [", "流派【");
            Add("穿戴【秘宝】以上装备即可激活最多 4 条专属传奇战斗神通！",
                "Equip Epic+ gear to activate up to 4 unique Legendary Combat Passives!",
                "【秘宝】以上の装備着装で最大4つの伝説戦闘神通を発動！");

            // 7-Day Sign-In & Bounties
            Add("绯樱庆典 · 每日签到（", "Sakura Festival · Daily Sign-In (", "緋桜祭典・毎日ログイン（");
            Add("按现实日期每日 00:00 刷新  ·  累计现实签到 ", "Resets daily at real-world 00:00 · Total Check-ins: ", "現実時間00:00更新・累計ログイン ");
            Add("今日 (", "Today (", "本日 (");
            Add(") 已签领！距明日 00:00 解锁", ") Signed! Next reset for ", ") 受取済！明日00:00の");
            Add("还剩 ", " in ", "解放まで残り ");
            Add("今日日期：", "Today: ", "本日の日付：");
            Add("距次日 00:00 刷新还剩 ", "Next 00:00 reset in ", "次回00:00更新まで残り ");
            Add("★ 今日签到 · 领取", "★ SIGN IN · Claim ", "★ 本日ログイン・");
            Add("豪礼！ ★", " Reward! ★", "特典を受取！ ★");
            Add("✓ 今日已签到（明日 00:00 解锁", "✓ Signed Today (00:00 Unlocks ", "✓ 本日受取済（明日00:00解放：");
            Add("压轴大奖", " Grand Prize", "・目玉大賞");
            Add("累计", "Total ", "累計");
            Add("领", " Claim", "受取");
            Add("今日 ", "Today ", "本日 ");
            Add("已达成 ", "Done ", "達成済 ");

            // Wish Gacha Modals, Cutscenes, History & Drop Rates
            Add("★ 已触发软保底高概率 UP！", "★ SOFT PITY ACTIVE (RATE UP)!", "★ ソフト天井発動中・確率UP！");
            Add("【红品神器】（出红清零）", "[Mythic Relic] (Resets on Mythic)", "【神器】（獲得でリセット）");
            Add("【红品神器】！", "[Mythic Relic]!", "【神器】！");
            Add("紫/橙/红高阶装备", "Epic / Legendary / Mythic gear", "秘宝/史詩/神器装備");
            Add("（符不够时耗 ", "(Short tickets fill at ", "（祈願符不足時は");
            Add(" / 抽补差）", " / pull)", " / 回で補充）");
            Add("■ 红品 · 神器：1.2%", "■ Mythic Relic: 1.2%", "■ レッド・神器：1.2%");
            Add("■ 橙品 · 史诗：5.8%", "■ Legendary Gear: 5.8%", "■ オレンジ・史詩：5.8%");
            Add("(高阶武装)", "(High-Tier)", "(高階武装)");
            Add("■ 紫品 · 秘宝：18.0%", "■ Epic Gear: 18.0%", "■ パープル・秘宝：18.0%");
            Add("■ 蓝品 · 精良：75.0%", "■ Rare Gear: 75.0%", "■ ブルー・精良：75.0%");
            Add("(附强化石)", "(+Stones)", "(強化石付)");
            Add("本次【", "This [", "今回の【");
            Add("】需要 ", "] requires ", "】には ");
            Add("您当前拥有 ", "You currently have ", "現在の所持は ");
            Add("，还差 ", ", missing ", "、不足分は ");
            Add("是否消耗剩余 ", "Use remaining ", "残りの ");
            Add(" 补足并立即祈愿？", " to cover & Wish now?", " で補充して今すぐ祈願しますか？");
            Add("您当前暂无祈愿符，本次【", "No Wish Tickets left! This [", "祈願符がありません。今回の【");
            Add("】需补足 ", "] requires ", "】には ");
            Add("是否消耗 ", "Spend ", "消費：");
            Add(" / 抽）进行祈愿？", " / pull) to Wish?", " / 回）で祈願しますか？");
            Add("本次消耗：", "Total Cost: ", "今回の消費：");
            Add("（当前灵玉：", "(Current Jade: ", "（所持霊玉：");
            Add("绯月灵玉不足！还差 ", "Not enough Spirit Jade! Need ", "緋月霊玉不足！あと ");
            Add("（通过首通关卡、悬赏、签到、登塔获取！）", " more (Earn via First Clears, Bounties, Sign-In & Tower!)", " 必要（初回クリア・懸賞・ログイン・妖塔で獲得！）");
            Add("★  苍穹赤星降世 · 绝世红品神器现身！！  ★", "★  CRIMSON METEOR · MYTHIC RELIC DESCENDS!!  ★", "★  蒼穹赤星降臨・絶世レッド神器出現！！  ★");
            Add("★  金芒破晓 · 橙品史诗降临！  ★", "★  GOLDEN DAWN · LEGENDARY GEAR ARRIVES!  ★", "★  金芒破暁・オレンジ史詩降臨！  ★");
            Add("✦  紫电惊鸿 · 秘宝降临！  ✦", "✦  VIOLET FLASH · EPIC GEAR ARRIVES!  ✦", "✦  紫電驚鴻・パープル秘宝降臨！  ✦");
            Add("✦  星河祈愿 · 灵玉降神  ✦", "✦  STARLIGHT WISH · BLESSING DESCENDS  ✦", "✦  星河祈願・霊玉降神  ✦");
            Add("★  绝世红品神器降临 · 欧气冲天！！  ★", "★  MYTHIC RELIC OBTAINED · INCREDIBLE LUCK!!  ★", "★  絶世神器降臨・神引き達成！！  ★");
            Add("★  史诗出金 · 妖玉祈愿大丰收！  ★", "★  GOLDEN PULL · LEGENDARY HAUL!  ★", "★  史詩獲得・妖玉祈願大豊収！  ★");
            Add("✦  十连祈愿结果揭晓  ✦", "✦  10× WISH RESULTS  ✦", "✦  10連祈願結果発表  ✦");
            Add("✦  祈愿降神 · 【", "✦  WISH RESULT · [", "✦  祈願結果・【");
            Add("附赠强化石 +", "Bonus Forge Stones +", "おまけ強化石 +");
            Add("★ 红品神器大保底已触发并自动清零！（下一轮 50 抽保底重新计数）",
                "★ Mythic Hard Pity triggered & reset! (New 50-pull cycle started)",
                "★ 神器大天井発動＆リセット！（新たな50回カウント開始）");
            Add("已累计 ", "Total ", "累計 ");
            Add(" · 距【红品神器】大保底还剩 ", " · Mythic Hard Pity in ", "・【神器】大天井まで残り ");
            Add("已自动收入神兵行囊！", "Added to Gear Bag!", "神兵行嚢へ自動収納！");
            Add("返回祈愿神坛", "Back to Shrine", "祈願祭壇へ戻る");
            Add("前往行囊换装强化", "Open Bag & Forge", "行嚢で装備・強化");
            Add("再来 10 连！ ▶", "Wish ×10 Again! ▶", "もう一度10連！ ▶");
            Add("再来 1 次！ ▶", "Wish ×1 Again! ▶", "もう一度1回！ ▶");
            Add("祈愿历史记录（总计 ", "Wish History (Total ", "祈願履歴（累計 ");
            Add(" · 当前红品保底 ", " · Mythic Pity ", "・現在神器天井 ");
            Add("暂无祈愿记录，点击【祈愿 1 次】或【祈愿 10 次】开启您的欧皇之旅！",
                "No wishes yet! Click [Wish ×1] or [Wish ×10] to begin!",
                "履歴なし。【1回祈願】または【10回祈願】で始めましょう！");
            Add("关闭记录", "Close History", "履歴を閉じる");
            Add("妖玉祈愿 · 概率公示与保底规则", "Wish Gacha · Drop Rates & Pity Rules", "妖玉祈願・排出確率と天井ルール");
            Add("【基础出货概率（越稀有概率越低）】", "[Base Drop Rates (Rarer = Lower Rate)]", "【基本排出確率（高レアほど低確率）】");
            Add("● 红品 · 绝世神器：1.2%（含绝世太刀、战衣、饰品与绯月妖葫芦）", "● Mythic Relic: 1.2% (Top Katanas, Armor, Charms & Crimson Gourd)", "● 神器（赤）：1.2%（絶世太刀・聖鎧・飾品・緋月妖瓢箪）");
            Add("● 红品 · 绝世神器：1.2%", "● Mythic Relic: 1.2%", "● 神器（赤）：1.2%");
            Add("（含绝世太刀、战衣、饰品与绯月妖葫芦）", " (Top Katanas, Armor, Charms & Crimson Gourd)", "（絶世太刀・聖鎧・飾品・緋月妖瓢箪）");
            Add("● 橙品 · 史诗武装：5.8%", "● Legendary Gear: 5.8%", "● 史詩（橙）：5.8%");
            Add("（霓虹苍雷、圣殿武装、高阶主动法宝）", " (Neon Thunder, Paladin Armor & High Talismans)", "（ネオン蒼雷・聖殿武装・高階発動法宝）");
            Add("● 紫品 · 秘宝装备：18.0%", "● Epic Gear: 18.0%", "● 秘宝（紫）：18.0%");
            Add("（穿戴即可实时改变雪音外观）", " (Equips to change Yukine's live Spine skin)", "（装備で雪音のSpine外観をリアルタイム変化）");
            Add("● 蓝品 · 精良装备：75.0%", "● Rare Gear: 75.0%", "● 精良（青）：75.0%");
            Add("（多余蓝装可回行囊一键熔炼换强化石！）", " (Smart-Smelt extras in Bag for Forge Stones & Dust!)", "（余剰装備は行嚢で一括熔錬して強化石＆玄砂に！）");
            Add("【双保底机制与清零规则】", "[Dual Pity & Reset Rules]", "【二重天井とリセット規定】");
            Add("红品大保底（50 抽必出）", "Mythic Hard Pity (50 Pulls)", "神器大天井（50回確定）");
            Add("：连续 37 抽未出红品时，从第 38 抽起每抽大幅提升出红概率；", ": After 37 pulls without Mythic, rate ramps steeply from Pull #38;", "：37回連続未排出で38回目から確率大幅上昇；");
            Add("最多第 50 抽 100% 必出【红品神器】！一旦获得红品神器，大保底计数立即清零。", "Pull #50 guarantees a [Mythic Relic]! Counter resets immediately upon pulling Mythic.", "最大50回目で【神器】100%確定！獲得時に大天井カウントは即リセット。");
            Add("秘宝小保底（10 抽必出）", "Epic+ Pity (10 Pulls)", "秘宝小天井（10回確定）");
            Add("：每 10 抽必定获得至少 1 件紫品/橙品/红品装备（出货清零）。", ": Every 10 pulls guarantees at least 1 Epic / Legendary / Mythic item (resets on hit).", "：10回ごとに最低1個は秘宝/史詩/神器が確定（獲得でリセット）。");
            Add("祈愿符补差规则", "Spirit Jade Auto-Fill", "祈願符補充ルール");
            Add("：优先消耗祈愿符；数量不足时弹窗提示按 160 绯月灵玉/张 补差（灵玉通过首通/悬赏/签到/登塔获取）。", ": Uses Wish Tickets first; short tickets prompt to top up at 160 Spirit Jade each (earned in-game).", "：祈願符を優先消費。不足時は1枚160緋月霊玉で補充確認（霊玉は初回クリア・懸賞・ログイン・妖塔で獲得）。");
            Add("我明白了", "Got It", "了解しました");

            // Endless Demon Tower
            Add("无尽妖塔（最高", "Endless Tower (Best ", "無尽妖塔（最高");
            Add(" · 开启【妖气重伤】(-45%吸血)", " · [Grievous Wounds] (-45% Leech)", "・【妖気重傷】発動(-45%吸血)");
            Add("必爆圣器/混沌/鸿蒙神装！", "Guaranteed Divine / Chaos / Primordial!", "聖器・混沌・鴻蒙神装確定ドロップ！");
            Add("必爆仙器/圣器神装！", "Guaranteed Immortal / Divine Gear!", "仙器・聖器神装確定ドロップ！");
            Add("高爆高阶秘宝/史诗/神器！", "High-Rate Epic / Legendary / Mythic!", "高確率で秘宝・史詩・神器ドロップ！");
            Add("（堆高破甲穿透或真伤破局！）", " (Stack Armor Pen or True DMG to break through!)", "（破甲貫通や真ダメージで突破せよ！）");
            Add("【奇数层悬赏 · 必赠祈愿符 ×1】", "[Odd-Floor Bounty · +1 Wish Ticket] ", "【奇数層懸賞・祈願符×1確定】");
            Add("【无尽重天 · 突破极限】", "[Endless Realms · Beyond Limits] ", "【無尽重天・限界突破】");
            Add("，通达 20 层后开启无限高层挑战！", " — Clear Floor 20 to unlock infinite realms!", "、20層突破で無限高層へ挑戦解放！");

            // Talisman Hall
            Add("四大镇魂法宝阁   ·   按 [Q] 键释放专属法宝大招，击败对应关底 Boss 爆出高阶极品法宝！",
                "4 Boss Signature Talismans · Press [Q] in battle to unleash! Defeat Stage Bosses to loot higher tiers!",
                "四大鎮魂法宝閣・[Q]キーで専用法宝大技を発動！対応ボス撃破で高階法宝を獲得！", true);
            Add("青樱净魂 · 回复震退", "Sakura Cleanse · Heal & Knockback", "青桜浄魂・回復撃退");
            Add("第一/二关 Boss 掉落", "Drops from Stage 1 / 2 Boss", "第一・二関ボスドロップ");
            Add("九天青雷 · 全场轰击", "Sky Thunder · Full-Arena Strike", "九天蒼雷・全域轟撃");
            Add("第三关天狗 / 签到第6日", "Stage 3 Tengu / Day 6 Sign-In", "第三関天狗 / 6日目ログイン");
            Add("金钟护体 · 减伤震慑", "Golden Bell · 75% DMG Shield", "金鐘護体・被ダメ軽減震懾");
            Add("第四关骸炎 Boss 掉落", "Drops from Stage 4 Boss Gaien", "第四関ボス骸炎ドロップ");
            Add("绯月血刃 · 追踪吸血", "Blood Blades · Homing Leech", "緋月血刃・追尾吸血");
            Add("第六关终局 Boss 胧月", "Drops from Boss Oborozuki", "剣鬼・朧月ボスドロップ");
            Add("★ 当前出战法宝", "★ EQUIPPED RELIC", "★ 現在装備中の法宝");
            Add("】已收录 · ", "] Owned · ", "】収録済・");
            Add("尚未解锁", "Not Unlocked", "未解放");
            Add("【法宝神通】", "[Talisman Skill]", "【法宝神通】");
            Add("【属性增幅】", "[Stat Bonus]", "【ステータス強化】");
            Add("【获取途径】", "[How to Obtain]", "【入手方法】");
            Add("当前已穿戴 ✓", "Equipped ✓", "装備中 ✓");
            Add("立即装备此法宝", "Equip Talisman", "この法宝を装備");
            Add("击败 Boss 解锁", "Defeat Boss to Unlock", "ボス撃破で解放");
            Add("已装备主动法宝【", "Equipped Talisman [", "発動法宝【");

            // Bestiary & Mystic Shop
            Add("百鬼妖录（已收录 ", "Yokai Bestiary (Unlocked ", "百鬼妖録（収録済 ");
            Add("图鉴永久战力加成：攻击 +", "Permanent Codex Bonus: ATK +", "図鑑永続戦力ボーナス：攻撃 +");
            Add("  ·  生命 +", " · HP +", "・HP +");
            Add("绝技：", "Skills: ", "絶技：");
            Add("掉落：", "Drops: ", "ドロップ：");
            Add("未收录 · ", "Locked · ", "未収録・");
            Add("✓ 攻 +", "✓ ATK +", "✓ 攻 +");
            Add(" · 血 +", " · HP +", "・HP +");
            Add("★ 今日免费刷新货架（", "★ Free Daily Restock (", "★ 本日無料更新（");
            Add("已使用今日免费刷新！万宝阁货架焕然一新！", "Used today's free restock! Mystic Shop refreshed!", "本日の無料更新を使用！万宝閣の商品が一新されました！");
            Add("樱魂不足 120，去刷关或领悬赏再来刷新吧！", "Need 120 Souls to restock—run stages or claim bounties!", "桜魂が120不足。ステージ攻略や懸賞で集めましょう！");
            Add("万宝阁货架已焕新！快看看有没有心仪的橙红神兵！", "Mystic Shop restocked! Check out the fresh relics!", "万宝閣の商品棚を更新しました！逸品をチェック！");
            Add("✓  已购入 · 点击左侧可刷新货架", "✓ Purchased · Click left to Restock", "✓ 購入済・左側で商品棚を更新");
            Add("不足", " Short", "不足");

            // Spirit Pet Sanctuary, Evolution Ceremony & Capture Victory
            Add("闯【灵兽秘境】打残灵兽按 [C] 收服！喂养至 ", "Enter [Spirit Pet Realms], weaken wild pets & press [C] to capture! Raise to ", "【霊獣秘境】で弱らせ[C]で捕獲！育成して");
            Add(" 永久蜕变为二阶仙灵真身！", " to evolve into Stage 2 Awakened Form!", "で二段階仙霊真身へ永続進化！");
            Add("【未收服】", "[Uncaught] ", "【未捕獲】");
            Add("秘境：", "Realm: ", "秘境：");
            Add("★ 随行出战 · ", "★ ACTIVE PET · ", "★ 随行出陣中・");
            Add("★ 二阶真身 · ", "★ AWAKENED · ", "★ 二段真身・");
            Add("一阶幼态 · ", "Stage 1 · ", "一段幼態・");
            Add("秘境待收服 · ", "Catch in Realm · ", "秘境で捕獲・");
            Add("一阶 · ", "Stage 1 · ", "一段・");
            Add("★ 已进化 ★", "★ EVOLVED ★", "★ 進化済 ★");
            Add("Lv.5 进化", "Lv.5 Evo", "Lv.5進化");
            Add("二阶真身", "Awakened Form", "二段真身");
            Add("请前往【", "Visit [", "まず【");
            Add("】用御灵葫芦收服", "] & capture with Golden Gourd", "】で御霊瓢箪を使い捕獲");
            Add("二阶仙灵真身（全光环 ×1.25） ★", "Awakened Form (All Aura ×1.25) ★", "二段仙霊真身（全光環×1.25）★");
            Add("蜕变进化为【", "evolve into [", "【");
            Add("【随行光环（", "[Companion Aura (", "【随行光環（");
            Add(" · 进化×1.25", " · Evo ×1.25", "・進化×1.25");
            Add("· 攻 +", "· ATK +", "・攻 +");
            Add("· 血 +", "· HP +", "・HP +");
            Add("· 暴 +", "· Crit +", "・会心 +");
            Add("前往【", "Enter [", "【");
            Add("】秘境收服 ▶", "] Realm to Catch ▶", "】秘境で捕獲 ▶");
            Add("提示：御灵金葫芦为 0，可先去【神秘商店】购买后再来收服！",
                "Tip: 0 Golden Gourds left—buy more at the [Mystic Shop] first!",
                "ヒント：御霊金瓢箪が0個です。【神秘商店】で購入してから挑みましょう！");
            Add("秘境玩法：压血至 35% 以下按 [C] 祭出御灵葫芦收服！",
                "How to Catch: Lower HP below 35% & press [C] to throw a Gourd!",
                "秘境ルール：HP35%以下に削って[C]で御霊瓢箪を投げ捕獲！");
            Add("随行出战中 ✓", "Deployed ✓", "出陣中 ✓");
            Add("设为随行灵宠", "Deploy Pet", "随行霊獣に設定");
            Add("闯【", "Farm [", "【");
            Add("】刷丹 ▶", "] Essence ▶", "】で丹集め ▶");
            Add("★ 已满级 Lv.10 仙灵巅峰 ★", "★ MAX Lv.10 CELESTIAL PEAK ★", "★ 最大Lv.10 仙霊極致 ★");
            Add("★ 蜕变进化 → ", "★ EVOLVE → ", "★ 蛻変進化 → ");
            Add("仙灵突破 → ", "Ascend → ", "仙霊突破 → ");
            Add("喂养升级 → ", "Feed & Level → ", "育成強化 → ");
            Add(" · 进化丹6折", " · 40% Off w/ Essence", "・進化丹4割引");
            Add("】仙灵血脉觉醒中……  ★", "] Celestial Bloodline Awakening... ★", "】仙霊血脈覚醒中…… ★");
            Add("★   仙 灵 蜕 变 进 化 ！   ★", "★  CELESTIAL PET EVOLUTION!  ★", "★   仙 霊 蛻 変 進 化 ！   ★");
            Add("★ 二阶仙灵真身永久解锁！实机 Spine 骨骼形态全面蜕变！",
                "★ Stage 2 Awakened Form permanently unlocked! Live Spine rig evolved!",
                "★ 二段階仙霊真身を永続解放！実機Spine形態が完全進化！");
            Add("全被动光环属性 ×1.25", "All Passive Aura Stats ×1.25", "全パッシブ光環能力 ×1.25");
            Add("主动技能升级觉醒", "Active Skill Awakened", "発動スキル強化覚醒");
            Add("主城与战斗全程环绕仙灵神环！", "Radiates a Celestial Halo in Town & Combat!", "城下町・戦闘ともに仙霊神環が常時展開！");
            Add("收下二阶仙灵真身，随行出战！", "Accept Awakened Form & Deploy!", "二段仙霊真身を受け取り出陣！");

            // Capture Victory, Combat HUD Short Labels, Victory/Defeat, Dialogue Prompt
            Add("★ 已保存至【", "★ Saved to [", "★ 保存完了：【");
            Add("已恢复全部默认战斗按键！", "All combat keybindings reset to default!", "戦闘キー設定を全てデフォルトへ復元！");
            Add("升龙斩", "Rising", "昇龍斬", true);
            Add("火魔闪", "Blaze", "火魔閃", true);
            Add("樱刃雨", "Sakura", "桜刃雨", true);
            Add("无双爆", "Musou", "無双爆", true);
            Add("★ [C] 祭出御灵金葫芦收服！（", "★ [C] Throw Golden Gourd to Catch! (", "★ [C] 御霊金瓢箪で捕獲！（");
            Add(" · 凯旋而归  ★", " · TRIUMPHANT VICTORY ★", "・凱旋勝利 ★");
            Add("评级 ", "Rank ", "評価 ");
            Add("整军强化 · 再战强敌！", "Regroup, Forge & Strike Back!", "装備を鍛えて再挑戦！");
            Add("，已全部自动收入行囊）：", " — All Auto-Sent to Bag):", "・全て行嚢へ自動収納）：");
            Add("通关奖励已全部发放！回樱花主城炼器强化或祈愿抽装战力飙升！",
                "All clear rewards granted! Forge gear or Wish in Town to skyrocket your Power!",
                "クリア報酬を全支給！城下町で錬器強化や祈願を行って戦力を上げよう！");
            Add("提示：回主城强化神兵、点高技能或祈愿抽装后再来挑战！",
                "Tip: Return to Town to enhance gear, upgrade skills, or Wish before retrying!",
                "ヒント：城下町で神兵強化・絶技育成・祈願をして再挑戦しよう！");
            Add("★ 新收服灵宠 · ", "★ NEW PET CAUGHT · ", "★ 新規霊獣捕獲・");
            Add("★ 灵气共鸣 · ", "★ SPIRIT RESONANCE · ", "★ 霊気共鳴・");
            Add("★  御灵金葫芦 · 收服大成功！  ★", "★  GOLDEN GOURD · CAPTURE SUCCESS!  ★", "★  御霊金瓢箪・捕獲大成功！  ★");
            Add("★  灵气共鸣 · 炼成进化丹！  ★", "★  SPIRIT RESONANCE · EVO ESSENCE REFINED!  ★", "★  霊気共鳴・進化丹錬成！  ★");
            Add("收服用时 ", "Capture Time ", "捕獲時間 ");
            Add("剩余御灵金葫芦", "Golden Gourds Left", "残り御霊金瓢箪");
            Add("进化丹", "Evo Essence", "進化丹");
            Add("【进化预告：Lv.5 仙灵蜕变】", "[Evolution Preview: Lv.5 Awakening]", "【進化予告：Lv.5 仙霊蛻変】");
            Add("在主城【灵宠仙苑】喂养【", "Feed [", "城下町の【霊獣仙苑】で【");
            Add("】升至 Lv.5，", "] to Lv.5 in the Pet Sanctuary,", "】をLv.5まで育てると、");
            Add("即可彻底蜕变进化为二阶真身：", "to permanently evolve into Stage 2 Form:", "二段階真身へと完全進化します：");
            Add("（消耗 1 颗灵宠进化丹享半价升级优惠！）", "(Use 1 Evo Essence for discounted leveling & Lv.5+ breakthroughs!)", "（霊獣進化丹1個消費で割引強化＆Lv.5以降突破！）");
            Add("前往灵宠仙苑查看 / 进化 ▶", "Open Pet Sanctuary / Evolve ▶", "霊獣仙苑で確認・進化 ▶");
            Add("再闯本秘境刷进化丹", "Re-Run Realm for Essence", "秘境に再挑戦して丹集め");
            Add("返回樱花主城", "Return to Sakura Town", "桜花城下町へ戻る");
            Add("✦  点击画面或按 [空格 / Enter] 继续对话    ·    [Esc] 跳过  ✦",
                "✦ Click or Press [Space / Enter] to Continue   ·   [Esc] Skip ✦",
                "✦ クリックまたは [Space / Enter] で次へ   ·   [Esc] スキップ ✦", true);
            Add("已绑定新按键：", "Bound new key: ", "新キーを登録：");
            Add("★ 新的一天（00:00）已到！每日签到、悬赏与万宝阁免费刷新已重置！ ★",
                "★ New Day (00:00)! Daily Sign-In, Bounties & Free Shop Restock Reset! ★",
                "★ 新しい一日（00:00）！ログイン・毎日懸賞・万宝閣無料更新がリセット！ ★");
            Add("【★ 虚弱可收服！立即按 [C] 祭出御灵金葫芦！ ★】",
                "[★ WEAKENED! Press [C] NOW for Golden Gourd! ★]",
                "【★ 虚弱状態！今すぐ[C]で御霊金瓢箪を投げろ！ ★】");
            Add("【灵兽秘境 · 削弱至 35% 血量以下按 [C] 收服】",
                "[Pet Realm · Weaken below 35% HP & Press [C] to Catch]",
                "【霊獣秘境・HP35%以下まで削り[C]で捕獲】");
            Add("妖王 · ", " Overlord · ", "妖王・");
            Add("★ 野生灵兽已陷入虚弱！按 [C] 祭出御灵金葫芦收服！ ★",
                "★ Wild Spirit Weakened! Press [C] to Throw Golden Gourd! ★",
                "★ 野生霊獣が虚弱状態！[C]で御霊金瓢箪を投げて捕獲！ ★");
            Add("野生灵兽剩余血量 ", "Wild Spirit HP ", "野生霊獣残りHP ");
            Add("（≤35% 可收服）", " (≤35% Catchable)", "（≤35%で捕獲可）");
            Add("将灵兽打至 35% 血以下按 [C] 收服", "Lower Spirit below 35% HP & Press [C] to Catch", "HP35%以下に削り[C]で捕獲");
            Add("· 灵力上限：+", "· Max MP: +", "・最大MP：+");
            Add("· 灵力回复：+", "· MP Regen: +", "・MP回復：+");

            // =========================================================================
            // H. ALL TOASTS, ERRORS & FEEDBACK IN MusouSaveSystem.cs
            // =========================================================================
            Add("当前无有效进度", "No active save data", "有効なセーブデータがありません");
            Add("已保存至【", "Saved to [", "保存完了：【");
            Add("★ 已手动保存至当前【", "★ Manually saved to [", "★ 現在の枠へ手動保存：【");
            Add("★ 已备份当前进度至【", "★ Backed up current save to [", "★ 現在の進行を複製保存：【");
            Add("（原档位安全保留！）", " (Original slot safely kept!)", "（元の記録は安全保持！）");
            Add("保存失败：", "Save failed: ", "保存失敗：");
            Add("已清空【", "Cleared [", "削除完了：【");
            Add("已永久清空【", "Permanently cleared [", "完全削除完了：【");
            Add("删除失败：", "Delete failed: ", "削除失敗：");
            Add("已载入【", "Loaded [", "ロード完了：【");
            Add("已在【", "Started fresh in [", "新規開始：【");
            Add("】开启全新冒险！原其他档位安全保留！", "]! Other save slots remain untouched!", "】で新たな冒険開始！他枠は安全保持！");

            // Class & Skill Toasts
            Add("转职前置未达成！解锁【", "Class milestone locked! Unlocking [", "転職条件未達成！【");
            Add("悟道残卷不足！转职【", "Not enough Mastery Scrolls! Unlocking [", "悟道残巻不足！転職【");
            Add("（击败 Boss / 悬赏获取）", " (Farm Bosses / Bounties)", "（ボス撃破・懸賞で獲得）");
            Add("，击败 Boss / 悬赏获取）", " — Farm Bosses / Bounties)", "・ボス撃破・懸賞で獲得）");
            Add("，击败 Boss / 每日悬赏产出）", " — Farm Bosses / Daily Bounties)", "・ボス撃破・毎日懸賞で獲得）");
            Add("樱魂不足！解锁转职流派【", "Not enough Souls! Unlocking [", "桜魂不足！流派転職【");
            Add("★ 转职成功！解锁新流派【", "★ CLASS UNLOCKED! [", "★ 転職成功！新流派【");
            Add("】并已装配全套专属绝学！ ★", "] & Equipped Full Class Skills! ★", "】を解放し専用絶技を一括編成！ ★");
            Add("★ 已切换至【", "★ Switched to [", "★ 流派切替：【");
            Add("】流派！", "] Class! ", "】！");
            Add(" 已激活！", " Active!", " 発動中！");
            Add("该技能无法装配至此槽位", "This skill cannot fit that slot", "このスキルはそのスロットに編成不可");
            Add("请先达成条件并转职【", "Meet the milestone & unlock [", "先に条件達成＆転職【");
            Add("后即可自由装配【", " to freely equip [", "で自由編成可能：【");
            Add("已将 [", "Equipped [", "スロット[");
            Add("] 键绝学替换为【", "] skill → [", "]の絶技を変更：【");

            // Pet Toasts
            Add("尚未收服【", "Not caught yet: [", "未捕獲：【");
            Add("】！请先前往【", "]! Visit [", "】！先に【");
            Add("】秘境削弱并用御灵葫芦收服！", "] Realm to weaken & catch with Golden Gourd!", "】秘境で弱らせ御霊瓢箪で捕獲！");
            Add("灵宠【", "Spirit Pet [", "霊獣【");
            Add("】已伴随雪音出战！", "] is now deployed alongside Yukine!", "】が雪音と共に出陣！");
            Add("★ 收服成功！野生灵兽【", "★ CAPTURED! Wild Spirit [", "★ 捕獲成功！野生霊獣【");
            Add("】已归入灵宠仙苑！（附赠灵宠进化丹 +1）", "] joined the Sanctuary! (+1 Evo Essence Bonus)", "】が霊獣仙苑へ加入！（進化丹+1付）");
            Add("★ 灵气共鸣收服！转化为【", "★ Spirit Resonance! Converted into [", "★ 霊気共鳴捕獲！変換：【");
            Add("】与【", "] & [", "】＆【");
            Add("】收服该灵宠！", "] to capture this Spirit Pet first!", "】で捕獲してください！");
            Add("】已达满级 Lv.10 仙灵巅峰！", "] has reached Max Lv.10 Celestial Peak!", "】は最大Lv.10に到達済です！");
            Add("二阶蜕变/高阶突破必须消耗【灵宠进化丹 ×1】！请去灵兽秘境重复收服灵兽炼丹！",
                "Stage 2 Evolution / Lv.5+ requires [Evo Essence ×1]! Re-run Pet Realms to refine Essence!",
                "二段進化・Lv.5以上突破には【霊獣進化丹×1】が必須！霊獣秘境で重複捕獲しよう！");
            Add("樱魂不足！喂养升级需要 ", "Not enough Souls! Feeding requires ", "桜魂不足！育成には ");
            Add("★ 仙灵蜕变进化！【", "★ PET EVOLVED! [", "★ 仙霊蛻変進化！【");
            Add("】进化为二阶真身【", "] evolved into [", "】が二段真身【");
            Add("】！全属性 ×1.25！", "]! All Aura Stats ×1.25!", "】へ進化！全能力×1.25！");
            Add("】升至 ", "] leveled up to ", "】が上昇：");
            Add("（消耗 1 颗进化丹半价突破）", " (1 Evo Essence used for discounted upgrade)", "（進化丹1個で割引突破）");

            // Gem, Reforge, Lock, Synthesis, Blueprint & Forge Toasts
            Add("请先选择一件装备", "Please select a piece of gear first", "先に装備を1つ選択してください");
            Add("无效妖玉类型", "Invalid Jade Gem type", "無効な妖玉タイプです");
            Add("】已强化至满级 Lv.5！", "] is already Max Lv.5!", "】は最大Lv.5です！");
            Add("樱魂不足（需要 ", "Not enough Souls (Needs ", "桜魂不足（必要 ");
            Add("】镶嵌的【", "]'s socketed [", "】に装着中の【");
            Add("已为【", "Socketed [", "装着完了：【");
            Add("】镶嵌【", "] with [", "】に【");
            Add("仅【紫品秘宝】以上装备拥有专属传奇神通特技可洗炼！",
                "Only Epic+ gear has a Legendary Passive that can be rerolled!",
                "【秘宝】以上の装備のみ伝説神通を洗錬可能！");
            Add("洗炼玄砂不足（洗神通需 ", "Not enough Reforge Dust (Passive reroll needs ", "洗錬玄砂不足（神通洗錬には ");
            Add("，熔炼多余装备或击杀 Boss 产出！）", " — Smelt extra gear or defeat Bosses!)", "・余剰装備熔錬やボス撃破で獲得！）");
            Add("樱魂不足（洗神通需 ", "Not enough Souls (Passive reroll needs ", "桜魂不足（神通洗錬には ");
            Add("★ 神通洗炼成功！新特技：【", "★ Passive Rerolled! New: [", "★ 神通洗錬成功！新特技：【");
            Add("特技已刷新！", "Passive rerolled!", "特技を更新しました！");
            Add("无效词条槽位", "Invalid sub-stat slot", "無効な副詞条スロット");
            Add("至少需保留 1 条未锁定副词条才能进行洗炼！", "Leave at least 1 sub-stat unlocked to reroll!", "洗錬するには最低1枠を未ロックにしてください！");
            Add("🔒 已锁定副词条 ", "🔒 Locked sub-stat: ", "🔒 副詞条ロック：");
            Add("（洗炼时永久保留！）", " (Kept during rerolls!)", "（洗錬時に保持！）");
            Add("🔓 已解锁该条副词条", "🔓 Unlocked that sub-stat line", "🔓 副詞条ロック解除");
            Add("仅【精良】以上装备拥有多条随机副词条！", "Only Rare+ gear rolls random sub-stats!", "【精良】以上の装備のみ副詞条を持ちます！");
            Add("所有副词条均已锁定，请先解锁至少 1 条！", "All sub-stats are locked—unlock at least 1 first!", "全副詞条がロック中！最低1枠解除してください！");
            Add("洗炼玄砂不足（定向洗炼需 ", "Not enough Reforge Dust (Targeted reroll needs ", "洗錬玄砂不足（定向洗錬には ");
            Add("，熔炼蓝紫以上冗余装备可大量获取！）", " — Smelt Rare+ extras for plenty of Dust!)", "・精良以上の余剰装備熔錬で大量獲得！）");
            Add("樱魂不足（定向洗炼需 ", "Not enough Souls (Targeted reroll needs ", "桜魂不足（定向洗錬には ");
            Add("★ 锁定洗炼成功！消耗 ", "★ Locked Reroll Done! Spent ", "★ ロック洗錬成功！消費 ");
            Add("保留 ", ", kept ", "・保持 ");
            Add("词条，其余 ", " & rerolled ", "、残り ");
            Add("已重铸！", "!", "を洗錬！");
            Add("★ 副词条重铸完成！快看看是否洗出 ★S 极品满值！", "★ Sub-stats rerolled! Check for ★S max rolls!", "★ 副詞条洗錬完了！★S極上値をチェック！");
            Add("🔒 已锁定【", "🔒 Locked [", "🔒 ロック完了：【");
            Add("】（防一键熔炼与合成消耗）", "] (Protected from Smart Smelt & Synthesis)", "】（一括熔錬・合成から保護）");
            Add("🔓 已解锁【", "🔓 Unlocked [", "🔓 ロック解除：【");
            Add("存档无效", "Invalid save data", "無効なセーブデータ");
            Add("未穿戴且未锁定的【", "Unequipped & unlocked [", "未装備＆未ロックの【");
            Add("】不足 ", "] fewer than ", "】が不足（必要 ");
            Add("樱魂不足！三合一升品需 ", "Not enough Souls! 3-in-1 Synthesis needs ", "桜魂不足！三合一昇品には ");
            Add("洗炼玄砂不足！高阶三合一升品需 ", "Not enough Reforge Dust! High-tier Synthesis needs ", "洗錬玄砂不足！高階三合一昇品には ");
            Add("★ 鸿蒙无尽破界成功！合成【", "★ PRIMORDIAL ASCENSION! Forged [", "★ 鴻蒙無限破界成功！合成：【");
            Add("★ 三合一升品大成！炼成【", "★ 3-IN-1 SYNTHESIS! Forged [", "★ 三合一昇品大成！錬成：【");
            Add("樱魂不足（需 ", "Not enough Souls (Needs ", "桜魂不足（必要 ");
            Add("强化石不足（需 ", "Not enough Forge Stones (Needs ", "強化石不足（必要 ");
            Add("强化石不足（需要 ", "Not enough Forge Stones (Needs ", "強化石不足（必要 ");
            Add("】不足（需 ", "] Short (Needs ", "】不足（必要 ");
            Add("，击败", " — Drops from ", "・ドロップ：");
            Add(" Boss 或妖塔掉落）", " Bosses or Tower)", "ボス・妖塔）");
            Add("妖皇或修罗连战掉落）", " Emperor or Boss Rush)", "妖皇・百鬼修羅場）");
            Add("★ 图纸锻造大成！铸就【", "★ BLUEPRINT FORGED! Crafted [", "★ 設計図鍛造大成！鋳造：【");
            Add("该装备已强化至当前品阶上限 ", "Already at max forge cap for this rarity ", "この品階の強化上限に達しています ");
            Add("！（仙器+15 / 混沌鸿蒙+20）", "! (Immortal +15 / Chaos+ +20)", "！（仙器+15 / 混沌・鴻蒙+20）");
            Add("破境突破材料不足！", "Missing Breakthrough Boss Mat! ", "破境突破素材不足！");
            Add("炼器成功！", "Forge Success! ", "錬器成功！");
            Add(" 战力飙升！", " Power Surged!", " 戦力急上昇！");

            // Skill/Cultivation/Gift/Sign-In/Quest/Gacha/Shop Toasts
            Add("该键位绝学已修炼至满阶 Lv.5！", "This skill slot is already Max Lv.5!", "このスロット絶技は最大Lv.5到達済！");
            Add("悟道残卷不足！突破 ", "Not enough Mastery Scrolls! Upgrading to ", "悟道残巻不足！突破 ");
            Add("] 槽位突破至 ", "] slot upgraded to ", "]スロット突破：");
            Add("！当前【", "! Active [", "！現在の【");
            Add("】及本槽全流派绝学同步强化！", "] & all class skills in this slot powered up!", "】と全流派の同枠絶技が連動強化！");
            Add("此项修炼已达极境 Lv.10！", "This cultivation reached Max Lv.10!", "この修練は極境Lv.10到達済！");
            Add("星见修炼突破，永久战力提升！", "Hoshimi Cultivation complete—permanent Power up!", "星見修練突破、永続戦力上昇！");
            Add("新手福利大礼包已领取过啦！", "Starter Gift Pack has already been claimed!", "初心者特典ギフトは既に受取済です！");
            Add("领取新手豪礼！", "Claimed Starter Gift! ", "初心者特典を受取！");
            Add("精良勾玉！", "Rare Magatama!", "精良勾玉！");
            Add("今日（", "Today (", "本日（");
            Add("）已完成签到！距明日 00:00 刷新还剩 ", ") already signed in! Next 00:00 reset in ", "）は受取済！明日00:00更新まで残り ");
            Add("★ 今日签到成功！领取", "★ Signed In! Claimed ", "★ ログイン成功！受取：");
            Add("豪礼【", " Reward [", "特典【");
            Add("】（累计现实签到 ", "] (Total Real-Day Sign-ins: ", "】（累計ログイン ");
            Add("奖励已领取", "Reward already claimed", "報酬は受取済です");
            Add("尚未达成目标条件", "Objective not yet completed", "達成条件を満たしていません");
            Add("领取【", "Claimed [", "受取：【");
            Add("祈愿参数无效", "Invalid wish count", "無効な祈願回数");
            Add("祈愿符不足，还差 ", "Short on Wish Tickets by ", "祈願符不足、あと");
            Add("（可用 ", " (Can cover with ", "（補充可能：");
            Add("补足）", ")", "）");
            Add("绯月灵玉不足！补足 ", "Not enough Spirit Jade! Covering ", "緋月霊玉不足！補充 ");
            Add("，通过首通/悬赏/签到/登塔获取！）", " — Earn via First Clears/Bounties/Sign-In/Tower!)", "・初回クリア/懸賞/ログイン/妖塔で獲得！）");
            Add("十连祈愿完成！共获得 ", "10× Wish Complete! Got ", "10連祈願完了！獲得：");
            Add("装备 + ", " gear + ", "装備 + ");
            Add("祈愿降神！获得【", "Wish Granted! Got [", "祈願降神！獲得：【");
            Add("立刻获得 ", "Grants ", "即時獲得：");
            Add("商品无效", "Invalid shop offer", "無効な商品です");
            Add("该商品已售罄，可点击左侧刷新货架补货！", "Sold out! Click left to restock the shop!", "売切です！左側ボタンで商品棚を更新できます！");
            Add("绯月灵玉不足！需要 ", "Not enough Spirit Jade! Needs ", "緋月霊玉不足！必要 ");
            Add("樱魂不足！需要 ", "Not enough Souls! Needs ", "桜魂不足！必要 ");
            Add("购买成功！获得【", "Purchased! Got [", "購入成功！獲得：【");
            Add("购买成功！获得", "Purchased! Got ", "購入成功！獲得：");
            Add("，快去炼器炉洗 ★S 词条吧！", "—head to the Forge to roll ★S sub-stats!", "、錬器炉で★S詞条を洗錬しよう！");
            Add("，可用于转职与突破绝学！", "—use for Job Classes & Skill upgrades!", "、転職と絶技突破に活用しよう！");
            Add("】，快去灵兽秘境收服灵宠吧！", "]—head to Pet Realms to catch Spirit Pets!", "】、霊獣秘境で霊獣を捕獲しよう！");
            Add("服下赤樱剑意修炼丹！永久攻击修为 +1！", "Consumed Blade Spirit Elixir! Permanent ATK Rank +1!", "赤桜剣意修練丹を服用！永続攻撃修練+1！");
            Add("服下翡翠长生筑基丹！永久气血修为 +1！", "Consumed Jade Vitality Elixir! Permanent HP Rank +1!", "翡翠長生築基丹を服用！永続気血修練+1！");
            Add("购得神装【", "Purchased Relic [", "神装購入：【");
            Add("】，已存入行囊，快去换装强化吧！", "]—sent to Bag! Equip & Forge now!", "】、行嚢へ収納済！装備・強化しよう！");
            Add("购买成功！", "Purchase successful!", "購入成功！");

            // 4-Socket Independent Gems & Fluctuating Roll Quality / Passive Tokens
            Add("★ 四象妖玉槽（共 ", "★ 4-Socket Jade Gems (Total ", "★ 四象妖玉枠（合計 ");
            Add(" · 四玉独立升级，互不覆盖！）", " · All 4 Level Independently!)", "・全4玉独立強化、上書きなし！）");
            Add("★神胚", "★God Roll", "★神品");
            Add("极品胚", "Top Roll", "極上");
            Add("精良胚", "Fine Roll", "優良");
            Add("凡胚", "Base Roll", "普通");
            Add("赤炎:攻+10/+2%", "Ruby:ATK+10/+2%", "赤炎:攻+10/+2%");
            Add("翠灵:血+65防+10", "Emr:HP+65 DEF+10", "翠霊:HP+65防+10");
            Add("紫电:暴1.5/伤4%", "Ame:Cr1.5/CD4%", "紫電:会1.5/傷4%");
            Add("玄冰:蓝0.7/技2%", "Sap:MP.7/Sk2%", "玄氷:MP.7/技2%");
            Add("★ 满Lv.5", "★ MAX Lv.5", "★ 最大Lv.5");
            Add("攻+10/+2%", "ATK+10/+2%", "攻+10/+2%");
            Add("血+65 防+10", "HP+65 DEF+10", "HP+65 防+10");
            Add("暴+1.5/伤+4%", "Cr+1.5/CD+4%", "会+1.5/傷+4%");
            Add("蓝+0.7 技+2%", "MP+.7 Sk+2%", "MP+.7 技+2%");
            Add(" ★满", " ★MAX", " ★最大");
            Add("】的【", "]'s [", "】の【");
            Add("】独立升至 ", "] leveled to ", "】が独立強化：");
            Add("！（其他妖玉完全保留）", "! (Other gems untouched!)", "！（他の妖玉は完全保持）");
            Add("紫品秘宝以上装备自带 12 大波动数值战斗神通！", "Epic+ gear rolls 1 of 12 variable-potency Combat Passives!", "秘宝以上の装備は数値変動する12種の戦闘神通を宿す！");
            Add("高波动随机词条与神通！", "High-roll sub-stats & variable Passive!", "高波動ランダム詞条＆変動神通付属！");
            Add("★ 神通洗炼成功！", "★ Passive Rerolled! ", "★ 神通洗錬成功！");

            // Clean Fallback Tokens (longest-first safe helpers for compound strings)
            Add("需通关【第六关】或炼狱/妖塔8层", "Requires [Stage 6] or Hell / Tower F8", "要クリア：【第六関】または煉獄/妖塔8層");
            Add("暴击饰品、樱魂、强化石", "Crit Charms, Souls, Forge Stones", "会心飾品・桜魂・強化石");
            Add("业火 -", "Burn -", "業火 -");
            Add("格挡 -", "Block -", "防御 -");
            Add("斩杀 -", "EXEC -", "斬殺 -");
            Add("破防 -", "BREAK -", "破防 -");
            Add("暴击 -", "CRIT -", "会心 -");
            Add("暴击 ", "CRIT ", "会心 ");
            Add("🔒已锁", "🔒Lock", "🔒固定");
            Add("🔓锁定", "🔓Free", "🔓解除");
            Add("镇塔妖王 · ", "Tower Guardian · ", "鎮塔妖王・");
            Add("请先前往【", "First visit [", "先に【");
            Add("需【", "Needs [", "必要：【");
            Add("已累计 ", "Total ", "累計 ");
            Add(" · 距【红品神器】大保底还剩 ", " · Mythic Hard Pity in ", "・【神器】大天井まで残り ");
            Add("炼器强化石，冲刺 +10/+15 神兵必备！", "Forge Stones for +10/+15 upgrades!", "強化石。+10/+15神兵鍛造の必需品！");
            Add("破界", "Ascend", "破界");
            Add("需 ", "Needs ", "必要 ");
            Add("需要 ", "Needs ", "必要 ");
            Add("（当前 ", " (Now ", "（現在 ");
            Add("）", ")", "）");
            Add("（", "(", "（");
            Add("【", "[", "【");
            Add("】", "]", "】");
            Add("：", ": ", "：");
            Add("、", ", ", "・");
            Add("。", ".", "。");
            Add("，", ", ", "、");
            Add("！", "!", "！");
            Add("？", "?", "？");
            Add("；", "; ", "；");
        }
    }
}
