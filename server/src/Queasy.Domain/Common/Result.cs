using System.Diagnostics.CodeAnalysis;

namespace Queasy.Domain.Common;

/// <summary>
/// Outcome of an operation that can fail for an expected reason (a late answer,
/// a duplicate nickname...). Programming errors still throw.
/// </summary>
public class Result
{
    private static readonly Result SuccessResult = new(null);

    protected Result(DomainError? error) => Error = error;

    public DomainError? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailure => !IsSuccess;

    public static Result Success() => SuccessResult;

    public static Result Failure(DomainError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static implicit operator Result(DomainError error) => Failure(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value)
        : base(null) => _value = value;

    private Result(DomainError error)
        : base(error) { }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot read the value of a failed result ({Error.Code}).");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(DomainError error) => new(error ?? throw new ArgumentNullException(nameof(error)));
}
