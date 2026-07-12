using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class EventPanelController : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText; 
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button[] buttons;
    [SerializeField] private TMP_Text[] optionTexts; 

    // private EventManager eventManager;
    private SimulationManager simulationManager;

    public void Initialize()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].onClick.AddListener(() => OnChoiceSelected(index));
        }
    }

    public void Show(GameEvent gameEvent, SimulationManager manager)
    {
        simulationManager = manager;

        titleText.text = gameEvent.Title;
        descriptionText.text = gameEvent.Description;

        // Choice 1
        optionTexts[0].text = gameEvent.Choices[0].Text;

        // Choice 2
        if (gameEvent.Choices.Count > 1)
        {
            buttons[1].gameObject.SetActive(true);
            optionTexts[1].text = gameEvent.Choices[1].Text;
        }
        else
        {
            buttons[1].gameObject.SetActive(false);
        }

        // Choice 3
        if (gameEvent.Choices.Count > 2)
        {
            buttons[2].gameObject.SetActive(true);
            optionTexts[2].text = gameEvent.Choices[2].Text;
        }
        else
        {
            buttons[2].gameObject.SetActive(false);
        }

        panel.SetActive(true);
    }

    public void Hide()
    {
        panel.SetActive(false);
    }

    public void OnChoiceSelected(int index)
    {
        simulationManager.OnEventChoiceSelected(index);
    }
}
