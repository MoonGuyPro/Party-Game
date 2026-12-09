using System.Collections;
using UnityEngine;

namespace PartyGame
{
    public class Crown : MonoBehaviour
    {
        public int TileId { get; private set; } = -1;

        Transform model;
        Vector3 basePos;
        bool flying;

        public static Crown Create()
        {
            var go = new GameObject("Crown");
            var c = go.AddComponent<Crown>();
            c.BuildModel();
            return c;
        }

        void BuildModel()
        {
            var gold = Mats.Emissive(new Color(1f, 0.8f, 0.2f), 1.2f);
            var gem = Mats.Emissive(new Color(0.9f, 0.1f, 0.2f), 1.5f);
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);

            Mats.Prim(PrimitiveType.Cylinder, model, Vector3.zero, new Vector3(1f, 0.18f, 1f), gold, "Band");
            for (int i = 0; i < 5; i++)
            {
                Vector3 dir = Quaternion.Euler(0, 72 * i, 0) * Vector3.forward;
                var spike = Mats.Prim(PrimitiveType.Cube, model, dir * 0.42f + Vector3.up * 0.38f, new Vector3(0.22f, 0.5f, 0.08f), gold, "Spike");
                spike.localRotation = Quaternion.LookRotation(dir);
                Mats.Prim(PrimitiveType.Sphere, model, dir * 0.42f + Vector3.up * 0.7f, Vector3.one * 0.16f, gold, "Tip");
                Mats.Prim(PrimitiveType.Sphere, model, dir * 0.5f + Vector3.up * 0.02f, Vector3.one * 0.14f, gem, "Gem");
            }

            Mats.Prim(PrimitiveType.Cylinder, transform, Vector3.up * 6f, new Vector3(0.9f, 7f, 0.9f), Mats.Transparent(new Color(1f, 0.85f, 0.3f, 0.18f)), "Beam");

            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = Vector3.up * 0.5f;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.8f, 0.35f);
            light.range = 5f;
            light.intensity = 3f;
        }

        public void PlaceAt(int tileId, Vector3 tileTop)
        {
            TileId = tileId;
            basePos = tileTop + Vector3.up * 1.9f;
            transform.position = basePos;
        }

        public IEnumerator FlyTo(int tileId, Vector3 tileTop, float seconds = 1.6f)
        {
            flying = true;
            TileId = tileId;
            Vector3 from = transform.position;
            Vector3 to = tileTop + Vector3.up * 1.9f;
            float height = 6f + Vector3.Distance(from, to) * 0.25f;
            for (float t = 0; t < 1f; t += Time.deltaTime / seconds)
            {
                float e = Mathf.SmoothStep(0, 1, t);
                transform.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * height;
                yield return null;
            }
            basePos = to;
            transform.position = to;
            flying = false;
        }

        void Update()
        {
            model.Rotate(0, 70f * Time.deltaTime, 0, Space.World);
            if (!flying) transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.15f;
        }
    }
}
