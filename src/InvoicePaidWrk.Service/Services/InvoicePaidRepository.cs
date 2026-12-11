using Microsoft.Extensions.Options;
using Oracle.ManagedDataAccess.Client;

namespace InvoicePaidWrk.Service.Services;

public class InvoicePaidRepository(IOptions<DatabaseOptions> options) : IInvoicePaidRepository
{
    private const string UserCode = "INVOICEPAID_WRK";

    private const string QueryNotasPendentes = """
        SELECT MOVV_SNSE_CLIO_COD, MOVV_SNSE_COD, MOVV_COD, MOVV_SNSE_CLIO_COD,
              NTFP_NUM, NTFP_NUM_SRI,
              CASE WHEN NTFP_VAL_MOB > 0 THEN 'SERVICO' ELSE 'PRODUTO' END,
              LPAD(CLI_COD_CPF_CGC_BSE_NOO,8,0) || LPAD(ESTC_NUM_ORD_CGC_NOO,4,0) || LPAD(CLI_COD_CPF_CGC_DGC_NOO,2,0) AS CLIO_NUM_CGC, 
              NTFP_DAT_EMS
         FROM MOV_SNS
         JOIN NTF_PGM_OFN ON NFPO_MOVV_SNSE_CLIO_COD = MOVV_SNSE_CLIO_COD
                         AND NFPO_MOVV_SNSE_COD = MOVV_SNSE_COD
                         AND NFPO_MOVV_COD = MOVV_COD
         JOIN ntf_ppa@lkdtma ON NTFP_NUM = NFPO_NUM_NTF
         LEFT JOIN VW_CLI ON CLIO_COD = MOVV_SNSE_CLIO_COD
         LEFT JOIN VIN_NTF_STS_PGM ON VNSP_MOVV_SNSE_CLIO_COD = MOVV_SNSE_CLIO_COD
                                  AND VNSP_MOVV_SNSE_COD = MOVV_SNSE_COD
                                  AND VNSP_MOVV_COD = MOVV_COD
        WHERE MOVV_COD_STU = 4
          AND MOVV_TIP = 1
          AND NTFP_DAT_EMS BETWEEN GREATEST(
                TO_DATE('01/12/2026', 'DD/MM/YYYY'),
                SYSDATE - (:hours / 24)
            )
            AND SYSDATE
          AND (VNSP_IND_EVO_RTR_BNC IS NULL OR VNSP_IND_EVO_RTR_BNC = 'N')
        """;

    private const string QueryMarcarEnviado = """
        MERGE INTO VIN_NTF_STS_PGM t
        USING (SELECT :clio AS clio, :snse AS snse, :movv AS movv, :usr AS usr FROM dual) k
           ON (t.VNSP_MOVV_SNSE_CLIO_COD = k.clio AND t.VNSP_MOVV_SNSE_COD = k.snse AND t.VNSP_MOVV_COD = k.movv)
         WHEN MATCHED THEN UPDATE SET
              t.VNSP_IND_EVO_RTR_BNC = 'S', t.VNSP_DAT_EVO_RTR_BNC = SYSDATE,
              t.VNSP_TMS_ATL = SYSDATE, t.VNSP_USR_COD_MNT = k.usr
         WHEN NOT MATCHED THEN INSERT
              (VNSP_MOVV_SNSE_CLIO_COD, VNSP_MOVV_SNSE_COD, VNSP_MOVV_COD,
               VNSP_IND_EVO_RTR_BNC, VNSP_DAT_EVO_RTR_BNC, VNSP_TMS_ATL, VNSP_USR_COD_MNT)
              VALUES (k.clio, k.snse, k.movv, 'S', SYSDATE, SYSDATE, k.usr)
        """;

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
        command.Parameters.Add("clio", invoice.MovvSnseClioCod);
        command.Parameters.Add("snse", invoice.MovvSnseCod);
        command.Parameters.Add("movv", invoice.MovvCod);
        command.Parameters.Add("usr", UserCode);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
