using Shared;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Chapter2UrpAsset
{
    /// <summary>
    /// Chapter 2: the URP Asset, parameter by parameter. Each control writes the
    /// same property the Inspector shows, on the asset in use. Everything is put
    /// back when Play stops, because these settings live in the asset, not in the scene.
    /// </summary>
    public class UrpAssetPanel : DemoPanel
    {
        private static readonly int[] MsaaOptions = { 1, 2, 4, 8 };
        private static readonly int[] ShadowResolutions = { 512, 1024, 2048, 4096 };

        private UniversalRenderPipelineAsset _asset;

        private float _savedRenderScale;
        private int _savedMsaa;
        private bool _savedHdr;
        private float _savedShadowDistance;
        private int _savedCascades;
        private int _savedShadowResolution;
        private GPUResidentDrawerMode _savedDrawer;

        private void Start()
        {
            _asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_asset == null) return;

            _savedRenderScale = _asset.renderScale;
            _savedMsaa = _asset.msaaSampleCount;
            _savedHdr = _asset.supportsHDR;
            _savedShadowDistance = _asset.shadowDistance;
            _savedCascades = _asset.shadowCascadeCount;
            _savedShadowResolution = _asset.mainLightShadowmapResolution;
            _savedDrawer = _asset.gpuResidentDrawerMode;
        }

        private void OnDestroy()
        {
            if (_asset == null) return;

            _asset.renderScale = _savedRenderScale;
            _asset.msaaSampleCount = _savedMsaa;
            _asset.supportsHDR = _savedHdr;
            _asset.shadowDistance = _savedShadowDistance;
            _asset.shadowCascadeCount = _savedCascades;
            _asset.mainLightShadowmapResolution = _savedShadowResolution;
            _asset.gpuResidentDrawerMode = _savedDrawer;
        }

        protected override void DrawControls()
        {
            if (_asset == null)
            {
                GUILayout.Label("Pas d'URP Asset actif.");
                return;
            }

            Section("Quality");
            GUILayout.Label($"Render Scale : {_asset.renderScale:0.00}");
            _asset.renderScale = GUILayout.HorizontalSlider(_asset.renderScale, 0.25f, 1f);
            _asset.msaaSampleCount = Choice("Anti Aliasing (MSAA)", MsaaOptions, _asset.msaaSampleCount, "x");
            _asset.supportsHDR = GUILayout.Toggle(_asset.supportsHDR, "HDR (regardez les sphères émissives)");

            Section("Shadows");
            GUILayout.Label($"Max Distance : {_asset.shadowDistance:0} m");
            _asset.shadowDistance = GUILayout.HorizontalSlider(_asset.shadowDistance, 5f, 150f);
            GUILayout.Label($"Cascade Count : {_asset.shadowCascadeCount}");
            _asset.shadowCascadeCount = Mathf.RoundToInt(GUILayout.HorizontalSlider(_asset.shadowCascadeCount, 1f, 4f));
            _asset.mainLightShadowmapResolution = Choice("Main Light Shadow Resolution", ShadowResolutions,
                _asset.mainLightShadowmapResolution, "");

            Section("Rendering");
            bool drawer = _asset.gpuResidentDrawerMode == GPUResidentDrawerMode.InstancedDrawing;
            if (GUILayout.Toggle(drawer, "GPU Resident Drawer") != drawer)
            {
                _asset.gpuResidentDrawerMode = drawer ? GPUResidentDrawerMode.Disabled : GPUResidentDrawerMode.InstancedDrawing;
            }
        }

        private static int Choice(string label, int[] options, int current, string suffix)
        {
            GUILayout.Label(label);
            GUILayout.BeginHorizontal();
            int result = current;
            foreach (int option in options)
            {
                if (GUILayout.Toggle(option == current, option + suffix, GUI.skin.button)) result = option;
            }
            GUILayout.EndHorizontal();
            return result;
        }
    }
}
