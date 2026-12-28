using UnityEngine;

namespace RollerDerby
{
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private float horizontalOffset = 2.1f;
        [SerializeField] private float smoothTime = 0.22f;
        [SerializeField] private float orthographicSize = 5.1f;
        private Transform target;
        private Vector3 velocity;

        public float HorizontalOffset => horizontalOffset;
        public float ViewHalfWidth => Camera.main != null
            ? Camera.main.orthographicSize * Camera.main.aspect
            : orthographicSize * (16f / 9f);

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void Awake()
        {
            Camera cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
            transform.position = new Vector3(0f, 0f, -10f);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = new Vector3(target.position.x + horizontalOffset, 0f, -10f);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        }
    }
}
