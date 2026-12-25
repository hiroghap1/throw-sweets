using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// アプリのアイコンを設定に入れる。絵は ArtSource/scripts/generate_icon.py が作る。絵を差し替えたら 1 回実行する。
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
        AssetDatabase.SaveAssets();
        Debug.Log($"[AppIcon] 設定した。Android の大きさ={string.Join(",", adaptive.Select(i => i.width))}");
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
        ti.maxTextureSize = 1024;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
