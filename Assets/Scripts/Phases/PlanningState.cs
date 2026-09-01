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

    // private Label weekLabel;
    // private Label capitalLabel;
    // private TabView fleetTabs;

    private ToggleButtonGroup[] driverAgreementGroups = new ToggleButtonGroup[3];
    private ToggleButtonGroup[] maintenanceGroups = new ToggleButtonGroup[3];

    // Summary
    private Label startingCapitalValue;
    private Label plannedExpensesValue;
    private Label remainingCapitalValue;

    private Label[] summaryJeepneyNames = new Label[3];
    private Label[] summaryDrivers = new Label[3];
    private Label[] summaryAgreements = new Label[3];
    private Label[] summaryMaintenance = new Label[3];
    private Label[] summaryMaintenanceCosts = new Label[3];

    public PlanningState(VisualTreeAsset asset) => uxmlAsset = asset;

    public void EnterState(GameManager1 manager)
    {
        Debug.Log("Entered Planning State");

        gameManager = manager;
        session = gameManager.GetGameSession();

        root = gameManager.GetUIRoot();
        root.dataSource = session;

        Debug.Log("data source binded");

        QueryUI();
        BindUI();
        LoadCurrentDecisions();

        ShowDecisionView();
        UpdateSummary();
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
        // weekLabel = root.Q<Label>("week-label");
        // capitalLabel = root.Q<Label>("capital-label");

        decisionView = root.Q<VisualElement>("planning-decision-view");
        confirmationView = root.Q<VisualElement>("planning-confirmation-view");

        confirmPlanButton = root.Q<Button>("confirm-plan-button");
        editPlanButton = root.Q<Button>("edit-plan-button");
        startWeekButton = root.Q<Button>("start-week-button");

        // fleetTabs = root.Q<TabView>("fleet-tabs");

        startingCapitalValue = root.Q<Label>("starting-capital-value");
        plannedExpensesValue = root.Q<Label>("planned-expenses-value");
        remainingCapitalValue = root.Q<Label>("remaining-capital-value");

        for (int i = 0; i < 3; i++)
        {
            int displayIndex = i + 1;

            driverAgreementGroups[i] =
                root.Q<ToggleButtonGroup>(
                    $"driver-agreement-options-{displayIndex}");

            maintenanceGroups[i] =
                root.Q<ToggleButtonGroup>(
                    $"maintenance-options-{displayIndex}");
        }

        for (int i = 0; i < 3; i++)
        {
            int displayIndex = i + 1;

            summaryJeepneyNames[i] = root.Q<Label>($"summary-jeepney-name-{displayIndex}");

            summaryDrivers[i] = root.Q<Label>($"summary-driver-{displayIndex}");

            summaryAgreements[i] = root.Q<Label>($"summary-agreement-{displayIndex}");

            summaryMaintenance[i] = root.Q<Label>($"summary-maintenance-{displayIndex}");

            summaryMaintenanceCosts[i] = root.Q<Label>($"summary-maintenance-cost-{displayIndex}");
        }
    } 

    private void BindUI()
    {
        confirmPlanButton.clicked += OnConfirmPlanClicked;
        editPlanButton.clicked += OnEditPlanClicked;
        startWeekButton.clicked += OnStartWeekClicked;

        for (int i = 0; i < 3; i++)
        {
            if (driverAgreementGroups[i] != null)
            {
                driverAgreementGroups[i].RegisterValueChangedCallback(OnDriverAgreementChanged); // registers callback when value changes
            }

            if (maintenanceGroups[i] != null)
            {
                maintenanceGroups[i].RegisterValueChangedCallback(OnMaintenanceChanged);
            }
        }
    }

    private void UnbindUI() 
    {
        confirmPlanButton.clicked -= OnConfirmPlanClicked;
        editPlanButton.clicked -= OnEditPlanClicked;
        startWeekButton.clicked -= OnStartWeekClicked;

        for (int i = 0; i < 3; i++)
        {
            if (driverAgreementGroups[i] != null)
            {
                driverAgreementGroups[i].UnregisterValueChangedCallback(OnDriverAgreementChanged);
            }

            if (maintenanceGroups[i] != null)
            {
                maintenanceGroups[i].UnregisterValueChangedCallback(OnMaintenanceChanged);
            }
        }
    }

    private void OnDriverAgreementChanged(ChangeEvent<ToggleButtonGroupState> evt)
    {
        ToggleButtonGroup group = evt.currentTarget as ToggleButtonGroup;

        if (group == null)
            return;

        int jeepneyIndex = System.Array.IndexOf(driverAgreementGroups, group);

        if (!IsValidFleetIndex(jeepneyIndex))
            return;

        int selectedIndex = -1;
        string value = group.value.ToString();
        selectedIndex = value.IndexOf('1');

        if (selectedIndex < 0)
            return;

        DriverAgreement agreement;

        switch (selectedIndex)
        {
            case 0:
                agreement = DriverAgreement.ProtectJeep; // 100
                break;

            case 1:
                agreement = DriverAgreement.Balanced; // 010
                break;

            case 2:
                agreement = DriverAgreement.PushCollections; // 001
                break;

            default:
                Debug.LogError(
                    $"Unknown driver agreement option: {selectedIndex}");
                return;
        }

        SetDriverAgreement(jeepneyIndex, agreement);
    }

    private void OnMaintenanceChanged(ChangeEvent<ToggleButtonGroupState> evt)
    {
        ToggleButtonGroup group = evt.currentTarget as ToggleButtonGroup;

        if (group == null)
            return;

        int jeepneyIndex =System.Array.IndexOf(maintenanceGroups, group);

        if (!IsValidFleetIndex(jeepneyIndex))
            return;

        int selectedIndex = -1;
        string value = group.value.ToString();
        selectedIndex = value.IndexOf('1');

        if (selectedIndex < 0)
            return;
    
        MaintenanceTier tier;

        switch (selectedIndex)
        {
            case 0:
                tier = MaintenanceTier.Preventative;
                break;

            case 1:
                tier = MaintenanceTier.Standard;
                break;

            case 2:
                tier = MaintenanceTier.Basic;
                break;

            case 3:
                tier = MaintenanceTier.Minimal;
                break;

            default:
                Debug.LogError(
                    $"Unknown maintenance option: {selectedIndex}");
                return;
        }

        SetMaintenanceTier(jeepneyIndex, tier);
    }

    private void ShowDecisionView()
    {
        decisionView.style.display = DisplayStyle.Flex;
        confirmationView.style.display = DisplayStyle.None;
    }

    private void ShowConfirmationView()
    {
        decisionView.style.display = DisplayStyle.None;
        confirmationView.style.display = DisplayStyle.Flex;
    }


    private void SetDriverAgreement(int jeepneyIndex, DriverAgreement agreement)
    {
        if (!IsValidFleetIndex(jeepneyIndex))
            return;

        Jeepney jeepney = session.Fleet[jeepneyIndex];

        if (jeepney.AssignedDriver == null)
        {
            Debug.LogWarning($"PlanningState: Jeepney {jeepneyIndex + 1} has no assigned driver.");
            return;
        }

        jeepney.AssignedDriver.Agreement = agreement;

        SetDriverAgreementUI(jeepneyIndex, agreement);

        UpdateSummary();

        Debug.Log($"Jeepney {jeepneyIndex + 1}: " + $"Driver agreement set to {agreement}");
    }


    private void SetMaintenanceTier(int jeepneyIndex, MaintenanceTier tier)
    {
        if (!IsValidFleetIndex(jeepneyIndex))
            return;

        Jeepney jeepney = session.Fleet[jeepneyIndex];

        jeepney.SetMaintenanceTier(tier);

        SetMaintenanceUI(jeepneyIndex, tier);

        UpdateSummary();

        Debug.Log($"Jeepney {jeepneyIndex + 1}: " + $"Maintenance tier set to {tier}");
    }


    private void LoadCurrentDecisions()
    {
        for (int i = 0; i < session.Fleet.Count; i++)
        {
            Jeepney jeepney = session.Fleet[i];

            if (jeepney.AssignedDriver != null)
            {
                SetDriverAgreementUI(i, jeepney.AssignedDriver.Agreement);
            }

            SetMaintenanceUI(i, jeepney.MaintenanceTier);
        }
    }

    private void SetDriverAgreementUI(int jeepneyIndex, DriverAgreement agreement)
    {
        if (!IsValidFleetIndex(jeepneyIndex))
            return;

        ToggleButtonGroup group = driverAgreementGroups[jeepneyIndex];

        if (group == null)
            return;

        int selectedIndex = agreement switch // switch cases are so cool lol
        {
            DriverAgreement.PushCollections => 0,
            DriverAgreement.Balanced => 1,
            DriverAgreement.ProtectJeep => 2,
            _ => 1
        };

        group.SetValueWithoutNotify(ToggleButtonGroupState.CreateFromOptions(CreateSelection(3, selectedIndex)));
    }

    private void SetMaintenanceUI(int jeepneyIndex, MaintenanceTier tier)
    {
        if (!IsValidFleetIndex(jeepneyIndex))
            return;

        ToggleButtonGroup group = maintenanceGroups[jeepneyIndex];

        if (group == null)
            return;

        int selectedIndex = tier switch
        {
            MaintenanceTier.Minimal => 0,
            MaintenanceTier.Basic => 1,
            MaintenanceTier.Standard => 2,
            MaintenanceTier.Preventative => 3,
            _ => 2
        };

        group.SetValueWithoutNotify(ToggleButtonGroupState.CreateFromOptions(CreateSelection(4, selectedIndex)));
    }


    private void UpdateSummary()
    {
        if (session == null)
            return;

        int totalMaintenance = 0;

        for (int i = 0; i < session.Fleet.Count && i < 3; i++)
        {
            Jeepney jeepney = session.Fleet[i];

            totalMaintenance += jeepney.MaintenanceCost;

            if (summaryJeepneyNames[i] != null)
            {
                summaryJeepneyNames[i].text = jeepney.Name;
            }

            if (summaryDrivers[i] != null)
            {
                string driverName = jeepney.AssignedDriver != null ? jeepney.AssignedDriver.Name : "Unassigned";

                summaryDrivers[i].text = $"Driver: {driverName}";
            }

            if (summaryAgreements[i] != null)
            {
                string agreement = jeepney.AssignedDriver != null ? GetDriverAgreementName(jeepney.AssignedDriver.Agreement) : "N/A";

                summaryAgreements[i].text = $"Agreement: {agreement}";
            }

            if (summaryMaintenance[i] != null)
            {
                summaryMaintenance[i].text = $"Maintenance: {jeepney.GetMaintenanceTierName()}";
            }

            if (summaryMaintenanceCosts[i] != null)
            {
                summaryMaintenanceCosts[i].text = $"₱{jeepney.MaintenanceCost:N0}";
            }
        }
        

        int remainingCapital = session.Capital - totalMaintenance;

        if (startingCapitalValue != null)
        {
            startingCapitalValue.text = $"₱{session.Capital:N0}";
        }

        if (plannedExpensesValue != null)
        {
            plannedExpensesValue.text = $"₱{totalMaintenance:N0}";
        }

        if (remainingCapitalValue != null)
        {
            remainingCapitalValue.text = $"₱{remainingCapital:N0}";
        }

        if (remainingCapital < 0)
        {
            remainingCapitalValue.style.color = new StyleColor(Color.red);
        }
        else
        {
            remainingCapitalValue.style.color = new StyleColor(new Color32(74, 58, 46, 255));
        }
    }

    private string GetDriverAgreementName(DriverAgreement agreement)
    {
        return agreement switch
        {
            DriverAgreement.PushCollections =>
                "Push Collections",

            DriverAgreement.Balanced =>
                "Balanced",

            DriverAgreement.ProtectJeep =>
                "Protect Jeep",

            _ => "Unknown"
        };
    }

    // ---------------------------------------------------------
    // BUTTONS
    // ---------------------------------------------------------

    private void OnConfirmPlanClicked()
    {
        UpdateSummary();
        ShowConfirmationView();
    }

    private void OnEditPlanClicked()
    {
        ShowDecisionView();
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

    private System.Collections.Generic.List<bool> CreateSelection(int optionCount,int selectedIndex)
    {
        var selection =new System.Collections.Generic.List<bool>(optionCount);

        for (int i = 0; i < optionCount; i++)
        {
            selection.Add(i == selectedIndex);
        }

        return selection;
    }
}
