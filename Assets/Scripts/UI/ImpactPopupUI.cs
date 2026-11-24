using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ImpactPopupUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ImpactPopupItem popupPrefab;
    [SerializeField] private RectTransform container;

    [Header("Spawning")]
    [SerializeField] private float spawnInterval = 0.4f;

    private float animationSpeed = 1.0f;

    private struct PopupRequest
    {
        public string Message;
        public string Resource;
        public int Change;
    }

    private readonly Queue<PopupRequest> queue = new();
    private readonly Stack<ImpactPopupItem> pool = new();
    private readonly List<ImpactPopupItem> active = new();

    private Vector2 spawnPosition;
    private Coroutine queueRoutine;

    private void Awake()
    {
        // The prefab's own anchored position is the spawn point.
        spawnPosition =
            ((RectTransform)popupPrefab.transform).anchoredPosition;
    }

    private void OnDisable()
    {
        HideImmediate();
    }

    public void Show(string message, string resource = null, int change = 0)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        queue.Enqueue(new PopupRequest
        {
            Message = message,
            Resource = resource,
            Change = change
        });

        if (queueRoutine == null)
            queueRoutine = StartCoroutine(ProcessQueue());
    }

    public void SetAnimationSpeed(float speed)
    {
        animationSpeed = speed;
    }

    private IEnumerator ProcessQueue()
    {
        float cooldown = 0f;

        while (queue.Count > 0 || active.Count > 0)
        {
            cooldown -= Time.deltaTime * animationSpeed;

            if (queue.Count > 0 && cooldown <= 0f)
            {
                Spawn(queue.Dequeue());
                cooldown = spawnInterval;
            }

            yield return null;
        }

        queueRoutine = null;
    }

    private void Spawn(PopupRequest request)
    {
        ImpactPopupItem item = GetFromPool();

        // Newest popup draws on top of older ones.
        item.transform.SetAsLastSibling();

        active.Add(item);

        item.Play(
            request.Message,
            request.Resource,
            request.Change,
            spawnPosition,
            Release,
            animationSpeed
        );
    }

    private ImpactPopupItem GetFromPool()
    {
        if (pool.Count > 0)
            return pool.Pop();

        ImpactPopupItem item = Instantiate(popupPrefab, container, false);
        item.gameObject.SetActive(false);
        return item;
    }

    private void Release(ImpactPopupItem item)
    {
        active.Remove(item);
        pool.Push(item);
    }

    public void HideImmediate()
    {
        if (queueRoutine != null)
        {
            StopCoroutine(queueRoutine);
            queueRoutine = null;
        }

        queue.Clear();

        foreach (ImpactPopupItem item in active)
        {
            item.ResetImmediate();
            pool.Push(item);
        }

        active.Clear();
    }
}