namespace SM.Domain.Common;

/// <summary>领域规则被违反时抛出的异常，消息可直接展示给用户。</summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
