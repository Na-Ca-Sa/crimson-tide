using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    public static Inventory Instance;

    public GameObject hotbarObj;
    public GameObject inventorySlotParent;
    public GameObject container;

    public GameObject inventoryPanel;
    public GameObject craftingPanel;

    public Image inventoryTabBTN;
    public Sprite defaultInventorySprite;
    public Sprite selectedInventorySprite;
    public Image craftingTabBTN;
    public Sprite defaultCraftingSprite;
    public Sprite selectedCraftingSprite;

    public Sprite defaultSlotSprite;
    public Sprite selectedSlotSprite;
    public Sprite hoveringSlot;

    public GameObject dragContainer;
    public Image dragIcon;
    public Image dragBackground;

    public Transform playerPosition;
    public float pickupRange = 2f;

    private Item hoveredItem;
    private SpriteRenderer hoveredSpriteRenderer;
    private Color originalSpriteColor;
    private SpriteRenderer currentSprite;
    private GameObject glow;

    private int equippedHotbarIndex = 0;
    public float equippedOpacity = 0.9f;
    public float normalOpacity = 0.5f;

    public GameObject itemDescriptionParent;
    public Image itemDescriptionImage;
    public TextMeshProUGUI descriptionItemNameText;
    public TextMeshProUGUI itemDescriptionText;

    public List<Recipe> allRecipes = new List<Recipe>();
    public Transform craftingGrid;
    public GameObject craftingBtnPrefab;
    public GameObject itemNeededUIPrefab;

    private List<Slot> inventorySlots = new List<Slot>();
    private List<Slot> hotbarSlots = new List<Slot>();
    private List<Slot> allSlots = new List<Slot>();

    private Slot draggedSlot = null;
    private bool isDragging = false;
    private int lastPickupFrame = -1;

    // Cho MeleeCombat biết khi nào chuột đang được dùng cho việc khác.
    public bool IsOpen => container.activeSelf;
    public bool IsUsingMouseOnItem => isDragging || hoveredItem != null || lastPickupFrame == Time.frameCount;
    private void Awake()
    {
        Instance = this;

        inventorySlots.AddRange(inventorySlotParent.GetComponentsInChildren<Slot>());
        hotbarSlots.AddRange(hotbarObj.GetComponentsInChildren<Slot>());
        allSlots.AddRange(inventorySlots);
        allSlots.AddRange(hotbarSlots);

        PopulateCraftingGrid();
    }
    void Start()
    {
        container.SetActive(false);
        itemDescriptionParent.SetActive(false);

        dragContainer.SetActive(false);

        ShowInventoryTab();
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame)
        {
            // Debug.Log("Key pressed");
            container.SetActive(!container.activeInHierarchy);

            dragContainer.SetActive(false);

            draggedSlot = null;
            isDragging = false;

        }
        // Debug.Log(container.activeInHierarchy);

        DetectHoveredItem();
        PickupHoveredItem();

        StartDrag();
        UpdateDragItemPosition();
        EndDrag();

        UpdateSlotVisuals();
        HandleHotbarSelection();
        HandleDropEquippedItem();

        UpdateItemDescription();
    }

    public int AddItem(ItemSO itemToAdd, int amount, bool hotbarFirst = false, int durability = -1)
    {
        int remaining = amount;

        List<Slot> targetSlots = new List<Slot>();

        if (hotbarFirst)
        {
            targetSlots.AddRange(hotbarSlots);
            targetSlots.AddRange(inventorySlots);
        }
        else
        {
            targetSlots.AddRange(allSlots);
        }

        foreach (Slot slot in targetSlots) // loop through all slots in the inventory and hotbar
        {
            if (slot.HasItem() && slot.GetItem() == itemToAdd) // stack item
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
                        PopulateCraftingGrid();
                        return 0; // no remainder
                    }
                }
            }
        }

        foreach (Slot slot in targetSlots)
        {
            if (remaining <= 0)
            {
                PopulateCraftingGrid();
                break;
            }

            if (!slot.HasItem()) // place item in empty slot
            {
                int amountToPlace = Mathf.Min(itemToAdd.maxStackSize, remaining);

                slot.SetItem(itemToAdd, amountToPlace, durability);
                remaining -= amountToPlace;

                if (remaining <= 0)
                {
                    PopulateCraftingGrid();
                    return 0;
                }
            }
        }

        if (remaining > 0)
        {
            Debug.Log("Not enough space in inventory for " + remaining + " " + itemToAdd.itemName);
        }

        PopulateCraftingGrid();

        return remaining;
    }

    private void StartDrag()
    {
        if (!container.activeInHierarchy) return;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Slot hovered = GetHoveredSlot();

            if (hovered != null && hovered.HasItem())
            {
                draggedSlot = hovered;
                isDragging = true;

                // Show the entire drag object
                dragContainer.SetActive(true);
                //dragContainer.transform.SetAsLastSibling();

                // Set item icon
                dragIcon.sprite = hovered.GetItem().icon;
                dragIcon.preserveAspect = true;
                dragIcon.color = new Color(1, 1, 1, 0.5f);
                dragIcon.enabled = true;

                // Show background
                dragBackground.enabled = true;
            }
        }
    }

    private void EndDrag()
    {
        if(Mouse.current.leftButton.wasReleasedThisFrame && isDragging)
        {
            Debug.Log("enddrag");

            Slot hovered = GetHoveredSlot();

            Debug.Log(hovered != null
            ? "Dropped on: " + hovered.name
            : "No slot detected!");

            HandleDrop(draggedSlot, hovered);

            dragContainer.SetActive(false);

            draggedSlot = null;
            isDragging = false;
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
        if (from == to || to == null) // do nothing if the same slot or target slot is null
        {
            return; 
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
            int tempDurability = to.GetDurability();

            to.SetItem(from.GetItem(), from.GetAmount(), from.GetDurability());
            from.SetItem(tempItem, tempAmount, tempDurability);
            return;
        }

        // Empty slot
        to.SetItem(from.GetItem(), from.GetAmount(), from.GetDurability());
        from.ClearSlot();

        PopulateCraftingGrid();
    }

    private void UpdateDragItemPosition()
    {
        if (isDragging)
        {
            dragContainer.transform.position = Mouse.current.position.ReadValue();
        }
    }

    private void DetectHoveredItem()
    {
        RestoreGlow();
        hoveredItem = null;

        // check camera and mouse
        if (Camera.main == null || Mouse.current == null)
            return;

        // prevent interact with world objects through UI elements.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // Debug.Log("Pointer is over a UI game object.");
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

        SetGlow(hoveredSpriteRenderer);
    }

    private void SetGlow(SpriteRenderer target)
    {
        if (target == currentSprite) return;

        RestoreGlow();

        if (target == null) return;

        currentSprite = target;

        glow = new GameObject("Hover Glow");
        glow.transform.SetParent(target.transform, false);
        glow.transform.localScale = Vector3.one * 1.08f;

        SpriteRenderer sr = glow.AddComponent<SpriteRenderer>();
        sr.sprite = target.sprite;
        sr.color = new Color(4f, 2.5f, 0f, 1f); // HDR yellow
        sr.sortingLayerID = target.sortingLayerID;
        sr.sortingOrder = target.sortingOrder - 1;
    }

    private void RestoreGlow()
    {
        if (glow != null)
            Destroy(glow);

        glow = null;
        currentSprite = null;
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

        lastPickupFrame = Time.frameCount;

        int remaining = AddItem(hoveredItem.item, hoveredItem.amount, true, hoveredItem.durability);
        SfxManager.Play("Pickup");

        if (remaining <= 0)
        {
            Destroy(hoveredItem.gameObject);
        }
        else
        {
            hoveredItem.amount = remaining;
        }

        lastPickupFrame = Time.frameCount;

        lastPickupFrame = Time.frameCount;

        hoveredItem = null;
        hoveredSpriteRenderer = null;
    }

    private void UpdateSlotVisuals()
    {
        foreach (Slot slot in allSlots)
        {
            Image slotImage = slot.GetComponent<Image>();

            if (slotImage == null)
                continue;

            bool isSelected = hotbarSlots.IndexOf(slot) == equippedHotbarIndex;

            if (slot.hovering)
            {
                slotImage.sprite = hoveringSlot;
            }
            else if (isSelected)
            {
                slotImage.sprite = selectedSlotSprite;
            }
            else
            {
                slotImage.sprite = defaultSlotSprite;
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
        item.durability = equippedSlot.GetDurability();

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
                itemDescriptionImage.preserveAspect = true;
                descriptionItemNameText.text = hoveredItem.itemName;
                itemDescriptionText.text = hoveredItem.description;
                return;
            }
            itemDescriptionParent.SetActive(false); 
        }
        itemDescriptionParent.SetActive(false);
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

    public void DamageEquippedWeapon(int amount)
    {
        hotbarSlots[equippedHotbarIndex].ReduceDurability(amount);
        PopulateCraftingGrid();
    }

    public ItemSO GetEquippedItem()
    {
        Slot equippedSlot = hotbarSlots[equippedHotbarIndex];
        if (!equippedSlot.HasItem()) return null;
        ItemSO equippedItem = equippedSlot.GetItem();
        return equippedItem;
    }

    private void PopulateCraftingGrid()
    {
        for(int i = craftingGrid.childCount - 1; i >= 0; i--)
        {
            Destroy(craftingGrid.GetChild(i).gameObject);
        }

        foreach (Recipe recipe in allRecipes)
        {
            GameObject btnObj = Instantiate(craftingBtnPrefab, craftingGrid);
            Image img = btnObj.transform.GetChild(0).GetComponent<Image>();
            img.sprite = recipe.result.icon;
            img.preserveAspect = true;

            Button btn = btnObj.GetComponent<Button>();

            btn.interactable = CanCraft(recipe);
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => Craft(recipe));

            foreach (Ingredient ingredient in recipe.ingredients)
            {
                GameObject neededItem = Instantiate(itemNeededUIPrefab, btnObj.transform.GetChild(1));
                neededItem.GetComponent<Image>().sprite = ingredient.item.icon;
                neededItem.GetComponent<Image>().preserveAspect = true;
                neededItem.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = "x" + ingredient.amount.ToString();
            }
        }
    }

    public void Craft(Recipe recipe)
    {
        if (!CanCraft(recipe)) return;
        
        ConsumeIngredients(recipe);
        AddItem(recipe.result, recipe.resultAmount);

        PopulateCraftingGrid();
    }

    private void ConsumeIngredients(Recipe recipe)
    {
        foreach (Ingredient ingredient in recipe.ingredients)
        {
            int remaining = ingredient.amount;

            foreach (Slot slot in allSlots)
            {
                if (!slot.HasItem()) continue;
                if (slot.GetItem() != ingredient.item) continue;

                int take = Mathf.Min(slot.GetAmount(), remaining);
                slot.SetItem(slot.GetItem(), slot.GetAmount() - take);

                if (slot.GetAmount() <= 0)
                {
                    slot.ClearSlot();
                }

                remaining -= take;
                if (remaining <= 0) break;
            }
        }
    }

    public bool CanCraft(Recipe recipe)
    {
        foreach(Ingredient ingredient in recipe.ingredients)
        {
            int totalFound = 0;

            foreach (Slot slot in allSlots)
            {
                if (slot.HasItem() && slot.GetItem() == ingredient.item)
                {
                    totalFound += slot.GetAmount();
                }
                
            }
            if (totalFound < ingredient.amount) return false;
        }

        return true;
    }

    public void ShowInventoryTab()
    {
        inventoryPanel.SetActive(true);
        craftingPanel.SetActive(false);

        inventoryTabBTN.sprite = selectedInventorySprite;
        craftingTabBTN.sprite = defaultCraftingSprite;
    }

    public void ShowCraftingTab()
    {
        inventoryPanel.SetActive(false);
        craftingPanel.SetActive(true);

        inventoryTabBTN.sprite = defaultInventorySprite;
        craftingTabBTN.sprite = selectedCraftingSprite;
    }
}



