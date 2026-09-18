using UnityEngine;

public class Shotgun : Weapons
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
        // Additional initialization for Shotgun if needed
    }

    protected override void Update()
    {
        base.Update();
        // Additional update logic for Shotgun if needed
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
   

