using UnityEngine;

public class SMG : Weapons
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
        Damage = 15; // damage per shot
        FireRate = 0.1f; // interval between each shot
        MagazineSize = 30; // number of bullets in a magazine
    }

    // Update is called once per frame
    protected override void Update()
    {
        base.Update();
        // Additional update logic for SMG if needed
        if(Input.GetKeyDown(KeyCode.R))
        {
            Reload();
        }
    }

    public override void Shoot()
    {
        // Implementing the shooting logic for the SMG here
        Debug.Log("SMG fired!");
    }
    public override void Reload()
    {
        base.Reload();
        // Additional reload logic for SMG if needed
        Debug.Log("SMG reloaded!");
        ReloadSpeed = 2.0f; // time taken to reload the SMG

    }
}
