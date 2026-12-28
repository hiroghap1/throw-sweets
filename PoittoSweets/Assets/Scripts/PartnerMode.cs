using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// パートナーモード「ねこの おねだり」。えらんだ相方の猫が、ほしいお菓子を 1 つずつ言う。
/// 待ってくれる数の中で作って届けると、すぐ次のおねだり。間に合わないと、ごきげん（ハート）が 1 つ減り、無くなるとおしまい（「もうちょっと！」で 1 度だけ続けられる）。
/// 猫ごとに、好きなお菓子と得意わざがちがう。届けた数だけ仲良くなり、仲良しの段が上がるとプレゼントがもらえる。
/// 数字は BalanceSim の -simPartner で測って決める。
/// </summary>
[DefaultExecutionOrder(-45)]
public class PartnerMode : MonoBehaviour
{
    public static PartnerMode Instance { get; private set; }

    // ことば。シーンの組み立てのときに日本語フォントへ自動で入る
    public const string Title = "ねこの おねだり", Short = "おねだり", Rule = "おねだりに つぎつぎ こたえよう！\n3回 まにあわないと おしまい",
        Over = "おつかれさま！", Again = "ねこを えらぶ", Stop = "おしまいに する", MaxBond = "いちばんの なかよし！";
    /// <summary>猫ごとの紹介。Stages.CatNames の順</summary>
    public static readonly string[] About =
    {
        "いちごが だいすき！\nいれかえが 8回 できる",
        "大きな ケーキが だいすき！\n4こごとに ごきげん かいふく",
        "チョコが だいすき！\n4こごとに にじいろマカロン",
    };
    private static readonly string[] Asks = { "これが\nほしいにゃ！", "つぎは\nこれにゃ！", "これ\nつくってにゃ！" },
        Thanks = { "おいしいにゃ！", "ありがとにゃ！", "しあわせにゃ〜" };
    private const string Favorite = "だいすきな\nお菓子にゃ！", Sad = "まちくたびれた\nにゃ…", Cheer = "ごきげん\nかいふくにゃ！", Magic = "にじいろマカロン\nあげるにゃ！";
    public static string AllWords => string.Concat(About) + string.Concat(Asks) + string.Concat(Thanks) + Title + Short + Rule + Over + Again + Stop + MaxBond + Favorite + Sad + Cheer + Magic
        + BondTitle(0) + BondNote(0) + BestText(0) + "こ";
    public static string BondTitle(int cat) => $"{Stages.CatNames[cat]}と なかよし";
    public static string BondNote(int left) => $"あと {left}こで もっと なかよし！";
    public static string BestText(int best) => $"いちばん とどけた数 {best}こ";

    private static readonly int[][] Likes = { new[] { 4, 6, 8 }, new[] { 8, 9 }, new[] { 3, 5, 7, 9 } };
    private enum Talent { Swaps, Cheerful, Rainbow }

    public const int MaxHearts = 3;
    private const int FreeSwaps = 8, RainbowEvery = 4;
    private static int RecoverEvery => Cat == (int)Talent.Cheerful ? 4 : 5; // 何こ届けるごとに、減ったハートが 1 つもどるか

    public StageFlow flow;
    public SweetSpawner spawner;
    public Tutorial talk;
    public SweetData rainbow;
    public Sprite heartOn, heartOff;
    [Tooltip("結果の画面の、仲良しのハート")]
    public Image[] resultHearts;
    public StoryBook book;

    /// <summary>届けた数</summary>
    public int Served { get; private set; }
    public int Hearts { get; private set; } = MaxHearts;
    /// <summary>いまほしいお菓子（ティア）</summary>
    public int Want { get; private set; }
    /// <summary>あと何回投げるまで待ってくれるか</summary>
    public int Patience { get; private set; }
    /// <summary>おねだりの途中（食べている間や、がっかりしている間は false）</summary>
    public bool Asking { get; private set; }
    public bool CanThrow => Hearts > 0 && !(Asking && Patience == 0);
    /// <summary>おねだりごとの、投げた数（計測用）</summary>
    public readonly System.Collections.Generic.List<(int tier, int given, int used, bool ok)> Log = new();

    private int lastWant, given;
    private float lastAction, askedAt;

