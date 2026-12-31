using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("ゲームオーバー判定")]
    [Tooltip("発射ラインの Z 座標。これより手前に着地スイーツが滞留したらアウト")]
    public float lineZ = -1.8f;
    [Tooltip("投げた直後は判定から除外する秒数（ラインを通り過ぎるまで）")]
    public float graceAfterLaunch = 1f;
    [Tooltip("ライン越えの合計がこの秒数になったらゲームオーバー")]
    public float overDuration = 1.5f;
    [Tooltip("危ないときに光って太くなる発射ライン")]
    public Renderer launchLine;

    [Header("コンボ")]
    [Tooltip("この秒数以内の連続合成でコンボ継続")]
    public float comboWindow = 3f;
    public float comboStep = 0.5f;
    public float comboMax = 3f;

    [Header("UI")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI comboText;
    public NextPreview nextPreview;

    /// <summary>ゲームが終わった（クリアも含む）。以後は投げられない</summary>
    public bool IsGameOver { get; private set; }
    public bool Cleared { get; private set; }

    /// <summary>いまの得点。画面の数字は、ここへ向かって数え上がっていく途中のことがある</summary>
    public int Score => score;

    private int score, shown;
    private float rollFrom, rollStart, rollTime; // 数え上げ: どの数から、いつ、何秒で
    private float overTimer;
    private float shownDanger = -1f;
    private Vector3 lineScale;
    private MaterialPropertyBlock lineBlock;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private int comboCount;
    private float lastMergeTime = -999f;

    private void Awake() => Instance = this;

    public void AddScore(int amount)
    {
        if (amount == 0) return;
        rollFrom = shown; // 数え上げている途中でまた増えたら、いま見えている数から続ける
        score += amount;
        rollStart = Time.time;
        rollTime = Mathf.Clamp(0.2f + 0.2f * Mathf.Log10(score - rollFrom), 0.3f, 1f); // たくさん増えるほど、長く回る
    }

    // 得点を 1 つずつ数え上げる。はじめは速く、終わりはゆっくり。増えている間は、数字が少しふくらむ
    private void RollScore()
    {
        if (rollTime <= 0f) return;
        float k = 1f - Mathf.Clamp01((Time.time - rollStart) / rollTime);
        ShowScore(k <= 0f ? score : Mathf.RoundToInt(Mathf.Lerp(rollFrom, score, 1f - k * k)));
        scoreText.transform.localScale = Vector3.one * (k <= 0f ? 1f : 1f + 0.09f * Mathf.Sin(k * Mathf.PI));
        if (k <= 0f) rollTime = 0f;
    }

    private void ShowScore(int value)
    {
        if (value == shown) return;
        shown = value;
        scoreText.text = value.ToString("N0");
    }

    /// <summary>得点を足し、何回続けて合成したかを返す</summary>
    public int AddMergeScore(int baseScore)
    {
        comboCount = Time.time - lastMergeTime <= comboWindow ? comboCount + 1 : 1;
        lastMergeTime = Time.time;
        float mult = Mathf.Min(1f + comboStep * (comboCount - 1), comboMax);
        AddScore(Mathf.RoundToInt(baseScore * mult));

        if (comboCount >= 2 && StageFlow.Scoring) // ほかの遊びでは得点を出さないので、倍率も出さない
        {
            comboText.text = $"×{mult:0.0}";
            comboText.gameObject.SetActive(true);
        }
        return comboCount;
    }

    public void ShowNext(SweetData next, int variant)
    {
        if (nextPreview != null) nextPreview.Show(next, variant);
    }

    private void Update()
    {
        if (IsGameOver) return;
        RollScore();
        if (comboText.gameObject.activeSelf && Time.time - lastMergeTime > comboWindow)
            comboText.gameObject.SetActive(false);

        CheckGameOver();
    }

    private void CheckGameOver()
    {
        if (MergeSystem.Instance.Leaving || StageFlow.Instance.encore.Busy || (TimeAttack.On && TimeAttack.Instance.Closed)) // 時間が来たあとは、もう線は見ない
        {
            if (StageFlow.Instance.encore.Busy) overTimer = 0f; // 続けるときは、はじめから数え直す
            ShowDanger(0f);
            return;
        }
        bool anyOverLine = false;
        foreach (var sweet in SweetController.All)
        {
            if (!sweet.Launched || sweet.isMerging || sweet.TimeSinceLaunch < graceAfterLaunch) continue;
            // 中心ではなく「ボールの手前端」で判定（大きいボールは壁があるため中心がラインまで届かない）
            if (sweet.transform.position.z - sweet.data.radius < lineZ)
            {
                anyOverLine = true;
                break;
            }
        }

        // ぶつかって一瞬だけ押し戻されても帳消しにせず、ゆっくり減らす。越えたまま遊び続けられないようにするため
        overTimer = Mathf.Max(0f, overTimer + (anyOverLine ? Time.deltaTime : -0.5f * Time.deltaTime));
        ShowDanger(anyOverLine ? Mathf.Clamp01(overTimer / overDuration) : 0f);
        if (overTimer >= overDuration && !StageFlow.Instance.encore.Offer(true)) End(false, Words.Overflow);
    }

    /// <summary>遊びを終え、結果を出す。クリア・ライン越え・投げる数切れ・時間切れのどれでも、先に来た 1 回だけ。sad = 残念な音を鳴らす</summary>
    public void End(bool cleared, string title, bool sad = true)
    {
        if (IsGameOver) return;
        IsGameOver = true;
        Cleared = cleared;
        ShowScore(score);
        scoreText.transform.localScale = Vector3.one;
        ShowDanger(0f);
        if (!cleared && sad) SoundPlayer.GameOver();
        if (StageFlow.Instance != null) StageFlow.Instance.ShowResult(cleared, title, score);
    }

    // 越えている間はラインを点滅させ、もうすぐ終わることを知らせる
    private void ShowDanger(float level)
    {
        if (launchLine == null || Mathf.Approximately(level, shownDanger)) return;
        if (shownDanger < 0f) lineScale = launchLine.transform.localScale;
        shownDanger = level;
        float pulse = level <= 0f ? 0f : 0.5f + 0.5f * Mathf.Sin(Time.time * 22f);
        launchLine.transform.localScale = new Vector3(lineScale.x, lineScale.y * (1f + (level > 0f ? 0.8f : 0f) + pulse * 0.8f), lineScale.z);
        lineBlock ??= new MaterialPropertyBlock();
        lineBlock.SetColor(BaseColor, Color.Lerp(Color.white, new Color(1.6f, 0.3f, 0.35f), pulse));
        launchLine.SetPropertyBlock(lineBlock);
    }
}
