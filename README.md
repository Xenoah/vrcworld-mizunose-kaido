# 水ノ瀬街道　Mizunose Kaido

**v1.0.0**　·　Windows PC　·　Unity 2022.3.22f1　·　VRChat Worlds 3.10.7

![朝市の街道を歩く視点](Preview/Morning.png)

飛騨の山間をイメージした、1,000 m 四方の架空の集落です。水路沿いの朝市を抜けて山裾へ。朱の橋を渡ると江戸風の宿場があり、日が暮れると街道の灯籠が舞い上がります。

## ダウンロード

| [この版のリリース](https://github.com/Xenoah/vrcworld-mizunose-kaido/releases/tag/v1.0.0) | サイズ |
|---|---:|
| [Mizunose-Unity-v1.0.0.zip](https://github.com/Xenoah/vrcworld-mizunose-kaido/releases/download/v1.0.0/Mizunose-Unity-v1.0.0.zip) | 232.43 MB |
| [Mizunose-Blender-v1.0.0.zip](https://github.com/Xenoah/vrcworld-mizunose-kaido/releases/download/v1.0.0/Mizunose-Blender-v1.0.0.zip) | 323.47 MB |

第6版。8軒の入店経路、5軒の計9席、朝市22区画、時代の異なる2地区、アスファルトと室内の陰影を整備。歩行者8人の足元を補正。朝市・桟橋・展望台で昼夜を切り替えられます。

## はじめに

1. **Mizunose-Unity-v1.0.0.zip** を新規フォルダに丸ごと展開します。Unity本体とSDKを別途用意してください。
2. VRChat Creator Companion から **World** を既存プロジェクトとして追加し、Base と Worlds の **3.10.7** を復元します。
3. Unity **2022.3.22f1** で World を開き、初回インポートが完了したら **Assets/Hida/Mizunose.unity** を開きます。
4. ClientSim を有効にして Play。キーボードとマウスで散策できます。SDKが見つからない場合はシーンを上書きせず、依存関係を確認してください。

Gitに収録したのは制作ソースです。GitHub の Code → Download ZIP やリリース下部の Source code には、大容量のシーンや画像がありません。上の配布用ZIPには該当する版のソースも収録しています。

## 散策

水路の石蓋から通りの店に入れます。南へ下れば湖、朱の橋を渡れば茅葺きの宿場です。朝市・桟橋・展望台の札で朝と星夜を切り替えられます。乗り物は景観の演出で、時刻と交通は各クライアントで動きます。

| 水路と店先 | 宿場 |
|---|---|
| ![朝の水路](Preview/Canal.png) | ![寄棟の宿場](Preview/PostTown.png) |
| ![灯籠](Preview/Lanterns.png) | ![星の湖](Preview/Lake.png) |

そば屋・木工民芸店・喫茶・旅館は各2軒。朝市22区画は屋外販売です。指定された9席では「座る」で着席し、移動で解除できます。私邸と土蔵は閉じています。

## Blender

**Mizunose-Blender-v1.0.0.zip** には元画像60枚、撮影座標、形状データ、生成スクリプトと原本が入っています。Art/Mizunose06.blend が朝、Art/Mizunose06-Yoru.blend が星夜です。制作はBlender 4.3.2。人物と乗り物の動作はUnity側にあります。

## 測定の範囲

制作時の物理試験は17経路、22,675点で床の欠落・上体の閉塞0件。第6版の各段階でClientSimの歩行を68区間、往復込み4,555.17 m確認しました。速度を指定した区間ごとの試験です。朝市では描画負荷が高めです。近距離では人物や植生の簡略化、足滑りが見られます。VRChat実クライアント、VR機器、複数人、Questでの動作は未確認です。

## 編集と照合

- Unity版の展開先には Source の保存形状、Tools の生成処理、World/Assets の素材と制御コードがあります。Editor と .meta を残してください。シーンの散策に再生成は不要です。
- Windows PowerShell の `Get-FileHash -Algorithm SHA256 <ZIP名>` で [照合表](SHA256SUMS.txt) と比較できます。展開直後はそのフォルダで `python -B verify.py`（Python 3.9以上）を実行できます。
- 生成処理は既存ファイルを更新します。実験する場合はZIPの別の複製を使い、`python -B Tools/district.py` でSourceの実寸形状と経路を再計算します。保存済みシーンに自動反映はされません。編集前のコピーも残してください。
- 公開版にUnityやVRChat SDK本体、SDK由来のサンプル、ローカルビルド、個人設定、制作ログは同梱していません。Git LFSは不要です。

[変更履歴](CHANGELOG.md)　·　[素材と配布範囲](CREDITS.md)　·　[VRChat Creator Docs](https://creators.vrchat.com/getting-started/)
