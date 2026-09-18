using UnityEngine;

public class AssaultRifle : Weapons
{
    public GameObject bulletPrefab; // Prefab of the bullet to instantiate

    // Start is called once before the first execution of Update after the MonoBehaviour is created


    protected override void Start()
    {
        base.Start();
        // Additional initialization for AssaultRifle if needed
        Damage = 25; // damage per shor 
        FireRate = 0.2f;// interval between each shot
        MagazineSize = 40; // number of bullets in a magazine
    }
    protected override void Update()
    {
        base.Update();
        // Additional update logic for AssaultRifle if needed
        Reload();// overrided reload
    }
    public override void Shoot()
    {
        // Will Implementing the shooting logic for the assault rifle here
        Debug.Log("Assault Rifle fired!");
    }
    public override void Reload()
    {
        base.Reload();
        // Additional reload logic for AssaultRifle if needed
        Debug.Log("Assault Rifle reloaded!");
        ReloadSpeed = 2.5f; // time taken to reload the assolt rifel
    }
}
