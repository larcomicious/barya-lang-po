using UnityEngine;
using UnityEngine.UIElements;

public class PlanningState: IGameState
{
    private GameManager1 gameManager;
    private GameSessionData session;
    private WeeklyPlan plan;
    private PlanningUI planningUI;


    public void EnterState(GameManager1 manager)
    {
        Debug.Log("Entered Planning State");

        gameManager = manager;
        session = gameManager.GetGameSession();
        planningUI = gameManager.GetPlanningUI();

        if (session == null)
        {
            Debug.LogError("PlanningState: GameSessionData is missing.");
            return;
        }

        if (planningUI == null)
        {
            Debug.LogError("PlanningState: PlanningUI reference is missing.");
            return;
        }

        CreateWeeklyPlan();

        planningUI.Show();
        planningUI.Initialize(this, session, plan);
    }
    public void UpdateState()
    {
    }

    public void ExitState()
    {
        Debug.Log("Exited Planning State");

        if (planningUI != null)
        {
            planningUI.Hide();
            planningUI.Cleanup();
        }

        planningUI = null;
        session = null;
        gameManager = null;
        plan = null;
    }

    private void CreateWeeklyPlan()
    {
        plan = new WeeklyPlan(
            session.CurrentWeek,
            session.Capital
        );

        foreach (Jeepney jeepney in session.Fleet)
        {
            JeepneyPlan jeepneyPlan = new JeepneyPlan(
                jeepney.Id,
                jeepney.AssignedDriver.Agreement,
                jeepney.MaintenanceTier
            );

            plan.JeepneyPlans.Add(jeepneyPlan);
        }
    }

    public WeeklyPlan GetPlan()
    {
        return plan;
    }

    public void SetAgreement(string jeepneyId, DriverAgreement agreement)
    {
        JeepneyPlan jeepneyPlan = plan.GetPlanForJeepney(jeepneyId);

        if (jeepneyPlan == null)
        {
            Debug.LogError($"No plan found for jeepney {jeepneyId}.");
            return;
        }

        jeepneyPlan.Agreement = agreement;

        RefreshUI();
    }

    public void SetMaintenance(
        string jeepneyId,
        MaintenanceTier maintenanceTier)
    {
        JeepneyPlan jeepneyPlan = plan.GetPlanForJeepney(jeepneyId);

        if (jeepneyPlan == null)
        {
            Debug.LogError($"No plan found for jeepney {jeepneyId}.");
            return;
        }

        jeepneyPlan.MaintenanceTier = maintenanceTier;

        RefreshUI();
    }

    public void SetEmergencyReserve(int amount)
    {
        if (amount < 0)
            amount = 0;

        plan.EmergencyReserve = amount;

        RefreshUI();
    }

    private void RefreshUI()
    {
        if (planningUI != null)
            planningUI.Refresh();
    }

    public void CommitPlan()
    {
        if (!plan.CanCommit())
        {
            Debug.LogWarning("Cannot commit planning: insufficient capital.");
            return;
        }

        int maintenanceCost = plan.GetTotalMaintenanceCost();

        foreach (Jeepney jeepney in session.Fleet)
        {
            JeepneyPlan jeepneyPlan =
                plan.GetPlanForJeepney(jeepney.Id);

            if (jeepneyPlan == null)
                continue;

            jeepney.SetMaintenanceTier(
                jeepneyPlan.MaintenanceTier
            );

            jeepney.AssignedDriver.Agreement =
                jeepneyPlan.Agreement;
        }

        session.Capital -= maintenanceCost;

        session.SetCurrentPlan(plan);

        Debug.Log(
            $"Committed Week {plan.WeekNumber} plan. " +
            $"Maintenance: ₱{maintenanceCost}. " +
            $"Capital remaining: ₱{session.Capital}. " +
            $"Emergency reserve: ₱{plan.EmergencyReserve}."
        );

        gameManager.SwitchState(
            gameManager.SimulationState
        );
    }

    // private void QueryUI()
    // {
    //     // weekLabel = root.Q<Label>("week-label");
    //     // capitalLabel = root.Q<Label>("capital-label");

    //     decisionView = root.Q<VisualElement>("planning-decision-view");
    //     confirmationView = root.Q<VisualElement>("planning-confirmation-view");

    //     confirmPlanButton = root.Q<Button>("confirm-plan-button");
    //     editPlanButton = root.Q<Button>("edit-plan-button");
    //     startWeekButton = root.Q<Button>("start-week-button");

    //     // fleetTabs = root.Q<TabView>("fleet-tabs");

