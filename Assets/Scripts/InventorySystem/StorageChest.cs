using UnityEngine;

[System.Serializable]
public class ChestItem
{
    public ItemSO item;
    public int amount;
    public int durability = -1;
}

public class StorageChest : MonoBehaviour, IInteractable
{
    public int chestSize = 12;
    public ChestItem[] storedItems;

    private void Awake()
    {
        if (storedItems == null || storedItems.Length < chestSize)
            System.Array.Resize(ref storedItems, chestSize);

        for (int i = 0; i < chestSize; i++)
            storedItems[i] ??= new ChestItem();
    }

    public void Interact()
    {
        if (Inventory.Instance != null)
            Inventory.Instance.OpenChest(this);
    }

    internal void LoadInto(Slot[] slots)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            ChestItem data = storedItems[i];
            if (data.item == null)
                slots[i].ClearSlot();
            else
                slots[i].SetItem(data.item, data.amount, data.durability);
        }
    }

    internal void SaveFrom(Slot[] slots)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            storedItems[i].item = slots[i].GetItem();
            storedItems[i].amount = slots[i].GetAmount();
            storedItems[i].durability = slots[i].GetDurability();
        }
    }

    private void OnDisable()
    {
        if (Inventory.Instance != null && Inventory.Instance.ActiveChest == this)
            Inventory.Instance.CloseInventory();
    }
}
