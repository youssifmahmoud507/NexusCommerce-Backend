using System;
using System.Collections.Generic;
using System.Text;

namespace NexusCommerce.Domain.SharedKernel;


/// <summary>Immutable outcome of an expected operation. Expected failures are values, not exceptions.</summary>
public class Result
{
    private readonly Error? _error;
    protected Result(bool isSuccess, Error? error)
    {
        if (isSuccess)
        {
            if (error is not null)
                throw new ArgumentException("A successful result cannot carry an error.", nameof(error));
        }
        else
        {
            if (error is null)
                throw new ArgumentException("A failed result must carry an error.", nameof(error));
            if (string.IsNullOrWhiteSpace(error.Code))
                throw new ArgumentException("An error must have a non-empty code.", nameof(error));
        }

        IsSuccess = isSuccess;
        _error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    /// <summary>Only valid on a failure. Reading it on a success is a programming error.</summary>
    public Error Error => IsFailure
        ? _error!
        : throw new InvalidOperationException("A successful result has no error.");

    public static Result Success() => new(true, null);

    public static Result<T> Success<T>(T value) => new(value, true, null);

    public static Result Failure(Error error) => new(false, error);

    public static Result<T> Failure<T>(Error error) => new(default, false, error);

    public TOut Match<TOut>(Func<TOut> onSuccess, Func<Error, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return IsSuccess ? onSuccess() : onFailure(Error);
    }
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, bool isSuccess, Error? error) : base(isSuccess, error)
    {
        _value = value;
    }

    /// <summary>Only valid on a success. Reading it on a failure is a programming error.</summary>
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("A failed result has no value.");

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Error, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return IsSuccess ? onSuccess(_value!) : onFailure(Error);
    }
}
