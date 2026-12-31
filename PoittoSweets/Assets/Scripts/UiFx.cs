using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD の上に出すお祝いの演出（キラキラ、光の筋、紙ふぶき、ほめ言葉）。絵は使い回して増やさない。</summary>
public class UiFx : MonoBehaviour
{
    public static UiFx Instance { get; private set; }

    [Tooltip("キラキラを置く場所")]
    public RectTransform back;
    [Tooltip("届けるお菓子とほめ言葉を置く場所（キラキラより手前）")]
    public RectTransform front;
    public Sprite sparkle, heart, paper, star, rays;
    public TextMeshProUGUI praise;

    private static readonly Color[] Palette =
    {
        new(1f, 0.86f, 0.38f), new(1f, 0.55f, 0.66f), new(1f, 0.97f, 0.88f), new(0.55f, 0.85f, 0.68f), new(0.62f, 0.78f, 1f), new(0.80f, 0.66f, 0.98f),
    };
    public static readonly string[] Praises = { "いいね！", "すごい！", "最高！", "天才！" };

    private class Bit
    {
        public Image image;
        public Vector2 velocity, pull;
        public float age, life, size, spin, gravity, sway;
        public bool flutter;
    }

    private const int MaxBits = 160;
    private readonly List<Bit> live = new();
    private readonly Stack<Bit> spare = new();
    private Coroutine praising;

    private void Awake()
    {
        Instance = this;
        praise.gameObject.SetActive(false);
    }

    /// <summary>ゲーム内の場所を、HUD 上の位置にする。HUD は画面全体を覆うので、画面内の割合から出せる</summary>
    public Vector2 FromWorld(Vector3 world, Camera cam) =>
        Vector2.Scale((Vector2)cam.WorldToViewportPoint(world) - Vector2.one * 0.5f, back.rect.size);

    public Vector2 FromUi(RectTransform target) => back.InverseTransformPoint(target.TransformPoint(target.rect.center));

    private Bit Spawn(Sprite sprite, Vector2 at, Vector2 velocity, float size, float life)
    {
        if (live.Count >= MaxBits) return null;
        Bit b;
        if (spare.Count > 0) b = spare.Pop();
        else
        {
            b = new Bit { image = new GameObject("Bit").AddComponent<Image>() };
            b.image.raycastTarget = false;
            b.image.rectTransform.SetParent(back, false);
        }
        b.image.gameObject.SetActive(true);
        b.image.sprite = sprite;
        b.image.color = sprite == star ? Color.white : Palette[Random.Range(0, Palette.Length)]; // 星は色つきの絵なので、そのまま
        b.image.rectTransform.localPosition = at;
        b.image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        b.velocity = velocity;
        b.pull = Vector2.zero;
        b.age = 0f;
        b.life = life;
        b.size = size;
        b.spin = Random.Range(-160f, 160f);
        b.gravity = 0f;
        b.sway = 0f;
        b.flutter = false;
        b.image.rectTransform.sizeDelta = Vector2.zero;
        live.Add(b);
        return b;
    }

    /// <summary>四方へはじける</summary>
    public void Burst(Vector2 at, int count, float speed, float size)
    {
        for (int i = 0; i < count; i++)
        {
            float a = (i + Random.Range(-0.35f, 0.35f)) / count * Mathf.PI * 2f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Sprite s = (i % 4) switch { 0 => star, 2 => heart, _ => sparkle };
            var b = Spawn(s, at + dir * 20f, dir * (speed * Random.Range(0.55f, 1.15f)), size * Random.Range(0.6f, 1.2f), Random.Range(0.5f, 0.9f));
            if (b == null) return;
            b.gravity = speed * 0.9f;
        }
    }

