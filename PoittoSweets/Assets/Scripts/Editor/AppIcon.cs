using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// アプリのアイコンと起動画面を設定に入れる。絵は ArtSource/scripts の generate_icon.py と generate_logo.py が作る。絵を差し替えたら 1 回実行する。
///   Unity -batchmode -projectPath PoittoSweets -executeMethod AppIcon.Apply -quit
/// </summary>
public static class AppIcon
{
    private const string Dir = "Assets/UI/Icon/";

    [MenuItem("PoittoSweets/アプリのアイコンを設定")]
    public static void Apply()
    {
        AssetDatabase.Refresh();
        Texture2D icon = Load("Icon"), front = Load("Icon_Front"), back = Load("Icon_Back");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); // iPhone は全部の大きさをここから作る

        PlatformIcon[] adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
        foreach (PlatformIcon i in adaptive) i.SetTextures(new[] { back, front });
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptive);
        ApplyLaunchScreen();
        AssetDatabase.SaveAssets();
        Debug.Log($"[AppIcon] 設定した。Android の大きさ={string.Join(",", adaptive.Select(i => i.width))}");
    }

    // 起動画面: うすいピンクの地にロゴ。タイトル（TitleView）が同じ絵から始まるので、つなぎ目が見えない
    private static void ApplyLaunchScreen()
    {
        PlayerSettings.SplashScreen.show = false; // Unity の黒い画面をはさまない
        var logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/Logo.png");
        PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
        PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
        PlayerSettings.iOS.SetLaunchScreenImage(logo, iOSLaunchScreenImageType.iPhonePortraitImage);
        PlayerSettings.iOS.SetLaunchScreenImage(logo, iOSLaunchScreenImageType.iPhoneLandscapeImage);
        PlayerSettings.iOS.SetLaunchScreenImage(logo, iOSLaunchScreenImageType.iPadImage);
        var so = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
        foreach (string device in new[] { "iOSLaunchScreen", "iOSLaunchScreeniPad" })
        {
            so.FindProperty(device + "BackgroundColor").colorValue = TitleView.LaunchColor;
            so.FindProperty(device + "FillPct").floatValue = TitleView.LaunchLogoWidth * 100f;
        }
        so.FindProperty("androidSplashScreen").objectReferenceValue = Load("Launch");
        so.FindProperty("AndroidSplashScreenScale").intValue = 2; // 画面いっぱいに広げ、はみ出した分は切る
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Texture2D Load(string name)
    {
        string path = Dir + name + ".png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Default;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 4096;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
