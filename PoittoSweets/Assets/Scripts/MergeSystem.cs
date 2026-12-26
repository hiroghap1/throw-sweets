using System.Collections;
using UnityEngine;

public class MergeSystem : MonoBehaviour
{
    public static MergeSystem Instance { get; private set; }

    [Tooltip("ティア昇順（1〜11）")]
    public SweetData[] tiers;

    private void Awake() => Instance = this;

    public void Merge(SweetController a, SweetController b)
    {
        SweetData from = a.Wild ? b.data : a.data; // にじいろマカロンは、相手と同じお菓子としてふるまう
        a.isMerging = b.isMerging = true;
        if (from.tier >= tiers.Length)
        {
            StartCoroutine(Finale(a, b));
            return;
        }
        SweetData next = tiers[from.tier]; // tier は 1 始まりのため [tier] が次ティア
        Vector3 mid = (a.transform.position + b.transform.position) * 0.5f;
        Vector3 velocity = (a.GetComponent<Rigidbody>().linearVelocity + b.GetComponent<Rigidbody>().linearVelocity) * 0.5f;
        velocity.y = Mathf.Min(velocity.y, 0f);
        float startScale = from.radius / next.radius;
        Destroy(a.gameObject);
        Destroy(b.gameObject);
        int combo = GameManager.Instance.AddMergeScore(next.scoreOnMerge);
        if (UiFx.Instance != null) UiFx.Instance.Praise(combo, UiFx.Instance.FromWorld(mid + Camera.main.transform.up * (next.radius * 1.5f), Camera.main));
        if (MergeEffect.Instance != null) MergeEffect.Instance.Play(mid, next.radius, next.tier, Camera.main);
        SoundPlayer.Merge(next.tier);
        GiftBox.OnMerged(mid, next.radius);
        if (StageFlow.Instance != null)
        {
            StageFlow.Instance.OnMerged(next, combo);
            if (StageFlow.Instance.TryDeliver(next, mid)) return; // 注文の品は届けるので、カウンターには置かない
        }
        Appear(next, mid, velocity, startScale);
    }

    /// <summary>一番大きいケーキ 2 つのボーナス点</summary>
    public const int FinaleScore = 5000;

    // 一番大きいケーキどうしは、寄り添ってふくらみ、はじけて消える。場所が空き、中から猫が飛び出してお祝いする
    private IEnumerator Finale(SweetController a, SweetController b)
    {
        SweetController[] pair = { a, b };
        var from = new Vector3[2];
        var size = new Vector3[2];
        float radius = tiers[^1].radius;
        for (int i = 0; i < 2; i++)
        {
            pair[i].GetComponent<Rigidbody>().isKinematic = true;
            pair[i].GetComponent<Collider>().enabled = false;
            pair[i].GetComponentInChildren<SweetFace>().SetSurprised(true);
            from[i] = pair[i].transform.position;
            size[i] = pair[i].transform.localScale;
        }
        Vector3 mid = (from[0] + from[1]) * 0.5f;
        SoundPlayer.Swap();
        const float sec = 0.55f;
        for (float t = 0f; t < sec; t += Time.deltaTime)
        {
            float k = t / sec, near = Mathf.SmoothStep(0f, 1f, k) * 0.55f;
            float wobble = 1f + 0.05f * k + 0.05f * k * Mathf.Sin(t * 42f);
            for (int i = 0; i < 2; i++)
            {
                pair[i].transform.position = Vector3.Lerp(from[i], mid, near);
                pair[i].transform.localScale = size[i] * wobble;
            }
            yield return null;
        }
        Destroy(a.gameObject);
        Destroy(b.gameObject);
        GameManager.Instance.AddScore(FinaleScore);
        if (MergeEffect.Instance != null) MergeEffect.Instance.Play(mid, radius, tiers.Length, Camera.main);
        if (StageFlow.Instance != null) StageFlow.Instance.CelebrateFinale(mid, FinaleScore);
    }

    /// <summary>お菓子をカウンターに出し、startScale 倍から等倍へふくらませる（合成と、箱が開いたとき）</summary>
    public void Appear(SweetData data, Vector3 pos, Vector3 velocity, float startScale) => StartCoroutine(SpawnMerged(data, pos, velocity, startScale));

    private IEnumerator SpawnMerged(SweetData next, Vector3 pos, Vector3 velocity, float startScale)
    {
        GameObject go = Instantiate(next.prefab, pos, Quaternion.identity);
        go.GetComponent<SweetController>().OnLaunched();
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
    }
}
