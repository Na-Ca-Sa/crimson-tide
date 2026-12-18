using System;
using UnityEngine;

namespace CrimsonTide
{
    [DisallowMultipleComponent]
    public sealed class RoofFadeController : MonoBehaviour
    {
        [Serializable]
        private sealed class House
        {
            public Transform Root;
            public SpriteRenderer[] Renderers;
            public Rect[] Interior;
            // Each edge is (startX, startY, endX, endY) in controller space.
            public Vector4[] Boundary;

            [NonSerialized] public float[] OriginalAlpha;
            [NonSerialized] public float Concealment;
            [NonSerialized] public bool Inside;

            public bool Contains(Vector2 feet)
            {
                foreach (Rect region in Interior)
                {
                    if (region.Contains(feet)) return true;
                }
                return false;
            }

            public bool ClearsBoundary(Vector2 feet, float margin)
            {
                foreach (Vector4 edge in Boundary)
                {
                    Vector2 nearest = new Vector2(
                        Mathf.Clamp(feet.x, Mathf.Min(edge.x, edge.z), Mathf.Max(edge.x, edge.z)),
                        Mathf.Clamp(feet.y, Mathf.Min(edge.y, edge.w), Mathf.Max(edge.y, edge.w)));
                    if ((feet - nearest).sqrMagnitude < margin * margin) return false;
                }
                return true;
            }

            public void ApplyAlpha(float multiplier)
            {
                for (int i = 0; i < Renderers.Length; i++)
                {
                    SpriteRenderer renderer = Renderers[i];
                    if (!renderer) continue;
                    Color color = renderer.color;
                    color.a = OriginalAlpha[i] * multiplier;
                    renderer.color = color;
                }
            }
        }

        [SerializeField, Tooltip("Assign the player's feet/ground-point Transform, or call SetTarget at spawn.")]
        private Transform target;
        [SerializeField, Min(0f)] private float hideDuration = .4f;
        [SerializeField, Min(0f)] private float revealDuration = .45f;
        [SerializeField, Min(0f), Tooltip("Distance inside the floor boundary required to start hiding.")]
        private float entryMargin = .16f;
        [SerializeField] private House[] houses = Array.Empty<House>();

        public void SetTarget(Transform feet) => target = feet;

        public void ClearTarget(Transform feet)
        {
            if (target == feet) target = null;
        }

        private void OnEnable()
        {
            foreach (House house in houses)
            {
                house.OriginalAlpha = new float[house.Renderers.Length];
                for (int i = 0; i < house.Renderers.Length; i++)
                {
                    if (house.Renderers[i]) house.OriginalAlpha[i] = house.Renderers[i].color.a;
                }
            }
        }

        private void LateUpdate()
        {
            bool hasTarget = target && target.gameObject.activeInHierarchy;
            Vector2 feet = hasTarget ? (Vector2)transform.InverseTransformPoint(target.position) : Vector2.zero;
            foreach (House house in houses)
            {
                // A roof can stay hidden up to the floor boundary, but a new entry
                // must move farther inside. Both thresholds stay within the floor.
                house.Inside = hasTarget && house.Contains(feet) &&
                    (house.Inside || house.ClearsBoundary(feet, entryMargin));
                float goal = house.Inside ? 1f : 0f;
                if (house.Concealment == goal) continue;

                float duration = house.Inside ? hideDuration : revealDuration;
                house.Concealment = duration > 0f
                    ? Mathf.MoveTowards(house.Concealment, goal, Time.deltaTime / duration)
                    : goal;
                house.ApplyAlpha(1f - Mathf.SmoothStep(0f, 1f, house.Concealment));
            }
        }

        private void OnDisable()
        {
            foreach (House house in houses)
            {
                if (house.OriginalAlpha != null && house.Concealment != 0f) house.ApplyAlpha(1f);
                house.Concealment = 0f;
                house.Inside = false;
            }
        }
    }
}
