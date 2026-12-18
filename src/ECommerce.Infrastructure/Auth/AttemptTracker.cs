using System.Collections.Concurrent;
using ECommerce.Application.Interfaces;

namespace ECommerce.Infrastructure.Auth;

public class AttemptTracker : IAttemptTracker
{
    private const int MaxFailures = 3;
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);
    private const int SweepThreshold = 10_000;
    private const int MaxEntries = 100_000;

    private sealed class Entry
    {
        public int Failures;
        public DateTime LastFailureUtc;
        public DateTime? LockedUntilUtc;
    }

    private readonly ConcurrentDictionary<string, Entry> _entries = new();
    private long _nextSweepTicks;

    public TimeSpan? GetRemainingLock(string key)
    {
        if (!_entries.TryGetValue(key, out var entry)) return null;
        lock (entry)
        {
            var now = DateTime.UtcNow;
            if (entry.LockedUntilUtc is { } until && until > now)
                return until - now;
            return null;
        }
    }

    public bool RegisterFailure(string key)
    {
        var now = DateTime.UtcNow;
        SweepIfNeeded(now);

        // Saldirgan sonsuz farkli anahtar uretip belegi sisirmesin
        if (!_entries.ContainsKey(key) && _entries.Count >= MaxEntries)
            return false;

        var entry = _entries.GetOrAdd(key, _ => new Entry());
        lock (entry)
        {
            var lockExpired = entry.LockedUntilUtc is { } until && until <= now;
            var windowExpired = entry.LockedUntilUtc is null && now - entry.LastFailureUtc > LockDuration;
            if (lockExpired || windowExpired)
            {
                entry.Failures = 0;
                entry.LockedUntilUtc = null;
            }

            if (entry.LockedUntilUtc is not null)
                return true;

            entry.Failures++;
            entry.LastFailureUtc = now;
            if (entry.Failures >= MaxFailures)
            {
                entry.LockedUntilUtc = now + LockDuration;
                return true;
            }
            return false;
        }
    }

    public void Reset(string key) => _entries.TryRemove(key, out _);

    private void SweepIfNeeded(DateTime now)
    {
        if (_entries.Count < SweepThreshold) return;

        var next = Interlocked.Read(ref _nextSweepTicks);
        if (now.Ticks < next) return;
        if (Interlocked.CompareExchange(ref _nextSweepTicks, now.AddMinutes(1).Ticks, next) != next) return;

        foreach (var pair in _entries)
        {
            var e = pair.Value;
            var expired = e.LockedUntilUtc is { } until
                ? until <= now
                : now - e.LastFailureUtc > LockDuration;
            if (expired) _entries.TryRemove(pair.Key, out _);
        }
    }
}
