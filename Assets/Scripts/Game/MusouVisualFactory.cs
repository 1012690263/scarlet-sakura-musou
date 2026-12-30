using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Yukine.SpineRuntime;

namespace Yukine.Game
{
    public class TimedFxObject : MonoBehaviour
    {
        public float Life, MaxLife;
        public Vector3 Velocity;
        public Vector3 ScaleStart, ScaleEnd;
        public float SpinSpeed;
        public Color BaseColor;
        public SpriteRenderer Sr;
        public MeshRenderer Mr;
        public Light2D PointLight;
        public float LightBaseIntensity;
        private Material _matInstance;

        public void InitMat(Material inst) => _matInstance = inst;

        private void Update()
        {
            float dt = Time.deltaTime;
            Life -= dt;
            if (Life <= 0f)
            {
                if (_matInstance != null) Destroy(_matInstance);
                var mf = GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
                Destroy(gameObject);
                return;
            }
            float p = 1f - Mathf.Clamp01(Life / Mathf.Max(0.001f, MaxLife));
            float ease = 1f - Mathf.Pow(1f - p, 2.2f);
            transform.position += Velocity * dt;
            transform.localScale = Vector3.Lerp(ScaleStart, ScaleEnd, ease);
            if (Mathf.Abs(SpinSpeed) > 0.01f) transform.Rotate(0f, 0f, SpinSpeed * dt);

            float alpha = Mathf.Clamp01(1f - p * p);
            Color c = BaseColor; c.a *= alpha;
            if (Sr != null) Sr.color = c;
            if (_matInstance != null && _matInstance.HasProperty("_Color")) _matInstance.SetColor("_Color", c);
            if (PointLight != null) PointLight.intensity = LightBaseIntensity * alpha;
        }
    }

    public class FlickerLight2D : MonoBehaviour
    {
        public Light2D Target;
        public float BaseIntensity = 1.6f, Amp = 0.2f, Freq = 5.5f;
        private float _phase;
        private void Start() => _phase = Random.Range(0f, 6.28f);
        private void Update()
        {
            if (Target != null) Target.intensity = BaseIntensity + Mathf.Sin(Time.time * Freq + _phase) * Amp;
        }
    }

    public class TownNpcIdleBob : MonoBehaviour
    {
        public float BreathAmp = 0.025f;
        public float BobAmp = 0.045f;
        public float Freq = 2.4f;
        private Vector3 _baseScale;
        private Vector3 _basePos;
        private float _phase;
        private void Start() { _baseScale = transform.localScale; _basePos = transform.localPosition; _phase = Random.Range(0f, 6.28f); }
        private void Update()
        {
            float s = Mathf.Sin(Time.time * Freq + _phase);
            transform.localScale = new Vector3(_baseScale.x * (1f - s * BreathAmp * 0.4f), _baseScale.y * (1f + s * BreathAmp), _baseScale.z);
            transform.localPosition = _basePos + new Vector3(0f, Mathf.Abs(s) * BobAmp, 0f);
        }
    }

    public class TownNpcActor
    {
        public string Id;
        public string RoleTag;
        public string DisplayName;
        public string GreetingLine;
        public string ActionHint;
        public TownModalKind TargetModal;
        public Vector3 WorldPos;
        public float LabelHeight = 3.25f;
        public float ClickHalfW = 1.45f;
        public float ClickHeight = 3.4f;
        public Color TagColor = new Color(0.96f, 0.82f, 0.48f, 1f);
        public Transform Root;
        public Spine38SkeletonRenderer SpineRig;
    }

    /// <summary>
    /// Dedicated URP 2D Biome Stage & VFX Factory for 《绯樱无双传》:
    /// - Builds all 6 distinct Japanese dark-fantasy biome ground decks (seamless flagstones, roofs, bridge, crypt, cedar dojo, gold summit)
    /// - Populates rich biome props (sakura trees, bamboo, stone lanterns, kitsune statues, weapon racks, forge furnace, crimson banners, foxfire braziers)
    /// - HDR Bloom additive slashes (strictly oriented via localScale.x), Spine Ghost Trails, and Rarity Loot Light Pillars!
    /// </summary>
    public class MusouVisualFactory : MonoBehaviour
    {
        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        private readonly List<GameObject> _activeTelegraphs = new List<GameObject>();
        private Sprite _telegraphSprite;
        private Material _litMat, _unlitMat, _addHdrMat, _petalMat, _sparkMat;
        private Volume _vol;
        private Bloom _bloom;
        private ChromaticAberration _chroma;
        private ColorAdjustments _colorAdj;
        private Light2D _globalLight;
        private Transform _sakuraRoot;
        private struct LiveSakuraPetal
        {
            public Transform Tf;
            public SpriteRenderer Sr;
            public float X, Y, Vx, Vy, BaseScale, RotZ, RotSpd, FlutterFreq, FlutterPhase, SwayAmp, Depth;
            public Color BaseCol;
        }
        private readonly List<LiveSakuraPetal> _sakuraPetals = new List<LiveSakuraPetal>();
        private SpriteRenderer _bgRenderer;
        private Transform _townBgStrip;
        private Transform _worldRoot;

        private float _chromaPulse, _bloomBoost, _musouGlowWeight;
        private Color _stageLightCol = new Color(0.86f, 0.80f, 0.96f);
        private float _stageLightInt = 0.78f;
        private bool _isTownPlazaMode;
        public readonly List<TownNpcActor> TownNpcs = new List<TownNpcActor>();
        public readonly List<Vector2> StageJumpPads = new List<Vector2>();
        public Transform TownDummyTf { get; private set; }
        public float TownDummyX = 34.4f;

        public Material LitSpriteMaterial => _litMat;
        public Material AdditiveHdrMaterial => _addHdrMat;

