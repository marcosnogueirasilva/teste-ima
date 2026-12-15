using Microsoft.Extensions.Options;
using Oracle.ManagedDataAccess.Client;

namespace InvoicePaidWrk.Service.Manager;

public class InvoicePaidManager(ILogger logger, IInvoicePaidRepository repository, IAwsSqsClient awsSqsClient, IOptions<DatabaseOptions> options) : IInvoicePaidManager
{
    // password comes from the secret (DatabaseOptions__Password), never from appsettings
    private string ComPassword(string connectionString) =>
        string.IsNullOrEmpty(options.Value.Password)
            ? connectionString
            : new OracleConnectionStringBuilder(connectionString) { Password = options.Value.Password }.ConnectionString;

    public async Task Processar(CancellationToken cancellationToken)
    {
        var totalEnviadas = 0;

        foreach (var (name, connectionString) in options.Value.ConnectionStrings)
        {
            var database = new OraDatabase(name, ComPassword(connectionString));
            try
            {
                logger.Trace("TNS: {Tns} ", OracleConfiguration.TnsAdmin);

                var invoices = await repository.BuscarPendentes(database, cancellationToken);
                logger.Trace("{Ora}: {Count} notas pendentes", database.Name, invoices.Count);

                foreach (var invoice in invoices)
                {
                    try
                    {
                        await awsSqsClient.EnviarMensagem(InvoiceBankReturnMessage.DeNota(invoice), cancellationToken);
                        await repository.MarcarEnviada(database, invoice, cancellationToken);
                        totalEnviadas++;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.Error(ex, "{Ora}: erro ao enviar a nota {Invoice}", database.Name, invoice);
                    }
                }

                logger.Info("{Ora}: {Enviadas} de {Total} notas enviadas", database.Name, totalEnviadas, invoices.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.Error(ex, "{Ora}: erro ao ler as notas pagas", database.Name);
            }
        }
    }
}
