# ストアの準備

- `掲載文.md` … アプリ名、説明文、キーワード
- `site/poitto-sweets/` … プライバシーポリシー。このフォルダーごと会社のサイトのいちばん上に置くと、https://stella-create.co.jp/poitto-sweets/privacy/ で開く。
  場所を変えるときは、`About.PolicyUrl` と `掲載文.md` と `Google_Playの答え方.md` も直す
- `Google_Playの答え方.md` … Play Console の質問の答え
- `google/` … 画面写真 8 枚、フィーチャー グラフィック（1024x500）、アイコン（512x512）。作り直しは
  `python3 ArtSource/scripts/generate_store.py 自動テストの画面写真のフォルダ`
