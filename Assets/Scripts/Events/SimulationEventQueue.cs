using System;
using System.Collections.Generic;
using UnityEngine;

public class SimulationEventQueue : MonoBehaviour
{
    public const int MaximumActiveEvents = 3;
    private readonly List<GameEvent> activeEvents = new();
    private Action<GameEvent> onEventAdded;

    public int ActiveCount => activeEvents.Count;
    public bool HasCapacity => ActiveCount < MaximumActiveEvents;

    public bool Contains(GameEvent gameEvent)
    {
        return gameEvent != null && activeEvents.Contains(gameEvent);
    }

    public void Initialize(Action<GameEvent> eventAddedCallback)
    {
        onEventAdded = eventAddedCallback;
        Clear();
    }

    public bool TryAdd(GameEvent gameEvent)
    {
        if (gameEvent == null || !HasCapacity || Contains(gameEvent))
            return false;

        activeEvents.Add(gameEvent);
        onEventAdded?.Invoke(gameEvent);

        return true;
    }

    public bool Remove(GameEvent gameEvent)
    {
        if (gameEvent == null)
            return false;

        return activeEvents.Remove(gameEvent);
    }

    public void Clear()
    {
        activeEvents.Clear();
    }

    private void OnDisable()
    {
        Clear();
    }
}