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

        // Gamma & Tone Curve
        private bool _enableGamma = false;
        private float _gammaPower = 1.0f;
        private bool _enableToneCurve = false;
        private AnimationCurve _toneCurve = AnimationCurve.Linear(0, 0, 1, 1);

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

            // Property preset dropdown
            string[] presets = new[] { "_MainTex", "_BaseMap", "_BaseColorMap", "_Albedo", "_BaseColorTex" };
            int currentPreset = Mathf.Max(0, System.Array.IndexOf(presets, _textureProperty));
            int selected = EditorGUILayout.Popup("Texture Property Preset", currentPreset, presets);
            if (selected != currentPreset)
            {
                _textureProperty = presets[selected];
            }
            _textureProperty = EditorGUILayout.TextField("Texture Property (custom)", string.IsNullOrEmpty(_textureProperty) ? presets[0] : _textureProperty);

            bool livePrev = EditorGUILayout.ToggleLeft("Live Preview in Scene (via MaterialPropertyBlock)", _livePreviewInScene);
            if (livePrev != _livePreviewInScene)
            {
                _livePreviewInScene = livePrev;
                if (_livePreviewInScene)
                {
                    if (_preview != null) ApplyScenePreview(_preview);
                }
                else
                {
                    ClearScenePreview();
                }
            }

            _hueDelta = EditorGUILayout.Slider("Hue (deg)", _hueDelta, -180f, 180f);
            _satScale = EditorGUILayout.Slider("Saturation", _satScale, 0f, 2f);
            _valScale = EditorGUILayout.Slider("Value", _valScale, 0f, 2f);
            _autoUpdate = EditorGUILayout.ToggleLeft("Auto Update Preview", _autoUpdate);

            // Gamma & Tone Curve controls
            _enableGamma = EditorGUILayout.ToggleLeft("Enable Gamma", _enableGamma);
            using (new EditorGUI.DisabledScope(!_enableGamma))
            {
                _gammaPower = EditorGUILayout.Slider("Gamma Power", _gammaPower, 0.1f, 4.0f);
            }
            _enableToneCurve = EditorGUILayout.ToggleLeft("Enable Tone Curve (RGB)", _enableToneCurve);
            using (new EditorGUI.DisabledScope(!_enableToneCurve))
            {
                _toneCurve = EditorGUILayout.CurveField("Curve (0-1)", _toneCurve, Color.green, new Rect(0, 0, 1, 1));
            }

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
            var tmpA = new byte[input.Length];
            var tmpB = new byte[input.Length];
            bool ok = TexColorNative.ProcessHSV(input, tmpA, srcReadable.width, srcReadable.height, _hueDelta, _satScale, _valScale);
            if (!ok)
            {
                Debug.LogError("TexColor: HSV processing failed.");
                return;
            }
            byte[] current = tmpA;
            byte[] next = tmpB;

            if (_enableGamma)
            {
                ok = TexColorNative.ProcessGamma(current, next, srcReadable.width, srcReadable.height, _gammaPower);
                if (!ok)
                {
                    Debug.LogError("TexColor: Gamma processing failed.");
                    return;
                }
                (current, next) = (next, current);
            }

            if (_enableToneCurve)
            {
                var lut = BuildLut256(_toneCurve);
                ok = TexColorNative.ProcessToneCurve(current, next, srcReadable.width, srcReadable.height, lut);
                if (!ok)
                {
                    Debug.LogError("TexColor: ToneCurve processing failed.");
                    return;
                }
                (current, next) = (next, current);
            }

            if (_preview != null) DestroyImmediate(_preview);
            _preview = TextureUtils.FromRGBA32Bytes(current, srcReadable.width, srcReadable.height);

            if (_livePreviewInScene)
            {
                ApplyScenePreview(_preview);
            }
        }

        private static byte[] BuildLut256(AnimationCurve curve)
        {
            var lut = new byte[256];
            for (int i = 0; i < 256; ++i)
            {
                float t = i / 255f;
                float v = Mathf.Clamp01(curve.Evaluate(t));
                lut[i] = (byte)Mathf.RoundToInt(v * 255f);
            }
            return lut;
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
                    var mat = mats[_materialIndex];
                    Undo.RecordObject(mat, "Assign TexColor Texture");
                    mat.SetTexture(_textureProperty, tex);
                    EditorUtility.SetDirty(mat);
                    if (!Application.isPlaying)
                    {
                        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mat.scene);
                    }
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
