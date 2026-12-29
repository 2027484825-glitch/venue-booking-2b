using SM.Domain.Abstractions;

namespace SM.Infrastructure.Common;

public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}
