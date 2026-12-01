using UnityEngine;

public enum ChoiceConsequenceResource
{
    Capital,
    Trust,
    Fatigue,
    Condition,
    Driver,
    Fleet,
    Jeepney,
    Pressure,
    Modernization
}

public enum ChoiceConsequenceChange
{
    Positive,
    Negative,
    // Neutral,
    Unavailable
}

public class EventChoiceConsequenceIconUI : MonoBehaviour
{
    [Header("Icon Container")]
    [SerializeField] private GameObject icons;

    [Header("Resource Icons")]
    [SerializeField] private GameObject capitalIcon;
    [SerializeField] private GameObject trustIcon;
    [SerializeField] private GameObject fatigueIcon;
    [SerializeField] private GameObject conditionIcon;
    [SerializeField] private GameObject driverIcon;
    [SerializeField] private GameObject fleetIcon;
    [SerializeField] private GameObject jeepneyIcon;
    [SerializeField] private GameObject pressureIcon;
    [SerializeField] private GameObject modernizationIcon;

    [Header("Change Icons")]
    [SerializeField] private GameObject positiveIcon;
    [SerializeField] private GameObject negativeIcon;
    [SerializeField] private GameObject neutralIcon;
    [SerializeField] private GameObject unavailableIcon;

    public void Initialize(
        ChoiceConsequenceResource resource,
        ChoiceConsequenceChange change)
    {
        // Hide all icons before displaying the appropriate pair.
        foreach (Transform child in icons.transform)
        {
            child.gameObject.SetActive(false);
        }

        GameObject resourceIcon = GetResourceIcon(resource);
        GameObject changeIcon = GetChangeIcon(change);

        if (resourceIcon != null)
            resourceIcon.SetActive(true);

        if (changeIcon != null)
            changeIcon.SetActive(true);
    }

    private GameObject GetResourceIcon(
        ChoiceConsequenceResource resource)
    {
        switch (resource)
        {
            case ChoiceConsequenceResource.Capital:
                return capitalIcon;

            case ChoiceConsequenceResource.Trust:
                return trustIcon;

            case ChoiceConsequenceResource.Fatigue:
                return fatigueIcon;

            case ChoiceConsequenceResource.Condition:
                return conditionIcon;

            case ChoiceConsequenceResource.Driver:
                return driverIcon;

            case ChoiceConsequenceResource.Fleet:
                return fleetIcon;

            case ChoiceConsequenceResource.Jeepney:
                return jeepneyIcon;

            case ChoiceConsequenceResource.Pressure:
                return pressureIcon;

            case ChoiceConsequenceResource.Modernization:
                return modernizationIcon;

            default:
                return null;
        }
    }

    private GameObject GetChangeIcon(
        ChoiceConsequenceChange change)
    {
        switch (change)
        {
            case ChoiceConsequenceChange.Positive:
                return positiveIcon;

            case ChoiceConsequenceChange.Negative:
                return negativeIcon;

            // case ChoiceConsequenceChange.Neutral:
            //     return neutralIcon;

            case ChoiceConsequenceChange.Unavailable:
                return unavailableIcon;

            default:
                return null;
        }
    }
}