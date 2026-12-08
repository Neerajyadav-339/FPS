using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableWeaponSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("References")]
    [Tooltip("The slot panel RectTransform. Dropping outside this box drops the weapon.")]
    [SerializeField] private RectTransform slotBoundsRect;
    [Tooltip("The child Image showing the equipped gun icon that follows your finger.")]
    [SerializeField] private RectTransform draggableIconRect;
    [SerializeField] private Image draggableIconImage;

    [Header("Feedback Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color dropReadyColor = new Color(1f, 0.35f, 0.35f, 0.85f);

    private Vector2 originalAnchoredPos;
    private bool isDragging = false;

    private void Awake()
    {
        if (slotBoundsRect == null)
            slotBoundsRect = GetComponent<RectTransform>();

        if (draggableIconRect != null)
            originalAnchoredPos = draggableIconRect.anchoredPosition;

        if (draggableIconImage == null && draggableIconRect != null)
            draggableIconImage = draggableIconRect.GetComponent<Image>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (WeaponHUDManager.Instance == null || !WeaponHUDManager.Instance.HasEquippedWeapon)
            return;

        if (draggableIconRect == null)
            return;

        isDragging = true;
        originalAnchoredPos = draggableIconRect.anchoredPosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || draggableIconRect == null)
            return;

        RectTransform parentRect = draggableIconRect.parent as RectTransform;
        if (parentRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
        {
            draggableIconRect.anchoredPosition = localPoint;
        }

        bool isOutsideSlot = !RectTransformUtility.RectangleContainsScreenPoint(
            slotBoundsRect, eventData.position, eventData.pressEventCamera);

        if (draggableIconImage != null)
        {
            draggableIconImage.color = isOutsideSlot ? dropReadyColor : normalColor;
        }

        WeaponHUDManager.Instance?.SetDropHintVisible(isOutsideSlot);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        isDragging = false;

        bool isOutsideSlot = !RectTransformUtility.RectangleContainsScreenPoint(
            slotBoundsRect, eventData.position, eventData.pressEventCamera);

        // Reset visual position & tint immediately
        if (draggableIconRect != null)
            draggableIconRect.anchoredPosition = originalAnchoredPos;

        if (draggableIconImage != null)
            draggableIconImage.color = normalColor;

        WeaponHUDManager.Instance?.SetDropHintVisible(false);

        if (isOutsideSlot)
        {
            PlayerWeaponContraroll.LocalPlayer?.RequestDropCurrentWeapon();
        }
    }
}