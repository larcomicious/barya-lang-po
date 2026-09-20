using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CampaignDecisionUI : MonoBehaviour
{
    [SerializeField] private GameObject root;

    [Header("Text")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Buttons")]
    [SerializeField] private Button primaryButton;
    [SerializeField] private TMP_Text primaryButtonText;

    [SerializeField] private Button secondaryButton;
    [SerializeField] private TMP_Text secondaryButtonText;

    public void ShowTwoChoice(
        string title,
        string description,
        string primaryLabel,
        UnityAction primaryAction,
        string secondaryLabel,
        UnityAction secondaryAction)
    {
        root.SetActive(true);

        titleText.text = title;
        descriptionText.text = description;

        primaryButton.gameObject.SetActive(true);
        secondaryButton.gameObject.SetActive(true);

        primaryButtonText.text = primaryLabel;
        secondaryButtonText.text = secondaryLabel;

        primaryButton.onClick.RemoveAllListeners();
        secondaryButton.onClick.RemoveAllListeners();

        primaryButton.onClick.AddListener(primaryAction);
        secondaryButton.onClick.AddListener(secondaryAction);
    }

    public void ShowInformation(
        string title,
        string description,
        string buttonLabel,
        UnityAction action)
    {
        root.SetActive(true);

        titleText.text = title;
        descriptionText.text = description;

        primaryButton.gameObject.SetActive(true);
        secondaryButton.gameObject.SetActive(false);

        primaryButtonText.text = buttonLabel;

        primaryButton.onClick.RemoveAllListeners();
        secondaryButton.onClick.RemoveAllListeners();

        primaryButton.onClick.AddListener(action);
    }

    public void Hide()
    {
        primaryButton.onClick.RemoveAllListeners();
        secondaryButton.onClick.RemoveAllListeners();

        root.SetActive(false);
    }
}