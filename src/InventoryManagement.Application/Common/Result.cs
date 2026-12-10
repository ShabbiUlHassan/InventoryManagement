namespace InventoryManagement.Application.Common;

public class Result
{
    public bool IsSuccess { get; }
    public string? Error { get; }
    public IReadOnlyList<string> Errors { get; }

    protected Result(bool isSuccess, string? error, IReadOnlyList<string>? errors = null)
    {
        IsSuccess = isSuccess;
        Error = error;
        Errors = errors ?? Array.Empty<string>();
    }

    public static Result Success() => new(true, null);
    public static Result Failure(string error) => new(false, error);
    public static Result Failure(IReadOnlyList<string> errors) => new(false, null, errors);
}

public class Result<T> : Result
{
    public T? Value { get; }

    private Result(T value) : base(true, null) => Value = value;
    private Result(string error) : base(false, error) => Value = default;
    private Result(IReadOnlyList<string> errors) : base(false, null, errors) => Value = default;

    public static Result<T> Success(T value) => new(value);
    public static new Result<T> Failure(string error) => new(error);
    public static new Result<T> Failure(IReadOnlyList<string> errors) => new(errors);
}