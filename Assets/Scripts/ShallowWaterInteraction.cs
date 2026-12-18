using UnityEngine;

namespace CrimsonTide
{
    [DisallowMultipleComponent]
    public sealed class ShallowWaterInteraction : MonoBehaviour
    {
        private struct Ripple
        {
            public SpriteRenderer Renderer;
            public float Age;
        }

        [SerializeField, Tooltip("Assign the same feet Transform used by Canopy and Roof Fade.")]
        private Transform target;
        [SerializeField] private SwampWaterRegion region;
        [SerializeField] private Sprite rippleSprite;
        [SerializeField] private Material rippleMaterial;
        [SerializeField] private Color rippleColor = new Color(.52f, .63f, .60f, .31f);
        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private int orderInLayer = 5;
        [SerializeField, Min(.1f)] private float stepSpacing = .65f;
        [SerializeField, Min(.25f)] private float teleportDistance = 2.5f;
        [SerializeField, Min(.05f)] private float lifetime = .82f;
        [SerializeField, Min(.02f)] private float startDiameter = .22f;
        [SerializeField, Min(.02f)] private float endDiameter = .98f;
        [SerializeField, Range(1, 32)] private int poolSize = 16;

        private Ripple[] pool;
        private int nextRipple;
        private bool wasShallow;
        private Vector2 lastPosition;
        private float distanceSinceStep;

        public void SetTarget(Transform feet)
        {
            if (target == feet) return;
            target = feet;
            wasShallow = false;
        }

        public void ClearTarget(Transform feet)
        {
            if (target == feet) SetTarget(null);
        }

        private void Awake()
        {
            pool = new Ripple[Mathf.Max(1, poolSize)];
        }

        private void OnDisable()
        {
            wasShallow = false;
            if (pool == null) return;
            foreach (Ripple ripple in pool)
            {
                if (ripple.Renderer) ripple.Renderer.enabled = false;
            }
        }

        private void LateUpdate()
        {
            AdvanceRipples(Time.deltaTime);
            if (!target || !target.gameObject.activeInHierarchy || !region || !rippleSprite)
            {
                wasShallow = false;
                return;
            }

            Vector2 feet = target.position;
            bool isShallow = IsShallow(feet);
            Vector2 movement = feet - lastPosition;
            float distance = movement.magnitude;
            if (isShallow)
            {
                if (!wasShallow || distance > teleportDistance)
                {
                    Emit(feet);
                    distanceSinceStep = 0f;
                }
                else if (distance > 0f)
                {
                    float spacing = Mathf.Max(.1f, stepSpacing);
                    float nextStep = spacing - distanceSinceStep;
                    while (nextStep <= distance)
                    {
                        Vector2 position = lastPosition + movement * (nextStep / distance);
                        if (IsShallow(position)) Emit(position);
                        nextStep += spacing;
                    }
                    distanceSinceStep = spacing - (nextStep - distance);
                }
            }

            wasShallow = isShallow;
            lastPosition = feet;
        }

        private bool IsShallow(Vector2 position)
        {
            return region.DepthAt(position) == SwampWaterRegion.Depth.Shallow;
        }

        private void Emit(Vector2 position)
        {
            ref Ripple ripple = ref pool[nextRipple];
            nextRipple = (nextRipple + 1) % pool.Length;

            if (!ripple.Renderer)
            {
                var visual = new GameObject("Pooled shallow-water ripple");
                visual.transform.SetParent(transform, false);
                ripple.Renderer = visual.AddComponent<SpriteRenderer>();
                ripple.Renderer.sprite = rippleSprite;
                if (rippleMaterial) ripple.Renderer.sharedMaterial = rippleMaterial;
                ripple.Renderer.sortingLayerName = sortingLayer;
                ripple.Renderer.sortingOrder = orderInLayer;
            }

            ripple.Renderer.transform.position = new Vector3(position.x, position.y, transform.position.z);
            ripple.Age = 0f;
            PoseRipple(ripple.Renderer, 0f);
            ripple.Renderer.enabled = true;
        }

        private void AdvanceRipples(float deltaTime)
        {
            for (int i = 0; i < pool.Length; i++)
            {
                ref Ripple ripple = ref pool[i];
                if (!ripple.Renderer || !ripple.Renderer.enabled) continue;

                ripple.Age += deltaTime;
                if (ripple.Age >= lifetime)
                {
                    ripple.Renderer.enabled = false;
                    continue;
                }

                PoseRipple(ripple.Renderer, ripple.Age / lifetime);
            }
        }

        private void PoseRipple(SpriteRenderer visual, float progress)
        {
            float expansion = 1f - (1f - progress) * (1f - progress);
            float diameter = Mathf.Lerp(startDiameter, endDiameter, expansion);
            visual.transform.localScale = Vector3.one * (diameter / rippleSprite.bounds.size.x);
            Color color = rippleColor;
            color.a *= Mathf.Lerp(.55f, 1f, Mathf.Clamp01(progress * 10f)) * (1f - Mathf.SmoothStep(0f, 1f, progress));
            visual.color = color;
        }
    }
}
