using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>遊んでいる間のアイテム（猫の下のボタン）と、プレゼントを開ける画面</summary>
public class ItemBar : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        public Items.Kind kind;
        public GameObject root;
        public TextMeshProUGUI count;
    }

    public SweetSpawner spawner;
    [Tooltip("虹色マカロン（ティア 0 = どのお菓子とも合体する）")]
    public SweetData rainbow;
    public Slot[] buttons;
    [Tooltip("ステージ選択に出す、持っている数")]
    public Slot[] owned;
    [Tooltip("猫パンチの手")]
    public RectTransform paw;

    [Header("プレゼント")]
    public GameObject giftPanel;
    public RectTransform giftCard, giftRays, giftBox, giftPicture;
    [Tooltip("Items.Kind の順")]
    public GameObject[] giftIcons;
    public TextMeshProUGUI giftName, giftText;
    public CatView giftCat;
    [Tooltip("箱が開いてから出すボタン")]
    public GameObject giftOk, giftClose;

    private const int PawTargets = 3;
    private bool punching, waiting;

    private bool CanUse => !punching && !StageFlow.Instance.encore.Busy && !PauseMenu.IsPaused && !GameManager.Instance.IsGameOver && spawner.Current != null;

    private void Start()
    {
        giftPanel.SetActive(false);
        paw.gameObject.SetActive(false);
        Refresh();
    }

    public void Refresh()
    {
        foreach (var b in buttons)
        {
            int n = Items.Count(b.kind);
            b.root.SetActive(StageFlow.Playing && !TimeAttack.On && n > 0);
            b.count.text = $"×{n}";
        }
        foreach (var o in owned) o.count.text = $"×{Items.Count(o.kind)}";
    }

    // ---- 使う ----
    public void UseRainbow()
    {
        if (!CanUse || spawner.Current.Wild || !Items.Use(Items.Kind.Rainbow))
        {
            UiSound.Play(UiSound.Kind.Nope);
            return;
        }
        spawner.Replace(rainbow);
        SoundPlayer.Swap();
        SoundPlayer.Star();
        var fx = UiFx.Instance;
        fx.Burst(fx.FromWorld(spawner.Current.transform.position, Camera.main), 20, 560f, 58f);
        Refresh();
    }

    public void UsePaw()
    {
        if (!CanUse)
        {
            UiSound.Play(UiSound.Kind.Nope);
            return;
        }
        var targets = Near().Take(PawTargets).ToArray();
        if (targets.Length == 0 || !Items.Use(Items.Kind.Paw)) // かたづけるものが無ければ、減らさない
        {
            UiSound.Play(UiSound.Kind.Nope);
            return;
        }
        UiSound.Play(UiSound.Kind.Tap);
        Refresh();
        StartCoroutine(Punch(targets));
    }

    // 発射ラインに近いものから。いま投げたばかりのものは数えない
    private static IEnumerable<SweetController> Near() => SweetController.All
        .Where(s => s.Launched && !s.isMerging && s.TimeSinceLaunch > 0.8f).OrderBy(Front);
    private static float Front(SweetController s) => s.transform.position.z - s.data.radius;

    /// <summary>アイテムを使わずに、手前をかたづける。少なくとも 3 つ、line より手前にあるものは 6 つまで</summary>
    public IEnumerator Tidy(float line) => Punch(Near().Where((s, i) => i < PawTargets || Front(s) < line).Take(PawTargets * 2).ToArray());

    private IEnumerator Punch(SweetController[] targets)
    {
        punching = true;
        var fx = UiFx.Instance;
        Camera cam = Camera.main;
        var cat = StageFlow.Instance.cat;
        if (cat.gameObject.activeSelf)
        {
            cat.Show(CatView.Mood.Happy, 1.6f);
            cat.Hop();
        }
        SoundPlayer.Meow();
        paw.gameObject.SetActive(true);
        Vector2 rest = new(0f, -fx.back.rect.height * 0.5f - paw.rect.height); // 画面の下から伸びてくる
        Vector2 from = rest;
        foreach (var s in targets)
        {
            if (s == null || s.isMerging) continue;
            Vector2 at = Vector2.zero;
            for (float t = 0f; t < 0.16f; t += Time.deltaTime)
            {
                if (s != null) at = fx.FromWorld(s.transform.position, cam);
                float k = t / 0.16f;
                Pose(Vector2.Lerp(from, at, k * k), 1.25f - 0.25f * k);
                yield return null;
            }
            if (s != null && !s.isMerging)
            {
                StartCoroutine(FlyAway(s, at));
                SoundPlayer.Punch();
                fx.Burst(at, 10, 520f, 48f);
            }
            for (float t = 0f; t < 0.10f; t += Time.deltaTime)
            {
                Pose(at, 1f - 0.10f * Mathf.Sin(t / 0.10f * Mathf.PI));
                yield return null;
            }
            from = at + Vector2.down * 120f;
        }
        for (float t = 0f; t < 0.22f; t += Time.deltaTime)
        {
            Pose(Vector2.Lerp(from, rest, t / 0.22f), 1f);
            yield return null;
        }
        paw.gameObject.SetActive(false);
        punching = false;

        void Pose(Vector2 at, float scale)
        {
            paw.localPosition = at;
            paw.localScale = Vector3.one * scale;
            paw.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-at.x * 0.03f, -16f, 16f));
        }
    }

    // はじかれたお菓子は、くるくる回って画面の外へ飛んでいく
    private static IEnumerator FlyAway(SweetController s, Vector2 at)
    {
        var fx = UiFx.Instance;
        var icon = new GameObject("Punched").AddComponent<RawImage>();
        icon.raycastTarget = false;
        StageFlow.SetIcon(icon, s.data);
        var rt = icon.rectTransform;
        rt.SetParent(fx.back, false);
        Vector2 edge = fx.FromWorld(s.transform.position + Camera.main.transform.right * s.data.radius, Camera.main);
        rt.sizeDelta = Vector2.one * ((edge.x - at.x) * 2.1f);
        Destroy(s.gameObject);
        float side = at.x >= 0f ? 1f : -1f;
        var velocity = new Vector2(side * 900f, 1500f);
        for (float t = 0f; t < 0.9f; t += Time.deltaTime)
        {
            velocity.y -= 3800f * Time.deltaTime;
            at += velocity * Time.deltaTime;
            rt.localPosition = at;
            rt.localRotation = Quaternion.Euler(0f, 0f, -side * 620f * t);
            yield return null;
        }
        Destroy(icon.gameObject);
    }

    // ---- もらう ----
    /// <summary>星を 1 つずつメーターに入れ、いっぱいになったらプレゼントを開ける。added = いま増えた数</summary>
    public IEnumerator Fill(StarGauge gauge, int added)
    {
        int shown = Items.Gauge - added; // 前に開けそびれた分があれば、最初からいっぱいになっている
        gauge.Show(shown);
        for (int i = 0; ; i++)
        {
            while (shown >= Items.StarsPerGift)
            {
                yield return new WaitForSeconds(0.35f);
                yield return OpenGift();
                shown -= Items.StarsPerGift;
                gauge.Show(shown);
            }
            if (i >= added) yield break;
            yield return new WaitForSeconds(0.12f);
            yield return gauge.Add(++shown);
        }
    }

    /// <summary>星をためずに、プレゼントを 1 つ開ける（猫と仲良くなったとき）</summary>
    public IEnumerator Present()
    {
        Items.AddStars(Items.StarsPerGift);
        yield return OpenGift();
    }

    private IEnumerator OpenGift()
    {
        Items.Kind kind = Items.OpenGift();
        Refresh();
        spawner.ShowSwaps();
        for (int i = 0; i < giftIcons.Length; i++) giftIcons[i].SetActive(i == (int)kind);
        (giftName.text, giftText.text) = Items.Info[(int)kind];
        giftName.gameObject.SetActive(false);
        giftText.gameObject.SetActive(false);
        giftOk.SetActive(false);
        giftClose.SetActive(false);
        giftPicture.gameObject.SetActive(false);
        giftBox.gameObject.SetActive(true);
        giftPanel.SetActive(true);
        giftCat.Set(StageFlow.Stage != null ? StageFlow.Stage.cat : StageFlow.Current == StageFlow.Partner ? PartnerMode.Cat : 0, CatView.Mood.Want);
        giftCat.Hop();

        // 箱がガタガタ揺れて、開く
        for (float t = 0f; t < 0.9f; t += Time.deltaTime)
        {
            giftCard.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, UiFx.Overshoot(t / 0.32f));
            giftBox.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 46f) * 9f * Mathf.InverseLerp(0.3f, 0.9f, t));
            yield return null;
        }
        giftCard.localScale = Vector3.one;
        giftBox.gameObject.SetActive(false);
        giftPicture.gameObject.SetActive(true);
        giftName.gameObject.SetActive(true);
        giftText.gameObject.SetActive(true);
        giftOk.SetActive(true);
        giftClose.SetActive(true);
        giftCat.Set(giftCat.coat, CatView.Mood.Happy);
        giftCat.Hop();
        SoundPlayer.OpenBox();
        SoundPlayer.Meow();
        UiFx.Instance.Burst(UiFx.Instance.FromUi(giftPicture), 24, 760f, 66f);
        waiting = true;
        for (float t = 0f; waiting; t += Time.deltaTime)
        {
            giftPicture.localScale = Vector3.one * (UiFx.Overshoot(t / 0.4f) * (1f + 0.03f * Mathf.Sin(t * 4f)));
            giftRays.Rotate(0f, 0f, -30f * Time.deltaTime);
            yield return null;
        }
        giftPanel.SetActive(false);
    }

    public void GiftOk() => waiting = false;
}
