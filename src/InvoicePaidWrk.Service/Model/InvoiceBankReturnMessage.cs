namespace InvoicePaidWrk.Service.Model;

public record InvoiceBankReturnMessage(
    string? Document,
    string? IssueDate,
    string Type,
    string Number,
    string? Serie,
    List<PaymentKey> Payment,
    string InvoiceStatus)
{
    public static InvoiceBankReturnMessage DeNota(PaidInvoice nota) => new(
        nota.Cnpj,
        nota.IssueDate,
        nota.NoteType == "SERVICO" ? "Serviço" : "Produto",
        nota.NoteNumber,
        nota.NoteSeries,
        [new PaymentKey(nota.MovvCod.ToString())],
        "Pago");
}

public record PaymentKey(string Key);
