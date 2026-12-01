using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SimulationUI : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private TMP_Text weekText;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text capitalText;

    [Header("Fleet")]
    [SerializeField] private Transform fleetContainer;
    [SerializeField] private SimulationJeepCard jeepCardPrefab;
    [SerializeField] private SimulationJeepneyProfileUI jeepneyProfileUI;

    [Header("Operating Clock")]
    [SerializeField] private TMP_Text timerText;
    [Tooltip("Optional text label showing operating hours and real-time day length.")]
    [SerializeField] private TMP_Text clockRateText;
    [SerializeField] private Slider dayProgressBar;

    [Header("Terminal")]
    [SerializeField] private TMP_Text terminalFeedText;
    [SerializeField] private ScrollRect terminalScroll;

    [SerializeField] private GameObject terminalPanel;
    [SerializeField] private Button terminalToggleButton;

    [Header("Event Notification")]
    [SerializeField] private GameObject eventNotification;

    [SerializeField] private Transform eventNotificationContainer;

    [Header("Event Panel")]
    [SerializeField] private GameObject eventPanel;
    [SerializeField] private TMP_Text eventTitleText;
    [SerializeField] private TMP_Text eventDescriptionText;
    [SerializeField] private TMP_Text eventTargetText;
    [SerializeField] private Transform choiceContainer;
    [SerializeField] private Button closeEventPanelButton;

    [Header("Event Choice")]
    [SerializeField] private EventChoiceButtonUI eventChoicePrefab;

    [Header("Footer")]
    [SerializeField] private TMP_Text dailyIncomeText;
    [SerializeField] private ImpactPopupUI impactPopupUI;

    [SerializeField] private SimulationEventQueue eventQueue;
    public SimulationEventQueue EventQueue => eventQueue;
    private SimulationState simulationState;
    private GameSessionData session;

    private readonly List<SimulationJeepCard> fleetRows = new();

    private readonly Dictionary<GameEvent, GameObject> eventNotificationInstances = new();
    private readonly List<EventChoiceButtonUI> choiceButtons = new();

    [Header("Simulation Speed")]
    [SerializeField] private Button speedButton;
    [SerializeField] private TMP_Text speedButtonText;

    [Header("Simulation Controls")]
    [SerializeField] private Button pauseResumeButton;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Sprite[] pauseResumeSprites;
    private int pauseResumeSpriteIndex = 0;

    [Header("Week Complete")]
    [SerializeField] private GameObject weekCompletePanel;
    [SerializeField] private TMP_Text weekCompleteTitleText;
    [SerializeField] private Button continueToSettlementButton;

    public void Initialize(SimulationState state, GameSessionData gameSession)
    {
        simulationState = state;
        session = gameSession;

        // Reset the week-end overlay for the new simulation.
        if (weekCompletePanel != null)
        {
            weekCompletePanel.SetActive(false);
        }

        if (continueToSettlementButton != null)
        {
            continueToSettlementButton.onClick.RemoveListener(OnContinueToSettlementClicked);

            continueToSettlementButton.onClick.AddListener(OnContinueToSettlementClicked);

            continueToSettlementButton.interactable = true;
        }

        if (speedButton != null)
        {
            speedButton.interactable = true;
        }

        if (speedButton != null)
        {
            speedButton.onClick.RemoveListener(OnSpeedButtonClicked);
            speedButton.onClick.AddListener(OnSpeedButtonClicked);
        }

        RefreshSpeedControl(simulationState.SimulationSpeed);

        if (pauseResumeButton != null)
        {
            pauseResumeButton.onClick.RemoveListener(OnPauseButtonClicked);
            pauseResumeButton.onClick.AddListener(OnPauseButtonClicked);
            pauseResumeButton.interactable = true;
        }

        RefreshPauseControl(false);

        ClearEventNotifications();

        eventNotification.SetActive(false);
        eventPanel.SetActive(false);

        if (closeEventPanelButton != null)
        {
            closeEventPanelButton.onClick.RemoveListener(OnCloseEventPanelClicked);
            closeEventPanelButton.onClick.AddListener(OnCloseEventPanelClicked);
        }

        BuildJeepCards();

        if (jeepneyProfileUI != null)
            jeepneyProfileUI.Initialize();

        if (terminalToggleButton != null)
        {
            terminalToggleButton.onClick.RemoveListener(ToggleTerminal);
            terminalToggleButton.onClick.AddListener(ToggleTerminal);
        }

        terminalFeedText.text = "";

        Refresh();
    }

    public void Refresh()
    {
        if (simulationState == null || session == null)
            return;

        weekText.text = $"WEEK {session.CurrentWeek}";

        dayText.text = simulationState.CurrentWeekdayName;

        capitalText.text = $"₱{session.Capital:N0}";

        // dailyIncomeText.text = $"INCOME ₱{simulationState.WeeklyIncome:N0}";
        if (jeepneyProfileUI != null)
            jeepneyProfileUI.Refresh();

        RefreshFleetRows();
    }

    public void RefreshTimer(float remaining, float total, float simulationSpeed)
    {
        if (total <= 0f)
            return;

        float progress = 1f - (remaining / total);

        timerText.text = OperatingCalendar.FormatClockTime(progress, simulationSpeed);

        if (clockRateText != null)
        {
            float realTimePerDay = total / Mathf.Max(0.01f, simulationSpeed);
            clockRateText.text = $"5 AM–10 PM · 1 DAY = {realTimePerDay:0.#}s";
        }

        dayProgressBar.value = Mathf.Clamp01(progress);
    }

    // public void RefreshDispatchProgress(float progress)
    // {
    //     progress = Mathf.Clamp01(progress);

    //     foreach (SimulationFleetRowUI row in fleetRows)
    //     {
    //         row.SetProgress(progress);
    //     }
    // }

    public void AddTerminalMessage(string message)
    {
        if (terminalFeedText == null)
            return;

        terminalFeedText.text += $"{message}\n";

        Canvas.ForceUpdateCanvases();

        if (terminalScroll != null)
        {
            terminalScroll.verticalNormalizedPosition = 0f;
        }
    }

    public void ShowEventNotification(GameEvent gameEvent)
    {
        if (gameEvent == null || eventNotification == null)
            return;

        if (eventNotificationInstances.ContainsKey(gameEvent))
            return;

        Transform container = eventNotificationContainer != null
            ? eventNotificationContainer
            : eventNotification.transform.parent;

        if (container == null)
        {
            Debug.LogError("[SimulationUI] Event notification has no container.");

            return;
        }

        GameObject notification = Instantiate(eventNotification, container);

        notification.name = $"EventNotification_{gameEvent.Id}";
        notification.SetActive(true);

        EventNotificationUI notificationUI = notification.GetComponent<EventNotificationUI>();
        Button notificationButton = notification.GetComponentInChildren<Button>(true);

        if (notificationUI == null || notificationButton == null)
        {
            Debug.LogError(
                "[SimulationUI] Notification requires an EventNotificationUI " +
                "component and a Button."
            );

            Destroy(notification);
            return;
        }

        notificationUI.Initialize(gameEvent);

        notificationButton.onClick.RemoveAllListeners();

        notificationButton.onClick.AddListener(() =>
        {
            simulationState.OpenEvent(gameEvent);
        });

        eventNotificationInstances.Add(gameEvent, notification);
    }

    public void RemoveEventNotification(GameEvent gameEvent)
    {
        if (gameEvent == null)
            return;

        if (!eventNotificationInstances.TryGetValue(gameEvent, out GameObject notification))
            return;

        if (notification != null)
            Destroy(notification);

        eventNotificationInstances.Remove(gameEvent);
    }

    public void RefreshEventNotifications()
    {
        foreach (GameObject notification in eventNotificationInstances.Values)
        {
            if (notification == null)
                continue;

            EventNotificationUI notificationUI = notification.GetComponent<EventNotificationUI>();

            if (notificationUI != null)
                notificationUI.Refresh();
        }
    }

    private void ClearEventNotifications()
    {
        foreach (GameObject notification in eventNotificationInstances.Values)
        {
            if (notification != null)
                Destroy(notification);
        }

        eventNotificationInstances.Clear();
    }

    public void OpenEventPanel(GameEvent gameEvent)
    {
        eventPanel.SetActive(true);

        eventTitleText.text = gameEvent.Title;
        eventDescriptionText.text = gameEvent.Description;

        if (gameEvent.TargetJeepney != null)
        {
            string driverName =
                gameEvent.TargetJeepney.AssignedDriver != null
                    ? gameEvent.TargetJeepney.AssignedDriver.Name
                    : "No assigned driver";

            eventTargetText.text = $"{gameEvent.TargetJeepney.Name} - {driverName}";
        }
        else
            eventTargetText.text = "";

        ClearChoiceButtons();

        for (int i = 0; i < gameEvent.Choices.Count; i++)
        {
            int index = i;

            EventChoiceButtonUI button = Instantiate(eventChoicePrefab, choiceContainer);

            button.Initialize(gameEvent.Choices[i], () =>
            {
                simulationState.ResolveEvent(gameEvent, index);
            });

            choiceButtons.Add(button);
        }
    }

    public void CloseEventPanel()
    {
        ClearChoiceButtons();

        eventPanel.SetActive(false);
    }

    private void ToggleTerminal()
    {
        if (terminalPanel == null)
            return;

        bool shouldShow = !terminalPanel.activeSelf;

        terminalPanel.SetActive(shouldShow);

        if (shouldShow)
        {
            Canvas.ForceUpdateCanvases();

            if (terminalScroll != null)
                terminalScroll.verticalNormalizedPosition = 0f;
        }

    }

    private void OnCloseEventPanelClicked()
    {
        if (simulationState == null)
            return;

        simulationState.CloseSelectedEvent();
    }

    public void ShowWeekComplete(int weekNumber)
    {
        if (weekCompleteTitleText != null)
            weekCompleteTitleText.text = $"WEEK {weekNumber} COMPLETE";

        if (speedButton != null)
            speedButton.interactable = false;

        if (weekCompletePanel != null)
            weekCompletePanel.SetActive(true);

        if (pauseResumeButton != null)
            pauseResumeButton.interactable = false;
    }

    private void OnContinueToSettlementClicked()
    {
        if (simulationState == null)
            return;

        simulationState.ContinueToSettlement();
    }

    private void BuildJeepCards()
    {
        ClearFleetRows();

        foreach (Jeepney jeepney in session.Fleet)
        {
            SimulationJeepCard card = Instantiate(jeepCardPrefab, fleetContainer);

            card.Initialize(jeepney, () =>
            {
                OpenJeepneyProfile(jeepney);
            });

            fleetRows.Add(card);
        }
    }
    private void RefreshFleetRows()
    {
        for (int i = 0; i < session.Fleet.Count && i < fleetRows.Count; i++)
        {
            fleetRows[i].Refresh(
                session.Fleet[i]
            );
        }
    }

    private void ClearFleetRows()
    {
        foreach (Transform child
                 in fleetContainer)
        {
            Destroy(child.gameObject);
        }

        fleetRows.Clear();
    }

    private void OpenJeepneyProfile(Jeepney jeepney)
    {
        if (jeepneyProfileUI == null || jeepney == null)
            return;

        jeepneyProfileUI.Show(jeepney);
    }

    private void ClearChoiceButtons()
    {
        foreach (EventChoiceButtonUI button
                 in choiceButtons)
        {
            if (button != null)
                Destroy(button.gameObject);
        }

        choiceButtons.Clear();
    }

    public void Cleanup()
    {
        ClearFleetRows();
        ClearChoiceButtons();

        if (speedButton != null)
            speedButton.onClick.RemoveListener(OnSpeedButtonClicked);

        if (pauseResumeButton != null)
            pauseResumeButton.onClick.RemoveListener(OnPauseButtonClicked);

        if (continueToSettlementButton != null)
            continueToSettlementButton.onClick.RemoveListener(OnContinueToSettlementClicked);

        ClearEventNotifications();

        if (closeEventPanelButton != null)
            closeEventPanelButton.onClick.RemoveListener(OnCloseEventPanelClicked);

        if (terminalToggleButton != null)
            terminalToggleButton.onClick.RemoveListener(ToggleTerminal);
        
        if (jeepneyProfileUI != null)
        {
            jeepneyProfileUI.Hide();
            jeepneyProfileUI.Cleanup();
        }

        simulationState = null;
        session = null;
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void ShowImpact(string message, string resource = null, int change = 0)
    {
        impactPopupUI.Show(message, resource, change);
    }

    public void HideImpactPopup()
    {
        impactPopupUI.HideImmediate();
    }

    private void OnSpeedButtonClicked()
    {
        if (simulationState == null)
            return;

        simulationState.CycleSimulationSpeed();
        impactPopupUI.SetAnimationSpeed(simulationState.SimulationSpeed);
    }

    public void RefreshSpeedControl(float speed)
    {
        if (speedButtonText == null)
            return;

        speedButtonText.text = $"{speed:0.#}x";
    }

    private void OnPauseButtonClicked()
    {
        if (simulationState == null)
            return;

        pauseResumeSpriteIndex++;

        if (pauseResumeSpriteIndex >= 2)
            pauseResumeSpriteIndex = 0;

        simulationState.ToggleSimulationPause();
        HandlePausePanel();
    }

    public void RefreshPauseControl(bool manuallyPaused)
    {
        if (pauseResumeButton == null)
            return;

        pauseResumeButton.image.sprite = pauseResumeSprites[pauseResumeSpriteIndex];
    }

    private void HandlePausePanel()
    {
        if (pausePanel.activeSelf)
            pausePanel.SetActive(false);
        else
            pausePanel.SetActive(true);
    }
}