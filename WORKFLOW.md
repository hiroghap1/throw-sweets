# ぽいっと！スイーツ — 制作フロー（実行手順書）

> **PLAN.md が「何を作るか」、本書は「どの順番で・どう作るか」。**
> 仕様の詳細は PLAN.md の該当セクションを参照し、本書はタスクの順序・依存関係・完了条件（DoD）を管理する。

---

## 0. 全体マップ

```
Phase 0        Phase 1          Phase 2           Phase 3           Phase 4
準備(1週)  →  プロトタイプ(2週) →  コア完成(3週)  →  polish(3週)   →  リリース準備(2週)
   │             │                 │                 │                 │
   ▼             ▼                 ▼                 ▼                 ▼
[Gate 0]      [Gate 1]          [Gate 2]          [Gate 3]          [Gate 4]
環境が動く     投げて合成できる    1プレイ完走できる   モック並みの見た目   ストア申請可能
```

**合計 11 週間。各 Gate を通過するまで次の Phase に進まない**（アートの先行制作のみ例外、§4 参照）。

### 進行ルール

| ルール | 内容 |
|--------|------|
| 作業単位 | 本書のチェックボックス 1 つ = 1 タスク。終わったらチェックを入れて commit |
| commit 粒度 | 1 タスク 1 commit を基本。メッセージは `feat(phase1): 投げ操作の実装` 形式 |
| ブランチ | 基本 `main` 直。実験的な変更（物理調整の試行等）のみ `try/○○` ブランチ |
| 週次レビュー | 週末に実機（またはエディタ）でプレイ → 気づきを PLAN.md の該当セクションに反映 |
| 仕様変更 | まず PLAN.md を直してから実装する（ドキュメント先行） |

---

## 1. Phase 0 — 準備（1 週間）

**Gate 0: Unity プロジェクトが起動し、空シーンをスマホ実機（または Simulator）で実行できる**

### Day 1–2: 環境構築

- [x] Unity Hub インストール → **Unity 6（6000.2.10f1）** を Android / iOS Build Support 付きでインストール（SDK / NDK / OpenJDK 含む）
- [x] Unity Personal ライセンスを有効化
- [x] プロジェクト新規作成: テンプレート **3D (URP)**、プロジェクト名 `PoittoSweets`、保存先はこのリポジトリ直下
- [x] Blender 最新版をインストール（Phase 2 で使用開始。今は入れるだけ）→ インストール済みを確認

### Day 3: リポジトリ整備

- [x] Unity 用 `.gitignore` を配置（`Library/` `Temp/` `Logs/` `UserSettings/` 等を除外）
- [x] Git LFS を導入し `*.blend` `*.fbx` `*.png` `*.wav` `*.mp3` `*.psd` を LFS 管理に
- [x] `ArtSource/` フォルダ構成を作成（`Sweets/` `Environment/` `Textures/`）
- [x] `PoittoSweets/Assets/` 配下のフォルダ構成を作成（PLAN.md §8.2 の通り）:
  ```
  Assets/{Scenes, Scripts, ScriptableObjects/SweetData, Prefabs/Sweets, Models/Sweets, Models/Environment, Materials, Audio/Temp, UI}
  ```
- [x] ここまでを commit（`chore: プロジェクト初期化`）

### Day 4–5: プロジェクト設定

- [x] Unity メニュー **PoittoSweets → プロジェクト初期セットアップ** を 1 回実行（縦画面固定 / Unity ロゴ非表示 / SweetData 8 ティア分の自動作成。`Assets/Scripts/Editor/ProjectSetup.cs`）
- [x] タイトルロゴ画像を Splash に設定（`AppIcon.Apply`。Unity の黒い画面は出さず、うすいピンクの地にロゴ → そのままタイトルへつながる）
- [x] パッケージ導入: Input System（テンプレート同梱）/ TextMesh Pro（Unity 6 では uGUI に統合済み）/ ProBuilder 6.1.2（manifest.json に追加済み。次回 Unity 起動時に自動解決）
- [x] `SweetData.cs`（ScriptableObject）の骨格を作成（PLAN.md §8.4 のフィールド定義）
- [x] SweetData アセットを 8 ティア分作成 →「プロジェクト初期セットアップ」メニューが自動作成（初期値: 半径 ×1.3 刻み、スコア倍々 + 最大 1000、ドロップはティア 1〜3 のみ）

### Day 6–7: ビルド確認（Gate 0 判定）

- [x] `Game.unity` シーンを用意（SampleScene をリネーム）
- [x] iPhone 実機でビルド → 起動確認（Xcode 26.6 / 無料 Apple ID 署名）
- [x] **Gate 0 通過（2026-07-28）** — Phase 0 完了

---

## 2. Phase 1 — プロトタイプ（2 週間）

**Gate 1: プレースホルダー（色分け Sphere）だけで「投げて・転がって・合成して・ゲームオーバーになる」**

見た目は一切作り込まない。**すべて Primitive + 単色マテリアル**。

### 実装順序（依存関係順。この順番を守る）

```
① 舞台 → ② 生成 → ③ 操作 → ④ 投げ → ⑤ 合成 → ⑥ ゲームオーバー → ⑦ HUD
```

#### Week 1

- [x] **① 舞台**: カウンター（Cube + Collider）、透明壁 4 面、赤い発射ライン、斜め視点カメラ（「Phase 1 シーンセットアップ」メニューで自動構築）
- [x] **① 物理設定**: 完全 3D + 透明壁 4 面で奥行き制限 に決定（挙動が不安定なら 2.5D 化を再検討）
- [x] **② SweetSpawner**: dropWeight 重み付き抽選（ティア 1〜3）、NEXT 管理、投げ後 0.9 秒で補充
- [x] **③ InputHandler**: ドラッグ左右 = 移動、上下 = 角度 20〜70°（Input System の Pointer でマウス / タッチ両対応）
- [x] **④ 投げ**: リリースで `linearVelocity` 直接設定（角度 + 固定初速 5.2）。方向ガイド線付き

