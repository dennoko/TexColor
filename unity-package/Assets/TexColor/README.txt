TexColor Unity Package

Copy this folder (Assets/TexColor) into your Unity project's Assets.

Contains:
- Editor/
  - TexColorWindow.cs : EditorWindow UI
  - TexColorNative.cs : P/Invoke wrapper
  - TextureUtils.cs   : Utility helpers
- Plugins/x86_64/
  - TexColor.dll      : Place the built native plugin here
  - TexColor.dll.meta : Plugin import settings for Windows x86_64

Open via menu: Window > TexColor > Texture Adjuster
