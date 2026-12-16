using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Gắn vào GameObject Player.
[DefaultExecutionOrder(10)] // Read the slot selected by Inventory.Update this frame.
public class MeleeCombat : MonoBehaviour
{
    private const int AxeWeaponType = 2;
    private const string AxeStatePath = "Base Layer.Axe.";

    // Gun.cs đọc biến này để không bắn khi đang cầm vũ khí cận chiến.
    public static bool IsHoldingMelee { get; private set; }

    [SerializeField] private Animator anim;

    private WeaponSO currentWeapon;
    private int equippedSlot = -1;
    private float nextAttackTime;

    private void Update()
    {
        Inventory inventory = Inventory.Instance;
        if (inventory == null || (Player.Instance != null && !Player.Instance.isActiveAndEnabled)) return;

        RefreshEquippedWeapon(inventory);
        if (!CanAttack()) return;

        string attackState = currentWeapon.attackStateName;
        if (currentWeapon.animatorWeaponType == AxeWeaponType && attackState == "Axe_attack")
            attackState = AxeStatePath + attackState;

        nextAttackTime = Time.time + currentWeapon.cooldown;
        anim.Play(attackState, 0, 0f);
        if (currentWeapon.animatorWeaponType == AxeWeaponType)
            SfxManager.Play("MeleeSwing");
        StartCoroutine(Attack(currentWeapon));
    }

    // Cầm vũ khí theo ô hotbar đang chọn.
    private void RefreshEquippedWeapon(Inventory inventory)
    {
        int selectedSlot = inventory.EquippedHotbarIndex;
        bool fixedGunSelected = inventory.HasFixedGunSlot && inventory.IsGunSlotSelected;
        // Key 2 is also the gun shortcut. Yield the selected slot to the gun.
        bool legacyGunSelected = !inventory.HasFixedGunSlot && Gun.Instance != null && inventory.IsGunSlotSelected &&
            (Gun.Instance.IsHoldingGun || Keyboard.current?.digit2Key.wasPressedThisFrame == true);
        WeaponSO weapon = fixedGunSelected || legacyGunSelected ? null : inventory.GetEquippedItem() as WeaponSO;

        if (weapon != currentWeapon || equippedSlot != selectedSlot)
            StopAllCoroutines();

        equippedSlot = selectedSlot;
        if (weapon == currentWeapon) return;

        bool wasHoldingAxe = currentWeapon != null && currentWeapon.animatorWeaponType == AxeWeaponType;
        currentWeapon = weapon;
        IsHoldingMelee = weapon != null;

        if (fixedGunSelected || legacyGunSelected) return;

        int weaponType = weapon != null ? weapon.animatorWeaponType : 0;
        anim.SetInteger("WeaponType", weaponType);
        if (weaponType == AxeWeaponType)
            anim.Play(AxeStatePath + "Axe_equip", 0, 0f);
        else if (wasHoldingAxe && weapon == null)
            anim.Play(AxeStatePath + "Axe_unequip", 0, 0f);
    }

    private bool CanAttack()
    {
        if (currentWeapon == null || Time.timeScale <= 0f || Time.time < nextAttackTime) return false;
        if (Mouse.current == null || !Mouse.current.leftButton.isPressed) return false;
        if (Player.Instance != null && Player.Instance.IsRun) return false;

        // Không đánh khi đang dùng túi đồ, bấm lên UI hoặc bấm vào món đồ dưới đất.
        if (Inventory.Instance.IsOpen || Inventory.Instance.IsUsingMouseOnItem) return false;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;

        if (currentWeapon.animatorWeaponType != AxeWeaponType) return true;

        AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
        return state.IsName(AxeStatePath + "Axe_holdin") || state.IsName(AxeStatePath + "Axe_walk");
    }

    private IEnumerator Attack(WeaponSO weapon)
    {
        yield return new WaitForSeconds(weapon.hitDelay);

        Inventory inventory = Inventory.Instance;
        if (inventory == null || inventory.EquippedHotbarIndex != equippedSlot || inventory.GetEquippedItem() != weapon)
            yield break;
        if (Player.Instance != null && !Player.Instance.isActiveAndEnabled) yield break;

        if (HitEnemies(weapon))
        {
            if (weapon.animatorWeaponType == AxeWeaponType)
                SfxManager.Play("BladeHit");

            // Chỉ mòn khi đánh trúng.
            inventory.DamageEquippedWeapon(1);
        }
    }

    private bool HitEnemies(WeaponSO weapon)
    {
        Vector2 origin = transform.position;
        Vector2 forward = -transform.up; // sprite Player quay mặt xuống dưới

        // Mỗi địch chỉ trúng 1 lần cho 1 đòn.
        HashSet<EnemyHealth> damaged = new HashSet<EnemyHealth>();

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(origin, weapon.range, Physics2D.AllLayers))
        {
            if (hit.isTrigger) continue; // bỏ qua vùng phát hiện, chỉ tính thân địch

            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.currentHealth <= 0 || damaged.Contains(enemy)) continue;

            Vector2 toEnemy = (Vector2)enemy.transform.position - origin;
            if (Vector2.Angle(forward, toEnemy) > weapon.arcAngle * 0.5f) continue;

            enemy.TakeDamage(weapon.damage, toEnemy.sqrMagnitude > 0f ? toEnemy : forward);
            damaged.Add(enemy);
        }

        return damaged.Count > 0;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        IsHoldingMelee = false;
        currentWeapon = null;
    }

    // Vẽ tầm đánh trong Scene view khi chọn Player.
    private void OnDrawGizmosSelected()
    {
        float range = currentWeapon != null ? currentWeapon.range : 1.2f;
        float arc = currentWeapon != null ? currentWeapon.arcAngle : 100f;
        Vector3 forward = -transform.up;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, range);
        Gizmos.DrawRay(transform.position, Quaternion.Euler(0f, 0f, arc * 0.5f) * forward * range);
        Gizmos.DrawRay(transform.position, Quaternion.Euler(0f, 0f, -arc * 0.5f) * forward * range);
    }
}
