namespace KeycloakAuthService.Domain.Common;


public sealed class Result<T>
{
    
    public bool IsSuccess { get; }

    
    public T? Value { get; }

   
    public string? Error { get; }

    private Result(bool isSuccess, T? value, string? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    
    public static Result<T> Success(T value) => new(true, value, null);

   
    public static Result<T> Failure(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            throw new ArgumentException("Error message must be provided.", nameof(error));
        }

        return new Result<T>(false, default, error);
    }
}

