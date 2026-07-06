using System.Text;
using System.Text.Json;
using ELearning.Application.Services;

namespace ELearning.API.Middleware;

public class EncryptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<EncryptionMiddleware> _logger;

    public EncryptionMiddleware(RequestDelegate next, ILogger<EncryptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IEncryptionService encryptionService)
    {
        // Skip encryption for non-API calls
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        // Skip encryption for file uploads (multipart/form-data)
        var contentType = context.Request.ContentType;
        if (contentType != null && contentType.Contains("multipart/form-data"))
        {
            await _next(context);
            return;
        }

        // Check if request body is encrypted
        var isRequestEncrypted = context.Request.Headers.ContainsKey("X-Encrypted") &&
                          context.Request.Headers["X-Encrypted"] == "true";

        if (isRequestEncrypted && context.Request.ContentLength > 0)
        {
            // Decrypt request body
            context.Request.EnableBuffering();
            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
            var requestBody = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;

            try
            {
                var encryptedPayload = JsonSerializer.Deserialize<EncryptedPayload>(requestBody, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (encryptedPayload?.Data != null)
                {
                    var decryptedJson = encryptionService.Decrypt(encryptedPayload);
                    var decryptedBytes = Encoding.UTF8.GetBytes(decryptedJson);
                    context.Request.Body = new MemoryStream(decryptedBytes);
                    context.Request.ContentLength = decryptedBytes.Length;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to decrypt request body");
                context.Response.StatusCode = 400;
                await context.Response.WriteAsync("Invalid encrypted payload");
                return;
            }
        }

        // Capture response
        var originalBodyStream = context.Response.Body;
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        await _next(context);

        // Encrypt API responses only if request was encrypted (for 2xx status codes)
        if (isRequestEncrypted && context.Response.StatusCode >= 200 && context.Response.StatusCode < 300)
        {
            responseBody.Seek(0, SeekOrigin.Begin);
            var responseText = await new StreamReader(responseBody).ReadToEndAsync();

            if (!string.IsNullOrEmpty(responseText))
            {
                try
                {
                    var encryptedPayload = encryptionService.Encrypt(responseText);
                    var encryptedJson = JsonSerializer.Serialize(encryptedPayload, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                    var encryptedBytes = Encoding.UTF8.GetBytes(encryptedJson);
                    context.Response.Headers["X-Response-Encrypted"] = "true";
                    context.Response.ContentType = "application/json; charset=utf-8";
                    context.Response.ContentLength = encryptedBytes.Length;
                    context.Response.Body = originalBodyStream;
                    await context.Response.Body.WriteAsync(encryptedBytes);
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to encrypt response body");
                }
            }
        }

        // Write original response if not encrypted
        responseBody.Seek(0, SeekOrigin.Begin);
        await responseBody.CopyToAsync(originalBodyStream);
    }
}

public static class EncryptionMiddlewareExtensions
{
    public static IApplicationBuilder UseEncryption(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<EncryptionMiddleware>();
    }
}
