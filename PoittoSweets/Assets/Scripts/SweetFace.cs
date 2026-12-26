using UnityEngine;

/// <summary>
/// スイーツの表情。顔クアッド（自身）を常にカメラ側の表面に貼り付け、
/// 状態に応じて顔アトラス（2x2）の表示セルを切り替える。
/// マテリアルはインスタンス化せず MaterialPropertyBlock で UV を差し替える。
/// </summary>
public class SweetFace : MonoBehaviour
{
    public enum Expression { Normal, Blink, Surprised, Squint }

    // アトラスのセル位置（UV オフセット）。左上=通常 / 右上=瞬き / 左下=びっくり / 右下=ギュッ
    private static readonly Vector2[] CellOffset =
    {
        new(0f, 0.5f),
        new(0.5f, 0.5f),
        new(0f, 0f),
        new(0.5f, 0f),
    };

    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

    [Tooltip("未設定なら Camera.main を向く（NEXT プレビューなど別カメラ用）")]
    public Camera targetCamera;

    [Header("2D スプライト")]
    [Tooltip("お菓子の絵全体が表情ごとに入ったアトラス（色ちがいは複数）。空なら従来の「顔だけ」クアッド")]
    public Texture2D[] spriteVariants;
    [Tooltip("当たり判定の中心から絵の上端までの高さ（直径比）。背の高いお菓子を NEXT 枠に収めるのに使う")]
    public float spriteTop = SpriteFoot;
    /// <summary>当たり判定の中心から絵の底までの距離（直径比）</summary>
    public const float SpriteFoot = 0.47f;

    [Header("瞬き")]
    public float blinkIntervalMin = 2f;
    public float blinkIntervalMax = 5f;
    public float blinkDuration = 0.12f;

    public float squintDuration = 0.3f;

    public bool IsSprite => spriteVariants != null && spriteVariants.Length > 0;
    public int VariantCount => IsSprite ? spriteVariants.Length : 1;

    /// <summary>絵の傾き（度）と、浮かせる高さ（直径比）。走るねずみの、カタカタした動きに使う</summary>
    [HideInInspector] public float tilt, lift;

    private int variant;
    private bool flip;
    private Renderer rend;
    private MaterialPropertyBlock mpb;
    private Expression current = Expression.Normal;
    private Expression baseExpression = Expression.Normal;
    private float blinkTimer;
    private float squintUntil;
    private float popStart = -9f;
    private Vector3 boardScale;

    private void Awake() => Init();

    private void Start()
    {
        ResetBlinkTimer();
        Apply(Expression.Normal);
    }

    private void Init()
    {
        if (rend == null)
        {
            rend = GetComponent<Renderer>();
            boardScale = transform.localScale;
        }
        mpb ??= new MaterialPropertyBlock();
    }

    /// <summary>色ちがいを選ぶ（NEXT 表示と実際に出るスイーツを一致させるため、選ぶのは Spawner 側）</summary>
    public void SetVariant(int index)
    {
        if (!IsSprite) return;
        variant = Mathf.Abs(index) % spriteVariants.Length;
        Apply(current);
    }

    public void SetSurprised(bool on) => baseExpression = on ? Expression.Surprised : Expression.Normal;

    /// <summary>合成でできた瞬間に、ぷるんと弾む</summary>
    public void Pop() => popStart = Time.time;

    public void Impact() => Impact(squintDuration);
    public void Impact(float seconds) => squintUntil = Time.time + seconds;

    /// <summary>左右を裏返す</summary>
    public void SetFlip(bool on)
    {
        if (flip == on) return;
        flip = on;
        Apply(current);
    }

    private void LateUpdate()
    {
        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null) return;
        Place(cam);

        float pop = (Time.time - popStart) / 0.55f;
        if (pop < 1f)
        {
            float w = Mathf.Sin(pop * Mathf.PI * 3f) * Mathf.Exp(-pop * 3.2f) * 0.30f;
            transform.localScale = Vector3.Scale(boardScale, new Vector3(1f + w, 1f - w * 0.7f, 1f));
        }
        else if (popStart > 0f)
        {
            transform.localScale = boardScale;
            popStart = -9f;
        }

        Expression target;
        if (Time.time < squintUntil)
        {
            target = Expression.Squint;
        }
        else if (baseExpression == Expression.Surprised)
        {
            target = Expression.Surprised;
        }
        else
        {
            blinkTimer -= Time.deltaTime;
            if (blinkTimer <= -blinkDuration) ResetBlinkTimer();
            target = blinkTimer <= 0f ? Expression.Blink : Expression.Normal;
        }

        if (target != current) Apply(target);
    }

    /// <summary>転がりに追従せず、常にカメラ側の表面に位置させる</summary>
    public void Place(Camera cam)
    {
        Transform body = transform.parent;
        if (body == null) return;
        if (IsSprite)
        {
            // 絵は常に画面と平行に置く（端に寄っても歪まない）
            transform.SetPositionAndRotation(body.position + cam.transform.up * (lift * body.lossyScale.y), cam.transform.rotation * Quaternion.Euler(0f, 0f, tilt));
            return;
        }
        float r = body.lossyScale.x * 0.5f;
        Vector3 dir = (cam.transform.position - body.position).normalized;
        transform.position = body.position + dir * (r * 1.02f);
        transform.rotation = Quaternion.LookRotation(-dir);
    }

    private void ResetBlinkTimer() => blinkTimer = Random.Range(blinkIntervalMin, blinkIntervalMax);

    private void Apply(Expression e)
    {
        Init();
        current = e;
        Vector2 off = CellOffset[(int)e];
        rend.GetPropertyBlock(mpb);
        mpb.SetVector(BaseMapST, flip ? new Vector4(-0.5f, 0.5f, off.x + 0.5f, off.y) : new Vector4(0.5f, 0.5f, off.x, off.y));
        if (IsSprite) mpb.SetTexture(BaseMap, spriteVariants[variant]);
        rend.SetPropertyBlock(mpb);
    }

    /// <summary>
    /// エディタ（非 Play）でも顔が正しい位置・セルで表示されるよう、全ての顔を更新する。
    /// ルック確認ショット（BeautyShot）用。
    /// </summary>
    public static void RefreshAll(Camera cam)
    {
        foreach (var f in FindObjectsByType<SweetFace>(FindObjectsSortMode.None))
        {
            f.Init();
            f.Place(f.targetCamera != null ? f.targetCamera : cam);
            f.Apply(Expression.Normal);
        }
    }
}
