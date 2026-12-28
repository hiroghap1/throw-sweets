using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 「このアプリについて」。バージョンの番号、プライバシーポリシーへのリンク、使っているフォントと部品の権利表示。
/// Google と Apple の決まりで、プライバシーポリシーはアプリの中からも開けるようにする。タイトルの左上の「i」から開く。
/// フォントのライセンスの全文は Assets/StreamingAssets/Licenses に入れてある。
/// </summary>
public class About : MonoBehaviour
{
    /// <summary>Store/site/poitto-sweets/privacy/index.html を置く場所（空にすると「準備中」になり、書き出しのときに注意が出る）</summary>
    public const string PolicyUrl = "https://stella-create.co.jp/poitto-sweets/privacy/";

    public const string Title = "このアプリについて", Policy = "プライバシーポリシー", Soon = "プライバシーポリシー（準備中）", Version = "バージョン ",
        Credits = "フォント　M PLUS Rounded 1c\n<size=80%>© 2016 The Rounded M+ Project Authors</size>\n"
            + "フォント　Liberation Sans\n<size=80%>© 2010 Google Corporation　© 2012 Red Hat, Inc.</size>\n"
            + "<size=80%>どちらも SIL Open Font License 1.1 で使用しています。\nhttps://openfontlicense.org</size>\n\n"
            + "広告の表示　Google Mobile Ads Unity Plugin\n<size=80%>Apache License 2.0 で使用しています。</size>";
    public static string AllWords => Title + Policy + Soon + Version + Credits.Replace("\n", "");

    public GameObject panel;
    public RectTransform card;
    public TextMeshProUGUI version, policyLabel;
    public Button policy;

    /// <summary>自動テストでは、ブラウザーを開かずに行き先だけを調べる</summary>
    public static Action<string> Browse = Application.OpenURL;
    public static string TestUrl;
    private static string Url => TestUrl ?? PolicyUrl;

    private void Start() => panel.SetActive(false);

    public void Open()
    {
        version.text = Version + Application.version;
        bool ready = !string.IsNullOrEmpty(Url);
        policy.interactable = ready;
        policy.GetComponent<CanvasGroup>().alpha = ready ? 1f : 0.6f;
        policyLabel.text = ready ? Policy : Soon;
        panel.SetActive(true);
        StartCoroutine(StageFlow.PopIn(card));
    }

    public void Close() => panel.SetActive(false);

    public void OpenPolicy() => Browse(Url);
}
