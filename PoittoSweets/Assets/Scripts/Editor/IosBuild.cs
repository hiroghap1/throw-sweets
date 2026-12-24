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
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-iosOut");
        string path = i >= 0 ? args[i + 1] : "Builds/iOS";
        BuildReport report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Game.unity" }, path, BuildTarget.iOS, BuildOptions.None);
        Debug.Log($"[IosBuild] {report.summary.result} エラー={report.summary.totalErrors} → {path}");
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