#### Week 2

- [x] **⑤ MergeSystem**: `OnCollisionEnter` で同ティア判定 → 2 個を消して中点に次ティアをポップ生成。`isMerging` フラグで二重合成を防止
- [x] **⑤ スコア**: 合成時に `SweetData.scoreOnMerge` を加算（GameManager に集約）
- [x] **⑥ ゲームオーバー**: 発射ライン（z=-1.8）越え滞留 2 秒で判定（投げ直後 3 秒は猶予）。タップでシーン再読み込み
- [x] **⑦ HUD**: スコア（TMP）+ NEXT 色表示 + GAME OVER 表示
- [x] **Gate 1 通過（2026-07-29）**: iPhone 実機で判定プレイ済み。フィールドはモック準拠の構図に調整完了。スイーツのサイズ・感度は SweetData / Launcher の数値で以降も継続調整する

---

## 3. Phase 2 — コア完成（3 週間）

**Gate 2: タイトル → プレイ → ゲームオーバー → リトライ、を通しで遊べる MVP**

この Phase から **コードとアートの 2 トラック並行**になる。1 日の中で「午前コード / 午後 Blender」のように分けると回しやすい。

### コードトラック

#### Week 3

- [ ] 合成チェーン全 8 ティアの動作確認（ティア 8 到達時の特別処理: 大量スコア + 演出フック）
- [ ] コンボ実装: 短時間の連続合成でボーナス倍率（数値は SweetData / GameManager 側で調整可能に）
- [ ] 弾道プレビュー: 簡易放物線計算で点線 + 着地点円（既存スイーツとの衝突予測はしない。PLAN.md §5.3）

#### Week 4

- [x] タイトル画面 → ゲーム → リザルト（スコア表示 + リトライ）の画面遷移
- [x] ポーズメニュー（再開 / リトライ / 選択へ / あそびかた / ずかん）
- [ ] SE 仮入れ: フリー素材で「投げ / 着地 / 合成」の 3 音（差し替え前提なので `Audio/Temp/` に置く）

#### Week 5

- [ ] 仮モデルへの差し替え対応: Prefab の見た目だけ入れ替えて物理挙動が変わらないことを確認
- [ ] パラメータ調整期間: dropWeight・スコア・コンボ倍率をエディタ Play 中に触れるようにして調整
- [ ] **Gate 2 判定プレイ**: 通しで 3 プレイ。破綻（すり抜け・二重合成・スコアバグ）ゼロを確認

### アートトラック（Blender 仮モデル）

**スイーツ 1 体の標準制作フロー**（§6 参照）を **ティア 1 → 8 の順に** 回す。Phase 2 では **形状のみ・テクスチャは単色 + 仮の顔** でよい。

- [ ] Week 3: ティア 1〜3（マカロン / チョコシュー / カップケーキ）
- [ ] Week 4: ティア 4〜6（ロールケーキ / ショートケーキ / デコレーションケーキ）
- [ ] Week 5: ティア 7〜8（ホールケーキ / グランドいちごケーキ）+ 全ティアをゲームに組み込み

> 先にティア 1〜3 を作るのは、プレイ中に最も目にする（出現率が高い）ため。ここで作業感覚を掴んでから大型モデルへ。

---

## 4. Phase 3 — ビジュアル polish（3 週間）

**Gate 3: image.png（モックアップ）と並べて「同じゲーム」に見える**

### Week 6: 環境

- [ ] パティスリー背景セット: Asset Store 仮素材で構成 → 足りない什器のみ Blender で制作（PLAN.md §7.4）
- [ ] 奥の大型いちごケーキ（T08 の拡大版、当たり判定なし）
- [ ] 大理石テクスチャの本番化

### Week 7: スイーツ最終化

- [ ] `Face_Atlas.png`（共通顔テクスチャ）を制作 — **全ティアの顔をこれ 1 枚に統一**
- [ ] 各ティアのテクスチャペイント本番化（つや・焼き色。ポリ数 500〜2,000 tris を維持。PLAN.md §7.3）
- [ ] 待機モーション（軽い揺れ / 瞬き）と着地スカッシュを Unity 側の tween で実装

### Week 8: 演出・音・UI

- [ ] ライティング（暖色 Point Light）+ URP ポストプロセス（Bloom 控えめ）
- [ ] パーティクル: 合成キラキラ / 着地の粉 / 最大ティアのフラッシュ + ファンファーレ
- [ ] BGM・SE 本番差し替え（`Audio/Temp/` を空にする）
- [ ] UI 本番化: ピンク丸ボタン・ベージュ数字（Figma でデザイン → 書き出し → Unity UI）
- [ ] **Gate 3 判定**: 実機スクショとモックを並べて比較。ズレが大きい箇所を 1 週分リストアップして潰す

---

## 4.5 ルック開発（Look Dev）— 「image.png に見えない」を潰す計画（2026-09-02 着手）

> Phase 2 の途中だが、モデル単体を何度直しても **画面全体が image.png に近づかなかった**ため、
> 原因を切り分けて「効く順」に直す。判定はすべて **実レンダリング（下記ツール）とモックの並列比較**で行う。

### 原因（2026-09-02 時点の実レンダリング診断）

| # | 症状 | 原因 |
|---|------|------|
| 1 | マカロンが真っ赤 | 「反映確認用に真っ赤」(b4bbe8b) のマテリアルが Prefab に残ったまま。テクスチャ版マテリアルは未生成だった |
| 2 | 全体が白っぽく平坦 | 環境光がフラット灰色 + 単色背景 + 反射環境なし。つや（スペキュラ）が出ない |
| 3 | 背景が無い | Phase 3 予定のためベージュ単色 |
| 4 | 顔が小さく、目が点 | 顔アトラスの目が小さい。クアッドも 0.55 倍で小さい |
| 5 | チョコシュー / カップケーキ / ロールが「球と円柱」 | プリミティブ積みの仮モデルのまま |
| 6 | HUD が素のテキスト | 本番化前 |

