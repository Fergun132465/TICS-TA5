using System;
using UnityEngine;

public class WorkManager : MonoBehaviour
{
    public static WorkManager Instance { get; private set; }

    public WorkState State { get; private set; } = WorkState.AwaitingCV;
    public string PlayerName { get; private set; } = string.Empty;
    public bool IsHired { get; private set; }
    public bool ShovelAchievementUnlocked { get; private set; }
    public EquippedTool EquippedTool { get; private set; }
    public bool IsMixWet { get; private set; }
    public bool IsBucketFull { get; private set; }
    public int Deliveries { get; private set; }

    public event Action StateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public bool TryHire(string submittedName)
    {
        if (State != WorkState.AwaitingCV || IsHired) return false;
        string cleanName = submittedName == null ? string.Empty : submittedName.Trim();
        if (string.IsNullOrWhiteSpace(cleanName)) return false;

        PlayerName = cleanName;
        IsHired = true;
        State = WorkState.CollectShovel;
        NotifyChanged();
        return true;
    }

    public bool TryCollectShovel()
    {
        if (State != WorkState.CollectShovel || EquippedTool != EquippedTool.None) return false;
        EquippedTool = EquippedTool.Shovel;
        State = WorkState.MixConcrete;
        bool first = !ShovelAchievementUnlocked;
        ShovelAchievementUnlocked = true;
        NotifyChanged();
        return first;
    }

    public bool CanMix => State == WorkState.MixConcrete && EquippedTool == EquippedTool.Shovel && !IsMixWet;

    public bool CompleteMix()
    {
        if (!CanMix) return false;
        IsMixWet = true;
        State = WorkState.CollectBucket;
        NotifyChanged();
        return true;
    }

    public bool TryCollectBucket()
    {
        if (State != WorkState.CollectBucket || !IsMixWet || EquippedTool != EquippedTool.Shovel) return false;
        EquippedTool = EquippedTool.EmptyBucket;
        State = WorkState.FillBucket;
        NotifyChanged();
        return true;
    }

    public bool TryFillBucket()
    {
        if (State != WorkState.FillBucket || !IsMixWet || EquippedTool != EquippedTool.EmptyBucket) return false;
        IsBucketFull = true;
        EquippedTool = EquippedTool.FullBucket;
        State = WorkState.DeliverConcrete;
        NotifyChanged();
        return true;
    }

    public bool TryDeliverBucket()
    {
        if (State != WorkState.DeliverConcrete || !IsBucketFull || EquippedTool != EquippedTool.FullBucket) return false;
        Deliveries++;
        IsBucketFull = false;
        IsMixWet = false;
        EquippedTool = EquippedTool.None;
        State = WorkState.CollectShovel;
        NotifyChanged();
        return true;
    }

    public void ResetSession()
    {
        State = WorkState.AwaitingCV;
        PlayerName = string.Empty;
        IsHired = false;
        ShovelAchievementUnlocked = false;
        EquippedTool = EquippedTool.None;
        IsMixWet = false;
        IsBucketFull = false;
        Deliveries = 0;
        NotifyChanged();
    }

    private void NotifyChanged() => StateChanged?.Invoke();
}
