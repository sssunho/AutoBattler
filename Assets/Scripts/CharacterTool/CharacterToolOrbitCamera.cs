using UnityEngine;
using UnityEngine.InputSystem;

namespace RaggedBanner.CharacterTools
{
    public sealed class CharacterToolOrbitCamera : MonoBehaviour
    {
        const float _minPitch = -80f;
        const float _maxPitch = 80f;

        [SerializeField]
        Vector3 _pivot = new Vector3(0f, 1.5f, 0f);

        [SerializeField, Min(0f)]
        float _rotationSpeed = 0.3f;

        [SerializeField, Min(0f)]
        float _zoomStep = 0.1f;

        [SerializeField, Min(0.1f)]
        float _minDistance = 1f;

        [SerializeField, Min(0.1f)]
        float _maxDistance = 10f;

        float _yaw;
        float _pitch;
        float _distance;

        void Start()
        {
            Vector3 offset = transform.position - _pivot;
            _distance = ClampDistance(offset.magnitude);
            Quaternion look = offset.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(-offset) : transform.rotation;
            Vector3 euler = look.eulerAngles;
            _yaw = euler.y;
            _pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), _minPitch, _maxPitch);
            Apply();
        }

        void Update()
        {
            Mouse mouse = Mouse.current;

            if (mouse == null || !Application.isFocused)
            {
                return;
            }

            bool changed = false;

            if (mouse.leftButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();

                if (delta.sqrMagnitude > 0f)
                {
                    _yaw = Mathf.Repeat(_yaw + delta.x * _rotationSpeed, 360f);
                    _pitch = Mathf.Clamp(_pitch - delta.y * _rotationSpeed, _minPitch, _maxPitch);
                    changed = true;
                }
            }

            float scroll = mouse.scroll.ReadValue().y;

            if (scroll != 0f && !float.IsNaN(scroll))
            {
                _distance = ClampDistance(_distance * Mathf.Exp(-Mathf.Sign(scroll) * _zoomStep));
                changed = true;
            }

            if (changed)
            {
                Apply();
            }
        }

        float ClampDistance(float distance)
        {
            return Mathf.Clamp(distance, _minDistance, Mathf.Max(_minDistance, _maxDistance));
        }

        void Apply()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.SetPositionAndRotation(_pivot + rotation * new Vector3(0f, 0f, -_distance), rotation);
        }
    }
}
