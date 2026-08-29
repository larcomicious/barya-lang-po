using UnityEngine;
using UnityEngine.UIElements;

public class PlanningState: IGameState
{
    private VisualTreeAsset uxmlAsset;
    private GameManager1 gameManager;
    private GameSessionData session;
    private VisualElement root;

    private VisualElement decisionView;
    private VisualElement confirmationView;

    private Button confirmPlanButton;
    private Button editPlanButton;
    private Button startWeekButton;

    private Label weekLabel;
    private Label capitalLabel;
    private TabView fleetTabs;

    // private Button confirmPlanButton;
    // private Button startWeekButton;

    // Summary
    private Label startingCapitalValue;
    private Label plannedExpensesValue;
    private Label remainingCapitalValue;

    public PlanningState(VisualTreeAsset asset) => uxmlAsset = asset;

    public void EnterState(GameManager1 manager)
    {
        Debug.Log("Entered Planning State");

        root = gameManager.GetUIRoot();
        session = gameManager.GetGameSession();
        root.dataSource = session;

        Debug.Log("data source binded");

        QueryUI();
        BindUI();
        LoadCurrentDecisions();
        UpdateSummary();
        // queryInputVisualElements();
    }

    public void ExitState()
    {
        Debug.Log("Exited Planning State");

        UnbindUI();

        root = null;
        session = null;
        gameManager = null;
    }

    public VisualTreeAsset GetUI()
    {
        return uxmlAsset;
    }

    public void UpdateState()
    {
    }

    private void QueryUI()
    {
        weekLabel = root.Q<Label>("week-label");
        capitalLabel = root.Q<Label>("capital-label");

        decisionView = root.Q<VisualElement>("planning-decision-view");
        confirmationView = root.Q<VisualElement>("planning-confirmation-view");

        confirmPlanButton = root.Q<Button>("confirm-plan-button");
        editPlanButton = root.Q<Button>("edit-plan-button");
        startWeekButton = root.Q<Button>("start-week-button");

        fleetTabs = root.Q<TabView>("fleet-tabs");


        startingCapitalValue = root.Q<Label>("starting-capital-value");
        plannedExpensesValue = root.Q<Label>("planned-expenses-value");
        remainingCapitalValue = root.Q<Label>("remaining-capital-value");
    } 

    private void BindUI()
    {
        confirmPlanButton.clicked += OnConfirmPlanClicked;
        editPlanButton.clicked += OnEditPlanClicked;
        startWeekButton.clicked += OnStartWeekClicked;

        BindJeepneyControls(0);
        BindJeepneyControls(1);
        BindJeepneyControls(2);
    }

    private void UnbindUI() 
    {
        confirmPlanButton.clicked -= OnConfirmPlanClicked;
        editPlanButton.clicked -= OnEditPlanClicked;
        startWeekButton.clicked -= OnStartWeekClicked;

        UnbindJeepneyControls(0);
        UnbindJeepneyControls(1);
        UnbindJeepneyControls(2);
    }

    // ---------------------------------------------------------
    // JEEPNEY DECISION BINDING
    // ---------------------------------------------------------