    //     startingCapitalValue = root.Q<Label>("starting-capital-value");
    //     plannedExpensesValue = root.Q<Label>("planned-expenses-value");
    //     remainingCapitalValue = root.Q<Label>("remaining-capital-value");

    //     for (int i = 0; i < 3; i++)
    //     {
    //         int displayIndex = i + 1;

    //         driverAgreementGroups[i] =
    //             root.Q<ToggleButtonGroup>(
    //                 $"driver-agreement-options-{displayIndex}");

    //         maintenanceGroups[i] =
    //             root.Q<ToggleButtonGroup>(
    //                 $"maintenance-options-{displayIndex}");
    //     }

    //     for (int i = 0; i < 3; i++)
    //     {
    //         int displayIndex = i + 1;

    //         summaryJeepneyNames[i] = root.Q<Label>($"summary-jeepney-name-{displayIndex}");

    //         summaryDrivers[i] = root.Q<Label>($"summary-driver-{displayIndex}");

    //         summaryAgreements[i] = root.Q<Label>($"summary-agreement-{displayIndex}");

    //         summaryMaintenance[i] = root.Q<Label>($"summary-maintenance-{displayIndex}");

    //         summaryMaintenanceCosts[i] = root.Q<Label>($"summary-maintenance-cost-{displayIndex}");
    //     }
    // } 

    // private void BindUI()
    // {
    //     confirmPlanButton.clicked += OnConfirmPlanClicked;
    //     editPlanButton.clicked += OnEditPlanClicked;
    //     startWeekButton.clicked += OnStartWeekClicked;

    //     for (int i = 0; i < 3; i++)
    //     {
    //         if (driverAgreementGroups[i] != null)
    //         {
    //             driverAgreementGroups[i].RegisterValueChangedCallback(OnDriverAgreementChanged); // registers callback when value changes
    //         }

    //         if (maintenanceGroups[i] != null)
    //         {
    //             maintenanceGroups[i].RegisterValueChangedCallback(OnMaintenanceChanged);
    //         }
    //     }
    // }

    // private void UnbindUI() 
    // {
    //     confirmPlanButton.clicked -= OnConfirmPlanClicked;
    //     editPlanButton.clicked -= OnEditPlanClicked;
    //     startWeekButton.clicked -= OnStartWeekClicked;

    //     for (int i = 0; i < 3; i++)
    //     {
    //         if (driverAgreementGroups[i] != null)
    //         {
    //             driverAgreementGroups[i].UnregisterValueChangedCallback(OnDriverAgreementChanged);
    //         }

    //         if (maintenanceGroups[i] != null)
    //         {
    //             maintenanceGroups[i].UnregisterValueChangedCallback(OnMaintenanceChanged);
    //         }
    //     }
    // }

    // private void OnDriverAgreementChanged(ChangeEvent<ToggleButtonGroupState> evt)
    // {
    //     ToggleButtonGroup group = evt.currentTarget as ToggleButtonGroup;

    //     if (group == null)
    //         return;

    //     int jeepneyIndex = System.Array.IndexOf(driverAgreementGroups, group);

    //     if (!IsValidFleetIndex(jeepneyIndex))
    //         return;

    //     int selectedIndex = -1;
    //     string value = group.value.ToString();
    //     selectedIndex = value.IndexOf('1');

    //     if (selectedIndex < 0)
    //         return;

    //     DriverAgreement agreement;

    //     switch (selectedIndex)
    //     {
    //         case 0:
    //             agreement = DriverAgreement.ProtectJeep; // 100
    //             break;

    //         case 1:
    //             agreement = DriverAgreement.Balanced; // 010
    //             break;

    //         case 2:
    //             agreement = DriverAgreement.PushCollections; // 001
    //             break;

    //         default:
    //             Debug.LogError(
    //                 $"Unknown driver agreement option: {selectedIndex}");
    //             return;
    //     }

    //     SetDriverAgreement(jeepneyIndex, agreement);
    // }

    // private void OnMaintenanceChanged(ChangeEvent<ToggleButtonGroupState> evt)
    // {
    //     ToggleButtonGroup group = evt.currentTarget as ToggleButtonGroup;

    //     if (group == null)
    //         return;

    //     int jeepneyIndex =System.Array.IndexOf(maintenanceGroups, group);

    //     if (!IsValidFleetIndex(jeepneyIndex))
    //         return;

    //     int selectedIndex = -1;
    //     string value = group.value.ToString();
    //     selectedIndex = value.IndexOf('1');

    //     if (selectedIndex < 0)
    //         return;
    
    //     MaintenanceTier tier;

