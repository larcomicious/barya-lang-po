using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IntelligenceUI : MonoBehaviour
{
    [Header("Readiness")]
    [SerializeField] private Slider readinessBar;
    [SerializeField] private TMP_Text readinessValueText;
    [SerializeField] private TMP_Text readinessStatusText;

    [Header("Regulatory Pressure")]
    [SerializeField] private Slider pressureBar;
    [SerializeField] private TMP_Text pressureValueText;

    [Header("Consolidation")]
    [SerializeField] private TMP_Text consolidationStatusText;

    [Header("Financing")]
    [SerializeField] private TMP_Text financingStatusText;
    [SerializeField] private TMP_Text debtText;

    private GameSessionData session;

    public void Initialize(GameSessionData gameSession)
    {
        session = gameSession;
        Refresh();
    }

    public void Refresh()
    {
        if (session == null)
            return;

        readinessBar.value =
            session.ModernizationReadiness;

        readinessValueText.text =
            $"{session.ModernizationReadiness}/100";

        readinessStatusText.text =
            GetReadinessLabel(
                session.ModernizationReadiness
            );

        pressureBar.value =
            session.RegulatoryPressure;

        pressureValueText.text =
            $"{session.RegulatoryPressure}/100";

        consolidationStatusText.text =
            session.ConsolidationStatus ==
            ConsolidationStatus.CooperativeMember
                ? "COOPERATIVE MEMBER"
                : "INDEPENDENT";

        financingStatusText.text =
            session.IsCooperativeMember
                ? "SHARE COMMITMENT ACTIVE"
                : "NOT APPLICABLE";

        debtText.text =
            $"₱{session.CooperativeShareRemaining:N0} REMAINING";
    }

    private string GetReadinessLabel(int value)
    {
        if (value >= 75)
            return "READY";

        if (value >= 50)
            return "PREPARING";

        if (value >= 25)
            return "ORGANIZING";

        return "NOT STARTED";
    }
}