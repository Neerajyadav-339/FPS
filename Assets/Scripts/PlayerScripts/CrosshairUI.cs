using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CrosshairUI : MonoBehaviour
{
    public static CrosshairUI Instance { get; private set; }

    [Header("Crosshair Reticle Bars (Optional if using a single Center Dot)")]
    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;
    [SerializeField] private RectTransform leftBar;
    [SerializeField] private RectTransform rightBar;
    [SerializeField] private Graphic centerDot;

    [Header("Hitmarker (Optional 'X' Image/Text)")]
    [SerializeField] private GameObject hitmarkerObject;
    [SerializeField] private float hitmarkerDuration = 0.12f;

    [Header("Dynamic Spread Settings")]
    [SerializeField] private float restingGap = 14f;
    [SerializeField] private float maxShootGap = 36f;
    [SerializeField] private float shootKickAmount = 10f;
    [SerializeField] private float recoverySpeed = 12f;

    [Header("Reticle Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color enemyTargetColor = Color.red;

    private Graphic[] crosshairGraphics;
    private float currentGap;
    private Coroutine hitmarkerCoroutine;

    private void Awake()
    {
        Instance = this;
        currentGap = restingGap;

        // Disable Raycast Target on all crosshair elements so Android touch look never gets blocked
        crosshairGraphics = GetComponentsInChildren<Graphic>(true);
        foreach (Graphic g in crosshairGraphics)
        {
            if (g != null) g.raycastTarget = false;
        }

        if (hitmarkerObject != null)
            hitmarkerObject.SetActive(false);

        ApplyBarPositions(currentGap);
        SetTargetDetected(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Mathf.Abs(currentGap - restingGap) > 0.05f)
        {
            currentGap = Mathf.Lerp(currentGap, restingGap, Time.deltaTime * recoverySpeed);
            ApplyBarPositions(currentGap);
        }
    }

    public void TriggerShootSpread()
    {
        currentGap = Mathf.Min(currentGap + shootKickAmount, maxShootGap);
        ApplyBarPositions(currentGap);
    }

    public void SetTargetDetected(bool isEnemy)
    {
        Color targetColor = isEnemy ? enemyTargetColor : normalColor;

        if (topBar != null && topBar.TryGetComponent(out Graphic t)) t.color = targetColor;
        if (bottomBar != null && bottomBar.TryGetComponent(out Graphic b)) b.color = targetColor;
        if (leftBar != null && leftBar.TryGetComponent(out Graphic l)) l.color = targetColor;
        if (rightBar != null && rightBar.TryGetComponent(out Graphic r)) r.color = targetColor;
        if (centerDot != null) centerDot.color = targetColor;
    }

    public void ShowHitmarker()
    {
        if (hitmarkerObject == null) return;

        if (hitmarkerCoroutine != null) StopCoroutine(hitmarkerCoroutine);
        hitmarkerCoroutine = StartCoroutine(HitmarkerRoutine());
    }

    private IEnumerator HitmarkerRoutine()
    {
        hitmarkerObject.SetActive(true);
        yield return new WaitForSeconds(hitmarkerDuration);
        hitmarkerObject.SetActive(false);
        hitmarkerCoroutine = null;
    }

    private void ApplyBarPositions(float gap)
    {
        if (topBar != null) topBar.anchoredPosition = new Vector2(0f, gap);
        if (bottomBar != null) bottomBar.anchoredPosition = new Vector2(0f, -gap);
        if (leftBar != null) leftBar.anchoredPosition = new Vector2(-gap, 0f);
        if (rightBar != null) rightBar.anchoredPosition = new Vector2(gap, 0f);
    }
}