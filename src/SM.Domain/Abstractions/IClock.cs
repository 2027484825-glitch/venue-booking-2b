namespace SM.Domain.Abstractions;

public interface IClock
{
    DateTime Now { get; }
}
