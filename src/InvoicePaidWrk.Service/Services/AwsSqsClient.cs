using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Options;

namespace InvoicePaidWrk.Service.Services;

public class AwsSqsClient(ILogger logger, IOptions<AwsSqsSettings> awsSettings, Lazy<IAmazonSQS> amazonSQS) : IAwsSqsClient
{
    private readonly AwsSqsSettings awsSettings = awsSettings.Value;

    public async Task EnviarMensagem<T>(T body, CancellationToken cancellationToken)
    {
        var request = new SendMessageRequest
        {
            QueueUrl = $"{awsSettings.QueueUrl}{awsSettings.QueueName}",
            MessageBody = JsonSerializer.Serialize(body, JsonSerializerOptions.Web)
        };

        logger.Trace("Enviando mensagem ao SQS: {Request}", JsonSerializer.Serialize(request));

        await amazonSQS.Value.SendMessageAsync(request, cancellationToken);
    }
}
