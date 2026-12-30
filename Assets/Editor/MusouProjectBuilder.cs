using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Yukine.Game;

namespace Yukine.EditorTools
{
    public static class MusouProjectBuilder
    {
        private const string ScenePath = "Assets/Scenes/YukineMusouQuest.unity";
        private const string Renderer2DPath = "Assets/Settings/URP2D_RendererData.asset";
        private const string UrpAssetPath = "Assets/Settings/URP2D_PipelineAsset.asset";
        private const string VolumeProfilePath = "Assets/Settings/URP2D_GlobalVolumeProfile.asset";

        [MenuItem("YukineMusou/Build Full URP 2D Project & Windows Exe")]
        public static void BuildAll()
        {
            Debug.Log("=== [MusouBuilder] Starting Full Unity 2022.3 URP 2D Build ===");
            EnsureDirs();
            ConfigureTextures();
            SetupURP2D();
            SetupMaterials();
            BuildScene();
            ConfigurePlayerSettings();
            BuildWindowsExe();
            Debug.Log("=== [MusouBuilder] ALL STEPS SUCCEEDED! ===");
        }

        private static void EnsureDirs()
        {
            foreach (var d in new[] { "Assets/Settings", "Assets/Scenes", "Assets/Resources/Materials", "Build" })
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
        }

