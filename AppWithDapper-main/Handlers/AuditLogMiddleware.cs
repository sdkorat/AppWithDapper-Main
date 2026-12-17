using AppWithDapper.Services.Audit;
using System.Text.Json;
using static Microsoft.ApplicationInsights.MetricDimensionNames.TelemetryContext;

namespace AppWithDapper.Handlers
{
    public class AuditLogMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IServiceProvider _serviceProvider;

        public AuditLogMiddleware(RequestDelegate next, IServiceProvider serviceProvider)
        {
            _next = next;
            _serviceProvider = serviceProvider;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            using (var scope = _serviceProvider.CreateScope()) 
            {
                var auditLogService = scope.ServiceProvider.GetRequiredService<IAuditLogService>();
                var userId = context.User.Claims.FirstOrDefault(c => c.Type == "Id")?.Value ?? "Anonymous";
                var ipAddress = context.Connection.RemoteIpAddress?.ToString();

                await _next(context);

                if (context.Response.StatusCode == 200)  
                {
                    await auditLogService.LogAsync(
                        userId,
                        "ACCESS",
                        "HTTP Request",
                        null,
                        JsonSerializer.Serialize(new { Path = context.Request.Path, Query = context.Request.QueryString.ToString() }),
                        ipAddress
                    );
                }
            }
        }
    }
}