### ハマりどころ（再発防止）

- **Blender FBX の -90° X 回転を消さない**: Blender 出力の FBX は Z-up→Y-up 変換の回転をオブジェクトに持つ。Prefab 生成時に `localRotation` を上書きすると全モデルが 90° 倒れる（カップケーキの底が正面を向く）。傾けたい場合は `Quaternion.Euler(tilt,0,0) * 元の回転` を掛ける
- **色は sRGB で決めてリニアで Blender に渡す**: Unity の FBX インポータがリニア→sRGB に戻すので、`build_sweets.py` の `srgb()` を通した値がそのまま Unity の見た目になる
- **カメラ俯角と構図**: 俯角を小さく（水平寄りに）するとカウンター奥端は画面の **下** へ動く（逆ではない）。38° がモック一致
- **"反映確認用に真っ赤"のような一時変更は同じセッション内で必ず戻す**

### 反復ツール（必須）

- `PoittoSweets/Assets/Scripts/Editor/BeautyShot.cs`: Game シーンにモック風の見本配置を置き、メインカメラを 1080x1920 の PNG に書き出す
  - エディタ: メニュー **PoittoSweets → ルック確認ショットを書き出し**（`PoittoSweets/Builds/beauty.png`）
  - ヘッドレス（Unity を閉じた状態で）:
    ```
    Unity -batchmode -projectPath PoittoSweets -executeMethod BeautyShot.SetupAndRender -shotOut out.png -quit -logFile log.txt
    ```
    `SetupAndRender` は「Phase 1 シーンセットアップ」を実行してから書き出す（約 1 分）
- 生成アセットはすべて `ArtSource/scripts/*.py` で再生成できる（手描き資産ゼロ）

### 手順（効く順）

- [x] **L0 反復ループ**: BeautyShot を作り、現状のスクショを取得（`00_baseline`）
- [x] **L1 環境・ライティング・ポスト**（画面の 6 割を決める）
  - [x] 背景: `image.png` から UI を消した画像（`generate_environment_textures.py`）をカメラ正面のビルボードに貼る。奥の大型ケーキも当面この画像が担う
  - [x] 大理石: 手続き生成テクスチャ（暖色クリーム + 淡い筋）+ Smoothness 0.55
  - [x] ライト: キー = 右奥上（Euler 58°/200°）暖色・ソフトシャドウ / フィル = 手前左の淡いピンク / 環境光 = 暖色 Trilight / 反射 = 生成環境マップ（StudioEnv）
  - [x] ポスト: Bloom（弱）+ Neutral トーンマップ + 彩度 +10 + 暖色フィルタ + ビネット
  - [x] マカロンの赤を解消（MacaronBody + Macaron_Albedo.png のマテリアルを生成・同期）
  - [x] レンダリングで確認 → 色味・露出を調整（俯角 38° でモックの奥端 23% / 発射ライン 80% と一致）
- [x] **L2 顔**: 大きなつや目 + 頬紅 + 笑顔のアトラスを再生成（`generate_face_atlas.py`）。クアッド 0.72 倍。MaterialPropertyBlock 化
- [x] **L3 HUD**: ピンク丸ポーズ / クリーム文字 + 茶縁取りスコア / NEXT カード（3D プレビューを RenderTexture で表示）
- [x] **L4 モデル**: T1〜T4 を Blender で作り直し（形状 + 色分け + 簡易テクスチャ）。`build_sweets.py` の MeshBuilder（回転体 / ノイズ球 / らせんチューブ / 円柱）で生成
  - [x] T1 マカロン: 厚いドーム + ピエ（ひだ）+ 見えるクリーム層
  - [x] T2 チョコシュー: でこぼこの生地 + 垂れたチョコ
  - [x] T3 カップケーキ: ひだ付きカップ + 渦巻きホイップ + チョコチップ
  - [x] T4 ロールケーキ: 断面の渦（テクスチャ）+ 上のホイップ + いちご
- [ ] **L5 判定**: `image.png` と並べて「同じゲーム」に見えるか。差分をリスト化して次の 1 週間分にする
  - 2026-09-02 時点の残差分（次にやる順）:
    1. 実機（iPhone）で確認。Play 中の顔追従・NEXT プレビュー・弾道ドットの見え方
    2. T5〜T8 は色分け球のまま → ショートケーキ / デコレーション / ホール / グランドいちごのモデル
    3. 顔クアッドがロールケーキの断面から少し浮く → Decal Projector 化を検討
    4. 大理石の筋をもう少し見せる / 奥端の縁に厚み（面取り）
    5. スコア用の丸ゴシック系フォント（今は LiberationSans Bold + 縁取り）
    6. 背景は当面モック画像のビルボード。将来 3D 化する場合は Phase 3 Week 6 の手順へ

### 2D スプライト方式（2026-12-24 切り替え）

3D モデルの作り直しではモックの質感に届かなかったため、**お菓子は 2D の絵、物理は 3D（球コライダー）** に変更した。上の L1 / L2 / L4 のうち、カメラ・背景・ポスト・T1/T2 の見た目はこの節が正。

