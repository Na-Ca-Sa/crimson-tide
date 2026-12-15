using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Gắn vào GameObject Player.
[DefaultExecutionOrder(10)] // Read the slot selected by Inventory.Update this frame.
public class MeleeCombat : MonoBehaviour
{
    // Gun.cs đọc biến này để không bắn khi đang cầm vũ khí cận chiến.
    public static bool IsHoldingMelee { get; private set; }

    [SerializeField] private Animator anim;

    private WeaponSO currentWeapon;
    private float nextAttackTime;

    private void Update()
    {
        if (Inventory.Instance == null) return;

        RefreshEquippedWeapon();

        if (CanAttack())
        {
            nextAttackTime = Time.time + currentWeapon.cooldown;
            StartCoroutine(Attack(currentWeapon));
        }
    }

    // Cầm vũ khí theo ô hotbar đang chọn.
    private void RefreshEquippedWeapon()
    {
        WeaponSO weapon = Inventory.Instance.GetEquippedItem() as WeaponSO;
        // Key 2 is also the gun shortcut. Yield the selected slot to the gun.
        if (Gun.Instance != null && Inventory.Instance.EquippedHotbarIndex == 1 &&
            (Gun.Instance.IsHoldingGun || Keyboard.current?.digit2Key.wasPressedThisFrame == true))
            weapon = null;
        if (weapon == currentWeapon) return;

        currentWeapon = weapon;
        IsHoldingMelee = weapon != null;

        // Gun.Update owns WeaponType while the fixed gun slot is selected.
        if (!Inventory.Instance.HasFixedGunSlot || !Inventory.Instance.IsGunSlotSelected)
            anim.SetInteger("WeaponType", weapon != null ? weapon.animatorWeaponType : 0);
    }

    private bool CanAttack()
    {
        if (currentWeapon == null || Time.timeScale <= 0f || Time.time < nextAttackTime) return false;
        if (Mouse.current == null || !Mouse.current.leftButton.isPressed) return false;
        if (Player.Instance != null && Player.Instance.IsRun) return false;

        // Không đánh khi đang dùng túi đồ, bấm lên UI hoặc bấm vào món đồ dưới đất.
        if (Inventory.Instance.IsOpen || Inventory.Instance.IsUsingMouseOnItem) return false;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;

        return true;
    }

    private IEnumerator Attack(WeaponSO weapon)
    {
        anim.Play(weapon.attackStateName, 0, 0f);
        bool isAxe = weapon.animatorWeaponType == 2;
        if (isAxe) SfxManager.Play("MeleeSwing");

        yield return new WaitForSeconds(weapon.hitDelay);

        // Đổi sang món khác giữa chừng thì hủy đòn.
        if (currentWeapon != weapon || Inventory.Instance.GetEquippedItem() != weapon) yield break;

        if (HitEnemies(weapon))
        {
            if (isAxe) SfxManager.Play("BladeHit");
            // Chỉ mòn khi đánh trúng.
            Inventory.Instance.DamageEquippedWeapon(1);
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
