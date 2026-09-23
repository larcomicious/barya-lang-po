using System;

public class CooperativeManager
{
    private readonly GameSessionData session;

    public const int JoiningReadinessGain = 25;
    public const int JoiningPressureReduction = 10;

    public CooperativeManager(GameSessionData gameSession)
    {
        session = gameSession;
    }

    public bool IsMember => session.ConsolidationStatus == ConsolidationStatus.CooperativeMember;

    public void JoinCooperative()
    {
        if (IsMember)
            return;

        session.ConsolidationStatus = 
            ConsolidationStatus.CooperativeMember;

        session.IsCooperativeMember = true;

        session.ConsolidationDecisionMade = true;

        // Begin the ₱20,000 cooperative share commitment.
        session.CooperativeSharePaid = 0;
        session.CooperativeDebt =
            GameSessionData.CooperativeShareRequirement;

        session.AddModernizationReadiness(
            JoiningReadinessGain
        );

        session.RegulatoryPressure =
            Math.Max(
                0,
                session.RegulatoryPressure -
                JoiningPressureReduction
            );
    }

    public void RemainIndependent()
    {
        if (session.ConsolidationDecisionMade)
            return;

        session.ConsolidationStatus =
            ConsolidationStatus.Independent;

        session.IsCooperativeMember = false;

        session.ConsolidationDecisionMade = true;

        session.RegulatoryPressure =
            Math.Min(
                100,
                session.RegulatoryPressure + 10
            );
    }

    public CooperativeWeekResult ProcessWeekEnd()
    {
        CooperativeWeekResult result =
            new CooperativeWeekResult();

        if (!IsMember)
            return result;

        // Cooperative participation gradually advances
        // modernization readiness.
        session.AddModernizationReadiness(
            GameSessionData.CooperativeWeeklyReadinessGain
        );

        result.ReadinessChange =
            GameSessionData.CooperativeWeeklyReadinessGain;

        int weeklyDues =
            GameSessionData.CooperativeWeeklyDues;

        int sharePayment =
            Math.Min(
                GameSessionData.CooperativeWeeklySharePayment,
                session.CooperativeDebt
            );

        int totalRequired =
            weeklyDues + sharePayment;

        /*
         * Cooperative settlement is treated as a single
         * weekly obligation. The player must have enough
         * capital for both dues and the share contribution.
         *
         * If they cannot afford it, the cooperative
         * financial obligation fails.
         */
        if (session.Capital < totalRequired)
        {
            session.HasCooperativeDebtFailure = true;

            result.DuesPaid = 0;
            result.SharePayment = 0;
            result.FinancingDefaulted = true;

            result.Summary =
                $"The cooperative obligations of " +
                $"₱{totalRequired:N0} could not be met.";

            return result;
        }

        // Pay weekly cooperative dues.
        session.Capital -= weeklyDues;
        result.DuesPaid = weeklyDues;

        // Pay weekly share contribution.
        session.Capital -= sharePayment;

        session.CooperativeSharePaid += sharePayment;
        session.CooperativeDebt -= sharePayment;

        result.SharePayment = sharePayment;

        if (session.CooperativeDebt <= 0)
        {
            session.CooperativeDebt = 0;
            session.CooperativeSharePaid =
                GameSessionData.CooperativeShareRequirement;

            result.Summary =
                "Cooperative dues were paid and the " +
                "₱20,000 share commitment was completed.";
        }
        else
        {
            result.Summary =
                $"Cooperative dues and ₱{sharePayment:N0} " +
                "share contribution were paid.";
        }

        return result;
    }
}

public class CooperativeWeekResult
{
    public int DuesPaid;
    public int SharePayment;

    public int ReadinessChange;

    public bool FinancingDefaulted;

    public string Summary;

    public int TotalExpenses =>
        DuesPaid + SharePayment;
}