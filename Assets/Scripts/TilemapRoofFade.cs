using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CrimsonTide
{
    [RequireComponent(typeof(Tilemap), typeof(TilemapRenderer)), DisallowMultipleComponent]
    public sealed class TilemapRoofFade : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float proximity = 1f;
        [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0.36f;
        [SerializeField, Min(0f)] private float fadeDuration = 0.2f;

        private sealed class Section
        {
            public Sprite Sprite;
            public Matrix4x4 ToLocal;
            public Bounds Area;
            public int Order;
            public Color Color;
        }

        private sealed class Roof
        {
            public readonly List<Section> Sections = new();
            public SpriteRenderer Renderer;
            public float Fade;

            public bool Near(Vector2 point, float distance)
            {
                foreach (Section section in Sections)
                    if (section.Area.SqrDistance(point) <= distance * distance)
                        return true;
                return false;
            }
        }

        private readonly List<Roof> roofs = new();
        private Tilemap map;
        private TilemapRenderer tiles;
        private bool wasEnabled;
        private GameObject player;
        private float nextSearch;

        private void OnEnable()
        {
            map = GetComponent<Tilemap>();
            tiles = GetComponent<TilemapRenderer>();
            wasEnabled = tiles.enabled;
            nextSearch = 0f;
            if (!wasEnabled) return;

            // Preserve the map's bottom-left draw order when composing overlapping tiles.
            var sections = new List<Section>();
            foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
            {
                Sprite sprite = map.GetSprite(cell);
                if (!sprite) continue;
                Matrix4x4 matrix = Matrix4x4.Translate(map.GetCellCenterLocal(cell)) * map.GetTransformMatrix(cell);
                Vector2 size = sprite.rect.size / sprite.pixelsPerUnit;
                Matrix4x4 toLocal = matrix * Matrix4x4.TRS(-(Vector3)sprite.pivot / sprite.pixelsPerUnit,
                    Quaternion.identity, new Vector3(size.x, size.y, 1));
                var area = new Bounds(toLocal.MultiplyPoint3x4(Vector3.zero), Vector3.zero);
                area.Encapsulate(toLocal.MultiplyPoint3x4(Vector3.right));
                area.Encapsulate(toLocal.MultiplyPoint3x4(Vector3.up));
                area.Encapsulate(toLocal.MultiplyPoint3x4(new Vector3(1, 1, 0)));
                sections.Add(new Section { Sprite = sprite, ToLocal = toLocal, Area = area,
                    Order = sections.Count, Color = map.GetColor(cell) });
            }

            // Merge only touching sections, never the empty corners of a group's bounding box.
            foreach (Section section in sections)
            {
                var group = new Roof();
                for (int i = roofs.Count - 1; i >= 0; i--)
                {
                    if (!roofs[i].Sections.Exists(other => Touches(section.Area, other.Area))) continue;
                    group.Sections.AddRange(roofs[i].Sections);
                    roofs.RemoveAt(i);
                }
                group.Sections.Add(section);
                roofs.Add(group);
            }

            var blend = new Material(Resources.Load<Shader>("RoofComposite"));
            foreach (Roof roof in roofs)
            {
                roof.Sections.Sort((a, b) => a.Order.CompareTo(b.Order));
                BuildRoof(roof, blend);
            }
            Destroy(blend);
            tiles.enabled = false;
        }

        private static bool Touches(Bounds a, Bounds b)
        {
            const float tolerance = 0.001f;
            a.Expand(2 * tolerance);
            return a.Intersects(b);
        }

        // Bake once so translucent overlaps don't accumulate alpha during the fade.
        private void BuildRoof(Roof roof, Material blend)
        {
            Vector2 min = roof.Sections[0].Area.min, max = roof.Sections[0].Area.max;
            float ppu = 0;
            foreach (Section part in roof.Sections)
            {
                min = Vector2.Min(min, part.Area.min);
                max = Vector2.Max(max, part.Area.max);
                ppu = Mathf.Max(ppu, part.Sprite.pixelsPerUnit);
            }
            int width = Mathf.CeilToInt((max.x - min.x) * ppu);
            int height = Mathf.CeilToInt((max.y - min.y) * ppu);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Matrix4x4 uvToLocal = Matrix4x4.TRS(min, Quaternion.identity, new Vector3(width / ppu, height / ppu, 1));
            RenderTexture previous = RenderTexture.active;
            var src = RenderTexture.GetTemporary(width, height, 0, texture.graphicsFormat);
            var dst = RenderTexture.GetTemporary(width, height, 0, texture.graphicsFormat);
            try
            {
                RenderTexture.active = src;
                GL.Clear(false, true, Color.clear);
                foreach (Section part in roof.Sections)
                {
                    blend.SetTexture("_Tile", part.Sprite.texture);
                    blend.SetVector("_Tint", part.Color);
                    blend.SetMatrix("_ToTile", part.ToLocal.inverse * uvToLocal);
                    Graphics.Blit(src, dst, blend);
                    (src, dst) = (dst, src);
                }
                Graphics.CopyTexture(src, texture);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(src);
                RenderTexture.ReleaseTemporary(dst);
            }

            var obj = new GameObject("Roof group") { layer = gameObject.layer };
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = min;
            roof.Renderer = obj.AddComponent<SpriteRenderer>();
            roof.Renderer.sprite = Sprite.Create(texture, new Rect(0, 0, width, height),
                Vector2.zero, ppu, 0, SpriteMeshType.FullRect);
            roof.Renderer.sharedMaterial = tiles.sharedMaterial;
            roof.Renderer.sortingLayerID = tiles.sortingLayerID;
            roof.Renderer.sortingOrder = tiles.sortingOrder;
            roof.Renderer.color = map.color;
        }

        private void LateUpdate()
        {
            if ((!player || !player.activeInHierarchy) && Time.unscaledTime >= nextSearch)
            {
                player = GameObject.FindGameObjectWithTag("Player");
                nextSearch = Time.unscaledTime + 0.5f;
            }

            bool hasPlayer = player && player.activeInHierarchy;
            Vector2 point = hasPlayer ? transform.InverseTransformPoint(player.transform.position) : default;
            foreach (Roof roof in roofs)
            {
                float goal = hasPlayer && roof.Near(point, proximity) ? 1f : 0f;
                if (roof.Fade == goal) continue;
                roof.Fade = fadeDuration > 0f
                    ? Mathf.MoveTowards(roof.Fade, goal, Time.deltaTime / fadeDuration)
                    : goal;
                Color color = map.color;
                color.a *= Mathf.Lerp(1f, fadedAlpha, roof.Fade);
                roof.Renderer.color = color;
            }
        }

        private void OnDisable()
        {
            if (tiles) tiles.enabled = wasEnabled;
            foreach (Roof roof in roofs)
            {
                if (!roof.Renderer) continue;
                roof.Renderer.enabled = false;
                Destroy(roof.Renderer.sprite.texture);
                Destroy(roof.Renderer.sprite);
                Destroy(roof.Renderer.gameObject);
            }
            roofs.Clear();
        }
    }
}
