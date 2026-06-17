namespace Mikaela.Prestamos.Api.DTOs
{
    public class ApiResponse<T>
    {
        public T? Data { get; set; }
        public bool Success { get; set; }
        public string? Message { get; set; }
        public string? Error { get; set; }
        public string? TraceId { get; set; }

        public static ApiResponse<T> Ok(T data, string? message = null)
            => new() { Data = data, Success = true, Message = message };

        public static ApiResponse<T> Failure(string error, string? traceId = null)
            => new() { Success = false, Error = error, TraceId = traceId };
    }

    public class ApiResponse
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public string? Error { get; set; }
        public string? TraceId { get; set; }

        public static ApiResponse Ok(string? message = null)
            => new() { Success = true, Message = message };

        public static ApiResponse Failure(string error, string? traceId = null)
            => new() { Success = false, Error = error, TraceId = traceId };
    }
}
