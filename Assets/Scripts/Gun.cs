using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-50)]
public class Gun : MonoBehaviour
{
    private const int MagazineCapacity = 12;

    public static Gun Instance;
    private Rigidbody2D rb;
    [SerializeField] private Transform firePos;
    [SerializeField] private GameObject bulletPrefabs;
    [SerializeField] private float timeBtwShots = 0.2f;
    [SerializeField] private float timeBtwAttacks = 0.5f;
    private float nextAttack;
    private float nextShot;
    [SerializeField] private int maxAmmo = 24;

    [SerializeField] private Animator anim;
    public bool IsHoldingGun;
    public bool IsHoldingAxe;
    private bool IsReloading;
    private float reloadCompleteTime;
    public int currentAmmo;
    private int totalAmmo;
    private int ReserveAmmo => totalAmmo - currentAmmo;

    [SerializeField] private AxeAttack axeDamage;
    private bool usesHotbarSelection;
    private int gunEquipFrame = -1;
    private Texture2D hotbarCombatCursor;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        usesHotbarSelection = Inventory.Instance != null && Inventory.Instance.HasFixedGunSlot;
        totalAmmo = maxAmmo;
        currentAmmo = usesHotbarSelection ? Mathf.Min(MagazineCapacity, totalAmmo) : maxAmmo;
    }

    internal void AddAmmo(int amount)
    {
        totalAmmo += amount;
    }

    private void Update()
    {
        if (!usesHotbarSelection) return;

        bool shouldHoldGun = Inventory.Instance != null && Inventory.Instance.IsGunSlotSelected;
        if (shouldHoldGun == IsHoldingGun) return;

        IsHoldingGun = shouldHoldGun;
        anim.SetInteger("WeaponType", IsHoldingGun ? 1 : 0);
        if (IsHoldingGun)
        {
            gunEquipFrame = Time.frameCount;
            SfxManager.Play("PistolEquip");
        }
        else
            EndReload();

        // Play before MeleeCombat.Update so an attack from the newly selected slot can take over.
        anim.Play(IsHoldingGun ? "Base Layer.Gun.equip_gun" : "Base Layer.Gun.unequip_gun", 0, 0f);
        SetHotbarCursor();
    }

    void LateUpdate()
    {
        if (IsReloading && Time.time >= reloadCompleteTime)
        {
            currentAmmo = usesHotbarSelection ? Mathf.Min(MagazineCapacity, totalAmmo) : maxAmmo;
            EndReload();
            Debug.Log("Reloaded! Current Ammo: " + currentAmmo);
        }

        if (usesHotbarSelection)
        {
            Debug.Assert(!IsHoldingGun || !MeleeCombat.IsHoldingMelee, "Gun and melee cannot both be equipped.", this);
            Inventory inventory = Inventory.Instance;
            if (IsHoldingGun && Time.timeScale > 0f && Time.frameCount != gunEquipFrame &&
                !anim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Gun.equip_gun"))
            {
                if (inventory != null && !inventory.IsOpen && !inventory.IsUsingMouseOnItem)
                    Shoot();
                StartReload();
            }

            Debug.Assert(currentAmmo >= 0 && currentAmmo <= MagazineCapacity && ReserveAmmo >= 0,
                "Magazine ammo must fit the magazine and cannot exceed total ammo.", this);
            if (inventory != null)
                inventory.UpdateBulletCount(IsHoldingGun, currentAmmo, ReserveAmmo);

            return;
        }

        // Đang cầm vũ khí cận chiến thì cất súng.
        if (MeleeCombat.IsHoldingMelee)
        {
            IsHoldingGun = false;
            return;
        }

        Shoot();
        useGun();
        StartReload();
    }
    void Shoot()
    {
        if (Mouse.current != null && Mouse.current.leftButton.isPressed && Time.time > nextShot
            && currentAmmo > 0 && IsHoldingGun && !IsReloading && !Player.Instance.IsRun)
        {
            anim.Play("Base Layer.Gun.Shoot", 0, 0f);
            nextShot = Time.time + timeBtwShots;
            Instantiate(bulletPrefabs, firePos.position, firePos.rotation);
            SfxManager.Play("PistolShoot");
            currentAmmo--;
            if (usesHotbarSelection)
                totalAmmo--;
            Debug.Log("Current Ammo: " + currentAmmo);

        }

    }
    void useGun()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.digit2Key.wasPressedThisFrame && IsHoldingGun == false)
        {
            anim.SetTrigger("EquipGun");
            anim.SetInteger("WeaponType", 1);
            IsHoldingGun = true;
            SfxManager.Play("PistolEquip");
            Debug.Log("EQUIP: " + anim.GetInteger("WeaponType"));


        }
        else if (Keyboard.current.digit2Key.wasPressedThisFrame && IsHoldingGun == true)
        {
            anim.SetTrigger("UnequipGun");
            anim.SetInteger("WeaponType", 0);
            IsHoldingGun = false;
            Debug.Log("UNEQUIP: " + anim.GetInteger("WeaponType"));

        }
    }
    private void StartReload()
    {
        int capacity = usesHotbarSelection ? MagazineCapacity : maxAmmo;
        if (!IsHoldingGun || IsReloading || currentAmmo >= capacity)
            return;

        if (usesHotbarSelection && ReserveAmmo <= 0)
            return;

        bool autoReload = usesHotbarSelection && currentAmmo == 0;
        bool manualReload = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        if (!autoReload && !manualReload)
            return;

        IsReloading = true;
        reloadCompleteTime = Time.time + 2f;
        anim.SetBool("IsReload", true);
        SfxManager.Play("PistolReloadEmpty");
    }

    private void EndReload()
    {
        if (!IsReloading) return;

        IsReloading = false;
        anim.SetBool("IsReload", false);
    }

    private void SetHotbarCursor()
    {
        if (IsHoldingGun && hotbarCombatCursor == null)
            hotbarCombatCursor = CursorManager.CreateCombatCursor();

        Vector2 hotspot = IsHoldingGun ? new Vector2(hotbarCombatCursor.width / 2, hotbarCombatCursor.height / 2) : Vector2.zero;
        Cursor.SetCursor(IsHoldingGun ? hotbarCombatCursor : null, hotspot, CursorMode.Auto);
    }

    private void OnDisable()
    {
        if (usesHotbarSelection && IsHoldingGun)
        {
            IsHoldingGun = false;
            EndReload();
            SetHotbarCursor();
            if (Inventory.Instance != null)
                Inventory.Instance.UpdateBulletCount(false, currentAmmo, ReserveAmmo);
        }
    }

    private void OnDestroy()
    {
        if (hotbarCombatCursor != null)
            Destroy(hotbarCombatCursor);
    }

    void useAxe()
    {
        if (Keyboard.current.digit1Key.wasPressedThisFrame && IsHoldingAxe == false)
        {
            anim.SetInteger("WeaponType", 2);
            IsHoldingAxe = true;
            IsHoldingGun = false;
            Debug.Log("EQUIP: " + anim.GetInteger("WeaponType"));


        }
        else if (Keyboard.current.digit1Key.wasPressedThisFrame && IsHoldingAxe == true)
        {
            anim.SetInteger("WeaponType", 0);
            IsHoldingAxe = false;
            Debug.Log("UNEQUIP: " + anim.GetInteger("WeaponType"));
        }
    }
    void Attack()
    {

        if (Mouse.current.leftButton.isPressed && Time.time > nextAttack && IsHoldingAxe == true && Player.Instance.IsRun == false)
        {
            anim.Play("Axe.Axe_attack", 0, 0f);

            if (axeDamage != null)
            {
                axeDamage.Attack();
            }
            else
            {
            }
            nextAttack = Time.time + timeBtwAttacks;
        }
    }

}
