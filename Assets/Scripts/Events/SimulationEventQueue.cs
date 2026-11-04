using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimulationEventQueue : MonoBehaviour
{
    [SerializeField]
    private float delayBeforeEvent = 0.6f;

    [SerializeField]
    private float delayAfterEvent = 1.2f;

    private readonly Queue<GameEvent> eventQueue = new();
    private Coroutine processingCoroutine;
    private GameEvent currentEvent;
    private Action<GameEvent> onEventReady;

    public bool HasCurrentEvent => currentEvent != null;
    public bool HasQueuedEvents => eventQueue.Count > 0;
    public bool IsBusy => processingCoroutine != null || currentEvent != null || eventQueue.Count > 0;

    public void Initialize(Action<GameEvent> eventReadyCallback)
    {
        onEventReady = eventReadyCallback;
        Clear();
    }

    public void Enqueue(GameEvent gameEvent)
    {
        if (gameEvent == null)
            return;

        eventQueue.Enqueue(gameEvent);

        StartProcessing();
    }

    private void StartProcessing()
    {
        if (processingCoroutine != null)
            return;

        processingCoroutine = StartCoroutine(ProcessQueue());
    }

    private IEnumerator ProcessQueue()
    {
        while (eventQueue.Count > 0)
        {
            yield return new WaitForSeconds(delayBeforeEvent);

            currentEvent = eventQueue.Dequeue();

            onEventReady?.Invoke(currentEvent);

            yield return new WaitUntil(() => currentEvent == null);

            yield return new WaitForSeconds(delayAfterEvent);
        }

        processingCoroutine = null;
    }

    public void MarkCurrentEventResolved()
    {
        currentEvent = null;
    }

    public void Clear()
    {
        eventQueue.Clear();

        currentEvent = null;

        if (processingCoroutine != null)
        {
            StopCoroutine(processingCoroutine);

            processingCoroutine = null;
        }
    }

    private void OnDisable()
    {
        Clear();
    }
}