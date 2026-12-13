using System;
using Unity.Cinemachine;
using UnityEngine;

public class LOS : MonoBehaviour
{
    public Transform player;
    public bool detected;
    
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            detected = true;
            player = collision.transform;
        }
            
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            detected = false;
            player = null;
        }

    }
}
