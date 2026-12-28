using UnityEngine;

/// <summary>合成したときのキラキラ。星と光の粒がはじけ、光の輪が一瞬広がる。大きいお菓子ほど派手になる。</summary>
public class MergeEffect : MonoBehaviour
{
    public static MergeEffect Instance { get; private set; }

    public ParticleSystem stars;
    public ParticleSystem glows;
    public ParticleSystem flash;
    [Tooltip("お菓子の後ろで回る光の筋")]
    public ParticleSystem rays;
    [Tooltip("お店の中をただようもの: うみべの あわ、さくらの 花びら、もりの 葉っぱ、ゆきの 結晶、ショコラの ハート")]
    public ParticleSystem bubbles, petals, leaves, snows, hearts;

    private static readonly Color[] Palette =
    {
        new(1f, 0.93f, 0.62f), new(1f, 0.74f, 0.78f), new(1f, 0.98f, 0.93f), new(0.76f, 0.94f, 0.80f),
    };

    private float shake;      // 残りの揺れの強さ
    private float nextTwinkle;
    private Transform cam;
    private Vector3 camHome;

    private void Awake()
    {
        Instance = this;
        cam = Camera.main.transform;
        camHome = cam.localPosition;
    }

    private void LateUpdate()
    {
        // 大きいお菓子ができたときの、軽い揺れ
        if (shake > 0f)
        {
            shake = Mathf.Max(0f, shake - Time.deltaTime * 0.22f);
            cam.localPosition = camHome + cam.up * (Mathf.Sin(Time.time * 55f) * shake) + cam.right * (Mathf.Sin(Time.time * 43f) * shake * 0.6f);
        }
        // お店の中で、ときどき小さく光る
        if (Time.time > nextTwinkle)
        {
            nextTwinkle = Time.time + Random.Range(0.12f, 0.38f);
            Shops.Air air = Shops.All[Shops.Current].air;
            Drift(air);
            if (Valentine.On && StageFlow.Current == StageFlow.Title && air != Shops.Air.Heart) Drift(Shops.Air.Heart);
            var at = new Vector3(Random.Range(-3.4f, 3.4f), Random.Range(0.2f, 4.6f), 8.8f);
            Emit(Random.value < 0.6f ? stars : glows, at, Vector3.up * 0.25f, Random.Range(0.8f, 1.5f), Random.Range(0.14f, 0.34f));
        }
    }

