namespace FlowAtelier.Server.Infrastructure;

public sealed class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }
    public object? Details { get; }

    public AppException(int statusCode, string code, string message, object? details = null)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        Details = details;
    }

    public static AppException BadRequest(string message, string code = "BAD_REQUEST") =>
        new(StatusCodes.Status400BadRequest, code, message);

    public static AppException Unauthorized(string message = "请先登录后再访问。", string code = "AUTH_REQUIRED") =>
        new(StatusCodes.Status401Unauthorized, code, message);

    public static AppException Forbidden(string message = "您没有权限执行此操作。", string code = "FORBIDDEN") =>
        new(StatusCodes.Status403Forbidden, code, message);

    public static AppException NotFound(string message = "请求的资源不存在。", string code = "NOT_FOUND") =>
        new(StatusCodes.Status404NotFound, code, message);

    public static AppException Conflict(string message, string code = "CONFLICT", object? details = null) =>
        new(StatusCodes.Status409Conflict, code, message, details);
}