- 素材: `generate_sweet_sprites.py`（4 表情アトラス。macOS の Vision で切り抜き）/ `generate_environment_textures.py --backdrop-only`（お菓子を消した背景）/ `generate_ground_fx.py`（影・発射ライン）
- カウンターは背景の絵。3D 側は当たり判定だけで、カメラ（y 4.10 / z -5.12 / 俯角 31.26° / FOV 58）と壁を絵の遠近に合わせてある。**どれか 1 つだけ動かすとずれる**
- 絵は色が仕上がっているので画面全体の色補正はかけない。無効化だけでは DefaultVolumeProfile の設定が効くため、「なし」を明示的に上書きする
- ティアを 2D 化するには `SPRITES`（生成スクリプト）と `SweetSprites`（Phase1SceneSetup.cs）に 1 件ずつ足す。背の高いお菓子は両方の quad を同じ値にし、top は生成時に表示される値を書く
- 自動テストプレイ: `Unity -batchmode -projectPath PoittoSweets -executeMethod Playtest.Run -playtestOut <dir>`（`-quit` なし。Unity Hub へのサインインが必要）
- [x] T1 マカロン（ピンク / ミント）、T2 チョコシュー、背景、明るさ
- [x] T3 カップケーキ（ピンク / チョコ）、T4 ロールケーキ（チョコ / ピンク）、T8 グランドいちごケーキ
- [x] 自動テストプレイ（投げ・壁・合成・iPhone 比率の表示）
- [x] 上部の表示を Dynamic Island / ノッチの下へ下げる
- [x] iPhone へのインストール（`IosBuild.Export` で書き出し → 署名を Apple Development にして xcodebuild → `xcrun devicectl device install app`）
- [ ] 実機での手触りの確認
- [x] T5 ショートケーキ、T6 デコレーションケーキ、T7 ホールケーキ（モックの部品から組み立て: `python3 ArtSource/scripts/generate_cake_sprites.py`）
- [x] スコアと連続合成の倍率の縁取り
- [x] ポーズボタン（再開 / リトライ）
- [x] 合成のキラキラ
- [x] 効果音（投げ / 着地 / 合成 / ゲームオーバー。`python3 ArtSource/scripts/generate_sounds.py`）
- [x] 11 段階化: 色ちがいを別の段階にする（T1 ミントマカロン → T2 ピンクマカロン → T3 シュー → T4 ピンクカップ → T5 チョコカップ → T6 ピンクロール → T7 チョコロール → T8 ショート → T9 デコ → T10 ホール → T11 グランド）。最初から出るのは T1〜T5。旧 3D 資産（ArtSource/Sweets、Assets/Models）の番号は旧 8 段階のまま
- [x] ピンクのカップケーキを高解像度で描き起こす（`python3 ArtSource/scripts/generate_cupcake_sprite.py`）
- [x] ゲームオーバー判定: 投げて 1 秒後から数え、越えた時間の合計 1.5 秒で終了（一瞬の押し戻しで帳消しにしない）。越えている間はラインが点滅
- [x] 奥へ寄せる力（`InputHandler.PullDegrees` = 10°、お菓子の摩擦 0）と、小さいお菓子を約 1.4 倍（大きいケーキは控えめ）。ケーキ側から詰まるスイカゲーム寄りの動き。ボット計測: 狙う 145 投 / 適当 92 投
- [x] バランス計測: `BalanceSim.Run -sim "名前:傾き:摩擦:大きさ:奥の壁" -simGames 4` でボットに遊ばせて比べる
- [x] 実機の耐久テスト: `IosBuild.Export` に `-autoplay` を付けて書き出すと、自動で投げ続けてメモリなどを記録する版になる（`AutoPlay.cs`）
- [x] 投げ方: 上下で「すべる〜高く飛ぶ」、左右は端に寄せるほど外向き
- [x] ぶつかったときの跳ね飛びを抑える（`SweetController.Calm`）
- [x] 注文をこなすステージ制（最初の 5 ステージ + エンドレス）。内容は `Stages.cs`、流れと画面は `StageFlow.cs`。注文の品は合成できた瞬間に届き、投げた数で星 1〜3
- [x] ステージの難しさの計測: `BalanceSim.Run -simStages -simGames 20`（クリアまでに投げた数の分布と、いまの上限での成功率）
- [x] 演出の強化: HUD 側は `UiFx.cs`（光の筋・はじけるキラキラ・紙ふぶき・ほめ言葉）、カウンター側は `MergeEffect.cs`（光の筋・投げた尾・店内のきらめき・大きいケーキの揺れ）
- [x] ステージで手元に出るお菓子は、決まった組み合わせ（`Stages.bag`）を混ぜて出す。くじ引きより運の差が小さい
- [x] 開始前に注文と星の条件を表示、プレイ中は「いまクリアすればもらえる星」を THROWS に表示
- [x] NEXT をタップで手元と入れ替え（1 ゲーム 3 回。`SweetSpawner.swaps`）。計測は `BalanceSim.Run -simStages -simSwap 3`
- [x] 星を集めるとアイテム: クリアでもらった星が 5 つたまるごとにプレゼント（`Items.cs`。順番に にじいろマカロン → ねこパンチ → いれかえ 2 回ぶん）。画面とメーターは `ItemBar.cs` / `StarGauge.cs`。同じステージをくり返しても星はたまる
  - にじいろマカロン = ティア 0 の `SweetData`（`SweetController.Wild`）。絵は `generate_item_sprites.py`、ねこパンチの手は `generate_cat_sprites.py Paw`
  - 入れ替えは 1 ゲーム 3 回まで無料、使い切ったらアイテムの分を使う
