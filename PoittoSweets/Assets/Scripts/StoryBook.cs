using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// お話を読む画面。絵本のように、上の絵の中で猫たちが動き、下のことばをタップで読み進める。
/// 最後まで読むと「おしまい」と次のお知らせを出し、読んだことを記録する。× でいつでも閉じられる。
/// </summary>
public class StoryBook : MonoBehaviour
{
    public GameObject panel;
    public RectTransform card;
    public TextMeshProUGUI title;

    [Header("絵")]
    public RawImage picture;
    [Tooltip("猫やお菓子を置く場所。絵の下の端の中央が原点")]
    public RectTransform stage;
    [Tooltip("猫ごとの置き場所（Stages.CatNames の順）")]
    public RectTransform[] seats;
    public CatView[] cats;
    public RectTransform propSeat;
    public RawImage prop;
    public Texture2D mouse, plate, choco, box;
    [Tooltip("窓の外から顔を出す子猫。親は、窓の形に切り取るわく")]
    public CatView visitor;
    [Tooltip("あかりが消えているときの、暗いおおい")]
    public Image veil;
    [Tooltip("雨つぶ")]
    public RectTransform[] drops;
    public RectTransform shootingStar;

    [Header("ことば")]
    public Image caption;
    public Sprite tellerTile, catTile;
    public GameObject nameRoot;
    public Image nameTag;
    public Sprite[] nameTags;
    public Sprite cocoaTag;
    public TextMeshProUGUI nameText, text;
    public Image[] dots;
    public RectTransform arrow;
    public StoryShelf shelf;

    /// <summary>いまのページ。-1 = 表紙、ページの数と同じ = おしまい</summary>
    public int Page { get; private set; }
    public int Index { get; private set; }

    /// <summary>置き場所の中身を組んだときの、1 辺の長さ</summary>
    public const float Base = 300f;
    private const float Floor = 34f; // 絵の下の端から、足もとまで
    private const float LettersPerSecond = 26f;

    private Stories.Story story;
    private Stories.Page now;
    private readonly float[] x = new float[4], wantX = new float[4], size = new float[4], wantSize = new float[4], since = new float[4]; // 猫 3 びきと、prop
    private readonly bool[] on = new bool[4];
    private float pageTime, letters;
    private int shownProp;
    private bool landed;
    private float peek; // 0 = かくれている 〜 1 = 顔を出している
    /// <summary>子猫が顔を出している（自動テスト用）</summary>
    public bool Peeking => peek > 0.9f && visitor.gameObject.activeInHierarchy;
    private Coroutine acting;
    private GameObject behind; // 読んでいる間かくしておく、後ろのカード

    private bool AtEnd => Page >= story.pages.Length;
    public bool Typing => text.maxVisibleCharacters < text.textInfo.characterCount;

    private void Awake() => panel.SetActive(false);

