using UnityEngine;
using UnityEngine.InputSystem;

public interface IInteractable
{
    void Interact();
}

public class Interactor : MonoBehaviour
{
    public float interactRange = 3f;

    // Keep the boundary inclusive when physics rounds the distance up slightly.
    private static bool OutsideRange(float distance, float range) =>
        distance > range && !Mathf.Approximately(distance, range);

    private void Update()
    {
        Inventory inventory = Inventory.Instance;
        if (inventory == null || !inventory.isActiveAndEnabled || Time.timeScale <= 0f)
            return;

        Keyboard keyboard = Keyboard.current;
        bool interact =
            keyboard != null
            && keyboard.eKey.wasPressedThisFrame
            && !keyboard.iKey.wasPressedThisFrame;
        StorageChest open = inventory.ActiveChest;
        if (open != null)
        {
            if (
                interact
                || OutsideRange(
                    Vector2.Distance(transform.position, open.transform.position),
                    interactRange
                )
            )
                inventory.CloseInventory();
            return;
        }

        if (!interact)
            return;

        IInteractable nearest = null;
        float range = interactRange;
        foreach (
            Collider2D hit in Physics2D.OverlapCircleAll(
                transform.position,
                range,
                Physics2D.AllLayers
            )
        )
        {
            IInteractable target = hit.GetComponentInParent<IInteractable>();
            if (target is not MonoBehaviour behaviour || !behaviour.isActiveAndEnabled)
                continue;

            float distance = Vector2.Distance(transform.position, behaviour.transform.position);
            if (OutsideRange(distance, range))
                continue;

            nearest = target;
            range = distance;
        }

        nearest?.Interact();
    }
}