- [x] iPhone の消音中でも、音量を上げれば鳴る（`AudioSession.cs`。ほかのアプリの音楽は止めない）
- [x] 音が出ないときの調べ方: 環境変数 `POITTO_AUDIOCHECK=1` を付けて実機で起動すると、効果音を順に鳴らして実際の出力を記録する（`AudioCheck.cs`）
- [ ] M PLUS Rounded 1c の著作権表示とライセンスを、公開時にアプリ内かストア説明へ載せる（`Assets/UI/Fonts/README.txt`）
- [x] お客さんの猫: お菓子を欲しがっているのは猫、という設定。3 びき（ミルク = 白、キャラメル = 茶トラ、クッキー = はちわれ）× 6 表情（`python3 ArtSource/scripts/generate_cat_sprites.py`）。毛は 1 本ずつ描いている（`fur`。長さと向きは `flow`）。注文カードは猫の吹き出しで、届いたお菓子は猫が食べる。表情と動きは `CatView.cs`、ことばは `Stages.wish`（使う文字は自動でフォントに入る）
- [x] ステージ 6〜10: 箱に入ったお菓子（`GiftBox.cs`、絵は `generate_box_sprites.py`）。箱は動かず、となりで合成すると開いて中身が出る。リボンつきは 2 回。10 は奥のケーキのまわりでお祝い（`StageFlow.Party`）
- [x] ステージ 11〜20: ぷるぷるのプリン（`Pudding.cs`）。お菓子をぶつけるたびに小さくなり、消える。ステージ 21〜30: 左右に走るゼンマイねずみ（`ToyMouse.cs`）。お菓子や仕掛けの手前で向きを変えるので、押しつぶさない。ぶつけると少し止まる
  - 絵はどちらも `python3 ArtSource/scripts/generate_obstacle_sprites.py`、音は `Jelly.wav` / `JellyGone.wav` / `Squeak.wav`
  - 箱・プリン・ねずみの共通部分は `Obstacle.cs`。新しい仕掛けはこれを継ぐと、点線・跳ね返り・音・ボットの先読みが自動でつながる
- [x] ステージ選択は 10 ステージずつの 3 ページ。2 ページ目は星 10 個、3 ページ目は 25 個で開く（`Stages.PageStars`）。升目は 1 ページ分だけ作り、中身を `StageFlow.ShowPage` で入れ替える
  - 確認は `Playtest.Run` に `-playtestOnly toys`（ページ・プリン・ねずみと、11〜30 の全ステージの画像）
  - 投げる数と星の基準（11〜30）は `BalanceSim -simStages -simGames 20 -simKinds 0,2` で測って決める。0 = でたらめ、2 = 上手（`ShotOracle`: 投げた先を別の物理の世界で試してから投げる）。1 = 目の前の合成だけねらうボットは、でたらめとほとんど差がつかないので、基準には使わない
    - 目安: 投げる数は 上手 95% 以上・でたらめ 60〜80% が成功する数、星 3 は 上手の 50% 前後、星 2 は 上手の 80% 前後。いまの 18 面（20・30 を除く）の平均は、でたらめ → 上手で 成功 75% → 98%、星 3 10% → 53%、星 2 35% → 81%（20 は 成功 55% → 80%、30 は 55% → 85%）
    - 10・20・30 は手前にあふれて負けることが多い。大きなケーキの場所をふさぐ仕掛けを、カウンターのまん中に置かない
    - 測るのには時間がかかる（上手は 1 回 15〜30 秒）。プロジェクトを `cp -Rc` で複製し、別々に同時に動かすと速い
  - ねずみは、大きなケーキ（ティア 9 から上。`ToyMouse.ScaryTier`）がそばに来ると逃げていく。押しても動かないので、残しておくとケーキが引っかかって場所をふさぐ
- [x] エンドレスで一番大きいケーキ（ティア 11）ができると、奥のケーキへ飛んでいってパーティー（猫 3 びき・5,000 点）。カウンターから 1 つ無くなるので、場所が大きく空く（`MergeSystem.Leap` / `StageFlow.CelebrateFinale`）。ステージでは飛ばず、これまでどおり。確認は `Playtest.Run` に `-playtestOnly finale`
  - お菓子を小さくした（マカロン〜カップケーキ 90%、大きなケーキ 95% 前後）。エンドレスでは 30〜120 投目にかけて、手元に大きめのお菓子（ティア 4・5）が増える（`SweetSpawner.LateWeights`）。狙うボット 16 回で、パーティーになったのは 元の大きさ 0 回 → 11 回
  - 注意: 全部を 90% にすると、2 だんケーキ（ティア 9）が左右の壁ぎわに 1 つずつ収まって、くっつかないまま詰まる（ステージ 10 の成功率が 85% → 15% に落ちた）。ティア 9 の半径は 1.23 以上にする。大きさを変えたら、エンドレスだけでなく全ステージを測り直す
  - 飛んでいく間は、ほかのお菓子がラインを越えていてもゲームオーバーにしない（`MergeSystem.Leaving`）
  - 「ケーキ 2 つで消える」案は、2 つ目を作る場所が残らず、自動プレイ 24 回で一度も起きなかったのでやめた
- [x] パートナーモード「ねこの おねだり」（`PartnerMode.cs`、相方選びは `PartnerPicker.cs`）: 相方の猫が、ほしいお菓子を 1 つずつ言う。待ってくれる投数の中で合成して届けると次へ。間に合わないと、ごきげん（ハート 3 つ）が減り、無くなるとおしまい。`StageFlow.Partner`（= 1000）。タイトルの「おねだり」から（はじめて遊ぶ人には出さない）
  - 猫ごとに好きなお菓子（出やすい）と得意わざ: ミルク = いれかえ 8 回、キャラメル = 4 こごとにハート回復（ほかは 5 こ）、クッキー = 4 こごとに にじいろマカロン
  - 届けた数だけ仲良くなり（`bond_{猫}`）、5・15・30・50・80 こ、その後 30 こごとにプレゼント。のちに短いお話を足す予定
  - 待つ数は、足りない分を手元に出るお菓子の平均で割って決める（`PatienceFor`、ゆとりは `Tune`）。測るのは `BalanceSim -simPartner`（`-simSkill` / `-simTune`）。いまの設定で、ボット（でたらめ〜半分ねらう）が平均 14〜23 こ・90〜140 投
  - 確認は `-playtestOnly partner`
