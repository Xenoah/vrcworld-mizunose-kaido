# 水ノ瀬街道　Mizunose Kaido

**v0.1.0**　·　Windows PC　·　Unity 2022.3.22f1　·　VRChat Worlds 3.10.7

![朝市の街道を歩く視点](Preview/Morning.png)

飛騨の山間をイメージした、1,000 m 四方の架空の集落です。水路沿いの朝市を抜けて山裾へ。朱の橋を渡ると江戸風の宿場があり、日が暮れると街道の灯籠が舞い上がります。

## ダウンロード

| [この版のリリース](https://github.com/Xenoah/vrcworld-mizunose-kaido/releases/tag/v0.1.0) | サイズ |
|---|---:|
| [Mizunose-Unity-v0.1.0.zip](https://github.com/Xenoah/vrcworld-mizunose-kaido/releases/download/v0.1.0/Mizunose-Unity-v0.1.0.zip) | 285.60 MB |

初回保存と同一のシーンに、ClientSim用の入力設定を反映。現代と江戸の両地区、朝市、橋と桟橋、夜の切替、歩行者、荷駄馬、車両を収録。

## はじめに

1. **Mizunose-Unity-v0.1.0.zip** を新規フォルダに丸ごと展開します。Unity本体とSDKを別途用意してください。
2. VRChat Creator Companion から **World** を既存プロジェクトとして追加し、Base と Worlds の **3.10.7** を復元します。
3. Unity **2022.3.22f1** で World を開き、初回インポートが完了したら **Assets/Hida/Mizunose.unity** を開きます。
4. ClientSim を有効にして Play。キーボードとマウスで散策できます。SDKが見つからない場合はシーンを上書きせず、依存関係を確認してください。

Gitに収録したのは制作ソースです。GitHub の Code → Download ZIP やリリース下部の Source code には、大容量のシーンや画像がありません。上の配布用ZIPには該当する版のソースも収録しています。

## 散策

水路の石蓋から通りの店に入れます。南へ下れば湖、朱の橋を渡れば茅葺きの宿場です。朝市・桟橋・展望台の札で朝と星夜を切り替えられます。乗り物は景観の演出で、時刻と交通は各クライアントで動きます。

## 編集と照合

- Unity版の展開先には Source の保存形状、Tools の生成処理、World/Assets の素材と制御コードがあります。Editor と .meta を残してください。シーンの散策に再生成は不要です。
- Windows PowerShell の `Get-FileHash -Algorithm SHA256 <ZIP名>` で [照合表](SHA256SUMS.txt) と比較できます。展開直後はそのフォルダで `python -B verify.py`（Python 3.9以上）を実行できます。
- 生成処理は既存ファイルを更新します。実験する場合はZIPの別の複製を使い、`python -B Tools/district.py` でSourceの実寸形状と経路を再計算します。保存済みシーンに自動反映はされません。編集前のコピーも残してください。
- 公開版にUnityやVRChat SDK本体、SDK由来のサンプル、ローカルビルド、個人設定、制作ログは同梱していません。Git LFSは不要です。

[変更履歴](CHANGELOG.md)　·　[素材と配布範囲](CREDITS.md)　·　[VRChat Creator Docs](https://creators.vrchat.com/getting-started/)
