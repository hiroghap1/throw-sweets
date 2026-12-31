using System.Collections;
using UnityEngine;

public class MergeSystem : MonoBehaviour
{
    public static MergeSystem Instance { get; private set; }

    [Tooltip("ティア昇順（1〜11）")]
    public SweetData[] tiers;

    /// <summary>この回で作った、いちばん大きいお菓子（まだ合成していなければ 1）</summary>
    public int Biggest { get; private set; } = 1;
    /// <summary>この回でパーティーになった回数</summary>
    public int Parties { get; private set; }

    /// <summary>ティアごとの、合成で作った数（計測用）</summary>
    public static readonly int[] Made = new int[12];

    private void Awake()
    {
        Instance = this;
        tiers = SweetSets.Dress(tiers);
    }

    public void Merge(SweetController a, SweetController b)
    {
        SweetData from = a.Wild ? b.data : a.data; // 虹色マカロンは、相手と同じお菓子としてふるまう
        // 最大ティア同士は合成しない
        if (from.tier >= tiers.Length) return;

        a.isMerging = b.isMerging = true;
        Honey honey = Honey.Under(a) ?? Honey.Under(b);
        bool boost = honey != null && from.tier <= Honey.MaxTier && !Ordered(from.tier + 1); // はちみつの上では 2 だん進む
        SpinPlate plate = SpinPlate.Under(a) ?? SpinPlate.Under(b);
        SweetData next = tiers[boost ? from.tier + 1 : from.tier]; // tier は 1 始まりのため [tier] が次ティア
        Vector3 mid = (a.transform.position + b.transform.position) * 0.5f;
        Vector3 velocity = (a.GetComponent<Rigidbody>().linearVelocity + b.GetComponent<Rigidbody>().linearVelocity) * 0.5f;
        velocity.y = Mathf.Min(velocity.y, 0f);
        if (honey != null) velocity.z = Mathf.Max(velocity.z, Honey.SlipSpeed);
        if (plate != null && next.tier > SpinPlate.MaxTier) velocity = Vector3.forward * SpinPlate.SlipSpeed; // 大きくなったら、お皿をおりる
        float startScale = from.radius / next.radius;
        Destroy(a.gameObject);
        Destroy(b.gameObject);
        int combo = GameManager.Instance.AddMergeScore(next.scoreOnMerge);
        if (UiFx.Instance != null) UiFx.Instance.Praise(combo, UiFx.Instance.FromWorld(mid + Camera.main.transform.up * (next.radius * 1.5f), Camera.main));
        if (MergeEffect.Instance != null) MergeEffect.Instance.Play(mid, next.radius, next.tier, Camera.main);
        SoundPlayer.Merge(next.tier);
        if (boost) honey.Celebrate(mid);
        if (plate != null) plate.Celebrate(mid);
        Biggest = Mathf.Max(Biggest, next.tier);
        Zukan.OnMet(next, true);
        Made[next.tier]++;
        if (ChocoBox.Instance != null) ChocoBox.Instance.Collect(next.tier, mid);
        GiftBox.OnMerged(mid, next.radius);
        if (StageFlow.Instance != null)
        {
            StageFlow.Instance.OnMerged(next, combo);
            if (StageFlow.Instance.TryDeliver(next, mid)) return; // 注文の品は届けるので、カウンターには置かない
        }
        Appear(next, mid, velocity, startScale, honey != null);
    }

    // 注文にまだ残っているお菓子か。飛びこして作ってしまわないように
    private static bool Ordered(int tier)
    {
        if (StageFlow.Stage == null) return false;
        foreach (var (wanted, _) in StageFlow.Instance.Missing())
            if (wanted == tier) return true;
        return false;
    }

    /// <summary>パーティーのボーナス点。一番大きいケーキができたとき / その 1 つ手前のケーキが、奥のケーキに届いたとき</summary>
    public const int FinaleScore = 5000, TouchScore = 3000;
    /// <summary>パーティーになった回数（自動テストと計測用）</summary>
    public static int Finales;
    /// <summary>一番大きいケーキが奥へ飛んでいく途中。すぐに場所が空くので、この間はゲームオーバーにしない</summary>
    public bool Leaving => leaving > 0;
    private int leaving;

    /// <summary>一番大きいケーキの 1 つ手前（ホールケーキ）は、奥のケーキに触れればパーティーになる</summary>
    public bool Festive(SweetData data) => StageFlow.Freeplay && data.tier == tiers.Length - 1;

    public void Feed(SweetController cake)
    {
        if (!Festive(cake.data) || !cake.Launched || cake.isMerging || GameManager.Instance.IsGameOver) return;
        cake.isMerging = true;
        StartCoroutine(Leap(cake, TouchScore));
    }

