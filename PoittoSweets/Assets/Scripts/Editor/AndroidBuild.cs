using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Android のアプリを書き出す。拡張子が .apk なら端末へ直接入れる確認用、.aab なら Google Play 提出用。
///   Unity -batchmode -projectPath PoittoSweets -buildTarget Android -executeMethod AndroidBuild.Export -androidOut /path/PoittoSweets.apk -quit
/// 鍵を渡さなければ、Unity の確認用の鍵で署名される（端末での確認はできるが、Google Play には出せない）。
/// Google Play 提出用は、環境変数 POITTO_KEY_DIR に鍵のフォルダ（poittosweets-upload.keystore と パスワード.txt）を渡し、
/// -versionCode で前回より大きい番号を付ける。鍵とパスワードはリポジトリに入れない（プロジェクトの設定にも残さない）。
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
        if (About.PolicyUrl == "") Debug.LogWarning("[AndroidBuild] プライバシーポリシーの URL が空です（About.PolicyUrl）。公開するバージョンでは入れてください");
        int i = Array.IndexOf(args, "-androidOut");
        string path = i >= 0 ? args[i + 1] : "Builds/PoittoSweets.apk";
        bool autoplay = Array.IndexOf(args, "-autoplay") >= 0; // 耐久テスト用（AutoPlay.cs）
        bool adtrial = Array.IndexOf(args, "-adtrial") >= 0;   // 広告の確認用（AdTrial.cs）
        bool reviewtrial = Array.IndexOf(args, "-reviewtrial") >= 0; // 評価のお願いの確認用。Google の代役を使う（ReviewAsk.cs）
        bool liveads = Array.IndexOf(args, "-liveads") >= 0;   // 本番の広告。公開用のバージョンだけに付ける（Ads.cs）
        EditorUserBuildSettings.buildAppBundle = path.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);
        int v = Array.IndexOf(args, "-versionCode");
        if (v >= 0) PlayerSettings.Android.bundleVersionCode = int.Parse(args[v + 1]);

        string keys = Environment.GetEnvironmentVariable("POITTO_KEY_DIR");
        bool release = !string.IsNullOrEmpty(keys);
        if (EditorUserBuildSettings.buildAppBundle && !release) Debug.LogWarning("[AndroidBuild] 鍵が無いので、この .aab は Google Play に出せません");
        if (release)
        {
            string password = File.ReadAllLines(Path.Combine(keys, "パスワード.txt"))[0].Trim();
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.Combine(keys, "poittosweets-upload.keystore");
            PlayerSettings.Android.keyaliasName = "upload";
            PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = password;
        }
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Game.unity" },
            locationPathName = path,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            extraScriptingDefines = new[] { autoplay ? "POITTO_AUTOPLAY" : null, adtrial ? "POITTO_ADTRIAL" : null, reviewtrial ? "POITTO_REVIEWTRIAL" : null, liveads ? "POITTO_LIVEADS" : null }.Where(d => d != null).ToArray(),
        });
        if (release)
        {
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
        }
        Debug.Log($"[AndroidBuild] {report.summary.result} エラー={report.summary.totalErrors} {report.summary.totalSize / 1048576f:0}MB 番号={PlayerSettings.Android.bundleVersionCode} 公開用の署名={release} 広告={(liveads ? "本番" : "テスト用")} → {path}");
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
