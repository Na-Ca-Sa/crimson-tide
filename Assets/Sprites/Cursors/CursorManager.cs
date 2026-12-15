using UnityEngine;

public class CursorManager : MonoBehaviour
{
    [SerializeField] private Texture2D NormalCursor;
    [SerializeField] private Texture2D ShootCursor;
    Vector2 hotspot = new Vector2(16, 16);

    internal static Texture2D CreateCombatCursor()
    {
        const int size = 32;
        const int center = size / 2;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.alphaIsTransparency = true;
        texture.SetPixels32(new Color32[size * size]);

        for (int offset = 4; offset <= 9; offset++)
        {
            texture.SetPixel(center - offset, center - 1, Color.white);
            texture.SetPixel(center + offset, center - 1, Color.white);
            texture.SetPixel(center, center - 1 - offset, Color.white);
            texture.SetPixel(center, center - 1 + offset, Color.white);
        }

        texture.Apply();
        return texture;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Cursor.SetCursor(NormalCursor, hotspot, CursorMode.ForceSoftware);
    }

    // Update is called once per frame
    void Update()
    {
        if (Gun.Instance.IsHoldingGun == true || Gun.Instance.IsHoldingAxe == true)
        {
     

                Cursor.SetCursor(ShootCursor, hotspot, CursorMode.ForceSoftware);

        }
        else
        {
            Cursor.SetCursor(NormalCursor, hotspot, CursorMode.ForceSoftware);
        }
    }
}
