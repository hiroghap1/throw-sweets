#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR && !POITTO_AUTOPLAY
#define REAL_ADS
#endif
using System;
using System.Collections;
using UnityEngine;
#if REAL_ADS
using GoogleMobileAds.Api;
#endif

/// <summary>
/// 最後まで見ると、ごほうびがもらえる広告（Google AdMob のリワード広告）。使うのは「もうちょっと！」（Encore）だけ。
/// 広告の読みこみは、Prepare を呼ぶまで（＝その日の おたすけハートを使い切るまで）始めない。
/// ふだんのビルドは、Google が公開しているテスト用の広告だけを出す（収益にならない）。本番の広告を出すのは、書き出しに -liveads を付けた公開用のバージョンだけ
/// （POITTO_LIVEADS）。自分たちで本番の広告を押したり見続けたりすると AdMob が止められるので、確認にはテスト用のバージョンを使う。
/// アプリの ID は Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset。iPhone の本番の ID は、まだ作っていない。
/// Unity エディタと自動テスト、耐久テスト用のアプリでは、本物の広告は呼ばずに Fake で代わりをする。
/// </summary>
public static class Ads
{
    public enum Outcome
    {
        Earned, // 最後まで見た
        Closed, // 途中で閉じた
        Failed, // 広告の側の都合で、出せなかった
    }

    /// <summary>広告を出しているあいだ</summary>
    public static bool Showing { get; private set; }

#if REAL_ADS
#if UNITY_ANDROID && POITTO_LIVEADS
    private const string UnitId = "ca-app-pub-9220254409806262/5311743131"; // 本番（AdMob の continue_android）
#elif UNITY_ANDROID
    private const string UnitId = "ca-app-pub-3940256099942544/5224354917"; // Google のテスト用
#elif POITTO_LIVEADS
#error iPhone の本番の広告ユニットは、まだ作っていない
#else
    private const string UnitId = "ca-app-pub-3940256099942544/1712485313"; // Google のテスト用
#endif
    private const double KeepMinutes = 55, GiveUpSeconds = 60; // 読みこんだ広告は 1 時間で使えなくなる

    // 知らせは別のスレッドから届くことがあるので、ここでは印をつけるだけにして、画面を動かすのは Show とそれを呼んだ側がする
    private static RewardedAd ad;
    private static DateTime loadedAt, askedAt;
    private static volatile bool loading, opened, closed, failed, earned;
    private static bool started;

    public static bool Loading => loading && (DateTime.UtcNow - askedAt).TotalSeconds < GiveUpSeconds;
    public static bool Ready => ad != null && (DateTime.UtcNow - loadedAt).TotalMinutes < KeepMinutes && ad.CanShowAd();

    /// <summary>次に見せる広告を読みこんでおく。もうあるときや、読みこんでいるときは何もしない</summary>
    public static void Prepare()
    {
        if (Showing || Loading || Ready) return;
        ad?.Destroy();
        ad = null;
        loading = true;
        askedAt = DateTime.UtcNow;
        try
        {
            if (!started)
            {
                started = true;
                MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.G }); // だれが見てもよい広告だけ。アプリのレーティング（全年齢）より上の広告は、Google Play の決まりで出せない
                MobileAds.SetiOSAppPauseOnBackground(true); // iPhone でも、広告のあいだはゲームと音を止める（Android は自動で止まる）
                MobileAds.Initialize(_ => Debug.Log("[Ads] 準備完了"));
            }
            RewardedAd.Load(UnitId, new AdRequest(), OnLoaded);
        }
        catch (Exception e) // 広告の側で何が起きても、ゲームは止めない
        {
            Debug.LogWarning($"[Ads] 読みこみを始められない: {e}");
            loading = false;
        }
    }

    private static void OnLoaded(RewardedAd loaded, LoadAdError error)
    {
        if (error == null && loaded != null)
        {
            loadedAt = DateTime.UtcNow;
            ad = loaded;
            Debug.Log("[Ads] 読みこみ完了");
        }
        else Debug.Log($"[Ads] 読みこめない: {error?.GetCode()} {error?.GetMessage()}");
        loading = false;
    }

    /// <summary>広告を見せて、終わるまで待つ</summary>
    public static IEnumerator Show(Action<Outcome> done)
    {
        if (!Ready)
        {
            done(Outcome.Failed);
            yield break;
        }
        RewardedAd shown = ad;
        ad = null; // 1 つの広告を見せられるのは 1 度だけ
        Showing = true;
        opened = closed = failed = earned = false;
        shown.OnAdFullScreenContentOpened += () => opened = true;
        shown.OnAdFullScreenContentClosed += () => closed = true;
        shown.OnAdFullScreenContentFailed += error =>
        {
            Debug.Log($"[Ads] 出せない: {error?.GetMessage()}");
            failed = true;
        };
        try
        {
            MobileAds.SetApplicationMuted(!SoundSettings.MusicOn && !SoundSettings.EffectsOn); // 音を全部切っている人には、広告も音なしで（準備が終わる前に呼ぶとエラーになるので、ここで）
#if POITTO_ADTRIAL
            MobileAds.SetApplicationMuted(true); // 広告の確認用アプリは無音で
#endif
            shown.Show(_ => earned = true);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Ads] 出せない: {e}");
            failed = true;
        }

        // 広告が出ているあいだ、ゲームは止まっている。知らせが来ないまま動き続けていたら、あきらめる（進めなくなるのを防ぐ）
        for (float t = 0f; !closed && !failed && t < (opened ? 120f : 15f); t += Mathf.Min(Time.unscaledDeltaTime, 0.1f)) yield return null;
        // 「見終わった」は「閉じた」より少し遅れて届くことがある
        for (float t = 0f; closed && !earned && t < 0.6f; t += Mathf.Min(Time.unscaledDeltaTime, 0.1f)) yield return null;
        Outcome outcome = earned ? Outcome.Earned : closed ? Outcome.Closed : Outcome.Failed;
        Debug.Log($"[Ads] 終わり: {outcome}");
        shown.Destroy();
#if UNITY_IOS
        AudioSession.Restore(); // 広告が音の出しかたを変えるので、もどす
#endif
        Showing = false;
        done(outcome);
    }
#else
    /// <summary>自動テスト用の代わりの広告。null なら「広告がない」</summary>
    public static Outcome? Fake;
    /// <summary>Prepare を呼ばれた回数と、読みこみ中のふり（自動テスト用）</summary>
    public static int Prepared;
    public static bool Loading;
    public static bool Ready => Fake != null && !Loading;

    public static void Prepare() => Prepared++;

    public static IEnumerator Show(Action<Outcome> done)
    {
        Showing = true;
        yield return new WaitForSecondsRealtime(0.5f);
        Showing = false;
        done(Fake ?? Outcome.Failed);
    }
#endif
}
