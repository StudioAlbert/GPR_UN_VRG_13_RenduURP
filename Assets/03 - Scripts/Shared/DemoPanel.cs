using Unity.Profiling;
using UnityEngine;

namespace Shared
{
    /// <summary>
    /// The IMGUI panel every demo scene shares: a title, the frame time, the
    /// draw call counters (Profiler render counters), then the controls of the chapter.
    /// IMGUI on purpose: the demo is about rendering, not about the interface.
    /// </summary>
    public abstract class DemoPanel : MonoBehaviour
    {
        private const float ReferenceHeight = 720f;
        private const float PanelWidth = 360f;

        [SerializeField] private string _title = "Demo";
        [TextArea] [SerializeField] private string _hint = "";

        private float _smoothedDeltaTime = 1f / 60f;
        private GUIStyle _titleStyle;
        private GUIStyle _hintStyle;

        // The same counters as the Stats window of the Game view, read through the
        // Profiler's render counters: available in the Editor and in development builds.
        private ProfilerRecorder _batches;
        private ProfilerRecorder _setPassCalls;

        protected virtual void OnEnable()
        {
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPassCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        }

        protected virtual void OnDisable()
        {
            _batches.Dispose();
            _setPassCalls.Dispose();
        }

        protected virtual void Update()
        {
            _smoothedDeltaTime = Mathf.Lerp(_smoothedDeltaTime, Time.unscaledDeltaTime, 0.05f);
        }

        private void OnGUI()
        {
            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            EnsureStyles();

            GUILayout.BeginArea(new Rect(12f, 12f, PanelWidth, ReferenceHeight - 24f));
            GUILayout.BeginVertical(GUI.skin.box);

            GUILayout.Label(_title, _titleStyle);
            if (!string.IsNullOrEmpty(_hint)) GUILayout.Label(_hint, _hintStyle);

            GUILayout.Label($"{_smoothedDeltaTime * 1000f:0.0} ms  ·  {1f / _smoothedDeltaTime:0} fps");
            if (_batches.Valid && _setPassCalls.Valid)
                GUILayout.Label($"Batches {_batches.LastValue}  ·  SetPass {_setPassCalls.LastValue}");
            GUILayout.Space(6f);
            DrawControls();

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        /// <summary>The buttons and toggles of the chapter, laid out with GUILayout.</summary>
        protected abstract void DrawControls();

        protected static void Section(string label)
        {
            GUILayout.Space(4f);
            GUILayout.Label("— " + label + " —");
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            _hintStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 11 };
        }
    }
}
