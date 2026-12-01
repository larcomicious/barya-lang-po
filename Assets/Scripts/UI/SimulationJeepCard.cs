using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SimulationJeepCard : MonoBehaviour
{
    [SerializeField] private GameObject normalBackground;
    [SerializeField] private GameObject unavailableBackground;
    [SerializeField] private TMP_Text jeepneyNameText;
    [SerializeField] private TMP_Text driverNameText;

    [SerializeField] private Slider routeProgressBar;
    [SerializeField] private Slider conditionSlider;
    [SerializeField] private Image conditionFillImage;

    private GameObject currentActiveIcon;
    [SerializeField] private GameObject fatigueIcon1;
    [SerializeField] private GameObject fatigueIcon2;
    [SerializeField] private GameObject fatigueIcon3;
    [SerializeField] private GameObject fatigueIcon4;
    [SerializeField] private GameObject fatigueIcon5;

    [SerializeField] private GameObject unavailableOverlay;
    [SerializeField] private GameObject tempUnavailableOverlay;

    public void Initialize(Jeepney jeepney)
    {
        Refresh(jeepney);
    }

    public void Refresh(Jeepney jeepney)
    {
        if (jeepney == null)
            return;

        jeepneyNameText.text = jeepney.Name;

        if (jeepney.AssignedDriver != null)
            driverNameText.text = jeepney.AssignedDriver.Name;

        bool canReturn = jeepney.CanReturnToService;
        bool canOperate = jeepney.CanOperateToday;

        ResolveFatigueStatus(jeepney.AssignedDriver.Fatigue, canReturn); 
        ResolveConditionStatus(jeepney.ConditionValue, jeepney.Condition, canReturn);
        ResolveBackground(canOperate);
        ResolveOverlay(canOperate, canReturn);
    }

    private GameObject GetIcon(int fatigueIcon)
    {
        switch (fatigueIcon)
        {
            case 1: return fatigueIcon1;
            case 2: return fatigueIcon2;
            case 3: return fatigueIcon3;
            case 4: return fatigueIcon4;
            case 5: return fatigueIcon5;
            default: return fatigueIcon1;
        }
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

}