namespace WMS_Warehouse_Management_System.Services;

public enum ServiceError
{
    None,
    Invalid,
    NotFound,
    Conflict
}

public sealed record ServiceResult<T>(T? Value, ServiceError Error = ServiceError.None, string? Message = null)
{
    public bool Succeeded => Error == ServiceError.None;

    public static ServiceResult<T> Success(T value) => new(value);

    public static ServiceResult<T> Failure(ServiceError error, string? message = null)
        => new(default, error, message);
}
