using Shared;
using UnityEngine;

namespace Chapter4Baked
{
    /// <summary>
    /// Chapter 4: baking and probes. The room is static and Contribute GI, the sun is
    /// Mixed, the lamps are Baked, an Adaptive Probe Volume lights the dynamic sphere,
    /// a Reflection Probe gives the metal sphere something to reflect. The panel lets
    /// you try to change what was baked, and watch it refuse.
    /// </summary>
    public class BakedPanel : DemoPanel
    {
        [SerializeField] private Light _sun;
        [SerializeField] private Light[] _bakedLamps;
        [SerializeField] private Orbiter _orbiter;
        [Tooltip("Baked Reflection Probe covering the room: what the metal sphere reflects.")]
        [SerializeField] private ReflectionProbe _reflectionProbe;

        private float _sunYaw;
        private float _sunPitch;

        private void Start()
        {
            Vector3 euler = _sun.transform.eulerAngles;
            _sunPitch = euler.x;
            _sunYaw = euler.y;
        }

        protected override void DrawControls()
        {
            int lightmapCount = LightmapSettings.lightmaps.Length;
            GUILayout.Label(lightmapCount > 0
                ? $"Lightmaps cuites : {lightmapCount}"
                : "Rien n'est cuit. Window › Rendering › Lighting › Generate Lighting");

            Section("Le soleil — Mixed");
            GUILayout.Label("Le direct suit, l'indirect cuit reste figé.");
            _sunYaw = GUILayout.HorizontalSlider(_sunYaw, 0f, 360f);
            _sun.transform.rotation = Quaternion.Euler(_sunPitch, _sunYaw, 0f);

            Section("Les lampes — Baked");
            bool lampsOn = GUILayout.Toggle(_bakedLamps.Length > 0 && _bakedLamps[0].enabled,
                "Lampes (essayez de les éteindre)");
            foreach (Light lamp in _bakedLamps) lamp.enabled = lampsOn;

            Section("L'objet dynamique — les sondes");
            _orbiter.Moving = GUILayout.Toggle(_orbiter.Moving, "La sphère tourne (lumière des sondes APV)");
            _reflectionProbe.enabled = GUILayout.Toggle(_reflectionProbe.enabled,
                "Reflection Probe (le reflet de la sphère en métal)");
        }
    }
}
