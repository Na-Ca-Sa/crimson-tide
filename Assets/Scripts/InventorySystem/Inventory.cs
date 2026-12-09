using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.tvOS;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    public GameObject hotbarObj;
    public GameObject inventorySlotParent;
    public GameObject container;
    public Image dragIcon;

    public Transform playerPosition;
    public float pickupRange = 2f;
    public Color hoverColor = Color.yellow;

    private Item hoveredItem;
    private SpriteRenderer hoveredSpriteRenderer;
    private Color originalSpriteColor;

    private int equippedHotbarIndex = 0;
    public float equippedOpacity = 0.9f;
    public float normalOpacity = 0.5f;

    public GameObject itemDescriptionParent;
    public Image itemDescriptionImage;
    public TextMeshProUGUI descriptionItemNameText;
    public TextMeshProUGUI itemDescriptionText;

    private List<Slot> inventorySlots = new List<Slot>();
    private List<Slot> hotbarSlots = new List<Slot>();
    private List<Slot> allSlots = new List<Slot>();
    private Slot draggedSlot = null;
    private bool isDragging = false;
    private void Awake()
    {
        inventorySlots.AddRange(inventorySlotParent.GetComponentsInChildren<Slot>());
        hotbarSlots.AddRange(hotbarObj.GetComponentsInChildren<Slot>());
        allSlots.AddRange(inventorySlots);
        allSlots.AddRange(hotbarSlots);
    }
    private void Start()
    {
        container.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame)
        { 
            // Debug.Log("Key pressed");
            container.SetActive(!container.activeInHierarchy);
        }
        // Debug.Log(container.activeInHierarchy);

        DetectHoveredItem();
        PickupHoveredItem();

        StartDrag();
        UpdateDragItemPosition();
        EndDrag();

        HandleHotbarSelection();
        HandleDropEquippedItem();
        UpdateHotbarOpacity();

        UpdateItemDescription();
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
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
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
        if(Mouse.current.leftButton.wasReleasedThisFrame && isDragging)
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
            dragIcon.transform.position = Mouse.current.position.ReadValue();
        }
    }

    private void DetectHoveredItem()
    {
        // removes the previous highlight
        RestorePreviousHighlight();
        hoveredItem = null;

        // check camera and mouse
        if (Camera.main == null || Mouse.current == null)
            return;

        // prevent interact with world objects through UI elements.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            Debug.Log("Pointer is over a UI game object.");
            return;
        }

        // get mouse position
        Vector2 mouseScreenPosition = Mouse.current.position.ReadValue();
        float distanceFromCameraToItemPlane = Mathf.Abs(Camera.main.transform.position.z);
        Vector3 screenPosition = new Vector3(
            mouseScreenPosition.x,
            mouseScreenPosition.y,
            distanceFromCameraToItemPlane
        );
        Vector3 mouseWorldPosition = Camera.main.ScreenToWorldPoint(screenPosition);

        // 2D items need a Collider2D (for example, BoxCollider2D or CircleCollider2D).
        Collider2D hitCollider = Physics2D.OverlapPoint(mouseWorldPosition, Physics2D.AllLayers);
        if (hitCollider == null)
            return;

        // GetComponentInParent also supports a collider placed on a child object.
        Item item = hitCollider.GetComponentInParent<Item>();
        if (item == null)
            return;

        hoveredItem = item;
        hoveredSpriteRenderer = item.GetComponentInChildren<SpriteRenderer>();

        if (hoveredSpriteRenderer != null)
        {
            originalSpriteColor = hoveredSpriteRenderer.color;
            hoveredSpriteRenderer.color = hoverColor;
        }
    }

    private void RestorePreviousHighlight()
    {
        if (hoveredSpriteRenderer != null)
            hoveredSpriteRenderer.color = originalSpriteColor;

        hoveredSpriteRenderer = null;
    }

    private void PickupHoveredItem()
    {
        if (hoveredItem == null || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (playerPosition == null)
        {
            return;
        }

        float distanceToItem = Vector2.Distance(playerPosition.position, hoveredItem.transform.position);
        if (distanceToItem > pickupRange)
            return;

        AddItem(hoveredItem.item, hoveredItem.amount);
        Destroy(hoveredItem.gameObject);
        hoveredItem = null;
        hoveredSpriteRenderer = null;
    }

    private void UpdateHotbarOpacity()
    {
        for (int i = 0; i < hotbarSlots.Count; i++)
        {
            Image icon = hotbarSlots[i].GetComponent<Image>();
            if (icon != null)
            {
                icon.color = (i == equippedHotbarIndex) ? new Color(1, 1, 1, equippedOpacity) : new Color(1, 1, 1, normalOpacity);
            }
        }
    }
    
    private void HandleHotbarSelection()
    {
        for (int i = 0; i < hotbarSlots.Count; i++)
        {
            if (Keyboard.current == null)
                return;

            Key targetKey = Key.Digit1 + i;
            
            if (Keyboard.current[targetKey].wasPressedThisFrame)
            {
                equippedHotbarIndex = i;
                UpdateHotbarOpacity();
            }
        }
    }

    private void HandleDropEquippedItem()
    {
        if (Keyboard.current == null) return;
        if (!Keyboard.current.qKey.wasPressedThisFrame) return;
        
        Slot equippedSlot = hotbarSlots[equippedHotbarIndex];

        if(!equippedSlot.HasItem()) return;

        ItemSO itemSO = equippedSlot.GetItem();
        GameObject prefab = itemSO.itemPrefab;

        if (prefab == null) return;

        GameObject dropped = Instantiate(prefab, playerPosition.position, Quaternion.identity);

        Item item = dropped.GetComponent<Item>();
        item.item = itemSO;
        item.amount = equippedSlot.GetAmount();

        equippedSlot.ClearSlot();
    }

    private void UpdateItemDescription()
    {
        Slot hoveredSlot = GetHoveredSlot();
        
        if (hoveredSlot != null)
        {
            ItemSO hoveredItem = hoveredSlot.GetItem();

            if (hoveredItem != null)
            {
                itemDescriptionParent.SetActive(true);
                itemDescriptionImage.sprite = hoveredItem.icon;
                descriptionItemNameText.text = hoveredItem.itemName;
                itemDescriptionText.text = hoveredItem.description;
                return;
            }
            itemDescriptionParent.SetActive(false);
            
        }
    }
    public void ConsumeEquippedItem(int amount = 1)
    {
        Slot equippedSlot = hotbarSlots[equippedHotbarIndex];

        if (!equippedSlot.HasItem()) return;

        int newAmount = equippedSlot.GetAmount() - amount;

        if (newAmount <= 0)
        {
            equippedSlot.ClearSlot();
        }
        else
        {
            equippedSlot.SetItem(equippedSlot.GetItem(), newAmount);
        }
    }

    public ItemSO GetEquippedItem()
    {
        Slot equippedSlot = hotbarSlots[equippedHotbarIndex];
        if (!equippedSlot.HasItem()) return null;
        ItemSO equippedItem = equippedSlot.GetItem();
        return equippedItem;
    }
}
