using UnityEngine;

public class CursorManager : MonoBehaviour
{
    [SerializeField] private Texture2D NormalCursor;
    [SerializeField] private Texture2D ShootCursor;
    Vector2 hotspot = new Vector2(16, 16);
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
