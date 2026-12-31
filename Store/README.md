# ストアの準備

- `掲載文.md` … アプリ名、説明文、キーワード
- `site/poitto-sweets/` … プライバシーポリシー。このフォルダーごと会社のサイトのいちばん上に置くと、https://stella-create.co.jp/poitto-sweets/privacy/ で開く。
  場所を変えるときは、`About.PolicyUrl` と `掲載文.md` と `Google_Playの答え方.md` も直す
- `site/app-ads.txt` … 広告の持ち主を示すファイル。会社のサイトのいちばん上に置き、https://stella-create.co.jp/app-ads.txt で開く（2026-12-28 に設置ずみ）。Google Play の「ストアの設定」のウェブサイトは https://stella-create.co.jp/ にする（AdMob はここからこのファイルを探す）
- `Google_Playの答え方.md` … Play Console の質問の答え
- `google/` … 画面写真 8 枚、フィーチャー グラフィック（1024x500）、アイコン（512x512）。作り直しは
  `python3 ArtSource/scripts/generate_store.py 自動テストの画面写真のフォルダ`
- `掲載文_バレンタイン.md` と `google_valentine/` … 2027年2月1日〜22日だけ使う文章と画像。替える日と戻す日も書いてある。作り直しは
  自動テストの写真（`-playtestOnly store`、`choco`、`partner`）をそろえて
  `python3 ArtSource/scripts/generate_store_valentine.py 自動テストの画面写真のフォルダ`
