namespace InvoicePaidWrk.Service.Services;

public interface IAwsSqsClient
{
    Task EnviarMensagem<T>(T body, CancellationToken cancellationToken);
}
