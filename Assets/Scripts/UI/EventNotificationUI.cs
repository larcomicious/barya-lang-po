using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EventNotificationUI : MonoBehaviour
{
    [Header("Event Information")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text responseTimeText;
    [SerializeField] private TMP_Text handlingTimeText;

    [Header("Alert Badge")]
    [SerializeField] private RectTransform pulseTarget;
    [SerializeField] private TMP_Text alertIconText;

    [Header("Square Countdown")]
    [SerializeField] private GameObject squareProgressRoot;

    [SerializeField] private Image topSegment;
    [SerializeField] private Image rightSegment;
    [SerializeField] private Image bottomSegment;
    [SerializeField] private Image leftSegment;

    [Header("Urgency Colors")]
    [SerializeField] private Color urgentColor = new Color32(185, 65, 53, 255);
    [SerializeField] private Color urgentColorBG = new Color32(185, 65, 53, 255);

    [SerializeField] private Color timeSensitiveColor = new Color32(185, 120, 13, 255);
    [SerializeField] private Color timeSensitiveColorBG = new Color32(185, 120, 13, 255);

    [SerializeField] private Color normalColor = new Color32(120, 107, 91, 255);
    [SerializeField] private Color normalColorBG = new Color32(120, 107, 91, 255);
    [SerializeField] private Image background;


    [Header("Pulse Settings")]
    [SerializeField] private float urgentPulseScale = 1.08f;
    [SerializeField] private float urgentPulseFrequency = 1.8f;

    [SerializeField] private float timeSensitivePulseScale = 1.05f;
    [SerializeField] private float timeSensitivePulseFrequency = 1.1f;

    [SerializeField] private float normalPulseScale = 1.02f;
    [SerializeField] private float normalPulseFrequency = 0.6f;

    private GameEvent gameEvent;

    private Vector3 pulseBaseScale;

    private float currentPulseScale = 1f;
    private float currentPulseFrequency = 1f;

    private bool hasCapturedBaseScale;

    private void Awake()
    {
        CaptureBaseScaleIfNeeded();
        ConfigureSquareSegments();

        if (squareProgressRoot != null)
            squareProgressRoot.SetActive(false);
    }

    private void CaptureBaseScaleIfNeeded()
    {
        if (!hasCapturedBaseScale && pulseTarget != null)
        {
            pulseBaseScale = pulseTarget.localScale;
            hasCapturedBaseScale = true;
        }
    }

    private void ConfigureSquareSegments()
    {
        // Drains clockwise from the start of each edge:
        // Top: disappears left -> right (anchored right)
        // Right: disappears top -> bottom (anchored bottom)
        // Bottom: disappears right -> left (anchored left)
        // Left: disappears bottom -> top (anchored top)
        ConfigureSegment(topSegment, Image.FillMethod.Horizontal, (int)Image.OriginHorizontal.Right);
        ConfigureSegment(rightSegment, Image.FillMethod.Vertical, (int)Image.OriginVertical.Bottom);
        ConfigureSegment(bottomSegment, Image.FillMethod.Horizontal, (int)Image.OriginHorizontal.Left);
        ConfigureSegment(leftSegment, Image.FillMethod.Vertical, (int)Image.OriginVertical.Top);
    }

    private void UpdateSquareProgress(float remainingRatio)
    {
        remainingRatio = Mathf.Clamp01(remainingRatio);
        float elapsedSegments = (1f - remainingRatio) * 4f;

        if (topSegment != null)
            topSegment.fillAmount = 1f - Mathf.Clamp01(elapsedSegments);

        if (rightSegment != null)
            rightSegment.fillAmount = 1f - Mathf.Clamp01(elapsedSegments - 1f);

        if (bottomSegment != null)
            bottomSegment.fillAmount = 1f - Mathf.Clamp01(elapsedSegments - 2f);

        if (leftSegment != null)
            leftSegment.fillAmount = 1f - Mathf.Clamp01(elapsedSegments - 3f);
    }

    private void Update()
    {
        UpdatePulse();
        UpdateResponseCountdown();
    }

    public void Initialize(GameEvent newEvent)
    {
        gameEvent = newEvent;

        if (pulseTarget != null)
            pulseBaseScale = pulseTarget.localScale;

        Refresh();
    }

    public void Refresh()
    {
        if (gameEvent == null)
            return;

        if (titleText != null)
            titleText.text = gameEvent.Title;

        ApplyUrgencyStyle();

        UpdateResponseCountdown();
        RefreshHandlingTime();
    }

    // --------------------------------------------------
    // URGENCY
    // --------------------------------------------------

    private void ApplyUrgencyStyle()
    {
        Color urgencyColor;

        switch (gameEvent.Urgency)
        {
            case EventUrgency.Urgent:
                urgencyColor = urgentColor;
                background.color = urgentColorBG;

                currentPulseScale = urgentPulseScale;
                currentPulseFrequency = urgentPulseFrequency;
                break;

            case EventUrgency.TimeSensitive:
                urgencyColor = timeSensitiveColor;
                background.color = timeSensitiveColorBG;

                currentPulseScale = timeSensitivePulseScale;
                currentPulseFrequency = timeSensitivePulseFrequency;
                break;

            default:
                urgencyColor = normalColor;
                background.color = normalColorBG;

                currentPulseScale = normalPulseScale;
                currentPulseFrequency = normalPulseFrequency;
                break;
        }

        // Color every side of the square countdown.
        SetSegmentColor(topSegment, urgencyColor);
        SetSegmentColor(rightSegment, urgencyColor);
        SetSegmentColor(bottomSegment, urgencyColor);
        SetSegmentColor(leftSegment, urgencyColor);

        if (alertIconText != null)
            alertIconText.color = urgencyColor;
    }

    private void SetSegmentColor(Image segment, Color color)
    {
        if (segment != null)
            segment.color = color;
    }

    // --------------------------------------------------
    // SQUARE COUNTDOWN
    // --------------------------------------------------

    // private void ConfigureSquareSegments()
    // {
    //     // Clockwise perimeter:
    //     // Top: left to right
    //     // Right: top to bottom
    //     // Bottom: right to left
    //     // Left: bottom to top

    //     ConfigureSegment(
    //         topSegment,
    //         Image.FillMethod.Horizontal,
    //         (int)Image.OriginHorizontal.Left
    //     );

    //     ConfigureSegment(
    //         rightSegment,
    //         Image.FillMethod.Vertical,
    //         (int)Image.OriginVertical.Top
    //     );

    //     ConfigureSegment(
    //         bottomSegment,
    //         Image.FillMethod.Horizontal,
    //         (int)Image.OriginHorizontal.Right
    //     );

    //     ConfigureSegment(
    //         leftSegment,
    //         Image.FillMethod.Vertical,
    //         (int)Image.OriginVertical.Bottom
    //     );
    // }

    private void ConfigureSegment(
        Image segment,
        Image.FillMethod fillMethod,
        int fillOrigin)
    {
        if (segment == null)
            return;

        segment.type = Image.Type.Filled;
        segment.fillMethod = fillMethod;
        segment.fillOrigin = fillOrigin;
        segment.fillAmount = 1f;

        segment.raycastTarget = false;
    }

    private void UpdateResponseCountdown()
    {
        if (gameEvent == null)
            return;

        if (!gameEvent.HasResponseDeadline)
        {
            if (responseTimeText != null)
                responseTimeText.text = "NO DEADLINE";

            if (squareProgressRoot != null)
                squareProgressRoot.SetActive(false);

            return;
        }

        if (!gameEvent.ResponseWindowStarted)
        {
            if (responseTimeText != null)
                responseTimeText.text = "WAITING";

            if (squareProgressRoot != null)
                squareProgressRoot.SetActive(false);

            return;
        }

        if (squareProgressRoot != null)
            squareProgressRoot.SetActive(true);

        float totalMinutes = gameEvent.ResponseWindowMinutes;

        float remainingMinutes = Mathf.Clamp(
            gameEvent.RemainingResponseMinutes,
            0f,
            totalMinutes
        );

        float remainingRatio = totalMinutes > 0f
            ? remainingMinutes / totalMinutes
            : 0f;

        UpdateSquareProgress(remainingRatio);

        if (responseTimeText != null)
            responseTimeText.text = FormatDuration(remainingMinutes);
    }

    // private void UpdateSquareProgress(float remainingRatio)
    // {
    //     remainingRatio = Mathf.Clamp01(remainingRatio);

    //     // The four sides form one continuous countdown path.
    //     float remainingSegments = remainingRatio * 4f;

    //     if (topSegment != null)
    //         topSegment.fillAmount =
    //             Mathf.Clamp01(remainingSegments);

    //     if (rightSegment != null)
    //         rightSegment.fillAmount =
    //             Mathf.Clamp01(remainingSegments - 1f);

    //     if (bottomSegment != null)
    //         bottomSegment.fillAmount =
    //             Mathf.Clamp01(remainingSegments - 2f);

    //     if (leftSegment != null)
    //         leftSegment.fillAmount =
    //             Mathf.Clamp01(remainingSegments - 3f);
    // }

    // --------------------------------------------------
    // HANDLING TIME
    // --------------------------------------------------

    private void RefreshHandlingTime()
    {
        if (handlingTimeText == null)
            return;

        int minimum = int.MaxValue;
        int maximum = 0;

        if (gameEvent.Choices != null)
        {
            foreach (EventChoice choice in gameEvent.Choices)
            {
                if (choice == null ||
                    choice.HandlingTimeMinutes <= 0)
                {
                    continue;
                }

                minimum = Mathf.Min(
                    minimum,
                    choice.HandlingTimeMinutes
                );

                maximum = Mathf.Max(
                    maximum,
                    choice.HandlingTimeMinutes
                );
            }
        }

        if (maximum == 0)
        {
            handlingTimeText.text = "";
        }
        else if (minimum == maximum)
        {
            handlingTimeText.text = $"{minimum}m";
        }
        else
        {
            handlingTimeText.text = $"{minimum}–{maximum}m";
        }
    }

    // --------------------------------------------------
    // PULSE ANIMATION
    // --------------------------------------------------

    private void UpdatePulse()
    {
        if (pulseTarget == null)
            return;

        // Unscaled time means the alert continues pulsing
        // even when the simulation itself is paused.
        float pulse = Mathf.Sin(
            Time.unscaledTime *
            currentPulseFrequency *
            Mathf.PI * 2f
        );

        // Map the sine wave to a 0–1 range.
        float normalizedPulse = (pulse + 1f) * 0.5f;

        float scale = Mathf.Lerp(
            1f,
            currentPulseScale,
            normalizedPulse
        );

        pulseTarget.localScale = pulseBaseScale * scale;
    }

    // --------------------------------------------------
    // FORMATTING
    // --------------------------------------------------

    private string FormatDuration(float remainingMinutes)
    {
        int totalMinutes = Mathf.CeilToInt(
            Mathf.Max(0f, remainingMinutes)
        );

        int hours = totalMinutes / 60;
        int minutes = totalMinutes % 60;

        if (hours > 0)
            return $"{hours}h {minutes:00}m";

        return $"{minutes}m";
    }

    private void OnDisable()
    {
        if (pulseTarget != null)
            pulseTarget.localScale = pulseBaseScale;
    }
}