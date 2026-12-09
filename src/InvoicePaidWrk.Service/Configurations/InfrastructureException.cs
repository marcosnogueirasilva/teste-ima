using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace InvoicePaidWrk.Service.Configurations;

[Serializable]
public class InfrastructureException : Exception
{
    public InfrastructureException(string message) : base(message) { }

    public InfrastructureException(Exception innerException)
        : base("Houve um erro na camada de infraestrutura, verifique a exceção interna para obter mais informações", innerException)
    {
    }
    public InfrastructureException(string msg, Exception innerException) : base($"Houve um erro na camada de infraestrutura. {msg}", innerException)
    {
    }

    [ExcludeFromCodeCoverage]
    protected InfrastructureException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
    }

}