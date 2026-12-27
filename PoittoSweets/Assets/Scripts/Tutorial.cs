using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// ステージ 1 で、猫が投げ方を教える。肉球が動いて見せ、本物の点線も一緒に動く。触ればすぐ自分で動かせる。
/// 1 回投げたら覚えたことにして、次からは出さない（「あそびかた」の「やってみる」で、また見られる）。
/// </summary>
public class Tutorial : MonoBehaviour
{
    /// <summary>「やってみる」を選んだ</summary>
    public static bool Requested;
    public static bool FirstTime => Progress.Load("howto_done") == 0 && Progress.Stars(1) == 0;

    // ことば。シーンの組み立てのときに日本語フォントへ自動で入る
    public const string Aim = "左右に うごかして\nねらうにゃ！", Height = "上下で とぶ高さが\nかわるにゃ！", Release = "はなすと ぽいっ！\nやってみるにゃ！",
        Good = "じょうずにゃ！", Same = "おなじ お菓子を\nくっつけると\n大きくなるにゃ！", Grown = "大きくなったにゃ！";
    public static readonly string[] Lines = { Aim, Height, Release, Good, Same, Grown };

    public InputHandler input;
    public RectTransform bubble;
    public TextMeshProUGUI text;
    [Tooltip("お手本を見せる肉球")]
    public RectTransform palm;
    public CanvasGroup palmGroup;

    /// <summary>お手本か、ことばを出している間</summary>
    public bool Running { get; private set; }

    private float said, until = float.MaxValue;
    /// <summary>吹き出しを出している間</summary>
    public bool Talking => bubble.gameObject.activeSelf;

    /// <summary>猫のひとこと（お手本のとき以外）</summary>
    public void Speak(string line, float seconds)
    {
        bubble.gameObject.SetActive(false);
        Say(line);
        until = Time.time + seconds;
    }

    private void Start()
    {
        if (StageFlow.Current != StageFlow.Partner) bubble.gameObject.SetActive(false); // パートナーモードでは、もう話し始めている
        palm.gameObject.SetActive(false);
        if (StageFlow.Current != 1 || !(Requested || FirstTime)) return;
        Running = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        var flow = StageFlow.Instance;
        while (input.spawner.Current == null) yield return null; // 説明の画面を閉じるまで待つ
        yield return new WaitForSeconds(0.4f);
        yield return Show(flow);

        Requested = false;
        Progress.Save("howto_done", 1);
        palm.gameObject.SetActive(false);
        Say(Good);
        flow.cat.Show(CatView.Mood.Happy, 1.6f);
        flow.cat.Hop();
        yield return Wait(1.7f, () => Over(flow));
        int merges = flow.Merges;
        if (!Over(flow))
        {
            Say(Same);
            yield return Wait(14f, () => Over(flow) || flow.Merges > merges);
        }
        if (!Over(flow) && flow.Merges > merges)
        {
            Say(Grown);
            yield return Wait(1.8f, () => Over(flow));
        }
        bubble.gameObject.SetActive(false);
        Running = false;
    }

    private static bool Over(StageFlow flow) => GameManager.Instance.IsGameOver || flow.encore.Busy;

    private static IEnumerator Wait(float seconds, System.Func<bool> until)
    {
        for (float t = 0f; t < seconds && !until(); t += Time.deltaTime) yield return null;
    }

    // 触るまで、お手本をくり返す。投げたら終わり
    private IEnumerator Show(StageFlow flow)
    {
        const float press = 0.5f, sweep = 2.6f, lift = 0.7f, rest = 1.5f;
        const float a = press + sweep, b = a + sweep, c = b + lift;
        Camera cam = Camera.main;
        var fx = UiFx.Instance;
        palm.gameObject.SetActive(true);
        float t = 0f;
        while (flow.Used == 0)
        {
            if (input.Dragging)
            {
                palmGroup.alpha = 0f;
                Say(Release);
                t = 0f;
                yield return null;
                continue;
            }
            float aim = t is > press and < a ? Mathf.Sin((t - press) / sweep * Mathf.PI * 2f) : 0f;
            float up = t is > a and < b ? Mathf.Sin((t - a) / sweep * Mathf.PI * 2f) : 0f;
            input.SetAim(aim * 0.85f, 0.5f + up * 0.48f);
            Say(t < a ? Aim : t < b ? Height : Release);

            // 押さえている間は小さく、離すと大きくなって消える
            float down = Mathf.Clamp01(t / press), off = Mathf.Clamp01((t - b) / lift);
            palmGroup.alpha = down * (1f - off * off);
            palm.localScale = Vector3.one * (1.35f - 0.35f * Mathf.SmoothStep(0f, 1f, down) + 0.5f * off);
            if (input.spawner.Current != null)
                palm.localPosition = fx.FromWorld(input.spawner.Current.transform.position, cam) + new Vector2(aim * 20f + 34f, up * 110f - 112f + off * 110f);
            t += Time.deltaTime;
            if (t > c + rest) t = 0f;
            yield return null;
        }
    }

    private void Say(string line)
    {
        if (text.text == line && bubble.gameObject.activeSelf) return;
        text.text = line;
        said = Time.time;
        bubble.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!bubble.gameObject.activeSelf) return;
        if (Time.time > until || (until < float.MaxValue && Over(StageFlow.Instance)))
        {
            until = float.MaxValue;
            bubble.gameObject.SetActive(false);
            return;
        }
        float t = Time.time - said;
        bubble.localScale = Vector3.one * (Mathf.LerpUnclamped(0.7f, 1f, UiFx.Overshoot(t / 0.3f)) + Mathf.Sin(t * 3f) * 0.008f);
    }
}
