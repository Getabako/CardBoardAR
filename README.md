# CardBoardAR — ARホビーロボット プロトタイプ

ASHIOTO 2026 応募作「ARホビーロボット」のプロトタイプ（Unity / AR Foundation）。

スマホのカメラで机や床の平面を認識し、タップした場所に AR ロボットを配置して、
その平面の上を歩かせる、を最初のゴールとしている。

## 環境

- Unity **6000.3.10f1**
- AR Foundation 6.3.3（ARCore / ARKit）
- XR Interaction Toolkit 3.3.1
- ベース: AR Mobile テンプレート

## このプロジェクト独自の実装

`Assets/Scripts/` 配下：

- **RobotARController.cs**
  タップした検出平面上にロボ（仮：Capsule）を1体配置し、以降のタップ地点へ
  「検出平面の上を歩いて」移動させる簡易コントローラ。
  テンプレ同梱の「タップで形状を置くスポナー」は実行時に自動無効化する。
- **SimEnvironmentSkin.cs**
  XR Simulation のデフォルト環境（灰色の部屋）を、デモ動画向けに
  木目の机・床へ実行時に着せ替える。テクスチャは `Assets/Resources/Textures/`。

## 開発メモ

- 実機なし検証は **XR Simulation** を使用（Play 中に Game ビューで右クリック長押し＋WASD で
  仮想カメラを動かし、床をスキャンして平面を出す）。
- まずは「平らな1面の上を歩く」だけを成立させる。高低差（机と床の段差）は次段階。
- Unity 起動時に出る `InputSystem.onBeforeUpdate` の NullReferenceException は
  Unity 本体の既知の無害な起動時例外（動作に影響なし）。

## 開発支援

mcp-unity（CoderGamester版, port 8090）でエディタを外部操作している。
