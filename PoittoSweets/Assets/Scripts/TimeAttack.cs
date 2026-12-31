using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイムアタック: 3 分で何点まで行けるか。最初の 1 投で時計が動きだし、時間が来たらもう投げられない。
/// 転がっているお菓子が落ち着くまで待ってから終わるので、最後の 1 投の合体も点になる。
/// 同じ条件で競えるように、アイテムと「もうちょっと！」は使えない。ポーズ中はお菓子を隠す（時間を止めて考えられないように）。
/// メダルの点は BalanceSim の -simTimed で測って決める。
/// </summary>
[DefaultExecutionOrder(10)] // Tutorial が吹き出しを片づけたあとに、猫が話し始める
public class TimeAttack : MonoBehaviour
{
    public static TimeAttack Instance { get; private set; }

    public const int Seconds = 180, Hurry = 10;
    /// <summary>銅・銀・金のメダルに届く点</summary>
    public static readonly int[] Goals = { 2000, 5000, 8000 };
    public static readonly string[] MedalNames = { "銅メダル", "銀メダル", "金メダル" };

    public const string Title = "タイムアタック", Rule = "3分で何点\nとれるかな？", TimeUp = "タイムアップ！", Hidden = "タイムアタック中は\nお菓子を隠しています", Perfect = "金メダル、おめでとう！";
    private const string Ready = "投げたら\nスタートにゃ！", Go = "スタートにゃ！", Minutes = "あと{0}分にゃ！", Soon = "あと30秒にゃ！", Stop = "そこまでにゃ！";
    private static string Next(int points, int medal) => $"あと{points:N0}点で{MedalNames[medal]}！";
    public static string AllWords => Title + Rule + TimeUp + Hidden + Perfect + Ready + Go + Minutes + Soon + Stop + Next(0, 0) + string.Concat(MedalNames);

    public static bool On => StageFlow.Current == StageFlow.Timed;
    public static int Best => Progress.Load("best_timed");
    public static void SaveBest(int score)
    {
        if (score > Best) Progress.Save("best_timed", score);
    }

    /// <summary>もらえるメダルの数（0 = なし、1 = 銅、2 = 銀、3 = 金）</summary>
    public static int Medals(int score) => Goals.Count(g => score >= g);

    public StageFlow flow;
    public SweetSpawner spawner;
    public Tutorial talk;
    [Tooltip("残り 10 秒からの、大きな数字")]
    public TextMeshProUGUI count;
    [Tooltip("銅・銀・金")]
    public Sprite[] medalOn;
    public Sprite medalOff;
    [Tooltip("ポーズ中に出す、お菓子を隠しているお知らせ")]
    public GameObject hiddenNote;
    [Header("結果")]
    public GameObject resultRow;
    public Image[] resultMedals;
    public TextMeshProUGUI[] resultGoals;

    [Tooltip("投げてから次のお菓子が出るまで。待つ間にねらえるように、ふだん（0.9 秒）より短い")]
    public float respawnDelay = 0.35f;
    [Tooltip("前に投げてから、次に投げられるまで。これが無いと、ねらわずに連打するのがいちばん強くなる")]
    public float throwInterval = 1.5f;

    /// <summary>残りの秒数</summary>
    public float Left { get; private set; } = Seconds;
    public float Elapsed => Seconds - Left;
    /// <summary>時間が来た。もう投げられない</summary>
    public bool Closed { get; private set; }
    /// <summary>残り 10 秒を切っている（音楽が速くなる）</summary>
    public static bool Rushing => Instance != null && On && Instance.Left is <= Hurry and > 0f && !GameManager.Instance.IsGameOver;
    /// <summary>いま応援している猫</summary>
    public int Cat { get; private set; }

    private int lastSecond = Seconds, medals;
    private float closedAt;
    private bool hidden, ready;
    private Renderer[] covered;

    private void Awake() => Instance = this;

    private void Start()
    {
        count.gameObject.SetActive(false);
        hiddenNote.SetActive(On);
        resultRow.SetActive(false);
        if (!On) return;
        spawner.respawnDelay = respawnDelay;
        spawner.throwInterval = throwInterval;
        Cat = Random.Range(0, Stages.CatNames.Length);
        flow.cat.Set(Cat, CatView.Mood.Wait);
        GetComponent<SafeAreaTop>().Move(GameManager.Instance.comboText.rectTransform, new Vector2(30f, -290f)); // 猫がいるので、倍率はその下に出す
        ShowClock();
        foreach (var star in flow.liveStars) star.sprite = medalOff;
        talk.Speak(Ready, float.MaxValue * 0.5f);
    }

    // ほかのアプリに切り替えたら、戻ってきたときに続きを選べるようにしておく
    private void OnApplicationPause(bool paused)
    {
        if (paused && On && !PauseMenu.IsPaused) FindFirstObjectByType<PauseMenu>().Pause();
    }

