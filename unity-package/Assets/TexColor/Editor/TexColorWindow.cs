using UnityEditor;
using UnityEngine;
using System.IO;

namespace TexColor.Editor
{
    public class TexColorWindow : EditorWindow
    {
        private Texture2D _source;
        private Texture2D _preview;
        private float _hueDelta;
        private float _satScale = 1f;
        private float _valScale = 1f;
        private string _dllVersion = "(n/a)";

        [MenuItem("Window/TexColor/Texture Adjuster")]
        public static void ShowWindow()
        {
            var win = GetWindow<TexColorWindow>();
            win.titleContent = new GUIContent("TexColor");
            win.minSize = new Vector2(400, 300);
            win.RefreshDllVersion();
        }

        private void RefreshDllVersion()
        {
            _dllVersion = TexColorNative.GetVersion();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("TexColor DLL Version: ", _dllVersion);

            _source = (Texture2D)EditorGUILayout.ObjectField("Source Texture", _source, typeof(Texture2D), false);
            _hueDelta = EditorGUILayout.Slider("Hue (deg)", _hueDelta, -180f, 180f);
            _satScale = EditorGUILayout.Slider("Saturation", _satScale, 0f, 2f);
            _valScale = EditorGUILayout.Slider("Value", _valScale, 0f, 2f);

            using (new EditorGUI.DisabledScope(_source == null))
            {
                if (GUILayout.Button("Preview"))
                {
                    GeneratePreview();
                }
                if (_preview != null)
                {
                    GUILayout.Label("Preview:");
                    var rect = GUILayoutUtility.GetRect(256, 256, GUILayout.ExpandWidth(true));
                    if (_preview != null)
                        EditorGUI.DrawPreviewTexture(rect, _preview, null, ScaleMode.ScaleToFit);
                }

                if (_preview != null)
                {
                    if (GUILayout.Button("Save As New Texture"))
                    {
                        SaveAsNewTexture();
                    }
                }
            }
        }

        private void GeneratePreview()
        {
            if (_source == null) return;
            var srcReadable = TextureUtils.EnsureReadable(_source);
            var input = srcReadable.GetRawTextureData();
            var output = new byte[input.Length];
            bool ok = TexColorNative.ProcessHSV(input, output, srcReadable.width, srcReadable.height, _hueDelta, _satScale, _valScale);
            if (!ok)
            {
                Debug.LogError("TexColor: HSV processing failed.");
                return;
            }
            if (_preview != null) DestroyImmediate(_preview);
            _preview = TextureUtils.FromRGBA32Bytes(output, srcReadable.width, srcReadable.height);
        }

        private void SaveAsNewTexture()
        {
            if (_preview == null) return;
            string path = EditorUtility.SaveFilePanelInProject("Save Adjusted Texture", _source != null ? _source.name + "_TexColor" : "TexColor_Texture", "png", "Choose save location");
            if (string.IsNullOrEmpty(path)) return;
            var png = _preview.EncodeToPNG();
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            EditorGUIUtility.PingObject(tex);
        }
    }
}