        public void Initialize()
        {
            var litRes = Resources.Load<Material>("Materials/URP2D_Lit");
            var unlitRes = Resources.Load<Material>("Materials/URP2D_Unlit");
            var addRes = Resources.Load<Material>("Materials/URP2D_AdditiveHDR");
            Shader lit = litRes != null ? litRes.shader : (Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default") ?? Shader.Find("Sprites/Default"));
            Shader unlit = unlitRes != null ? unlitRes.shader : (Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default"));
            Shader add = addRes != null ? addRes.shader : (Shader.Find("Yukine/URP2D_AdditiveHDR") ?? unlit);

            _litMat = new Material(lit);
            _unlitMat = new Material(unlit);
            _addHdrMat = new Material(add);
            if (_addHdrMat.HasProperty("_Color")) _addHdrMat.SetColor("_Color", new Color(1.9f, 1.9f, 1.9f, 1f));

            _petalMat = new Material(unlit);
            var pSp = LoadSprite("Art/VFX/vfx_sakura_petal");
            if (pSp != null) _petalMat.mainTexture = pSp.texture;

            _sparkMat = new Material(add);
            var sSp = LoadSprite("Art/VFX/vfx_parry_star");
            if (sSp != null) _sparkMat.mainTexture = sSp.texture;
            if (_sparkMat.HasProperty("_Color")) _sparkMat.SetColor("_Color", new Color(2.4f, 2.4f, 2.4f, 1f));

            SetupLightingAndPost();
            SetupSakuraStorm();
        }

        private void SetupLightingAndPost()
        {
            foreach (var l in FindObjectsOfType<Light2D>()) if (l.lightType == Light2D.LightType.Global) { _globalLight = l; break; }
            if (_globalLight == null)
            {
                var go = new GameObject("Global Light 2D");
                _globalLight = go.AddComponent<Light2D>();
                _globalLight.lightType = Light2D.LightType.Global;
            }
            _vol = FindObjectOfType<Volume>();
            if (_vol == null)
            {
                var vgo = new GameObject("Global Volume");
                _vol = vgo.AddComponent<Volume>(); _vol.isGlobal = true;
            }
            if (_vol.profile == null) _vol.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var prof = _vol.profile;
            if (!prof.TryGet(out _bloom)) _bloom = prof.Add<Bloom>(true);
            _bloom.threshold.overrideState = true; _bloom.threshold.value = 1.25f;
            _bloom.intensity.overrideState = true; _bloom.intensity.value = 0.85f;
            _bloom.scatter.overrideState = true; _bloom.scatter.value = 0.62f;
            if (!prof.TryGet(out _chroma)) _chroma = prof.Add<ChromaticAberration>(true);
            _chroma.intensity.overrideState = true; _chroma.intensity.value = 0f;
            if (!prof.TryGet(out _colorAdj)) _colorAdj = prof.Add<ColorAdjustments>(true);
            _colorAdj.postExposure.overrideState = true; _colorAdj.postExposure.value = 0.08f;
            _colorAdj.saturation.overrideState = true; _colorAdj.saturation.value = 12f;
            _colorAdj.colorFilter.overrideState = true; _colorAdj.colorFilter.value = Color.white;
        }

        private void SetupSakuraStorm()
        {
            // Bulletproof 46-Petal 3-Layer Depth-Parallax SpriteRenderer Sakura Storm (100% URP 2D visible from Frame 0!)
            if (_sakuraRoot != null) Destroy(_sakuraRoot.gameObject);
            _sakuraPetals.Clear();
            var root = new GameObject("SakuraStorm_3Layer");
            root.transform.SetParent(transform, false);
            _sakuraRoot = root.transform;

            var sp = LoadSprite("Art/VFX/vfx_sakura_petal");
            if (sp == null) return;
            float spSize = Mathf.Max(0.1f, sp.bounds.size.y);

            for (int i = 0; i < 46; i++)
            {
                int layer = i < 14 ? 0 : (i < 34 ? 1 : 2); // 0=distant bg, 1=midground battle, 2=foreground bokeh!
                var go = new GameObject("SakuraPetal_" + i);
                go.transform.SetParent(_sakuraRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sharedMaterial = _unlitMat;
                sr.sortingOrder = layer == 0 ? -12 : (layer == 1 ? 29 : 48);

                float worldSz = layer == 0 ? Random.Range(0.24f, 0.36f)
                              : (layer == 1 ? Random.Range(0.38f, 0.54f) : Random.Range(0.56f, 0.80f));
                float baseScale = worldSz / spSize;
                Color col = layer == 0 ? new Color(1.00f, 0.78f, 0.90f, 0.62f)
                          : (layer == 1 ? new Color(1.00f, 0.84f, 0.93f, 0.92f)
                                        : new Color(1.00f, 0.72f, 0.88f, 0.76f));
                sr.color = col;

                var p = new LiveSakuraPetal
                {
                    Tf = go.transform,
                    Sr = sr,
                    X = Random.Range(-13.5f, 13.5f),
                    Y = Random.Range(-4.5f, 9.5f),
                    Vx = -(layer == 0 ? Random.Range(0.9f, 1.5f) : (layer == 1 ? Random.Range(1.6f, 2.8f) : Random.Range(2.6f, 4.2f))),
                    Vy = -(layer == 0 ? Random.Range(0.45f, 0.85f) : (layer == 1 ? Random.Range(0.85f, 1.55f) : Random.Range(1.3f, 2.2f))),
                    BaseScale = baseScale,
                    RotZ = Random.Range(0f, 360f),
                    RotSpd = Random.Range(-115f, 115f),
                    FlutterFreq = Random.Range(2.0f, 4.2f),
                    FlutterPhase = Random.Range(0f, 6.28f),
                    SwayAmp = Random.Range(0.35f, 0.95f),
                    Depth = layer == 0 ? 0.55f : (layer == 1 ? 1.0f : 1.25f),
                    BaseCol = col,
                };
                go.transform.position = new Vector3(p.X, p.Y, 0f);
                go.transform.localScale = Vector3.one * baseScale;
                _sakuraPetals.Add(p);
            }
        }

        private void ApplySakuraBiomeTint(string theme)
        {
            for (int i = 0; i < _sakuraPetals.Count; i++)
            {
                var p = _sakuraPetals[i];
                if (p.Sr == null) continue;
                Color tint = p.BaseCol;
                if (theme == "summit" || theme == "higanbana")
                    tint = (i % 2 == 0) ? new Color(1.00f, 0.24f, 0.36f, p.BaseCol.a) : new Color(1.00f, 0.68f, 0.78f, p.BaseCol.a);
                else if (theme == "volcano")
                    tint = (i % 2 == 0) ? new Color(1.00f, 0.56f, 0.16f, p.BaseCol.a) : new Color(1.00f, 0.84f, 0.28f, p.BaseCol.a * 0.90f);
                else if (theme == "snow")
                    tint = (i % 2 == 0) ? new Color(0.84f, 0.96f, 1.00f, p.BaseCol.a) : new Color(1.00f, 1.00f, 1.00f, p.BaseCol.a * 0.92f);
                else if (theme == "thunder")
                    tint = (i % 2 == 0) ? new Color(0.42f, 0.92f, 1.00f, p.BaseCol.a) : new Color(1.00f, 0.88f, 0.45f, p.BaseCol.a * 0.88f);
                else if (theme == "well")
                    tint = (i % 2 == 0) ? new Color(0.62f, 0.90f, 1.00f, p.BaseCol.a * 0.88f) : new Color(0.88f, 0.74f, 0.98f, p.BaseCol.a * 0.84f);
                p.Sr.color = tint;
            }
        }

        public Sprite LoadSprite(string resPath)
        {
            if (string.IsNullOrEmpty(resPath)) return null;
            if (_cache.TryGetValue(resPath, out var sp)) return sp;
            sp = Resources.Load<Sprite>(resPath);
            if (sp == null)
            {
                var tex = Resources.Load<Texture2D>(resPath);
                if (tex != null) sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (sp != null) _cache[resPath] = sp;
            return sp;
        }

        public void BuildStageWorld(StageDef stage)
        {
            ClearTelegraphs();
            if (_worldRoot != null) Destroy(_worldRoot.gameObject);
            _worldRoot = new GameObject("MusouWorldRoot").transform;
            TownNpcs.Clear();
            StageJumpPads.Clear();
            TownDummyTf = null;
            _isTownPlazaMode = false;
            _townBgStrip = null;

            _stageLightCol = stage.lightColor;
            _stageLightInt = stage.lightIntensity;
            if (_globalLight != null) { _globalLight.color = _stageLightCol; _globalLight.intensity = _stageLightInt; }

            // Backdrop
            var bgGo = new GameObject("Backdrop");
            bgGo.transform.SetParent(_worldRoot, false);
            _bgRenderer = bgGo.AddComponent<SpriteRenderer>();
            _bgRenderer.sharedMaterial = _unlitMat;
            _bgRenderer.sortingOrder = -100;
            _bgRenderer.sprite = LoadSprite(stage.bgResource);
            _bgRenderer.color = stage.isDarkCavern ? new Color(0.32f, 0.28f, 0.44f, 1f) : new Color(0.92f, 0.92f, 0.96f, 1f);
            if (_bgRenderer.sprite != null && _bgRenderer.sprite.bounds.size.y > 0.01f)
            {
                float s = 15.8f / _bgRenderer.sprite.bounds.size.y;
                bgGo.transform.localScale = new Vector3(s, s, 1f);
            }

            // Walkable Biome Ground Deck across [-3 .. stageLength + 3]
            BuildBiomeDeck(-3f, stage.stageLength + 3f, 0f, stage.theme);

            // Elevated Biome Platforms
            if (stage.platforms != null)
                foreach (var p in stage.platforms)
                    BuildBiomePlatform(p, stage.theme);

            // Rich Biome Environmental Dressing + Interactive Sakura Wind Jump Pads (弹跳樱风阵)!
            DressBiomeStage(stage);
            SpawnStageJumpPads(stage);
            ApplySakuraBiomeTint(stage.theme);
        }

        private void SpawnStageJumpPads(StageDef stage)
        {
            if (stage == null || stage.isPetRealm) return;
            // Place 1-2 swirling Sakura Wind Jump Pads cleanly in mid-stage & boss arenas (Acts 2..9, Tower, Boss Rush!)
            if (!stage.isBossRush && !stage.isTowerFloor && stage.stageIndex < 1) return;
            float[] xs = stage.isBossRush ? new[] { 4.2f, 19.8f }
                       : (stage.isTowerFloor ? new[] { 12.0f, 22.8f }
                       : new[] { stage.stageLength * 0.36f, stage.stageLength - 8.5f });
            foreach (float jx in xs)
            {
                if (jx < 2.2f || jx > stage.stageLength - 2.2f) continue;
                StageJumpPads.Add(new Vector2(jx, 0f));
                var pad = new GameObject("SakuraWindJumpPad");
                pad.transform.SetParent(_worldRoot, false);
                pad.transform.position = new Vector3(jx, 0.28f, 0f);

                var ring = CreateProp("WindRing", "Art/VFX/vfx_magic_seal", new Vector3(jx, 0.16f, 0f), 1.45f, 12, new Color(0.22f, 2.25f, 1.55f, 0.85f));
                if (ring != null)
                {
                    ring.transform.SetParent(pad.transform, true);
                    ring.transform.localScale = new Vector3(ring.transform.localScale.x * 1.15f, ring.transform.localScale.y * 0.36f, 1f);
                    var sr = ring.GetComponent<SpriteRenderer>(); if (sr != null) sr.sharedMaterial = _addHdrMat;
                    var sp = ring.AddComponent<UiSpinAndPulse>(); sp.SpinSpeed = 95f; sp.PulseAmp = 0.08f; sp.PulseFreq = 4.2f;
                }
                var star = CreateProp("WindUp", "Art/VFX/vfx_parry_star", new Vector3(jx, 0.56f, 0f), 0.78f, 13, new Color(0.42f, 2.4f, 1.85f, 0.80f));
                if (star != null)
                {
                    star.transform.SetParent(pad.transform, true);
                    var sr = star.GetComponent<SpriteRenderer>(); if (sr != null) sr.sharedMaterial = _addHdrMat;
                    var sp = star.AddComponent<UiSpinAndPulse>(); sp.SpinSpeed = -75f; sp.PulseAmp = 0.14f; sp.PulseFreq = 4.8f;
                }
                AddPointLight2D(pad.transform, new Vector3(0f, 0.45f, 0f), new Color(0.32f, 0.96f, 0.78f), 0.85f, 3.6f, 0.12f);
            }
        }

        /// <summary>
        /// Expansive 3-Screen Festive Sakura Castle-Town Boulevard ("绯樱城下町 · 繁华祭典大道", 54 Units Wide!):
        /// - Seamless 3-panel panoramic twilight lantern-street backdrop with smooth depth parallax & atmospheric haze
        /// - 4 spacious, uncrowded districts separated by scenic sakura promenades:
        ///     1. 西市 · 烈火炼器坊 (Smithy Pavilion + 炎铁师傅)
        ///     2. 中央广场 · 绯樱万宝阁 (Treasure Shop Stall + 狐铃娘)
        ///     3. 东区 · 狐火祈愿神社 (Foxfire Shrine Courtyard + 白狐仙翁)
        ///     4. 城东营门 · 百鬼出征关 (Grand Torii Gate & Portal Seal + 苍虎统领)
        /// - ZERO heroine sprite reuse — 4 100% unique original chibi NPCs!
        /// </summary>
        public void BuildHubCampWorld()
        {
            if (_worldRoot != null) Destroy(_worldRoot.gameObject);
            _worldRoot = new GameObject("MusouTownPlazaRoot").transform;
            TownNpcs.Clear();
            StageJumpPads.Clear();
            TownDummyTf = null;
            _isTownPlazaMode = true;
            _bgRenderer = null;

            _stageLightCol = new Color(0.95f, 0.87f, 0.86f);
            _stageLightInt = 0.78f;
            if (_globalLight != null) { _globalLight.color = _stageLightCol; _globalLight.intensity = _stageLightInt; }
            ApplySakuraBiomeTint("town");

            // 1. Seamless 3-Panel Panoramic Twilight Festival Boulevard Strip (glides smoothly across all 54 units!)
            var bgSp = LoadSprite("Art/MusouUI/bg_main_town_avenue") ?? LoadSprite("Art/MusouUI/bg_main_town_plaza");
            var strip = new GameObject("TownPanoramaStrip");
            strip.transform.SetParent(_worldRoot, false);
            _townBgStrip = strip.transform;
            if (bgSp != null && bgSp.bounds.size.y > 0.01f)
            {
                float targetH = 13.6f;
                float s = targetH / bgSp.bounds.size.y;
                float tileW = bgSp.bounds.size.x * s;
                for (int i = -1; i <= 2; i++)
                {
                    var seg = new GameObject($"TownBgSeg_{i}");
                    seg.transform.SetParent(_townBgStrip, false);
                    seg.transform.localPosition = new Vector3(i * (tileW - 0.08f), 0f, 0f);
                    seg.transform.localScale = new Vector3(s, s, 1f);
                    var sr = seg.AddComponent<SpriteRenderer>();
                    sr.sprite = bgSp; sr.sharedMaterial = _unlitMat; sr.sortingOrder = -100;
                    sr.color = new Color(0.98f, 0.96f, 1.0f, 1f);
                }
            }

            // 2. Exclusive Warm Lantern-Lit Sandstone Cobblestone Boulevard across [-8 .. 64]!
            var deckSp = LoadSprite("Art/MusouUI/town_plaza_deck");
            if (deckSp != null)
            {
                float targetH = 2.75f;
                float s = targetH / deckSp.bounds.size.y;
                float tileW = deckSp.bounds.size.x * s;
                float x0 = -8f, x1 = 64f;
                int cnt = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / tileW));
                float step = (x1 - x0) / cnt;
                for (int i = 0; i < cnt; i++)
                {
                    var tile = new GameObject($"TownDeck_{i}");
                    tile.transform.SetParent(_worldRoot, false);
                    tile.transform.position = new Vector3(x0 + step * (i + 0.5f), -1.16f, 0f);
                    tile.transform.localScale = new Vector3((step * 1.004f) / deckSp.bounds.size.x, s, 1f);
                    var sr = tile.AddComponent<SpriteRenderer>();
                    sr.sprite = deckSp; sr.sharedMaterial = _litMat; sr.sortingOrder = 4;
                }
            }

            // === DISTRICT 1 (WEST, x = 2 .. 13): 西市 · 烈火炼器坊 + 炎铁师傅 ===
            CreateProp("WestSakuraEdge", "Art/Props/sakura_tree_prop", new Vector3(-0.8f, -0.10f, 0f), 6.5f, 3);
            var smithySp = LoadSprite("Art/MusouUI/prop_smithy_pavilion");
            if (smithySp != null)
            {
                var smithy = CreateProp("TownSmithyPavilion", "Art/MusouUI/prop_smithy_pavilion", new Vector3(6.2f, -0.10f, 0f), 5.25f, 6);
                AddPointLight2D(smithy.transform, new Vector3(-1.4f, 0.35f, 0f), new Color(1f, 0.50f, 0.16f), 0.72f, 4.8f, 0.14f);
                AddPointLight2D(smithy.transform, new Vector3( 1.9f, 0.55f, 0f), new Color(1f, 0.62f, 0.24f), 0.50f, 4.0f, 0.08f);
            }
            else
            {
                var forge = CreateProp("TownForgeFurnace", "Art/Props/forge_anvil_prop", new Vector3(5.6f, -0.05f, 0f), 3.35f, 6);
                AddPointLight2D(forge.transform, new Vector3(-0.25f, 0.35f, 0f), new Color(1f, 0.54f, 0.18f), 0.72f, 4.4f, 0.12f);
            }
            CreateProp("TownWeaponRack", "Art/Props/dojo_weapon_rack", new Vector3(2.2f, -0.05f, 0f), 2.45f, 6);
            var lan1 = CreateProp("TownLantern1", "Art/Props/lantern_stand", new Vector3(12.2f, -0.05f, 0f), 2.65f, 6);
            AddPointLight2D(lan1.transform, new Vector3(0f, 0.68f, 0f), new Color(1f, 0.64f, 0.28f), 0.45f, 3.8f, 0.08f);

            SpawnSpriteTownNpc(
                id: "npc_forge", roleTag: "【烈火炼器坊 · 神兵强化】", displayName: "炎铁师傅",
                greeting: "炎铁师傅：哈哈！灵火炉烧得正旺，把你的好刀拿来锤到 +10 劈山断岳！",
                actionHint: "打开炼器行囊", modal: TownModalKind.BagForge,
                spriteRes: "Art/MusouUI/npc_blacksmith", pos: new Vector3(9.6f, 0f, 0f), targetH: 3.32f,
                tagCol: new Color(1.00f, 0.76f, 0.34f, 1f), lightCol: new Color(1f, 0.64f, 0.26f),
                clickHalfW: 3.2f);

            // === SCENIC WEST PROMENADE (x = 13 .. 20): 樱花漫步道 ===
            CreateProp("PromenadeSakura1", "Art/Props/sakura_tree_prop", new Vector3(15.6f, -0.12f, 0f), 6.2f, 3);
            var toro1 = CreateProp("PromenadeToro1", "Art/Props/stone_toro_lantern", new Vector3(18.2f, -0.04f, 0f), 2.35f, 6);
            AddPointLight2D(toro1.transform, new Vector3(0f, 0.50f, 0f), new Color(1f, 0.68f, 0.34f), 0.40f, 3.4f, 0.06f);

            // === DISTRICT 2 (CENTRAL HERO PLAZA, x = 21 .. 32): 中央广场 · 绯樱万宝阁 + 狐铃娘 ===
            var stall = CreateProp("TownMysteryShopStall", "Art/MusouUI/prop_shop_stall", new Vector3(25.2f, -0.10f, 0f), 5.15f, 6);
            AddPointLight2D(stall.transform, new Vector3(-2.55f, 0.72f, 0f), new Color(1f, 0.56f, 0.24f), 0.56f, 4.0f, 0.08f);
            AddPointLight2D(stall.transform, new Vector3( 2.55f, 0.72f, 0f), new Color(1f, 0.56f, 0.24f), 0.56f, 4.0f, 0.08f);
            var lan2 = CreateProp("TownLantern2", "Art/Props/lantern_stand", new Vector3(21.0f, -0.05f, 0f), 2.65f, 6);
            AddPointLight2D(lan2.transform, new Vector3(0f, 0.68f, 0f), new Color(1f, 0.64f, 0.28f), 0.44f, 3.6f, 0.08f);

            SpawnSpriteTownNpc(
                id: "npc_shop", roleTag: "【绯樱万宝阁 · 神秘商店】", displayName: "狐铃娘",
                greeting: "狐铃娘：客官里边请！万宝阁今日刚到一批高阶神兵与特惠强化石，快挑挑看～",
                actionHint: "逛逛神秘商店", modal: TownModalKind.Shop,
                spriteRes: "Art/MusouUI/npc_merchant", pos: new Vector3(28.5f, 0f, 0f), targetH: 3.22f,
                tagCol: new Color(0.42f, 0.98f, 0.72f, 1f), lightCol: new Color(1f, 0.80f, 0.38f),
                clickHalfW: 3.4f);

            // === SCENIC EAST PROMENADE & LIVE DPS TRAINING DOJO COURTYARD (x = 31 .. 36.8) ===
            CreateProp("PromenadeSakura2", "Art/Props/sakura_tree_prop", new Vector3(31.8f, -0.12f, 0f), 6.0f, 3);
            var toro2 = CreateProp("PromenadeToro2", "Art/Props/stone_toro_lantern", new Vector3(36.5f, -0.04f, 0f), 2.35f, 6);
            AddPointLight2D(toro2.transform, new Vector3(0f, 0.50f, 0f), new Color(0.50f, 0.92f, 1.0f), 0.38f, 3.4f, 0.06f);

            // Bespoke Interactive Wooden Samurai Training Dummy ("灵力演武木桩") for Live Town DPS Testing!
            TownDummyX = 34.4f;
            var dummyRoot = new GameObject("TownTrainingDummy");
            dummyRoot.transform.SetParent(_worldRoot, false);
            dummyRoot.transform.position = new Vector3(TownDummyX, 0f, 0f);
            var dsh = CreateProp("DummyShadow", "Art/VFX/vfx_ground_shadow", new Vector3(TownDummyX, -0.04f, 0f), 0.65f, 11, new Color(0.08f, 0.04f, 0.14f, 0.58f));
            if (dsh != null) dsh.transform.SetParent(dummyRoot.transform, true);
            var dumBody = CreateProp("DummyBody", "Art/MusouUI/prop_training_dummy", new Vector3(TownDummyX, 0f, 0f), 3.35f, 16);
            if (dumBody != null) dumBody.transform.SetParent(dummyRoot.transform, true);
            AddPointLight2D(dummyRoot.transform, new Vector3(0f, 1.7f, 0f), new Color(1.0f, 0.78f, 0.38f), 0.42f, 3.8f, 0.08f);
            TownDummyTf = dummyRoot.transform;

            // === DISTRICT 3 (EAST SHRINE QUARTER, x = 36.5 .. 45): 东区 · 狐火祈愿神社 + 白狐仙翁 ===
            CreateProp("TownKitsuneL", "Art/Props/kitsune_statue", new Vector3(37.4f, -0.04f, 0f), 2.05f, 7);
            var shrine = CreateProp("TownWishShrine", "Art/Props/foxfire_shrine", new Vector3(39.8f, -0.08f, 0f), 4.75f, 6);
            AddPointLight2D(shrine.transform, new Vector3(0f, 0.70f, 0f), new Color(0.45f, 0.92f, 1.0f), 0.55f, 4.4f, 0.08f);
            CreateProp("TownKitsuneR", "Art/Props/kitsune_statue", new Vector3(44.2f, -0.04f, 0f), 2.05f, 7);

            SpawnSpriteTownNpc(
                id: "npc_gacha", roleTag: "【狐火神龛 · 妖玉祈愿】", displayName: "白狐仙翁",
                greeting: "白狐仙翁：呵呵，诚心持祈愿符与樱魂一拜，红品神器自有缘分降临！",
                actionHint: "前往妖玉祈愿", modal: TownModalKind.WishGacha,
                spriteRes: "Art/MusouUI/npc_shrine_priest", pos: new Vector3(42.2f, 0f, 0f), targetH: 3.30f,
                tagCol: new Color(1.00f, 0.68f, 0.90f, 1f), lightCol: new Color(0.55f, 0.92f, 1.00f),
                clickHalfW: 2.8f);

            // === DISTRICT 4 (EAST FORTRESS GATE, x = 46 .. 55): 城东营门 · 百鬼出征关 + 苍虎统领 ===
            CreateProp("TownBannerL", "Art/Props/crimson_banner_prop", new Vector3(46.8f, -0.06f, 0f), 4.65f, 5);
            CreateProp("TownExpeditionGate", "Art/Props/torii_gate", new Vector3(51.8f, -0.10f, 0f), 6.20f, 6);
            CreateProp("TownBannerR", "Art/Props/crimson_banner_prop", new Vector3(54.2f, -0.06f, 0f), 4.65f, 5);
            var seal = CreateProp("TownPortalSeal", "Art/VFX/vfx_magic_seal", new Vector3(51.8f, 1.65f, 0f), 2.95f, 8, new Color(1f, 0.40f, 0.52f, 0.86f));
            if (seal != null)
            {
                var sr = seal.GetComponent<SpriteRenderer>(); if (sr != null) sr.sharedMaterial = _addHdrMat;
                var sp = seal.AddComponent<UiSpinAndPulse>(); sp.SpinSpeed = 28f; sp.PulseAmp = 0.06f; sp.PulseFreq = 2.6f;
                AddPointLight2D(seal.transform, Vector3.zero, new Color(1f, 0.36f, 0.46f), 0.68f, 4.6f, 0.10f);
            }

            SpawnSpriteTownNpc(
                id: "npc_expedition", roleTag: "【百鬼征伐 · 出征大营】", displayName: "苍虎统领",
                greeting: "苍虎统领：百鬼夜行逼近天守阁！展开征伐大地图，随我出阵斩妖除魔！",
                actionHint: "展开征伐大地图", modal: TownModalKind.WorldMap,
                spriteRes: "Art/MusouUI/npc_commander", pos: new Vector3(49.0f, 0f, 0f), targetH: 3.38f,
                tagCol: new Color(0.45f, 0.94f, 1.00f, 1f), lightCol: new Color(1f, 0.48f, 0.42f),
                clickHalfW: 3.2f);
        }

        private void SpawnSpriteTownNpc(string id, string roleTag, string displayName, string greeting, string actionHint,
            TownModalKind modal, string spriteRes, Vector3 pos, float targetH, Color tagCol, Color lightCol, float clickHalfW = 1.6f)
        {
            var root = new GameObject("TownNPC_" + id);
            root.transform.SetParent(_worldRoot, false);
            root.transform.position = pos;

            // Ground shadow
            var sh = CreateProp("Shadow", "Art/VFX/vfx_ground_shadow", pos + new Vector3(0f, -0.05f, 0f), 0.58f, 11, new Color(0.08f, 0.04f, 0.14f, 0.55f));
            sh.transform.SetParent(root.transform, true);

            var sp = LoadSprite(spriteRes);
            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            float s = (sp != null && sp.bounds.size.y > 0.01f) ? (targetH / sp.bounds.size.y) : 1f;
            body.transform.localPosition = new Vector3(0f, targetH * 0.48f, 0f);
            body.transform.localScale = new Vector3(s, s, 1f);
            var sr = body.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sharedMaterial = _litMat; sr.sortingOrder = 16;
            body.AddComponent<TownNpcIdleBob>();
            AddPointLight2D(root.transform, new Vector3(0f, 1.5f, 0f), lightCol, 0.28f, 3.2f, 0.05f);

            TownNpcs.Add(new TownNpcActor
            {
                Id = id, RoleTag = roleTag, DisplayName = displayName, GreetingLine = greeting, ActionHint = actionHint,
                TargetModal = modal, WorldPos = pos, LabelHeight = targetH + 0.72f,
                ClickHalfW = clickHalfW, ClickHeight = targetH + 0.6f, TagColor = tagCol, Root = root.transform
            });
        }

        private void SpawnSpineTownNpc(string id, string roleTag, string displayName, string greeting, string actionHint,
            TownModalKind modal, Vector3 pos, bool facingRight, string[] skins, Color tagCol, Color lightCol)
        {
            var root = new GameObject("TownSpineNPC_" + id);
            root.transform.SetParent(_worldRoot, false);
            root.transform.position = pos;

            var sh = CreateProp("Shadow", "Art/VFX/vfx_ground_shadow", pos + new Vector3(0f, -0.05f, 0f), 0.62f, 11, new Color(0.08f, 0.04f, 0.14f, 0.55f));
            sh.transform.SetParent(root.transform, true);

            var rigGo = new GameObject("SpineRig");
            rigGo.transform.SetParent(root.transform, false);
            var rig = rigGo.AddComponent<Spine38SkeletonRenderer>();
            rig.InitializeFromResources("Spine/yukine_json", "Spine/yukine_atlas", "Spine/yukine", sortingOrder: 16, initialSkins: skins);
            rig.UniformScale = 0.68f;
            rig.FacingSign = facingRight ? 1f : -1f;
            rig.SetAnimation("idle", true, 0f);
            rig.StepAnimation(Random.Range(0f, 1.5f));
            AddPointLight2D(root.transform, new Vector3(0f, 1.8f, 0f), lightCol, 0.22f, 3.2f, 0.05f);

            TownNpcs.Add(new TownNpcActor
            {
                Id = id, RoleTag = roleTag, DisplayName = displayName, GreetingLine = greeting, ActionHint = actionHint,
                TargetModal = modal, WorldPos = pos, LabelHeight = 4.25f,
                ClickHalfW = 1.35f, ClickHeight = 3.8f, TagColor = tagCol, Root = root.transform, SpineRig = rig
            });
        }

        private void BuildBiomeDeck(float x0, float x1, float y, string theme)
        {
            string res; float targetH; float yOff;
            Color deckTint = Color.white;
            switch (theme)
            {
                case "torii":     res = "Art/Architecture/stone_shrine_deck"; targetH = 1.85f; yOff = -0.45f; break;
                case "bridge":    res = "Art/Architecture/bridge_deck";       targetH = 2.25f; yOff = -0.36f; break;
                case "well":      res = "Art/Architecture/crypt_stone_deck";  targetH = 2.15f; yOff = -0.42f; break;
                case "volcano":   res = "Art/Architecture/crypt_stone_deck";  targetH = 2.15f; yOff = -0.42f; deckTint = new Color(1.18f, 0.72f, 0.62f, 1f); break;
                case "snow":      res = "Art/Architecture/stone_shrine_deck"; targetH = 1.85f; yOff = -0.45f; deckTint = new Color(0.84f, 0.96f, 1.15f, 1f); break;
                case "thunder":   res = "Art/Architecture/summit_gold_deck";  targetH = 2.10f; yOff = -0.41f; deckTint = new Color(0.86f, 0.95f, 1.12f, 1f); break;
                case "dojo":      res = "Art/Architecture/dojo_wood_deck";    targetH = 1.95f; yOff = -0.40f; break;
                case "summit":    res = "Art/Architecture/summit_gold_deck";  targetH = 2.10f; yOff = -0.41f; break;
                case "higanbana": res = "Art/Architecture/crypt_stone_deck";  targetH = 2.15f; yOff = -0.42f; deckTint = new Color(1.08f, 0.64f, 0.74f, 1f); break;
                default:          res = "Art/Architecture/roof_deck";         targetH = 1.72f; yOff = -0.42f; break;
            }
            var sp = LoadSprite(res);
            if (sp == null) return;

            bool flush = theme == "torii" || theme == "snow";
            float s = targetH / sp.bounds.size.y;
            float tileW = sp.bounds.size.x * s;
            float step = flush ? tileW : tileW * 0.88f;
            float len = x1 - x0;
            int count = Mathf.Max(1, Mathf.CeilToInt(len / step));
            float actualStep = len / count;

            for (int i = 0; i < count; i++)
            {
                float cx = x0 + actualStep * (i + 0.5f);
                var tile = new GameObject($"Deck_{i}");
                tile.transform.SetParent(_worldRoot, false);
                tile.transform.position = new Vector3(cx, y + targetH * yOff, 0f);
                tile.transform.localScale = new Vector3((actualStep * (flush ? 1.003f : 1.22f)) / sp.bounds.size.x, s, 1f);
                var sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite = sp; sr.sharedMaterial = _litMat; sr.sortingOrder = 5; sr.color = deckTint;
            }
        }

        private void BuildBiomePlatform(PlatformSpec p, string theme)
        {
            string res;
            switch (theme)
            {
                case "torii":     res = "Art/Architecture/stone_ledge_platform"; break;
                case "snow":      res = "Art/Architecture/stone_ledge_platform"; break;
                case "well":
                case "volcano":
                case "higanbana": res = "Art/Architecture/crypt_slab_platform"; break;
                case "dojo":      res = "Art/Architecture/dojo_beam_platform"; break;
                case "bridge":    res = "Art/Architecture/bridge_timber_platform"; break;
                case "thunder":
                case "summit":    res = p.isPagoda ? "Art/Architecture/pagoda_platform" : "Art/Architecture/bridge_timber_platform"; break;
                default:          res = p.isPagoda ? "Art/Architecture/pagoda_platform" : "Art/Architecture/eave_platform"; break;
            }
            var sp = LoadSprite(res);
            if (sp == null) return;
            float w = p.x1 - p.x0;
            float sx = (w * 1.12f) / sp.bounds.size.x;
            float sy = Mathf.Clamp(sx * 0.84f, 0.50f, 0.86f);
            var go = new GameObject("Platform");
            go.transform.SetParent(_worldRoot, false);
            go.transform.position = new Vector3((p.x0 + p.x1) * 0.5f, p.y - sp.bounds.size.y * sy * 0.39f, 0f);
            go.transform.localScale = new Vector3(sx, sy, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sharedMaterial = _litMat; sr.sortingOrder = 8;
        }

        private void DressBiomeStage(StageDef stage)
        {
            string theme = stage.theme;
            int idx = 0;
            for (float x = 2.0f; x <= stage.stageLength - 1.5f; x += 5.4f, idx++)
            {
                int pick = idx % 4;
                if (theme == "torii")
                {
                    if (pick == 0) CreateProp("Sakura", "Art/Props/sakura_tree_prop", new Vector3(x, -0.1f, 0f), 6.1f, 1);
                    else if (pick == 1)
                    {
                        var t = CreateProp("StoneToro", "Art/Props/stone_toro_lantern", new Vector3(x, 0f, 0f), 2.35f, 3);
                        AddPointLight2D(t.transform, new Vector3(0f, 0.45f, 0f), new Color(1f, 0.65f, 0.3f), 0.95f, 4.2f, 0.14f);
                    }
                    else if (pick == 2) CreateProp("Torii", "Art/Props/torii_gate", new Vector3(x, 0f, 0f), 5.3f, 2);
                    else { CreateProp("Bamboo", "Art/Props/bamboo_cluster_prop", new Vector3(x, -0.05f, 0f), 4.6f, 1); CreateProp("Kitsune", "Art/Props/kitsune_statue", new Vector3(x + 1.4f, 0f, 0f), 1.8f, 4); }
                }
                else if (theme == "rooftops")
                {
                    if (pick == 0 || pick == 2) CreateProp("Banner", "Art/Props/crimson_banner_prop", new Vector3(x, 0f, 0f), 4.2f, 2);
                    else
                    {
                        var l = CreateProp("Lantern", "Art/Props/lantern_stand", new Vector3(x, 0f, 0f), 2.4f, 3);
                        AddPointLight2D(l.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.58f, 0.24f), 1.15f, 4.5f, 0.16f);
                    }
                }
                else if (theme == "bridge")
                {
                    if (pick == 0) CreateProp("Bamboo", "Art/Props/bamboo_cluster_prop", new Vector3(x, -0.1f, 0f), 4.8f, 1);
                    else if (pick == 1)
                    {
                        var b = CreateProp("Brazier", "Art/Props/crypt_brazier_prop", new Vector3(x, 0f, 0f), 2.25f, 3);
                        AddPointLight2D(b.transform, new Vector3(0f, 0.7f, 0f), new Color(0.32f, 0.92f, 1f), 1.15f, 4.8f, 0.18f);
                    }
                    else if (pick == 2) CreateProp("StoneToro", "Art/Props/stone_toro_lantern", new Vector3(x, 0f, 0f), 2.25f, 3);
                    else CreateProp("Kitsune", "Art/Props/kitsune_statue", new Vector3(x, 0f, 0f), 1.85f, 4);
                }
                else if (theme == "well")
                {
                    if (pick == 0 || pick == 2) CreateProp("WitheredTree", "Art/Props/withered_sakura_prop", new Vector3(x, -0.05f, 0f), 5.3f, 1);
                    else
                    {
                        var b = CreateProp("CryptBrazier", "Art/Props/crypt_brazier_prop", new Vector3(x, 0f, 0f), 2.35f, 3);
                        AddPointLight2D(b.transform, new Vector3(0f, 0.72f, 0f), new Color(0.35f, 0.88f, 1f), 1.35f, 5.4f, 0.22f);
                    }
                }
                else if (theme == "dojo")
                {
                    if (pick == 0) CreateProp("WeaponRack", "Art/Props/dojo_weapon_rack", new Vector3(x, 0f, 0f), 2.3f, 3);
                    else if (pick == 1) CreateProp("Banner", "Art/Props/crimson_banner_prop", new Vector3(x, 0f, 0f), 4.3f, 2);
                    else if (pick == 2)
                    {
                        var f = CreateProp("Forge", "Art/Props/forge_anvil_prop", new Vector3(x, 0f, 0f), 3.0f, 3);
                        AddPointLight2D(f.transform, new Vector3(-0.3f, 0.3f, 0f), new Color(1f, 0.52f, 0.20f), 1.45f, 5.2f, 0.22f);
                    }
                    else CreateProp("WeaponRack", "Art/Props/dojo_weapon_rack", new Vector3(x, 0f, 0f), 2.25f, 3);
                }
                else if (theme == "volcano")
                {
                    if (pick == 0 || pick == 2) CreateProp("VolcanoTorii", "Art/Props/torii_gate", new Vector3(x, 0f, 0f), 5.0f, 1, new Color(0.75f, 0.42f, 0.36f, 1f));
                    else
                    {
                        var b = CreateProp("LavaBrazier", "Art/Props/crypt_brazier_prop", new Vector3(x, 0f, 0f), 2.4f, 3, new Color(1.25f, 0.72f, 0.48f, 1f));
                        AddPointLight2D(b.transform, new Vector3(0f, 0.72f, 0f), new Color(1.0f, 0.45f, 0.14f), 1.45f, 5.4f, 0.24f);
                    }
                }
                else if (theme == "snow")
                {
                    if (pick == 0) CreateProp("FrostTree", "Art/Props/withered_sakura_prop", new Vector3(x, -0.05f, 0f), 5.4f, 1, new Color(0.80f, 0.96f, 1.18f, 1f));
                    else if (pick == 1 || pick == 3)
                    {
                        var l = CreateProp("IceToro", "Art/Props/stone_toro_lantern", new Vector3(x, 0f, 0f), 2.3f, 3, new Color(0.84f, 0.96f, 1.15f, 1f));
                        AddPointLight2D(l.transform, new Vector3(0f, 0.55f, 0f), new Color(0.45f, 0.92f, 1.0f), 1.15f, 4.8f, 0.16f);
                    }
                    else CreateProp("SnowTorii", "Art/Props/torii_gate", new Vector3(x, 0f, 0f), 5.2f, 2, new Color(0.92f, 0.96f, 1.12f, 1f));
                }
                else if (theme == "thunder")
                {
                    if (pick == 0 || pick == 2) CreateProp("ThunderBanner", "Art/Props/crimson_banner_prop", new Vector3(x, 0f, 0f), 4.4f, 2, new Color(0.74f, 0.88f, 1.18f, 1f));
                    else
                    {
                        var b = CreateProp("ThunderBrazier", "Art/Props/crypt_brazier_prop", new Vector3(x, 0f, 0f), 2.35f, 3, new Color(0.82f, 0.95f, 1.18f, 1f));
                        AddPointLight2D(b.transform, new Vector3(0f, 0.75f, 0f), new Color(0.38f, 0.88f, 1.0f), 1.35f, 5.4f, 0.22f);
                    }
                }
                else if (theme == "higanbana")
                {
                    if (pick == 0 || pick == 2) CreateProp("HiganBanner", "Art/Props/crimson_banner_prop", new Vector3(x, 0f, 0f), 4.7f, 2, new Color(1.15f, 0.62f, 0.72f, 1f));
                    else
                    {
                        var b = CreateProp("BloodBrazier", "Art/Props/crypt_brazier_prop", new Vector3(x, 0f, 0f), 2.4f, 3, new Color(1.20f, 0.56f, 0.66f, 1f));
                        AddPointLight2D(b.transform, new Vector3(0f, 0.75f, 0f), new Color(1.0f, 0.22f, 0.36f), 1.50f, 5.6f, 0.25f);
                    }
                }
                else // summit
                {
                    if (pick == 0 || pick == 2) CreateProp("CrimsonBanner", "Art/Props/crimson_banner_prop", new Vector3(x, 0f, 0f), 4.6f, 2);
                    else if (pick == 1) CreateProp("Torii", "Art/Props/torii_gate", new Vector3(x, 0f, 0f), 5.4f, 1);
                    else
                    {
                        var b = CreateProp("SummitBrazier", "Art/Props/crypt_brazier_prop", new Vector3(x, 0f, 0f), 2.35f, 3, new Color(1.1f, 0.78f, 0.85f, 1f));
                        AddPointLight2D(b.transform, new Vector3(0f, 0.72f, 0f), new Color(1f, 0.36f, 0.48f), 1.25f, 5.0f, 0.22f);
                    }
                }
            }
        }

        public GameObject CreateProp(string name, string res, Vector3 groundPos, float targetH, int order, Color? tint = null)
        {
            var sp = LoadSprite(res);
            var go = new GameObject(name);
            go.transform.SetParent(_worldRoot, false);
            float s = (sp != null && sp.bounds.size.y > 0.01f) ? (targetH / sp.bounds.size.y) : 1f;
            go.transform.position = new Vector3(groundPos.x, groundPos.y + targetH * 0.47f, 0f);
            go.transform.localScale = new Vector3(s, s, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sharedMaterial = _litMat; sr.sortingOrder = order;
            if (tint.HasValue) sr.color = tint.Value;
            return go;
        }

        public Light2D AddPointLight2D(Transform parent, Vector3 offset, Color col, float intensity, float radius, float flicker = 0.16f)
        {
            var lgo = new GameObject("PointLight2D");
            lgo.transform.SetParent(parent, false);
            lgo.transform.localPosition = offset;
            var l = lgo.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point; l.color = col; l.intensity = intensity;
            l.pointLightInnerRadius = radius * 0.18f; l.pointLightOuterRadius = radius; l.falloffIntensity = 0.58f;
            if (flicker > 0.01f) { var fl = lgo.AddComponent<FlickerLight2D>(); fl.Target = l; fl.BaseIntensity = intensity; fl.Amp = flicker; }
            return l;
        }

        public void UpdateAtmosphere(Vector3 camPos, float dt, bool musouActive)
        {
            if (_sakuraPetals.Count > 0)
            {
                float tNow = Time.unscaledTime;
                float minX = camPos.x - 14.5f, maxX = camPos.x + 14.5f;
                float minY = camPos.y - 7.5f,  maxY = camPos.y + 7.5f;
                float gust = musouActive ? 1.65f : 1.0f;
                for (int i = 0; i < _sakuraPetals.Count; i++)
                {
                    var p = _sakuraPetals[i];
                    if (p.Tf == null) continue;
                    float sway = Mathf.Sin(tNow * p.FlutterFreq + p.FlutterPhase) * p.SwayAmp;
                    p.X += (p.Vx * gust + sway) * dt;
                    p.Y += p.Vy * (musouActive ? 1.25f : 1f) * dt;
                    p.RotZ += p.RotSpd * dt;

                    if (Mathf.Abs(p.X - camPos.x) > 16.5f) p.X = camPos.x + Random.Range(-14.0f, 14.0f);
                    else if (p.X < minX) p.X = maxX - Random.Range(0f, 1.5f);
                    else if (p.X > maxX) p.X = minX + Random.Range(0f, 1.5f);
                    if (p.Y < minY) { p.Y = maxY + Random.Range(0f, 1.2f); p.X = camPos.x + Random.Range(-13.5f, 14.0f); }
                    else if (p.Y > maxY + 2.2f) p.Y = minY + Random.Range(0f, 2f);

                    float flipY = Mathf.Lerp(0.32f, 1.0f, Mathf.Abs(Mathf.Cos(tNow * p.FlutterFreq * 0.85f + p.FlutterPhase)));
                    p.Tf.position = new Vector3(p.X, p.Y, 0f);
                    p.Tf.localRotation = Quaternion.Euler(0f, 0f, p.RotZ);
                    p.Tf.localScale = new Vector3(p.BaseScale, p.BaseScale * flipY, 1f);
                    _sakuraPetals[i] = p;
                }
            }
            if (_isTownPlazaMode && TownNpcs.Count > 0)
            {
                foreach (var npc in TownNpcs)
                    if (npc.SpineRig != null) npc.SpineRig.StepAnimation(dt);
            }
            if (_isTownPlazaMode && _townBgStrip != null)
                _townBgStrip.position = new Vector3(camPos.x * 0.62f, camPos.y + 0.54f, 10f);
            else if (_bgRenderer != null)
                _bgRenderer.transform.position = new Vector3(camPos.x - camPos.x * 0.045f, camPos.y + 0.15f, 10f);

            if (_chromaPulse > 0f) _chromaPulse = Mathf.Max(0f, _chromaPulse - dt * 2.8f);
            if (_bloomBoost > 0f) _bloomBoost = Mathf.Max(0f, _bloomBoost - dt * 3.2f);
            _musouGlowWeight = Mathf.Lerp(_musouGlowWeight, musouActive ? 1f : 0f, dt * 5f);

            if (_chroma != null) _chroma.intensity.value = Mathf.Clamp01(_chromaPulse);
            if (_bloom != null) _bloom.intensity.value = 0.85f + _bloomBoost * 0.8f + _musouGlowWeight * 0.35f;
            if (_colorAdj != null) _colorAdj.colorFilter.value = Color.Lerp(Color.white, new Color(1.0f, 0.88f, 0.82f), _musouGlowWeight * 0.45f);
            if (_globalLight != null) _globalLight.color = Color.Lerp(_stageLightCol, new Color(1.0f, 0.72f, 0.65f), _musouGlowWeight * 0.45f);
        }

        public void PulseImpact(float chroma = 0.65f, float bloom = 1.0f)
        {
            _chromaPulse = Mathf.Max(_chromaPulse, chroma);
            _bloomBoost = Mathf.Max(_bloomBoost, bloom);
        }

        private Sprite GetOrCreateTelegraphSprite()
        {
            if (_telegraphSprite != null) return _telegraphSprite;
            const int w = 128, h = 48;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float edgeY = Mathf.Min(ny, 1f - ny); // 0 at top/bottom, 0.5 at center
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float edgeX = Mathf.Min(nx, 1f - nx);
                    // Feathered outer corners & glowing crisp hazard rails + subtle diagonal stripes
                    float xMask = Mathf.SmoothStep(0f, 0.08f, edgeX);
                    float yMask = Mathf.SmoothStep(0f, 0.08f, edgeY);
                    bool border = (edgeY < 0.14f || edgeX < 0.035f);
                    float stripe = ((x + y * 2) % 20) < 7 ? 1.18f : 0.78f;
                    float r = border ? 1.00f : 0.92f * stripe;
                    float g = border ? 0.34f : 0.07f;
                    float b = border ? 0.24f : 0.14f;
                    float a = (border ? 0.92f : (0.36f + (0.5f - edgeY) * 0.22f)) * xMask * yMask;
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(r), g, b, Mathf.Clamp01(a)));
                }
            }
            tex.Apply(false, true);
            _telegraphSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return _telegraphSprite;
        }

