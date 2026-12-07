using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    public GameObject hotbarObj;
    public GameObject inventorySlotParent;
    public Image dragIcon;
    private List<Slot> inventorySlots = new List<Slot>();
    private List<Slot> hotbarSlots = new List<Slot>();
    private List<Slot> allSlots = new List<Slot>();
    private Slot draggedSlot = null;
    private bool isDragging = false;
    private void Awake()
    {
        inventorySlots.AddRange((IEnumerable<Slot>)inventorySlotParent.GetComponentInChildren<Slot>());
        hotbarSlots.AddRange((IEnumerable<Slot>)hotbarObj.GetComponentInChildren<Slot>());
        allSlots.AddRange(inventorySlots);
        allSlots.AddRange(hotbarSlots);
    }

    // Update is called once per frame
    void Update()
    {
        StartDrag();
        UpdateDragItemPosition();
        EndDrag();
    }

    public void AddItem(ItemSO itemToAdd, int amount)
    {
        int remaining = amount;

        foreach (Slot slot in allSlots) // loop through all slots in the inventory and hotbar
        {
            if (slot.HasItem() && slot.GetItem() == itemToAdd)
            {
                int currentAmount = slot.GetAmount();
                int maxStackSize = itemToAdd.maxStackSize;

                if (currentAmount < maxStackSize)
                {
                    int spaceLeft = maxStackSize - currentAmount;
                    int amountToAdd = Mathf.Min(spaceLeft, remaining);

                    slot.SetItem(itemToAdd, currentAmount + amountToAdd);
                    remaining -= amountToAdd;
                    
                    if (remaining <= 0)
                    {
                        return; // no remainder
                    }
                }
            }
        }

        foreach (Slot slot in allSlots)
        {
            if (!slot.HasItem())
            {
                int amountToPlace = Mathf.Min(itemToAdd.maxStackSize, remaining);
                slot.SetItem(itemToAdd, amountToPlace);
                remaining -= amountToPlace;

                if (remaining <= 0)
                {
                    return; 
                }
            }
        }

        if (remaining > 0)
        {
            Debug.Log("Not enough space in inventory for " + remaining + " " + itemToAdd.itemName);
        }
    }

    private void StartDrag()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Slot hovered = GetHoveredSlot();

            if (hovered != null && hovered.HasItem())
            {
                draggedSlot = hovered;
                isDragging = true;

                // show drag icon
                dragIcon.sprite = hovered.GetItem().icon;
                dragIcon.color = new Color(1, 1, 1, 0.5f); // change alpha value
                dragIcon.enabled = true;
            }
        }
    }

    private void EndDrag()
    {
        if(Input.GetMouseButtonUp(0) && isDragging)
        {
            Slot hovered = GetHoveredSlot();
            if (hovered != null)
            {
                HandleDrop(draggedSlot, hovered);

                dragIcon.enabled = false;
                draggedSlot = null;
                isDragging = false;
            }
        }
    }

    private Slot GetHoveredSlot()
    {
        foreach (Slot slot in allSlots)
        {
            if (slot.hovering)
            {
                return slot;
            }
        }
        return null;
    }

    private void HandleDrop(Slot from, Slot to)
    {
        if (from == to)
        {
            return; // do nothing if the same slot
        }

        // Stack items if same item
        if (to.HasItem() && to.GetItem() == from.GetItem())
        {
            int max = to.GetItem().maxStackSize;
            int space = max - to.GetAmount();
            
            if (space > 0)
            {
                int moveAmount = Mathf.Min(space, from.GetAmount());

                to.SetItem(to.GetItem(), to.GetAmount() + moveAmount);
                from.SetItem(from.GetItem(), from.GetAmount() - moveAmount);

                if (from.GetAmount() <= 0)
                {
                    from.ClearSlot();
                }
                return;
            }
        }

        // Different items
        if (to.HasItem())
        {
            ItemSO tempItem = to.GetItem();
            int tempAmount = to.GetAmount();

            to.SetItem(from.GetItem(), from.GetAmount());
            from.SetItem(tempItem, tempAmount);
            return;
        }

        // Empty slot
        to.SetItem(from.GetItem(), from.GetAmount());
        from.ClearSlot();
    }
    private void UpdateDragItemPosition()
    {
        if (isDragging)
        {
            dragIcon.transform.position = Input.mousePosition;
        }
    }
}
