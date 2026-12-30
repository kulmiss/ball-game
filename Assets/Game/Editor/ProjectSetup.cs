using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace BallGame.EditorTools
{
    /// <summary>Creates the settings files that Unity has to write itself. Safe to run again. Menu: Ball Game > Set up project.</summary>
    public static class ProjectSetup
    {
        public const string Scene = "Assets/Game/Main.unity"; const string Cfg = "Assets/Game/Settings";

        [MenuItem("Ball Game/Set up project")]
        public static void Run()
        {
            Directory.CreateDirectory(Cfg); AssetDatabase.Refresh(); Graphics(); Panel(); Textures(); Sounds(); Player(); MainScene(); AssetDatabase.SaveAssets(); Debug.Log("[Setup] Done");
        }

        static void Graphics()
        {
            string rp = Cfg + "/Renderer.asset", pp = Cfg + "/Pipeline.asset"; var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp);
            if (r == null) { r = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(r, rp); }
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pp); if (a == null) { a = UniversalRenderPipelineAsset.Create(r); AssetDatabase.CreateAsset(a, pp); }
            a.supportsHDR = true; a.shadowDistance = 45; a.shadowCascadeCount = 1; a.msaaSampleCount = 2; a.supportsCameraDepthTexture = false; a.supportsCameraOpaqueTexture = false; Set(a, "m_SoftShadowsSupported", true); Set(a, "m_AdditionalLightsRenderingMode", 0); EditorUtility.SetDirty(a);
            // The glow needs Unity's own effect shaders. Weaker phones never use them.
            if (r.postProcessData == null) { r.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); if (r.postProcessData == null) throw new System.Exception("Unity's effect shaders were not found"); EditorUtility.SetDirty(r); }
            GraphicsSettings.defaultRenderPipeline = a; int now = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = a; } QualitySettings.SetQualityLevel(now, false);
        }
        static void Set(Object o, string field, object v)
        {
            var s = new SerializedObject(o); var p = s.FindProperty(field); if (p == null) { Debug.LogWarning("[Setup] No field " + field); return; }
            if (v is bool b) p.boolValue = b; else p.intValue = (int)v; s.ApplyModifiedPropertiesWithoutUndo();
        }
        static void Panel()
        {
            const string path = "Assets/Game/Resources/Ui/Panel.asset"; var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(path); if (p == null) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, path); }
            p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Game/Resources/Ui/Theme.tss"); if (p.themeStyleSheet == null) throw new System.Exception("Theme.tss did not load"); EditorUtility.SetDirty(p);
        }
        static void Textures()
        {
            // Once it has layers, the search below no longer finds this one.
            if (AssetImporter.GetAtPath("Assets/Game/Resources/Art/surfaces.png") is TextureImporter tall) Surfaces(tall);
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Game/Resources/Art", "Assets/Game/Art" }))
            {
                if (!(AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) is TextureImporter t)) continue; if (t.assetPath.EndsWith("/surfaces.png")) { Surfaces(t); continue; } bool app = t.assetPath.StartsWith("Assets/Game/Art/");
                if (t.npotScale == TextureImporterNPOTScale.None && t.alphaIsTransparency && t.wrapMode == TextureWrapMode.Clamp && t.mipmapEnabled != app) continue;
                t.alphaIsTransparency = true; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.mipmapEnabled = !app; t.textureCompression = app ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; t.SaveAndReimport();
            }
        }
        /// <summary>One tall picture with eight patterns becomes a texture with eight layers.</summary>
        static void Surfaces(TextureImporter t)
        {
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); if (s.textureShape == TextureImporterShape.Texture2DArray && s.flipbookRows == 8 && !s.sRGBTexture && t.maxTextureSize == 8192) return;
            s.textureType = TextureImporterType.Default; s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = 1; s.flipbookRows = 8; s.sRGBTexture = false; s.alphaSource = TextureImporterAlphaSource.FromInput; s.alphaIsTransparency = false; s.npotScale = TextureImporterNPOTScale.None; s.mipmapEnabled = true; s.wrapMode = TextureWrapMode.Repeat; s.filterMode = FilterMode.Bilinear; s.aniso = 4; t.SetTextureSettings(s);
            t.maxTextureSize = 8192; t.textureCompression = TextureImporterCompression.CompressedHQ; t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 8192, format = TextureImporterFormat.ASTC_6x6 }); t.SaveAndReimport();
        }
        static void Sounds()
        {
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Game/Resources/Audio" }))
            {
                if (!(AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) is AudioImporter a)) continue; bool tune = a.assetPath.EndsWith(".ogg"); var want = tune ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                var d = a.defaultSampleSettings; if (d.loadType == want && d.preloadAudioData != tune) continue; d.loadType = want; d.preloadAudioData = !tune; d.compressionFormat = tune ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; if (tune) d.quality = 0.6f; a.defaultSampleSettings = d; a.SaveAndReimport();
            }
        }
        static void Player()
        {
            var and = NamedBuildTarget.Android; PlayerSettings.companyName = "MyAPK"; PlayerSettings.productName = GameInfo.Title; PlayerSettings.SetApplicationIdentifier(and, GameInfo.PackageId); if (PlayerSettings.bundleVersion == "1.0" || PlayerSettings.bundleVersion == "0.1" || PlayerSettings.bundleVersion == "0.1.0") PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.SetScriptingBackend(and, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(and, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.optimizedFramePacing = true;   // shows the pictures at even times
            // The phone shows our own picture from the first moment until the game runs. Unity's logo would only make the start longer.
            PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.backgroundColor = new Color32(243, 112, 58, 255);
            { var o = Unsupported(); if (o != null) { var s = new SerializedObject(o); var pic = s.FindProperty("androidSplashScreen"); var fit = s.FindProperty("AndroidSplashScreenScale"); if (pic == null || fit == null) Debug.LogWarning("[Setup] No splash screen setting"); else { pic.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/splash.png"); fit.intValue = 2; s.ApplyModifiedPropertiesWithoutUndo(); } } }
            // 1 = the Input System package only. Unity has no public setting for this.
            var all = Unsupported(); if (all != null) { var s = new SerializedObject(all); var p = s.FindProperty("activeInputHandler"); if (p != null && p.intValue != 1) { p.intValue = 1; s.ApplyModifiedPropertiesWithoutUndo(); Debug.Log("[Setup] Input changed. Restart Unity once."); } }
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/icon_fg.png"); var bg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/icon_bg.png"); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/icon.png") }, IconKind.Any);
            foreach (var k in PlayerSettings.GetSupportedIconKinds(and)) { if (!k.ToString().Contains("Adaptive")) continue; var icons = PlayerSettings.GetPlatformIcons(and, k); foreach (var i in icons) { if (i.minLayerCount > 2) i.SetTextures(bg, fg, fg); else i.SetTextures(bg, fg); } PlayerSettings.SetPlatformIcons(and, k, icons); }
        }
        static Object Unsupported() { var a = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset"); return a.Length > 0 ? a[0] : null; }
        static void MainScene()
        {
            if (!File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(s, Scene); }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        }
    }
}
