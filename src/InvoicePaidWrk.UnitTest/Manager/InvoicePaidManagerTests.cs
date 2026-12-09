using InvoicePaidWrk.Service.Entity;
using InvoicePaidWrk.Service.Manager;
using InvoicePaidWrk.Service.Model;
using InvoicePaidWrk.Service.Services;
using Microsoft.Extensions.Options;
using Moq;
using NLog;

namespace InvoicePaidWrk.UnitTest.Manager;

[TestClass]
public class InvoicePaidManagerTests
{
    private static readonly OraDatabase Ora1 = new("ORA1", "");
    private static readonly OraDatabase Ora2 = new("ORA2", "");

    private static PaidInvoice Invoice(long movv) => new("x", 1, 2, movv, 4, "123", "10", "1", "SERVICO", "2026-10-12");

    private static (InvoicePaidManager Sut, Mock<IInvoicePaidRepository> Repo, Mock<IAwsSqsClient> Sqs) Create()
    {
        var repo = new Mock<IInvoicePaidRepository>();
        var sqs = new Mock<IAwsSqsClient>();
        var settings = Options.Create(new DatabaseOptions { ConnectionStrings = new() { [Ora1.Name] = "", [Ora2.Name] = "" } });
        return (new InvoicePaidManager(new Mock<ILogger>().Object, repo.Object, sqs.Object, settings), repo, sqs);
    }

    [TestMethod]
    public async Task Processar_DeveEnviarEMarcarCadaNotaPendenteEmTodasAsOras()
    {
        var (sut, repo, sqs) = Create();
        repo.Setup(r => r.BuscarPendentes(Ora1, default)).ReturnsAsync([Invoice(1)]);
        repo.Setup(r => r.BuscarPendentes(Ora2, default)).ReturnsAsync([Invoice(2)]);

        await sut.Processar(default);

        sqs.Verify(s => s.EnviarMensagem(It.IsAny<InvoiceBankReturnMessage>(), default), Times.Exactly(2));
        repo.Verify(r => r.MarcarEnviada(Ora1, Invoice(1), default), Times.Once);
        repo.Verify(r => r.MarcarEnviada(Ora2, Invoice(2), default), Times.Once);
    }

    [TestMethod]
    public async Task Processar_QuandoEnvioFalha_NaoDeveMarcarENaoInterromperAsDemais()
    {
        var (sut, repo, sqs) = Create();
        repo.Setup(r => r.BuscarPendentes(Ora1, default)).ReturnsAsync([Invoice(1), Invoice(2)]);
        repo.Setup(r => r.BuscarPendentes(Ora2, default)).ReturnsAsync([]);
        sqs.Setup(s => s.EnviarMensagem(It.Is<InvoiceBankReturnMessage>(m => m.Payment[0].Key == "1"), default)).ThrowsAsync(new InvalidOperationException());

        await sut.Processar(default);

        repo.Verify(r => r.MarcarEnviada(Ora1, Invoice(1), default), Times.Never);
        repo.Verify(r => r.MarcarEnviada(Ora1, Invoice(2), default), Times.Once);
    }

    [TestMethod]
    public async Task Processar_QuandoUmaOraFalha_DeveProcessarAsOutras()
    {
        var (sut, repo, sqs) = Create();
        repo.Setup(r => r.BuscarPendentes(Ora1, default)).ThrowsAsync(new InvalidOperationException());
        repo.Setup(r => r.BuscarPendentes(Ora2, default)).ReturnsAsync([Invoice(2)]);

        await sut.Processar(default);

        repo.Verify(r => r.MarcarEnviada(Ora2, Invoice(2), default), Times.Once);
    }

    [TestMethod]
    public void DeNota_DeveMontarMensagemDeRetornoBancario()
    {
        var json = JsonSerializer.Serialize(InvoiceBankReturnMessage.DeNota(Invoice(7)), JsonSerializerOptions.Web);

        Assert.AreEqual(
            """{"document":"123","issueDate":"2026-10-12","type":"Servi\u00E7o","number":"10","serie":"1","payment":[{"key":"7"}],"invoiceStatus":"Pago"}""",
            json);
    }
}
