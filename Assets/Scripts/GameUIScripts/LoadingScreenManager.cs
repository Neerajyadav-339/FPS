using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LoadingScreenManager : MonoBehaviour
{
    public static LoadingScreenManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private CanvasGroup panelCanvasGroup;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Slider progressBar;
    [SerializeField] private RectTransform spinnerIcon;

    [Header("Animation Settings")]
    [SerializeField] private float spinnerSpeed = 240f;
    [SerializeField] private float progressSmoothSpeed = 4f;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private float postSceneLoadDelay = 0.25f;

    [Header("Text Colors")]
    [SerializeField] private Color normalTextColor = Color.white;
    [SerializeField] private Color errorTextColor = new Color(1f, 0.35f, 0.35f);

    private bool isShowing;
    private bool isShowingError;
    private string baseMessage = "Loading";
    private float targetProgress;
    private float dotTimer;
    private int dotCount;
    private Coroutine transitionCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetVisibleImmediate(false);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Update()
    {
        if (!isShowing) return;

        // Rotate loading spinner
        if (spinnerIcon != null && !isShowingError)
        {
            spinnerIcon.Rotate(0f, 0f, -spinnerSpeed * Time.unscaledDeltaTime);
        }

        // Smoothly glide progress bar toward current stage
        if (progressBar != null)
        {
            progressBar.value = Mathf.MoveTowards(
                progressBar.value,
                targetProgress,
                progressSmoothSpeed * Time.unscaledDeltaTime
            );
        }

        // Animate trailing dots so the screen visibly stays alive
        if (statusText != null && !isShowingError)
        {
            dotTimer += Time.unscaledDeltaTime;
            if (dotTimer >= 0.35f)
            {
                dotTimer = 0f;
                dotCount = (dotCount + 1) % 4;
                statusText.text = baseMessage + new string('.', dotCount);
            }
        }
    }

    public void Show(string message, float initialProgress = 0.15f)
    {
        StopActiveTransition();

        isShowing = true;
        isShowingError = false;
        baseMessage = message.TrimEnd('.');
        targetProgress = Mathf.Clamp01(initialProgress);
        dotTimer = 0f;
        dotCount = 0;

        if (statusText != null)
        {
            statusText.color = normalTextColor;
            statusText.text = baseMessage;
        }

        if (progressBar != null)
        {
            progressBar.gameObject.SetActive(true);
            progressBar.value = Mathf.Min(progressBar.value, targetProgress);
        }

        if (spinnerIcon != null)
        {
            spinnerIcon.gameObject.SetActive(true);
        }

        SetVisibleImmediate(true);
    }

    public void UpdateStatus(string message, float newProgress)
    {
        if (!isShowing)
        {
            Show(message, newProgress);
            return;
        }

        isShowingError = false;
        baseMessage = message.TrimEnd('.');
        targetProgress = Mathf.Clamp01(Mathf.Max(targetProgress, newProgress));
        dotTimer = 0f;
        dotCount = 0;

        if (statusText != null)
        {
            statusText.color = normalTextColor;
            statusText.text = baseMessage;
        }
    }

    public void ShowErrorAndHide(string errorMessage, float displaySeconds = 2.2f)
    {
        StopActiveTransition();

        isShowing = true;
        isShowingError = true;

        if (statusText != null)
        {
            statusText.color = errorTextColor;
            statusText.text = errorMessage;
        }

        if (spinnerIcon != null)
        {
            spinnerIcon.gameObject.SetActive(false);
        }

        SetVisibleImmediate(true);
        transitionCoroutine = StartCoroutine(HideAfterDelayRoutine(displaySeconds));
    }

    public void Hide(float delay = 0f)
    {
        if (!isShowing) return;

        StopActiveTransition();
        transitionCoroutine = StartCoroutine(HideAfterDelayRoutine(delay));
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!isShowing || isShowingError) return;

        targetProgress = 1f;
        if (progressBar != null)
        {
            progressBar.value = 1f;
        }

        Hide(postSceneLoadDelay);
    }

    private IEnumerator HideAfterDelayRoutine(float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        if (panelCanvasGroup != null && fadeDuration > 0f)
        {
            float elapsed = 0f;
            float startAlpha = panelCanvasGroup.alpha;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                panelCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / fadeDuration);
                yield return null;
            }
        }

        SetVisibleImmediate(false);
        isShowing = false;
        isShowingError = false;
        targetProgress = 0f;

        if (progressBar != null)
        {
            progressBar.value = 0f;
        }

        transitionCoroutine = null;
    }

    private void SetVisibleImmediate(bool visible)
    {
        if (panelCanvasGroup == null) return;

        panelCanvasGroup.alpha = visible ? 1f : 0f;
        panelCanvasGroup.interactable = visible;
        panelCanvasGroup.blocksRaycasts = visible;
    }

    private void StopActiveTransition()
    {
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
        }
    }
}
