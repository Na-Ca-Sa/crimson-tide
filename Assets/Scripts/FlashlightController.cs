using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public sealed class FlashlightController : MonoBehaviour
{
    [SerializeField] private SpriteMask flashlightMask;
    [SerializeField] private Light2D flashlight;
    [SerializeField] private SpriteMask playerMask;
    [SerializeField] private Light2D playerLight;
    [SerializeField] private LayerMask obstacles = (1 << 0) | (1 << 3); // Default and Map

    private const int RayCount = 1536;
    private readonly Vector2[] directions = new Vector2[RayCount];
    private readonly float[] distances = new float[RayCount];
    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(16);
    private readonly Dictionary<Collider2D, bool> lightBlockers = new();
    private Texture2D distanceMap;
    private Material visibility;
    private Surface cone, circle, beam, glow;
    private RoofLight roofBeam, roofGlow;
    private Light2D.LightType originalType;
    private float innerRadius;

    private void OnEnable()
    {
        // Existing scenes have both day/night light fields wired to the spot.
        if (!playerLight) playerLight = transform.Find("CircleLight")?.GetComponent<Light2D>();
        if (!playerMask) playerMask = transform.Find("CircleLightMask")?.GetComponent<SpriteMask>();

        visibility = new Material(Resources.Load<Shader>("LightMaskVisibility"));
        distanceMap = new Texture2D(RayCount, 1, TextureFormat.RFloat, false, true)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        visibility.SetTexture("_Distances", distanceMap);
        for (int i = 0; i < RayCount; i++)
        {
            float angle = i * (2 * Mathf.PI / RayCount);
            directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        // Copy the original lights before installing the wall-clipped cookies.
        roofBeam = RoofLight.Create(flashlight);
        roofGlow = RoofLight.Create(playerLight);
        cone = new Surface(flashlightMask, 512);
        beam = new Surface(flashlight, 1024, 2 * flashlight.pointLightOuterRadius);
        if (playerMask) circle = new Surface(playerMask, 1024);
        if (playerLight)
        {
            // Freeform lights cannot sample cookies. Preserve the circle's core and falloff.
            originalType = playerLight.lightType;
            float core = 0;
            foreach (Vector3 point in playerLight.shapePath)
                core = Mathf.Max(core, point.magnitude);
            float radius = core + playerLight.shapeLightFalloffSize;
            innerRadius = core / radius;
            glow = new Surface(playerLight, 256, 2 * radius);
            playerLight.lightType = Light2D.LightType.Sprite;
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            flashlightMask.enabled = flashlight.enabled = !flashlight.enabled;
    }

    private void LateUpdate()
    {
        roofBeam?.Sync();
        roofGlow?.Sync();
        Vector2 origin = transform.position;
        float range = Mathf.Max(circle?.Range(origin) ?? 0, glow?.Range(origin) ?? 0);
        if (flashlight.enabled)
        {
            range = Mathf.Max(range, cone.Range(origin));
            range = Mathf.Max(range, flashlight.pointLightOuterRadius + Vector2.Distance(origin, flashlight.transform.position));
        }

        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(obstacles);
        lightBlockers.Clear();
        // Adjacent casts meet even at maximum range, so narrow edges cannot slip between rays.
        float halfGap = range * Mathf.Sin(Mathf.PI / RayCount);
        for (int i = 0; i < RayCount; i++)
        {
            int count = Physics2D.CircleCast(origin, halfGap, directions[i], filter, hits, range);
            distances[i] = range;
            for (int j = 0; j < count; j++)
            {
                var obstacle = hits[j].collider;
                if (!BlocksLight(obstacle)) continue;
                distances[i] = hits[j].distance;
                break;
            }
        }
        distanceMap.SetPixelData(distances, 0);
        distanceMap.Apply(false);

        circle?.Draw(visibility, origin);
        glow?.Draw(visibility, origin, innerRadius);
        if (flashlight.enabled)
        {
            cone.Draw(visibility, origin);
            beam.Draw(visibility, origin);
        }
    }

    private bool BlocksLight(Collider2D obstacle)
    {
        // Check each collider once per frame, even when many rays cross the lake.
        if (lightBlockers.TryGetValue(obstacle, out bool blocks)) return blocks;
        blocks = !obstacle.CompareTag("CanopyTrunk")
            && !obstacle.transform.IsChildOf(transform)
            && obstacle.name != "TM_LkeWa";
        lightBlockers.Add(obstacle, blocks);
        return blocks;
    }

    private void OnDisable()
    {
        roofBeam?.Release();
        roofGlow?.Release();
        if (playerLight && glow != null) playerLight.lightType = originalType;
        glow?.Release();
        beam?.Release();
        cone?.Release();
        circle?.Release();
        Destroy(distanceMap);
        Destroy(visibility);
    }

    // The roof's own alpha blends unoccluded light over the shadowed interior.
    private sealed class RoofLight
    {
        private readonly Light2D source, roof;
        private readonly int[] originalLayers;

        public static RoofLight Create(Light2D source)
        {
            int layer = SortingLayer.NameToID("Roof");
            if (!source || layer == 0 || System.Array.IndexOf(source.targetSortingLayers, layer) < 0)
                return null;
            return new RoofLight(source, layer);
        }

        private RoofLight(Light2D source, int layer)
        {
            this.source = source;
            originalLayers = source.targetSortingLayers;
            roof = Instantiate(source, source.transform.parent, false);
            roof.name = source.name + " (Roof)";
            roof.targetSortingLayers = new[] { layer };
            roof.shadowsEnabled = false;
            roof.volumetricEnabled = false;
            source.targetSortingLayers = System.Array.FindAll(originalLayers, id => id != layer);
        }

        public void Sync()
        {
            roof.enabled = source.isActiveAndEnabled;
            if (!roof.enabled) return;
            roof.intensity = source.intensity;
            roof.color = source.color;
            Transform t = source.transform;
            roof.transform.SetLocalPositionAndRotation(t.localPosition, t.localRotation);
            roof.transform.localScale = t.localScale;
        }

        public void Release()
        {
            if (source) source.targetSortingLayers = originalLayers;
            if (!roof) return;
            roof.enabled = false;
            Destroy(roof.gameObject);
        }
    }

    // SpriteMask and URP cookies both require a Sprite backed by a Texture2D.
    // Keep the same sprite while updating its pixels entirely on the GPU.
    private sealed class Surface
    {
        private readonly SpriteMask mask;
        private readonly Light2D light;
        private readonly Sprite original, output;
        private readonly Texture2D texture;
        private readonly Vector2 size, pivot;
        private readonly Vector4 sourceRect = new Vector4(0, 0, 1, 1);

        public Surface(SpriteMask target, int resolution)
        {
            mask = target;
            original = mask.sprite;
            Rect rect = original.rect;
            size = rect.size / original.pixelsPerUnit;
            pivot = original.pivot / rect.size;
            Texture2D source = original.texture;
            sourceRect = new Vector4(rect.x / source.width, rect.y / source.height,
                                     rect.width / source.width, rect.height / source.height);
            texture = CreateTexture(resolution, Mathf.RoundToInt(resolution * size.y / size.x));
            output = CreateSprite();
            mask.sprite = output;
        }

        public Surface(Light2D target, int resolution, float diameter)
        {
            light = target;
            original = light.lightCookieSprite;
            size = Vector2.one * diameter;
            pivot = Vector2.one * 0.5f;
            texture = CreateTexture(resolution, resolution);
            output = CreateSprite();
            light.lightCookieSprite = output;
        }

        private static Texture2D CreateTexture(int width, int height) =>
            new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };

        private Sprite CreateSprite() => Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            pivot, texture.width / size.x, 0, SpriteMeshType.FullRect);

        private Matrix4x4 UVToWorld()
        {
            Transform t = mask ? mask.transform : light.transform;
            Matrix4x4 world = t.localToWorldMatrix;
            Vector2 center = pivot;
            if (light && light.lightType == Light2D.LightType.Point)
            {
                // URP point lights ignore transform scale and offset lookup UV by half a 256px texel.
                world = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
                center += Vector2.one * (0.5f / 256);
            }
            return world * Matrix4x4.TRS(-center * size, Quaternion.identity, new Vector3(size.x, size.y, 1));
        }

        public float Range(Vector2 origin)
        {
            Matrix4x4 matrix = UVToWorld();
            float range = 0;
            for (int i = 0; i < 4; i++)
                range = Mathf.Max(range, Vector2.Distance(origin, matrix.MultiplyPoint3x4(new Vector3(i & 1, i >> 1))));
            return range;
        }

        public void Draw(Material material, Vector2 origin, float inner = -1)
        {
            material.SetMatrix("_UVToOffset", Matrix4x4.Translate(-origin) * UVToWorld());
            material.SetVector("_SourceRect", sourceRect);
            material.SetFloat("_InnerRadius", inner);
            RenderTexture previous = RenderTexture.active;
            RenderTexture buffer = RenderTexture.GetTemporary(texture.width, texture.height, 0, texture.graphicsFormat);
            Graphics.Blit(original ? original.texture : Texture2D.whiteTexture, buffer, material);
            Graphics.CopyTexture(buffer, texture);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(buffer);
        }

        public void Release()
        {
            if (mask) mask.sprite = original;
            if (light) light.lightCookieSprite = original;
            Destroy(output);
            Destroy(texture);
        }
    }
}
