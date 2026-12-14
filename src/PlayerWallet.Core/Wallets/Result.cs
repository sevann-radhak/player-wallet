using System.Diagnostics.CodeAnalysis;

namespace PlayerWallet.Core.Wallets;

/// <summary>The outcome of a wallet operation. An expected rejection is not an exception.</summary>
public sealed class Result<T>
{
    private Result(T? value, WalletError? error)
    {
        Value = value;
        Error = error;
    }

    public WalletError? Error { get; }

    public bool IsSuccess => Error is null;

    [AllowNull]
    public T Value => IsSuccess
        ? field!
        : throw new InvalidOperationException($"A rejected operation has no value: {Error}.");

    public static Result<T> Success(T value)
    {
        return new(value, null);
    }

    public static Result<T> Failure(WalletError error)
    {
        return new(default, error);
    }
}
