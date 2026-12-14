using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem.OnScreen;

[RequireComponent(typeof(RectTransform))]
public class CustomizableHUDElement : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
{
    [Header("Element Identity (Leave Blank to Use Object Name)")]
    [SerializeField] private string elementId;
    [SerializeField] private string displayName;

    [Header("Allowed Ranges")]
    [SerializeField] private float minSize = 0.5f;
    [SerializeField] private float maxSize = 1.8f;
    [SerializeField] private float minAlpha = 0.15f;
    [SerializeField] private float maxAlpha = 1.0f;

    public string ElementId => string.IsNullOrWhiteSpace(elementId) ? gameObject.name : elementId;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
    public float MinSize => minSize;
    public float MaxSize => maxSize;
    public float MinAlpha => minAlpha;
    public float MaxAlpha => maxAlpha;

    public float CurrentSize { get; private set; } = 1f;
    public float CurrentAlpha { get; private set; } = 1f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;

    // Original Unity Editor defaults (used for Reset)
    private Vector2 defaultAnchoredPos;
    private Vector3 defaultScale;
    private float defaultAlpha;
    private bool defaultsCaptured;

    // Snapshot taken before opening Customize Mode (used for Cancel)
    private Vector2 snapshotAnchoredPos;
    private float snapshotSize;
    private float snapshotAlpha;

    // Runtime edit-mode state
    private bool isEditMode;
    private Vector2 dragOffset;
    private Image editHighlightImage;
    private Image helperRaycastImage;
    private readonly List<Behaviour> temporarilyDisabledBehaviours = new List<Behaviour>();

    private static readonly Color SelectedHighlightColor = new Color(0.15f, 0.8f, 1f, 0.35f);
    private static readonly Color UnselectedHighlightColor = new Color(1f, 1f, 1f, 0.12f);

    private string KeyPrefix => $"HUD_CUSTOM_{ElementId}_";

    private void Awake()
    {
        CaptureDefaults();
    }

    private void Start()
    {
        LoadSavedLayout();
    }

    private void CaptureDefaults()
    {
        if (defaultsCaptured) return;

        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        defaultAnchoredPos = rectTransform.anchoredPosition;
        defaultScale = rectTransform.localScale;
        defaultAlpha = Mathf.Clamp(canvasGroup.alpha, minAlpha, maxAlpha);

        CurrentSize = 1f;
        CurrentAlpha = defaultAlpha;
        defaultsCaptured = true;
    }

    public void LoadSavedLayout()
    {
        CaptureDefaults();

        if (PlayerPrefs.GetInt(KeyPrefix + "Saved", 0) == 1)
        {
            float savedX = PlayerPrefs.GetFloat(KeyPrefix + "PosX", defaultAnchoredPos.x);
            float savedY = PlayerPrefs.GetFloat(KeyPrefix + "PosY", defaultAnchoredPos.y);
            float savedSize = PlayerPrefs.GetFloat(KeyPrefix + "Size", 1f);
            float savedAlpha = PlayerPrefs.GetFloat(KeyPrefix + "Alpha", defaultAlpha);

            rectTransform.anchoredPosition = new Vector2(savedX, savedY);
            SetSize(savedSize);
            SetAlpha(savedAlpha);
        }
        else
        {
            ApplyDefaultValues();
        }
    }

    public void SaveLayout()
    {
        CaptureDefaults();

        PlayerPrefs.SetInt(KeyPrefix + "Saved", 1);
        PlayerPrefs.SetFloat(KeyPrefix + "PosX", rectTransform.anchoredPosition.x);
        PlayerPrefs.SetFloat(KeyPrefix + "PosY", rectTransform.anchoredPosition.y);
        PlayerPrefs.SetFloat(KeyPrefix + "Size", CurrentSize);
        PlayerPrefs.SetFloat(KeyPrefix + "Alpha", CurrentAlpha);
    }

    public void EnterEditMode()
    {
        CaptureDefaults();

        snapshotAnchoredPos = rectTransform.anchoredPosition;
        snapshotSize = CurrentSize;
        snapshotAlpha = CurrentAlpha;

        isEditMode = true;
        canvasGroup.blocksRaycasts = true;

        // Pause gameplay UI handlers so dragging buttons won't fire, jump, or drop weapons
        temporarilyDisabledBehaviours.Clear();
        DisableGameplayBehaviours(GetComponentsInChildren<Button>(true));
        DisableGameplayBehaviours(GetComponentsInChildren<OnScreenControl>(true));
        DisableGameplayBehaviours(GetComponentsInChildren<DraggableWeaponSlotUI>(true));

        // Ensure empty containers (like Health or CurrentWeapon) can still be tapped and dragged
        if (GetComponent<Graphic>() == null)
        {
            helperRaycastImage = gameObject.AddComponent<Image>();
            helperRaycastImage.color = new Color(1f, 1f, 1f, 0f);
            helperRaycastImage.raycastTarget = true;
        }
        else if (helperRaycastImage != null)
        {
            helperRaycastImage.raycastTarget = true;
        }

        EnsureEditHighlight();
        SetSelectedVisual(false);
    }

