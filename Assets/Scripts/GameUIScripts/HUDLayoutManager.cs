using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDLayoutManager : MonoBehaviour
{
    public static HUDLayoutManager Instance { get; private set; }
    public static bool IsCustomizing { get; private set; }

    [Header("Floating Customize Toolbar")]
    [SerializeField] private GameObject hudCustomizePanel;
    [SerializeField] private TMP_Text selectedElementText;

    [Header("Size Controls")]
    [SerializeField] private Slider sizeSlider;
    [SerializeField] private TMP_Text sizeValueText;

    [Header("Transparency Controls")]
    [SerializeField] private Slider transparencySlider;
    [SerializeField] private TMP_Text transparencyValueText;

    [Header("Optional Reference")]
    [SerializeField] private MainGameHandlerScript mainGameHandler;

    private readonly List<CustomizableHUDElement> elements = new List<CustomizableHUDElement>();
    private CustomizableHUDElement selectedElement;

    private void Awake()
    {
        Instance = this;
        IsCustomizing = false;
    }

    private void Start()
    {
        if (hudCustomizePanel != null)
            hudCustomizePanel.SetActive(false);

        if (sizeSlider != null)
            sizeSlider.onValueChanged.AddListener(OnSizeSliderChanged);

        if (transparencySlider != null)
            transparencySlider.onValueChanged.AddListener(OnTransparencySliderChanged);
    }

    private void OnDestroy()
    {
        IsCustomizing = false;

        if (sizeSlider != null)
            sizeSlider.onValueChanged.RemoveListener(OnSizeSliderChanged);

        if (transparencySlider != null)
            transparencySlider.onValueChanged.RemoveListener(OnTransparencySliderChanged);

        if (Instance == this) Instance = null;
    }

    public void OpenCustomizeMode()
    {
        if (IsCustomizing) return;

        RefreshElementList();
        IsCustomizing = true;

        if (hudCustomizePanel != null)
            hudCustomizePanel.SetActive(true);

        foreach (CustomizableHUDElement elem in elements)
        {
            if (elem != null)
                elem.EnterEditMode();
        }

        if (elements.Count > 0)
        {
            SelectElement(elements[0]);
        }
        else
        {
            selectedElement = null;
            UpdateToolbarUI();
        }
    }

    // Wire SaveButton OnClick() to this
    public void SaveAndClose()
    {
        ExitCustomizeMode(saveChanges: true);
    }

    // Wire CancelButton OnClick() to this
    public void CancelAndClose()
    {
        ExitCustomizeMode(saveChanges: false);
    }

    // Wire ResetSelectedButton OnClick() to this
    public void ResetSelectedElement()
    {
        if (!IsCustomizing || selectedElement == null) return;

        selectedElement.ResetToDefault();
        UpdateToolbarUI();
    }

    // Wire ResetAllButton OnClick() to this
    public void ResetAllElements()
    {
        if (!IsCustomizing) return;

        foreach (CustomizableHUDElement elem in elements)
        {
            if (elem != null)
                elem.ResetToDefault();
        }

        UpdateToolbarUI();
    }

    public void SelectElement(CustomizableHUDElement element)
    {
        if (!IsCustomizing) return;

        selectedElement = element;

        foreach (CustomizableHUDElement elem in elements)
        {
            if (elem != null)
                elem.SetSelectedVisual(elem == selectedElement);
        }

        UpdateToolbarUI();
    }

    private void ExitCustomizeMode(bool saveChanges)
    {
        if (!IsCustomizing) return;

        foreach (CustomizableHUDElement elem in elements)
        {
            if (elem != null)
                elem.ExitEditMode(saveChanges);
        }

        if (saveChanges)
        {
            PlayerPrefs.Save();
        }

        selectedElement = null;
        IsCustomizing = false;

        if (hudCustomizePanel != null)
            hudCustomizePanel.SetActive(false);

        if (mainGameHandler != null)
        {
            mainGameHandler.OpenSettingsPanel();
        }
    }

    private void RefreshElementList()
    {
        elements.Clear();
        elements.AddRange(GetComponentsInChildren<CustomizableHUDElement>(true));
    }

    private void OnSizeSliderChanged(float value)
    {
        if (!IsCustomizing || selectedElement == null) return;

        selectedElement.SetSize(value);
        UpdateSliderLabels(selectedElement.CurrentSize, selectedElement.CurrentAlpha);
    }

    private void OnTransparencySliderChanged(float value)
    {
        if (!IsCustomizing || selectedElement == null) return;

        selectedElement.SetAlpha(value);
        UpdateSliderLabels(selectedElement.CurrentSize, selectedElement.CurrentAlpha);
    }

    private void UpdateToolbarUI()
    {
        bool hasSelection = selectedElement != null;

        if (selectedElementText != null)
        {
            selectedElementText.text = hasSelection
                ? $"Selected: {selectedElement.DisplayName}"
                : "Tap any HUD button to customize";
        }

        if (sizeSlider != null)
        {
            sizeSlider.interactable = hasSelection;
            if (hasSelection)
            {
                sizeSlider.minValue = selectedElement.MinSize;
                sizeSlider.maxValue = selectedElement.MaxSize;
                sizeSlider.SetValueWithoutNotify(selectedElement.CurrentSize);
            }
        }

        if (transparencySlider != null)
        {
            transparencySlider.interactable = hasSelection;
            if (hasSelection)
            {
                transparencySlider.minValue = selectedElement.MinAlpha;
                transparencySlider.maxValue = selectedElement.MaxAlpha;
                transparencySlider.SetValueWithoutNotify(selectedElement.CurrentAlpha);
            }
        }

        if (hasSelection)
        {
            UpdateSliderLabels(selectedElement.CurrentSize, selectedElement.CurrentAlpha);
        }
        else
        {
            if (sizeValueText != null) sizeValueText.text = "Size: --";
            if (transparencyValueText != null) transparencyValueText.text = "Transparency: --";
        }
    }

    private void UpdateSliderLabels(float size, float alpha)
    {
        if (sizeValueText != null)
            sizeValueText.text = $"Size: {Mathf.RoundToInt(size * 100f)}%";

        if (transparencyValueText != null)
            transparencyValueText.text = $"Opacity: {Mathf.RoundToInt(alpha * 100f)}%";
    }
}