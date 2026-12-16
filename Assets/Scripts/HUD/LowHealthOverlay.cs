using UnityEngine;
using UnityEngine.UI;

public sealed class LowHealthOverlay : Graphic
{
    public static LowHealthOverlay Create()
    {
        var root = new GameObject("Low HP", typeof(RectTransform), typeof(Canvas), typeof(CanvasRenderer));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var overlay = root.AddComponent<LowHealthOverlay>();
        overlay.raycastTarget = false;
        return overlay;
    }

    private void Update()
    {
        canvasRenderer.SetAlpha(0.38f - 0.24f * Mathf.Cos(Time.time * 2f * Mathf.PI * 1.2f));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        float width = Mathf.Min(r.width, r.height) * 0.16f;
        Color32 red = new Color32(210, 0, 0, 255);
        Color32 clear = new Color32(210, 0, 0, 0);

        // Two concentric rectangles leave the centre completely clear.
        for (int i = 0; i < 4; i++)
        {
            bool left = i == 0 || i == 1;
            bool bottom = i == 0 || i == 3;
            Vector2 corner = new Vector2(left ? r.xMin : r.xMax, bottom ? r.yMin : r.yMax);
            Vector2 inset = new Vector2(left ? width : -width, bottom ? width : -width);
            mesh.AddVert(corner, red, Vector2.zero);
            mesh.AddVert(corner + inset, clear, Vector2.zero);
        }

        for (int i = 0; i < 8; i += 2)
        {
            int next = (i + 2) % 8;
            mesh.AddTriangle(i, next, next + 1);
            mesh.AddTriangle(i, next + 1, i + 1);
        }
    }
}
