<p align="center"><img src="docs/images/icon.png" width="150" alt="Kotoba Quest のアイコン"></p>

<h1 align="center">ことばクエスト（Kotoba Quest）</h1>

<p align="center">絵を見て文字ブロックを並べ、日本語の単語を楽しく覚えるゲームです。<br>Group 5（ドゥック、ホンモ）</p>

![ゲーム画面](docs/images/play-pc.jpg)

## ダウンロード

| 機種 | ダウンロード | 動作環境 |
|---|---|---|
| Windows | [KotobaQuest-Windows.zip](https://github.com/KikyodA/team-dev-group5/releases/latest/download/KotobaQuest-Windows.zip) | 64ビット版 Windows |
| Mac | [KotobaQuest-Mac.zip](https://github.com/KikyodA/team-dev-group5/releases/latest/download/KotobaQuest-Mac.zip) | macOS 12 以降（Apple シリコン・Intel） |
| Android | 準備中 | ― |

これまでのバージョンは [Releases](https://github.com/KikyodA/team-dev-group5/releases) にあります。

## ゲームの紹介

- **JLPT N5 の単語を646語収録。** すべての単語にイラストが付いています。
- **アドベンチャーとチャレンジ。** 4つのステージで20語を学び、次のチャレンジで魔女と対決しながら復習します。
- **5つの言語に対応。** 日本語、ベトナム語、英語、韓国語、中国語から選べます。
- **自分の単語も追加できます。** 好きな単語とイラストを登録して遊べます。

N4〜N1 は準備中です。

## インストール方法

### Windows

1. `KotobaQuest-Windows.zip` をダウンロードします。
2. ZIP ファイルを右クリックし、「すべて展開」を選びます。
3. 展開したフォルダーの `KotobaQuest.exe` をダブルクリックします。

「WindowsによってPCが保護されました」と表示されたら、「詳細情報」→「実行」を選びます。`KotobaQuest.exe` だけを別の場所に移すと動かないので、フォルダーごと置いてください。

### Mac

1. `KotobaQuest-Mac.zip` をダウンロードし、ダブルクリックして展開します。
2. `KotobaQuest.app` を「アプリケーション」フォルダーに移します。
3. `KotobaQuest.app` をダブルクリックします。

「開発元を確認できない」などの警告で開けないときは、一度閉じてから「システム設定」→「プライバシーとセキュリティ」を開き、下のほうにある「このまま開く」を押します。

> 警告が出るのは、このゲームが学校の作品で、有料の開発者署名を付けていないためです。このページからダウンロードしたファイルだけを開いてください。

## 遊び方

1. 最初に言語を選び、「はじめる」を押します。言語は地球のアイコンからいつでも変えられます。
2. 「ステージ」→「N5」を選び、遊びたいステージを選びます。
3. イラストを見て、文字ブロックを正しい順番で答えのマスに入れます。ブロックはドラッグするか、クリック（タップ）して動かします。
4. 間違えると、ブロックが棚に戻って並び替わります。もう一度挑戦しましょう。
5. 5語すべて正解すると、ステージクリアです。

横画面では、手前のブロックを先に動かさないと取れない文字があります。縦画面では、どのブロックでもすぐに取れます。

### チャレンジ（魔女との対決）

- 前の4ステージの20語を、5語ずつ4組に分けて復習します。ヒントはイラストだけです。
- 1組クリアするたびに、魔女の HP が1つ減ります。4組すべてクリアすると勝ちです。
- 制限時間は1組につき3分、ハートは3つです。時間切れか、ハートがなくなると負けです。
- 魔女が文字を取ることがあります。**魔女を3回タップ（クリック）すると取り返せます。**

| アドベンチャー | チャレンジ | クリア | 負け |
|---|---|---|---|
| ![アドベンチャー](docs/images/play-phone.jpg) | ![チャレンジ](docs/images/challenge.jpg) | ![クリア画面](docs/images/clear.jpg) | ![負けの画面](docs/images/lose.jpg) |

### 設定

歯車のアイコンから、BGM・効果音・日本語の発音の音量を調整できます。進み具合は、遊んだ端末に自動で保存されます。

## 開発者向け

1. Unity Hub で Unity 6.6（6000.6.9f1）をインストールします。
2. 「Add project from disk」で `kotoba-quest-unity` フォルダーを選びます。
3. `Assets/Scenes/KotobaQuest.unity` を開き、Play を押します。

配布用のファイルは、Unity のメニュー **Kotoba Quest → Xuất bản tải** から作れます。

要件定義書は [docs](docs) に、素材のライセンスは [ThirdPartyNotices.md](kotoba-quest-unity/ThirdPartyNotices.md) にあります。