    //     switch (selectedIndex)
    //     {
    //         case 0:
    //             tier = MaintenanceTier.Preventative;
    //             break;

    //         case 1:
    //             tier = MaintenanceTier.Standard;
    //             break;

    //         case 2:
    //             tier = MaintenanceTier.Basic;
    //             break;

    //         case 3:
    //             tier = MaintenanceTier.Minimal;
    //             break;

    //         default:
    //             Debug.LogError(
    //                 $"Unknown maintenance option: {selectedIndex}");
    //             return;
    //     }

    //     SetMaintenanceTier(jeepneyIndex, tier);
    // }

    // private void ShowDecisionView()
    // {
    //     decisionView.style.display = DisplayStyle.Flex;
    //     confirmationView.style.display = DisplayStyle.None;
    // }

    // private void ShowConfirmationView()
    // {
    //     decisionView.style.display = DisplayStyle.None;
    //     confirmationView.style.display = DisplayStyle.Flex;
    // }


    // private void SetDriverAgreement(int jeepneyIndex, DriverAgreement agreement)
    // {
    //     if (!IsValidFleetIndex(jeepneyIndex))
    //         return;

    //     Jeepney jeepney = session.Fleet[jeepneyIndex];

    //     if (jeepney.AssignedDriver == null)
    //     {
    //         Debug.LogWarning($"PlanningState: Jeepney {jeepneyIndex + 1} has no assigned driver.");
    //         return;
    //     }

    //     jeepney.AssignedDriver.Agreement = agreement;

    //     SetDriverAgreementUI(jeepneyIndex, agreement);

    //     UpdateSummary();

    //     Debug.Log($"Jeepney {jeepneyIndex + 1}: " + $"Driver agreement set to {agreement}");
    // }


    // private void SetMaintenanceTier(int jeepneyIndex, MaintenanceTier tier)
    // {
    //     if (!IsValidFleetIndex(jeepneyIndex))
    //         return;

    //     Jeepney jeepney = session.Fleet[jeepneyIndex];

    //     jeepney.SetMaintenanceTier(tier);

    //     SetMaintenanceUI(jeepneyIndex, tier);

    //     UpdateSummary();

    //     Debug.Log($"Jeepney {jeepneyIndex + 1}: " + $"Maintenance tier set to {tier}");
    // }


    // private void LoadCurrentDecisions()
    // {
    //     for (int i = 0; i < session.Fleet.Count; i++)
    //     {
    //         Jeepney jeepney = session.Fleet[i];

    //         if (jeepney.AssignedDriver != null)
    //         {
    //             SetDriverAgreementUI(i, jeepney.AssignedDriver.Agreement);
    //         }

    //         SetMaintenanceUI(i, jeepney.MaintenanceTier);
    //     }
    // }

    // private void SetDriverAgreementUI(int jeepneyIndex, DriverAgreement agreement)
    // {
    //     if (!IsValidFleetIndex(jeepneyIndex))
    //         return;

    //     ToggleButtonGroup group = driverAgreementGroups[jeepneyIndex];

    //     if (group == null)
    //         return;

    //     int selectedIndex = agreement switch // switch cases are so cool lol
    //     {
    //         DriverAgreement.PushCollections => 0,
    //         DriverAgreement.Balanced => 1,
    //         DriverAgreement.ProtectJeep => 2,
    //         _ => 1
    //     };

    //     group.SetValueWithoutNotify(ToggleButtonGroupState.CreateFromOptions(CreateSelection(3, selectedIndex)));
    // }

    // private void SetMaintenanceUI(int jeepneyIndex, MaintenanceTier tier)
    // {
    //     if (!IsValidFleetIndex(jeepneyIndex))
    //         return;

    //     ToggleButtonGroup group = maintenanceGroups[jeepneyIndex];

    //     if (group == null)
    //         return;

    //     int selectedIndex = tier switch
    //     {
    //         MaintenanceTier.Minimal => 0,
    //         MaintenanceTier.Basic => 1,
    //         MaintenanceTier.Standard => 2,
    //         MaintenanceTier.Preventative => 3,
    //         _ => 2
    //     };

    //     group.SetValueWithoutNotify(ToggleButtonGroupState.CreateFromOptions(CreateSelection(4, selectedIndex)));
    // }


    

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

    

    private void OnEditPlanClicked()
    {
        // ShowDecisionView();
    }

    private void OnStartWeekClicked()
    {
        if (!CanStartWeek())
            return;

        Debug.Log("Weekly plan confirmed.");

        gameManager.SwitchState(gameManager.SimulationState);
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