    /// <summary>なでた所から、ふわっとのぼるハート</summary>
    public void Love(Vector2 at, int count, float size)
    {
        for (int i = 0; i < count; i++)
        {
            float side = count == 1 ? Random.Range(-0.5f, 0.5f) : Mathf.Lerp(-1f, 1f, i / (count - 1f)) + Random.Range(-0.15f, 0.15f);
            var b = Spawn(heart, at + new Vector2(side * 46f, Random.Range(0f, 26f)), new Vector2(side * 190f, Random.Range(300f, 420f)), size * Random.Range(0.85f, 1.25f), Random.Range(0.8f, 1.15f));
            if (b == null) return;
            b.spin = Random.Range(-40f, 40f);
            b.image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-22f, 22f));
            b.image.color = Color.Lerp(new Color(1f, 0.42f, 0.55f), new Color(1f, 0.68f, 0.76f), Random.value);
        }
    }

    /// <summary>飛んでいくお菓子の後ろに残る光</summary>
    public void Trail(Vector2 at, float size)
    {
        for (int i = 0; i < 2; i++)
            Spawn(i == 0 ? sparkle : star, at + Random.insideUnitCircle * (size * 0.35f), Random.insideUnitCircle * 60f, size * Random.Range(0.18f, 0.38f), Random.Range(0.35f, 0.65f));
    }

    /// <summary>from から to へ、弧を描いて流れる光（入れ替え）</summary>
    public void Stream(Vector2 from, Vector2 to)
    {
        Vector2 side = Vector2.Perpendicular(to - from) * 0.55f;
        for (int i = 0; i < 16; i++)
        {
            const float life = 0.55f;
            // 減速（Update の 1.3）を見込んで、消えるころに届く速さにする
            var b = Spawn(i % 3 == 0 ? star : sparkle, from + Random.insideUnitCircle * 45f, (to - from) * Random.Range(1.6f, 2.7f) + side, Random.Range(34f, 64f), life);
            if (b == null) return;
            b.pull = -side * (2.6f / life);
        }
    }

    /// <summary>左右のクラッカーと、上から降る紙ふぶき</summary>
    public IEnumerator Confetti(float seconds)
    {
        Vector2 half = back.rect.size * 0.5f;
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 26; i++)
            {
                float a = Random.Range(52f, 88f) * Mathf.Deg2Rad;
                Paper(new Vector2(side * half.x, -half.y * 0.35f), new Vector2(-side * Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(900f, 2100f), 1500f);
            }
        for (float t = 0f; t < seconds; t += 0.05f)
        {
            Paper(new Vector2(Random.Range(-half.x, half.x), half.y + 30f), new Vector2(Random.Range(-60f, 60f), Random.Range(-420f, -260f)), 60f);
            yield return new WaitForSeconds(0.05f);
        }
    }

    private void Paper(Vector2 at, Vector2 velocity, float gravity)
    {
        float r = Random.value;
        var b = Spawn(r < 0.7f ? paper : r < 0.85f ? heart : star, at, velocity, Random.Range(22f, 40f), Random.Range(2.4f, 3.4f));
        if (b == null) return;
        b.gravity = gravity;
        b.sway = Random.Range(60f, 140f);
        b.flutter = r < 0.7f;
        b.spin *= 1.6f;
    }

    /// <summary>続けて合成したときのほめ言葉。combo = 何回目か（2 回目から出す）</summary>
    public void Praise(int combo, Vector2 at)
    {
        if (combo < 2) return;
        int level = Mathf.Min(combo - 2, Praises.Length - 1);
        Vector2 half = back.rect.size * 0.5f;
        at.x = Mathf.Clamp(at.x, -half.x + 280f, half.x - 280f); // 画面の外へはみ出さず、上のカードにも重ねない
        at.y = Mathf.Min(at.y, half.y - (TimeAttack.Talking ? 700f : 430f));
        if (praising != null) StopCoroutine(praising);
        praising = StartCoroutine(ShowPraise(Praises[level], level, at));
        Burst(at, 8 + level * 5, 420f + level * 90f, 52f + level * 8f);
    }

    /// <summary>とくべつな出来事のことば。ほめ言葉より長く出す</summary>
    public void Shout(string text, Vector2 at, float seconds)
    {
        if (praising != null) StopCoroutine(praising);
        praising = StartCoroutine(ShowPraise(text, 1, at, seconds));
    }

    private IEnumerator ShowPraise(string text, int level, Vector2 at, float seconds = 0.95f)
    {
        praise.gameObject.SetActive(true);
        praise.text = text;
        praise.lineSpacing = -28f;
        praise.color = level switch { 0 => new Color(1f, 0.95f, 0.80f), 1 => new Color(1f, 0.84f, 0.45f), 2 => new Color(1f, 0.66f, 0.74f), _ => new Color(0.72f, 0.95f, 0.80f) };
        var rt = praise.rectTransform;
        float full = 1f + level * 0.14f;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float grow = t < 0.22f ? Overshoot(t / 0.22f) : 1f;
            rt.localScale = Vector3.one * (full * grow);
            rt.localPosition = at + Vector2.up * (60f + 90f * 0.95f * t / seconds);
            rt.localRotation = Quaternion.Euler(0f, 0f, 6f * Mathf.Sin(t * 14f) * Mathf.Exp(-t * 4f));
            praise.alpha = Mathf.Clamp01((seconds - t) / 0.25f);
            yield return null;
        }
        praise.gameObject.SetActive(false);
    }

    /// <summary>0→1。少し行き過ぎてから戻る</summary>
    public static float Overshoot(float k)
    {
        k = Mathf.Clamp01(k) - 1f;
        return 1f + 2.7f * k * k * k + 1.7f * k * k;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            Bit b = live[i];
            b.age += dt;
            float k = b.age / b.life;
            if (k >= 1f)
            {
                b.image.gameObject.SetActive(false);
                spare.Push(b);
                live.RemoveAt(i);
                continue;
            }
            b.velocity.y -= b.gravity * dt;
            b.velocity += b.pull * dt;
            b.velocity *= Mathf.Exp(-1.3f * dt);
            var rt = b.image.rectTransform;
            rt.localPosition += (Vector3)(b.velocity * dt) + Vector3.right * (b.sway * Mathf.Sin(b.age * 5f + b.spin) * dt);
            rt.Rotate(0f, 0f, b.spin * dt);
            float size = b.flutter ? b.size : b.size * Mathf.Min(1f, k * 8f) * (1f - k * k);
            rt.sizeDelta = new Vector2(size, b.flutter ? size * Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(b.age * 7f + b.spin))) : size);
            Color c = b.image.color;
            c.a = Mathf.Clamp01((1f - k) * 4f);
            b.image.color = c;
        }
    }
}
