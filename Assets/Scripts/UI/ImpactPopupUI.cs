using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ImpactPopupUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private RectTransform popupTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text messageText;

    [Header("Animation")]
    [SerializeField] private float displayDuration = 1.25f;
    [SerializeField] private float moveDistance = 60f;
    [SerializeField] private float fadeDuration = 0.35f;

    private readonly Queue<string> messageQueue = new();

    private Coroutine queueRoutine;

    private Vector2 originalPosition;

    private void Awake()
    {
        originalPosition =
            popupTransform.anchoredPosition;

        HideVisualImmediate();
    }

    public void Show(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        messageQueue.Enqueue(message);


        if (queueRoutine == null)
        {
            queueRoutine =
                StartCoroutine(ProcessQueue());
        }
    }

    private IEnumerator ProcessQueue()
    {
        while (messageQueue.Count > 0)
        {
            string message = messageQueue.Dequeue();

            yield return PlayPopup(message);
        }

        // Debug.Log("[ImpactPopup] Queue finished.");

        queueRoutine = null;

        HideVisualImmediate();
    }

    private IEnumerator PlayPopup(string message)
    {
        root.SetActive(true);

        messageText.text = message;

        popupTransform.anchoredPosition =
            originalPosition;

        canvasGroup.alpha = 1f;

        float elapsed = 0f;

        while (elapsed < displayDuration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(
                    elapsed / displayDuration
                );

            popupTransform.anchoredPosition =
                originalPosition +
                Vector2.up *
                (moveDistance * progress);

            float fadeProgress =
                Mathf.Clamp01(
                    (elapsed -
                     (displayDuration - fadeDuration))
                    / fadeDuration
                );

            canvasGroup.alpha =
                1f - fadeProgress;

            yield return null;
        }


        HideVisualImmediate();
    }

    private void HideVisualImmediate()
    {
        if (popupTransform != null)
        {
            popupTransform.anchoredPosition =
                originalPosition;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        if (root != null)
        {
            root.SetActive(false);
        }
    }

    public void HideImmediate()
    {
        if (queueRoutine != null)
        {
            StopCoroutine(queueRoutine);
            queueRoutine = null;
        }

        messageQueue.Clear();

        HideVisualImmediate();
    }
}