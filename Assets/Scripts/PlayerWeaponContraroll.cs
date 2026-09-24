using UnityEngine;

public class PlayerWeaponContraroll : MonoBehaviour
{
    public GameObject currentWeapon;
    public InputSystem_Actions interctActions;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(interctActions.Player.Interact.triggered)
        {
            PickUP();
        }
        if(interctActions.Player.Droup.triggered)
        {
            DroupDown();
        }
    }
    public void Awake()
    {
        interctActions = new InputSystem_Actions();
    }
    public void OnEnable()
    {
        interctActions.Enable();

    }
    public void OnDisable()
    {
        interctActions.Disable();
    }
    public void OnCollisionEnter(Collision collision)
    {
        
    }
    public void PickUP() 
    {
     
    }
    public void DroupDown()
    {

    }
}
