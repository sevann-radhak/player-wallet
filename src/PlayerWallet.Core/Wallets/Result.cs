namespace PlayerWallet.Core.Wallets;

/// <summary>The outcome of a wallet operation. An expected rejection is not an exception.</summary>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T? value, WalletError? error)
    {
        _value = value;
        Error = error;
    }

    public WalletError? Error { get; }

    public bool IsSuccess => Error is null;

    public T Value => IsSuccess
        ? _value!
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
