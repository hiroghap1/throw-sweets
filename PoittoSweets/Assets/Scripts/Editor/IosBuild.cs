using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;

/// <summary>
/// 実機確認用に Xcode プロジェクトを書き出す。
///   Unity -batchmode -projectPath PoittoSweets -buildTarget iOS -executeMethod IosBuild.Export -iosOut /path/dir -quit
/// </summary>
public static class IosBuild
{
    public static void Export()
    {
        // 別のプラットフォームのまま書き出すと、描画に必要なシェーダーが抜けて起動直後に落ちるアプリになる
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
        {
            Debug.LogError($"[IosBuild] 中止: 起動時に -buildTarget iOS を付けてください（今は {EditorUserBuildSettings.activeBuildTarget}）");
            EditorApplication.Exit(1);
            return;
        }

        string[] args = Environment.GetCommandLineArgs();
        if (About.PolicyUrl == "") Debug.LogWarning("[IosBuild] プライバシーポリシーの URL が空です（About.PolicyUrl）。公開するバージョンでは入れてください");
        int i = Array.IndexOf(args, "-iosOut");
        string path = i >= 0 ? args[i + 1] : "Builds/iOS";
        bool autoplay = Array.IndexOf(args, "-autoplay") >= 0; // 耐久テスト用（AutoPlay.cs）
        bool adtrial = Array.IndexOf(args, "-adtrial") >= 0;   // 広告の確認用（AdTrial.cs）
        bool valentine = Array.IndexOf(args, "-valentine") >= 0; // バレンタインのお試し。すぐにはじまる（Valentine.cs）。公開するバージョンには付けない
        // シミュレーター用（-iosSimulator）。設定はプロジェクトに残さない
        iOSSdkVersion sdk = PlayerSettings.iOS.sdkVersion;
        AppleMobileArchitectureSimulator chip = PlayerSettings.iOS.simulatorSdkArchitecture;
        if (Array.IndexOf(args, "-iosSimulator") >= 0)
        {
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
            PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
        }
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Game.unity" },
            locationPathName = path,
            target = BuildTarget.iOS,
            targetGroup = BuildTargetGroup.iOS,
            extraScriptingDefines = autoplay ? new[] { "POITTO_AUTOPLAY" } : adtrial ? new[] { "POITTO_ADTRIAL" } : valentine ? new[] { "POITTO_VALENTINE" } : null,
        });
        PlayerSettings.iOS.sdkVersion = sdk;
        PlayerSettings.iOS.simulatorSdkArchitecture = chip;
        Debug.Log($"[IosBuild] {report.summary.result} エラー={report.summary.totalErrors} → {path}");
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    /// <summary>アプリ名が日本語だと、Unity は中のファイル名を仮の「ProductName」にする。区別できる名前に戻す（ホーム画面の表示名は変わらない）</summary>
    [PostProcessBuild]
    private static void NameAppFile(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;
        string project = Path.Combine(path, "Unity-iPhone.xcodeproj/project.pbxproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace("PRODUCT_NAME_APP = ProductName;", "PRODUCT_NAME_APP = PoittoSweets;"));
    }
}
