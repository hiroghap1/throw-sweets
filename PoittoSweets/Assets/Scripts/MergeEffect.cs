using UnityEngine;

/// <summary>合成したときのキラキラ。星と光の粒がはじけ、光の輪が一瞬広がる。大きいお菓子ほど派手になる。</summary>
public class MergeEffect : MonoBehaviour
{
    public static MergeEffect Instance { get; private set; }

    public ParticleSystem stars;
    public ParticleSystem glows;
    public ParticleSystem flash;

    private static readonly Color[] Palette =
    {
        new(1f, 0.93f, 0.62f), new(1f, 0.74f, 0.78f), new(1f, 0.98f, 0.93f), new(0.76f, 0.94f, 0.80f),
    };

    private void Awake() => Instance = this;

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

        float spread = Mathf.Min(radius, 0.7f); // 大きいケーキでも画面の外まで飛ばさない
        int count = 9 + tier * 2;
        for (int i = 0; i < count; i++)
        {
            // 画面上で全方向に均等に散らし、少しだけばらつかせる
            float a = (i + Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
            Vector3 dir = right * Mathf.Cos(a) + up * Mathf.Sin(a);
            Emit(stars, origin + dir * (radius * 0.75f), dir * (spread * Random.Range(2.0f, 3.2f)) + up * 0.6f,
                Random.Range(0.55f, 0.85f), Random.Range(0.20f, 0.34f) * Mathf.Sqrt(radius / 0.4f));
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
