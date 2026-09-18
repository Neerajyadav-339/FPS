using UnityEngine;

public class SMG : Weapons
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
    }

    // Update is called once per frame
    protected override void Update()
    {
        base.Update();
        // Additional update logic for SMG if needed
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
    }
}
