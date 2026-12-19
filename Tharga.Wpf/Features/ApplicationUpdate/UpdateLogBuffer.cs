namespace Tharga.Wpf.ApplicationUpdate;

/// <summary>
/// Thread-safe log of update messages that keeps only the most recent entries.
/// </summary>
internal sealed class UpdateLogBuffer
{
    private readonly Queue<string> _entries = new();
    private readonly object _sync = new();

    public UpdateLogBuffer(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        Capacity = capacity;
    }

    public int Capacity { get; }

    public void Add(string entry)
    {
        lock (_sync)
        {
            _entries.Enqueue(entry);
            while (_entries.Count > Capacity) _entries.Dequeue();
        }
    }

    /// <summary>
    /// A copy of the current entries, oldest first, safe to enumerate while other threads add.
    /// </summary>
    public string[] Snapshot()
    {
        lock (_sync)
        {
            return _entries.ToArray();
        }
    }
}
