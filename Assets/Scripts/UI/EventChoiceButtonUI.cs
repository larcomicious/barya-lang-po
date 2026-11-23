using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;

public class EventChoiceButtonUI : MonoBehaviour
{
    [Header("Choice Information")]
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text choiceText;
    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private TMP_Text handlingTimeText;

    public void Initialize(EventChoice choice, UnityAction callback)
    {
        if (choice == null)
            return;

        choiceText.text = choice.Text;

        bool hasSummary = !string.IsNullOrWhiteSpace(choice.Summary);

        if (summaryText != null)
        {
            summaryText.text = hasSummary ? choice.Summary : "";
            summaryText.gameObject.SetActive(hasSummary);
        }
        
        else if (hasSummary)
            choiceText.text += $"\n{choice.Summary}";

        if (handlingTimeText != null)
        {
            if (choice.HandlingTimeMinutes > 0)
                handlingTimeText.text = $"HANDLING TIME: {choice.HandlingTimeMinutes} MIN";
            else
                handlingTimeText.text = "HANDLING TIME: —";
        }
        else if (choice.HandlingTimeMinutes > 0)
        {
            if (summaryText != null && hasSummary)
                summaryText.text += $"\nHANDLING TIME: {choice.HandlingTimeMinutes} MIN";
            else
                choiceText.text += $"\nHANDLING TIME: {choice.HandlingTimeMinutes} MIN";
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(callback);
    }

    // Backward-compatible initialization.
    public void Initialize(string text, UnityAction callback)
    {
        choiceText.text = text;

        if (summaryText != null)
            summaryText.gameObject.SetActive(false);

        if (handlingTimeText != null)
            handlingTimeText.text = "";

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(callback);
    }
}