    public void Read(int index)
    {
        Index = index;
        story = Stories.All[index];
        title.text = Stories.Of(story.cat);
        picture.texture = Stories.Picture(story);
        Color tint = Tint(story.scene);
        foreach (CatView c in cats) c.art.color = tint;
        visitor.art.color = tint;
        visitor.transform.parent.gameObject.SetActive(Array.Exists(story.pages, p => p.peek));
        peek = 0f;
        Peek();
        prop.color = tint;
        for (int i = 0; i < 4; i++) on[i] = false;
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].gameObject.SetActive(i < story.pages.Length);
            dots[i].rectTransform.anchoredPosition = new Vector2((i - (story.pages.Length - 1) * 0.5f) * 40f, dots[i].rectTransform.anchoredPosition.y);
        }
        bool wet = story.scene == "Street";
        foreach (RectTransform d in drops)
        {
            d.gameObject.SetActive(wet);
            d.anchoredPosition = new Vector2(UnityEngine.Random.Range(-420f, 420f), UnityEngine.Random.Range(0f, 640f));
        }
        shootingStar.gameObject.SetActive(false);
        veil.color = Color.clear;
        if (story.pages[0].dark) veil.color = Dark;
        RectTransform under = shelf.panel.activeSelf ? shelf.card : ChocoBox.Instance.panel.activeSelf ? ChocoBox.Instance.card : StageFlow.Instance.resultPanel.activeSelf ? StageFlow.Instance.resultCard : null;
        behind = under != null ? under.gameObject : null;
        if (behind != null) behind.SetActive(false);
        panel.SetActive(true);
        Page = -1;
        Turn();
        StartCoroutine(StageFlow.PopIn(card));
    }

    // 猫の絵を、場面の明るさになじませる（generate_story_pictures.py の TINT と同じ）
    private static Color Tint(string scene) => scene switch
    {
        "Street" => new Color(0.86f, 0.86f, 1f),
        "KitchenNight" => new Color(0.80f, 0.80f, 0.98f),
        "HillNight" => new Color(0.84f, 0.88f, 1f),
        "KitchenEvening" => new Color(1f, 0.93f, 0.90f),
        "KitchenHeart" => new Color(1f, 0.94f, 0.92f),
        "HillEvening" => new Color(1f, 0.92f, 0.87f),
        _ => Color.white,
    };

    private static readonly Color Dark = new(0.07f, 0.04f, 0.24f, 0.90f);

    /// <summary>絵やことばを押した。文字が出ている途中なら全部出し、そうでなければ次へ</summary>
    public void Tap()
    {
        if (pageTime < 0.15f) return;
        if (Typing)
        {
            letters = 999f;
            return;
        }
        if (AtEnd)
        {
            UiSound.Play(UiSound.Kind.Back);
            Close();
            return;
        }
        Page++;
        Turn();
    }

    public void Close()
    {
        StopAllCoroutines();
        shootingStar.gameObject.SetActive(false);
        picture.texture = null;
        panel.SetActive(false);
        if (behind != null) behind.SetActive(true);
        if (shelf.panel.activeSelf) shelf.Refresh(Index);
        else if (AtEnd && Stories.Asking && Stories.IsNew(Stories.Final)) shelf.Open(); // 最後のお話が開いた
    }

    private void Turn()
    {
        pageTime = letters = 0f;
        landed = false;
        bool cover = Page < 0, end = AtEnd;
        now = cover ? new Stories.Page(Stories.Teller, story.cat == Stories.Everyone ? "0w 1w 2w" : $"{story.cat}w", $"{Stories.Heading(Index)}\n<size=120%>{story.name}</size>") { dark = story.pages[0].dark }
            : end ? new Stories.Page(Stories.Teller, Cheerful(story.pages[^1].cast), "") : story.pages[Page];
        if (end)
        {
            Stories.SetRead(Index);
            now = new Stories.Page(Stories.Teller, now.cast, $"<size=120%>{Stories.End}</size>\n{EndNote()}") { peek = story.pages[^1].peek };
        }
        text.text = now.text;
        text.maxVisibleCharacters = 0;
        text.ForceMeshUpdate();
        bool cat = now.who is >= 0 and not Stories.Everyone, voice = now.who >= 0;
        caption.sprite = voice ? catTile : tellerTile;
        nameRoot.SetActive(cat);
        if (cat)
        {
            bool cocoa = now.who == Stories.Cocoa;
            nameTag.sprite = cocoa ? cocoaTag : nameTags[now.who];
            nameText.text = cocoa ? Stories.CocoaName : Stages.CatNames[now.who];
        }
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].color = i <= Page ? new Color(0.96f, 0.49f, 0.56f) : new Color(0.93f, 0.80f, 0.76f);
            dots[i].rectTransform.localScale = Vector3.one * (i == Page ? 1.35f : 1f);
        }
        Place();
        if (voice)
        {
            SoundPlayer.Meow(now.who switch { Stories.Milk => 1.10f, Stories.Caramel => 0.93f, Stories.Cookie => 1.01f, Stories.Cocoa => 1.24f, _ => 0f });
            for (int i = 0; i < cats.Length; i++)
                if (now.who == i || now.who == Stories.Everyone) cats[i].Hop();
            if (now.who == Stories.Cocoa) visitor.Hop();
        }
        if (now.peek) visitor.mood = now.who == Stories.Teller && !end ? CatView.Mood.Wait : now.who == Stories.Cocoa ? CatView.Mood.Want : CatView.Mood.Happy;
        else SoundPlayer.Story(SoundPlayer.StorySound.Page);
        if (acting != null) StopCoroutine(acting);
        acting = StartCoroutine(Perform());
        if (!end) return;
        SoundPlayer.Star();
        foreach (CatView c in cats) c.Hop();
        UiFx.Instance.Burst(UiFx.Instance.FromUi(picture.rectTransform), 22, 860f, 60f);
    }

    private static string Cheerful(string cast)
    {
        var sb = new System.Text.StringBuilder();
        foreach (string c in cast.Split(' '))
            if (c != "*") sb.Append(sb.Length > 0 ? " " : "").Append(c[0]).Append('h');
        return sb.ToString();
    }

    private string EndNote()
    {
        const int last = Stories.Final;
        if (Index == Stories.Secret) return Stories.SecretBye;
        if (Index == last) return Stories.Bye;
        if (Stories.IsNew(last)) return Stories.Last;
        bool more = Index + 1 < last && Stories.All[Index + 1].cat == story.cat;
        return !more ? Stories.Others : Stories.IsOpen(Index + 1) ? Stories.Next : Stories.Later;
    }

    // だれがどこに立つか。いる人はすべって動き、来た人は弾んで出てくる
    private void Place()
    {
        string[] row = now.cast.Split(' ');
        var was = (bool[])on.Clone();
        for (int i = 0; i < 4; i++) on[i] = false;
        bool swap = now.prop != shownProp;
        for (int k = 0; k < row.Length; k++)
        {
            bool thing = row[k] == "*";
            int i = thing ? 3 : row[k][0] - '0';
            on[i] = true;
            wantX[i] = (k - (row.Length - 1) * 0.5f) * (row.Length == 2 ? 316f : 222f);
            wantSize[i] = thing ? now.size : row.Length switch { 1 => 372f, 2 => 336f, _ => 286f };
            if (!thing) cats[i].mood = Mood(row[k][1]);
            if (was[i] && !(thing && swap)) continue;
            x[i] = wantX[i];
            size[i] = wantSize[i];
            since[i] = 0f;
        }
        if (on[3] && (swap || !was[3])) ShowProp(now.prop);
        shownProp = on[3] ? now.prop : 0;
        for (int i = 0; i < 4; i++) (i < 3 ? seats[i] : propSeat).gameObject.SetActive(on[i]);
        for (int i = 0; i < 3; i++)
            if (on[i]) cats[i].Set(i, cats[i].mood);
        if (row.Length == 3) seats[row[1][0] - '0'].SetAsLastSibling(); // まん中は手前
        Move();
    }

    private static CatView.Mood Mood(char c) => c switch
    {
        'b' => CatView.Mood.Blink, 'h' => CatView.Mood.Happy, 'e' => CatView.Mood.Eat, 's' => CatView.Mood.Sad, 'a' => CatView.Mood.Want, _ => CatView.Mood.Wait,
    };

    private void ShowProp(int id)
    {
        switch (id)
        {
            case Stories.Mouse: prop.texture = mouse; break;
            case Stories.Plate:
                prop.texture = plate;
                prop.uvRect = new Rect(0f, 0f, 1f, 1f);
                break;
            case Stories.Choco or Stories.Box:
                prop.texture = id == Stories.Choco ? choco : box;
                prop.uvRect = new Rect(0f, 0f, 1f, 1f);
                break;
            case Stories.Rainbow: StageFlow.SetIcon(prop, StageFlow.Instance.items.rainbow); break;
            default: StageFlow.SetIcon(prop, MergeSystem.Instance.tiers[id - 1]); break;
        }
    }

    private IEnumerator Perform()
    {
        var fx = UiFx.Instance;
        switch (now.fx)
        {
            case Stories.Fx.Ding: SoundPlayer.Story(SoundPlayer.StorySound.Ding); break;
            case Stories.Fx.Suzu: SoundPlayer.Story(SoundPlayer.StorySound.Suzu); break;
            case Stories.Fx.Growl:
                yield return new WaitForSeconds(0.35f);
                SoundPlayer.Story(SoundPlayer.StorySound.Growl);
                break;
            case Stories.Fx.Hops:
                for (int n = 0; n < 3; n++)
                {
                    foreach (CatView c in cats) c.Hop();
                    yield return new WaitForSeconds(0.72f);
                }
                break;
            case Stories.Fx.Love:
                yield return new WaitForSeconds(0.25f);
                for (int i = 0; i < 3; i++)
                    if (on[i]) fx.Love(fx.FromUi(seats[i]) + Vector2.up * (size[i] * 0.4f), 5, 62f);
                break;
            case Stories.Fx.Lights:
                SoundPlayer.Clear();
                fx.Burst(fx.FromUi(picture.rectTransform), 30, 1000f, 66f);
                StartCoroutine(fx.Confetti(2.4f));
                break;
            case Stories.Fx.Shooting:
                yield return new WaitForSeconds(0.3f);
                yield return Shoot(new Vector2(250f, 560f), new Vector2(-230f, 400f));
                yield return new WaitForSeconds(0.35f);
                yield return Shoot(new Vector2(60f, 580f), new Vector2(-330f, 440f));
                break;
        }
        if (now.act == Stories.Act.Wind) SoundPlayer.Story(SoundPlayer.StorySound.Wind);
        if (now.act == Stories.Act.Run) SoundPlayer.Squeak();
    }

    private IEnumerator Shoot(Vector2 from, Vector2 to)
    {
        SoundPlayer.Story(SoundPlayer.StorySound.Shooting);
        shootingStar.gameObject.SetActive(true);
        var image = shootingStar.GetComponent<Graphic>();
        // 絵は左の端が星の頭で、右へ尾がのびる
        shootingStar.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(from.y - to.y, from.x - to.x) * Mathf.Rad2Deg);
        const float time = 0.75f;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = t / time;
            shootingStar.anchoredPosition = Vector2.Lerp(from, to, k * (2f - k));
            shootingStar.localScale = new Vector3(Mathf.Sin(k * Mathf.PI) * 1.2f, 1f, 1f);
            image.color = new Color(1f, 0.97f, 0.82f, Mathf.Clamp01((1f - k) * 3f));
            yield return null;
        }
        shootingStar.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!panel.activeSelf) return;
        float dt = Time.deltaTime;
        pageTime += dt;
        letters += dt * LettersPerSecond;
        text.maxVisibleCharacters = Mathf.Min(Mathf.FloorToInt(letters), text.textInfo.characterCount);
        bool typing = Typing;
        if (arrow.gameObject.activeSelf == typing) arrow.gameObject.SetActive(!typing);
        arrow.localScale = new Vector3(1f, 1f, 1f) * (1f + 0.12f * Mathf.Sin(Time.time * 6f));
        veil.color = Color.Lerp(veil.color, now.dark ? Dark : new Color(Dark.r, Dark.g, Dark.b, 0f), 1f - Mathf.Exp(-dt * 9f));
        for (int i = 0; i < 4; i++)
        {
            since[i] += dt;
            float k = 1f - Mathf.Exp(-dt * 9f);
            x[i] = Mathf.Lerp(x[i], wantX[i], k);
            size[i] = Mathf.Lerp(size[i], wantSize[i], k);
        }
        Move();
        if (visitor.gameObject.activeInHierarchy)
        {
            peek = Mathf.MoveTowards(peek, now.peek ? 1f : 0f, dt / 0.9f);
            Peek();
        }
        if (!drops[0].gameObject.activeSelf) return;
        SoundPlayer.Rain();
        foreach (RectTransform d in drops)
        {
            Vector2 at = d.anchoredPosition + new Vector2(-130f, -1150f) * (dt * d.localScale.y);
            if (at.y < -30f) at = new Vector2(UnityEngine.Random.Range(-330f, 470f), 640f + UnityEngine.Random.Range(0f, 90f));
            d.anchoredPosition = at;
        }
    }

    // 窓の下から、耳を見せて、少し止まって、顔を出す
    private void Peek()
    {
        float k = peek < 0.35f ? 0.36f * UiFx.Overshoot(peek / 0.35f) : Mathf.Lerp(0.36f, 1f, UiFx.Overshoot(Mathf.Clamp01((peek - 0.6f) / 0.4f)));
        var rt = (RectTransform)visitor.transform;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, Mathf.LerpUnclamped(-rt.rect.height, -rt.rect.height * 0.36f, peek <= 0f ? 0f : k));
    }

    private void Move()
    {
        for (int i = 0; i < 3; i++)
        {
            if (!on[i]) continue;
            Seat(seats[i], x[i], Floor, size[i], UiFx.Overshoot(since[i] / 0.35f));
        }
        if (!on[3]) return;
        Vector2 at = new(x[3], Floor + 6f);
        float s = size[3], turn = 0f, grow = now.act == Stories.Act.Toss ? 1f : UiFx.Overshoot(since[3] / 0.35f), t = pageTime;
        Vector2 shape = Vector2.one;
        switch (now.act)
        {
            case Stories.Act.Toss:
                float k = Mathf.Clamp01((t - 0.25f) / 0.75f);
                at = Vector2.Lerp(new Vector2(-520f, 330f), at, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 210f);
                turn = -540f * (1f - k);
                if (k < 1f) break;
                if (!landed)
                {
                    landed = true;
                    SoundPlayer.Bump(3, 5f);
                    UiFx.Instance.Burst(UiFx.Instance.FromUi(prop.rectTransform), 10, 420f, 46f);
                }
                float jelly = Mathf.Sin((t - 1f) * 20f) * Mathf.Exp(-(t - 1f) * 6f) * 0.2f;
                shape = new Vector2(1f + jelly, 1f - jelly);
                break;
            case Stories.Act.Flat: shape = new Vector2(1.28f, 0.52f + 0.02f * Mathf.Sin(t * 3f)); break;
            case Stories.Act.Lie:
                turn = 74f;
                at.y -= s * 0.10f;
                break;
            case Stories.Act.Wind: turn = Mathf.Sin(t * 60f) * 4f * Mathf.Clamp01(1.4f - t); break;
            case Stories.Act.Run:
                float run = Mathf.Clamp01(t / 2.4f);
                at += new Vector2(Mathf.Sin(run * Mathf.PI * 4f) * 90f, Mathf.Abs(Mathf.Sin(run * Mathf.PI * 8f)) * 46f);
                turn = Mathf.Sin(run * Mathf.PI * 8f) * 8f;
                break;
        }
        if (now.prop == Stories.Mouse) // 表情 4 マス: ふつう / にこにこ / おどろき / ><
        {
            bool sleep = now.act == Stories.Act.Lie, happy = now.act is Stories.Act.Stay or Stories.Act.Run;
            prop.uvRect = new Rect((sleep || happy ? 0.5f : 0f) + 0.02f, sleep || now.act == Stories.Act.Wind ? 0.08f : 0.58f, 0.46f, 0.42f);
        }
        if (now.prop == Stories.Plate) turn = -4f + Mathf.Sin(t * 2f) * 1.5f;
        Seat(propSeat, at.x, at.y, s, grow);
        RectTransform rt = prop.rectTransform;
        rt.localRotation = Quaternion.Euler(0f, 0f, turn);
        rt.localScale = new Vector3(shape.x, shape.y, 1f);
        rt.anchoredPosition = new Vector2(0f, Base * (now.act == Stories.Act.Flat ? 0.26f : 0.5f));
    }

    private static void Seat(RectTransform seat, float x, float y, float size, float grow)
    {
        seat.anchoredPosition = new Vector2(x, y);
        seat.localScale = Vector3.one * (size / Base * grow);
    }
}
