using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MaintenanceRowUI : MonoBehaviour
{
    [Header("Information")]
    [SerializeField] private TMP_Text jeepneyNameText;

    [Header("Buttons")]
    [SerializeField] private Button minimalButton;
    [SerializeField] private Button basicButton;
    [SerializeField] private Button standardButton;
    [SerializeField] private Button preventativeButton;

    [Header("Selection")]
    [SerializeField] private GameObject minimalSelected;
    [SerializeField] private GameObject basicSelected;
    [SerializeField] private GameObject standardSelected;
    [SerializeField] private GameObject preventativeSelected;

    private Jeepney jeepney;
    private Action<string, MaintenanceTier> onMaintenanceChanged;

    public void Initialize(Jeepney targetJeepney, MaintenanceTier currentTier, Action<string, MaintenanceTier> maintenanceCallback)
    {
        jeepney = targetJeepney;
        onMaintenanceChanged = maintenanceCallback;

        jeepneyNameText.text = jeepney.Name;

        minimalButton.onClick.AddListener(OnMinimalClicked);
        basicButton.onClick.AddListener(OnBasicClicked);
        standardButton.onClick.AddListener(OnStandardClicked);
        preventativeButton.onClick.AddListener(OnPreventativeClicked);

        SetSelectedTier(currentTier);
    }

    public void Refresh(MaintenanceTier currentTier)
    {
        SetSelectedTier(currentTier);
    }

    public string GetJeepneyId()
    {
        return jeepney.Id;
    }

    public bool IsJeepneyLost()
    {
        return jeepney.IsPermanentlyLost;
    }

    private void OnMinimalClicked()
    {
        ChangeMaintenance(MaintenanceTier.Minimal);
    }

    private void OnBasicClicked()
    {
        ChangeMaintenance(MaintenanceTier.Basic);
    }

    private void OnStandardClicked()
    {
        ChangeMaintenance(MaintenanceTier.Standard);
    }

    private void OnPreventativeClicked()
    {
        ChangeMaintenance(MaintenanceTier.Preventative);
    }

    private void ChangeMaintenance(MaintenanceTier tier)
    {
        onMaintenanceChanged?.Invoke(jeepney.Id, tier);
    }

    private void SetSelectedTier(MaintenanceTier tier)
    {
        minimalSelected.SetActive(tier == MaintenanceTier.Minimal);
        basicSelected.SetActive(tier == MaintenanceTier.Basic);
        standardSelected.SetActive(tier == MaintenanceTier.Standard);
        preventativeSelected.SetActive(tier == MaintenanceTier.Preventative);
    }

    public void SetVehicleLost()
    {
        minimalButton.interactable = false;
        basicButton.interactable = false;
        standardButton.interactable = false;
        preventativeButton.interactable = false;
    }

    private void OnDestroy()
    {
        if (minimalButton != null)
            minimalButton.onClick.RemoveListener(OnMinimalClicked);

        if (basicButton != null)
            basicButton.onClick.RemoveListener(OnBasicClicked);

        if (standardButton != null)
            standardButton.onClick.RemoveListener(OnStandardClicked);

        if (preventativeButton != null)
            preventativeButton.onClick.RemoveListener(OnPreventativeClicked);
    }

}