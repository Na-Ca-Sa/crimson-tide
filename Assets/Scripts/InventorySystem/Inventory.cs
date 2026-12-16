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

    [SerializeField]
    private ItemSO[] fixedHotbarItems = System.Array.Empty<ItemSO>();
    public GameObject inventorySlotParent;
    public GameObject container;

    [SerializeField]
    private RectTransform chestUI;

    [SerializeField]
    private GameObject inventoryBackground;

    [SerializeField]
    private TMP_FontAsset chestNameFont;
    private TMP_FontAsset itemNameFont;
    private TMP_FontAsset descriptionFont;
    private Vector2 descriptionPosition;
    internal StorageChest ActiveChest { get; private set; }

    public GameObject inventoryPanel;
    public GameObject craftingPanel;

    [SerializeField]
    private bool animateUI;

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
    private bool hoveringChest;
    private readonly List<Collider2D> hoverHits = new List<Collider2D>();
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

    [SerializeField]
    private ItemSO ammoItem;

    [SerializeField]
    private GameObject bulletCountPanel;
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
    private Slot[] chestSlots = System.Array.Empty<Slot>();

    private readonly Dictionary<Recipe, Button> craftingButtons = new Dictionary<Recipe, Button>();
    private CraftingSlotHover hoveredCraftingSlot;

    private Slot draggedSlot = null;
    private bool isDragging = false;
    private int lastPickupFrame = -1;

    // Cho MeleeCombat biết khi nào chuột đang được dùng cho việc khác.
    public bool IsOpen => container.activeSelf;
    internal bool AnimatesUI => animateUI;
    internal bool HasFixedGunSlot =>
        hotbarSlots.Count > GunHotbarIndex
        && fixedHotbarItems.Length > GunHotbarIndex
        && fixedHotbarItems[GunHotbarIndex] != null
        && fixedHotbarItems[GunHotbarIndex].itemName == "Sung";
    internal bool IsGunSlotSelected => equippedHotbarIndex == GunHotbarIndex;
    public bool IsUsingMouseOnItem =>
        isDragging || hoveredItem != null || lastPickupFrame == Time.frameCount;

    private void Awake()
    {
        Instance = this;
        if (bulletCount != null)
            bulletCountColor = bulletCount.color;

        inventorySlots.AddRange(inventorySlotParent.GetComponentsInChildren<Slot>());
        hotbarSlots.AddRange(hotbarObj.GetComponentsInChildren<Slot>());
        if (chestUI != null)
        {
            chestSlots = chestUI.GetComponentsInChildren<Slot>(true);
            chestUI.gameObject.SetActive(false);
            descriptionPosition = ((RectTransform)itemDescriptionParent.transform).anchoredPosition;
            descriptionFont = itemDescriptionText.font;
        }
        if (itemName != null)
            itemNameFont = itemName.font;

        allSlots.AddRange(inventorySlots);
        allSlots.AddRange(hotbarSlots);

        Debug.Assert(
            fixedHotbarItems.Length <= hotbarSlots.Count,
            "Fixed items must fit in the hotbar.",
            this
        );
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
        if (Time.timeScale <= 0f)
            return;
        if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame)
            ToggleInventory();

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

    public void ToggleInventory()
    {
        if (IsOpen)
            CloseInventory();
        else
            OpenInventory();
    }

    internal void OpenChest(StorageChest chest)
    {
        if (chestUI == null || ActiveChest != null)
            return;
        if (chest.chestSize != chestSlots.Length)
        {
            Debug.LogError("Chest size must match the number of ChestSlots.", chest);
            return;
        }

        ActiveChest = chest;
        SetChestLayout(true);
        chest.LoadInto(chestSlots);
        OpenInventory();
        Debug.Assert(
            inventoryBackground.activeInHierarchy
                && chestUI.gameObject.activeInHierarchy
                && inventorySlotParent.activeInHierarchy
                && !inventoryPanel.activeSelf
                && !craftingPanel.activeSelf,
            "Invalid chest layout.",
            this
        );
    }

    private void OpenInventory()
    {
        ResetInteraction();
        SfxManager.Play("OpenInventory");
        container.SetActive(true);
        if (animateUI)
        {
            containerFade.alpha = 0f;
            if (activeTabFade != null)
                activeTabFade.alpha = 1f;
        }
        if (craftingPanel != null && craftingPanel.activeInHierarchy)
            RefreshCraftingButtons();
    }

    internal void CloseInventory()
    {
        if (!IsOpen)
            return;
        SfxManager.Play("OpenInventory");
        ResetInteraction();
        container.SetActive(false);
        if (ActiveChest == null)
            return;

        ActiveChest.SaveFrom(chestSlots);
        ActiveChest = null;
        SetChestLayout(false);
    }

    private void SetChestLayout(bool chest)
    {
        if (container.TryGetComponent(out Image backdrop))
            backdrop.enabled = !chest;
        inventoryTabBTN.gameObject.SetActive(!chest);
        craftingTabBTN.gameObject.SetActive(!chest);
        chestUI.gameObject.SetActive(chest);

        itemDescriptionText.font = chest && chestNameFont != null ? chestNameFont : descriptionFont;

        if (chest)
        {
            inventoryPanel.SetActive(false);
            craftingPanel.SetActive(false);
            FitChestLayout();
        }
        else
        {
            RectTransform description = (RectTransform)itemDescriptionParent.transform;
            description.localScale = Vector3.one;
            description.anchoredPosition = descriptionPosition;
            container.transform.localScale = Vector3.one;
            ((RectTransform)container.transform).anchoredPosition = Vector2.zero;
            ShowInventoryTab();
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        if (ActiveChest != null)
            FitChestLayout();
    }

    private void FitChestLayout()
    {
        // Fit the background and its contents together above the unscaled hotbar.
        RectTransform window = (RectTransform)container.transform;
        RectTransform background = (RectTransform)inventoryBackground.transform;
        RectTransform hotbar = (RectTransform)hotbarObj.transform;
        float hotbarTop = hotbar.anchoredPosition.y + hotbar.rect.yMax;
        const float margin = 20f;
        Vector2 available = window.rect.size - new Vector2(2 * margin, hotbarTop + 2 * margin);
        float scale = Mathf.Clamp01(
            Mathf.Min(available.x / background.rect.width, available.y / background.rect.height)
        );
        window.localScale = new Vector3(scale, scale, 1f);
        window.anchoredPosition = new Vector2(
            0f,
            hotbarTop * 0.5f - background.anchoredPosition.y * scale
        );
    }

    private void ResetInteraction()
    {
        HideCraftingIngredients();
        itemDescriptionParent.SetActive(false);
        dragContainer.SetActive(false);
        draggedSlot = null;
        isDragging = false;
        foreach (Slot slot in allSlots)
            slot.hovering = false;
        foreach (Slot slot in chestSlots)
            slot.hovering = false;
        hoveredItem = null;
        hoveringChest = false;
        RestoreGlow();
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
            Color countColor = flashRed
                ? new Color(1f, 0f, 0f, bulletCountColor.a)
                : bulletCountColor;
            if (bulletCount.color != countColor)
                bulletCount.color = countColor;
        }

        if (bulletCountPanel.activeSelf != visible)
            bulletCountPanel.SetActive(visible);
    }

    private static CanvasGroup GetCanvasGroup(GameObject panel)
    {
        return panel.TryGetComponent(out CanvasGroup group)
            ? group
            : panel.AddComponent<CanvasGroup>();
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
        return index >= 0
            && index < fixedHotbarItems.Length
            && fixedHotbarItems[index] != null
            && !(fixedHotbarItems[index] is WeaponSO);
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
        int remaining = AddToSlots(targetSlots, itemToAdd, amount, durability);
        if (remaining > 0)
            Debug.Log("Not enough space in inventory for " + remaining + " " + itemToAdd.itemName);

        RefreshCraftingButtons();
        return remaining;
    }

    private static int AddToSlots(
        IReadOnlyList<Slot> slots,
        ItemSO item,
        int remaining,
        int durability
    )
    {
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            Slot slot = slots[i];
            if (slot.GetItem() != item)
                continue;
            if (item is WeaponSO && slot.GetDurability() != durability)
                continue;

            int count = Mathf.Min(item.maxStackSize - slot.GetAmount(), remaining);
            if (count <= 0)
                continue;
            slot.AddAmount(count);
            remaining -= count;
        }

        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            Slot slot = slots[i];
            if (slot.HasItem())
                continue;

            int count = Mathf.Min(item.maxStackSize, remaining);
            slot.SetItem(item, count, durability);
            remaining -= count;
        }
        return remaining;
    }

    private void QuickTransfer(Slot source)
    {
        IReadOnlyList<Slot> destination = inventorySlots.Contains(source)
            ? chestSlots
            : inventorySlots;
        int amount = source.GetAmount();
        int remaining = AddToSlots(destination, source.GetItem(), amount, source.GetDurability());
        if (remaining == amount)
            return;

        source.RemoveAmount(amount - remaining);
        RefreshCraftingButtons();
    }

    private void StartDrag()
    {
        if (!container.activeInHierarchy)
            return;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Slot hovered = GetHoveredSlot();

            if (hovered != null && hovered.HasItem() && !IsFixedHotbarSlot(hovered))
            {
                if (
                    ActiveChest != null
                    && Keyboard.current?.shiftKey.isPressed == true
                    && !hotbarSlots.Contains(hovered)
                )
                {
                    QuickTransfer(hovered);
                    return;
                }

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

            Debug.Log(hovered != null ? "Dropped on: " + hovered.name : "No slot detected!");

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

        if (ActiveChest == null)
            return null;
        foreach (Slot slot in chestSlots)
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
        hoveringChest = false;

        if (IsOpen || Mouse.current == null)
            return;

        Camera camera = Camera.main;
        if (
            camera == null
            || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        )
            return;

        Vector3 screenPosition = Mouse.current.position.ReadValue();
        screenPosition.z = Mathf.Abs(camera.transform.position.z);
        Vector3 mouseWorldPosition = camera.ScreenToWorldPoint(screenPosition);

        // A player or terrain collider can overlap the chest's trigger.
        Physics2D.OverlapPoint(mouseWorldPosition, ContactFilter2D.noFilter, hoverHits);
        foreach (Collider2D hit in hoverHits)
        {
            StorageChest chest = hit.GetComponentInParent<StorageChest>();
            if (chest != null && chest.isActiveAndEnabled)
            {
                hoveringChest = true;
                hoveredItem = null;
                return;
            }
            if (hoveredItem == null)
                hoveredItem = hit.GetComponentInParent<Item>();
        }

        if (hoveredItem == null)
            return;
        hoveredSpriteRenderer = hoveredItem.GetComponentInChildren<SpriteRenderer>();

        SetGlow(hoveredSpriteRenderer);
    }

    private void SetGlow(SpriteRenderer target)
    {
        if (target == currentSprite)
            return;

        RestoreGlow();

        if (target == null)
            return;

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
        if (
            hoveredItem == null
            || Mouse.current == null
            || !Mouse.current.leftButton.wasPressedThisFrame
        )
            return;

        if (playerPosition == null)
        {
            return;
        }

        float distanceToItem = Vector2.Distance(
            playerPosition.position,
            hoveredItem.transform.position
        );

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
        UpdateSlotVisuals(allSlots);
        if (ActiveChest != null)
            UpdateSlotVisuals(chestSlots);
    }

    private void UpdateSlotVisuals(IReadOnlyList<Slot> slots)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            Slot slot = slots[i];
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
        if (Keyboard.current == null)
            return;
        if (!Keyboard.current.qKey.wasPressedThisFrame)
            return;

        Slot equippedSlot = hotbarSlots[equippedHotbarIndex];

        if (!equippedSlot.HasItem() || IsFixedHotbarSlot(equippedSlot))
            return;

        ItemSO itemSO = equippedSlot.GetItem();
        GameObject prefab = itemSO.itemPrefab;

        if (prefab == null)
            return;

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
        if (ActiveChest != null && (isDragging || hotbarSlots.Contains(hoveredSlot)))
            hoveredSlot = null;

        ItemSO item = hoveredSlot != null ? hoveredSlot.GetItem() : null;
        if (item == null)
        {
            itemDescriptionParent.SetActive(false);
            return;
        }

        if (ActiveChest != null)
        {
            // The grid's RectTransform can extend below its last row.
            RectTransform grid = (RectTransform)hoveredSlot.transform.parent;
            RectTransform lastSlot = (RectTransform)grid.GetChild(grid.childCount - 1);
            RectTransform background = (RectTransform)inventoryBackground.transform;
            RectTransform description = (RectTransform)itemDescriptionParent.transform;
            const float gap = 16f;
            float top = grid.localPosition.y + lastSlot.localPosition.y + lastSlot.rect.yMin - gap;
            float bottom = background.localPosition.y + background.rect.yMin + gap;
            description.localPosition = new Vector3(grid.localPosition.x, top, 0f);
            description.localScale =
                Vector3.one * Mathf.Clamp01((top - bottom) / description.rect.height);
        }
        else if (itemDescriptionImage != null && itemDescriptionImage != dragIcon)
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

        if (!equippedSlot.HasItem() || IsFixedHotbarSlot(equippedSlot))
            return;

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
        if (IsFixedHotbarSlot(equippedSlot))
            return;

        bool hadItem = equippedSlot.HasItem();
        equippedSlot.ReduceDurability(amount);
        if (hadItem && !equippedSlot.HasItem())
            RefreshCraftingButtons();
    }

    public ItemSO GetEquippedItem()
    {
        Slot equippedSlot = hotbarSlots[equippedHotbarIndex];
        if (!equippedSlot.HasItem())
            return null;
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
        if (
            itemNeededPanel == null
            || itemNeededGrid == null
            || itemNeededUIPrefab == null
            || !container.activeInHierarchy
            || (craftingPanel != null && !craftingPanel.activeInHierarchy)
            || !TryGetRequirements(recipe, out var requirements)
        )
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
            row.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text =
                $"x{requirement.Value}";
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
        if (
            recipe == null
            || recipe.result == null
            || recipe.resultAmount <= 0
            || recipe.ingredients == null
            || recipe.ingredients.Count == 0
        )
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
        if (itemName == null)
            return;
        TMP_FontAsset font = hoveringChest && chestNameFont != null ? chestNameFont : itemNameFont;
        if (itemName.font != font)
            itemName.font = font;

        if (hoveringChest)
        {
            itemName.text = "Rương";
            return;
        }

        itemName.text =
            hoveredItem != null
            && playerPosition != null
            && Vector2.Distance(playerPosition.position, hoveredItem.transform.position)
                <= pickupRange + 2f
                ? hoveredItem.item.itemName
                : "";
    }
}
