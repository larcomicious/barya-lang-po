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

        bool available = jeepney != null && jeepney.IsAvailable;

        if (statusPanel != null)
            statusPanel.SetActive(!available);

        if (statusText != null)
            statusText.text = available
                ? string.Empty
                : jeepney == null
                    ? "VEHICLE UNAVAILABLE"
                    : jeepney.UnavailableReason.ToUpperInvariant();

        if (editControls == null)
            return;

        foreach (Selectable control in editControls)
        {
            if (control != null)
                control.interactable = available;
        }
    }

    public bool CanEdit()
    {
        return jeepney != null && jeepney.IsAvailable;
    }
}