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
            new List<EventConsequence> {loseCapital},
            "Paid an LTFRB fine."
        );
        EventChoice dispute = new EventChoice(
            "Dispute.",
            new List<EventConsequence> {loseTrust},
            "Disputed the LTFRB checkpoint."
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

    public GameEvent GetNextEvent(Jeepney targetJeepney)
    {
        if (events.Count == 0)
            return null;
        
        // choose an event
        currentEvent = events[0]; // for now, speific event

        if (targetJeepney != null)
        {
            currentEvent.TargetJeepney = targetJeepney;
        }
        
        eventActive = true;
        
        Debug.Log("curent event: " + currentEvent.Title);
        
        return currentEvent;
    }

    public (List<EventConsequence>, string) ChooseOption(int index)
    {
        Debug.Log($"Player selected: {currentEvent.Choices[index].Text}");
        // return option consequences
        return (currentEvent.Choices[index].Consequences, currentEvent.Choices[index].Summary);

    }

    public void ApplyConsequence(EventConsequence consequence)
    {
        
    }

    public void Pause()
    {
        
    }

    public void Resume()
    {
        
    }

}
