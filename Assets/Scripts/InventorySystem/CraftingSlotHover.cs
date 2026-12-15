using UnityEngine;
using UnityEngine.EventSystems;

public class CraftingSlotHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Inventory inventory;
    private Recipe recipe;

    internal void Initialize(Inventory owner, Recipe slotRecipe)
    {
        inventory = owner;
        recipe = slotRecipe;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        inventory.ShowCraftingIngredients(this, recipe);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        inventory.HideCraftingIngredients(this);
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.HideCraftingIngredients(this);
    }
}
