using System;

public class CooperativeManager
{
    private readonly GameSessionData session;

    // Prototype balancing values.
    // These are intentionally easy to tune later.
    public const int JoiningReadinessGain = 25;
    public const int JoiningPressureReduction = 10;

    public const int WeeklyDues = 250;
    public const int WeeklyReadinessGain = 5;

    public const int FinancingDebtAmount = 3000;
    public const int FinancingReadinessGain = 20;
    public const int WeeklyFinancingPayment = 1000;

    public CooperativeManager(GameSessionData gameSession)
    {
        session = gameSession;
    }

    public bool IsMember =>
        session.ConsolidationStatus ==
        ConsolidationStatus.CooperativeMember;

    public void JoinCooperative()
    {
        if (IsMember)
            return;

        session.ConsolidationStatus =
            ConsolidationStatus.CooperativeMember;

        session.IsCooperativeMember = true;

        session.ConsolidationDecisionMade = true;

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

        // Short-term choice, but it exposes
        // the operation to additional pressure.
        session.RegulatoryPressure =
            Math.Min(
                100,
                session.RegulatoryPressure + 10
            );
    }

    public bool CanAcceptFinancing()
    {
        return IsMember &&
               !session.HasCooperativeFinancing &&
               !session.CooperativeFinancingDecisionMade;
    }

    public void AcceptFinancing()
    {
        if (!CanAcceptFinancing())
            return;

        session.HasCooperativeFinancing = true;
        session.CooperativeDebt = FinancingDebtAmount;

        session.CooperativeFinancingDecisionMade = true;

        session.AddModernizationReadiness(
            FinancingReadinessGain
        );
    }

    public void DeclineFinancing()
    {
        if (!CanAcceptFinancing())
            return;

        session.CooperativeFinancingDecisionMade = true;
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
            WeeklyReadinessGain
        );

        result.ReadinessChange =
            WeeklyReadinessGain;

        // Weekly cooperative dues.
        session.Capital -= WeeklyDues;

        result.DuesPaid = WeeklyDues;

        // Financing obligation.
        if (session.HasCooperativeFinancing)
        {
            if (session.Capital <
                WeeklyFinancingPayment)
            {
                session.HasCooperativeDebtFailure = true;

                result.FinancingPayment = 0;
                result.FinancingDefaulted = true;

                result.Summary =
                    "The cooperative financing payment " +
                    "could not be met.";
            }
            else
            {
                session.Capital -=
                    WeeklyFinancingPayment;

                session.CooperativeDebt -=
                    WeeklyFinancingPayment;

                result.FinancingPayment =
                    WeeklyFinancingPayment;

                if (session.CooperativeDebt <= 0)
                {
                    session.CooperativeDebt = 0;
                    session.HasCooperativeFinancing = false;

                    result.Summary =
                        "The cooperative financing " +
                        "obligation was fully paid.";
                }
                else
                {
                    result.Summary =
                        "Cooperative dues and financing " +
                        "obligations were paid.";
                }
            }
        }
        else
        {
            result.Summary =
                "Cooperative dues were paid.";
        }

        return result;
    }
}

public class CooperativeWeekResult
{
    public int DuesPaid;
    public int FinancingPayment;

    public int ReadinessChange;

    public bool FinancingDefaulted;

    public string Summary;

    public int TotalExpenses =>
        DuesPaid + FinancingPayment;
}