        public void ClearTelegraphs()
        {
            for (int i = _activeTelegraphs.Count - 1; i >= 0; i--)
                if (_activeTelegraphs[i] != null) Destroy(_activeTelegraphs[i]);
            _activeTelegraphs.Clear();
        }

        /// <summary>Spawns a sleek translucent crimson ground telegraph danger strip before Boss heavy/thunder attacks!</summary>
        public void SpawnGroundTelegraph(Vector3 pos, float width, float height, float duration, Color col)
        {
            var sp = GetOrCreateTelegraphSprite();
            var go = new GameObject("TelegraphZone");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = _unlitMat;
            Color safeCol = new Color(Mathf.Clamp01(col.r), Mathf.Clamp01(col.g), Mathf.Clamp01(col.b), Mathf.Clamp(col.a, 0.55f, 0.92f));
            sr.color = safeCol;
            sr.sortingOrder = 14;
            float sx = width / Mathf.Max(0.01f, sp.bounds.size.x);
            float sy = height / Mathf.Max(0.01f, sp.bounds.size.y);
            var fx = go.AddComponent<TimedFxObject>();
            fx.Life = fx.MaxLife = duration;
            fx.ScaleStart = new Vector3(sx * 0.90f, sy * 0.80f, 1f);
            fx.ScaleEnd = new Vector3(sx * 1.04f, sy * 1.12f, 1f);
            fx.BaseColor = safeCol;
            fx.Sr = sr;
            go.transform.localScale = fx.ScaleStart;
            _activeTelegraphs.Add(go);
        }

