using UnityEngine;
using UnityEngine.InputSystem;

public class ConsumeItem : MonoBehaviour
{
    [Header("Health")]
    public int bangGoHealthIncrease = 10;
    public int MedkitHealthIncrease = 50;

    [Header("Thirt")]
    public int chaiNuocThirstIncrease = 10;

    [Header("Hunger")]
    public int MiLyHungerIncrease = 20;



    // Update is called once per frame
    void Update()
    {
        if (StatsManager.Instance == null || Inventory.Instance == null) return;

        ItemSO equippedItem = Inventory.Instance.GetEquippedItem();

        if (equippedItem == null) return;

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            if (equippedItem.itemName == "BangGo")
            {
                UseBangGo();
            }

            if (equippedItem.itemName == "ChaiNuoc")
            {
                UseChaiNuoc();
            }

            if (equippedItem.itemName == "MiLy")
            {
                UseMiLy();
            }

            if (equippedItem.itemName == "Medkit")
            {
                UseMedkit();
            }
        }
    }

    private void UseBangGo()
    {
        if (StatsManager.Instance.currentHealth < StatsManager.Instance.maxHealth)
        {
            Inventory.Instance.ConsumeEquippedItem(1);
            StatsManager.Instance.currentHealth = Mathf.Min(StatsManager.Instance.currentHealth + bangGoHealthIncrease, StatsManager.Instance.maxHealth);
            Debug.Log("Player health increased by " + bangGoHealthIncrease + ". Current health: " + StatsManager.Instance.currentHealth);
        }
        else
        {
            Debug.Log("Player is already at max health!");
            // display a message to the player that they are already at max health
        }
    }

    private void UseChaiNuoc()
    {
        if (StatsManager.Instance.currentThirst < StatsManager.Instance.maxThirst)
        {
            Inventory.Instance.ConsumeEquippedItem(1);
            StatsManager.Instance.currentThirst = Mathf.Min(StatsManager.Instance.currentThirst + chaiNuocThirstIncrease, StatsManager.Instance.maxThirst);
            Debug.Log("Player thirst increased by " + chaiNuocThirstIncrease + ". Current thirst: " + StatsManager.Instance.currentThirst);
        }
        else
        {
            Debug.Log("Player is already at max thirst!");
        }
    }

    private void UseMiLy()
    {
        if (StatsManager.Instance.currentHunger < StatsManager.Instance.maxHunger)
        {
            Inventory.Instance.ConsumeEquippedItem(1);
            StatsManager.Instance.currentHunger = Mathf.Min(StatsManager.Instance.currentHunger + MiLyHungerIncrease, StatsManager.Instance.maxHunger);
            Debug.Log("Player hunger increased by " + MiLyHungerIncrease + ". Current hunger: " + StatsManager.Instance.currentHunger);
        }
        else
        {
            Debug.Log("Player is already at max hunger!");
        }
    }

    private void UseMedkit()
    {
        if (StatsManager.Instance.currentHealth < StatsManager.Instance.maxHealth)
        {
            Inventory.Instance.ConsumeEquippedItem(1);
            StatsManager.Instance.currentHealth = Mathf.Min(StatsManager.Instance.currentHealth + MedkitHealthIncrease, StatsManager.Instance.maxHealth);
            Debug.Log("Player health increased by " + MedkitHealthIncrease + ". Current health: " + StatsManager.Instance.currentHealth);
        }
        else
        {
            Debug.Log("Player is already at max health!");
            // display a message to the player that they are already at max health
        }
    }
}
