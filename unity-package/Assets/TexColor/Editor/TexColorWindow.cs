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

        // Live Scene Preview
        private Renderer _targetRenderer;
        private int _materialIndex = 0;
        private string _textureProperty = "_MainTex";
        private bool _livePreviewInScene = false;
        private MaterialPropertyBlock _mpb;

    // Auto update
    private bool _autoUpdate = false;
    private double _nextUpdateTime = 0;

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
            _targetRenderer = (Renderer)EditorGUILayout.ObjectField("Target Renderer (Preview)", _targetRenderer, typeof(Renderer), true);
            _materialIndex = EditorGUILayout.IntField("Material Index", _materialIndex);
            _textureProperty = EditorGUILayout.TextField("Texture Property", string.IsNullOrEmpty(_textureProperty) ? "_MainTex" : _textureProperty);
            _livePreviewInScene = EditorGUILayout.ToggleLeft("Live Preview in Scene (via MaterialPropertyBlock)", _livePreviewInScene);

            _hueDelta = EditorGUILayout.Slider("Hue (deg)", _hueDelta, -180f, 180f);
            _satScale = EditorGUILayout.Slider("Saturation", _satScale, 0f, 2f);
            _valScale = EditorGUILayout.Slider("Value", _valScale, 0f, 2f);
            _autoUpdate = EditorGUILayout.ToggleLeft("Auto Update Preview", _autoUpdate);

            using (new EditorGUI.DisabledScope(_source == null))
            {
                if (GUILayout.Button("Preview"))
                {
                    GeneratePreview();
                }
                if (_source != null && GUILayout.Button("Pick Source from Target Material"))
                {
                    TryPickSourceFromMaterial();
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
            var input = srcReadable.GetRawTextureData<byte>().ToArray();
            var output = new byte[input.Length];
            bool ok = TexColorNative.ProcessHSV(input, output, srcReadable.width, srcReadable.height, _hueDelta, _satScale, _valScale);
            if (!ok)
            {
                Debug.LogError("TexColor: HSV processing failed.");
                return;
            }
            if (_preview != null) DestroyImmediate(_preview);
            _preview = TextureUtils.FromRGBA32Bytes(output, srcReadable.width, srcReadable.height);

            if (_livePreviewInScene)
            {
                ApplyScenePreview(_preview);
            }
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
            // Optionally assign saved texture to the target renderer
            if (_targetRenderer && !string.IsNullOrEmpty(_textureProperty))
            {
                AssignToRenderer(tex);
            }
        }

        private void ApplyScenePreview(Texture2D tex)
        {
            if (_targetRenderer == null || string.IsNullOrEmpty(_textureProperty)) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _targetRenderer.GetPropertyBlock(_mpb, _materialIndex);
            _mpb.SetTexture(_textureProperty, tex);
            _targetRenderer.SetPropertyBlock(_mpb, _materialIndex);
            SceneView.RepaintAll();
        }

        private void ClearScenePreview()
        {
            if (_targetRenderer == null || _mpb == null || string.IsNullOrEmpty(_textureProperty)) return;
            _targetRenderer.GetPropertyBlock(_mpb, _materialIndex);
            _mpb.SetTexture(_textureProperty, null); // clear only this override
            _targetRenderer.SetPropertyBlock(_mpb, _materialIndex);
            SceneView.RepaintAll();
        }

        private void AssignToRenderer(Texture2D tex)
        {
            // Assign to sharedMaterials safely
            try
            {
                var mats = _targetRenderer.sharedMaterials;
                if (_materialIndex >= 0 && _materialIndex < mats.Length && mats[_materialIndex] != null)
                {
                    mats[_materialIndex].SetTexture(_textureProperty, tex);
                }
            }
            catch { /* ignore */ }
        }

        private void TryPickSourceFromMaterial()
        {
            if (_targetRenderer == null || string.IsNullOrEmpty(_textureProperty)) return;
            var mats = _targetRenderer.sharedMaterials;
            if (_materialIndex < 0 || _materialIndex >= mats.Length || mats[_materialIndex] == null) return;
            var tex = mats[_materialIndex].GetTexture(_textureProperty) as Texture2D;
            if (tex != null)
            {
                _source = tex;
                Repaint();
            }
        }

        private void OnDisable()
        {
            if (_livePreviewInScene)
            {
                ClearScenePreview();
            }
        }

        private void Update()
        {
            if (!_autoUpdate || _source == null)
                return;
            // Throttle to avoid excessive P/Invoke and texture churn
            if (EditorApplication.timeSinceStartup < _nextUpdateTime)
                return;
            _nextUpdateTime = EditorApplication.timeSinceStartup + 0.1; // 10 fps
            GeneratePreview();
        }
    }
}
