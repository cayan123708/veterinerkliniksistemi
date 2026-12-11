namespace VeterinerKlinik.Services
{
    public enum ServiceErrorType
    {
        None = 0,
        Validation = 1,
        NotFound = 2,
        Forbidden = 3,
        Conflict = 4
    }

    public class ServiceResult
    {
        public bool Succeeded { get; init; }
        public string? ErrorMessage { get; init; }
        public ServiceErrorType ErrorType { get; init; }

        public static ServiceResult Ok() => new() { Succeeded = true };

        public static ServiceResult Fail(string message, ServiceErrorType type = ServiceErrorType.Validation)
            => new()
            {
                Succeeded = false,
                ErrorMessage = message,
                ErrorType = type
            };
    }

    public class ServiceResult<T> : ServiceResult
    {
        public T? Data { get; init; }

        public static ServiceResult<T> Ok(T data) => new()
        {
            Succeeded = true,
            Data = data
        };

        public new static ServiceResult<T> Fail(string message, ServiceErrorType type = ServiceErrorType.Validation)
            => new()
            {
                Succeeded = false,
                ErrorMessage = message,
                ErrorType = type
            };
    }
}