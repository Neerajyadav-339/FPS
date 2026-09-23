using UnityEngine;

public class Shotgun : Weapons
{
    [SerializeField] private GameObject shotgunShall;
    [SerializeField] private GameObject shotgunPellet;
    [SerializeField] private float pelletPosx;
    [SerializeField] private float pelletPosy;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
        // Additional initialization for Shotgun if needed
        Damage = 50; // damage per shot
        FireRate = 1.0f; // interval between each shot
        MagazineSize = 7; // number of bullets in a magazine
        CurrentAmmo = MagazineSize; // initialize current ammo
        ReloadSpeed = 4.4f; // time taken to reload the Shotgun
    }

    protected override void Update()
    {
        base.Update();
        // Additional update logic for Shotgun if needed
        if(Input.GetKeyDown(KeyCode.R))
        {
            Reload();
        }

    }

    public override void Shoot()
    {
        // Implementing the shooting logic for the shotgun here
        Debug.Log("Shotgun fired!");
    }
    public override void Reload()
    {
        base.Reload();
        // Additional reload logic for Shotgun if needed
        Debug.Log("Shotgun reloaded!");

    }
}
   

