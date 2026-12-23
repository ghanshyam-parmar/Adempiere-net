using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Reads the data produced by financial reports (SMJ report layout).
/// Port of <c>org.compiere.model.SmjReportLogic</c>.
/// </summary>
public class SmjReportLogic
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(SmjReportLogic));

    /// <summary>The report lines of a process instance.</summary>
    public LinkedList<ReportTO> GetDataReport(int idReport, string? nameTrx)
    {
        var sql = "select seqno, name, description, col_0, col_1, col_2, col_3, col_4, col_5, col_6, col_7, col_8, "
                  + "col_9, col_10, col_11, col_12, col_13, col_14, col_15, col_16, col_17, col_18, col_19, col_20, "
                  + "tablevel, reportlinestyle, fixedPercentage from T_Report "
                  + "where ad_pinstance_id = " + idReport + " "
                  + " order by seqno, name asc ";

        var data = new LinkedList<ReportTO>();
        try
        {
            using var statement = DB.PrepareStatement(sql, parameters: null, nameTrx);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var rpt = new ReportTO();
                rpt.SetSeqno(GetInt(reader, "seqno"));
                rpt.SetName(GetString(reader, "name"));
                rpt.SetDescription(GetString(reader, "description"));
                rpt.SetCol_0(GetDecimal(reader, "col_0"));
                rpt.SetCol_1(GetDecimal(reader, "col_1"));
                rpt.SetCol_2(GetDecimal(reader, "col_2"));
                rpt.SetCol_3(GetDecimal(reader, "col_3"));
                rpt.SetCol_4(GetDecimal(reader, "col_4"));
                rpt.SetCol_5(GetDecimal(reader, "col_5"));
                rpt.SetCol_6(GetDecimal(reader, "col_6"));
                rpt.SetCol_7(GetDecimal(reader, "col_7"));
                rpt.SetCol_8(GetDecimal(reader, "col_8"));
                rpt.SetCol_9(GetDecimal(reader, "col_9"));
                rpt.SetCol_10(GetDecimal(reader, "col_10"));
                rpt.SetCol_11(GetDecimal(reader, "col_11"));
                rpt.SetCol_12(GetDecimal(reader, "col_12"));
                rpt.SetCol_13(GetDecimal(reader, "col_13"));
                rpt.SetCol_14(GetDecimal(reader, "col_14"));
                rpt.SetCol_15(GetDecimal(reader, "col_15"));
                rpt.SetCol_16(GetDecimal(reader, "col_16"));
                rpt.SetCol_17(GetDecimal(reader, "col_17"));
                rpt.SetCol_18(GetDecimal(reader, "col_18"));
                rpt.SetCol_19(GetDecimal(reader, "col_19"));
                rpt.SetCol_20(GetDecimal(reader, "col_20"));
                // SMJReport
                rpt.SetTablevel(GetInt(reader, "tablevel"));
                rpt.SetReportlinestyle(GetString(reader, "reportlinestyle"));
                rpt.SetFixedPercentage(GetInt(reader, "fixedPercentage"));
                data.AddLast(rpt);
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return data;
    }

    /// <summary>The report title trio: name, previous-period name, post-period name.</summary>
    public string?[] GetGeneralTitle(int idReport, string? nameTrx)
    {
        var sql = "select name, prePeriodName, posPeriodName from PA_Report "
                  + "where pa_report_id = " + idReport + " ";

        var data = new string?[3];
        try
        {
            using var statement = DB.PrepareStatement(sql, parameters: null, nameTrx);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                data[0] = GetString(reader, "name");
                data[1] = GetString(reader, "prePeriodName");
                data[2] = GetString(reader, "posPeriodName");
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return data;
    }

    /// <summary>The current client's name.</summary>
    public string GetClientName(string? nameTrx)
        => GetSingleString(nameTrx, "select name from AD_Client where AD_Client_ID = "
                                   + Env.GetAD_Client_ID(Env.GetCtx()) + " ");

    /// <summary>The current organization's name.</summary>
    public string GetOrgName(string? nameTrx)
        => GetSingleString(nameTrx, "select name from AD_Org where AD_Client_ID = "
                                   + Env.GetAD_Client_ID(Env.GetCtx()) + " and ad_org_id = "
                                   + Env.GetAD_Org_ID(Env.GetCtx()) + " ");

    /// <summary>The current organization's tax id.</summary>
    public string GetOrgNIT(string? nameTrx)
        => GetSingleString(nameTrx, "select taxid from AD_OrgInfo where ad_client_id = "
                                   + Env.GetAD_Client_ID(Env.GetCtx()) + " and ad_org_id = "
                                   + Env.GetAD_Org_ID(Env.GetCtx()) + " ");

    /// <summary>The name of a period.</summary>
    public string GetPeriodName(int? idPeriod, string? nameTrx)
        => GetSingleString(nameTrx, "select name from C_Period where C_Period_ID = " + idPeriod + " ");

    /// <summary>The description of the client's accounting-schema currency.</summary>
    public string GetCurrency(string? nameTrx)
        => GetSingleString(nameTrx, "select description from c_currency "
                                   + "where c_currency_id = (select c_currency_id from C_AcctSchema "
                                   + "where AD_Client_ID = " + Env.GetAD_Client_ID(Env.GetCtx()) + ") ");

    /// <summary>The code of a print font.</summary>
    public string GetCodeFont(string? nameTrx, int? codeFont)
        => GetSingleString(nameTrx, "SELECT code FROM ad_printfont WHERE ad_printfont_id = " + codeFont + " ");

    /// <summary>The city of the current organization's location.</summary>
    public string GetClientCity(string? nameTrx)
        => GetSingleString(nameTrx, " select city from c_location where c_location_id = ( "
                                   + " select c_location_id from AD_OrgInfo where ad_client_id = "
                                   + Env.GetAD_Client_ID(Env.GetCtx()) + " and ad_org_id = "
                                   + Env.GetAD_Org_ID(Env.GetCtx()) + ") ");

    private static string GetSingleString(string? nameTrx, string sql)
    {
        try
        {
            using var statement = DB.PrepareStatement(sql, parameters: null, nameTrx);
            using var reader = statement.ExecuteReader();
            return reader.Read() ? GetString(reader, 0) ?? "" : "";
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
            return "";
        }
    }

    private static string? GetString(System.Data.Common.DbDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    private static string? GetString(System.Data.Common.DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static int GetInt(System.Data.Common.DbDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? 0 : reader.GetInt32(ordinal);
    }

    private static decimal? GetDecimal(System.Data.Common.DbDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);
    }
}