    // エンドレス: 一番大きいケーキは、少し見せてから奥のケーキのところへ飛んでいき、パーティーになる。場所が大きく空く
    private IEnumerator Leap(SweetController cake, int score)
    {
        leaving++;
        yield return Fly(cake);
        leaving--;
        if (cake == null) yield break;
        Destroy(cake.gameObject);
        Finales++;
        Parties++;
        GameManager.Instance.AddScore(score);
        if (StageFlow.Current == StageFlow.Partner) PartnerMode.Instance.OnParty();
        Haptics.Impact(1f);
        BackCake.Instance.Wobble(1f);
        StageFlow.Instance.CelebrateFinale(score);
    }

    private static IEnumerator Fly(SweetController cake)
    {
        yield return new WaitForSeconds(0.55f);
        if (cake == null) yield break;
        cake.GetComponent<Rigidbody>().isKinematic = true;
        cake.GetComponent<Collider>().enabled = false;
        cake.GetComponentInChildren<SweetShadow>().gameObject.SetActive(false);
        cake.GetComponentInChildren<SweetFace>().SetSurprised(true);
        SoundPlayer.Throw(cake.data.radius);
        Camera cam = Camera.main;
        Transform body = cake.transform;
        Vector3 from = body.position, size = body.localScale;
        Ray ray = cam.ViewportPointToRay(cam.WorldToViewportPoint(StageFlow.BackCake(cam)));
        Vector3 to = ray.GetPoint((9f - ray.origin.z) / ray.direction.z); // 奥のケーキと同じ場所に見える、カウンターの少し先
        const float crouch = 0.16f, fly = 0.62f;
        for (float t = 0f; t < crouch; t += Time.deltaTime) // ぐっとしゃがんでから
        {
            float k = Mathf.Sin(t / crouch * Mathf.PI * 0.5f);
            body.localScale = Vector3.Scale(size, new Vector3(1f + 0.08f * k, 1f - 0.12f * k, 1f));
            yield return null;
            if (cake == null) yield break;
        }
        for (float t = 0f; t < fly; t += Time.deltaTime)
        {
            float k = t / fly;
            body.position = Vector3.Lerp(from, to, k) + cam.transform.up * (Mathf.Sin(k * Mathf.PI) * 1.5f);
            body.localScale = size * Mathf.Lerp(1f, 1.16f / cake.data.radius, k); // 着くころに、奥のケーキと同じくらいの大きさに見える
            if (MergeEffect.Instance != null) MergeEffect.Instance.Trail(body.position, cake.data.radius * 0.7f, cam);
            yield return null;
            if (cake == null) yield break;
        }
    }

    /// <summary>お菓子をカウンターに出し、startScale 倍から等倍へふくらませる（合成と、箱が開いたとき）</summary>
    public void Appear(SweetData data, Vector3 pos, Vector3 velocity, float startScale, bool glazed = false) => StartCoroutine(SpawnMerged(data, pos, velocity, startScale, glazed));

    private IEnumerator SpawnMerged(SweetData next, Vector3 pos, Vector3 velocity, float startScale, bool glazed)
    {
        GameObject go = Instantiate(next.prefab, pos, Quaternion.identity);
        var made = go.GetComponent<SweetController>();
        made.OnLaunched();
        made.glazed = glazed;
        bool leaves = next.tier == tiers.Length && StageFlow.Freeplay;
        made.isMerging = leaves; // 飛んでいくまでの間、ほかのものとは合体しない
        var face = go.GetComponentInChildren<SweetFace>();
        if (face != null)
        {
            face.SetVariant(Random.Range(0, 1000)); // 色ちがいは合成のたびに選ぶ
            face.Pop();
        }

        // もとのお菓子の大きさから等倍へ成長させ、周囲をなだらかに押しのける。
        // 床へめり込んだ反動で跳ねないよう、大きくなった分だけ中心を持ち上げる
        var rb = go.GetComponent<Rigidbody>();
        rb.linearVelocity = velocity;
        Vector3 fullScale = go.transform.localScale;
        const float duration = 0.25f;
        var step = new WaitForFixedUpdate();
        float scale = startScale;
        go.transform.localScale = fullScale * scale;
        for (float t = Time.fixedDeltaTime; scale < 1f; t += Time.fixedDeltaTime)
        {
            yield return step;
            if (go == null) yield break;
            float grown = Mathf.Lerp(startScale, 1f, Mathf.SmoothStep(0f, 1f, t / duration));
            rb.position += Vector3.up * ((grown - scale) * next.radius);
            scale = grown;
            go.transform.localScale = fullScale * scale;
        }
        if (leaves) StartCoroutine(Leap(made, FinaleScore));
    }
}
