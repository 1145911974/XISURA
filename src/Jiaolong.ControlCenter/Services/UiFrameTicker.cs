using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;

namespace Jiaolong_ControlCenter.Services;

public enum UiFrameRate
{
    Steady = 0,
    High = 1
}

/// <summary>
/// Shared DispatcherQueueTimer-backed UI animation ticker that avoids WinUI's
/// continuous 240Hz VSync CompositionTarget.Rendering wakeup spin on high-refresh displays.
/// Automatically runs at 25ms (~40fps) when any subscriber needs active interpolation,
/// downgrades to 66ms (~15fps) for steady scrolling/holds, and stops completely when idle.
/// </summary>
public sealed class UiFrameTicker
{
    public static readonly TimeSpan HighInterval = TimeSpan.FromMilliseconds(33);
    public static readonly TimeSpan SteadyInterval = TimeSpan.FromMilliseconds(66);

    private static readonly ConditionalWeakTable<DispatcherQueue, UiFrameTicker> Tickers = new();

    private readonly DispatcherQueueTimer timer;
    private readonly Dictionary<object, (Action Callback, UiFrameRate Rate)> subscribers = new(ReferenceEqualityComparer.Instance);
    private readonly List<object> tickSnapshot = new(16);
    private TimeSpan? activeInterval;

    private UiFrameTicker(DispatcherQueue queue)
    {
        timer = queue.CreateTimer();
        timer.IsRepeating = true;
        timer.Tick += OnTimerTick;
    }

    public static UiFrameTicker GetForQueue(DispatcherQueue queue)
    {
        ArgumentNullException.ThrowIfNull(queue);
        return Tickers.GetValue(queue, static q => new UiFrameTicker(q));
    }

    public static TimeSpan? ResolveInterval(int highCount, int steadyCount)
    {
        if (highCount > 0) return HighInterval;
        if (steadyCount > 0) return SteadyInterval;
        return null;
    }

    public void SetSubscription(object owner, Action callback, UiFrameRate rate)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(callback);
        subscribers[owner] = (callback, rate);
        SyncTimerInterval();
    }

    public void Unsubscribe(object owner)
    {
        if (owner is null) return;
        if (subscribers.Remove(owner))
            SyncTimerInterval();
    }

    private void SyncTimerInterval()
    {
        int highCount = 0;
        int steadyCount = 0;
        foreach (var entry in subscribers.Values)
        {
            if (entry.Rate == UiFrameRate.High) highCount++;
            else steadyCount++;
        }

        var nextInterval = ResolveInterval(highCount, steadyCount);
        if (nextInterval == activeInterval) return;

        activeInterval = nextInterval;
        if (nextInterval is { } interval)
        {
            timer.Interval = interval;
            if (!timer.IsRunning) timer.Start();
        }
        else if (timer.IsRunning)
        {
            timer.Stop();
        }
    }

    private void OnTimerTick(DispatcherQueueTimer sender, object args)
    {
        if (subscribers.Count == 0)
        {
            SyncTimerInterval();
            return;
        }

        tickSnapshot.Clear();
        tickSnapshot.AddRange(subscribers.Keys);
        for (int i = 0; i < tickSnapshot.Count; i++)
        {
            var owner = tickSnapshot[i];
            if (subscribers.TryGetValue(owner, out var entry))
                entry.Callback();
        }
    }
}
