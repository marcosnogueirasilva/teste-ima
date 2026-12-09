using System.Diagnostics.CodeAnalysis;

namespace InvoicePaidWrk.Service.Configurations;

[ExcludeFromCodeCoverage]
public sealed class AwsSqsSettings
{
    public string QueueUrl { get; set; } = default!;

    public string QueueName { get; set; } = default!;
}