    // ---- 相方 ----
    public static int Cat
    {
        get => Mathf.Clamp(Progress.Load("partner_cat"), 0, About.Length - 1);
        set => Progress.Save("partner_cat", value);
    }
    public static int Best => Progress.Load("partner_best");

    private static readonly int[] BondSteps = { 5, 15, 30, 50, 80 };
    private const int BondAfter = 30; // ハートが全部うまったあとも、これだけ届けるごとにプレゼント
    public static int BondHearts => BondSteps.Length;
    /// <summary>ハートがこの数になるまでに、届ける数</summary>
    public static int Need(int hearts) => hearts == 0 ? 0 : BondSteps[hearts - 1];
    public static int Bond(int cat) => Progress.Load($"bond_{cat}");
    /// <summary>そのうち、結果の画面でまだお祝いしていない分。途中でやめても、次に結果の画面が出たときにプレゼントを渡す</summary>
    private static int Fresh
    {
        get => Progress.Load($"bond_new_{Cat}");
        set => Progress.Save($"bond_new_{Cat}", value);
    }
    /// <summary>届けた数から、仲良しの段（0〜）</summary>
    public static int Level(int bond) => bond < BondSteps[^1] ? BondSteps.Count(s => bond >= s) : BondSteps.Length + (bond - BondSteps[^1]) / BondAfter;
    /// <summary>次の段まで、あと何こ</summary>
    public static int ToNext(int bond)
    {
        int level = Level(bond);
        return (level < BondSteps.Length ? BondSteps[level] : BondSteps[^1] + BondAfter * (level - BondSteps.Length + 1)) - bond;
    }
    public static string Note(int bond) => Level(bond) >= BondSteps.Length ? MaxBond : BondNote(ToNext(bond));

    /// <summary>この回が始まる前の、最高記録</summary>
    public int BestBefore { get; private set; }

    private void Awake() => Instance = this;

    private void Start()
    {
        BestBefore = Best;
        if (StageFlow.Current != StageFlow.Partner) return;
        if (Cat == (int)Talent.Swaps) spawner.swaps = FreeSwaps;
        flow.cat.Set(Cat, CatView.Mood.Wait);
        ShowHearts();
        Ask();
    }

    // ---- おねだり ----
    private void Ask()
    {
        Want = Pick();
        lastWant = Want;
        Patience = given = PatienceFor(Want);
        Asking = true;
        lastAction = askedAt = Time.time;
        flow.ShowOrder($"{Short} {Served + 1}", MergeSystem.Instance.tiers[Want - 1]);
        flow.cat.mood = CatView.Mood.Wait;
        flow.ShowThrowsLeft(Patience);
        flow.cat.Show(CatView.Mood.Want, 1.8f);
        flow.cat.Hop();
        talk.Speak(Asks[Served == 0 ? 0 : Random.Range(0, Asks.Length)], 1.8f);
        if (Served > 0 || Hearts < MaxHearts) // 始まるときは、手元のお菓子を SweetSpawner が出す
        {
            SoundPlayer.Meow();
            spawner.NewBag();
            spawner.Begin();
        }
    }

    /// <summary>手元に出るお菓子。ほしいものより小さいものだけ</summary>
    public int[] Bag => new[] { 3, 3, 2, 2, 1 }.Select(d => Mathf.Clamp(Want - d, 1, 6)).ToArray();

    // はじめは小さいもの、届けるほど大きいものも。カウンターや手元にもうあるものは、できるだけ避ける
    private int Pick()
    {
        if (Served == 0 && lastWant == 0) return 3;
        int hi = Mathf.Min(9, 4 + Served * 2 / 5), lo = Mathf.Max(3, hi - 3);
        bool There(int t) => SweetController.All.Any(s => s.data.tier == t) || (spawner.NextData != null && spawner.NextData.tier == t);
        int[] all = Enumerable.Range(lo, hi - lo + 1).Where(t => t != lastWant).ToArray(), fresh = all.Where(t => !There(t)).ToArray();
        if (fresh.Length > 0) all = fresh;
        int Weight(int t) => Likes[Cat].Contains(t) ? 2 : 1;
        int r = Random.Range(0, all.Sum(Weight));
        foreach (int t in all)
        {
            r -= Weight(t);
            if (r < 0) return t;
        }
        return all[^1];
    }

