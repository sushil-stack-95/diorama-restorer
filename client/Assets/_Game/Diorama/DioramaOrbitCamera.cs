using UnityEngine;

namespace DioramaRestorer.Diorama
{
    /// <summary>
    /// 360-degree damped orbit camera with pinch-to-zoom, double-tap reset,
    /// single-tap socket focus, and 9:16 showcase turntable mode (SDD v1.1 §1.1, §4.4).
    /// </summary>
    public sealed class DioramaOrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform targetPivot;
        [SerializeField] private float radius = 4.2f;
        [SerializeField] private float minRadius = 2.0f;
        [SerializeField] private float maxRadius = 7.5f;
        [SerializeField] private float damping = 10f;
        [SerializeField] private float orbitSensitivity = 0.22f;
        [SerializeField] private float turntableSpeedDeg = 22f;

        private float _yaw = 32f;
        private float _pitch = 22f;
        private float _targetYaw = 32f;
        private float _targetPitch = 22f;
        private float _targetRadius = 4.2f;
        private Vector3 _focusOffset;
        private bool _isTurntableActive;

        public void Configure(float defaultRadius)
        {
            radius = _targetRadius = Mathf.Clamp(defaultRadius, minRadius, maxRadius);
        }

        public void AddOrbitDelta(Vector2 deltaPx)
        {
            _targetYaw += deltaPx.x * orbitSensitivity;
            _targetPitch = Mathf.Clamp(_targetPitch - deltaPx.y * orbitSensitivity, -10f, 75f);
        }

        public void AddZoomDelta(float pinchDelta)
        {
            _targetRadius = Mathf.Clamp(_targetRadius - pinchDelta, minRadius, maxRadius);
        }

        public void ResetCenter()
        {
            _targetYaw = 32f;
            _targetPitch = 22f;
            _focusOffset = Vector3.zero;
        }

        public void FocusOn(Transform socketTransform)
        {
            if (targetPivot == null || socketTransform == null) return;
            _focusOffset = socketTransform.position - targetPivot.position;
        }

        public void SetTurntableActive(bool active)
        {
            _isTurntableActive = active;
        }

        private void LateUpdate()
        {
            if (targetPivot == null) return;

            if (_isTurntableActive)
            {
                _targetYaw += turntableSpeedDeg * Time.deltaTime;
            }

            float t = 1f - Mathf.Exp(-damping * Time.deltaTime);
            _yaw = Mathf.Lerp(_yaw, _targetYaw, t);
            _pitch = Mathf.Lerp(_pitch, _targetPitch, t);
            radius = Mathf.Lerp(radius, _targetRadius, t);

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = targetPivot.position + _focusOffset;
            transform.position = pivot + rot * (Vector3.back * radius);
            transform.LookAt(pivot);
        }
    }
}
