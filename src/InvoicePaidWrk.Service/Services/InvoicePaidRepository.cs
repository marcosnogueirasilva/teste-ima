using Microsoft.Extensions.Options;
using Oracle.ManagedDataAccess.Client;

namespace InvoicePaidWrk.Service.Services;

public class InvoicePaidRepository(IOptions<DatabaseOptions> options) : IInvoicePaidRepository
{
    private const string UserCode = "INVOICEPAID_WRK";

    private const string QueryNotasPendentes = """
        SELECT MOVV_SNSE_CLIO_COD, MOVV_SNSE_COD, MOVV_COD, MOVV_CLIO_COD,
               NTFP_NUM, NTFP_NUM_SRI,
               CASE WHEN NTFP_VAL_MOB > 0 THEN 'SERVICO' ELSE 'PRODUTO' END,
               CLIO_NUM_CGC, NTFP_DAT_EMS
          FROM MOV_SNS
          JOIN NTF_PGM_OFN ON NFPO_MOVV_SNSE_CLIO_COD = MOVV_SNSE_CLIO_COD
                          AND NFPO_MOVV_SNSE_COD = MOVV_SNSE_COD
                          AND NFPO_MOVV_COD = MOVV_COD
          JOIN ntf_ppa@lkdtma ON NTFP_NUM = NFPO_NUM_NTF
          LEFT JOIN VW_CLIO ON CLIO_COD = MOVV_CLIO_COD
          LEFT JOIN VIN_NTF_STS_PGM ON VNSP_MOVV_SNSE_CLIO_COD = MOVV_SNSE_CLIO_COD
                                   AND VNSP_MOVV_SNSE_COD = MOVV_SNSE_COD
                                   AND VNSP_MOVV_COD = MOVV_COD
         WHERE MOVV_COD_STU = 4
           AND MOVV_TIP = 1
           AND MOVV_TMS_ATL BETWEEN SYSDATE - :hours / 24 AND SYSDATE
           AND (VNSP_IND_EVO_RTR_BNC IS NULL OR VNSP_IND_EVO_RTR_BNC = 'N')
        """;

    private const string QueryMarcarEnviado = "";

    public async Task<List<PaidInvoice>> BuscarPendentes(OraDatabase database, CancellationToken cancellationToken)
    {
        await using var connection = new OracleConnection(database.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new OracleCommand(QueryNotasPendentes, connection) { BindByName = true };
        command.Parameters.Add("hours", options.Value.LookbackHours);

        var invoices = new List<PaidInvoice>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            invoices.Add(new PaidInvoice(
                database.Name,
                reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3),
                reader.IsDBNull(7) ? null : Convert.ToString(reader.GetValue(7)),
                Convert.ToString(reader.GetValue(4))!,
                reader.IsDBNull(5) ? null : Convert.ToString(reader.GetValue(5)),
                reader.GetString(6),
                reader.IsDBNull(8) ? null : reader.GetDateTime(8).ToString("yyyy-MM-dd")));
        }

        return invoices;
    }

    public async Task MarcarEnviada(OraDatabase database, PaidInvoice invoice, CancellationToken cancellationToken)
    {
        await using var connection = new OracleConnection(database.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new OracleCommand(QueryMarcarEnviado, connection) { BindByName = true };

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
