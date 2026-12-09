using UnityEngine;

namespace PartyGame
{
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] Vector3 followOffset = new(0f, 13f, -10f);
        [SerializeField] float smooth = 4f;
        [SerializeField] float panSpeed = 14f;
        [SerializeField] float zoomStep = 0.1f;
        [SerializeField] float minZoom = 0.35f;
        [SerializeField] float maxZoom = 2.5f;

        public bool Overview { get; set; }
        public float Zoom { get; private set; } = 1f;

        // direction > 0 zooms in, < 0 zooms out
        public void ZoomBy(float direction)
        {
            if (direction == 0f) return;
            Zoom = Mathf.Clamp(Zoom * (direction > 0f ? 1f - zoomStep : 1f + zoomStep), minZoom, maxZoom);
        }

        public void ResetZoom() => Zoom = 1f;

        Transform target;
        Vector3? focusPoint;
        float focusUntil;
        Bounds overviewBounds;
        Vector3 panOffset;
        Camera cam;

        void Awake() => cam = GetComponent<Camera>();

        public void SetFollow(Transform t)
        {
            target = t;
            ResetPan();
        }

        public void SetOverviewBounds(Bounds b) => overviewBounds = b;

        public void Focus(Vector3 point, float seconds)
        {
            focusPoint = point;
            focusUntil = Time.time + seconds;
            ResetPan();
        }

        // Ground-plane pan: x = right, y = forward
        public void Pan(Vector2 input, float speedMultiplier = 1f)
        {
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 right = transform.right; right.y = 0f; right.Normalize();
            panOffset += (right * input.x + fwd * input.y) * (panSpeed * speedMultiplier * Time.deltaTime);
        }

        public void ResetPan() => panOffset = Vector3.zero;

        Vector3 ApplyPan(Vector3 anchor)
        {
            if (overviewBounds.size == Vector3.zero) return anchor + panOffset;
            Vector3 p = anchor + panOffset;
            p.x = Mathf.Clamp(p.x, overviewBounds.min.x, overviewBounds.max.x);
            p.z = Mathf.Clamp(p.z, overviewBounds.min.z, overviewBounds.max.z);
            panOffset = new Vector3(p.x - anchor.x, 0f, p.z - anchor.z);
            return anchor + panOffset;
        }

        public void SnapNow()
        {
            if (TryGetGoal(out var pos, out var look))
            {
                transform.position = pos;
                transform.rotation = Quaternion.LookRotation(look - pos);
            }
        }

        bool TryGetGoal(out Vector3 pos, out Vector3 look)
        {
            if (focusPoint.HasValue && Time.time > focusUntil) focusPoint = null;

            if (Overview && overviewBounds.size != Vector3.zero)
            {
                float vFov = cam.fieldOfView * Mathf.Deg2Rad;
                float hFov = 2f * Mathf.Atan(Mathf.Tan(vFov * 0.5f) * cam.aspect);
                float needZ = overviewBounds.extents.z / Mathf.Tan(vFov * 0.5f);
                float needX = overviewBounds.extents.x / Mathf.Tan(hFov * 0.5f);
                float dist = Mathf.Max(needX, needZ) * 1.05f * Zoom;
                look = ApplyPan(overviewBounds.center);
                pos = look + Quaternion.Euler(62f, 0, 0) * Vector3.back * dist;
                return true;
            }

            Vector3? anchor = focusPoint ?? (target != null ? target.position : (Vector3?)null);
            if (anchor == null) { pos = look = default; return false; }
            anchor = ApplyPan(anchor.Value);
            look = anchor.Value + Vector3.forward * 1.5f;
            pos = anchor.Value + followOffset * Zoom;
            return true;
        }

        void LateUpdate()
        {
            if (!TryGetGoal(out var pos, out var look)) return;
            float k = 1f - Mathf.Exp(-smooth * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, pos, k);
            var rot = Quaternion.LookRotation(look - pos);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, k);
        }
    }
}
