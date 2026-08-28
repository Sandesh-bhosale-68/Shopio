namespace Shopio.Domain.Common
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public T? Data { get; set; }
        public string? ErrorCode { get; set; }
        public string? Message { get; set; }

        public static ApiResponse<T> Ok(T data, string? message = null) =>
            new() { Success = true, Data = data, Message = message };

        public static ApiResponse<T> Fail(string errorCode, string message) =>
            new() { Success = false, ErrorCode = errorCode, Message = message };
    }


    public class Result<T>
    {
        public bool IsSuccess { get; }
        public T? Value { get; }
        public string? ErrorCode { get; }
        public string? ErrorMessage { get; }

        private Result(bool success, T? value, string? errorCode, string? errorMessage)
        {
            IsSuccess = success;
            Value = value;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
        }

        public static Result<T> Success(T value) => new(true, value, null, null);
        public static Result<T> Failure(string errorCode, string errorMessage) => new(false, default, errorCode, errorMessage);
    }

}
