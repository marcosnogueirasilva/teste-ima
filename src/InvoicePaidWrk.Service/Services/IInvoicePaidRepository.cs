namespace InvoicePaidWrk.Service.Services;

public interface IInvoicePaidRepository
{
    Task<List<PaidInvoice>> BuscarPendentes(OraDatabase database, CancellationToken cancellationToken);

    Task MarcarEnviada(OraDatabase database, PaidInvoice invoice, CancellationToken cancellationToken);
}
