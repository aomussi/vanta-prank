# VANTA

Windows 用のドッキリ演出ツールです。架空の設定メニューや白い円を表示できます。ゲームへの接続や入力の自動操作は行いません。

## ダウンロード

このページの **Releases** から用途に合わせて ZIP を選び、すべて展開してください。

| 配布ファイル | できること | 動作環境 |
| --- | --- | --- |
| VANTA-Windows.zip | 画面の上にメニューや架空のキャラクター枠を表示 | Windows 10 / 11、.NET Framework 4.8 |
| VANTA-Replay-Windows.zip | 保存済みの録画に枠を重ねて MP4 に出力、全画面再生 | Windows x64、.NET Framework 4.8、Python 3.11、NumPy、OpenCV、FFmpeg、FFprobe |

### VANTA 2.1
VANTA.exe を開いて「今すぐ表示」を選びます。表示数は自動または 0〜3 体。枠の動きは架空です。[操作ガイド](Overlay/README.txt)

### Replay 1.0
VANTA-Replay.exe を開いて「動画を作成」→「試写」でサンプルを確認できます。自分の録画では最初に対象を囲みます。追従がずれたら「位置補正」を使ってください。[環境準備と操作ガイド](Replay/README.txt)

| キー | 操作 |
| --- | --- |
| F6 | 表示切替 |
| F7 | メニュー |
| F8 | ネタばらし |
| F9 | Replay の待機中に再生・終了 |
| Ctrl + Shift + Q | VANTA を終了 |

キーが重なるため、片方ずつ起動してください。デモは Releases の MP4 から確認できます。

## ビルド
Windows の PowerShell で対象のフォルダーを開き、`.\build.ps1` を実行します。実行ファイルは未署名です。配布物の SHA-256 は Releases の SHA256SUMS.txt で確認できます。

非公式のジョークソフトです。各サービスのルールを守り、録画や画面共有時には映り込む情報を確認してください。
