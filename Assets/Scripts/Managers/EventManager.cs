using UnityEngine;
using System.Collections.Generic;

public class EventManager : MonoBehaviour
{
    // [SerializeField] private GameManager gameManager;
    // [SerializeField] private SimulationPanelController simulationPanel;

    private List<GameEvent> events = new List<GameEvent>();

    private GameEvent currentEvent;

    public bool eventActive { get; private set; }

    public void Initialize()
    {
        events.Clear();
        InitializeEvents();

        currentEvent = null;
        eventActive = false;
    }

    public void InitializeEvents()
    {
        EventConsequence loseCapital = new EventConsequence();
        loseCapital.CapitalChange = -1500;
        EventConsequence loseTrust = new EventConsequence();
        loseTrust.TrustChange = -50;

        EventChoice payFine = new EventChoice(
            "Pay Fine.",
            new List<EventConsequence> {loseCapital}
        );
        EventChoice dispute = new EventChoice(
            "Dispute.",
            new List<EventConsequence> {loseTrust}
        );
        GameEvent LTFRBCheckpoint = new GameEvent(
            "e1", 
            "LTFRB Enforcer Checkpoint", 
            "Driver flagged for violation ",
            new List<EventChoice> {payFine, dispute}
        );

        // Debug.Log($"choices count: {LTFRBCheckpoint.Choices.Count}");

        events.Add(LTFRBCheckpoint);
    }

    public GameEvent GetNextEvent()
    {
        if (events.Count == 0)
            return null;
        
        currentEvent = events[0];
        eventActive = true;
        
        Debug.Log("curent event: " + currentEvent.Title);
        
        return currentEvent;
    }

    public void ChooseOption(int index)
    {
        Debug.Log($"Player selected: {currentEvent.Choices[index].Text}");
        // apply option consequences

    }

    public void Pause()
    {
        
    }

    public void Resume()
    {
        
    }

}
