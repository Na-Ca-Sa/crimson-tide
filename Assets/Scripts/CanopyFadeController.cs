using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CrimsonTide
{
    [DisallowMultipleComponent]
    public sealed class CanopyFadeController : MonoBehaviour
    {
        [Serializable]
        public sealed class Footprint
        {
            public Sprite Sprite;
            public Vector2 Min;
            public Vector2 Max;
            public int[] OpaqueRows;
        }

        [Serializable]
        public sealed class Crown
        {
            public SpriteRenderer Renderer;
            public Tilemap Tilemap;
            public Vector3Int Cell;
            public int FootprintIndex;
        }

        [SerializeField, Tooltip("Assign the character's ground position or use SetTarget after spawning.")]
        private Transform target;
        [SerializeField, Range(0f, 1f)] private float fadedAlpha = .20f;
        [SerializeField, Min(0f)] private float fadeInDuration = .25f;
        [SerializeField, Min(0f)] private float fadeOutDuration = .40f;
        [SerializeField, Min(0f)] private float entryPadding = .08f;
        [SerializeField, Min(0f)] private float exitPadding = .32f;
        [SerializeField, Range(0f, 1f)] private float overlapOpacityLimit = .30f;
        [SerializeField, HideInInspector] private Footprint[] footprints = Array.Empty<Footprint>();
        [SerializeField, HideInInspector] private Crown[] crowns = Array.Empty<Crown>();

        private const float BucketSize = 8f;
        private const float Diagonal = .70710678f;
        private Dictionary<Vector2Int, List<Entry>> grid;
        private readonly List<Entry> covering = new List<Entry>();
        private readonly List<Entry> active = new List<Entry>();
        private uint frame;

        public int AuthoredCrownCount => crowns.Length;

        /// <summary>Supply a ground/feet position once when a player spawns or is replaced.</summary>
        public void SetTarget(Transform playerGroundPosition) => target = playerGroundPosition;

        /// <summary>Clear only this player; an old despawn cannot clear its replacement.</summary>
        public void ClearTarget(Transform playerGroundPosition)
        {
            if (target == playerGroundPosition) target = null;
        }

        private void OnEnable()
        {
            frame = 0;
            if (target && target.gameObject.activeInHierarchy) BuildIndex();
        }

        private void OnDisable()
        {
            foreach (var entry in active) entry.Restore();
            active.Clear();
            covering.Clear();
            grid = null;
        }

        private void LateUpdate()
        {
            if (!target && active.Count == 0) return;
            frame++;
            covering.Clear();
            if (target && target.gameObject.activeInHierarchy)
            {
                // Maps without a player need no spatial index until a target appears.
                if (grid == null) BuildIndex();
                Vector2 point = target.position;
                if (grid.TryGetValue(Bucket(point), out var candidates))
                {
                    foreach (var entry in candidates)
                    {
                        float padding = entry.IsCovering ? Mathf.Max(entryPadding, exitPadding) : entryPadding;
                        if (!entry.IsVisible || !entry.Covers(point, padding)) continue;
                        entry.LastSeen = frame;
                        covering.Add(entry);
                        if (entry.Engaged) continue;
                        entry.Begin();
                        active.Add(entry);
                    }
                }
            }

            float alpha = fadedAlpha;
            if (covering.Count > 1)
            {
                // Limit combined opacity across overlapping alpha-blended crowns.
                float share = 1f - Mathf.Pow(1f - overlapOpacityLimit, 1f / covering.Count);
                alpha = Mathf.Min(alpha, share);
            }
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var entry = active[i];
                bool covered = entry.LastSeen == frame && entry.IsVisible;
                entry.IsCovering = covered;
                float goal = covered ? alpha * entry.Original.a : entry.Original.a;
                if (!entry.Advance(goal, covered ? fadeInDuration : fadeOutDuration, dt) || covered) continue;
                entry.Restore();
                int last = active.Count - 1;
                active[i] = active[last];
                active.RemoveAt(last);
            }
        }

        private void BuildIndex()
        {
            grid = new Dictionary<Vector2Int, List<Entry>>(crowns.Length);
            float padding = Mathf.Max(entryPadding, exitPadding);
            foreach (var crown in crowns)
            {
                if (crown == null || crown.FootprintIndex < 0 || crown.FootprintIndex >= footprints.Length) continue;
                var shape = footprints[crown.FootprintIndex];
                if (shape == null || !shape.Sprite || shape.OpaqueRows == null || shape.OpaqueRows.Length != 24) continue;
                Matrix4x4 localToWorld;
                if (crown.Renderer)
                {
                    var r = crown.Renderer;
                    localToWorld = r.localToWorldMatrix;
                    bool flipX = r.flipX, flipY = r.flipY;
                    if (flipX || flipY)
                        localToWorld *= Matrix4x4.Scale(new Vector3(flipX ? -1 : 1, flipY ? -1 : 1, 1));
                }
                else if (crown.Tilemap)
                {
                    var t = crown.Tilemap;
                    localToWorld = t.transform.localToWorldMatrix * Matrix4x4.Translate(t.GetCellCenterLocal(crown.Cell))
                        * t.GetTransformMatrix(crown.Cell);
                }
                else continue;
                if (Mathf.Abs(localToWorld.determinant) < .00001f) continue;

                var entry = new Entry(crown, shape, localToWorld.inverse);
                Vector2 a = localToWorld.MultiplyPoint3x4(shape.Min);
                Vector2 b = localToWorld.MultiplyPoint3x4(shape.Max);
                Vector2 c = localToWorld.MultiplyPoint3x4(new Vector2(shape.Min.x, shape.Max.y));
                Vector2 d = localToWorld.MultiplyPoint3x4(new Vector2(shape.Max.x, shape.Min.y));
                var from = Bucket(Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d)) - Vector2.one * padding);
                var to = Bucket(Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d)) + Vector2.one * padding);
                for (int y = from.y; y <= to.y; y++)
                for (int x = from.x; x <= to.x; x++)
                {
                    var key = new Vector2Int(x, y);
                    if (!grid.TryGetValue(key, out var entries))
                    {
                        entries = new List<Entry>();
                        grid.Add(key, entries);
                    }
                    entries.Add(entry);
                }
            }
        }

        private static Vector2Int Bucket(Vector2 p) =>
            new Vector2Int(Mathf.FloorToInt(p.x / BucketSize), Mathf.FloorToInt(p.y / BucketSize));

        private sealed class Entry
        {
            private readonly Crown crown;
            private readonly Footprint shape;
            private readonly Matrix4x4 worldToLocal;
            private readonly Vector2 inverseSize;
            private TileFlags originalFlags;
            private Color applied;
            private float from, to, elapsed;
            public Color Original { get; private set; }
            public bool Engaged { get; private set; }
            public bool IsCovering;
            public uint LastSeen;

            public Entry(Crown crown, Footprint shape, Matrix4x4 worldToLocal)
            {
                this.crown = crown;
                this.shape = shape;
                this.worldToLocal = worldToLocal;
                var size = shape.Max - shape.Min;
                inverseSize = new Vector2(24f / size.x, 24f / size.y);
            }

            public bool IsVisible => crown.Renderer
                ? crown.Renderer.enabled && crown.Renderer.gameObject.activeInHierarchy && crown.Renderer.sprite == shape.Sprite
                : crown.Tilemap && crown.Tilemap.enabled && crown.Tilemap.gameObject.activeInHierarchy && crown.Tilemap.GetSprite(crown.Cell) == shape.Sprite;

            public bool Covers(Vector2 point, float padding)
            {
                Vector2 p = worldToLocal.MultiplyPoint3x4(point);
                if (Opaque(p)) return true;
                if (padding <= 0f) return false;
                Vector2 x = worldToLocal.MultiplyVector(new Vector2(padding, 0f));
                Vector2 y = worldToLocal.MultiplyVector(new Vector2(0f, padding));
                Vector2 diagonalA = (x + y) * Diagonal;
                Vector2 diagonalB = (x - y) * Diagonal;
                return Opaque(p + x) || Opaque(p - x) || Opaque(p + y) || Opaque(p - y) ||
                       Opaque(p + diagonalA) || Opaque(p - diagonalA) || Opaque(p + diagonalB) || Opaque(p - diagonalB);
            }

            private bool Opaque(Vector2 point)
            {
                int x = Mathf.FloorToInt((point.x - shape.Min.x) * inverseSize.x);
                int y = Mathf.FloorToInt((point.y - shape.Min.y) * inverseSize.y);
                return (uint)x < 24 && (uint)y < 24 && (shape.OpaqueRows[y] & (1 << x)) != 0;
            }

            public void Begin()
            {
                if (crown.Renderer) Original = crown.Renderer.color;
                else
                {
                    Original = crown.Tilemap.GetColor(crown.Cell);
                    originalFlags = crown.Tilemap.GetTileFlags(crown.Cell);
                    if ((originalFlags & TileFlags.LockColor) != 0)
                        crown.Tilemap.RemoveTileFlags(crown.Cell, TileFlags.LockColor);
                }
                applied = Original;
                from = to = Original.a;
                elapsed = 0f;
                Engaged = true;
            }

            public bool Advance(float goal, float duration, float delta)
            {
                if (!Mathf.Approximately(goal, to))
                {
                    from = applied.a;
                    to = goal;
                    elapsed = 0f;
                }
                elapsed += delta;
                float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
                SetAlpha(Mathf.SmoothStep(from, to, t));
                return t >= 1f;
            }

            private void SetAlpha(float value)
            {
                if (Mathf.Approximately(value, applied.a)) return;
                applied.a = value;
                if (crown.Renderer && crown.Renderer.sprite == shape.Sprite) crown.Renderer.color = applied;
                else if (crown.Tilemap && crown.Tilemap.GetSprite(crown.Cell) == shape.Sprite)
                    crown.Tilemap.SetColor(crown.Cell, applied);
            }

            public void Restore()
            {
                if (!Engaged) return;
                if (crown.Renderer) crown.Renderer.color = Original;
                else SetAlpha(Original.a);
                if (crown.Tilemap && crown.Tilemap.GetSprite(crown.Cell) == shape.Sprite)
                    crown.Tilemap.SetTileFlags(crown.Cell, originalFlags);
                Engaged = false;
                IsCovering = false;
            }
        }
    }
}