- [x] 奥のケーキの新しいルール: エンドレスとパートナーモードでは、ホールケーキ（ティア 10）が奥のケーキに触れてもパーティー（3,000 点。一番大きいケーキは 5,000 点）。ステージでは起きない（`MergeSystem.Feed`）
- [x] 猫をなでる（`CatPet.cs`）: タイトル・ステージ選択・説明・相方選び・結果・プレゼントの大きな猫は、なでると頭を寄せてのどを鳴らし、ハートが飛ぶ。`CreateCat(..., pet: true)` で付く。遊んでいる間の猫には付けない（投げる指のじゃまになる）。確認は `-playtestOnly pet`
- [x] 日替わりの「きょうの おやつ」（`DailyMenu.cs`、タイトルの札は `DailyBanner.cs`）: 曜日ごとのテーマ（月 いちご / 火 プレゼント箱 / 水 プリン / 木 チョコ / 金 ねずみ / 土 にじいろ / 日 パーティー）で、4 週間 = 28 日で一巡する。その日にはじめてクリアすると、プレゼントが 1 つ開く。結果の画面で、あしたの予告を見せる
  - `StageFlow.Daily`（= 2000）。中身は `Stages.Stage` なので、箱・プリン・ねずみ・星はステージと同じ仕組み。bag の 0 は にじいろマカロン
  - 記念日（お正月・ねこの日・クリスマスなど）は、題と猫のことばだけを `Holidays` で取り替える
  - 投げる数と星は `BalanceSim -simDaily -simGames 16 -simKinds 0,2`（`-simOnly 1〜28`）で測って決める。1 日 1 回のプレゼントなので、クリアは本編よりやさしく（でたらめでも 9 割前後）、星は本編と同じく上手なほど有利にする（星 3: でたらめ 15%・上手 61%）。確認は `-playtestOnly daily`。日付は `DailyMenu.Forced` で変えられる
- [x] ログインスタンプ（`StampCard.cs`）: 遊びに来た日ごとに 1 つ押され、アイテムがもらえる。7 つでいっぱい（3 種類とも）になり、次の日から新しいカード。休んでも消えない。はじめて遊ぶ人には、あそびかたが終わってから出す
- [x] 失敗したときの「もうちょっと！」（`Encore.cs`）: ステージと日替わりで、投げる数がなくなったら「あと 5回」、手前にあふれたら猫が手前をかたづけて続けられる。1 回の挑戦につき 1 度、1 日 3 回まで（`Extra` / `PerDay`）。得点を競うエンドレスとおねだりには出さない。広告を入れるときは、その日の分を使い切ったあとに「広告を見て つづける」を出す場所にする。確認は `-playtestOnly encore`
- [x] ボタンと見出しを日本語に: 画面をまたいで使う短いことばは `Words.cs` にまとめてある（「OK」と「NEW」はそのまま）
- [x] 猫のお話（絵本）: 1 ぴきに 3 話ずつと、全部読むと開く最後のお話で、合わせて 10 話。おねだりで届けた数が 5・30・80 こ（仲良しのハート 1・3・5 こ）になると開き、その場で読める。あとから読むのは、おねだりの画面の「おはなし」。本文・出てくる猫・しぐさ・演出は `Stories.cs` に 1 ページずつ書いてあり、文を直すだけならここだけでよい。読む画面は `StoryBook.cs`、本だなは `StoryShelf.cs`
  - 場面の絵も Blender で描く（部品はお店と同じ `shop_kit.py`）。`Blender -b -P ArtSource/scripts/render_stories.py -- <出力先> [場面] [大きさ%]` → `python3 ArtSource/scripts/generate_story_pictures.py <出力先>`（場面・本だなの写真・額ぶち・お皿・矢印・ながれ星を書き出す）。猫とお菓子は絵の上に別に置くので、場面には描かない
  - 1 ページは 3 行まで、1 行は全角 15 字くらい。はみ出しは `-playtestOnly stories` が全ページ調べる（画像も `story<番号>_<ページ>.png` に残る）
  - お話を増やすとき: `Stories.All` に足す（猫ごとに続けて並べ、最後のお話は末尾のまま）。本だなの写真は `generate_story_pictures.py` の `COVERS` に同じ順で 1 件足し、`BuildStories` の並びも合わせる。既読は並びの番号で記録するので、公開後は途中に差しこまない
- [x] 星で開くお店（パティスリー）: いちご パティスリー（はじめから）→ うみべの カフェ（星 15）→ さくらの ちゃや（35）→ ほしぞらの おしろ（60）。背景・クロス・タイトルの日よけ・ただようもの（あわ / 花びら / 星）が変わり、遊びの中身は同じ。一覧は `Shops.cs`、選ぶ画面は `ShopPicker.cs`（タイトルの「おみせ」）。ステージのクリアで届いたら結果の画面で、前から星が足りている人にはタイトルで、かぎが外れるところを見せる
  - 店内の絵は Blender で 3D の模型を組んで描く。部品は `shop_kit.py`、お店は `render_shops.py`。`Blender -b -P ArtSource/scripts/render_shops.py -- <出力先> [店] [時間 0,1,2] [大きさ%]`（40% なら 1 枚 5 秒、100% で約 1 分）→ `python3 ArtSource/scripts/generate_shop_backdrops.py <出力先>`（テーブルと奥のケーキを重ね、選ぶ画面の写真も作る）。クロスは `generate_cloth.py`、日よけは `generate_panels.py AwningSea` など
  - 物の場所は、絵の中の座標（幅 548 の縮小版）と奥行きで決める（`P(x, y, 奥行き)`）。遊んでいる間は上の中央がカードで隠れるので、お店らしさは左右とクロスで出す
  - 絵は `Resources/Shops` に置き、選んだお店の分だけを読みこむ（`ShopTime.LookOf`）。昼・夕方・夜の進み方はどのお店も同じ
  - お店を増やすとき: `render_shops.py` の `SHOPS`、`generate_shop_backdrops.py` の `TABLE`、`generate_cloth.py` の `CLOTHS`（昼と「〜Night」）、`Shops.All` に 1 件ずつ足す。確認は `-playtestOnly shops`
