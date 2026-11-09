using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class JeepneyAvailabilityUI : MonoBehaviour
{
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject statusPanel;
    [SerializeField] private Selectable[] editControls;

    private Jeepney jeepney;

    public void Bind(Jeepney target)
    {
        jeepney = target;

        bool canOperate =
            jeepney != null && jeepney.CanOperateToday;

        bool canEdit =
            jeepney != null && jeepney.CanReturnToService;

        if (statusPanel != null)
            statusPanel.SetActive(!canOperate);

        if (statusText != null)
        {
            statusText.text = canOperate
                ? string.Empty
                : jeepney == null
                    ? "VEHICLE UNAVAILABLE"
                    : jeepney.UnavailableReason.ToUpperInvariant();
        }

        if (editControls == null)
            return;

        foreach (Selectable control in editControls)
        {
            if (control != null)
                control.interactable = canEdit;
        }
    }
}