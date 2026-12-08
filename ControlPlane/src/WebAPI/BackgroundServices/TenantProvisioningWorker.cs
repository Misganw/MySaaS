using Application.Interfaces;

namespace WebAPI.BackgroundServices;

public class TenantProvisioningWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TenantProvisioningWorker> _logger;

    public TenantProvisioningWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<TenantProvisioningWorker> logger
    )
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Tenant provisioning worker started.");

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));

        do
        {
            try
            {
                // Create a new dependency injection scope.
                using var scope = _scopeFactory.CreateScope();

                // Resolve the Application service.
                var provisioningService =
                    scope.ServiceProvider.GetRequiredService<ITenantProvisioningService>();

                // Process pending tenant databases.
                await provisioningService.ProcessPendingAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while processing tenant databases.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));

        _logger.LogInformation("Tenant provisioning worker stopped.");
    }
}
