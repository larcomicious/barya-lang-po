using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;

public class EventChoiceButtonUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text choiceText;

    public void Initialize(
        string text,
        UnityAction callback)
    {
        choiceText.text = text;

        button.onClick.RemoveAllListeners();

        button.onClick.AddListener(callback);
    }
}