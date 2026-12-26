using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// お菓子の入った箱。カウンターに固定され、となりで合成が起きると開いて、中のお菓子が出てくる。
/// リボンつきは、1 回目でリボンがほどけ、2 回目で開く。
/// </summary>
public class GiftBox : Obstacle
{
    public static readonly List<GiftBox> Boxes = new();
    public const float Size = 0.66f;
    /// <summary>できあがったお菓子と箱のすき間がこれ以下なら「となり」</summary>
    private const float Reach = 0.55f;

    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

    public Renderer art;
    [Tooltip("中身のティアごとの絵（先頭がティア 1。使わないティアは空）")]
    public Texture2D[] pictures;

    public override float Radius => Size;
    public SweetData Content { get; private set; }
    /// <summary>あと何回で開くか</summary>
    public int Locks { get; private set; }

    private MaterialPropertyBlock mpb;
    private Vector3 board;
    private float shakeStart = -9f;

    public void Setup(SweetData content, int locks, float x, float z)
    {
        Content = content;
        Locks = locks;
        transform.position = new Vector3(x, InputHandler.SurfaceY(z) + Radius, z);
        board = art.transform.localScale;
        Draw();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Boxes.Add(this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        Boxes.Remove(this);
    }

    private void Draw()
    {
        mpb ??= new MaterialPropertyBlock();
        mpb.SetTexture(BaseMap, pictures[Content.tier - 1]);
        mpb.SetVector(BaseMapST, new Vector4(0.5f, 1f, Locks > 1 ? 0.5f : 0f, 0f));
        art.SetPropertyBlock(mpb);
    }

    public static bool IsNear(Vector3 center, float radius, GiftBox box) =>
        (box.transform.position - center).magnitude < radius + Size + Reach;

    /// <summary>合成が起きた。となりの箱を 1 段階ずつ開ける</summary>
    public static void OnMerged(Vector3 center, float radius)
    {
        foreach (var box in Boxes.ToArray())
            if (box.Locks > 0 && IsNear(center, radius, box)) box.StartCoroutine(box.Loosen(center));
    }

    private IEnumerator Loosen(Vector3 from)
    {
        Locks--; // 開くまでの間に、同じ箱が余分に数えられないよう先に減らす
        var fx = UiFx.Instance;
        Camera cam = Camera.main;
        if (fx != null) fx.Stream(fx.FromWorld(from, cam), fx.FromWorld(transform.position, cam));
        shakeStart = Time.time;
        yield return new WaitForSeconds(0.45f);
        if (fx != null) fx.Burst(fx.FromWorld(transform.position, cam), Locks > 0 ? 12 : 20, 520f, 54f);
        if (Locks > 0)
        {
            Draw();
            SoundPlayer.Swap();
            yield break;
        }
        SoundPlayer.OpenBox();
        if (MergeEffect.Instance != null) MergeEffect.Instance.Play(transform.position, Mathf.Max(Radius, Content.radius), Content.tier, cam);
        Zukan.OnMet(Content, true);
        MergeSystem.Instance.Appear(Content, transform.position, Vector3.zero, Mathf.Min(1f, Radius / Content.radius));
        Destroy(gameObject);
    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        // 絵は常に画面と平行に置く。開きかけの間は、ガタガタ揺れる
        float t = Time.time - shakeStart;
        float shake = t < 0.6f ? Mathf.Sin(t * 48f) * 7f * (1f - t / 0.6f) : 0f;
        art.transform.SetPositionAndRotation(transform.position, cam.transform.rotation * Quaternion.Euler(0f, 0f, shake));
        float swell = t < 0.6f ? 0.10f * Mathf.Sin(Mathf.Clamp01(t / 0.6f) * Mathf.PI) : 0f;
        art.transform.localScale = board * (1f + swell);
    }
}
