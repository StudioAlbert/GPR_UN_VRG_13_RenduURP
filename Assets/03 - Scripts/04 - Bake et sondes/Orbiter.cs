using UnityEngine;

namespace Chapter4Baked
{
    /// <summary>
    /// The dynamic object of the baked room. Not static, so it gets no lightmap:
    /// its lighting comes from the probes it crosses.
    /// </summary>
    public class Orbiter : MonoBehaviour
    {
        [SerializeField] private Vector3 _center = new Vector3(0f, 1f, 0f);
        [SerializeField] private float _radius = 3.5f;
        [SerializeField] private float _degreesPerSecond = 25f;

        public bool Moving { get; set; } = true;

        private float _angle;

        private void Update()
        {
            if (Moving) _angle += _degreesPerSecond * Time.deltaTime;

            float radians = _angle * Mathf.Deg2Rad;
            transform.position = _center + new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians)) * _radius;
        }
    }
}