    private void Update()
    {
        if (!On) return;
        if (PauseMenu.IsPaused != hidden) Hide(PauseMenu.IsPaused);
        if (PauseMenu.IsPaused || GameManager.Instance.IsGameOver || flow.Used == 0) return;

        ShowMedals();
        if (spawner.Ready != ready)
        {
            ready = spawner.Ready;
            if (ready && spawner.Current != null) spawner.Current.GetComponentInChildren<SweetFace>().Pop(); // 投げられるようになった合図
        }
        if (Closed)
        {
            float quiet = Time.time - Mathf.Max(closedAt, flow.LastAction);
            if (!MergeSystem.Instance.Leaving && (quiet > 1.6f || Time.time - closedAt > 7f)) GameManager.Instance.End(false, TimeUp, false);
            return;
        }
        Left = Mathf.Max(0f, Left - Time.deltaTime);
        int second = Mathf.CeilToInt(Left);
        if (second == lastSecond) return;
        lastSecond = second;
        ShowClock();
        if (second == 0) Close();
        else if (second <= Hurry) StartCoroutine(Count(second));
        else if (second % 60 == 0) Say(string.Format(Minutes, second / 60));
        else if (second == 30) Say(Soon);
    }

    /// <summary>猫が話している間（ほめ言葉は、吹き出しの下に出す）</summary>
    public static bool Talking => Instance != null && Instance.talk.Talking;

    /// <summary>最初の 1 投。ここから時計が動く</summary>
    public void OnThrown()
    {
        if (flow.Used == 1) Say(Go);
    }

    private void Say(string line)
    {
        talk.Speak(line, 1.6f);
        flow.cat.Hop();
        SoundPlayer.Meow();
    }

    private void Close()
    {
        Closed = true;
        closedAt = Time.time;
        spawner.PutAway();
        SoundPlayer.TimeUp();
        Say(Stop);
    }

    // ---- 表示 ----
    private void ShowClock()
    {
        int s = Mathf.CeilToInt(Left);
        flow.throwsText.text = $"{s / 60}:{s % 60:00}";
        flow.throwsText.color = s <= Hurry ? new Color(0.90f, 0.27f, 0.30f) : new Color(0.29f, 0.16f, 0.09f);
    }

    // 大きな数字が 1 秒ごとに弾んで、うすくなって消える。時計のカードもいっしょに弾む
    private IEnumerator Count(int second)
    {
        SoundPlayer.Tick(Hurry - second);
        count.text = second.ToString();
        count.gameObject.SetActive(true);
        var card = (RectTransform)flow.throwsCard.transform;
        float big = 1f + 0.35f * (Hurry - second) / Hurry; // 終わりに近づくほど大きい
        for (float t = 0f; t < 0.92f && !GameManager.Instance.IsGameOver && !Closed; t += Time.deltaTime)
        {
            count.rectTransform.localScale = Vector3.one * (big * Mathf.LerpUnclamped(0.5f, 1f, UiFx.Overshoot(t / 0.25f)));
            count.alpha = 0.55f * Mathf.Clamp01((0.92f - t) / 0.45f);
            card.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI));
            yield return null;
        }
        card.localScale = Vector3.one;
        count.gameObject.SetActive(false);
    }

    // 点が届いたメダルに、色がつく
    private void ShowMedals()
    {
        while (medals < Medals(GameManager.Instance.Score))
        {
            Image medal = flow.liveStars[medals];
            medal.sprite = medalOn[medals];
            medals++;
            SoundPlayer.Star();
            UiFx.Instance.Burst(UiFx.Instance.FromUi(medal.rectTransform), 12, 460f, 46f);
            StartCoroutine(StageFlow.PopIn(medal.rectTransform));
            flow.cat.Show(CatView.Mood.Happy, 1.4f);
            flow.cat.Hop();
        }
    }

    private void Hide(bool on)
    {
        hidden = on;
        if (on) covered = SweetController.All.SelectMany(s => s.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray();
        foreach (Renderer r in covered)
            if (r != null) r.enabled = !on;
        spawner.nextCard.gameObject.SetActive(!on);
    }

    // ---- 結果 ----
    /// <summary>結果の囲み。次のメダルまでの点と、3 つのメダル（もらった分は、あとから PresentMedals で色がつく）</summary>
    public void FillResult(int score)
    {
        int got = Medals(score);
        flow.resultBoxTitle.text = got < Goals.Length ? Next(Goals[got] - score, got) : Perfect;
        flow.resultBoxName.text = "";
        resultRow.SetActive(true);
        for (int i = 0; i < Goals.Length; i++)
        {
            resultMedals[i].sprite = medalOff;
            resultGoals[i].text = Goals[i].ToString("N0");
        }
    }

    public IEnumerator PresentMedals(int score)
    {
        for (int i = 0; i < Medals(score); i++)
        {
            yield return new WaitForSeconds(0.18f);
            resultMedals[i].sprite = medalOn[i];
            SoundPlayer.Star();
            UiFx.Instance.Burst(UiFx.Instance.FromUi(resultMedals[i].rectTransform), 14, 560f, 56f);
            yield return StageFlow.PopIn(resultMedals[i].rectTransform);
        }
    }
}
