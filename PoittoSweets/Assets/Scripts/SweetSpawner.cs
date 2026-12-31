using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SweetSpawner : MonoBehaviour
{
    [Tooltip("ティア昇順（1〜11）")]
    public SweetData[] tiers;
    public float respawnDelay = 0.9f;
    [Tooltip("前に投げてから、次に投げられるまでの最短の秒数（0 = 手元に出たらすぐ）。タイムアタックで使う")]
    public float throwInterval;
    /// <summary>もう投げられる</summary>
    public bool Ready => Time.time - lastThrow >= throwInterval;
    private float lastThrow = float.MinValue;

    public SweetController Current { get; private set; }
    public SweetData NextData { get; private set; }

    [Header("入れ替え（NEXT をタップ）")]
    [Tooltip("1 ゲームごとに無料で使える回数。使い切ったら、アイテムの「いれかえ」を使う")]
    public int swaps = 3;
    public RectTransform nextCard;
    public Image swapBadge;
    public Sprite swapOn, swapOff;
    public TextMeshProUGUI swapText;

    private int nextVariant; // NEXT に見せた色ちがいを、そのまま次に出す
    private int heldVariant;

    /// <summary>最後の 1 投では次のお菓子が無いので、入れ替えられない</summary>
    public bool CanSwap => SwapsLeft > 0 && Current != null && !PauseMenu.IsPaused && !GameManager.Instance.IsGameOver && HasNext;
    private int SwapsLeft => swaps + (TimeAttack.On ? 0 : Items.Count(Items.Kind.Swap)); // タイムアタックでは、アイテムは使えない
    private static bool HasNext => StageFlow.Instance == null || StageFlow.Instance.ThrowsLeft > 1;

    private readonly List<int> bag = new(); // ステージで、まだ出していないお菓子

    private void Awake() => tiers = SweetSets.Dress(tiers);

    private void Start()
    {
        PickNext();
        ShowSwaps();
        Begin();
    }

    /// <summary>最初の 1 つを出す（ステージの説明を閉じたときにも呼ばれる）</summary>
    public void Begin()
    {
        if (Current == null) SpawnHeld();
    }

    private void Update()
    {
        // 保持中のスイーツは発射位置に追従（カウンター面に接するよう半径分持ち上げる）
        if (Current != null) Current.transform.position = transform.position + Vector3.up * Current.data.radius;
    }

    private void PickNext()
    {
        NextData = StageFlow.Stage != null ? PickFromBag(StageFlow.Stage.bag) : StageFlow.Current == StageFlow.Partner ? PickFromBag(PartnerMode.Instance.Bag) : PickWeighted();
        nextVariant = Random.Range(0, 1000); // SweetFace 側で色数の余りを取る
    }

    /// <summary>おねだりが変わった。次からは、新しい組み合わせで出す（NEXT に見せたものは、そのまま）</summary>
    public void NewBag() => bag.Clear();

    /// <summary>NEXT を、猫からのおくりものに取り替える</summary>
    public void GiveNext(SweetData data, CatView from)
    {
        NextData = data;
        nextVariant = 0;
        GameManager.Instance.ShowNext(data, 0);
        SoundPlayer.Star();
        var fx = UiFx.Instance;
        fx.Stream(fx.FromUi((RectTransform)from.transform), fx.FromUi(nextCard));
        fx.Burst(fx.FromUi(nextCard), 14, 460f, 46f);
    }

    private SweetData PickFromBag(int[] full)
    {
        if (bag.Count == 0) bag.AddRange(full);
        int i = Random.Range(0, bag.Count);
        int tier = bag[i];
        bag.RemoveAt(i);
        return tier == 0 ? StageFlow.Instance.items.rainbow : tiers[tier - 1]; // 0 = 虹色マカロン（日替わりの「虹色の日」）
    }

    // エンドレス: はじめは小さいお菓子が多く、遊ぶほど、大きめのお菓子が増えていく。
    // ずっと同じ割合だと、一番大きいケーキまでに 500 投ほどかかってしまう
    private static readonly float[] LateWeights = { 1f, 1.5f, 2.5f, 3f, 3f };
    private const int RampFrom = 30, RampTo = 120; // 何投目から何投目にかけて変わるか
    private int picked;

    private SweetData PickWeighted()
    {
        float late = Mathf.InverseLerp(RampFrom, RampTo, picked++);
        float Weight(int i) => i < LateWeights.Length ? Mathf.Lerp(tiers[i].dropWeight, LateWeights[i], late) : tiers[i].dropWeight;
        float total = 0f;
        for (int i = 0; i < tiers.Length; i++) total += Weight(i);
        float r = Random.value * total;
        for (int i = 0; i < tiers.Length; i++)
        {
            r -= Weight(i);
            if (r <= 0f) return tiers[i];
        }
        return tiers[0];
    }

    private void SpawnHeld()
    {
        if (Current != null || GameManager.Instance == null || GameManager.Instance.IsGameOver) return;
        var flow = StageFlow.Instance;
        if (flow != null && !flow.CanSpawn) return;

        SweetData data = NextData;
        int variant = nextVariant;
        PickNext();
        Hold(data, variant);
    }

    /// <summary>手元のお菓子と NEXT を入れ替える。投げる数は減らない</summary>
    public void Swap()
    {
        if (!CanSwap)
        {
            UiSound.Play(UiSound.Kind.Nope);
            return;
        }
        if (swaps > 0) swaps--;
        else Items.Use(Items.Kind.Swap);
        SweetData data = NextData;
        int variant = nextVariant;
        NextData = Current.data;
        nextVariant = heldVariant;
        Destroy(Current.gameObject);
        Hold(data, variant);

        Current.GetComponentInChildren<SweetFace>().Pop();
        SoundPlayer.Swap();
        var fx = UiFx.Instance;
        if (fx == null) return;
        Vector2 card = fx.FromUi(nextCard), hand = fx.FromWorld(Current.transform.position, Camera.main);
        fx.Stream(card, hand);
        fx.Stream(hand, card);
    }

    /// <summary>のこりが増えた。最後の 1 投で隠していた NEXT を出し、手元が空なら次を出す</summary>
    public void OnThrowGiven()
    {
        if (Current != null) GameManager.Instance.ShowNext(HasNext ? NextData : null, nextVariant);
        else if (StageFlow.Instance.ThrowsLeft == 1) StartCoroutine(Respawn());
        ShowSwaps();
    }

    /// <summary>手元のお菓子をしまう（タイムアタックの時間切れ）。次はもう出ない</summary>
    public void PutAway()
    {
        if (Current == null) return;
        var fx = UiFx.Instance;
        fx.Burst(fx.FromWorld(Current.transform.position, Camera.main), 10, 420f, 44f);
        Destroy(Current.gameObject);
        Current = null;
    }

    /// <summary>手元のお菓子を、アイテムに取り替える</summary>
    public void Replace(SweetData data)
    {
        Destroy(Current.gameObject);
        Hold(data, 0);
        Current.GetComponentInChildren<SweetFace>().Pop();
    }

    public void ShowSwaps()
    {
        if (swapBadge == null) return;
        swapText.text = $"×{SwapsLeft}";
        swapBadge.sprite = SwapsLeft > 0 && HasNext ? swapOn : swapOff;
    }

    private void Hold(SweetData data, int variant)
    {
        heldVariant = variant;
        Zukan.OnMet(data, false);
        GameObject go = Instantiate(data.prefab, transform.position + Vector3.up * data.radius, Quaternion.identity);
        go.GetComponent<Rigidbody>().isKinematic = true;
        Current = go.GetComponent<SweetController>();
        var face = go.GetComponentInChildren<SweetFace>();
        if (face != null) face.SetVariant(variant);

        GameManager.Instance.ShowNext(HasNext ? NextData : null, nextVariant); // 最後の 1 投なら次は無い
        ShowSwaps();
    }

    public void Throw(Vector3 velocity)
    {
        if (Current == null) return;

        var rb = Current.GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.linearVelocity = velocity;
        Current.OnLaunched(true);
        SoundPlayer.Throw(Current.data.radius);
        Current = null;
        lastThrow = Time.time;
        if (StageFlow.Instance != null) StageFlow.Instance.OnThrown();

        StartCoroutine(Respawn());
    }

    private IEnumerator Respawn()
    {
        yield return new WaitForSeconds(respawnDelay);
        SpawnHeld();
    }
}
