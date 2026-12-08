using UnityEngine;

namespace Chapter3Volumes
{
    /// <summary>
    /// Walks a capsule back and forth between two points. The camera is its
    /// child, so the camera crosses the volumes with it.
    /// </summary>
    public class Walker : MonoBehaviour
    {
        [SerializeField] private Vector3 _from = new Vector3(0f, 1f, -20f);
        [SerializeField] private Vector3 _to = new Vector3(0f, 1f, 20f);
        [SerializeField] private float _speed = 3f;

        public bool AutoWalk { get; set; } = true;

        /// <summary>0 at the start of the path, 1 at its end.</summary>
        public float Progress { get; set; }

        private int _direction = 1;

        private void Update()
        {
            if (AutoWalk)
            {
                float length = Vector3.Distance(_from, _to);
                Progress += _direction * _speed * Time.deltaTime / length;
                if (Progress >= 1f || Progress <= 0f) _direction = -_direction;
                Progress = Mathf.Clamp01(Progress);
            }

            transform.position = Vector3.Lerp(_from, _to, Progress);
            transform.rotation = Quaternion.LookRotation((_to - _from) * _direction, Vector3.up);
        }
    }
}
