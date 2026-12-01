using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class SimulationJeepCard : MonoBehaviour
{
    [SerializeField] private GameObject normalBackground;
    [SerializeField] private GameObject unavailableBackground;
    [SerializeField] private TMP_Text jeepneyNameText;
    [SerializeField] private TMP_Text driverNameText;

    // [SerializeField] private Slider routeProgressBar;
    [SerializeField] private Slider conditionSlider;
    [SerializeField] private Image conditionFillImage;
    [SerializeField] private Slider trustSlider;
    [SerializeField] private Image trustFillImage;

    private GameObject currentActiveIcon;
    [SerializeField] private GameObject fatigueIcon1;
    [SerializeField] private GameObject fatigueIcon2;
    [SerializeField] private GameObject fatigueIcon3;
    [SerializeField] private GameObject fatigueIcon4;
    [SerializeField] private GameObject fatigueIcon5;

    [SerializeField] private GameObject unavailableOverlay;
    [SerializeField] private GameObject tempUnavailableOverlay;

    [Header("Interaction")]
    [SerializeField] private Button cardButton;

    private UnityAction onCardClicked;

    public void Initialize(Jeepney jeepney, UnityAction onClick)
    {
        onCardClicked = onClick;

        if (cardButton != null)
        {
            cardButton.onClick.RemoveListener(HandleCardClicked);
            cardButton.onClick.AddListener(HandleCardClicked);
        }
        else
            Debug.LogError($"[SimulationJeepCard] No Button assigned on {gameObject.name}.");

        Refresh(jeepney);
    }

    private void HandleCardClicked()
    {
        onCardClicked?.Invoke();
    }

    public void Refresh(Jeepney jeepney)
    {
        if (jeepney == null)
            return;

        bool canReturn = jeepney.CanReturnToService;
        bool canOperate = jeepney.CanOperateToday;

        jeepneyNameText.text = jeepney.Name;

        if (jeepney.AssignedDriver != null)
        {
            driverNameText.text = jeepney.AssignedDriver.Name;
            ResolveFatigueStatus(jeepney.AssignedDriver.Fatigue, canReturn); 
            ResolveTrustStatus(jeepney.AssignedDriver.Trust, canReturn);
        }
        else
        {
            driverNameText.text = "NO ASSIGNED DRIVER";
            ResolveFatigueStatus(0, false);
            ResolveTrustStatus(0, false);
        }

        ResolveConditionStatus(jeepney.ConditionValue, jeepney.Condition, canReturn);
        ResolveBackground(canOperate);
        ResolveOverlay(canOperate, canReturn);
    }

    private void ResolveFatigueStatus(int driverFatigue, bool canReturn)
    {
        if (!canReturn)
        {
            if (currentActiveIcon != null)
                currentActiveIcon.SetActive(false);
            return;
        }

        GameObject targetIcon = GetTargetIcon(driverFatigue);

        if (targetIcon == currentActiveIcon)
            return;

        if (currentActiveIcon != null)
            currentActiveIcon.SetActive(false);

        if (targetIcon != null)
            targetIcon.SetActive(true);

        currentActiveIcon = targetIcon;
    }

    private GameObject GetTargetIcon(int driverFatigue) => driverFatigue switch
    {
        <= 39 => fatigueIcon1,
        <= 59 => fatigueIcon2,
        <= 79 => fatigueIcon3,
        <= 93 => fatigueIcon4,
        _     => fatigueIcon5
    };

    private void ResolveConditionStatus(float value, JeepCondition condition, bool canReturn)
    {
        if (!canReturn)
        {
            conditionSlider.value = 100f;
            conditionFillImage.color = Color.black;
            return;
        }

        float conditionPercent = value / 100f;
        conditionSlider.value = Mathf.Clamp01(conditionPercent);

        switch (condition)
        {
            case JeepCondition.Excellent:
                conditionFillImage.color = Color.limeGreen;
                break;
            case JeepCondition.Good:
                conditionFillImage.color = Color.greenYellow;
                break;
            case JeepCondition.Fair:
                conditionFillImage.color = Color.yellow;
                break;
            case JeepCondition.Poor:
                conditionFillImage.color = Color.orange;
                break;
            case JeepCondition.Critical:
                conditionFillImage.color = Color.red;
                break;
            default:
                break;
        }
    }

    private void ResolveTrustStatus(float value, bool canReturn)
    {
        if (!canReturn)
        {
            trustSlider.value = 100f;
            trustFillImage.color = Color.black;
            return;
        }

        float trustPercent = value / 100f;
        trustSlider.value = Mathf.Clamp01(trustPercent);

        switch (value)
        {
            case <= 20:
                trustFillImage.color = Color.red;
                break;
            case <= 40:
                trustFillImage.color = Color.orange;
                break;
            case <= 60:
                trustFillImage.color = Color.yellow;
                break;
            case <= 80:
                trustFillImage.color = Color.greenYellow;
                break;
            case <= 100:
                trustFillImage.color = Color.limeGreen;
                break;
            default:
                break;
        }
    }

    private void ResolveBackground(bool canOperate)
    {
        if (canOperate)
        {
            normalBackground.SetActive(true);
            unavailableBackground.SetActive(false);
        }
        else
        {
            normalBackground.SetActive(false);
            unavailableBackground.SetActive(true);
        }
    }

    private void ResolveOverlay(bool canOperate, bool canReturn)
    {
        if (!canReturn)
        {
            unavailableOverlay.SetActive(true);
            return;
        }

        if (canOperate)
        {
            unavailableOverlay.SetActive(false);
            tempUnavailableOverlay.SetActive(false);
        }
        else
        {
            tempUnavailableOverlay.SetActive(true);
        }
    }

    private void OnDestroy()
    {
        if (cardButton != null)
            cardButton.onClick.RemoveListener(HandleCardClicked);
    }
}