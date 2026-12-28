#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR && !POITTO_AUTOPLAY
#define REAL_REVIEW
#endif
using System;
using System.Linq;
using UnityEngine;

/// <summary>
/// ストアの「このアプリを評価」を、ゲームの中に出してもらうお願い。星 3 つでクリアして、お祝いが終わったところでだけ頼む。
/// 守ること（Google の決まり。https://developer.android.com/guide/playcore/in-app-review）:
///   ・ボタンから呼ばない（回数の上限に達していると何も出ず、こわれたボタンに見える）
///   ・先に「気に入りましたか？」などと聞かない
///   ・何度も頼まない。出なかったときや失敗したときも、遊んでいる人には知らせない
/// 本当に出たか、評価してもらえたかは、アプリからは分からない。
/// </summary>
public static class ReviewAsk
{
    /// <summary>頼む条件: クリアしたステージの数、遊びに来た日の数、前に頼んでからの日数、頼むのは全部で何回までか</summary>
    public const int Cleared = 10, Visits = 2, Gap = 60, Most = 3;

    private const string CountKey = "review_count", DayKey = "review_day";

    /// <summary>頼んだ回数（自動テスト用）</summary>
    public static int Asked;
    /// <summary>自動テストで、これを調べるときだけ true にする</summary>
    public static bool Testing;

    /// <summary>星 3 つでクリアしたら、頼んでよいか</summary>
    public static bool Due =>
        (Testing || !Application.isBatchMode)
        && Progress.Load(CountKey) < Most
        && (Progress.Load(CountKey) == 0 || DailyMenu.Today - Progress.Load(DayKey) >= Gap)
        && StampCard.Count >= Visits
        && Enumerable.Range(1, Stages.All.Length).Count(i => Progress.Stars(i) > 0) >= Cleared;

    /// <summary>お祝いのあいだに、ストアの準備をしておく</summary>
    public static void Prepare()
    {
        try
        {
            Ready();
        }
        catch (Exception e) // ストアの側で何が起きても、ゲームは止めない
        {
            Debug.LogWarning($"[Review] 準備できない: {e.Message}");
        }
    }

    /// <summary>頼む。準備が間に合っていなければ、何もしないで次の機会にまわす</summary>
    public static void Ask()
    {
        try
        {
            if (!Open()) return;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Review] 頼めない: {e.Message}");
            return;
        }
        Asked++;
        Progress.Save(CountKey, Progress.Load(CountKey) + 1);
        Progress.Save(DayKey, DailyMenu.Today);
    }

#if REAL_REVIEW && UNITY_ANDROID
    private const double KeepMinutes = 10; // 準備したものには期限がある（長さは決まっていない）ので、古いものは使わない

    // 知らせは別のスレッドから届くので、ここでは入れておくだけにする
    private static AndroidJavaObject manager;
    private static volatile AndroidJavaObject info;
    private static DateTime readyAt;

    private class Done : AndroidJavaProxy
    {
        private readonly Action<AndroidJavaObject> then;
        public Done(Action<AndroidJavaObject> then) : base("com.google.android.gms.tasks.OnCompleteListener") => this.then = then;

        // Java から、この名前で呼ばれる
        public void onComplete(AndroidJavaObject task)
        {
            try
            {
                if (task.Call<bool>("isSuccessful")) then(task);
                else
                {
                    using var error = task.Call<AndroidJavaObject>("getException");
                    Debug.Log($"[Review] ストアの返事: {error?.Call<string>("toString")}");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Review] 返事を読めない: {e.Message}");
            }
        }
    }

    private static AndroidJavaObject Activity()
    {
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        return player.GetStatic<AndroidJavaObject>("currentActivity");
    }

    private static void Ready()
    {
        info = null;
        if (manager == null)
        {
            using var activity = Activity();
#if POITTO_REVIEWTRIAL
            manager = new AndroidJavaObject("com.google.android.play.core.review.testing.FakeReviewManager", activity); // いつも成功する代役。画面には何も出ない
#else
            using var factory = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory");
            manager = factory.CallStatic<AndroidJavaObject>("create", activity);
#endif
        }
        using var request = manager.Call<AndroidJavaObject>("requestReviewFlow");
        using var _ = request.Call<AndroidJavaObject>("addOnCompleteListener", new Done(task =>
        {
            readyAt = DateTime.UtcNow;
            info = task.Call<AndroidJavaObject>("getResult");
            Debug.Log("[Review] 準備完了");
        }));
    }

    private static bool Open()
    {
        AndroidJavaObject ready = info;
        info = null; // 1 度しか使えない
        if (ready == null || (DateTime.UtcNow - readyAt).TotalMinutes > KeepMinutes) return false;
        using var activity = Activity();
        using var flow = manager.Call<AndroidJavaObject>("launchReviewFlow", activity, ready);
        using var _ = flow.Call<AndroidJavaObject>("addOnCompleteListener", new Done(_ => Debug.Log("[Review] 終わり")));
        ready.Dispose();
        return true;
    }
#elif REAL_REVIEW
    private static void Ready() { }

    private static bool Open() => UnityEngine.iOS.Device.RequestStoreReview();
#else
    /// <summary>自動テスト用。false なら「準備が間に合わなかった」</summary>
    public static bool Fake = true;
    private static bool ready;

    private static void Ready() => ready = Fake;

    private static bool Open()
    {
        bool was = ready;
        ready = false;
        return was;
    }
#endif
}
