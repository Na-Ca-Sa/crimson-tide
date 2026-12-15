using UnityEngine;
using UnityEngine.InputSystem;

public class Gun : MonoBehaviour
{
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
    public int currentAmmo;

    [SerializeField] private AxeAttack axeDamage;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            if (axeDamage == null)
                axeDamage = GetComponentInChildren<AxeAttack>();
            if (axeDamage == null)
                axeDamage = gameObject.AddComponent<AxeAttack>();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentAmmo = maxAmmo;
    }

    // Update is called once per frame
    void LateUpdate()
    {
        // Đang cầm vũ khí cận chiến thì cất súng.
        if (MeleeCombat.IsHoldingMelee)
        {
            IsHoldingGun = false;
            IsHoldingAxe = false;
            return;
        }

        useGun();
        useAxe();
        Shoot();
        reload();
        Attack();
    }
    void Shoot()
    {
        if(Mouse.current.leftButton.isPressed && Time.time > nextShot && currentAmmo > 0 && IsHoldingGun == true && IsReloading == false && Player.Instance.IsRun==false)
        {
            anim.Play("Gun.Shoot", 0, 0f);
            nextShot = Time.time + timeBtwShots;
            Instantiate(bulletPrefabs, firePos.position, firePos.rotation);
            currentAmmo--;
            Debug.Log("Current Ammo: " + currentAmmo);

        }
        
    }
    void useGun()
    {
        if (Keyboard.current.digit2Key.wasPressedThisFrame && IsHoldingGun == false)
        {
            anim.SetTrigger("EquipGun");
            anim.SetInteger("WeaponType", 1);
            IsHoldingGun = true;
            IsHoldingAxe = false;
            Debug.Log("EQUIP: " + anim.GetInteger("WeaponType"));


        }
        else if (Keyboard.current.digit2Key.wasPressedThisFrame && IsHoldingGun==true)
        {
            anim.SetTrigger("UnequipGun");
            anim.SetInteger("WeaponType", 0);
            IsHoldingGun = false;
            Debug.Log("UNEQUIP: " + anim.GetInteger("WeaponType"));

        }
    }
    async void reload()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame && currentAmmo < maxAmmo && IsReloading==false && IsHoldingGun == true)
        {
            IsReloading = true;
            anim.SetBool("IsReload", true);
            await Awaitable.WaitForSecondsAsync(2f);
            currentAmmo = maxAmmo;
            anim.SetBool("IsReload", false);
            IsReloading = false;
            Debug.Log("Reloaded! Current Ammo: " + currentAmmo);
            
        }
        if (currentAmmo == maxAmmo)
        {
            IsReloading = false;
            anim.SetBool("IsReload", false);
        }
    }

    void useAxe()
    {
        if (Keyboard.current.digit1Key.wasPressedThisFrame && IsHoldingAxe == false)
        {
            anim.SetTrigger("EquipAxe");
            anim.SetInteger("WeaponType", 2);
            IsHoldingAxe = true;
            IsHoldingGun = false;
            Debug.Log("EQUIP: " + anim.GetInteger("WeaponType"));


        }
        else if (Keyboard.current.digit1Key.wasPressedThisFrame && IsHoldingAxe == true)
        {
            anim.SetTrigger("UnequipAxe");
            anim.SetInteger("WeaponType", 0);
            IsHoldingAxe = false;
            Debug.Log("UNEQUIP: " + anim.GetInteger("WeaponType"));
        }
    }
    void Attack()
    {

        if (Mouse.current.leftButton.isPressed && Time.time > nextAttack && IsHoldingAxe==true && Player.Instance.IsRun == false)
        {
            anim.Play("Axe.Axe_attack", 0, 0f);
            axeDamage.Attack();
            nextAttack = Time.time + timeBtwAttacks;
        }
    }
      
}
