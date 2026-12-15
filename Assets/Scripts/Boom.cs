using UnityEngine;

public class Boom : MonoBehaviour
{
    private bool playerInRange = false;

    public void Damage()
    {
        Debug.Log("Damage da duoc goi!");
        Debug.Log("Player In Range: " + playerInRange);

        if (StatsManager.Instance == null)
        {
            Debug.LogError("StatsManager.Instance is null!");
            return;
        }

        if (playerInRange)
        {
            StatsManager.Instance.currentHealth -= 20;

            Debug.Log("Player Health: "
                      + StatsManager.Instance.currentHealth);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
            Debug.Log("Player vao vung no");
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
            Debug.Log("Player ra khoi vung no");
        }
    }
}