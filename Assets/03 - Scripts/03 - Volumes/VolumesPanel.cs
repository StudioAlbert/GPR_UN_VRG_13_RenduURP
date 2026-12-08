using Shared;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Chapter3Volumes
{
    /// <summary>
    /// Chapter 3b: finishing the image. A global Volume sets the style, a local
    /// Volume (the cave) changes it when the camera walks in. The panel prints
    /// the weight of the cave and the exposure URP actually ends up using.
    /// </summary>
    public class VolumesPanel : DemoPanel
    {
        [SerializeField] private Walker _walker;
        [SerializeField] private Camera _camera;
        [SerializeField] private Volume _globalVolume;
        [SerializeField] private Volume _caveVolume;

        private Tonemapping _tonemapping;
        private Bloom _bloom;
        private Collider _caveCollider;

        private void Start()
        {
            // Work on a copy, so playing with the buttons does not rewrite the asset.
            VolumeProfile profile = _globalVolume.profile;
            profile.TryGet(out _tonemapping);
            profile.TryGet(out _bloom);
            _caveCollider = _caveVolume.GetComponent<Collider>();
        }

        protected override void DrawControls()
        {
            Section("La caméra");
            _walker.AutoWalk = GUILayout.Toggle(_walker.AutoWalk, "Marche automatique");
            _walker.Progress = GUILayout.HorizontalSlider(_walker.Progress, 0f, 1f);

            UniversalAdditionalCameraData cameraData = _camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = GUILayout.Toggle(cameraData.renderPostProcessing,
                "Post Processing sur la caméra");

            Section("Les Volumes");
            _globalVolume.enabled = GUILayout.Toggle(_globalVolume.enabled, "Volume global");
            _caveVolume.enabled = GUILayout.Toggle(_caveVolume.enabled, "Volume local : la grotte");
            GUILayout.Label($"Poids de la grotte : {CaveWeight():0.00}");

            ColorAdjustments blended = VolumeManager.instance.stack.GetComponent<ColorAdjustments>();
            GUILayout.Label($"Exposition appliquée : {blended.postExposure.value:+0.00;-0.00} EV");

            Section("Tonemapping");
            GUILayout.BeginHorizontal();
            TonemapButton(TonemappingMode.None, "None");
            TonemapButton(TonemappingMode.Neutral, "Neutral");
            TonemapButton(TonemappingMode.ACES, "ACES");
            GUILayout.EndHorizontal();

            if (_bloom != null) _bloom.active = GUILayout.Toggle(_bloom.active, "Bloom");
        }

        // The rule URP applies: 1 inside the collider, fading to 0 over the blend distance.
        private float CaveWeight()
        {
            if (!_caveVolume.enabled || _caveCollider == null) return 0f;

            Vector3 cameraPosition = _camera.transform.position;
            float distance = Vector3.Distance(_caveCollider.ClosestPoint(cameraPosition), cameraPosition);
            if (distance <= 0f) return _caveVolume.weight;
            if (_caveVolume.blendDistance <= 0f) return 0f;
            return _caveVolume.weight * Mathf.Clamp01(1f - distance / _caveVolume.blendDistance);
        }

        private void TonemapButton(TonemappingMode mode, string label)
        {
            if (_tonemapping == null) return;

            bool selected = _tonemapping.mode.value == mode;
            if (GUILayout.Toggle(selected, label, GUI.skin.button) && !selected) _tonemapping.mode.value = mode;
        }
    }
}