    // お店ごとに、花びら・あわ・星が、奥のほうをゆっくりただよう。遊びのじゃまにならないよう、少しだけ
    private void Drift(Shops.Air air)
    {
        if (air == Shops.Air.Petal || (air == Shops.Air.Leaf && Random.value < 0.45f))
            (air == Shops.Air.Leaf ? leaves : petals).Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(Random.Range(-4.6f, 3.4f), Random.Range(3.6f, 5.6f), Random.Range(6.5f, 8.8f)),
                velocity = new Vector3(Random.Range(0.25f, 0.7f), Random.Range(-0.85f, -0.5f), 0f),
                startLifetime = Random.Range(4.5f, 6.5f), startSize = Random.Range(0.16f, 0.30f), startColor = Color.white,
                rotation = Random.Range(0f, 360f), angularVelocity = Random.Range(-110f, 110f),
            }, 1);
        else if (air == Shops.Air.Snow)
            snows.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(Random.Range(-4.2f, 3.8f), Random.Range(3.8f, 5.6f), Random.Range(6.5f, 8.8f)),
                velocity = new Vector3(Random.Range(-0.05f, 0.3f), Random.Range(-0.75f, -0.4f), 0f),
                startLifetime = Random.Range(5f, 7f), startSize = Random.value < 0.35f ? Random.Range(0.24f, 0.34f) : Random.Range(0.10f, 0.18f), startColor = Color.white,
                rotation = Random.Range(0f, 360f), angularVelocity = Random.Range(-45f, 45f),
            }, 1);
        else if (air == Shops.Air.Heart && Random.value < 0.75f)
            hearts.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(Random.Range(-4.2f, 3.8f), Random.Range(3.6f, 5.6f), Random.Range(6.5f, 8.8f)),
                velocity = new Vector3(Random.Range(-0.1f, 0.35f), Random.Range(-0.7f, -0.4f), 0f),
                startLifetime = Random.Range(5f, 7f), startSize = Random.value < 0.35f ? Random.Range(0.30f, 0.42f) : Random.Range(0.15f, 0.25f), startColor = Color.white,
                rotation = Random.Range(-26f, 26f), angularVelocity = Random.Range(-16f, 16f),
            }, 1);
        else if (air == Shops.Air.Bubble && Random.value < 0.5f)
            bubbles.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(Random.Range(-3.8f, 3.8f), Random.Range(-0.6f, 1.6f), Random.Range(7.5f, 8.8f)),
                velocity = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.45f, 0.8f), 0f),
                startLifetime = Random.Range(3.5f, 5.5f), startSize = Random.Range(0.14f, 0.40f), startColor = new Color(1f, 1f, 1f, 0.85f),
            }, 1);
        else if (air == Shops.Air.Star)
            Emit(stars, new Vector3(Random.Range(-3.6f, 3.6f), Random.Range(2.2f, 5.4f), 8.8f), Vector3.down * 0.35f, Random.Range(1.6f, 2.6f), Random.Range(0.16f, 0.36f));
    }

    /// <summary>投げたお菓子の後ろに残る光</summary>
    public void Trail(Vector3 at, float radius, Camera view)
    {
        Vector3 off = (view.transform.right * Random.Range(-0.6f, 0.6f) + view.transform.up * Random.Range(-0.6f, 0.6f)) * radius;
        Emit(Random.value < 0.4f ? stars : glows, at + off, off * 0.4f, Random.Range(0.3f, 0.6f), Random.Range(0.10f, 0.24f));
    }

    /// <summary>center = できあがるお菓子の中心、radius = その半径</summary>
    public void Play(Vector3 center, float radius, int tier, Camera cam)
    {
        Vector3 right = cam.transform.right, up = cam.transform.up;
        Vector3 front = -cam.transform.forward * 0.3f; // お菓子の絵（中心を通る板）より手前に出す
        Vector3 origin = center + front;

        flash.Emit(new ParticleSystem.EmitParams
        {
            position = origin, velocity = Vector3.zero, startLifetime = 0.45f, startSize = radius * 4.2f, startColor = new Color(1f, 0.95f, 0.85f, 0.9f),
        }, 1);

        // 光の筋は、お菓子より奥で回す
        for (int i = 0; i < (tier >= 5 ? 2 : 1); i++)
            rays.Emit(new ParticleSystem.EmitParams
            {
                position = center, velocity = Vector3.zero, startLifetime = 0.7f + tier * 0.06f, startSize = radius * (5.5f - i * 1.5f) + 0.6f,
                startColor = i == 0 ? new Color(1f, 0.80f, 0.30f, 0.85f) : new Color(1f, 0.55f, 0.66f, 0.8f),
                rotation = Random.Range(0f, 360f), angularVelocity = i == 0 ? 70f : -90f,
            }, 1);
        if (tier >= 5) shake = Mathf.Max(shake, 0.02f + 0.008f * (tier - 5));

        float spread = Mathf.Min(radius, 0.7f); // 大きいケーキでも画面の外まで飛ばさない
        int count = 14 + tier * 3;
        for (int i = 0; i < count; i++)
        {
            // 画面上で全方向に均等に散らし、少しだけばらつかせる
            float a = (i + Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
            Vector3 dir = right * Mathf.Cos(a) + up * Mathf.Sin(a);
            Emit(stars, origin + dir * (radius * 0.75f), dir * (spread * Random.Range(2.0f, 3.2f)) + up * 0.6f,
                Random.Range(0.6f, 1.05f), Random.Range(0.22f, 0.42f) * Mathf.Sqrt(radius / 0.4f));
            dir = Quaternion.AngleAxis(Random.Range(5f, 25f), cam.transform.forward) * dir;
            Emit(glows, origin + dir * (radius * 0.6f), dir * (spread * Random.Range(1.4f, 3.8f)) + up * 0.5f,
                Random.Range(0.4f, 0.8f), Random.Range(0.08f, 0.16f) * Mathf.Sqrt(radius / 0.4f));
        }
    }

    private static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float life, float size)
    {
        ps.Emit(new ParticleSystem.EmitParams
        {
            position = pos, velocity = vel, startLifetime = life, startSize = size,
            startColor = Palette[Random.Range(0, Palette.Length)],
            rotation = Random.Range(-25f, 25f), angularVelocity = Random.Range(-90f, 90f),
        }, 1);
    }
}
