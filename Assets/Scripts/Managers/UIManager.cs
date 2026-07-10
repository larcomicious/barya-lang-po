using UnityEngine;

public class UIManager : MonoBehaviour
{
    // public enum Phase { Planning, Simulation, Settlement }

    [SerializeField] private GameObject planningPhase;
    [SerializeField] private GameObject simulationPhase;
    [SerializeField] private GameObject settlementPhase;

    // private Phase currentPhase = Phase.Planning;

    // void Start()
    // {
    //     ShowPhase(Phase.Planning);
    // }

    private void ShowPhase(GamePhase phase)
    {
        // currentPhase = phase;
        planningPhase.SetActive(phase == GamePhase.Planning);
        simulationPhase.SetActive(phase == GamePhase.Simulation);
        settlementPhase.SetActive(phase == GamePhase.Settlement);
    }

    public void ShowSimulation() => ShowPhase(GamePhase.Simulation);
    public void ShowSettlement() => ShowPhase(GamePhase.Settlement);
    public void ShowPlanning() => ShowPhase(GamePhase.Planning);
}
