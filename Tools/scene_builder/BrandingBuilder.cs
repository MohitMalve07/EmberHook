using System; using System.IO; using System.Linq; using EmberHook; using UnityEditor; using UnityEditor.Build; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement; using UnityEngine.UI; using UnityEngine.Video;

/// <summary>Icon, splash settings and the intro scene. Run it with the Unity CLI: script run --file ... --entry BrandingBuilder.All.</summary>
public static class BrandingBuilder
{
    const string Icons = "Assets/Branding/Icon/", IntroScene = "Assets/Scenes/Intro.unity", GameScene = "Assets/Scenes/Game.unity";
    const string Movie = "Assets/Branding/Intro/48Bit_Studios_Intro_Portrait_1080x1920.mp4";

    public static string All() => Settings() + " " + Scene();

    public static string Settings()
    {
        AssetDatabase.Refresh();
        foreach (string file in Directory.GetFiles(Icons, "*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            importer.textureType = TextureImporterType.Default; importer.npotScale = TextureImporterNPOTScale.None; importer.mipmapEnabled = false; importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.alphaIsTransparency = true; importer.SaveAndReimport();
        }
        Texture2D Load(string layer, int size) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Icons}icon_{layer}_{size}.png") ?? throw new Exception(layer + size);
        PlatformIconKind kind = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android).Single(); // only adaptive ones from Android 8 on
        PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
        foreach (PlatformIcon icon in icons) icon.SetTextures(Load("background", icon.width), Load("foreground", icon.width));
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Load("store", 512) }, IconKind.Any);

        PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = Color.black; // the intro fades in from black
        AssetDatabase.SaveAssets();
        return icons.Length + " icons";
    }

    public static string Scene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var eye = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.black; eye.cullingMask = 0; eye.orthographic = true;
        var canvas = new GameObject("Canvas", typeof(Canvas)).GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var picture = new GameObject("Picture", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)); picture.transform.SetParent(canvas.transform, false);
        var fit = picture.GetComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 1080f / 1920f; /* in this order: without a mode it takes the ratio of the rectangle */ picture.GetComponent<RawImage>().raycastTarget = false;
        var intro = new GameObject("Studio Intro", typeof(VideoPlayer), typeof(StudioIntro)); var video = intro.GetComponent<VideoPlayer>();
        video.source = VideoSource.VideoClip; video.clip = AssetDatabase.LoadAssetAtPath<VideoClip>(Movie) ?? throw new Exception("no video"); video.playOnAwake = false; video.isLooping = false; video.waitForFirstFrame = true; video.skipOnDrop = true;
        video.renderMode = VideoRenderMode.APIOnly; video.audioOutputMode = VideoAudioOutputMode.Direct;
        var wires = new SerializedObject(intro.GetComponent<StudioIntro>()); wires.FindProperty("video").objectReferenceValue = video; wires.FindProperty("picture").objectReferenceValue = picture.GetComponent<RawImage>(); wires.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, IntroScene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(IntroScene, true), new EditorBuildSettingsScene(GameScene, true) };
        AssetDatabase.SaveAssets(); // writes the scene list too
        EditorSceneManager.OpenScene(GameScene);
        return "intro scene";
    }
}
