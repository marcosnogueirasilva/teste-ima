using Microsoft.Extensions.Options;

namespace InvoicePaidWrk.Service.Worker;

public class InvoicePaidWorker(ILogger logger, IOptions<WorkerSettings> workerSettings, IInvoicePaidManager manager) : BackgroundService
{
    private readonly WorkerSettings workerSettings = workerSettings.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            logger.Trace("InvoicePaid Worker em execução às: {Date}", DateTimeOffset.Now);

            await manager.Processar(stoppingToken);

            await Task.Delay(workerSettings.Delay, stoppingToken);
        }
    }
}
