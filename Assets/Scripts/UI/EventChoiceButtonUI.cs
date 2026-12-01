using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;
using UnityEngine.EventSystems;

public class EventChoiceButtonUI :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    [Header("Choice Information")]
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text choiceText;
    [SerializeField] private TMP_Text handlingTimeText;

    [Header("Consequence Indicators")]
    [SerializeField] private Transform consequenceIconContainer;
    [SerializeField] private EventChoiceConsequenceIconUI consequenceIconPrefab;

    [Header("Tooltip")]
    [SerializeField] private GameObject tooltipPanel;
    [SerializeField] private TMP_Text tooltipText;
    [SerializeField] private CanvasGroup tooltipCanvasGroup;
    [SerializeField] private float tooltipDelay = 1.5f;

    private string currentSummary;
    private Coroutine tooltipCoroutine;
    private bool isPointerOver;

    private readonly List<EventChoiceConsequenceIconUI> spawnedIcons =
        new List<EventChoiceConsequenceIconUI>();

    private readonly HashSet<string> displayedIndicators =
        new HashSet<string>();

    private UnityAction currentCallback;

    private void Awake()
    {
        HideTooltip();
    }

    public void Initialize(EventChoice choice, UnityAction callback)
    {
        if (choice == null)
            return;

        currentCallback = callback;

        choiceText.text = choice.Text;

        // Summary is reserved for the tooltip.
        currentSummary = choice.Summary;

        HideTooltip();

        // Handling time: compact representation, without a label.
        if (handlingTimeText != null)
        {
            bool hasHandlingTime = choice.HandlingTimeMinutes > 0;

            handlingTimeText.gameObject.SetActive(hasHandlingTime);

            if (hasHandlingTime)
                handlingTimeText.text = $"{choice.HandlingTimeMinutes}m";
        }

        BuildConsequenceIndicators(choice.Consequences);

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(HandleButtonClicked);
    }

    private void HandleButtonClicked()
    {
        HideTooltip();
        currentCallback?.Invoke();
    }

    // --------------------------------------------------
    // TOOLTIP
    // --------------------------------------------------

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerOver = true;

        // Choices without summaries have no tooltip.
        if (string.IsNullOrWhiteSpace(currentSummary))
            return;

        HideTooltip();

        isPointerOver = true;
        tooltipCoroutine = StartCoroutine(ShowTooltipAfterDelay());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerOver = false;
        HideTooltip();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        HideTooltip();
    }

    private IEnumerator ShowTooltipAfterDelay()
    {
        yield return new WaitForSecondsRealtime(tooltipDelay);

        tooltipCoroutine = null;

        if (!isPointerOver ||
            string.IsNullOrWhiteSpace(currentSummary))
        {
            yield break;
        }

        tooltipText.text = currentSummary;
        tooltipPanel.SetActive(true);

        if (tooltipCanvasGroup != null)
        {
            tooltipCanvasGroup.alpha = 1f;
            tooltipCanvasGroup.interactable = false;
            tooltipCanvasGroup.blocksRaycasts = false;
        }
    }

    private void HideTooltip()
    {
        if (tooltipCoroutine != null)
        {
            StopCoroutine(tooltipCoroutine);
            tooltipCoroutine = null;
        }

        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    // --------------------------------------------------
    // CONSEQUENCE INDICATORS
    // --------------------------------------------------

    private void BuildConsequenceIndicators(
        List<EventConsequence> consequences)
    {
        ClearConsequenceIndicators();
        displayedIndicators.Clear();

        if (consequences == null)
            return;

        foreach (EventConsequence consequence in consequences)
        {
            if (consequence == null)
                continue;

            // Financial
            AddEffect(
                ChoiceConsequenceResource.Capital,
                consequence.CapitalChange,
                true
            );

            // Driver trust
            AddEffect(
                ChoiceConsequenceResource.Trust,
                consequence.TrustChange,
                true
            );

            // Fleet-wide trust
            AddEffect(
                ChoiceConsequenceResource.Trust,
                consequence.FleetDriverTrustChange,
                true
            );

            // Fatigue: reducing fatigue is beneficial.
            AddEffect(
                ChoiceConsequenceResource.Fatigue,
                consequence.FatigueChange,
                false
            );

            // Vehicle condition
            AddEffect(
                ChoiceConsequenceResource.Condition,
                consequence.ConditionChange,
                true
            );

            // Regulatory pressure: reducing pressure is beneficial.
            AddEffect(
                ChoiceConsequenceResource.Pressure,
                consequence.RegulatoryPressureChange,
                false
            );

            // Modernization readiness
            AddEffect(
                ChoiceConsequenceResource.Modernization,
                consequence.ModernizationReadinessChange,
                true
            );

            // Temporary vehicle unavailability
            if (consequence.TemporaryUnavailableDays > 0)
            {
                AddIndicator(
                    ChoiceConsequenceResource.Jeepney,
                    ChoiceConsequenceChange.Unavailable
                );
            }

            // Permanent vehicle loss
            if (consequence.PermanentlyLoseVehicle)
            {
                AddIndicator(
                    ChoiceConsequenceResource.Jeepney,
                    ChoiceConsequenceChange.Unavailable
                );
            }

            // Driver resignation
            if (consequence.DriverResigns)
            {
                AddIndicator(
                    ChoiceConsequenceResource.Driver,
                    ChoiceConsequenceChange.Unavailable
                );

                // Driver resignation also makes the vehicle unavailable
                // in the current simulation consequence implementation.
                AddIndicator(
                    ChoiceConsequenceResource.Jeepney,
                    ChoiceConsequenceChange.Unavailable
                );
            }

            // Fleet-wide suspension
            if (consequence.FleetSuspensionDays > 0)
            {
                AddIndicator(
                    ChoiceConsequenceResource.Fleet,
                    ChoiceConsequenceChange.Unavailable
                );
            }
        }
    }

    private void AddEffect(
        ChoiceConsequenceResource resource,
        int value,
        bool increasingIsPositive)
    {
        if (value == 0)
            return;

        bool isPositive = increasingIsPositive
            ? value > 0
            : value < 0;

        ChoiceConsequenceChange change = isPositive
            ? ChoiceConsequenceChange.Positive
            : ChoiceConsequenceChange.Negative;

        AddIndicator(resource, change);
    }

    private void AddIndicator(
        ChoiceConsequenceResource resource,
        ChoiceConsequenceChange change)
    {
        // Avoid displaying identical indicators multiple times.
        // For example, several trust changes still show one trust icon.
        string key = $"{resource}_{change}";

        if (!displayedIndicators.Add(key))
            return;

        if (consequenceIconPrefab == null ||
            consequenceIconContainer == null)
        {
            Debug.LogWarning(
                "[EventChoiceButtonUI] Consequence icon prefab or container missing."
            );

            return;
        }

        EventChoiceConsequenceIconUI icon =
            Instantiate(
                consequenceIconPrefab,
                consequenceIconContainer
            );

        icon.Initialize(resource, change);

        spawnedIcons.Add(icon);
    }

    private void ClearConsequenceIndicators()
    {
        foreach (EventChoiceConsequenceIconUI icon in spawnedIcons)
        {
            if (icon != null)
                Destroy(icon.gameObject);
        }

        spawnedIcons.Clear();
    }

    private void OnDisable()
    {
        isPointerOver = false;
        HideTooltip();
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(HandleButtonClicked);

        ClearConsequenceIndicators();
    }
}