using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionCard : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button button;

    public void Initialize(string title, int cost, string description)
    {
        titleText.text = title;
        costText.text = $"₱{cost:N0}";
        descriptionText.text = description;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(onClickAction);
    }

    public void RefreshDisplay()
    {
        
    }

    public void onClickAction()
    {
        // Implement the action to be performed when the button is clicked
        Debug.Log($"Option '{titleText.text}' clicked.");
    }
}