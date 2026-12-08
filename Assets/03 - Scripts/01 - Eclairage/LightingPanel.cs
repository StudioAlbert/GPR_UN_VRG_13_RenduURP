using Shared;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Chapter1Lighting
{
    /// <summary>
    /// Chapter 1: the theory, seen on a subject. Key light, fill light, rim light,
    /// ambient and ambient occlusion can each be switched off, so every one of them
    /// is seen by its absence.
    /// </summary>
    public class LightingPanel : DemoPanel
    {
        [Tooltip("The main light: direction, shadows, mood.")]
        [SerializeField] private Light _keyLight;
        [Tooltip("The secondary light: opens the shadows of the key, never casts its own.")]
        [SerializeField] private Light _fillLight;
        [Tooltip("The back light: draws the outline, detaches the subject from the background.")]
        [SerializeField] private Light _rimLight;
        [Tooltip("The Screen Space Ambient Occlusion feature of the Renderer.")]
        [SerializeField] private ScreenSpaceAmbientOcclusion _ambientOcclusion;
        [SerializeField] private Color _ambientColor = new Color(0.32f, 0.36f, 0.45f);

        private bool _ambientOn = true;
        private bool _savedAmbientOcclusion;

        private void Start()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = _ambientColor;
            if (_ambientOcclusion != null) _savedAmbientOcclusion = _ambientOcclusion.isActive;
        }

        // The feature lives in the Renderer asset: put it back as it was.
        private void OnDestroy()
        {
            if (_ambientOcclusion != null) _ambientOcclusion.SetActive(_savedAmbientOcclusion);
        }

        protected override void DrawControls()
        {
            Section("Les trois lumières");
            _keyLight.enabled = GUILayout.Toggle(_keyLight.enabled, "Key light (principale, ombres)");
            _fillLight.enabled = GUILayout.Toggle(_fillLight.enabled, "Fill light (secondaire, sans ombre)");
            _rimLight.enabled = GUILayout.Toggle(_rimLight.enabled, "Rim light (contre-jour)");

            GUILayout.Label($"Intensité de la fill : {_fillLight.intensity:0.0}  (key : {_keyLight.intensity:0.0})");
            _fillLight.intensity = GUILayout.HorizontalSlider(_fillLight.intensity, 0f, 3f);

            Section("Ce qui n'est pas une lampe");
            bool ambient = GUILayout.Toggle(_ambientOn, "Ambiante (le ciel)");
            if (ambient != _ambientOn)
            {
                _ambientOn = ambient;
                RenderSettings.ambientLight = _ambientOn ? _ambientColor : Color.black;
            }

            if (_ambientOcclusion != null)
            {
                bool occlusion = GUILayout.Toggle(_ambientOcclusion.isActive, "Ambient occlusion (SSAO)");
                if (occlusion != _ambientOcclusion.isActive) _ambientOcclusion.SetActive(occlusion);
            }
        }
    }
}
