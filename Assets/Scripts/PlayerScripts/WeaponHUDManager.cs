using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WeaponHUDManager : MonoBehaviour
{
    public static WeaponHUDManager Instance { get; private set; }

    [Header("Proximity Pickup Prompt UI")]
    [SerializeField] private GameObject pickupPromptPanel;
    [SerializeField] private Image pickupWeaponIcon;
    [SerializeField] private TMP_Text pickupWeaponNameText;

    [Header("Bottom Equipped Weapon Slot UI")]
    [SerializeField] private Image equippedWeaponIcon;
    [SerializeField] private TMP_Text equippedAmmoText;
    [SerializeField] private TMP_Text equippedWeaponNameText;
    [SerializeField] private GameObject dragToDropHint;

    private Weapons equippedWeapon;

    public bool HasEquippedWeapon => equippedWeapon != null;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        HidePickupPrompt();
        ClearEquippedWeapon();
        SetDropHintVisible(false);
    }

    private void OnDestroy()
    {
        if (equippedWeapon != null)
        {
            equippedWeapon.OnAmmoChanged -= UpdateAmmoDisplay;
        }

        if (Instance == this) Instance = null;
    }

    // Wire your PickupPromptPanel Button's OnClick() to this method
    public void OnPickupPromptClicked()
    {
        PlayerWeaponContraroll.LocalPlayer?.RequestPickupNearbyWeapon();
    }

    public void ShowPickupPrompt(Weapons weapon)
    {
        if (weapon == null)
        {
            HidePickupPrompt();
            return;
        }

        if (pickupPromptPanel != null)
            pickupPromptPanel.SetActive(true);

        if (pickupWeaponIcon != null)
        {
            pickupWeaponIcon.sprite = weapon.WeaponIcon;
            pickupWeaponIcon.preserveAspect = true;
            pickupWeaponIcon.enabled = weapon.WeaponIcon != null;
        }

        if (pickupWeaponNameText != null)
        {
            pickupWeaponNameText.text = $"Pick Up {weapon.WeaponName}";
        }
    }

    public void HidePickupPrompt()
    {
        if (pickupPromptPanel != null)
            pickupPromptPanel.SetActive(false);
    }

    public void SetEquippedWeapon(Weapons weapon)
    {
        if (equippedWeapon != null)
        {
            equippedWeapon.OnAmmoChanged -= UpdateAmmoDisplay;
        }

        equippedWeapon = weapon;

        if (equippedWeapon == null)
        {
            ClearEquippedWeapon();
            return;
        }

        equippedWeapon.OnAmmoChanged += UpdateAmmoDisplay;

        if (equippedWeaponIcon != null)
        {
            equippedWeaponIcon.sprite = equippedWeapon.WeaponIcon;
            equippedWeaponIcon.preserveAspect = true;
            equippedWeaponIcon.enabled = equippedWeapon.WeaponIcon != null;
        }

        if (equippedWeaponNameText != null)
        {
            equippedWeaponNameText.text = equippedWeapon.WeaponName;
        }

        UpdateAmmoDisplay(equippedWeapon.CurrentAmmo, equippedWeapon.MagazineSize);
    }

    public void ClearEquippedWeapon()
    {
        if (equippedWeapon != null)
        {
            equippedWeapon.OnAmmoChanged -= UpdateAmmoDisplay;
            equippedWeapon = null;
        }

        if (equippedWeaponIcon != null)
        {
            equippedWeaponIcon.sprite = null;
            equippedWeaponIcon.enabled = false;
        }

        if (equippedWeaponNameText != null)
        {
            equippedWeaponNameText.text = string.Empty;
        }

        if (equippedAmmoText != null)
        {
            equippedAmmoText.text = "-- / --";
        }

        SetDropHintVisible(false);
    }

    public void SetDropHintVisible(bool visible)
    {
        if (dragToDropHint != null)
            dragToDropHint.SetActive(visible);
    }

    private void UpdateAmmoDisplay(int currentAmmo, int magazineSize)
    {
        if (equippedAmmoText != null)
        {
            equippedAmmoText.text = $"{currentAmmo} / {magazineSize}";
        }
    }
}