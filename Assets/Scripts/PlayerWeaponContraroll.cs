
using Unity.VisualScripting;
using UnityEngine;

public class PlayerWeaponContraroll : MonoBehaviour
{
    public InputSystem_Actions interctActions;

    public GameObject currentWeapon;
    [SerializeField] private Weapons currentWeaponScript;
    public GameObject holder;
 
    public PlayerMovementScript playerMovementScript;
    public bool isHoldingWeapon = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
        if ((interctActions.Player.Interact.IsPressed()&& currentWeapon!=null)&& isHoldingWeapon==false)// press E
        {
            Debug.Log("E is pressed");
            PickUP();

        }
        else{}

        if ((interctActions.Player.Droup.IsPressed() && currentWeapon != null) && isHoldingWeapon==true)// press Q 
        {
            Debug.Log("Q is pressed");
            DroupDown();
        }
        else{}
        if (currentWeapon!=null && interctActions.Player.Attack.IsPressed())
        {
            currentWeaponScript.Shoot();
        }
        if(currentWeapon!=null &&currentWeaponScript != null &&(interctActions.Player.Reload.IsPressed() || currentWeaponScript.CurrentAmmo <= 0))
        {
           
                currentWeaponScript.Reload();
            
        }
        else{}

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
        Debug.Log("WEAPON CONTROLLER COLLISION: " + collision.gameObject.name );
        if (collision.gameObject.CompareTag("Wepon") && isHoldingWeapon==false)
        {
            currentWeapon=collision.gameObject;
        }
       
    }
    public void OnCollisionExit(Collision collision)
    {
        if(collision.gameObject == currentWeapon && isHoldingWeapon==false)
        {
           currentWeapon=null;
        }
    }
    public void PickUP() 
    {
      
            currentWeapon.transform.SetParent(holder.transform, true);
            currentWeaponScript=currentWeapon.GetComponent<Weapons>();
            currentWeapon.GetComponent<Rigidbody>().isKinematic = true;
            currentWeapon.transform.position = holder.transform.position;
            currentWeapon.transform.rotation = holder.transform.rotation * Quaternion.Euler(0, 180, 0);
            isHoldingWeapon=true;

        
    }
    public void DroupDown()
    {
        currentWeapon.transform.SetParent(null, true);
        currentWeapon.GetComponent<Rigidbody>().isKinematic=false;
        currentWeapon = null;
        isHoldingWeapon =false;
    }
}
