using System.Collections;
using UnityEngine;

namespace PartyGame
{
    public class Pawn : MonoBehaviour
    {
        public int TeamIndex { get; private set; }
        public int TileId { get; set; }
        public Vector3 Offset { get; set; }

        public void Init(int teamIndex, Color color)
        {
            TeamIndex = teamIndex;
            var mat = Mats.Lit(color);
            Mats.Prim(PrimitiveType.Capsule, transform, new Vector3(0, 0.45f, 0), new Vector3(0.55f, 0.45f, 0.55f), mat, "Body");
            Mats.Prim(PrimitiveType.Sphere, transform, new Vector3(0, 1.05f, 0), Vector3.one * 0.45f, mat, "Head");
        }

        public IEnumerator HopTo(Vector3 target, float duration, float height)
        {
            Vector3 start = transform.position;
            Vector3 flat = target - start; flat.y = 0;
            if (flat.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(flat);
            for (float t = 0; t < 1f; t += Time.deltaTime / duration)
            {
                float e = Mathf.SmoothStep(0, 1, t);
                transform.position = Vector3.Lerp(start, target, e) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * height);
                yield return null;
            }
            transform.position = target;
        }
    }
}
