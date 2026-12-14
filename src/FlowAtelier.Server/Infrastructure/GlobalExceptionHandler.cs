using Microsoft.AspNetCore.Diagnostics;

namespace FlowAtelier.Server.Infrastructure;

/// <summary>
/// 全局异常处理：向前端返回统一中文提示，绝不暴露异常堆栈、表名、端口号或连接字符串（8.2.3）。
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is AppException appEx)
        {
            httpContext.Response.StatusCode = appEx.StatusCode;
            await httpContext.Response.WriteAsJsonAsync(new
            {
                code = appEx.Code,
                message = appEx.Message,
                details = appEx.Details,
                traceId = httpContext.TraceIdentifier
            }, cancellationToken);
            return true;
        }

        _logger.LogError(exception, "未处理异常 TraceId={TraceId}", httpContext.TraceIdentifier);
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(new
        {
            code = "INTERNAL_ERROR",
            message = "系统处理请求时发生异常，请稍后重试。",
            traceId = httpContext.TraceIdentifier
        }, cancellationToken);
        return true;
    }
}
