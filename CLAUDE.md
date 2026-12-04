# Dojin — 同人誌を完成させるゲーム（仮題）

## 呼び名と話し方
- アシスタントは **Five**、ユーザーは **Litasan**。返事は日本語で簡潔に。
- 進め方は `five-game-dev` スキルに従う（turn 制、仕様書が正本、経緯は別）。

## チーム
- Litasan（判断・決定）、素材制作スタッフ、Five の三者。
- Five の範囲：コーディング全部、届いていない素材の仮作成（そのまま本番になることもある）、未決仕様の提案、数値バランスの一次設計、ADV などのテキスト。決めるのは Litasan。
- **絵素材の Unity への実装とアニメーションの実装は外部制作者さんに任せる**（2026-12-03、Litasan 決定）。Five は取り込み・配置・動きを作らず、コード側（流れ・数値・動きを流すきっかけの合図）で支える。必要な合図や欄は、外部制作者さんから Litasan 経由で頼まれたら足す。

## 書類
- 仕様書（正本）：`spec/Dojin_仕様書.md`
- 経緯：`spec/経緯.md`
- 元の指示書：`書類/<日付>/実装指示書.txt`

## 外部素材
- `外部素材/`（プロジェクト直下。Assets の外）の中で、**フォルダ名の数値が最も大きいフォルダ**を常に使う（例 `外部素材/261127`）。
- 更新は Litasan から伝えられる。②-1 の素材の取り込みは外部制作者さんが行う（2026-12-03 から。下の取り込み先・組み方の記録は、これまでの経緯として残す）。
- 新しいフォルダに一部の素材しか入っていないことがある（例：261128 は `in_chara.psb` だけ）。そのときは、入っていない素材は前のフォルダのものを使い続ける。
- **外部素材は ②-1（原稿を描く画面）だけで使う**。ほかの画面は `Assets/Art/Temp` の仮素材で組む。
- 取り込み先：UI `Assets/Art/UI`（PNG と `layout.json`、背景 `bg.png`）、キャラ `Assets/Art/Chara/chara_baked_x035.psb`、フォント `Assets/Art/Fonts`（TMP の動的フォントアセットも同じ場所）。動的フォントは保存するときとプレイを終えたときに中身を空に戻す（`Assets/Editor/DynamicFontKeeper.cs`）。git に毎回差分が出ないようにするため。
- 素材に付いてくる仕様メモ（`UI_仕様共有.md`、`キャラ_仕様共有.md`）に従って組む。`layout.json` の名前と PNG の名前が違うもの（Phon→phone、textwind0→textwind01、tekixtwin03→textwind03）は、最初の組み立てのときにビルダーの `FileOf` で直した。
- フォント：DelaSukoGothic（カレンダーの数字）、なぎの（カレンダーの中の文字）、M+A1 medium-24-1.2（本文）。

## 環境
- Unity **6000.6.10f1**、2D、**URP**（17.6.0）、Input System 1.20.1、uGUI 2.6.0（TextMeshPro 同梱）
- **Unity CLI 1.1.0** と **Pipeline 1.0.1** で Editor に接続済み。
  - `unity status --json` で接続を確かめる（port 7800）。
  - `unity recompile` でコンパイルエラーを確かめる。`unity command` で Editor に命令を送る。
- プロジェクトは `C:\UnityDev\Dojin`（2026-12-03 に OneDrive の中から移した。同期フォルダには置かない）。
- Windows 11。シェルは PowerShell（Git Bash も可）。

## コードとシーン
- `Assets/Scripts`：`Core`（状態・ロジック）、`Data`（GameBalance）、`UI`（画面）、`GameFlow.cs`（流れ）。
- **画面は `Assets/Prefabs` のプレハブ**で、Unity 上で直接直す（外部制作者も配置を直す）。シーン `Assets/Scenes/Main.unity` はプレハブを置いて `GameFlow` でつなぐだけ。
  - `DrawScreen`（②-1）…中に `Character`（psb のキャラ）と `DayResult`（今日の成果）が入れ子。
  - `TempScreen`（行動選択・仮 HUD・ほかの行動の結果）、`Overlay`（全画面パネル）。
  - 見た目・配置の直しはプレハブを開いて行う。シーン側で上書き（オーバーライド）しない。
- ビルダー `Assets/Editor/MainSceneBuilder.cs`（`Dojin/Setup/Build Scene And Prefabs (first time only)`）は最初の一度だけ使った（2026-12-03）。`Assets/Prefabs` があると実行しない。
- （2026-12-03 までの記録。今は外部制作者さんが行う）素材が更新されたら、画像の差し替えはプレハブの中で行う。psb のキャラを組み直すときは、ビルダーの `BuildPsbCharacter` の考え方（psb のレイヤーの位置と重なり順を読んで並べる、`DrawCharacterRig` が動かす）で `Character` プレハブだけを作り直す。レイヤーの確認は `Dojin/Test/Dump PSB`（`Temp/psb_dump` に書き出す）。
- 数値は `Assets/Data/GameBalance.asset`。シミュレーターは `Dojin/Test/Balance Sim`（コードの初期値で測る）。

