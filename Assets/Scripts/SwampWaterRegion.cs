using UnityEngine;

namespace CrimsonTide
{
    [DisallowMultipleComponent]
    public sealed class SwampWaterRegion : MonoBehaviour
    {
        public enum Depth : byte { Land, Shallow, Deep }

        [SerializeField] private TextAsset depthMap;
        [SerializeField] private Vector2 origin;
        [SerializeField] private Vector2Int dimensions;
        [SerializeField, Min(1)] private int samplesPerUnit = 12;

        private byte[] samples;

        private void OnEnable()
        {
            samples = depthMap ? depthMap.bytes : null;
            if (samples != null && samples.Length == dimensions.x * dimensions.y) return;

            Debug.LogError("Swamp depth data does not match the baked dimensions.", this);
            samples = null;
        }

        public Depth DepthAt(Vector2 worldPoint)
        {
            if (samples == null || !isActiveAndEnabled) return Depth.Land;

            Vector2 local = transform.InverseTransformPoint(worldPoint);
            Vector2 index = (local - origin) * samplesPerUnit;
            int x = Mathf.FloorToInt(index.x);
            int y = Mathf.FloorToInt(index.y);
            if (x < 0 || x >= dimensions.x || y < 0 || y >= dimensions.y) return Depth.Land;
            return (Depth)samples[y * dimensions.x + x];
        }
    }
}
