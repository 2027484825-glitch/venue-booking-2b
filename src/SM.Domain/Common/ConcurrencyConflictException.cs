namespace SM.Domain.Common;

/// <summary>并发冲突（RowVersion 不匹配）时由基础设施层转换为该异常。</summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message) : base(message)
    {
    }
}