    public void ExitEditMode(bool saveChanges)
    {
        if (!isEditMode) return;

        if (saveChanges)
        {
            SaveLayout();
        }
        else
        {
            rectTransform.anchoredPosition = snapshotAnchoredPos;
            SetSize(snapshotSize);
            SetAlpha(snapshotAlpha);
        }

        isEditMode = false;

        foreach (Behaviour behaviour in temporarilyDisabledBehaviours)
        {
            if (behaviour != null)
                behaviour.enabled = true;
        }
        temporarilyDisabledBehaviours.Clear();

        if (helperRaycastImage != null)
        {
            helperRaycastImage.raycastTarget = false;
        }

        if (editHighlightImage != null)
        {
            editHighlightImage.gameObject.SetActive(false);
        }
    }

    public void ResetToDefault()
    {
        CaptureDefaults();
        ApplyDefaultValues();
    }

    public void SetSize(float sizeMultiplier)
    {
        CaptureDefaults();
        CurrentSize = Mathf.Clamp(sizeMultiplier, minSize, maxSize);
        rectTransform.localScale = defaultScale * CurrentSize;
    }

    public void SetAlpha(float alphaValue)
    {
        CaptureDefaults();
        CurrentAlpha = Mathf.Clamp(alphaValue, minAlpha, maxAlpha);
        canvasGroup.alpha = CurrentAlpha;
    }

    public void SetSelectedVisual(bool selected)
    {
        if (!isEditMode) return;

        EnsureEditHighlight();
        editHighlightImage.gameObject.SetActive(true);
        editHighlightImage.color = selected ? SelectedHighlightColor : UnselectedHighlightColor;
    }

    // =========================================================
    // POINTER SELECTION & DRAGGING (Edit Mode Only)
    // =========================================================

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isEditMode) return;

        HUDLayoutManager.Instance?.SelectElement(this);
        CacheDragOffset(eventData);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!isEditMode) return;

        HUDLayoutManager.Instance?.SelectElement(this);
        CacheDragOffset(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isEditMode) return;

        RectTransform parentRect = rectTransform.parent as RectTransform;
        if (parentRect == null) return;

        // Clamp pointer inside screen edges so elements can never be dragged off-screen
        Vector2 clampedScreenPos = new Vector2(
            Mathf.Clamp(eventData.position.x, 24f, Screen.width - 24f),
            Mathf.Clamp(eventData.position.y, 24f, Screen.height - 24f)
        );

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, clampedScreenPos, eventData.pressEventCamera, out Vector2 localPointerPos))
        {
            rectTransform.anchoredPosition = localPointerPos + dragOffset;
        }
    }

    private void CacheDragOffset(PointerEventData eventData)
    {
        RectTransform parentRect = rectTransform.parent as RectTransform;
        if (parentRect == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position, eventData.pressEventCamera, out Vector2 localStartPos))
        {
            dragOffset = rectTransform.anchoredPosition - localStartPos;
        }
    }

    private void ApplyDefaultValues()
    {
        rectTransform.anchoredPosition = defaultAnchoredPos;
        SetSize(1f);
        SetAlpha(defaultAlpha);
    }

    private void DisableGameplayBehaviours<T>(T[] behaviours) where T : Behaviour
    {
        foreach (T behaviour in behaviours)
        {
            if (behaviour != null && behaviour.enabled)
            {
                behaviour.enabled = false;
                temporarilyDisabledBehaviours.Add(behaviour);
            }
        }
    }

    private void EnsureEditHighlight()
    {
        if (editHighlightImage != null) return;

        GameObject highlightObj = new GameObject("_EditHighlight", typeof(RectTransform), typeof(Image));
        highlightObj.transform.SetParent(transform, false);
        highlightObj.transform.SetAsLastSibling();

        RectTransform highlightRect = highlightObj.GetComponent<RectTransform>();
        highlightRect.anchorMin = Vector2.zero;
        highlightRect.anchorMax = Vector2.one;
        highlightRect.offsetMin = Vector2.zero;
        highlightRect.offsetMax = Vector2.zero;

        editHighlightImage = highlightObj.GetComponent<Image>();
        editHighlightImage.raycastTarget = false;
        editHighlightImage.color = UnselectedHighlightColor;
    }
}