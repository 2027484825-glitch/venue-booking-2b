namespace SM.Domain.ValueObjects;

/// <summary>左闭右开时间区间 [Start, End)。</summary>
public readonly record struct TimeRange(DateTime Start, DateTime End)
{
    public bool Overlaps(TimeRange other) => Start < other.End && other.Start < End;

    public bool Contains(DateTime time) => Start <= time && time < End;

    public TimeSpan Duration => End - Start;
}