## テストの回し方
- `unity command script recompile` → `script recompile_status` が completed になるまで待つ。
- プレイ：`unity command editor.playmode start`。操作は `unity command editor invoke_menu --path "Dojin/Test/..."`（Press Overlay、Choose Draw など、Force Event、Phone=見る、Skip、Press Result、Speed x10、Log State）。
- 撮影：`unity command capture game_view --output-path Screenshots/xxx.png`（`Screenshots/` は git に入れない）。状態は `unity command console get` の `[T]` の行。
- `unity command script eval --code "..."` が使える（OneDrive の中にあったときは、パスの日本語のせいで失敗していた。移したあと 2026-12-03 に確認）。中を調べるのに使う。プレイ中の操作は今までどおりテスト用メニューで。
- メニューのパスは英字にする。

## 共同編集（2026-12-03〜）
- 外部制作者さん（その人も Claude を使う）と GitHub `LitasanX/Dojin`（非公開）で共同編集する。手順と役割は `書類/共同編集の手順.md`（外部制作者さんとその Claude も読む）。
- 外部制作者さんの担当は ②-1 の `DrawScreen`・`Character` プレハブと `Assets/Art/UI`・`Assets/Art/Chara` の素材、**UI の動き `Assets/Art/Anim`**（Animator。2026-12-03 から）、キャラの動きの数値（`DrawCharacterRig` のインスペクター）。絵素材の実装とアニメーション（UI もキャラも）は全部外部制作者さん。Five はそこの配置・見た目・動きを変えない（変えたいときは Litasan に相談）。Five は「いつどの動きを流すか」（Animator のパラメーター：ボタン `Hover`/`Press`/`Interactable`、スマホ `Ringing`/`Shown`）を受け持つ。選択肢を出す 0.2秒（`DrawScene.ChoiceDelay`）は外部制作者さんの動きの前提なので、変えるときは伝える。パラメーター名は外部制作者さんとの約束なので変えない。
- Five がプレハブ・シーン・画像を直すときも、直す前に `git lfs locks` を見て、ほかの人がロックしていないか確かめる。push は Five が行ってよい（Litasan 了承、2026-12-03）。コミットしたら push まで行う。ロックも Five が行ってよいが、実行できないときは Litasan にコマンドを渡す。
- 作業を始める前に、Litasan に最新を受け取ったか（pull）確かめる。

## git
- `git init` 済み、Unity 用 `.gitignore` あり。コミットは turn の区切りで（タグ `turn-N`）。
- **Dojin フォルダだけのリポジトリ**（リモートは GitHub `LitasanX/Dojin`、ブランチは `master`）。ほかのプロジェクト（HackSlashGuild など、`ドキュメント/Roblox/` の下）とは別。git の操作は必ず Dojin のフォルダで行い、ほかのリポジトリの履歴・設定と混ぜない。
- `core.autocrlf=false`（Unity の LF をそのまま入れる）。

## 今の状態（2026-12-03 時点。新しいセッションはここから読む）
- **turn:1（コアループの試作）を実装中**。一周（行動選択 → 原稿を描く／ほかの行動 → 入稿判定 → リザルト、3ステージ）は動く。
- ②-1 は外部素材 261202 で組み直し済み。**Litasan のテストプレイ待ち**（感想をもらったら直す）。
- 外部制作者さんの依頼（②-1：髪のハイライト、キャラの黄色い影、アイテムのオレンジの影、通知のときだけスマホと暗転）を実装済み（2026-12-03）。影は `SilhouetteShadow`＋シェーダー `Dojin/UI Silhouette`（`Assets/Shaders`）で、プレイ中だけ出る。
- 共同編集の準備は完了：画面はプレハブ、`C:\UnityDev\Dojin` に移した、GitHub `LitasanX/Dojin` に push 済み、Git LFS（ロック）、手順書 `書類/共同編集の手順.md`、外部制作者さんを招待済み、相手の準備も完了（2026-12-03）。
- 手元と GitHub は同じ（未コミットの変更なし）。turn:1 の区切りのタグ `turn-1` はまだ打っていない（turn が終わったら打つ）。
- 残っていること：
  - Litasan のテストプレイの感想を受けて直す。
  - 確かめていないこと（経緯の turn:1）：21:9 の見え方、マウスで押したときの手ざわり、ステージ2・3 と全クリアまでの通し。
  - 未実装：カレンダーの紙をめくる演出（未決事項）。
  - 未決事項は仕様書の「未決事項」。turn:1 の区切りで Litasan に案を出す。
