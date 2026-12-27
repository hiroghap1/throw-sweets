using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// カウンターの、はちみつの水たまり。上に来たお菓子を 1 こだけ、ぴたっと止める（ふつうは奥へすべっていく）。
/// 止まったお菓子に同じものを当てると、2 だん大きいお菓子になり、はちみつをまとって、つるんと奥へすべっていく（はちみつは また空く）。
/// ただし、1 だん上のお菓子が注文に残っているときは、飛ばさずにそれを作る。強く押されると外れ、大きなケーキは止まらない。
/// 当たり判定は持たない。動きの計算は、計測用のボット（ShotOracle）と共通で使えるように静的な関数にしてある。
/// </summary>
public class Honey : MonoBehaviour
{
    public static readonly List<Honey> All = new();
    /// <summary>お菓子の中心がこの範囲に入ると止まる（m）</summary>
    public const float Radius = 0.78f;
    /// <summary>止められる、いちばん大きいお菓子（ショートケーキまで）</summary>
    public const int MaxTier = 8;
    private const float Loose = 0.30f;     // 押されて、これだけはみ出すと外れる
    private const float Grip = 18f;        // 止まる強さ。すべって来たお菓子が 0.4m ほどで止まる
    private const float Home = 3.2f, MaxHome = 0.7f; // まん中へ寄る速さ

    [Tooltip("カウンターに寝かせて貼る、水たまりの絵")]
    public Transform art;
    [Tooltip("ハチ。1 面に 1 ぴきだけで、お菓子が止まったはちみつのそばへ飛んでいく。大きさと位置はこの親が決める")]
    public Transform bee;
    public SweetFace beeFace;

    /// <summary>いま止めているお菓子（いなければ null）</summary>
    public SweetController Held { get; private set; }
    /// <summary>止めた回数と、2 だんアップの回数（自動テスト用）</summary>
    public static int CatchCount, BoostCount;
    public const string Boost = "2だんアップ！";
    /// <summary>はちみつをまとったお菓子が、奥へすべり出す速さ</summary>
    public const float SlipSpeed = 2.2f;

    private Vector3 artSize;
    private float splash = -9f, seed;

    private static Honey keeper, visiting; // ハチを動かす 1 つと、いまハチがいる場所
    private static float cheer = -9f;      // ハチが喜んだ時刻
    private Vector3 beeHome;

