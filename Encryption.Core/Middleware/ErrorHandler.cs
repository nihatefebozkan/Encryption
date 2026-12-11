using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Encryption.Core.Exceptions;
using Encryption.Domain.Models;

namespace Encryption.Core.Middleware
{
    /// <summary>
    /// Beklenen hatalar standart zarfa çevrilir; beklenmeyenler 500 olarak
    /// günlüğe yazılır ve dışarıya ayrıntı sızdırmaz.
    /// </summary>
    public class ErrorHandler(RequestDelegate next, ILogger<ErrorHandler> logger)
    {
        private const string ExceptionLoggedKey = "Encryption.ExceptionLogged";

        public async Task Invoke(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                return;
            }
            catch (EncryptionException ex)
            {
                LogException(ex, context, ex.errorModel.StatusCode);

                if (context.Response.HasStarted)
                    throw;

                var error = ex.errorModel;
                error.CorrelationId = context.TraceIdentifier;
                await WriteAsync(context, error);
            }
            catch (FormatException ex)
            {
                // Convert.FromHexString: şifreli metinde hex olmayan karakter var.
                LogException(ex, context, StatusCodes.Status400BadRequest);

                if (context.Response.HasStarted)
                    throw;

                await WriteAsync(context, new ErrorModel(
                    ErrorCodes.InvalidHex,
                    "The ciphertext may only contain the characters 0-9 and A-F.",
                    StatusCodes.Status400BadRequest)
                {
                    CorrelationId = context.TraceIdentifier
                });
            }
            catch (ArgumentException ex)
            {
                LogException(ex, context, StatusCodes.Status400BadRequest);

                if (context.Response.HasStarted)
                    throw;

                await WriteAsync(context, new ErrorModel(
                    ErrorCodes.BadRequest, ex.Message, StatusCodes.Status400BadRequest)
                {
                    CorrelationId = context.TraceIdentifier
                });
            }
            catch (Exception ex)
            {
                LogException(ex, context, StatusCodes.Status500InternalServerError);

                if (context.Response.HasStarted)
                    throw;

                await WriteAsync(context, new ErrorModel(
                    ErrorCodes.InternalServerError, "Internal Server Error", StatusCodes.Status500InternalServerError)
                {
                    CorrelationId = context.TraceIdentifier
                });
            }
        }

        private static async Task WriteAsync(HttpContext context, ErrorModel error)
        {
            context.Response.StatusCode = error.StatusCode;
            context.Response.ContentType = "application/json";

            var response = new ResponseModel<object> { Success = false, Result = null, Error = error };
            await context.Response.WriteAsJsonAsync(response, cancellationToken: context.RequestAborted);
        }

        private void LogException(Exception exception, HttpContext context, int statusCode)
        {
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

            if (statusCode >= 400 && statusCode < 500)
            {
                logger.LogWarning(exception, "Request rejected at {Method} {Path}. CorrelationId: {CorrelationId}", context.Request.Method, context.Request.Path, context.TraceIdentifier);
            }
            else
            {
                logger.LogError(exception, "Request failed at {Method} {Path}. CorrelationId: {CorrelationId}", context.Request.Method, context.Request.Path, context.TraceIdentifier);
            }

            exception.Data[ExceptionLoggedKey] = true;
        }
    }
}