        private static void ConfigureTextures()
        {
            string[] artGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" });
            int count = 0;
            foreach (var guid in artGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                bool changed = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (Mathf.Abs(ti.spritePixelsPerUnit - 100f) > 0.01f) { ti.spritePixelsPerUnit = 100f; changed = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
                if (!ti.alphaIsTransparency && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) { ti.alphaIsTransparency = true; changed = true; }
                if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; changed = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (ti.filterMode != FilterMode.Bilinear) { ti.filterMode = FilterMode.Bilinear; changed = true; }

                if (path.EndsWith("stone_shrine_deck.png", StringComparison.OrdinalIgnoreCase) && ti.wrapMode != TextureWrapMode.Repeat)
                { ti.wrapMode = TextureWrapMode.Repeat; changed = true; }

                Vector4 border = Vector4.zero;
                if (path.EndsWith("ui_panel_9slice.png", StringComparison.OrdinalIgnoreCase)) border = new Vector4(76, 72, 76, 72);
                else if (path.EndsWith("ui_panel_warm_lacquer.png", StringComparison.OrdinalIgnoreCase)) border = new Vector4(116, 116, 116, 116);
                else if (path.EndsWith("ui_vn_dialogue_frame.png", StringComparison.OrdinalIgnoreCase)) border = new Vector4(120, 62, 120, 62);
                else if (path.EndsWith("ui_btn_normal.png", StringComparison.OrdinalIgnoreCase)) border = new Vector4(96, 36, 96, 36);
                else if (path.EndsWith("ui_btn_active.png", StringComparison.OrdinalIgnoreCase)) border = new Vector4(96, 36, 96, 36);
                else if (path.EndsWith("ui_toast_ribbon.png", StringComparison.OrdinalIgnoreCase)) border = new Vector4(210, 24, 210, 24);
                else if (path.EndsWith("ui_card_plaque.png", StringComparison.OrdinalIgnoreCase)) border = new Vector4(68, 68, 68, 68);
                else if (path.EndsWith("ui_title_btn_hero.png", StringComparison.OrdinalIgnoreCase)) border = new Vector4(240, 62, 240, 62);
                else if (path.EndsWith("ui_save_slot_card.png", StringComparison.OrdinalIgnoreCase)) border = new Vector4(158, 92, 158, 92);
                if (border != Vector4.zero && ti.spriteBorder != border) { ti.spriteBorder = border; changed = true; }

                if (changed) { ti.SaveAndReimport(); count++; }
            }

            string[] spineGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Spine" });
            int sc = 0;
            foreach (var guid in spineGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (sti == null) continue;
                bool changed = false;
                if (sti.textureType != TextureImporterType.Default) { sti.textureType = TextureImporterType.Default; changed = true; }
                if (sti.mipmapEnabled) { sti.mipmapEnabled = false; changed = true; }
                if (!sti.alphaIsTransparency) { sti.alphaIsTransparency = true; changed = true; }
                if (sti.npotScale != TextureImporterNPOTScale.None) { sti.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (sti.maxTextureSize < 4096) { sti.maxTextureSize = 4096; changed = true; }
                if (sti.textureCompression != TextureImporterCompression.Uncompressed) { sti.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (sti.filterMode != FilterMode.Bilinear) { sti.filterMode = FilterMode.Bilinear; changed = true; }
                if (changed) sti.SaveAndReimport();
                sc++;
            }
            Debug.Log($"[MusouBuilder] Configured {count} Art sprites + {sc} Spine 3.8.75 atlases.");
        }

        private static void SetupURP2D()
        {
            var r2d = AssetDatabase.LoadAssetAtPath<Renderer2DData>(Renderer2DPath);
            if (r2d == null) { r2d = ScriptableObject.CreateInstance<Renderer2DData>(); AssetDatabase.CreateAsset(r2d, Renderer2DPath); }
            ResourceReloader.ReloadAllNullIn(r2d, "Packages/com.unity.render-pipelines.universal");
            var pp = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (pp != null)
            {
                var so = new SerializedObject(r2d);
                var prop = so.FindProperty("m_PostProcessData");
                if (prop != null) { prop.objectReferenceValue = pp; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
            EditorUtility.SetDirty(r2d);

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null) { urp = UniversalRenderPipelineAsset.Create(r2d); AssetDatabase.CreateAsset(urp, UrpAssetPath); }
            urp.supportsHDR = true; urp.msaaSampleCount = 4; urp.renderScale = 1.0f;
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;
            int orig = QualitySettings.GetQualityLevel();
            for (int q = 0; q < QualitySettings.names.Length; q++) { QualitySettings.SetQualityLevel(q, false); QualitySettings.renderPipeline = urp; }
            QualitySettings.SetQualityLevel(orig, false);
            AssetDatabase.SaveAssets();
        }

        private static void SetupMaterials()
        {
            MakeMat("Assets/Resources/Materials/URP2D_Lit.mat", "Universal Render Pipeline/2D/Sprite-Lit-Default", Color.white);
            MakeMat("Assets/Resources/Materials/URP2D_Unlit.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default", Color.white);
            MakeMat("Assets/Resources/Materials/URP2D_AdditiveHDR.mat", "Yukine/URP2D_AdditiveHDR", new Color(1.9f, 1.9f, 1.9f, 1f));

            var gs = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
            if (gs != null)
            {
                var so = new SerializedObject(gs);
                var arr = so.FindProperty("m_AlwaysIncludedShaders");
                if (arr != null && arr.isArray)
                {
                    foreach (var sn in new[] { "Universal Render Pipeline/2D/Sprite-Lit-Default", "Universal Render Pipeline/2D/Sprite-Unlit-Default", "Yukine/URP2D_AdditiveHDR", "UI/Default", "Sprites/Default" })
                    {
                        var sh = Shader.Find(sn); if (sh == null) continue;
                        bool exists = false;
                        for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { exists = true; break; }
                        if (!exists) { int idx = arr.arraySize; arr.InsertArrayElementAtIndex(idx); arr.GetArrayElementAtIndex(idx).objectReferenceValue = sh; }
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static void MakeMat(string path, string shaderName, Color col)
        {
            var sh = Shader.Find(shaderName); if (sh == null) return;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); } else mat.shader = sh;
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            EditorUtility.SetDirty(mat);
        }

        private static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(6f, 2.75f, -10f);
            var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 6.2f;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.10f, 1f); cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            var uac = camGo.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true; uac.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var lgo = new GameObject("Global Light 2D");
            var gl = lgo.AddComponent<Light2D>(); gl.lightType = Light2D.LightType.Global; gl.color = new Color(0.86f, 0.80f, 0.96f); gl.intensity = 0.78f;

            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (prof == null) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, VolumeProfilePath); }
            if (!prof.TryGet(out Bloom bloom)) bloom = prof.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.25f; bloom.intensity.overrideState = true; bloom.intensity.value = 0.85f;
            if (!prof.TryGet(out ChromaticAberration ch)) ch = prof.Add<ChromaticAberration>(true);
            ch.intensity.overrideState = true; ch.intensity.value = 0f;
            if (!prof.TryGet(out Vignette vig)) vig = prof.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.20f;
            EditorUtility.SetDirty(prof);

            var vgo = new GameObject("Global Volume");
            var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;

            var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
            var gm = new GameObject("MusouGameManager"); gm.AddComponent<MusouGameManager>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "HoshimiStudio";
            PlayerSettings.productName = "YukineMusouQuest";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.SaveAssets();
        }

        private static void BuildWindowsExe()
        {
            string exePath = "Build/YukineMusouQuest.exe";
            var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
            });
            if (rep.summary.result == BuildResult.Succeeded)
                Debug.Log($"[MusouBuilder] Build SUCCEEDED: {exePath} ({rep.summary.totalSize / (1024f * 1024f):F1} MB)");
            else
            {
                Debug.LogError($"[MusouBuilder] Build FAILED: {rep.summary.result}");
                EditorApplication.Exit(1);
            }
        }
    }
}
