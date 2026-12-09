namespace InvoicePaidWrk.Service.Manager;

public interface IInvoicePaidManager
{
    Task Processar(CancellationToken cancellationToken);
}
