using Shared;
using UnityEngine;

namespace Chapter5Realtime
{
    /// <summary>
    /// Chapter 5: the same room as chapter 4, with every light in Realtime.
    /// Everything that refused to change after the bake changes here, and the
    /// price is paid every frame instead of once.
    /// </summary>
    public class RealtimePanel : DemoPanel
    {
        [SerializeField] private Light _sun;
        [SerializeField] private Light[] _lamps;
        [SerializeField] private float _dayLengthSeconds = 30f;

        private bool _cycle;
        private float _sunYaw;
        private float _sunPitch;

        private void Start()
        {
            Vector3 euler = _sun.transform.eulerAngles;
            _sunPitch = euler.x;
            _sunYaw = euler.y;
        }

        protected override void Update()
        {
            base.Update();
            if (_cycle) _sunYaw = Mathf.Repeat(_sunYaw + 360f * Time.deltaTime / _dayLengthSeconds, 360f);
            _sun.transform.rotation = Quaternion.Euler(_sunPitch, _sunYaw, 0f);
        }

        protected override void DrawControls()
        {
            GUILayout.Label("Tout est Realtime : rien à cuire, tout se paie à chaque image.");

            Section("Le soleil");
            _cycle = GUILayout.Toggle(_cycle, "Cycle jour / nuit");
            _sunYaw = GUILayout.HorizontalSlider(_sunYaw, 0f, 360f);

            Section("Les lampes");
            bool lampsOn = GUILayout.Toggle(_lamps.Length > 0 && _lamps[0].enabled, "Lampes (elles s'éteignent, ici)");
            foreach (Light lamp in _lamps) lamp.enabled = lampsOn;

            bool shadows = GUILayout.Toggle(_lamps.Length > 0 && _lamps[0].shadows != LightShadows.None,
                "Ombres des lampes (6 rendus chacune)");
            foreach (Light lamp in _lamps) lamp.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }
    }
}
