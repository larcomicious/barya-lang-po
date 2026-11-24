using System;
using System.Collections;
using TMPro;
using UnityEngine;

// Put this on the ROOT of the popup prefab.
public class ImpactPopupItem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text messageText;

    [Header("Animation")]
    [SerializeField] private float displayDuration = 1.25f;
    [SerializeField] private float moveDistance = 25f;
    [SerializeField] private float fadeDuration = 0.35f;

    [Header("Icons")]
    [SerializeField] private GameObject icons;
    [SerializeField] private GameObject capitalIcon;
    [SerializeField] private GameObject trustIcon;
    [SerializeField] private GameObject fatigueIcon;
    [SerializeField] private GameObject conditionIcon;
    [SerializeField] private GameObject driverIcon;
    [SerializeField] private GameObject fleetIcon;
    [SerializeField] private GameObject jeepneyIcon;
    [SerializeField] private GameObject pressureIcon;
    [SerializeField] private GameObject modernizationIcon;
    [SerializeField] private GameObject positiveIcon;
    [SerializeField] private GameObject negativeIcon;
    [SerializeField] private GameObject unavailableIcon;

    private RectTransform rect;
    private Coroutine playRoutine;

    private void Awake()
    {
        rect = (RectTransform)transform;
    }

    public void Play(
        string message,
        string resource,
        int change,
        Vector2 startPosition,
        Action<ImpactPopupItem> onFinished)
    {
        if (rect == null)
            rect = (RectTransform)transform;

        StopPlaying();

        gameObject.SetActive(true);
        rect.anchoredPosition = startPosition;
        canvasGroup.alpha = 1f;
        messageText.text = message;

        foreach (Transform child in icons.transform)
            child.gameObject.SetActive(false);

        GameObject resourceIcon = GetIcon(resource);
        GameObject changeIcon = GetChangeIcon(change);

        if (resourceIcon != null)
            resourceIcon.SetActive(true);

        if (changeIcon != null)
            changeIcon.SetActive(true);

        playRoutine = StartCoroutine(Animate(startPosition, onFinished));
    }

    private IEnumerator Animate(
        Vector2 startPosition,
        Action<ImpactPopupItem> onFinished)
    {
        float elapsed = 0f;

        while (elapsed < displayDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / displayDuration);

            rect.anchoredPosition =
                startPosition + Vector2.up * (moveDistance * progress);

            float fadeProgress = Mathf.Clamp01(
                (elapsed - (displayDuration - fadeDuration)) / fadeDuration
            );

            canvasGroup.alpha = 1f - fadeProgress;

            yield return null;
        }

        playRoutine = null;
        ResetImmediate();

        onFinished?.Invoke(this);
    }

    // Stops the animation and hides the popup. Does NOT invoke onFinished.
    public void ResetImmediate()
    {
        StopPlaying();

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        gameObject.SetActive(false);
    }

    private void StopPlaying()
    {
        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }
    }

    private GameObject GetIcon(string resource)
    {
        switch (resource)
        {
            case "capital": return capitalIcon;
            case "trust": return trustIcon;
            case "fatigue": return fatigueIcon;
            case "condition": return conditionIcon;
            case "driver": return driverIcon;
            case "fleet": return fleetIcon;
            case "jeepney": return jeepneyIcon;
            case "pressure": return pressureIcon;
            case "modernization": return modernizationIcon;
            default: return null;
        }
    }

    private GameObject GetChangeIcon(int change)
    {
        switch (change)
        {
            case 0: return positiveIcon;
            case 1: return negativeIcon;
            case 2: return unavailableIcon;
            default: return null;
        }
    }
}