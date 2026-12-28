/// <summary>
/// いろいろな画面で使う、短いことば。直すときはここだけ直せばよい（文字は、シーンの組み立てのときに日本語フォントへ自動で入る）。
/// 猫のせりふや説明文は、それぞれのファイル（Stages / Items / DailyMenu / Stories など）にある。
/// </summary>
public static class Words
{
    // ボタン
    public const string Start = "スタート", Resume = "続ける", Retry = "もう一度", NextStage = "次へ", Stages = "ステージ", ToStages = "ステージへ", Finish = "終わる";
    // カードの見出し
    public const string Pause = "ひと休み", Next = "次", Throws = "残り", Present = "プレゼント！", Endless = "エンドレス";
    // 結果
    public const string Clear = "クリア！", Party = "パーティー！", Overflow = "あふれちゃった！", OutOfThrows = "惜しい！", Best = "ベスト";

    public static string Stage(int number) => $"{Stages} {number}";

    public static string All => Start + Resume + Retry + NextStage + Stages + ToStages + Finish + Pause + Next + Throws + Present + Endless + Clear + Party + Overflow + OutOfThrows + Best;
}