    /// <summary>ゆとり（倍率と、足す数）の はじめ → 慣れてから、何こ届けるまでに変わるか</summary>
    public static float[] Tune = { 1.6f, 0.5f, 3f, 1f, 15f };

    // 待ってくれる数: ほしいお菓子を作るのに足りない分を、手元に出るお菓子の平均で割り、ゆとりをかける。ゆとりは少しずつ減る
    private int PatienceFor(int want)
    {
        static float Worth(int tier) => 1 << (tier - 1); // ミントマカロン何個ぶんか
        float need = Worth(want), stock = SweetController.All.Where(s => s.Launched && !s.Wild && s.data.tier < want && s.data.tier >= want - 3).Sum(s => Worth(s.data.tier));
        need = Mathf.Max(need - stock * 0.5f, need * 0.35f);
        float each = (float)Bag.Average(t => Worth(t)), k = Served / Tune[4];
        return Mathf.CeilToInt(need / each * Mathf.Lerp(Tune[0], Tune[1], k) + Mathf.Lerp(Tune[2], Tune[3], k)) + Mathf.Max(0, want - 7); // 大きなケーキは、合わせる回数も多い
    }

    public void OnThrown()
    {
        lastAction = Time.time;
        if (!Asking || Patience == 0) return;
        Patience--;
        flow.ShowThrowsLeft(Patience);
    }

    /// <summary>合成のたびに呼ばれる。ほしいお菓子なら届ける</summary>
    public bool TryDeliver(SweetData made, Vector3 position)
    {
        lastAction = Time.time;
        if (!Asking || made.tier != Want || GameManager.Instance.IsGameOver) return false;
        StartCoroutine(Deliver(made, position));
        return true;
    }

    private void Update()
    {
        if (StageFlow.Current != StageFlow.Partner || !Asking || flow.encore.Busy || GameManager.Instance.IsGameOver) return;
        // もうカウンターにあるもの（投げて置いたものも）が、ほしいお菓子なら、もっていく
        if (Time.time - askedAt > 0.9f)
        {
            SweetController there = SweetController.All.FirstOrDefault(s => s.Launched && !s.isMerging && s.data.tier == Want && s.TimeSinceLaunch > 1.2f);
            if (there != null)
            {
                there.isMerging = true;
                Destroy(there.gameObject);
                StartCoroutine(Deliver(there.data, there.transform.position));
                return;
            }
        }
        // 最後の 1 投が転がって合わさるのを待ってから
        if (Patience == 0 && Time.time - lastAction > 2.6f) StartCoroutine(Miss());
    }

    /// <summary>1 こ届けた。途中でやめたりアプリを閉じたりしても減らないよう、その場で仲良しと最高記録に足す</summary>
    public void Count()
    {
        Served++;
        Progress.Save($"bond_{Cat}", Bond(Cat) + 1);
        Fresh++;
        if (Served > Best) Progress.Save("partner_best", Served);
    }

    private IEnumerator Deliver(SweetData made, Vector3 position)
    {
        Asking = false;
        Count();
        Log.Add((Want, given, given - Patience, true));
        flow.cat.mood = CatView.Mood.Wait;
        flow.cat.Show(CatView.Mood.Want, 1.6f);
        flow.cat.Hop();
        yield return flow.Fly(made, position, 0);
        if (GameManager.Instance.IsGameOver) yield break;
        string word = Likes[Cat].Contains(made.tier) ? Favorite : Thanks[Random.Range(0, Thanks.Length)];
        talk.Speak(word, 1.1f);
        yield return Wait(0.9f);
        flow.cat.Show(CatView.Mood.Happy, 1.2f);
        if (Served % RecoverEvery == 0 && Hearts < MaxHearts)
        {
            Hearts++;
            ShowHearts();
            StartCoroutine(StageFlow.PopIn(flow.liveStars[Hearts - 1].rectTransform));
            SoundPlayer.Star();
            talk.Speak(Cheer, 1.3f);
            yield return Wait(1.1f);
        }
        if (Cat == (int)Talent.Rainbow && Served % RainbowEvery == 0)
        {
            talk.Speak(Magic, 1.5f);
            spawner.GiveNext(rainbow, flow.cat);
            yield return Wait(1.3f);
        }
        yield return Answered();
        if (!GameManager.Instance.IsGameOver) Ask();
    }

