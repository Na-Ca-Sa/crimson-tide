using UnityEngine;
using UnityEngine.InputSystem;

public class Gun : MonoBehaviour
{
    [SerializeField] private Transform firePos;
    [SerializeField] private GameObject bulletPrefabs;
    [SerializeField] private float timeBtwShots = 0.15f;
    private float nextShot;
    [SerializeField] private int maxAmmo = 24;

    [SerializeField] private Animator anim;
    public int currentAmmo;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentAmmo = maxAmmo;
    }

    // Update is called once per frame
    void Update()
    {
        Shoot();
        useGun();
    }
    void Shoot()
    {
        if(Mouse.current.rightButton.isPressed && Time.time > nextShot && currentAmmo > 0)
        {
            nextShot = Time.time + timeBtwShots;
            Instantiate(bulletPrefabs, firePos.position, firePos.rotation);
            currentAmmo--;
            Debug.Log("Current Ammo: " + currentAmmo);
            anim.SetBool("IsShoot", true);
        }
        else
        {
            anim.SetBool("IsShoot", false);
        }
    }
    void useGun()
    {
        if (Keyboard.current.gKey.wasPressedThisFrame && Time.time > nextShot && currentAmmo > 0)
        {
            anim.SetBool("IsGun", true);
        }
        else
        {
            anim.SetBool("IsGun", false);
        }
    }
}
