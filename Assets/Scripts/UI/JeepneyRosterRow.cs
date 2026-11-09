using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class JeepneyRosterRow : MonoBehaviour
{
    [Header("Text")]
    [SerializeField] private TMP_Text jeepneyNameText;
    [SerializeField] private TMP_Text driverNameText;
    [SerializeField] private TMP_Text conditionText;

    [Header("Interaction")]
    [SerializeField] private Button selectButton;
    [SerializeField] private GameObject selectedIndicator;
    // [SerializeField] private JeepneyAvailabilityUI availabilityUI;
    private Jeepney jeepney;
    private Action<Jeepney> onSelected;

    public void Initialize(Jeepney targetJeepney, Action<Jeepney> selectedCallback)
    {
        jeepney = targetJeepney;
        onSelected = selectedCallback;

        Refresh();

        selectButton.onClick.AddListener(OnSelected);
        SetSelected(false);
    }
    public Jeepney GetJeepney()
    {
        return jeepney;
    }

    public void Refresh()
    {
        if (jeepney == null)
            return;

        RefreshData();
        // availabilityUI?.Bind(jeepney);
    }

    private void RefreshData()
    {
        jeepneyNameText.text = jeepney.Name;

        driverNameText.text = jeepney.AssignedDriver == null
            ? "NO DRIVER"
            : jeepney.AssignedDriver.Name;

        conditionText.text = jeepney.Condition.ToString();
    }

    public void SetSelected(bool selected)
    {
        if (selectedIndicator != null)
        {
            selectedIndicator.GetComponent<Image>().color = jeepney.CanOperateToday ? Color.green : Color.red;
            selectedIndicator.SetActive(selected);
        }

    }

    private void OnSelected()
    {
        onSelected?.Invoke(jeepney);
    }

    private void OnDestroy()
    {
        if (selectButton != null)
            selectButton.onClick.RemoveListener(OnSelected);
    }
}