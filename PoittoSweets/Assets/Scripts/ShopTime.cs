using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// お店の時間（昼・夕方・夜）。背景とテーブルクロスが変わる。
/// ステージは 10 面ごと、エンドレスは投げた数で進む。タイトルとステージ選択、日替わりの「きょうの おやつ」では、本当の時刻に合わせる。
/// </summary>
public class ShopTime : MonoBehaviour
{
    [Serializable]
    public class Look
    {
        public Texture2D backdrop, cake, clothEnd, clothTile;
    }

    [Tooltip("昼・夕方・夜")]
    public Look[] looks;
    public Renderer backdrop, cake, clothEnd, clothTile;

    /// <summary>エンドレスで、何投ごとに時間が進むか</summary>
    public const int ThrowsPerTime = 60;
    /// <summary>パートナーモードで、何こ届けるごとに時間が進むか</summary>
    public const int ServedPerTime = 5;
    private const float FadeSeconds = 5f;

    /// <summary>いまの時間（0 = 昼、1 = 夕方、2 = 夜）</summary>
    public int Now { get; private set; }

    /// <summary>時刻のかわりに使う時間（自動テスト用。-1 = 使わない）</summary>
    public static int Forced = -1;

    private static readonly int Main = Shader.PropertyToID("_MainTex"), Next = Shader.PropertyToID("_NextTex"), Blend = Shader.PropertyToID("_Blend");
    private MaterialPropertyBlock block;
    private bool fading;

    private void Start()
    {
        Now = Wanted();
        Show(Now, Now, 0f);
    }

    private void Update()
    {
        if (StageFlow.Freeplay && !fading && Wanted() != Now) StartCoroutine(Fade(Wanted()));
    }

    private int Wanted()
    {
        if (StageFlow.Stage != null && StageFlow.Current != StageFlow.Daily) return Stages.Page(StageFlow.Current) % looks.Length;
        if (StageFlow.Current == StageFlow.Partner) return PartnerMode.Instance.Served / ServedPerTime % looks.Length;
        if (StageFlow.Current == StageFlow.Endless) return StageFlow.Instance.Used / ThrowsPerTime % looks.Length;
        return Forced >= 0 ? Forced : Application.isBatchMode ? 0 : ByClock(DateTime.Now.Hour);
    }

    /// <summary>5〜15 時は昼、16〜18 時は夕方、それ以外は夜</summary>
    public static int ByClock(int hour) => hour is >= 5 and < 16 ? 0 : hour is >= 16 and < 19 ? 1 : 2;

    private IEnumerator Fade(int next)
    {
        fading = true;
        for (float t = 0f; t < FadeSeconds; t += Time.deltaTime)
        {
            Show(Now, next, Mathf.SmoothStep(0f, 1f, t / FadeSeconds));
            yield return null;
        }
        Now = next;
        Show(Now, Now, 0f);
        fading = false;
    }

    private void Show(int from, int to, float blend)
    {
        Set(backdrop, looks[from].backdrop, looks[to].backdrop, blend);
        Set(cake, looks[from].cake, looks[to].cake, blend);
        Set(clothEnd, looks[from].clothEnd, looks[to].clothEnd, blend);
        Set(clothTile, looks[from].clothTile, looks[to].clothTile, blend);
    }

    private void Set(Renderer target, Texture from, Texture to, float blend)
    {
        block ??= new MaterialPropertyBlock();
        block.SetTexture(Main, from);
        block.SetTexture(Next, to);
        block.SetFloat(Blend, blend);
        target.SetPropertyBlock(block);
    }
}
