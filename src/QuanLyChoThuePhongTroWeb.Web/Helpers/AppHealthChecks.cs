using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Persistence;

namespace QuanLyChoThuePhongTroWeb.Web.Helpers
{
    // GET /healthz cho Azure App Service Health check: 200 "Healthy" khi web chạy và kết nối được PostgreSQL,
    // 503 "Unhealthy" khi không. Không cần đăng nhập, chỉ trả một chữ, không lộ chi tiết lỗi hay cấu hình.
    public static class AppHealthChecks
    {
        public const string Path = "/healthz";

        public static IServiceCollection AddAppHealthChecks(this IServiceCollection services)
        {
            services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
            return services;
        }

        public static IEndpointConventionBuilder MapAppHealthChecks(this IEndpointRouteBuilder endpoints) =>
            endpoints.MapHealthChecks(Path).AllowAnonymous().DisableRateLimiting();
    }

    public sealed class DatabaseHealthCheck : IHealthCheck
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

        private readonly IDatabaseHealthProbe _probe;

        public DatabaseHealthCheck(IDatabaseHealthProbe probe)
        {
            _probe = probe;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(Timeout);
            try
            {
                return await _probe.CanConnectAsync(cts.Token)
                    ? HealthCheckResult.Healthy()
                    : HealthCheckResult.Unhealthy("Không kết nối được cơ sở dữ liệu.");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return HealthCheckResult.Unhealthy("Kết nối cơ sở dữ liệu quá thời gian.");
            }
        }
    }
}