    // 「もうちょっと！」を聞いている間は、次へ進まない
    private IEnumerator Answered()
    {
        while (flow.encore.Busy && !GameManager.Instance.IsGameOver) yield return null;
    }

    /// <summary>「もうちょっと！」で続ける。ごきげんが 0 になったときは 1 つもどして次のおねだりへ、あふれたとき（over）は、同じおねだりを待ち直す</summary>
    public IEnumerator Revive(bool over)
    {
        lastAction = Time.time;
        if (over)
        {
            if (!Asking) yield break;
            Patience = given;
            flow.ShowThrowsLeft(Patience);
            yield return StageFlow.PopIn((RectTransform)flow.throwsCard.transform);
            yield break;
        }
        Hearts = 1;
        ShowHearts();
        RectTransform back = flow.liveStars[0].rectTransform;
        SoundPlayer.Star();
        UiFx.Instance.Burst(UiFx.Instance.FromUi(back), 10, 420f, 44f);
        yield return StageFlow.PopIn(back);
        yield return Wait(0.4f);
    }

    private IEnumerator Miss()
    {
        Asking = false;
        Hearts--;
        Log.Add((Want, given, given, false));
        flow.cat.mood = CatView.Mood.Sad;
        UiSound.Play(UiSound.Kind.Nope);
        ShowHearts();
        RectTransform lost = flow.liveStars[Hearts].rectTransform;
        UiFx.Instance.Burst(UiFx.Instance.FromUi(lost), 8, 320f, 34f);
        StartCoroutine(StageFlow.PopIn(lost));
        talk.Speak(Sad, 1.5f);
        yield return Wait(1.5f);
        yield return Answered(); // ちょうど手前にあふれて、続けるかどうかを聞いているところかもしれない
        if (GameManager.Instance.IsGameOver) yield break;
        if (Hearts == 0 && !flow.encore.Offer(false))
        {
            GameManager.Instance.End(false, Over);
            yield break;
        }
        yield return Answered();
        if (!GameManager.Instance.IsGameOver) Ask();
    }

    private static IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds && !GameManager.Instance.IsGameOver; t += Time.deltaTime) yield return null;
    }

    /// <summary>パーティーのごほうび: ごきげんが 1 つもどる</summary>
    public void OnParty()
    {
        if (Hearts is 0 or MaxHearts) return;
        Hearts++;
        ShowHearts();
    }

    private void ShowHearts()
    {
        for (int i = 0; i < flow.liveStars.Length; i++) flow.liveStars[i].sprite = i < Hearts ? heartOn : heartOff;
    }

    // ---- 結果 ----
    private int bondBefore;

    public void FillResult()
    {
        bondBefore = Mathf.Max(0, Bond(Cat) - Fresh);
        flow.resultBoxTitle.text = BondTitle(Cat);
        ShowBond(bondBefore);
    }

    private void ShowBond(int bond)
    {
        for (int i = 0; i < resultHearts.Length; i++) resultHearts[i].sprite = i < Level(bond) ? heartOn : heartOff;
        flow.resultBoxName.text = Note(bond);
    }

    /// <summary>届けた数だけ仲良しがふえ、段が上がるたびにプレゼントが開く。お話が開いたら、続けて読む</summary>
    public IEnumerator GrowBond(ItemBar items)
    {
        for (int bond = bondBefore + 1, last = Bond(Cat); bond <= last; bond++)
        {
            Fresh = last - bond;
            ShowBond(bond);
            if (Level(bond) == Level(bond - 1))
            {
                yield return new WaitForSeconds(0.05f);
                continue;
            }
            RectTransform heart = resultHearts[Mathf.Min(Level(bond), resultHearts.Length) - 1].rectTransform;
            SoundPlayer.Star();
            UiFx.Instance.Burst(UiFx.Instance.FromUi(heart), 14, 560f, 56f);
            flow.resultCats[1].Set(Cat, CatView.Mood.Happy);
            flow.resultCats[1].Hop();
            yield return StageFlow.PopIn(heart);
            yield return new WaitForSeconds(0.5f);
            yield return items.Present();
        }
        int story = Stories.Asking ? Stories.JustOpened(Cat, bondBefore) : -1; // 仲良くなって開いたお話は、その場で読める
        if (story < 0) yield break;
        yield return new WaitForSeconds(0.5f);
        book.Read(story);
    }
}