- [x] テーブルクロスとお店の時間（`ShopTime.cs`）: ステージ 1〜10 は昼 + ピンクのチェック、11〜20 は夕方 + ミントの水玉、21〜30 は夜 + 星。エンドレスは 60 投ごとに進み、タイトルと選択画面は本当の時刻に合わせる。絵は `generate_cloth.py`（クロスとリボンの線）と `generate_backdrop_times.py`（`Backdrop.png` から夕方と夜を作る。奥のケーキは明るいまま）。クロスは奥のケーキの下を通ってカウンターの端まで敷く（手前で切ると、そこまでしか飛ばないように見える）。そのため奥のケーキは切り抜き（`BackCake*.png`）をクロスの上に重ねてあり、お菓子が当たると揺れる（`BackCake.cs`。消えはしない）。種類を増やすときは `ShopTimes` / `Cloths`（`Phase1SceneSetup.cs`）に足す。確認は `-playtestOnly time`
- [x] おかしずかん（`Zukan.cs`）: 育つ順に 11 種類 + にじいろマカロン。まだ出会っていないものは影（`UISilhouette.shader`）。手元に出る・合体で作る・箱から出ると記録し、自分で作ったときだけ画面の上でも知らせる。タイトルとポーズから開く。前から遊んでいる人は、クリア済みのステージに出てくるお菓子を最初から記録済みにする。確認は `-playtestOnly zukan`
- [x] 結果の画面: エンドレスは得点が数え上がり、いちばん大きく育ったお菓子（パーティーになったらその回数）を見せ、記録更新なら紙ふぶき。ステージの失敗では、届けられなかった注文を絵で見せる（`StageFlow.FillResultBox` / `CountScore`）。確認は `-playtestOnly result`
- [x] 遊んでいる間の BGM「ぽいっと マーチ」（`python3 ArtSource/scripts/generate_bgm_play.py`。ハ長調、40 小節 約 81 秒）。タイトルとステージ選択は「おかしの カフェ」。切り替えは `Music.cs`（`StageFlow.Playing` で決まり、前の曲が小さくなってから次の曲が頭から始まる）。確認は `Playtest` の `CheckMusic`
- [x] BGM「おかしの カフェ」（`python3 ArtSource/scripts/generate_bgm.py`。ハ長調、32 小節 約 83 秒でつなぎ目なくくり返す）。再生は `Music.cs`: リトライしても途切れない、ポーズ中とクリアの音の間は小さくなる、ほかのアプリで音楽を聴いているときは鳴らさない
- [x] 音楽・効果音の入り切り（ポーズ画面とステージ選択。`SoundToggle.cs` / `SoundSettings.cs`、端末に保存）
- [x] タイトル画面（`TitleView.cs`）: ロゴは `generate_logo.py`（「ぽ」の丸と「！」の点はマカロン、「っ」の上に猫）。奥のケーキの下にロゴ、手前の猫たちへお菓子を投げて見せる。並べ方は画面の縦横比に合わせて毎コマ決める。縦長の画面で見える背景の描き足し部分は、日よけで隠す
  - はじめての人（ステージ 1 の星がなく、お手本も見ていない）は、START で選択画面を通らずにステージ 1 へ
- [x] 振動（`Haptics.cs`、iPhone は `Plugins/iOS/Haptics.mm`）: 合体（大きいほど強い）・箱が開く・ねこパンチ・パーティー・クリア・ゲームオーバーだけ。ぶつかる・投げるでは震えない。ポーズ画面で切れる。Android の許可（VIBRATE）は `Handheld.Vibrate` の参照があると Unity が自動で書き足す
- [x] あそびかた: 絵 4 つの説明（タイトルとポーズから開く。ことばは `TitleView.HowTo`）と、ステージ 1 のお手本（肉球が動き、本物の点線も一緒に動く。1 回投げたら終わり）。もう一度見るにはタイトルの「あそびかた」→「やってみる」
- [x] パネルとボタンを「ぷっくり・ふわふわ」に（`generate_panels.py`）。ふち = 絞ったクリーム、面 = いちごのグミ、中 = ステッチ入りのクッション、ボタン = キャンディ。**カードは大きさごとに 1 枚の絵**なので、大きさを変えるときは生成スクリプトの `CARDS` と `Phase1SceneSetup.cs` の両方を直す（違うと組み立てでエラーが出る）。ボタンは押すとむにっとつぶれる（`Squish.cs`）
- [x] すべてのパネルの右上に ×（`CreatePanel` が自動でつける）。動きは Android の「戻る」と同じ `PauseMenu.Back`: いちばん手前のパネルを閉じて 1 つ前へ。プレゼントは箱が開いてから出る。確認は `Playtest` の `CheckClose`
- [x] HUD の文字を、ロゴと同じ丸い書体（M PLUS Rounded 1c）に統一
- [x] タイトルとお手本だけの確認: `Playtest.Run` に `-playtestOnly title` を付ける
- [x] ボタンを押す音（`UiSound.cs`、`Button_*.wav`）: ふつう / 進む / 閉じる / 使えない の 4 種類。シーンを読み直しても途切れないよう、BGM と同じくシーンをまたいで残る。新しいボタンは自動で「ふつう」になり、変えるときは `Phase1SceneSetup.ButtonSound` に名前を足す。`Playtest` は、押したボタンの音がちょうど 1 回鳴ったかも調べる
- [x] お菓子どうしがぶつかる音は「ぽんっ」「ぽよん」「ぽこっ」の 3 種類（`Bump_1..3.wav`）。小さいお菓子ほど高く、BGM と同じ音階（ドレミソラ）に乗せる（`SoundPlayer.BumpNotes`）。カウンターに落ちる音は別（`Land.wav`）
  - スマホの小さなスピーカーは 400Hz より下がほとんど出ない。新しい音を作るときは、いちばん強い成分をそれより上に置く
- [x] 合成音は BGM と同じ調の音だけを使う（`generate_sounds.py` の `RUNS`）。効果音を足すときもハ長調にそろえる

---

## 5. Phase 4 — モバイル対応・リリース準備（2 週間）

