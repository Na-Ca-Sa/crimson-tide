using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CrimsonTide
{
    [RequireComponent(typeof(Tilemap)), DisallowMultipleComponent]
    public sealed class TilemapRoofFade : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float proximity = 1f;
        [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0.36f;
        [SerializeField, Min(0f)] private float fadeDuration = 0.2f;

        private sealed class Roof
        {
            public readonly List<Vector3Int> Cells = new();
            public Bounds Area;
            public float Fade;
        }

        private readonly List<Roof> roofs = new();
        private readonly Dictionary<Vector3Int, Color> colors = new();
        private Tilemap map;
        private GameObject player;
        private float nextSearch;

        private void OnEnable()
        {
            map = GetComponent<Tilemap>();
            nextSearch = 0f;
            foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
            {
                Sprite sprite = map.GetSprite(cell);
                if (!sprite) continue;

                // Each tile is a large roof section, sometimes mirrored.
                Bounds area = sprite.bounds;
                area.center = map.GetCellCenterLocal(cell) +
                    map.GetTransformMatrix(cell).MultiplyPoint3x4(area.center);
                colors.Add(cell, map.GetColor(cell));
                var roof = new Roof { Area = area };
                roof.Cells.Add(cell);

                // A section can bridge two previously separate groups.
                for (int i = roofs.Count - 1; i >= 0; i--)
                {
                    if (!area.Intersects(roofs[i].Area)) continue;
                    roof.Area.Encapsulate(roofs[i].Area);
                    roof.Cells.AddRange(roofs[i].Cells);
                    roofs.RemoveAt(i);
                }
                roofs.Add(roof);
            }
        }

        private void LateUpdate()
        {
            if ((!player || !player.activeInHierarchy) && Time.unscaledTime >= nextSearch)
            {
                player = GameObject.FindGameObjectWithTag("Player");
                nextSearch = Time.unscaledTime + 0.5f;
            }

            bool hasPlayer = player && player.activeInHierarchy;
            Vector3 point = hasPlayer ? transform.InverseTransformPoint(player.transform.position) : default;
            foreach (Roof roof in roofs)
            {
                point.z = roof.Area.center.z;
                bool near = hasPlayer && roof.Area.SqrDistance(point) <= proximity * proximity;
                float goal = near ? 1f : 0f;
                if (roof.Fade == goal) continue;
                roof.Fade = fadeDuration > 0f
                    ? Mathf.MoveTowards(roof.Fade, goal, Time.deltaTime / fadeDuration)
                    : goal;
                Apply(roof, Mathf.Lerp(1f, fadedAlpha, roof.Fade));
            }
        }

        private void Apply(Roof roof, float opacity)
        {
            foreach (Vector3Int cell in roof.Cells)
            {
                Color color = colors[cell];
                color.a *= opacity;
                TileFlags flags = map.GetTileFlags(cell);
                map.RemoveTileFlags(cell, TileFlags.LockColor);
                map.SetColor(cell, color);
                map.SetTileFlags(cell, flags);
            }
        }

        private void OnDisable()
        {
            foreach (Roof roof in roofs)
                if (map && roof.Fade > 0f) Apply(roof, 1f);
            roofs.Clear();
            colors.Clear();
        }
    }
}