        public void SpawnAdditiveFx(string res, Vector3 pos, float s0, float s1, float life, Color hdr, float spin = 0f, Vector3? vel = null, float lightInt = 0f, float lightRad = 4f, int order = 38, bool flipX = false, float angleDeg = 0f)
        {
            var sp = LoadSprite(res);
            if (sp == null) return;
            var go = new GameObject("Fx_" + res);
            go.transform.position = pos;
            if (Mathf.Abs(angleDeg) > 0.01f) go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sharedMaterial = _addHdrMat; sr.color = hdr; sr.sortingOrder = order;

            float sx = flipX ? -1f : 1f;
            var fx = go.AddComponent<TimedFxObject>();
            fx.Life = fx.MaxLife = life;
            fx.ScaleStart = new Vector3(sx * s0, s0, 1f);
            fx.ScaleEnd = new Vector3(sx * s1, s1, 1f);
            fx.SpinSpeed = spin; fx.Velocity = vel ?? Vector3.zero; fx.BaseColor = hdr; fx.Sr = sr;
            go.transform.localScale = fx.ScaleStart;

            if (lightInt > 0.05f)
            {
                var l = go.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.color = new Color(Mathf.Min(1f, hdr.r), Mathf.Min(1f, hdr.g), Mathf.Min(1f, hdr.b));
                l.intensity = lightInt; l.pointLightOuterRadius = lightRad; l.pointLightInnerRadius = lightRad * 0.15f;
                fx.PointLight = l; fx.LightBaseIntensity = lightInt;
            }
        }

