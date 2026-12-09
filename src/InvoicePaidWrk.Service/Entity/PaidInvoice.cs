namespace InvoicePaidWrk.Service.Entity;

public record PaidInvoice(
    string Ora,
    long MovvSnseClioCod,
    long MovvSnseCod,
    long MovvCod,
    long MovvClioCod,
    string? Cnpj,
    string NoteNumber,
    string? NoteSeries,
    string NoteType,
    string? IssueDate);
