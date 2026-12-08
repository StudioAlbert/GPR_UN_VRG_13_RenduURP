using UnityEngine;

namespace Chapter5Realtime
{
    /// <summary>
    /// A torch is a Point light whose intensity breathes. Perlin noise rather than
    /// Random: the flame wavers instead of blinking.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private float _amplitude = 0.25f;
        [SerializeField] private float _speed = 3f;

        private Light _light;
        private float _baseIntensity;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light.intensity;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float noise = Mathf.PerlinNoise(_seed, Time.time * _speed) * 2f - 1f;
            _light.intensity = _baseIntensity * (1f + noise * _amplitude);
        }
    }
}
