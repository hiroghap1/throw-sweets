using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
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
        int i = Array.IndexOf(args, "-iosOut");
        string path = i >= 0 ? args[i + 1] : "Builds/iOS";
        bool autoplay = Array.IndexOf(args, "-autoplay") >= 0; // 耐久テスト用（AutoPlay.cs）
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Game.unity" },
            locationPathName = path,
            target = BuildTarget.iOS,
            targetGroup = BuildTargetGroup.iOS,
            extraScriptingDefines = autoplay ? new[] { "POITTO_AUTOPLAY" } : null,
        });
        Debug.Log($"[IosBuild] {report.summary.result} エラー={report.summary.totalErrors} → {path}");
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