    public void Setup(float x, float z, int index)
    {
        transform.position = new Vector3(x, InputHandler.SurfaceY(z), z);
        artSize = art.localScale;
        art.rotation = Quaternion.Euler(90f + InputHandler.SlopeDegrees, 0f, 0f);
        art.position = transform.position + Vector3.up * 0.006f; // クロスのすぐ上。影とお菓子は、描く順番でこの上に重なる
        if (index % 2 == 1) art.localScale = artSize = Vector3.Scale(artSize, new Vector3(-1f, 1f, 1f)); // となりと同じ形に見えないように
        seed = index * 2.1f;
        if (index == 0) (keeper, visiting) = (this, this);
        else bee.gameObject.SetActive(false);
        beeHome = BeeSpot();
        PlaceBee();
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    // ---- 動きの計算（ボットと共通） ----
    private static float Distance(Vector3 center, Vector3 p) => new Vector2(p.x - center.x, p.z - center.z).magnitude;

    /// <summary>空いているはちみつが、このお菓子を止めるか。飛びこえている間は止めない</summary>
    public static bool Catches(Vector3 center, Vector3 p, float r, int tier) =>
        tier <= MaxTier && Distance(center, p) < Radius && p.y - r < InputHandler.SurfaceY(p.z) + 0.15f;

    /// <summary>止めているお菓子が、まだはちみつの上にいるか</summary>
    public static bool Keeps(Vector3 center, Vector3 p, int tier) => tier <= MaxTier && Distance(center, p) < Radius + Loose;

    /// <summary>止めているお菓子の、次の速さ。すぐに勢いがなくなり、まん中へゆっくり寄る</summary>
    public static Vector3 Pull(Vector3 center, Vector3 p, Vector3 v, float dt)
    {
        Vector3 home = Vector3.ClampMagnitude(new Vector3(center.x - p.x, 0f, center.z - p.z) * Home, MaxHome);
        float k = Mathf.Exp(-Grip * dt);
        return new Vector3(Mathf.Lerp(home.x, v.x, k), Mathf.Min(v.y, 0f), Mathf.Lerp(home.z, v.z, k));
    }

    /// <summary>投げる前の点線用: この場所をすべるお菓子を止める、空いているはちみつ</summary>
    public static Honey Free(Vector3 p, float r, int tier)
    {
        foreach (var h in All)
            if (h.Held == null && Catches(h.transform.position, p, r, tier)) return h;
        return null;
    }

    /// <summary>このお菓子を止めているはちみつ（いなければ null）</summary>
    public static Honey Under(SweetController s)
    {
        foreach (var h in All)
            if (h.Held == s) return h;
        return null;
    }

    /// <summary>はちみつの上で合わせたときの、ごほうびの演出</summary>
    public void Celebrate(Vector3 at)
    {
        BoostCount++;
        splash = cheer = Time.time;
        visiting = this;
        if (keeper != null) keeper.beeFace.Pop();
        SoundPlayer.Star();
        var fx = UiFx.Instance;
        if (fx == null) return;
        fx.Burst(fx.FromWorld(at, Camera.main), 20, 700f, 58f);
        fx.Shout(Boost, fx.FromWorld(transform.position, Camera.main) + Vector2.down * 250f, 1.3f); // できたお菓子と、上のカードにかからないよう、手前に出す
    }

    private void FixedUpdate()
    {
        Vector3 center = transform.position;
        if (Held != null && (Held.isMerging || !Keeps(center, Held.transform.position, Held.data.tier))) Held = null;
        if (Held == null)
        {
            float best = float.MaxValue;
            SweetController found = null;
            foreach (var s in SweetController.All)
            {
                if (!s.Launched || s.isMerging || s.glazed || !Catches(center, s.transform.position, s.transform.localScale.x * 0.5f, s.data.tier)) continue;
                float d = Distance(center, s.transform.position);
                if (d < best) (best, found) = (d, s);
            }
            if (found == null) return;
            Held = found;
            Caught();
        }
        var rb = Held.GetComponent<Rigidbody>();
        if (!rb.isKinematic) rb.linearVelocity = Pull(center, rb.position, rb.linearVelocity, Time.fixedDeltaTime);
    }

    private void Caught()
    {
        if (Time.time - splash < 0.3f) return;
        splash = Time.time;
        CatchCount++;
        SoundPlayer.Honey();
        visiting = this;
        cheer = Time.time;
        if (keeper != null) keeper.beeFace.Pop();
        var fx = UiFx.Instance;
        if (fx != null) fx.Burst(fx.FromWorld(transform.position, Camera.main), 7, 300f, 30f);
    }

    // 水たまりは、ゆっくりゆれる。お菓子が止まった瞬間は、大きく波打つ
    private void LateUpdate()
    {
        if (art == null || artSize == Vector3.zero) return;
        float t = Time.time - splash, wave = t < 1f ? Mathf.Sin(t * 20f) * Mathf.Exp(-t * 5f) * 0.12f : 0f;
        float idle = Mathf.Sin(Time.time * 1.6f + seed) * 0.012f;
        art.localScale = new Vector3(artSize.x * (1f + wave + idle), artSize.y * (1f - wave * 0.8f - idle), artSize.z);
        PlaceBee();
    }

    // はちみつの横。右のほうの奥は「のこり」のカードに隠れるので、右のはちみつでは左がわの奥にいる
    private static Vector3 BeeSpot()
    {
        Vector3 p = visiting.transform.position;
        return p + (p.x > 0.3f ? new Vector3(-0.85f, 0.62f, 0.75f) : p.x < -0.3f ? new Vector3(-Radius - 0.12f, 0.62f, 0.25f) : new Vector3(1.35f, 0.62f, -0.45f)); // まん中のはちみつでは、奥のはちみつに重ならないよう手前
    }

    // ハチは、小さな 8 の字を描いて飛ぶ。お菓子が止まると、とび上がって喜びながら、そのはちみつへ移る
    private void PlaceBee()
    {
        if (keeper != this || visiting == null) return;
        Vector3 to = BeeSpot(), before = beeHome;
        beeHome = Vector3.Lerp(beeHome, to, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
        float t = Time.time, hop = Mathf.Max(0f, 1f - (Time.time - cheer) / 0.6f);
        bee.position = beeHome + new Vector3(Mathf.Sin(t * 1.3f) * 0.10f, Mathf.Sin(t * 2.6f) * 0.07f + Mathf.Sin(hop * Mathf.PI) * 0.25f + Mathf.Min(0.35f, Mathf.Abs(to.x - before.x) * 0.3f), 0f);
        beeFace.tilt = Mathf.Sin(t * 1.3f) * 7f + Mathf.Sin(t * 38f) * 2.5f - Mathf.Clamp((to.x - before.x) * 12f, -16f, 16f); // 羽ばたきで細かくふるえ、行く先へ傾く
    }
}