**Gate 4: ストア申請を押せる状態**

### Week 9: 技術対応

- [ ] iOS / Android 両ビルドを通す（署名・Bundle ID・バージョン設定）
  - [x] Android の書き出し: `Unity -batchmode -projectPath PoittoSweets -buildTarget Android -executeMethod AndroidBuild.Export -androidOut /path/PoittoSweets.apk -quit`。`.aab` にすると Google Play 提出用。`-autoplay` で耐久テスト用（iOS と同じ）
  - [x] コードと素材は iOS と共通。Android だけの違いは「戻る」ボタン（`PauseMenu.Back`）。消音中も鳴らす `AudioSession` は iOS だけ
  - [x] 仮想の Android 端末（Android 16、1080x2400）で、起動・クリア・記録の保存・アプリ切り替えからの復帰・「戻る」・音の出力を確認
  - [x] 音の測定: `adb shell am start -n com.stellacreate.poittosweets/com.unity3d.player.UnityPlayerGameActivity -e unity -audiocheck` → `adb logcat | grep AudioCheck`
  - [ ] Android 実機で確認（重さ・発熱・手触り・スピーカーの音は仮想端末ではわからない）
  - [ ] Google Play 用の署名の鍵を作って保管する（なくすと更新に困る。リポジトリには入れない）
  - [ ] 開いた折りたたみの横広画面で、背景のテーブルの端がギザギザに見える（折り返しで埋めているため。直すなら背景の絵を横に描き足す）
- [ ] Safe Area 対応（ノッチ・ホームバー）+ 複数解像度でのレイアウト確認
- [ ] パフォーマンス: Profiler で Draw Call / 物理負荷を確認。スイーツ 50 個超で古い最小ティアを削除する上限処理（PLAN.md §11）
- [ ] ハイスコア保存（まず PlayerPrefs。クラウドは任意）
- [ ] 発熱チェック: 実機で 15 分連続プレイ（画面は毎秒 60 回。`FrameRate.cs`。熱くなるなら 30 に戻す）

### Week 10: ストア準備

- [x] チュートリアル（初回のみ。ステージ 1 で猫がお手本を見せる。`Tutorial.cs`）
- [ ] （任意）リワード広告の組み込み — 入れる場合は審査要件（プライバシーポリシー等）も同時に
- [ ] アプリアイコン・スクリーンショット・ストア説明文
  - [x] アイコン: `python3 ArtSource/scripts/generate_icon.py`（案は 3 つ。`CHOICE` で選ぶ）→ Unity で `AppIcon.Apply`
  - [x] ホーム画面の名前は「ぽいっと！ｽｲｰﾂ」（スイーツは半角カタカナ。全部全角だと iPhone で「スイ…」と切れる。これなら幅の狭い iPhone SE でも入る。Android の標準的なホーム画面では「ぽいっと…」と切れる）。変えるときは ProjectSettings の productName。ストアに載せる名前は別に決められるので、そちらは全角でよい
- [x] Google Play 用のファイル（.aab）: 環境変数 `POITTO_KEY_DIR` に鍵のフォルダを渡して `AndroidBuild.Export` に `-androidOut …/PoittoSweets.aab -versionCode 番号`。番号は、アップロードするたびに前回より大きくする（2026-12-26 に 2 まで作成）。対応は Android 7（SDK 24）以降。Google Play の自動保護が 24 以上を求めるため。鍵とパスワードはリポジトリの外で保管する。書き出したあとの `Library/Bee` にはパスワードが残るので、人に渡すときは消す
- [ ] Google Play の内部テスト（Play Console → テストとリリース → テスト → 内部テスト。パッケージ名は `com.stellacreate.poittosweets`）。確認用の版が入った端末では、先にアプリを消してから入れる（署名が違うと上書きできない）
- [ ] TestFlight（Apple Developer Program への登録が必要）
- [ ] プライバシーポリシーページの用意
- [ ] 最終テストプレイ（家族・友人など第三者 2 人以上に触ってもらい、チュートリアルなしで投げ方が分かるか確認）
- [ ] ストア申請

---

## 6. 【繰り返し用】スイーツ 1 体の標準制作フロー

ティアごとに毎回このチェックリストを回す（PLAN.md §7.2 / §7.3 準拠）。**1 体 = 1 commit**。

```
参照確認 → モデリング → (テクスチャ) → エクスポート → インポート → Prefab 化 → ゲーム内確認
```

- [ ] 1. image.png と PLAN.md §7.3 のティア別メモを確認
- [ ] 2. Blender でモデリング（500〜2,000 tris。原点 = 底面中心、スケール 1BU = 1m）
- [ ] 3. テクスチャ（Phase 2: 単色 + 仮顔 / Phase 3: 本番ペイント + Face_Atlas）
- [ ] 4. FBX エクスポート → `ArtSource/Sweets/Sweet_T0X_名前.blend` を保存、FBX は `PoittoSweets/Assets/Models/Sweets/`
- [ ] 5. Unity Import 設定（Scale 1 / Mesh Compression Medium / Read-Write Off / Generate Colliders Off / URP Lit）
- [ ] 6. Prefab 化: Rigidbody + Sphere Collider + SweetController をアタッチ、SweetData の prefab 欄に紐付け
- [ ] 7. ゲーム内で確認: 転がり・合成・サイズ感（前ティアの 1.2〜1.5 倍）が正しいか

---

## 7. 直近の To-Do（今日から始める場合）

1. **Phase 0 / Day 1**: Unity Hub → Unity 6 LTS インストール（ダウンロード中に Day 3 の `.gitignore` 準備を先行してよい）
2. PLAN.md §13-4 の宿題: **合成チェーン 8 段階の名称・見た目リストを確定** — Blender 着手（Week 3）までに済んでいればよいが、早いほどブレない
3. 週次レビューの曜日を決めてカレンダーに登録

---

*作成日: 2026-07-28 / 基準: PLAN.md（同日版）*
