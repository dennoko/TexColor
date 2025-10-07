TexColor: Unity Texture Color Adjustment Extension

Overview
- Native C++ DLL (OpenCV) provides fast HSV color adjustments (phase 1 baseline), extensible to gamma, tone-curve, masks, etc.
- Unity Editor extension (C#) calls the DLL via P/Invoke and provides an EditorWindow UI.

Folders
- native/: C++ sources and CMake project to build TexColor.dll
- unity-package/: Drop-in Unity folder; copy unity-package/Assets/TexColor into your Unity project's Assets

Quick Start
1) Build the native DLL
   - See native/BUILD_WINDOWS.md
2) Copy Unity package
   - Copy the folder unity-package/Assets/TexColor into YourUnityProject/Assets/
3) Open Unity
   - Window > TexColor > Texture Adjuster (EditorWindow)

Current Status (Phase 1)
- Implemented tc_get_version and tc_process_hsv (RGBA32 8-bit) pipeline
- Editor UI with HSV sliders and live preview for Texture2D assets
- Added Gamma (tc_process_gamma) and Tone Curve (tc_process_tonecurve) processing
- Save-as-new texture into Assets

What to copy into Unity
- Copy only this folder: unity-package/Assets/TexColor
- Target path in your Unity project: YourUnityProject/Assets/TexColor
- After copying, place the built TexColor.dll into Assets/TexColor/Plugins/x86_64 if not present.

Roadmap (next)
- Gamma and Tone Curve (LUT) via DLL
- Masked blending and Color Range Picker
- Unsharp Mask and Denoise
- Layered non-destructive workflow
- HDR (float) support and LUT export

---

# 日本語の説明 (Japanese Translation)

TexColor: Unity テクスチャ色調整拡張

概要
- 高速な HSV 色調整を C++ DLL（OpenCV 対応）で実装し、P/Invoke を通して Unity Editor から呼び出します。
- Unity 側は EditorWindow でスライダー操作とプレビュー、PNG 保存を提供します。

フォルダ構成
- native/: C++ ソースと CMake プロジェクト（TexColor.dll をビルド）
- unity-package/: Unity にコピーするためのフォルダ。unity-package/Assets/TexColor をプロジェクトにコピーします

クイックスタート
1) ネイティブ DLL をビルド
   - native/BUILD_WINDOWS.md を参照（vcpkg + CMake 推奨）
2) Unity パッケージをコピー
   - unity-package/Assets/TexColor フォルダを、Unity プロジェクトの Assets にコピー
3) Unity を起動
   - Window > TexColor > Texture Adjuster からウィンドウを開く

現在のステータス（フェーズ 1）
- tc_get_version と tc_process_hsv（RGBA32, 8-bit）を実装
- エディタ UI（HSV スライダー、プレビュー、PNG 保存）

Unity にコピーするフォルダ
- コピーするのは unity-package/Assets/TexColor フォルダのみ
- コピー先は YourUnityProject/Assets/TexColor
- ビルドした TexColor.dll を Assets/TexColor/Plugins/x86_64 に配置（未配置の場合）

今後のロードマップ（抜粋）
- ガンマとトーンカーブ（LUT）: 実装済み（UI/パイプライン統合も完了）
- マスク適用とカラーレンジ・ピッカー
- アンシャープマスクとデノイズ
- 非破壊レイヤーワークフロー
- HDR（float）対応と LUT 出力
