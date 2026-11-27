using UnityEngine;

namespace Lunex.AL05
{
    [RequireComponent(typeof(Camera))]
    public sealed class CoastCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float verticalFov = 40, nearClip = 1, farClip = 130;
        [SerializeField] float startYaw = 50, startDistance = 12.5f, startHeightCoefficient = 8;
        [SerializeField] float minDistance = 5, maxDistance = 12.5f, minHeight = 3, maxHeight = 15;
        [SerializeField, Min(0.1f)] float heightSlope = 11;
        [SerializeField] float aimHeight = 1, followTime = 0.12f;
        [SerializeField] float yawSensitivity = .25f, heightSensitivity = .10f, zoomSensitivity = .05f;

        Vector3 followedPosition, velocity;
        public float Yaw { get; private set; }
        public float Distance { get; private set; }
        public float HeightCoefficient { get; private set; }
        public Camera View => GetComponent<Camera>();

        public void Bind(Transform value)
        {
            target = value;
            ResetProfile();
        }

        void Awake() => ResetProfile();

        public void ResetProfile()
        {
            Yaw = Mathf.Repeat(startYaw, 360);
            Distance = Mathf.Clamp(startDistance, minDistance, maxDistance);
            HeightCoefficient = Mathf.Clamp(startHeightCoefficient, minHeight, maxHeight);
            Camera view = View;
            view.orthographic = false;
            view.fieldOfView = verticalFov;
            view.nearClipPlane = nearClip;
            view.farClipPlane = farClip;
            view.rect = new Rect(0, 0, 1, 1);
            if (!target) return;
            followedPosition = target.position;
            velocity = Vector3.zero;
            ApplyPose();
        }

        public void Swipe(float delta, bool horizontal)
        {
            if (horizontal) Yaw = Mathf.Repeat(Yaw + delta * yawSensitivity, 360);
            else HeightCoefficient = Mathf.Clamp(HeightCoefficient - delta * heightSensitivity, minHeight, maxHeight);
        }

        public void Pinch(float spreadDelta) =>
            Distance = Mathf.Clamp(Distance - spreadDelta * zoomSensitivity, minDistance, maxDistance);

        void LateUpdate()
        {
            if (!target) return;
            followedPosition = Vector3.SmoothDamp(followedPosition, target.position, ref velocity, followTime);
            ApplyPose();
        }

        void ApplyPose()
        {
            Vector3 aim = followedPosition + Vector3.up * aimHeight;
            Vector3 back = Quaternion.Euler(0, Yaw, 0) * Vector3.back * Distance;
            Vector3 position = aim + back + Vector3.up * (HeightCoefficient * Distance / heightSlope);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position));
        }
    }
}
