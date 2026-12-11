using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Encryption.Core.Exceptions;

namespace Encryption.Core.Helpers
{
    /// <summary>
    /// Her controller eylemi ve her servis metodu bununla sarılır: başlangıç ve
    /// bitiş günlüğe yazılır, beklenmeyen hatalar tek bir hata tipine çevrilir ve
    /// aynı hata iki kez günlüğe düşmez.
    /// </summary>
    public static class MethodExecutor
    {
        private const string ExceptionLoggedKey = "Encryption.ExceptionLogged";

        public static async Task<T> ExecuteAsync<T>(Func<Task<T>> operation, ILogger logger, IHttpContextAccessor httpContextAccessor, string operationName)
        {
            var httpContext = httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No active HTTP request found");

            try
            {
                logger.LogInformation("{operationName} started at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);

                var result = await operation();

                logger.LogInformation("{operationName} completed successfully at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);

                return result;
            }
            catch (OperationCanceledException) when (httpContext.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (EncryptionException ex)
            {
                LogException(ex, logger, httpContext, operationName);
                throw;
            }
            catch (FormatException ex)
            {
                LogException(ex, logger, httpContext, operationName);
                throw;
            }
            catch (ArgumentException ex)
            {
                LogException(ex, logger, httpContext, operationName);
                throw;
            }
            catch (Exception ex)
            {
                var exception = new EncryptionException(ErrorCodes.InternalServerError, $"{operationName} could not be completed.", 500, ex);

                LogException(exception, logger, httpContext, operationName);

                throw exception;
            }
        }

        public static Task RunAsync(Func<Task> operation, ILogger logger, IHttpContextAccessor httpContextAccessor, string operationName) =>
            ExecuteAsync<object?>(async () => { await operation(); return null; }, logger, httpContextAccessor, operationName);

        private static void LogException(Exception exception, ILogger logger, HttpContext httpContext, string operationName)
        {
            if (exception is EncryptionException apiException)
                apiException.errorModel.CorrelationId = httpContext.TraceIdentifier;

            Exception? currentException = exception;

            while (currentException != null)
            {
                if (currentException.Data[ExceptionLoggedKey] is true)
                {
                    exception.Data[ExceptionLoggedKey] = true;
                    return;
                }

                currentException = currentException.InnerException;
            }

            var statusCode = exception switch
            {
                EncryptionException encryptionException => encryptionException.errorModel.StatusCode,
                BadHttpRequestException badRequest => badRequest.StatusCode,
                FormatException => StatusCodes.Status400BadRequest,
                ArgumentException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };

            if (statusCode >= 400 && statusCode < 500)
            {
                logger.LogWarning(exception, "{operationName} rejected at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);
            }
            else
            {
                logger.LogError(exception, "{operationName} failed at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);
            }

            exception.Data[ExceptionLoggedKey] = true;
        }
    }
}
