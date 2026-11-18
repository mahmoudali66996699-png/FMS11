namespace FMS.Common
{
    public class Result<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }
        public ErrorType ErrorType { get; set; } = ErrorType.None;

        public static Result<T> Ok(T data, string message = "") =>
            new() { Success = true, Data = data, Message = message, ErrorType = ErrorType.None };

        public static Result<T> Fail(string message, ErrorType errorType = ErrorType.Validation) =>
            new() { Success = false, Message = message, ErrorType = errorType };
    }
}