using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class Inventory : MonoBehaviour
{
    public static Inventory Instance;

    private const int GunHotbarIndex = 1;

    public GameObject hotbarObj;
    [SerializeField] private ItemSO[] fixedHotbarItems = System.Array.Empty<ItemSO>();
    public GameObject inventorySlotParent;
    public GameObject container;

    public GameObject inventoryPanel;
    public GameObject craftingPanel;
    [SerializeField] private bool animateUI;

    private CanvasGroup containerFade;
    private CanvasGroup inventoryFade;
    private CanvasGroup craftingFade;
    private CanvasGroup activeTabFade;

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
    public int EquippedHotbarIndex => equippedHotbarIndex;
    public float equippedOpacity = 0.9f;
    public float normalOpacity = 0.5f;

    public GameObject itemDescriptionParent;
    public Image itemDescriptionImage;
    public TextMeshProUGUI descriptionItemNameText;
    public TextMeshProUGUI itemDescriptionText;

    public TextMeshProUGUI itemName;
    [SerializeField] private ItemSO ammoItem;
    [SerializeField] private GameObject bulletCountPanel;
    public TextMeshProUGUI bulletCount;
    private (int magazine, int reserve)? displayedBulletCount;
    private Color bulletCountColor;
    private float emptyAmmoSince;

    public List<Recipe> allRecipes = new List<Recipe>();
    public Transform craftingGrid;
    public GameObject itemNeededPanel;
    public Transform itemNeededGrid;
    public GameObject craftingBtnPrefab;
    public GameObject itemNeededUIPrefab;

    private List<Slot> inventorySlots = new List<Slot>();
    private List<Slot> hotbarSlots = new List<Slot>();
    private List<Slot> allSlots = new List<Slot>();
    private readonly Dictionary<Recipe, Button> craftingButtons = new Dictionary<Recipe, Button>();
    private CraftingSlotHover hoveredCraftingSlot;

    private Slot draggedSlot = null;
    private bool isDragging = false;
    private int lastPickupFrame = -1;

    // Cho MeleeCombat biết khi nào chuột đang được dùng cho việc khác.
    public bool IsOpen => container.activeSelf;
    internal bool AnimatesUI => animateUI;
    internal bool HasFixedGunSlot => hotbarSlots.Count > GunHotbarIndex
        && fixedHotbarItems.Length > GunHotbarIndex
        && fixedHotbarItems[GunHotbarIndex] != null
        && fixedHotbarItems[GunHotbarIndex].itemName == "Sung";
    internal bool IsGunSlotSelected => equippedHotbarIndex == GunHotbarIndex;
    public bool IsUsingMouseOnItem => isDragging || hoveredItem != null || lastPickupFrame == Time.frameCount;
    private void Awake()
    {
        Instance = this;
        if (bulletCount != null)
            bulletCountColor = bulletCount.color;

        inventorySlots.AddRange(inventorySlotParent.GetComponentsInChildren<Slot>());
        hotbarSlots.AddRange(hotbarObj.GetComponentsInChildren<Slot>());
        allSlots.AddRange(inventorySlots);
        allSlots.AddRange(hotbarSlots);

        Debug.Assert(fixedHotbarItems.Length <= hotbarSlots.Count, "Fixed items must fit in the hotbar.", this);
        for (int i = 0; i < Mathf.Min(fixedHotbarItems.Length, hotbarSlots.Count); i++)
        {
            ItemSO item = fixedHotbarItems[i];
            if (item != null)
                hotbarSlots[i].SetItem(item);
        }

        PopulateCraftingGrid();
        HideCraftingIngredients();
    }
    void Start()
    {
        if (animateUI)
        {
            containerFade = GetCanvasGroup(container);
            inventoryFade = GetCanvasGroup(inventoryPanel);
            craftingFade = GetCanvasGroup(craftingPanel);
            GetCanvasGroup(itemDescriptionParent).blocksRaycasts = false;
        }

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
            SfxManager.Play("OpenInventory");
            container.SetActive(!container.activeInHierarchy);

            if (animateUI && IsOpen)
            {
                containerFade.alpha = 0f;
                if (activeTabFade != null)
                    activeTabFade.alpha = 1f;
            }

            if (!container.activeInHierarchy)
                HideCraftingIngredients();
            else if (craftingPanel != null && craftingPanel.activeInHierarchy)
                RefreshCraftingButtons();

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

        HandleHotbarSelection();
        UpdateSlotVisuals();
        HandleDropEquippedItem();

        if (animateUI && container.activeInHierarchy)
        {
            AdvanceFade(containerFade, 0.20f);
            AdvanceFade(activeTabFade, 0.15f);
        }
        UpdateItemDescription();
        GetHoverItemName();
    }

    internal void UpdateBulletCount(bool visible, int magazine, int reserve)
    {
        if (bulletCountPanel == null || bulletCount == null)
            return;

        if (visible)
        {
            bool isEmpty = magazine == 0 && reserve == 0;
            if (displayedBulletCount != (magazine, reserve))
            {
                bulletCount.text = $"{magazine}/{reserve}";
                displayedBulletCount = (magazine, reserve);
                if (isEmpty)
                    emptyAmmoSince = Time.unscaledTime;
            }

            bool flashRed = isEmpty && Mathf.Repeat(Time.unscaledTime - emptyAmmoSince, 1f) < 0.5f;
            Color countColor = flashRed ? new Color(1f, 0f, 0f, bulletCountColor.a) : bulletCountColor;
            if (bulletCount.color != countColor)
                bulletCount.color = countColor;
        }

        if (bulletCountPanel.activeSelf != visible)
            bulletCountPanel.SetActive(visible);
    }

    private static CanvasGroup GetCanvasGroup(GameObject panel)
    {
        return panel.TryGetComponent(out CanvasGroup group) ? group : panel.AddComponent<CanvasGroup>();
    }

    private static void AdvanceFade(CanvasGroup group, float duration)
    {
        if (group != null && group.alpha < 1f)
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / duration);
    }

    private bool IsFixedHotbarSlot(Slot slot)
    {
        int index = hotbarSlots.IndexOf(slot);
        // A starting melee weapon behaves like any other item after it is granted.
        return index >= 0 && index < fixedHotbarItems.Length
            && fixedHotbarItems[index] != null && !(fixedHotbarItems[index] is WeaponSO);
    }

    public int AddItem(ItemSO itemToAdd, int amount, bool hotbarFirst = false, int durability = -1)
    {
        if (amount <= 0)
            return 0;

        if (ammoItem != null && itemToAdd == ammoItem && Gun.Instance != null)
        {
            Gun.Instance.AddAmmo(amount);
            RefreshCraftingButtons();
            return 0;
        }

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

        targetSlots.RemoveAll(IsFixedHotbarSlot);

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
                        break;
                }
            }
        }

        foreach (Slot slot in targetSlots)
        {
            if (remaining <= 0)
                break;

            if (!slot.HasItem()) // place item in empty slot
            {
                int amountToPlace = Mathf.Min(itemToAdd.maxStackSize, remaining);

                slot.SetItem(itemToAdd, amountToPlace, durability);
                remaining -= amountToPlace;

            }
        }

        if (remaining > 0)
        {
            Debug.Log("Not enough space in inventory for " + remaining + " " + itemToAdd.itemName);
        }

        RefreshCraftingButtons();
        return remaining;
    }

    private void StartDrag()
    {
        if (!container.activeInHierarchy) return;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Slot hovered = GetHoveredSlot();

            if (hovered != null && hovered.HasItem() && !IsFixedHotbarSlot(hovered))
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
        if (isDragging && Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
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
            if (slot.hovering && (!animateUI || slot.isActiveAndEnabled))
            {
                return slot;
            }
        }
        return null;
    }

    private void HandleDrop(Slot from, Slot to)
    {
        if (from == to || to == null || IsFixedHotbarSlot(from) || IsFixedHotbarSlot(to))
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

        int originalAmount = hoveredItem.amount;
        int remaining = AddItem(hoveredItem.item, originalAmount, true, hoveredItem.durability);

        if (remaining <= 0)
        {
            Destroy(hoveredItem.gameObject);
        }
        else if (remaining < originalAmount)
        {
            hoveredItem.amount = remaining;
        }

        hoveredItem = null;
        hoveredSpriteRenderer = null;
        RestoreGlow();

        if (remaining < originalAmount)
            SfxManager.Play("Pickup");
    }

    private void UpdateSlotVisuals()
    {
        foreach (Slot slot in allSlots)
        {
            Image slotImage = slot.GetComponent<Image>();

            if (slotImage == null)
                continue;

            bool isSelected = hotbarSlots.IndexOf(slot) == equippedHotbarIndex;

            if (slot.hovering && (!animateUI || IsOpen))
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

        if (!equippedSlot.HasItem() || IsFixedHotbarSlot(equippedSlot)) return;

        ItemSO itemSO = equippedSlot.GetItem();
        GameObject prefab = itemSO.itemPrefab;

        if (prefab == null) return;

        GameObject dropped = Instantiate(prefab, playerPosition.position, Quaternion.identity);

        Item item = dropped.GetComponent<Item>();
        item.item = itemSO;
        item.amount = equippedSlot.GetAmount();
        item.durability = equippedSlot.GetDurability();

        equippedSlot.ClearSlot();
        RefreshCraftingButtons();
    }

    private void UpdateItemDescription()
    {
        Slot hoveredSlot = !animateUI || container.activeInHierarchy ? GetHoveredSlot() : null;
        ItemSO item = hoveredSlot != null ? hoveredSlot.GetItem() : null;
        if (item == null)
        {
            itemDescriptionParent.SetActive(false);
            return;
        }

        if (itemDescriptionImage != null && itemDescriptionImage != dragIcon)
        {
            itemDescriptionImage.sprite = item.icon;
            itemDescriptionImage.preserveAspect = true;
        }
        descriptionItemNameText.text = item.itemName;
        itemDescriptionText.text = item.description;
        itemDescriptionParent.SetActive(true);
    }

    public void ConsumeEquippedItem(int amount = 1)
    {
        Slot equippedSlot = hotbarSlots[equippedHotbarIndex];

        if (!equippedSlot.HasItem() || IsFixedHotbarSlot(equippedSlot)) return;
        
        int newAmount = equippedSlot.GetAmount() - amount;

        if (newAmount <= 0)
        {
            equippedSlot.ClearSlot();
        }
        else
        {
            equippedSlot.SetItem(equippedSlot.GetItem(), newAmount);
        }
        RefreshCraftingButtons();
    }

    public void DamageEquippedWeapon(int amount)
    {
        Slot equippedSlot = hotbarSlots[equippedHotbarIndex];
        if (IsFixedHotbarSlot(equippedSlot)) return;

        bool hadItem = equippedSlot.HasItem();
        equippedSlot.ReduceDurability(amount);
        if (hadItem && !equippedSlot.HasItem())
            RefreshCraftingButtons();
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
        if (craftingGrid == null || craftingBtnPrefab == null)
            return;

        foreach (Recipe recipe in allRecipes)
        {
            if (!TryGetRequirements(recipe, out _) || craftingButtons.ContainsKey(recipe))
                continue;

            GameObject buttonObject = Instantiate(craftingBtnPrefab, craftingGrid);
            Image icon = buttonObject.transform.GetChild(0).GetComponent<Image>();
            icon.sprite = recipe.result.icon;
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            Button button = buttonObject.GetComponent<Button>();
            button.onClick.AddListener(() => Craft(recipe));
            craftingButtons.Add(recipe, button);
            buttonObject.AddComponent<CraftingSlotHover>().Initialize(this, recipe);
        }

        RefreshCraftingButtons();
    }

    private void RefreshCraftingButtons()
    {
        foreach (var entry in craftingButtons)
            entry.Value.interactable = CanCraft(entry.Key);
    }

    internal void ShowCraftingIngredients(CraftingSlotHover slot, Recipe recipe)
    {
        if (itemNeededPanel == null || itemNeededGrid == null || itemNeededUIPrefab == null ||
            !container.activeInHierarchy ||
            (craftingPanel != null && !craftingPanel.activeInHierarchy) ||
            !TryGetRequirements(recipe, out var requirements))
        {
            return;
        }

        hoveredCraftingSlot = slot;
        for (int i = itemNeededGrid.childCount - 1; i >= 0; i--)
        {
            GameObject row = itemNeededGrid.GetChild(i).gameObject;
            row.SetActive(false);
            Destroy(row);
        }

        foreach (var requirement in requirements)
        {
            GameObject row = Instantiate(itemNeededUIPrefab, itemNeededGrid);
            Image icon = row.transform.GetChild(0).GetComponent<Image>();
            icon.sprite = requirement.Key.icon;
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            row.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = $"x{requirement.Value}";
        }

        itemNeededPanel.SetActive(true);
    }

    internal void HideCraftingIngredients(CraftingSlotHover slot)
    {
        if (hoveredCraftingSlot == slot)
            HideCraftingIngredients();
    }

    private void HideCraftingIngredients()
    {
        hoveredCraftingSlot = null;
        if (itemNeededPanel != null)
            itemNeededPanel.SetActive(false);
    }

    private static bool TryGetRequirements(Recipe recipe, out Dictionary<ItemSO, int> requirements)
    {
        requirements = null;
        if (recipe == null || recipe.result == null || recipe.resultAmount <= 0 ||
            recipe.ingredients == null || recipe.ingredients.Count == 0)
        {
            return false;
        }

        requirements = new Dictionary<ItemSO, int>();
        foreach (Ingredient ingredient in recipe.ingredients)
        {
            if (ingredient == null || ingredient.item == null || ingredient.amount <= 0)
                return false;

            requirements.TryGetValue(ingredient.item, out int amount);
            requirements[ingredient.item] = amount + ingredient.amount;
        }

        return true;
    }

    public void Craft(Recipe recipe)
    {
        if (!TryGetRequirements(recipe, out var requirements) || !HasIngredients(requirements))
            return;

        ConsumeIngredients(requirements);
        AddItem(recipe.result, recipe.resultAmount);
    }

    private void ConsumeIngredients(Dictionary<ItemSO, int> requirements)
    {
        foreach (var requirement in requirements)
        {
            int remaining = requirement.Value;
            foreach (Slot slot in allSlots)
            {
                if (slot.GetItem() != requirement.Key || IsFixedHotbarSlot(slot))
                    continue;

                int take = Mathf.Min(slot.GetAmount(), remaining);
                slot.RemoveAmount(take);
                remaining -= take;
                if (remaining <= 0)
                    break;
            }
        }
    }

    public bool CanCraft(Recipe recipe)
    {
        return TryGetRequirements(recipe, out var requirements) && HasIngredients(requirements);
    }

    private bool HasIngredients(Dictionary<ItemSO, int> requirements)
    {
        foreach (var requirement in requirements)
        {
            int totalFound = 0;

            foreach (Slot slot in allSlots)
            {
                if (slot.GetItem() == requirement.Key && !IsFixedHotbarSlot(slot))
                    totalFound += slot.GetAmount();
            }
            if (totalFound < requirement.Value)
                return false;
        }

        return true;
    }

    public void ShowInventoryTab()
    {
        HideCraftingIngredients();
        if (inventoryPanel == null || craftingPanel == null)
            return;

        StartTabFade(inventoryPanel, inventoryFade);
        inventoryPanel.SetActive(true);
        craftingPanel.SetActive(false);

        inventoryTabBTN.sprite = selectedInventorySprite;
        craftingTabBTN.sprite = defaultCraftingSprite;
    }

    public void ShowCraftingTab()
    {
        StartTabFade(craftingPanel, craftingFade);
        inventoryPanel.SetActive(false);
        craftingPanel.SetActive(true);
        RefreshCraftingButtons();

        inventoryTabBTN.sprite = defaultInventorySprite;
        craftingTabBTN.sprite = selectedCraftingSprite;
    }

    private void StartTabFade(GameObject panel, CanvasGroup fade)
    {
        if (fade == null || !IsOpen || panel.activeSelf)
            return;

        if (activeTabFade != null)
            activeTabFade.alpha = 1f;

        activeTabFade = fade;
        fade.alpha = 0f;
    }

    private void GetHoverItemName()
    {
        if (hoveredItem == null || Mouse.current == null)
        {
            itemName.text = "";
            return;
        }

        if (playerPosition == null) return;

        float distanceToItem = Vector2.Distance(playerPosition.position, hoveredItem.transform.position);

        if (distanceToItem > pickupRange + 2f) return;

        itemName.text = hoveredItem.item.itemName.ToString();

    }
}



