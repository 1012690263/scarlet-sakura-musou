using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace Yukine.SpineRuntime
{
    /// <summary>
    /// Native Unity URP 2D Skeletal Animation, 2-Bone IK, Weighted Mesh, Multi-Skin & Event Renderer
    /// for Yukine's exported Spine 3.8.75 JSON + TextureAtlas.
    /// Renders Normal slots with URP 2D Sprite-Lit-Default (receiving real Light2D illumination!)
    /// and Additive VFX slots with HDR Additive shader (triggering real GPU Bloom!).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class Spine38SkeletonRenderer : MonoBehaviour
    {
        public const float PixelsPerUnit = 100f;

        [Header("Runtime State")]
        public bool IsAirborne = false;
        public float FacingSign = 1f;
        public float UniformScale = 1f;
        public Color GlobalTint = Color.white;
        public float FlashWhiteAmount = 0f;

        public event Action<string, string> OnAnimEvent;
        public event Action<string> OnAnimComplete;

        public string CurrentAnimName => _curAnimName;
        public float CurrentAnimTime => _curTime;
        public bool HasAnimation(string name) => !string.IsNullOrEmpty(name) && _anims.ContainsKey(name);

        // Atlas structures
        private class AtlasRegion
        {
            public string name;
            public bool rotate;
            public int x, y, w, h, origW, origH, offX, offY;
        }
        private int _atlasW = 1, _atlasH = 1;
        private readonly Dictionary<string, AtlasRegion> _regions = new Dictionary<string, AtlasRegion>();

        // Skeleton structures
        private class BoneData
        {
            public int index;
            public string name;
            public BoneData parent;
            public float length, setupX, setupY, setupRot, setupSX = 1f, setupSY = 1f;
            public string transform = "normal";
            // Live pose
            public float x, y, rot, sx = 1f, sy = 1f;
            // World affine in Spine pixel space
            public float a = 1f, b = 0f, c = 0f, d = 1f, wx = 0f, wy = 0f, wrot = 0f;
        }

        private class SlotData
        {
            public string name;
            public BoneData bone;
            public string setupAttachment;
            public string attachment;
            public Color setupColor = Color.white;
            public Color color = Color.white;
            public bool additive;
        }

        private class IkData
        {
            public string name;
            public BoneData parentBone, childBone, targetBone;
            public bool setupBend = true, bendPositive = true;
            public float setupMix = 1f, mix = 1f;
        }

        private class AttachmentData
        {
            public bool isMesh;
            public string regionName;
            // Region
            public float x, y, rotation, scaleX = 1f, scaleY = 1f;
            // Mesh
            public float[] uvs;
            public float[] vertices;
            public int[] triangles;
            public bool isWeighted;
        }

        private struct Keyframe
        {
            public float time;
            public float v0, v1;
            public Color col;
            public string str;
            public bool hasCurve, stepped;
            public float cx1, cy1, cx2, cy2;
        }

        private class BoneTimeline
        {
            public Keyframe[] rotate, translate, scale;
        }
        private class SlotTimeline
        {
            public Keyframe[] attachment, color;
        }
        private class AnimClip
        {
            public float duration;
            public Dictionary<int, BoneTimeline> bones = new Dictionary<int, BoneTimeline>();
            public Dictionary<int, SlotTimeline> slots = new Dictionary<int, SlotTimeline>();
            public Dictionary<int, Keyframe[]> ik = new Dictionary<int, Keyframe[]>();
            public Keyframe[] events;
        }

        private readonly List<BoneData> _bones = new List<BoneData>();
        private readonly Dictionary<string, BoneData> _boneMap = new Dictionary<string, BoneData>();
        private readonly List<SlotData> _slots = new List<SlotData>();
        private readonly Dictionary<string, SlotData> _slotMap = new Dictionary<string, SlotData>();
        private readonly List<IkData> _iks = new List<IkData>();
        private readonly Dictionary<string, IkData> _ikMap = new Dictionary<string, IkData>();
        private readonly Dictionary<string, Dictionary<string, Dictionary<string, AttachmentData>>> _skins =
            new Dictionary<string, Dictionary<string, Dictionary<string, AttachmentData>>>();
        private readonly Dictionary<string, Dictionary<string, AttachmentData>> _activeSkin =
            new Dictionary<string, Dictionary<string, AttachmentData>>();
        private readonly Dictionary<string, AnimClip> _anims = new Dictionary<string, AnimClip>();

        // Live Pose-Snapshot Smoothstep Blending State
        private string _curAnimName;
        private float _curTime;
        private bool _curLoop;
        private bool _curCompleted;
        private float _curRootXScale = 1f;

        private bool _hasSnapshot;
        private float _mixTime, _mixDur;
        private float[] _snapX, _snapY, _snapRot, _snapSX, _snapSY;
        private float[] _snapIkMix;

        // Unity Mesh & Dual Materials (Lit Normal + HDR Additive VFX)
        private Mesh _mesh;
        private MeshFilter _mf;
        private MeshRenderer _mr;
        private readonly List<Vector3> _verts = new List<Vector3>(4096);
        private readonly List<Vector2> _uvs = new List<Vector2>(4096);
        private readonly List<Color32> _colors = new List<Color32>(4096);
        private readonly List<int> _trisNormal = new List<int>(6144);
        private readonly List<int> _trisAdditive = new List<int>(1024);
        private float[] _tmpWorldXY = new float[256];
        private Vector2[] _tmpAtlasUV = new Vector2[128];

        private Texture2D _atlasTex;
        private Material _matNormal;
        private Material _matAdd;
        private bool _initialized;

        public Texture2D AtlasTexture => _atlasTex;

        public void InitializeFromResources(string jsonResPath, string atlasResPath, string texResPath, int sortingOrder = 25, string[] initialSkins = null)
        {
            if (_initialized) return;

            var jsonAsset = Resources.Load<TextAsset>(jsonResPath);
            var atlasAsset = Resources.Load<TextAsset>(atlasResPath);
            var tex = Resources.Load<Texture2D>(texResPath);
            if (!jsonAsset || !atlasAsset || !tex)
            {
                Debug.LogError($"[Spine38] Missing Spine resources: {jsonResPath}, {atlasResPath}, {texResPath}");
                return;
            }
            _atlasTex = tex;

            ParseAtlas(atlasAsset.text);
            ParseSkeletonJson(jsonAsset.text);

            _mf = GetComponent<MeshFilter>();
            _mr = GetComponent<MeshRenderer>();
            _mesh = new Mesh { name = "YukineSpineMesh" };
            _mesh.MarkDynamic();
            _mf.sharedMesh = _mesh;

            // Material 0: URP 2D Sprite-Lit-Default so Light2D lanterns & moonlight illuminate Yukine!
            var litTemplate = Resources.Load<Material>("Materials/URP2D_Lit");
            Shader litShader = litTemplate != null ? litTemplate.shader
                            : (Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")
                            ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                            ?? Shader.Find("Sprites/Default"));
            _matNormal = new Material(litShader) { name = "Yukine_URP2D_Lit" };
            _matNormal.mainTexture = tex;

            // Material 1: Custom URP 2D HDR Additive for sword slashes & parry glints -> triggers real GPU Bloom!
            var addTemplate = Resources.Load<Material>("Materials/URP2D_AdditiveHDR");
            Shader addShader = addTemplate != null ? addTemplate.shader
                            : (Shader.Find("Yukine/URP2D_AdditiveHDR")
                            ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                            ?? Shader.Find("Sprites/Default"));
            _matAdd = new Material(addShader) { name = "Yukine_HDR_Additive" };
            _matAdd.mainTexture = tex;
            if (_matAdd.HasProperty("_Color")) _matAdd.SetColor("_Color", new Color(2.1f, 2.1f, 2.1f, 1f));
            _matAdd.renderQueue = (int)RenderQueue.Transparent + 10;

            _mr.sharedMaterials = new[] { _matNormal, _matAdd };
            _mr.sortingOrder = sortingOrder;

            _snapX = new float[_bones.Count];
            _snapY = new float[_bones.Count];
            _snapRot = new float[_bones.Count];
            _snapSX = new float[_bones.Count];
            _snapSY = new float[_bones.Count];
            _snapIkMix = new float[_iks.Count];

            SetCombinedSkins(initialSkins ?? new[] { "default" });
            SetToSetupPose();
            UpdateWorldTransform();
            RebuildMesh();
            _initialized = true;
        }

        public void SetCombinedSkins(IEnumerable<string> skinNames)
        {
            _activeSkin.Clear();
            foreach (var sn in skinNames)
            {
                if (!_skins.TryGetValue(sn, out var src)) continue;
                foreach (var kvSlot in src)
                {
                    if (!_activeSkin.TryGetValue(kvSlot.Key, out var dstSlot))
                    {
                        dstSlot = new Dictionary<string, AttachmentData>();
                        _activeSkin[kvSlot.Key] = dstSlot;
                    }
                    foreach (var kvPh in kvSlot.Value)
                        dstSlot[kvPh.Key] = kvPh.Value;
                }
            }
        }

        public void SetAnimation(string name, bool loop = false, float mixDur = 0.08f, float startTime = 0f, float rootXScale = 1f)
        {
            if (!_initialized || !_anims.ContainsKey(name)) return;
            if (!string.IsNullOrEmpty(_curAnimName) && mixDur > 0.005f)
            {
                for (int i = 0; i < _bones.Count; i++)
                {
                    var b = _bones[i];
                    _snapX[i] = b.x; _snapY[i] = b.y; _snapRot[i] = b.rot; _snapSX[i] = b.sx; _snapSY[i] = b.sy;
                }
                for (int i = 0; i < _iks.Count; i++) _snapIkMix[i] = _iks[i].mix;
                _hasSnapshot = true;
                _mixTime = 0f;
                _mixDur = mixDur;
            }
            else _hasSnapshot = false;

            _curAnimName = name;
            _curTime = startTime;
            _curLoop = loop;
            _curCompleted = false;
            _curRootXScale = rootXScale;
        }

        public void StepAnimation(float dt)
        {
            if (!_initialized || string.IsNullOrEmpty(_curAnimName)) return;
            var clip = _anims[_curAnimName];
            float prevTime = _curTime;
            _curTime += dt;
            if (!_curLoop && _curTime >= clip.duration && !_curCompleted)
                _curCompleted = true;

            SetToSetupPose();
            ApplyClip(clip, _curTime, prevTime, _curLoop);

            if (_hasSnapshot)
            {
                _mixTime += dt;
                float raw = Mathf.Clamp01(_mixTime / _mixDur);
                float ease = raw * raw * (3f - 2f * raw);
                for (int i = 0; i < _bones.Count; i++)
                {
                    var b = _bones[i];
                    b.x = Mathf.Lerp(_snapX[i], b.x, ease);
                    b.y = Mathf.Lerp(_snapY[i], b.y, ease);
                    b.rot = LerpAngleDeg(_snapRot[i], b.rot, ease);
                    b.sx = Mathf.Lerp(_snapSX[i], b.sx, ease);
                    b.sy = Mathf.Lerp(_snapSY[i], b.sy, ease);
                }
                for (int i = 0; i < _iks.Count; i++)
                    _iks[i].mix = Mathf.Lerp(_snapIkMix[i], _iks[i].mix, ease);
                if (raw >= 1f) _hasSnapshot = false;
            }

            UpdateWorldTransform();
            RebuildMesh();

            if (_curCompleted)
            {
                string done = _curAnimName;
                _curCompleted = false;
                OnAnimComplete?.Invoke(done);
            }
        }

        /// <summary>Snapshot current mesh geometry as a fading Unity Ghost Trail copy!</summary>
        public Mesh CloneCurrentMeshSnapshot()
        {
            var copy = new Mesh();
            copy.vertices = _mesh.vertices;
            copy.uv = _mesh.uv;
            copy.colors32 = _mesh.colors32;
            copy.triangles = _mesh.GetTriangles(0);
            copy.RecalculateBounds();
            return copy;
        }

        private void SetToSetupPose()
        {
            for (int i = 0; i < _bones.Count; i++)
            {
                var b = _bones[i];
                b.x = b.setupX; b.y = b.setupY; b.rot = b.setupRot; b.sx = b.setupSX; b.sy = b.setupSY;
            }
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                s.attachment = s.setupAttachment;
                s.color = s.setupColor;
            }
            for (int i = 0; i < _iks.Count; i++)
            {
                var ik = _iks[i];
                ik.mix = ik.setupMix;
                ik.bendPositive = ik.setupBend;
            }
        }

        private void ApplyClip(AnimClip clip, float time, float prevTime, bool loop)
        {
            float dur = clip.duration;
            float t = loop ? (((time % dur) + dur) % dur) : Mathf.Clamp(time, 0f, dur);

            foreach (var kv in clip.bones)
            {
                var b = _bones[kv.Key];
                var bt = kv.Value;
                if (bt.rotate != null)
                    b.rot = b.setupRot + SampleScalar(bt.rotate, t, true);
                if (bt.translate != null)
                {
                    SampleVec2(bt.translate, t, 0f, 0f, out float ox, out float oy);
                    if (_curRootXScale < 0.999f && (b.name == "hip" || b.name == "ik_foot_front" || b.name == "ik_foot_back" || b.name == "shadow"))
                        ox *= _curRootXScale;
                    b.x = b.setupX + ox;
                    b.y = b.setupY + oy;
                }
                if (bt.scale != null)
                {
                    SampleVec2(bt.scale, t, 1f, 1f, out float sx, out float sy);
                    b.sx = b.setupSX * sx;
                    b.sy = b.setupSY * sy;
                }
            }

            foreach (var kv in clip.slots)
            {
                var s = _slots[kv.Key];
                var st = kv.Value;
                if (st.attachment != null)
                {
                    string chosen = s.setupAttachment;
                    for (int i = 0; i < st.attachment.Length; i++)
                    {
                        if (t >= st.attachment[i].time) chosen = st.attachment[i].str;
                        else break;
                    }
                    s.attachment = chosen;
                }
                if (st.color != null)
                {
                    s.color = SampleColor(st.color, t, s.setupColor);
                }
            }

            foreach (var kv in clip.ik)
            {
                _iks[kv.Key].mix = SampleScalar(kv.Value, t, false);
            }

            if (clip.events != null && OnAnimEvent != null && prevTime >= 0f)
            {
                float pT = loop ? (((prevTime % dur) + dur) % dur) : prevTime;
                bool wrapped = loop && t < pT;
                for (int i = 0; i < clip.events.Length; i++)
                {
                    float et = clip.events[i].time;
                    bool fired = wrapped
                        ? ((et > pT && et <= dur) || (et >= 0f && et <= t))
                        : ((et > pT && et <= t) || (prevTime == 0f && et == 0f && t > 0f));
                    if (fired) OnAnimEvent.Invoke(clip.events[i].str, _curAnimName);
                }
            }
        }

        private void UpdateBone(BoneData b)
        {
            var p = b.parent;
            if (p == null)
            {
                float r = b.rot * Mathf.Deg2Rad;
                float c = Mathf.Cos(r), s = Mathf.Sin(r);
                b.a = c * b.sx; b.b = -s * b.sy;
                b.c = s * b.sx; b.d = c * b.sy;
                b.wx = b.x; b.wy = b.y; b.wrot = b.rot;
            }
            else if (b.transform == "noRotationOrReflection")
            {
                b.wx = p.a * b.x + p.b * b.y + p.wx;
                b.wy = p.c * b.x + p.d * b.y + p.wy;
                float r = b.rot * Mathf.Deg2Rad;
                float c = Mathf.Cos(r), s = Mathf.Sin(r);
                b.a = c * b.sx; b.b = -s * b.sy;
                b.c = s * b.sx; b.d = c * b.sy;
                b.wrot = b.rot;
            }
            else
            {
                b.wx = p.a * b.x + p.b * b.y + p.wx;
                b.wy = p.c * b.x + p.d * b.y + p.wy;
                float r = b.rot * Mathf.Deg2Rad;
                float cos = Mathf.Cos(r), sin = Mathf.Sin(r);
                float la = cos * b.sx, lb = -sin * b.sy;
                float lc = sin * b.sx, ld = cos * b.sy;
                b.a = p.a * la + p.b * lc;
                b.b = p.a * lb + p.b * ld;
                b.c = p.c * la + p.d * lc;
                b.d = p.c * lb + p.d * ld;
                b.wrot = p.wrot + b.rot;
            }
        }

        private void ApplyIK2(IkData ik)
        {
            if (ik.mix <= 1e-4f || ik.parentBone == null || ik.childBone == null || ik.targetBone == null) return;
            var parent = ik.parentBone;
            var child = ik.childBone;
            var target = ik.targetBone;
            float bendDir = ik.bendPositive ? 1f : -1f;

            float px = parent.wx, py = parent.wy;
            float tx = target.wx, ty = target.wy;
            float L1 = Mathf.Sqrt((child.wx - px) * (child.wx - px) + (child.wy - py) * (child.wy - py));
            float L2 = child.length > 0.01f ? child.length : 94f;
            if (L1 < 1e-3f || L2 < 1e-3f) return;

            float dx = tx - px, dy = ty - py;
            float dist = Mathf.Clamp(Mathf.Sqrt(dx * dx + dy * dy), Mathf.Abs(L1 - L2) + 0.01f, L1 + L2 - 0.01f);
            float baseAng = Mathf.Atan2(dy, dx);
            float cosA = Mathf.Clamp((L1 * L1 + dist * dist - L2 * L2) / (2f * L1 * dist), -1f, 1f);
            float cosB = Mathf.Clamp((L1 * L1 + L2 * L2 - dist * dist) / (2f * L1 * L2), -1f, 1f);
            float angA = Mathf.Acos(cosA);
            float angB = Mathf.Acos(cosB);

            float desiredParentW = (baseAng - bendDir * angA) * Mathf.Rad2Deg;
            float desiredChildL = (bendDir * (Mathf.PI - angB)) * Mathf.Rad2Deg;
            float parentBaseW = parent.parent != null ? parent.parent.wrot : 0f;
            parent.rot = LerpAngleDeg(parent.rot, desiredParentW - parentBaseW, ik.mix);
            child.rot = LerpAngleDeg(child.rot, desiredChildL, ik.mix);

            UpdateBone(parent);
            UpdateBone(child);
            for (int i = child.index + 1; i < _bones.Count; i++)
            {
                var bn = _bones[i];
                if (bn.parent == child || bn.parent == parent) UpdateBone(bn);
            }
        }

        private void UpdateWorldTransform()
        {
            for (int i = 0; i < _bones.Count; i++) UpdateBone(_bones[i]);
            for (int i = 0; i < _iks.Count; i++) ApplyIK2(_iks[i]);
        }

        private AttachmentData GetAttachment(string slotName, string ph)
        {
            if (string.IsNullOrEmpty(ph)) return null;
            if (_activeSkin.TryGetValue(slotName, out var sm) && sm.TryGetValue(ph, out var att)) return att;
            if (_skins.TryGetValue("default", out var defSkin) && defSkin.TryGetValue(slotName, out var dm) && dm.TryGetValue(ph, out var datt)) return datt;
            return null;
        }

        private Vector2 RegionUV(AtlasRegion reg, float sx, float sy)
        {
            float ax, ay;
            if (reg.rotate)
            {
                ax = reg.x + sy;
                ay = reg.y + (reg.w - sx);
            }
            else
            {
                ax = reg.x + sx;
                ay = reg.y + sy;
            }
            // Unity Texture2D UV.y = 0 is bottom, 1 is top!
            return new Vector2(ax / _atlasW, 1f - (ay / _atlasH));
        }

        private void RebuildMesh()
        {
            _verts.Clear();
            _uvs.Clear();
            _colors.Clear();
            _trisNormal.Clear();
            _trisAdditive.Clear();

            float invPpu = (1f / PixelsPerUnit) * UniformScale;
            float sx = FacingSign * invPpu;
            float sy = invPpu;
            float zStep = -0.0012f; // Subtle front-to-back Z bias prevents any Z-fighting between layered slots!

            for (int si = 0; si < _slots.Count; si++)
            {
                var slot = _slots[si];
                if (string.IsNullOrEmpty(slot.attachment) || slot.color.a <= 0.004f) continue;
                if (IsAirborne && (slot.name == "vfx_shadow" || (slot.name == "vfx_world" && slot.attachment == "vfx_air_ring"))) continue;

                var att = GetAttachment(slot.name, slot.attachment);
                if (att == null || !_regions.TryGetValue(att.regionName, out var reg)) continue;

                Color finalCol = slot.color * GlobalTint;
                if (FlashWhiteAmount > 0.01f && !slot.additive)
                {
                    finalCol = Color.Lerp(finalCol, new Color(2f, 2f, 2f, finalCol.a), FlashWhiteAmount);
                }
                Color32 col32 = finalCol;
                var triTarget = slot.additive ? _trisAdditive : _trisNormal;
                float z = si * zStep;

                if (att.isMesh)
                {
                    int nVerts = att.uvs.Length / 2;
                    if (_tmpWorldXY.Length < nVerts * 2) _tmpWorldXY = new float[nVerts * 2];
                    if (_tmpAtlasUV.Length < nVerts) _tmpAtlasUV = new Vector2[nVerts];

                    if (att.isWeighted)
                    {
                        int vi = 0;
                        for (int k = 0; k < nVerts; k++)
                        {
                            int bc = (int)att.vertices[vi++];
                            float wx = 0f, wy = 0f;
                            for (int j = 0; j < bc; j++)
                            {
                                var b = _bones[(int)att.vertices[vi++]];
                                float lx = att.vertices[vi++], ly = att.vertices[vi++], wt = att.vertices[vi++];
                                wx += (b.a * lx + b.b * ly + b.wx) * wt;
                                wy += (b.c * lx + b.d * ly + b.wy) * wt;
                            }
                            _tmpWorldXY[k * 2] = wx;
                            _tmpWorldXY[k * 2 + 1] = wy;
                        }
                    }
                    else
                    {
                        var b = slot.bone;
                        for (int k = 0; k < nVerts; k++)
                        {
                            float lx = att.vertices[k * 2], ly = att.vertices[k * 2 + 1];
                            _tmpWorldXY[k * 2] = b.a * lx + b.b * ly + b.wx;
                            _tmpWorldXY[k * 2 + 1] = b.c * lx + b.d * ly + b.wy;
                        }
                    }

                    float topPad = reg.origH - reg.h - reg.offY;
                    int baseV = _verts.Count;
                    for (int k = 0; k < nVerts; k++)
                    {
                        float psx = att.uvs[k * 2] * reg.origW - reg.offX;
                        float psy = att.uvs[k * 2 + 1] * reg.origH - topPad;
                        _verts.Add(new Vector3(_tmpWorldXY[k * 2] * sx, _tmpWorldXY[k * 2 + 1] * sy, z));
                        _uvs.Add(RegionUV(reg, psx, psy));
                        _colors.Add(col32);
                    }
                    for (int t = 0; t < att.triangles.Length; t += 3)
                    {
                        triTarget.Add(baseV + att.triangles[t]);
                        triTarget.Add(baseV + att.triangles[t + 1]);
                        triTarget.Add(baseV + att.triangles[t + 2]);
                    }
                }
                else
                {
                    var b = slot.bone;
                    float ar = att.rotation * Mathf.Deg2Rad;
                    float cos = Mathf.Cos(ar), sin = Mathf.Sin(ar);
                    float x0 = (-reg.origW * 0.5f + reg.offX) * att.scaleX;
                    float x1 = x0 + reg.w * att.scaleX;
                    float y0 = (-reg.origH * 0.5f + reg.offY) * att.scaleY;
                    float y1 = y0 + reg.h * att.scaleY;

                    int baseV = _verts.Count;
                    AddRegionCorner(b, att.x, att.y, cos, sin, x0, y0, reg, 0, reg.h, sx, sy, z, col32);
                    AddRegionCorner(b, att.x, att.y, cos, sin, x1, y0, reg, reg.w, reg.h, sx, sy, z, col32);
                    AddRegionCorner(b, att.x, att.y, cos, sin, x1, y1, reg, reg.w, 0, sx, sy, z, col32);
                    AddRegionCorner(b, att.x, att.y, cos, sin, x0, y1, reg, 0, 0, sx, sy, z, col32);

                    triTarget.Add(baseV); triTarget.Add(baseV + 1); triTarget.Add(baseV + 2);
                    triTarget.Add(baseV); triTarget.Add(baseV + 2); triTarget.Add(baseV + 3);
                }
            }

            _mesh.Clear();
            _mesh.SetVertices(_verts);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_colors);
            _mesh.subMeshCount = 2;
            _mesh.SetTriangles(_trisNormal, 0);
            _mesh.SetTriangles(_trisAdditive, 1);
            _mesh.RecalculateBounds();
        }

        private void AddRegionCorner(BoneData b, float ax, float ay, float cos, float sin, float px, float py,
                                     AtlasRegion reg, float psx, float psy, float sx, float sy, float z, Color32 col)
        {
            float lx = ax + px * cos - py * sin;
            float ly = ay + px * sin + py * cos;
            float wx = b.a * lx + b.b * ly + b.wx;
            float wy = b.c * lx + b.d * ly + b.wy;
            _verts.Add(new Vector3(wx * sx, wy * sy, z));
            _uvs.Add(RegionUV(reg, psx, psy));
            _colors.Add(col);
        }

        // =========================================================================
        // PARSERS & CURVE MATH
        // =========================================================================
        private void ParseAtlas(string text)
        {
            _regions.Clear();
            string[] lines = text.Replace("\r", "").Split('\n');
            AtlasRegion cur = null;
            bool pageFileSeen = false;
            foreach (var raw in lines)
            {
                string line = raw.Trim();
                if (string.IsNullOrEmpty(line)) continue;
                if (!raw.StartsWith(" ") && !line.Contains(":"))
                {
                    if (!pageFileSeen && (line.EndsWith(".png") || line.EndsWith(".webp") || line.EndsWith(".jpg")))
                        pageFileSeen = true;
                    else
                    {
                        cur = new AtlasRegion { name = line };
                        _regions[line] = cur;
                    }
                }
                else if (line.Contains(":"))
                {
                    int idx = line.IndexOf(':');
                    string k = line.Substring(0, idx).Trim();
                    string[] vals = line.Substring(idx + 1).Split(',');
                    if (cur == null)
                    {
                        if (k == "size" && vals.Length >= 2)
                        {
                            _atlasW = int.Parse(vals[0].Trim());
                            _atlasH = int.Parse(vals[1].Trim());
                        }
                    }
                    else
                    {
                        if (k == "rotate") cur.rotate = vals[0].Trim() == "true" || vals[0].Trim() == "90";
                        else if (k == "xy") { cur.x = int.Parse(vals[0].Trim()); cur.y = int.Parse(vals[1].Trim()); }
                        else if (k == "size") { cur.w = int.Parse(vals[0].Trim()); cur.h = int.Parse(vals[1].Trim()); }
                        else if (k == "orig") { cur.origW = int.Parse(vals[0].Trim()); cur.origH = int.Parse(vals[1].Trim()); }
                        else if (k == "offset") { cur.offX = int.Parse(vals[0].Trim()); cur.offY = int.Parse(vals[1].Trim()); }
                    }
                }
            }
        }

        private void ParseSkeletonJson(string jsonText)
        {
            var root = MiniJson.Deserialize(jsonText) as Dictionary<string, object>;
            if (root == null) return;

            if (root.TryGetValue("bones", out var bonesObj) && bonesObj is List<object> bonesList)
            {
                for (int i = 0; i < bonesList.Count; i++)
                {
                    var d = (Dictionary<string, object>)bonesList[i];
                    var b = new BoneData
                    {
                        index = i,
                        name = Str(d, "name", ""),
                        parent = d.ContainsKey("parent") ? _boneMap[Str(d, "parent", "")] : null,
                        length = Flt(d, "length", 0f),
                        setupX = Flt(d, "x", 0f),
                        setupY = Flt(d, "y", 0f),
                        setupRot = Flt(d, "rotation", 0f),
                        setupSX = Flt(d, "scaleX", 1f),
                        setupSY = Flt(d, "scaleY", 1f),
                        transform = Str(d, "transform", "normal"),
                    };
                    _bones.Add(b);
                    _boneMap[b.name] = b;
                }
            }

            if (root.TryGetValue("slots", out var slotsObj) && slotsObj is List<object> slotsList)
            {
                foreach (Dictionary<string, object> d in slotsList)
                {
                    var s = new SlotData
                    {
                        name = Str(d, "name", ""),
                        bone = _boneMap[Str(d, "bone", "")],
                        setupAttachment = Str(d, "attachment", null),
                        setupColor = ParseHex(Str(d, "color", "ffffffff")),
                        additive = Str(d, "blend", "normal") == "additive",
                    };
                    _slots.Add(s);
                    _slotMap[s.name] = s;
                }
            }

            if (root.TryGetValue("ik", out var ikObj) && ikObj is List<object> ikList)
            {
                foreach (Dictionary<string, object> d in ikList)
                {
                    var bl = (List<object>)d["bones"];
                    var ik = new IkData
                    {
                        name = Str(d, "name", ""),
                        parentBone = _boneMap[(string)bl[0]],
                        childBone = bl.Count > 1 ? _boneMap[(string)bl[1]] : null,
                        targetBone = _boneMap[Str(d, "target", "")],
                        setupBend = d.ContainsKey("bendPositive") ? Convert.ToBoolean(d["bendPositive"]) : true,
                        setupMix = Flt(d, "mix", 1f),
                    };
                    _iks.Add(ik);
                    _ikMap[ik.name] = ik;
                }
            }

            if (root.TryGetValue("skins", out var skinsObj) && skinsObj is List<object> skinsList)
            {
                foreach (Dictionary<string, object> sd in skinsList)
                {
                    string sname = Str(sd, "name", "default");
                    var skinDict = new Dictionary<string, Dictionary<string, AttachmentData>>();
                    if (sd.TryGetValue("attachments", out var attsObj) && attsObj is Dictionary<string, object> attsMap)
                    {
                        foreach (var kvSlot in attsMap)
                        {
                            var phDict = new Dictionary<string, AttachmentData>();
                            var phMap = (Dictionary<string, object>)kvSlot.Value;
                            foreach (var kvPh in phMap)
                            {
                                var ad = (Dictionary<string, object>)kvPh.Value;
                                string t = Str(ad, "type", "region");
                                var att = new AttachmentData
                                {
                                    isMesh = (t == "mesh"),
                                    regionName = Str(ad, "path", Str(ad, "name", kvPh.Key)),
                                    x = Flt(ad, "x", 0f),
                                    y = Flt(ad, "y", 0f),
                                    rotation = Flt(ad, "rotation", 0f),
                                    scaleX = Flt(ad, "scaleX", 1f),
                                    scaleY = Flt(ad, "scaleY", 1f),
                                };
                                if (att.isMesh)
                                {
                                    att.uvs = ToFloatArray((List<object>)ad["uvs"]);
                                    att.vertices = ToFloatArray((List<object>)ad["vertices"]);
                                    att.triangles = ToIntArray((List<object>)ad["triangles"]);
                                    att.isWeighted = att.vertices.Length > att.uvs.Length;
                                }
                                phDict[kvPh.Key] = att;
                            }
                            skinDict[kvSlot.Key] = phDict;
                        }
                    }
                    _skins[sname] = skinDict;
                }
            }

            if (root.TryGetValue("animations", out var animsObj) && animsObj is Dictionary<string, object> animsMap)
            {
                foreach (var kv in animsMap)
                {
                    var ad = (Dictionary<string, object>)kv.Value;
                    var clip = new AnimClip { duration = 0.01f };

                    if (ad.TryGetValue("bones", out var bObj) && bObj is Dictionary<string, object> bMap)
                    {
                        foreach (var bkv in bMap)
                        {
                            if (!_boneMap.TryGetValue(bkv.Key, out var bd)) continue;
                            var tm = (Dictionary<string, object>)bkv.Value;
                            var bt = new BoneTimeline();
                            if (tm.TryGetValue("rotate", out var ro)) bt.rotate = ParseScalarKeys((List<object>)ro, "angle", 0f, ref clip.duration);
                            if (tm.TryGetValue("translate", out var tr)) bt.translate = ParseVec2Keys((List<object>)tr, "x", "y", 0f, 0f, ref clip.duration);
                            if (tm.TryGetValue("scale", out var sc)) bt.scale = ParseVec2Keys((List<object>)sc, "x", "y", 1f, 1f, ref clip.duration);
                            clip.bones[bd.index] = bt;
                        }
                    }
                    if (ad.TryGetValue("slots", out var sObj) && sObj is Dictionary<string, object> sMap)
                    {
                        foreach (var skv in sMap)
                        {
                            if (!_slotMap.TryGetValue(skv.Key, out var sd)) continue;
                            int sIdx = _slots.IndexOf(sd);
                            var tm = (Dictionary<string, object>)skv.Value;
                            var st = new SlotTimeline();
                            if (tm.TryGetValue("attachment", out var at)) st.attachment = ParseStringKeys((List<object>)at, "name", ref clip.duration);
                            if (tm.TryGetValue("color", out var co)) st.color = ParseColorKeys((List<object>)co, ref clip.duration);
                            clip.slots[sIdx] = st;
                        }
                    }
                    if (ad.TryGetValue("ik", out var ikObj2) && ikObj2 is Dictionary<string, object> ikMap2)
                    {
                        foreach (var ikv in ikMap2)
                        {
                            if (!_ikMap.TryGetValue(ikv.Key, out var ikd)) continue;
                            int idx = _iks.IndexOf(ikd);
                            clip.ik[idx] = ParseScalarKeys((List<object>)ikv.Value, "mix", 1f, ref clip.duration);
                        }
                    }
                    if (ad.TryGetValue("events", out var evObj) && evObj is List<object> evList)
                    {
                        clip.events = ParseStringKeys(evList, "name", ref clip.duration);
                    }
                    _anims[kv.Key] = clip;
                }
            }
        }

        private static void ReadCurve(Dictionary<string, object> d, ref Keyframe kf)
        {
            if (!d.TryGetValue("curve", out var cv) || cv == null) return;
            if (cv is string s && s == "stepped") { kf.stepped = true; return; }
            if (cv is double || cv is long)
            {
                kf.hasCurve = true;
                kf.cx1 = Convert.ToSingle(cv);
                kf.cy1 = Flt(d, "c2", 0f);
                kf.cx2 = Flt(d, "c3", 1f);
                kf.cy2 = Flt(d, "c4", 1f);
            }
        }

        private static Keyframe[] ParseScalarKeys(List<object> list, string prop, float defVal, ref float dur)
        {
            var arr = new Keyframe[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var d = (Dictionary<string, object>)list[i];
                var kf = new Keyframe { time = Flt(d, "time", 0f), v0 = Flt(d, prop, defVal) };
                ReadCurve(d, ref kf);
                if (kf.time > dur) dur = kf.time;
                arr[i] = kf;
            }
            return arr;
        }

        private static Keyframe[] ParseVec2Keys(List<object> list, string px, string py, float dx, float dy, ref float dur)
        {
            var arr = new Keyframe[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var d = (Dictionary<string, object>)list[i];
                var kf = new Keyframe { time = Flt(d, "time", 0f), v0 = Flt(d, px, dx), v1 = Flt(d, py, dy) };
                ReadCurve(d, ref kf);
                if (kf.time > dur) dur = kf.time;
                arr[i] = kf;
            }
            return arr;
        }

        private static Keyframe[] ParseStringKeys(List<object> list, string prop, ref float dur)
        {
            var arr = new Keyframe[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var d = (Dictionary<string, object>)list[i];
                var kf = new Keyframe { time = Flt(d, "time", 0f), str = Str(d, prop, null) };
                if (kf.time > dur) dur = kf.time;
                arr[i] = kf;
            }
            return arr;
        }

        private static Keyframe[] ParseColorKeys(List<object> list, ref float dur)
        {
            var arr = new Keyframe[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var d = (Dictionary<string, object>)list[i];
                var kf = new Keyframe { time = Flt(d, "time", 0f), col = ParseHex(Str(d, "color", "ffffffff")) };
                ReadCurve(d, ref kf);
                if (kf.time > dur) dur = kf.time;
                arr[i] = kf;
            }
            return arr;
        }

        private static float EvalCurve(in Keyframe k, float frac)
        {
            if (k.stepped) return 0f;
            if (!k.hasCurve) return frac;
            float u = frac;
            for (int i = 0; i < 6; i++)
            {
                float mu = 1f - u;
                float bx = 3f * mu * mu * u * k.cx1 + 3f * mu * u * u * k.cx2 + u * u * u;
                float dbx = 3f * mu * mu * k.cx1 + 6f * mu * u * (k.cx2 - k.cx1) + 3f * u * u * (1f - k.cx2);
                if (Mathf.Abs(dbx) < 1e-5f) break;
                u = Mathf.Clamp01(u - (bx - frac) / dbx);
            }
            float m = 1f - u;
            return 3f * m * m * u * k.cy1 + 3f * m * u * u * k.cy2 + u * u * u;
        }

        private static float SampleScalar(Keyframe[] tl, float t, bool isAngle)
        {
            if (tl.Length == 0) return 0f;
            if (t <= tl[0].time) return tl[0].v0;
            int last = tl.Length - 1;
            if (t >= tl[last].time) return tl[last].v0;
            for (int i = 0; i < last; i++)
            {
                if (t >= tl[i].time && t <= tl[i + 1].time)
                {
                    float span = tl[i + 1].time - tl[i].time;
                    float f = span > 1e-5f ? EvalCurve(tl[i], (t - tl[i].time) / span) : 0f;
                    return isAngle ? LerpAngleDeg(tl[i].v0, tl[i + 1].v0, f) : Mathf.Lerp(tl[i].v0, tl[i + 1].v0, f);
                }
            }
            return tl[last].v0;
        }

        private static void SampleVec2(Keyframe[] tl, float t, float dx, float dy, out float ox, out float oy)
        {
            if (tl.Length == 0) { ox = dx; oy = dy; return; }
            if (t <= tl[0].time) { ox = tl[0].v0; oy = tl[0].v1; return; }
            int last = tl.Length - 1;
            if (t >= tl[last].time) { ox = tl[last].v0; oy = tl[last].v1; return; }
            for (int i = 0; i < last; i++)
            {
                if (t >= tl[i].time && t <= tl[i + 1].time)
                {
                    float span = tl[i + 1].time - tl[i].time;
                    float f = span > 1e-5f ? EvalCurve(tl[i], (t - tl[i].time) / span) : 0f;
                    ox = Mathf.Lerp(tl[i].v0, tl[i + 1].v0, f);
                    oy = Mathf.Lerp(tl[i].v1, tl[i + 1].v1, f);
                    return;
                }
            }
            ox = tl[last].v0; oy = tl[last].v1;
        }

        private static Color SampleColor(Keyframe[] tl, float t, Color def)
        {
            if (tl.Length == 0) return def;
            if (t <= tl[0].time) return tl[0].col;
            int last = tl.Length - 1;
            if (t >= tl[last].time) return tl[last].col;
            for (int i = 0; i < last; i++)
            {
                if (t >= tl[i].time && t <= tl[i + 1].time)
                {
                    float span = tl[i + 1].time - tl[i].time;
                    float f = span > 1e-5f ? EvalCurve(tl[i], (t - tl[i].time) / span) : 0f;
                    return Color.Lerp(tl[i].col, tl[i + 1].col, f);
                }
            }
            return tl[last].col;
        }

        private static float WrapDeg(float a) => ((a + 180f) % 360f + 360f) % 360f - 180f;
        private static float LerpAngleDeg(float a, float b, float t) => a + WrapDeg(b - a) * t;
        private static string Str(Dictionary<string, object> d, string k, string def) => (d.TryGetValue(k, out var v) && v != null) ? v.ToString() : def;
        private static float Flt(Dictionary<string, object> d, string k, float def) => (d.TryGetValue(k, out var v) && v != null) ? Convert.ToSingle(v, CultureInfo.InvariantCulture) : def;

        private static Color ParseHex(string hex)
        {
            if (string.IsNullOrEmpty(hex) || hex.Length < 6) return Color.white;
            float r = Convert.ToInt32(hex.Substring(0, 2), 16) / 255f;
            float g = Convert.ToInt32(hex.Substring(2, 2), 16) / 255f;
            float b = Convert.ToInt32(hex.Substring(4, 2), 16) / 255f;
            float a = hex.Length >= 8 ? Convert.ToInt32(hex.Substring(6, 2), 16) / 255f : 1f;
            return new Color(r, g, b, a);
        }

        private static float[] ToFloatArray(List<object> l)
        {
            var a = new float[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = Convert.ToSingle(l[i], CultureInfo.InvariantCulture);
            return a;
        }

        private static int[] ToIntArray(List<object> l)
        {
            var a = new int[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = Convert.ToInt32(l[i]);
            return a;
        }
    }
}
