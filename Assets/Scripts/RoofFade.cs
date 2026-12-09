using UnityEngine;

public class RoofFade : MonoBehaviour
{
    SpriteRenderer sr;
    Color c;
    float alpha;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

        
    }
    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        c = sr.color;
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            c.a = 0.36f;
            sr.color = c;
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            c.a = 1f;
            sr.color = c;
        }
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
