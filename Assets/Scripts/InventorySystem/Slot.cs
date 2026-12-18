using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Slot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public bool hovering;

    private ItemSO heldItem;
    private int itemAmount;
    private int durability = -1;

    private Image iconImage;
    private TextMeshProUGUI amountText;

    private void Awake()
    {
        iconImage = transform.GetChild(0).GetComponent<Image>();
        amountText = transform.GetChild(1).GetComponent<TextMeshProUGUI>();
    }

    public ItemSO GetItem()
    {
        return heldItem;
    }

    public int GetAmount()
    {
        return itemAmount;
    }

    public int GetDurability()
    {
        return durability;
    }

    public void SetItem(ItemSO item, int amount = 1, int newDurability = -1)
    {
        heldItem = item;
        itemAmount = amount;

        // Vũ khí: giữ độ bền cũ, hoặc lấy đầy nếu là đồ mới.
        if (item is WeaponSO weapon)
            durability = newDurability >= 0 ? newDurability : weapon.maxDurability;
        else
            durability = -1;

        UpdateSlot();
    }

    public void UpdateSlot()
    {
        if (iconImage == null)
        {
            iconImage = transform.GetChild(0).GetComponent<Image>();
            amountText = transform.GetChild(1).GetComponent<TextMeshProUGUI>();
        }
        if (heldItem != null)
        {
            iconImage.enabled = true;
            iconImage.sprite = heldItem.icon;
            iconImage.preserveAspect = true; // keep the aspect ratio of the icon image

            // Vũ khí hiện % độ bền thay cho số lượng.
            if (heldItem is WeaponSO weapon && weapon.maxDurability > 0)
                amountText.text = Mathf.CeilToInt(100f * durability / weapon.maxDurability) + "%";
            else
                amountText.text = itemAmount.ToString();
        }
        else
        {
            iconImage.enabled = false;
            amountText.text = "";
        }
    }

    public int AddAmount(int amountToAdd)
    {
        itemAmount += amountToAdd;
        UpdateSlot();
        return itemAmount;
    }

    public int RemoveAmount(int amountToRemove)
    {
        itemAmount -= amountToRemove;
        if (itemAmount <= 0)
        {
            ClearSlot();
        }
        else
        {
            UpdateSlot();
        }

        return itemAmount;
    }

    public void ClearSlot()
    {
        heldItem = null;
        itemAmount = 0;
        durability = -1;
        UpdateSlot();
    }

    public void ReduceDurability(int amount)
    {
        if (!(heldItem is WeaponSO weapon) || weapon.maxDurability <= 0)
            return;

        durability -= amount;
        if (durability <= 0)
            ClearSlot(); // vũ khí hỏng
        else
            UpdateSlot();
    }

    public bool HasItem()
    {
        return heldItem != null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Inventory inventory = Inventory.Instance;
        if (inventory == null || (!inventory.AnimatesUI && !inventory.container.activeInHierarchy))
            return;
        hovering = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
    }

    private void OnDisable()
    {
        hovering = false;
    }
}
