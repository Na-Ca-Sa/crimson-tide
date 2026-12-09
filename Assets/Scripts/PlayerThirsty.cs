using UnityEngine;

public class PlayerThirsty : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StatsManager.Instance.currentThirst = 67;
    }

    // Update is called once per frame
    public void DrinkWater(int amount)
    {

        StatsManager.Instance.currentThirst += amount;
        if (StatsManager.Instance.currentThirst > StatsManager.Instance.maxThirst)
        {
            StatsManager.Instance.currentThirst = StatsManager.Instance.maxThirst;
        }
    }
}