        public void SpawnSparkBurst(Vector3 pos, Color hdr, int count = 18, float speed = 7.5f, float life = 0.40f)
        {
            var go = new GameObject("Sparks");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.loop = false; m.duration = life; m.stopAction = ParticleSystemStopAction.Destroy;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.42f);
            m.startColor = hdr; m.gravityModifier = 0.45f;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.25f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _sparkMat; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.08f; r.lengthScale = 1.6f; r.sortingOrder = 40;
            ps.Play();
        }

        public void SpawnSpineGhost(Spine38SkeletonRenderer src, Color hdr, float life = 0.28f)
        {
            if (src == null || src.AtlasTexture == null) return;
            var mesh = src.CloneCurrentMeshSnapshot();
            if (mesh == null || mesh.vertexCount == 0) return;
            var go = new GameObject("GhostTrail");
            go.transform.position = src.transform.position + new Vector3(0f, 0f, 0.02f);
            go.transform.localScale = src.transform.localScale;
            var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = new Material(_addHdrMat); mat.mainTexture = src.AtlasTexture;
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdr);
            mr.sharedMaterial = mat; mr.sortingOrder = 22;
            var fx = go.AddComponent<TimedFxObject>();
            fx.Life = fx.MaxLife = life; fx.ScaleStart = go.transform.localScale; fx.ScaleEnd = go.transform.localScale * 1.03f;
            fx.BaseColor = hdr; fx.Mr = mr; fx.InitMat(mat);
        }
    }
}
