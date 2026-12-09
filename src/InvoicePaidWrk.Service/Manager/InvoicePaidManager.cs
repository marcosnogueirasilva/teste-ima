using Microsoft.Extensions.Options;

namespace InvoicePaidWrk.Service.Manager;

public class InvoicePaidManager(ILogger logger, IInvoicePaidRepository repository, IAwsSqsClient awsSqsClient, IOptions<DatabaseOptions> options) : IInvoicePaidManager
{
    public async Task Processar(CancellationToken cancellationToken)
    {
        foreach (var (name, connectionString) in options.Value.ConnectionStrings)
        {
            var database = new OraDatabase(name, connectionString);
            try
            {
                var invoices = await repository.BuscarPendentes(database, cancellationToken);
                logger.Trace("{Ora}: {Count} pending invoices", database.Name, invoices.Count);

                foreach (var invoice in invoices)
                {
                    try
                    {
                        await awsSqsClient.EnviarMensagem(InvoiceBankReturnMessage.DeNota(invoice), cancellationToken);
                        await repository.MarcarEnviada(database, invoice, cancellationToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.Error(ex, "{Ora}: error sending invoice {Invoice}", database.Name, invoice);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.Error(ex, "{Ora}: error reading paid invoices", database.Name);
            }
        }
    }
}
