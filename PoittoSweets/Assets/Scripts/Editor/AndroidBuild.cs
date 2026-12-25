using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Android 版を書き出す。拡張子が .apk なら端末へ直接入れる確認用、.aab なら Google Play 提出用。
///   Unity -batchmode -projectPath PoittoSweets -buildTarget Android -executeMethod AndroidBuild.Export -androidOut /path/PoittoSweets.apk -quit
/// 署名の鍵を設定していない間は、Unity の確認用の鍵で署名される（端末での確認はできるが、Google Play には出せない）。
/// </summary>
public static class AndroidBuild
{
    public static void Export()
    {
        // 別のプラットフォームのまま書き出すと、描画に必要なシェーダーが抜ける（IosBuild と同じ）
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.LogError($"[AndroidBuild] 中止: 起動時に -buildTarget Android を付けてください（今は {EditorUserBuildSettings.activeBuildTarget}）");
            EditorApplication.Exit(1);
            return;
        }

        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-androidOut");
        string path = i >= 0 ? args[i + 1] : "Builds/PoittoSweets.apk";
        bool autoplay = Array.IndexOf(args, "-autoplay") >= 0; // 耐久テスト用（AutoPlay.cs）
        EditorUserBuildSettings.buildAppBundle = path.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Game.unity" },
            locationPathName = path,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            extraScriptingDefines = autoplay ? new[] { "POITTO_AUTOPLAY" } : null,
        });
        Debug.Log($"[AndroidBuild] {report.summary.result} エラー={report.summary.totalErrors} {report.summary.totalSize / 1048576f:0}MB → {path}");
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
