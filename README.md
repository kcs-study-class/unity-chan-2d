# unity-chan-2d

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="LICENSES/UCL3.0/License%20Logo/Others/png/Dark_Silhouette.png">
  <img src="LICENSES/UCL3.0/License%20Logo/Others/png/Light_Silhouette.png" alt="Licensed under Unity-Chan License" width="140">
</picture>

Unity 5.x 時代に配布された「UnityChan2D」パッケージを、Unity 6 (6000.3) で動くように移行した授業用プロジェクトです。

## 動作環境

- Unity 6000.3.8f1 (Unity 6.3 LTS)
- Universal Render Pipeline (2D Renderer)
- TextMeshPro (com.unity.ugui 2.0 に同梱)

## 開き方

1. Unity Hub で「Add project from disk」からこのフォルダーを追加します。
2. Unity 6000.3.8f1 で開きます。
3. `Assets/UnityChan2D/Demo/Scenes/Start.unity` を開いて再生します。

シーンは Start → Loading 1-1 → Intro 1-1 → World 1-1 の順に進みます。Build Settings にこの順で登録済みです。

## 操作方法

| 操作 | キー |
| --- | --- |
| 移動 | ← → / A D |
| ジャンプ | Space |
| スタート画面で開始 | X |

デモのスクリプトは旧 Input Manager (`Input.GetAxis` など) を使うため、Player Settings の Active Input Handling を「Both」にしています。

## フォルダー構成

| パス | 内容 |
| --- | --- |
| `Assets/UnityChan2D/Scripts` | ユニティちゃんの操作スクリプト |
| `Assets/UnityChan2D/Demo` | デモステージ (シーン、プレハブ、スクリプト、音、フォント) |
| `Assets/UnityChan2D/Editor` | Unity 6 への移行ツール |
| `Assets/UnityChan2D/License` | ユニティちゃんライセンスの文書 |
| `Assets/UnityChan2D/Documents` | 元パッケージの説明書 (PDF) |

## Unity 6 への移行で変えたこと

元のパッケージは Unity 5.x 向けのため、そのままでは Unity 6 でコンパイルできません。次の点を直しています。

| 元の書き方 | Unity 6 での書き方 |
| --- | --- |
| `Application.LoadLevel(name)` | `SceneManager.LoadScene(name)` |
| `audio` (Component のショートカット) | `GetComponent<AudioSource>()` |
| `Rigidbody2D.fixedAngle` | `Rigidbody2D.freezeRotation` |
| `Rigidbody2D.velocity` | `Rigidbody2D.linearVelocity` |
| `BoxCollider2D.center` | `BoxCollider2D.offset` |
| `FindObjectOfType<T>()` | `FindFirstObjectByType<T>()` |
| `FindObjectsOfType<T>()` | `FindObjectsByType<T>(FindObjectsSortMode.None)` |
| `GUIText` (2019.3 で削除) | TextMeshPro (`TMP_Text` / `TextMeshProUGUI`) |

GUIText は Canvas (Screen Space - Overlay) 上の TextMeshProUGUI に置き換えました。フォントは同梱の `slkscrb.ttf` から作った TMP フォントアセットを使います。

タグ (`DamageObject`)、レイヤー (`Ground`、`Player`)、Sorting Layer (`Coin`、`Block`、`UI`) は元パッケージの設定に合わせて追加しています。

元パッケージは Unity 4.3 形式で、`.meta` がバイナリで入っています。そのため取り込み時に `.meta` が作り直され、GUID とスプライトの分割設定が失われていました。各アセットの GUID と、テクスチャのスプライト分割・Pixels Per Unit・Filter Mode (Point) は、元パッケージの値に戻しています。

### 移行ツール

元のパッケージから移行し直すときは、メニュー「KTC/UnityChan2D」の項目を番号順に実行します。

1. TMP Essential Resources を取り込む
2. タグ・レイヤー・ビルドシーンを設定する (Active Input Handling も Both にする。変えたときは Editor を再起動する)
3. GUIText を TextMeshPro に置き換える

## ライセンス

このリポジトリに含まれるユニティちゃんのデータは「ユニティちゃんライセンス条項」に従います。詳しくは [LICENSE](LICENSE) を読んでください。

- [ユニティちゃんライセンス条項 3.0 (日本語)](LICENSES/UCL3.0/JP_Unity-Chan%20License%20Terms%20and%20Condition_UCL3.0.pdf)
- [Unity-Chan License Terms and Conditions 3.0 (English)](LICENSES/UCL3.0/EN_Unity-Chan%20License%20Terms%20and%20Condition_UCL3.0.pdf)
- [ライセンスロゴとガイドライン](LICENSES/UCL3.0/License%20Logo/)

© Unity Technologies Japan/UCL
