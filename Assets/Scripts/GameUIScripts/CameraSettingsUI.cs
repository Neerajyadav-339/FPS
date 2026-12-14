using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CameraSettingsUI : MonoBehaviour
{
    private const string SensitivityPrefKey = "CameraSensitivityMultiplier";
    private const float DefaultSensitivity = 1.0f;
    private const float MinSensitivity = 0.2f;
    private const float MaxSensitivity = 3.0f;

    public static event Action<float> OnSensitivityChanged;

    [Header("UI References")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Text sensitivityValueText;

    public static float GetSavedSensitivity()
    {
        return Mathf.Clamp(
            PlayerPrefs.GetFloat(SensitivityPrefKey, DefaultSensitivity),
            MinSensitivity,
            MaxSensitivity
        );
    }

    private void OnEnable()
    {
        float savedValue = GetSavedSensitivity();

        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = MinSensitivity;
            sensitivitySlider.maxValue = MaxSensitivity;
            sensitivitySlider.SetValueWithoutNotify(savedValue);

            sensitivitySlider.onValueChanged.RemoveListener(OnSliderValueChanged);
            sensitivitySlider.onValueChanged.AddListener(OnSliderValueChanged);
        }

        UpdateValueLabel(savedValue);
    }

    private void OnDisable()
    {
        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(OnSliderValueChanged);
        }
    }

    private void OnSliderValueChanged(float newValue)
    {
        float clamped = Mathf.Clamp(newValue, MinSensitivity, MaxSensitivity);

        PlayerPrefs.SetFloat(SensitivityPrefKey, clamped);
        PlayerPrefs.Save();

        UpdateValueLabel(clamped);
        OnSensitivityChanged?.Invoke(clamped);
    }

    // Optional: wire a Reset button in Settings_Panel to this method
    public void ResetToDefault()
    {
        if (sensitivitySlider != null)
        {
            sensitivitySlider.value = DefaultSensitivity;
        }
        else
        {
            OnSliderValueChanged(DefaultSensitivity);
        }
    }

    private void UpdateValueLabel(float multiplier)
    {
        if (sensitivityValueText != null)
        {
            int percent = Mathf.RoundToInt(multiplier * 100f);
            sensitivityValueText.text = $"Camera Sensitivity: {percent}%";
        }
    }
}