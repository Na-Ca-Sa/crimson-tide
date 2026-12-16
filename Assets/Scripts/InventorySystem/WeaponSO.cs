using UnityEngine;

// Vũ khí cận chiến: là một ItemSO có thêm chỉ số chiến đấu,
// nên vẫn nhặt, vứt, kéo thả như item bình thường.
[CreateAssetMenu(fileName = "Weapon", menuName = "NewWeapon")]
public class WeaponSO : ItemSO
{
    [Header("Animator")]
    public int animatorWeaponType = 2;          // giá trị WeaponType trong Animator (rìu = 2)
    public string attackStateName = "Axe_attack";
    public string animatorStateMachine = "Axe";
    public string swingSound = "MeleeSwing";
    public string hitSound = "BladeHit";

    public string StatePath(string stateName) => $"Base Layer.{animatorStateMachine}.{stateName}";
    public string PosePath(string pose) => StatePath(animatorStateMachine + "_" + pose);

    [Header("Đòn đánh")]
    public int damage = 40;
    public float range = 1.2f;                  // tầm đánh
    [Range(10f, 360f)] public float arcAngle = 100f; // góc quét phía trước mặt
    public float cooldown = 0.5f;               // thời gian giữa 2 đòn (giây)
    public float hitDelay = 0.3f;               // từ lúc vung đến lúc chạm (giây)

    [Header("Độ bền (0 = không bao giờ hỏng)")]
    public int maxDurability = 30;
}
