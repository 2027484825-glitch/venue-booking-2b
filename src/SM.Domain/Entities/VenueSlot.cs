using SM.Domain.Common;

namespace SM.Domain.Entities;

public class VenueSlot
{
    public int Id { get; private set; }
    public int VenueId { get; private set; }
    public DateTime StartTime { get; private set; }
    public DateTime EndTime { get; private set; }
    public int Capacity { get; private set; }
    public int OccupiedCount { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();
    public Venue Venue { get; private set; } = null!;

    private VenueSlot()
    {
    }

    public VenueSlot(int venueId, DateTime startTime, DateTime endTime, int capacity)
    {
        if (venueId <= 0)
        {
            throw new DomainException("场地编号无效。");
        }

        if (endTime <= startTime)
        {
            throw new DomainException("时段结束时间必须晚于开始时间。");
        }

        if (endTime - startTime != TimeSpan.FromHours(1))
        {
            throw new DomainException("时段必须为 1 小时切片。");
        }

        if (capacity <= 0)
        {
            throw new DomainException("时段容量必须大于 0。");
        }

        VenueId = venueId;
        StartTime = startTime;
        EndTime = endTime;
        Capacity = capacity;
    }

    public bool IsFull => OccupiedCount >= Capacity;

    public int Remaining => Capacity - OccupiedCount;

    public bool IsStarted(DateTime now) => now >= StartTime;

    public bool IsEnded(DateTime now) => now >= EndTime;

    public void EnsureBookable(DateTime now)
    {
        if (IsStarted(now))
        {
            throw new DomainException("该时段已开场，无法预约。");
        }
    }

    public void EnsureCapacity(int count)
    {
        if (count <= 0)
        {
            throw new DomainException("占位人数必须大于 0。");
        }

        if (count > Remaining)
        {
            throw new DomainException("该时段已满，请选择其他时段。");
        }
    }

    public void Reserve(int count)
    {
        EnsureCapacity(count);
        OccupiedCount += count;
    }

    public void Release(int count)
    {
        if (count <= 0)
        {
            throw new DomainException("释放人数必须大于 0。");
        }

        if (OccupiedCount < count)
        {
            throw new DomainException("时段占用人数异常，无法释放。");
        }

        OccupiedCount -= count;
    }
}
