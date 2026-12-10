using Microsoft.Extensions.Options;

namespace InvoicePaidWrk.Service.Manager;

public class InvoicePaidManager(ILogger logger, IInvoicePaidRepository repository, IAwsSqsClient awsSqsClient, IOptions<DatabaseOptions> options) : IInvoicePaidManager
{
    public async Task Processar(CancellationToken cancellationToken)
    {
        var totalEnviadas = 0;
        var totalFalhas = 0;

        foreach (var (name, connectionString) in options.Value.ConnectionStrings)
        {
            var database = new OraDatabase(name, connectionString);
            try
            {
                var invoices = await repository.BuscarPendentes(database, cancellationToken);
                logger.Trace("{Ora}: {Count} notas pendentes", database.Name, invoices.Count);

                var enviadas = 0;

                foreach (var invoice in invoices)
                {
                    try
                    {
                        await awsSqsClient.EnviarMensagem(InvoiceBankReturnMessage.DeNota(invoice), cancellationToken);
                        await repository.MarcarEnviada(database, invoice, cancellationToken);
                        enviadas++;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.Error(ex, "{Ora}: erro ao enviar a nota {Invoice}", database.Name, invoice);
                    }
                }

                var falhas = invoices.Count - enviadas;
                totalEnviadas += enviadas;
                totalFalhas += falhas;
                logger.Info("{Ora}: {Enviadas} de {Total} notas enviadas ({Falhas} com falha)", database.Name, enviadas, invoices.Count, falhas);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.Error(ex, "{Ora}: erro ao ler as notas pagas", database.Name);
            }
        }

        logger.Info("Processamento finalizado: {Enviadas} notas enviadas, {Falhas} com falha", totalEnviadas, totalFalhas);
    }
}