    private void BindJeepneyControls(int jeepneyIndex)
    {
        // VisualElement root = gameManager.GetUIRoot();

        // Driver Agreement
        Toggle pushCollections =
            root.Q<Toggle>($"agreement-push-collections-{jeepneyIndex + 1}");

        Toggle balanced =
            root.Q<Toggle>($"agreement-balanced-{jeepneyIndex + 1}");

        Toggle protectJeep =
            root.Q<Toggle>($"agreement-protect-jeep-{jeepneyIndex + 1}");

        // Maintenance
        Toggle minimal =
            root.Q<Toggle>($"maintenance-minimal-{jeepneyIndex + 1}");

        Toggle basic =
            root.Q<Toggle>($"maintenance-basic-{jeepneyIndex + 1}");

        Toggle standard =
            root.Q<Toggle>($"maintenance-standard-{jeepneyIndex + 1}");

        Toggle preventative =
            root.Q<Toggle>($"maintenance-preventative-{jeepneyIndex + 1}");

        if (pushCollections != null)
            pushCollections.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    SetDriverAgreement(jeepneyIndex, DriverAgreement.PushCollections);
            });

        if (balanced != null)
            balanced.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    SetDriverAgreement(jeepneyIndex, DriverAgreement.Balanced);
            });

        if (protectJeep != null)
            protectJeep.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    SetDriverAgreement(jeepneyIndex, DriverAgreement.ProtectJeep);
            });

        if (minimal != null)
            minimal.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    SetMaintenanceTier(jeepneyIndex, MaintenanceTier.Minimal);
            });

        if (basic != null)
            basic.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    SetMaintenanceTier(jeepneyIndex, MaintenanceTier.Basic);
            });

        if (standard != null)
            standard.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    SetMaintenanceTier(jeepneyIndex, MaintenanceTier.Standard);
            });

        if (preventative != null)
            preventative.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    SetMaintenanceTier(jeepneyIndex, MaintenanceTier.Preventative);
            });
    }

    private void UnbindJeepneyControls(int jeepneyIndex)
    {
        // We'll replace the anonymous callbacks above with named callbacks
        // once we finalize the control structure.
    }

    // ---------------------------------------------------------
    // DRIVER AGREEMENT
    // ---------------------------------------------------------

    private void SetDriverAgreement(int jeepneyIndex, DriverAgreement agreement)
    {
        if (!IsValidFleetIndex(jeepneyIndex))
            return;

        Jeepney jeepney = session.Fleet[jeepneyIndex];

        if (jeepney.AssignedDriver == null)
        {
            Debug.LogWarning(
                $"PlanningState: Jeepney {jeepneyIndex + 1} has no assigned driver.");
            return;
        }

        jeepney.AssignedDriver.Agreement = agreement;

        SetDriverAgreementUI(jeepneyIndex, agreement);

        UpdateSummary();

        Debug.Log(
            $"Jeepney {jeepneyIndex + 1}: " +
            $"Driver agreement set to {agreement}");
    }

    // ---------------------------------------------------------
    // MAINTENANCE
    // ---------------------------------------------------------

    private void SetMaintenanceTier(int jeepneyIndex, MaintenanceTier tier)
    {
        if (!IsValidFleetIndex(jeepneyIndex))
            return;

        Jeepney jeepney = session.Fleet[jeepneyIndex];

        jeepney.SetMaintenanceTier(tier);

        SetMaintenanceUI(jeepneyIndex, tier);

        UpdateSummary();

        Debug.Log(
            $"Jeepney {jeepneyIndex + 1}: " +
            $"Maintenance tier set to {tier}");
    }

    // ---------------------------------------------------------
    // LOAD EXISTING DECISIONS
    // ---------------------------------------------------------

    private void LoadCurrentDecisions()
    {
        for (int i = 0; i < session.Fleet.Count; i++)
        {
            Jeepney jeepney = session.Fleet[i];

            if (jeepney.AssignedDriver != null)
            {
                SetDriverAgreementUI(
                    i,
                    jeepney.AssignedDriver.Agreement);
            }

            SetMaintenanceUI(
                i,
                jeepney.MaintenanceTier);
        }
    }

    // ---------------------------------------------------------
    // DRIVER AGREEMENT UI
    // ---------------------------------------------------------

    private void SetDriverAgreementUI(
        int jeepneyIndex,
        DriverAgreement agreement)
    {
        VisualElement root = gameManager.GetUIRoot();

        Toggle push =
            root.Q<Toggle>(
                $"agreement-push-collections-{jeepneyIndex + 1}");

        Toggle balanced =
            root.Q<Toggle>(
                $"agreement-balanced-{jeepneyIndex + 1}");

        Toggle protect =
            root.Q<Toggle>(
                $"agreement-protect-jeep-{jeepneyIndex + 1}");

        if (push != null)
            push.SetValueWithoutNotify(
                agreement == DriverAgreement.PushCollections);

        if (balanced != null)
            balanced.SetValueWithoutNotify(
                agreement == DriverAgreement.Balanced);

        if (protect != null)
            protect.SetValueWithoutNotify(
                agreement == DriverAgreement.ProtectJeep);
    }

    // ---------------------------------------------------------
    // MAINTENANCE UI
    // ---------------------------------------------------------

    private void SetMaintenanceUI(
        int jeepneyIndex,
        MaintenanceTier tier)
    {
        VisualElement root = gameManager.GetUIRoot();

        Toggle minimal =
            root.Q<Toggle>(
                $"maintenance-minimal-{jeepneyIndex + 1}");

        Toggle basic =
            root.Q<Toggle>(
                $"maintenance-basic-{jeepneyIndex + 1}");

        Toggle standard =
            root.Q<Toggle>(
                $"maintenance-standard-{jeepneyIndex + 1}");

        Toggle preventative =
            root.Q<Toggle>(
                $"maintenance-preventative-{jeepneyIndex + 1}");

        if (minimal != null)
            minimal.SetValueWithoutNotify(
                tier == MaintenanceTier.Minimal);

        if (basic != null)
            basic.SetValueWithoutNotify(
                tier == MaintenanceTier.Basic);

        if (standard != null)
            standard.SetValueWithoutNotify(
                tier == MaintenanceTier.Standard);

        if (preventative != null)
            preventative.SetValueWithoutNotify(
                tier == MaintenanceTier.Preventative);
    }

    // ---------------------------------------------------------
    // SUMMARY
    // ---------------------------------------------------------

    private void UpdateSummary()
    {
        if (session == null)
            return;

        int totalMaintenance = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            totalMaintenance += jeepney.MaintenanceCost;
        }

        int remainingCapital =
            session.Capital - totalMaintenance;

        if (startingCapitalValue != null)
        {
            startingCapitalValue.text =
                $"₱{session.Capital:N0}";
        }

        if (plannedExpensesValue != null)
        {
            plannedExpensesValue.text =
                $"₱{totalMaintenance:N0}";
        }

        if (remainingCapitalValue != null)
        {
            remainingCapitalValue.text =
                $"₱{remainingCapital:N0}";
        }

        if (remainingCapital < 0)
        {
            remainingCapitalValue.style.color =
                new StyleColor(Color.red);
        }
        else
        {
            remainingCapitalValue.style.color =
                new StyleColor(new Color32(74, 58, 46, 255));
        }
    }

    // ---------------------------------------------------------
    // BUTTONS
    // ---------------------------------------------------------

    private void OnConfirmPlanClicked()
    {
        UpdateSummary();

        decisionView.style.display = DisplayStyle.None;
        confirmationView.style.display = DisplayStyle.Flex;
    }

    private void OnEditPlanClicked()
    {
        decisionView.style.display = DisplayStyle.Flex;
        confirmationView.style.display = DisplayStyle.None;
    }

    private void OnStartWeekClicked()
    {
        if (!CanStartWeek())
            return;

        Debug.Log("Weekly plan confirmed.");

        gameManager.SwitchState(
            gameManager.SimulationState);
    }
    // ---------------------------------------------------------
    // VALIDATION
    // ---------------------------------------------------------

    private bool CanStartWeek()
    {
        if (session == null)
        {
            Debug.LogError(
                "PlanningState: No GameSessionData available.");

            return false;
        }

        if (session.Fleet == null ||
            session.Fleet.Count == 0)
        {
            Debug.LogError(
                "PlanningState: Fleet is empty.");

            return false;
        }

        int totalMaintenance = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            totalMaintenance += jeepney.MaintenanceCost;

            if (jeepney.AssignedDriver == null)
            {
                Debug.LogWarning(
                    $"{jeepney.Name} has no assigned driver.");

                return false;
            }
        }

        if (totalMaintenance > session.Capital)
        {
            Debug.LogWarning(
                "Not enough capital to afford the selected " +
                "maintenance plans.");

            return false;
        }

        return true;
    }

    // ---------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------

    private bool IsValidFleetIndex(int index)
    {
        return session != null &&
               session.Fleet != null &&
               index >= 0 &&
               index < session.Fleet.Count;
    }
}
