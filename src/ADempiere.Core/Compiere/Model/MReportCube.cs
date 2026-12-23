using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Financial report cube (materialised Fact_Acct summaries per period).
/// Port of <c>org.compiere.model.MReportCube</c>.
/// </summary>
public class MReportCube : X_PA_ReportCube
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MReportCube));

    /// <summary>Loads a cube by ID.</summary>
    public MReportCube(IDictionary<string, object?> ctx, int paReportCubeId, string? trxName = null)
        : base(ctx, paReportCubeId, trxName)
    {
    }

    /// <summary>Creates a cube from the current reader row.</summary>
    public MReportCube(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Recalculates the cube, returning a human-readable summary.</summary>
    public string Update(bool reset, bool force)
    {
        var result = Name + ": ";
        DateTime? ts = null;
        var where = " WHERE PA_ReportCube_ID = " + Get_ValueAsInt(GetColumnIndex("PA_ReportCube_ID"));
        var periods = " (-1) ";
        var lastRecalculated = Get_ValueAsDateTime(GetColumnIndex("LastRecalculated"));

        if (lastRecalculated is not null && !reset)
        {
            var periodList = new StringBuilder();
            var periodNames = new StringBuilder();

            var sql = "SELECT DISTINCT p.C_Period_ID, p.Name FROM C_Period p "
                      + "INNER JOIN C_Year y ON (y.C_Year_ID=p.C_Year_ID) "
                      + "INNER JOIN PA_ReportCube c ON (c.C_Calendar_ID = y.C_Calendar_ID) "
                      + "INNER JOIN Fact_Acct fact ON (fact.dateacct between p.startdate and p.enddate "
                      + "                      and fact.ad_client_id = c.ad_client_id) "
                      + "WHERE c.PA_ReportCube_ID = ? "
                      + "AND fact.updated > c.LastRecalculated "
                      + "AND p.periodtype='S' ";

            Log.Log(LogLevel.Fine, sql);
            var start = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            var changedPeriods = DB.GetKeyNamePairs(sql, false,
                Get_ValueAsInt(GetColumnIndex("PA_ReportCube_ID")));
            var elapsed = (DateTimeOffset.Now.ToUnixTimeMilliseconds() - start) / 1000;
            Log.Log(LogLevel.Fine, "Selecting changed periods took:" + elapsed + "s");

            if (changedPeriods.Length > 0)
            {
                periodList.Append(" (");
                foreach (var p in changedPeriods)
                {
                    periodList.Append(p.Key + ", ");
                    periodNames.Append(p.Name + ", ");
                }

                periodList.Remove(periodList.Length - 2, 2);
                periodList.Append(" )");
                Log.Log(LogLevel.Fine, "Periods requiring update: " + periodNames);
            }
            else
            {
                return "Nothing to update in " + Name;
            }

            periods = periodList.ToString();
            where += " AND C_Period_ID IN " + periods;
        }

        if (!force)
        {
            var lockSql = "UPDATE PA_ReportCube SET Processing = 'Y' "
                          + "WHERE Processing = 'N' AND PA_ReportCube_ID = "
                          + Get_ValueAsInt(GetColumnIndex("PA_ReportCube_ID"));
            var locked = DB.ExecuteUpdateEx(lockSql, parameters: null, Get_TrxName());
            if (locked != 1)
            {
                throw new AdempiereException("Unable to lock cube for update:" + Name);
            }
        }

        try
        {
            // Delete.
            var delSql = "DELETE FROM Fact_Acct_Summary fas " + where;
            Log.Log(LogLevel.Fine, "Delete sql: " + delSql);
            var start = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            var deleted = DB.ExecuteUpdateEx(delSql, parameters: null, Get_TrxName());
            var elapsed = (DateTimeOffset.Now.ToUnixTimeMilliseconds() - start) / 1000;
            result += "Deleted " + deleted + " in " + elapsed + " s;";
            Log.Log(LogLevel.Fine, result);

            // Insert.
            var insert = new StringBuilder("INSERT "
                                           + "INTO FACT_ACCT_SUMMARY (PA_ReportCube_ID , AD_Client_ID, "
                                           + "AD_Org_ID, Created, CreatedBy, Updated, UpdatedBy, IsActive, "
                                           + "C_AcctSchema_ID, Account_ID, PostingType, "
                                           + "GL_Budget_ID, C_Period_ID, DateAcct, AmtAcctDr, AmtAcctCr, Qty");

            var select = new StringBuilder(" ) SELECT "
                                           + "?, f.AD_CLIENT_ID, f.AD_ORG_ID, "
                                           + "max(f.Created), max(f.CreatedBy), max(f.Updated), max(f.UpdatedBy), 'Y', "
                                           + "f.C_ACCTSCHEMA_ID, f.ACCOUNT_ID, f.POSTINGTYPE, GL_Budget_ID, "
                                           + "p.c_period_id, p.StartDate, COALESCE(SUM(AmtAcctDr),0), "
                                           + "COALESCE(SUM(AmtAcctCr),0), COALESCE(SUM(Qty),0)");

            var from = " FROM fact_acct f "
                       + " INNER JOIN C_Period p ON ( f.DateAcct BETWEEN p.StartDate AND p.EndDate ) "
                       + " INNER JOIN C_Year y ON ( p.C_Year_ID = y.C_Year_ID ) "
                       + " WHERE p.PeriodType = 'S' "
                       + " AND y.C_Calendar_ID = ? ";

            if (lastRecalculated is not null && !reset)
            {
                from += "AND  p.C_Period_ID IN " + periods;
            }

            var groups = new StringBuilder(" GROUP BY "
                                           + "f.AD_CLIENT_ID, f.AD_ORG_ID, f.C_ACCTSCHEMA_ID, f.ACCOUNT_ID, "
                                           + "f.POSTINGTYPE, GL_Budget_ID, p.c_period_id, p.StartDate ");

            var values = new List<string>();
            if (IsProductDim == "Y")
            {
                values.Add("M_Product_ID");
            }

            if (IsBPartnerDim == "Y")
            {
                values.Add("C_BPartner_ID");
            }

            if (IsProjectDim == "Y")
            {
                values.Add("C_Project_ID");
            }

            if (IsOrgTrxDim == "Y")
            {
                values.Add("AD_OrgTrx_ID");
            }

            if (IsSalesRegionDim == "Y")
            {
                values.Add("C_SalesRegion_ID");
            }

            if (IsActivityDim == "Y")
            {
                values.Add("C_Activity_ID");
            }

            if (IsCampaignDim == "Y")
            {
                values.Add("C_Campaign_ID");
            }

            if (IsLocToDim == "Y")
            {
                values.Add("C_LocTo_ID");
            }

            if (IsLocFromDim == "Y")
            {
                values.Add("C_LocFrom_ID");
            }

            if (IsUser1Dim == "Y")
            {
                values.Add("User1_ID");
            }

            if (IsUser2Dim == "Y")
            {
                values.Add("User2_ID");
            }

            if (IsUser3Dim == "Y")
            {
                values.Add("User3_ID");
            }

            if (IsUser4Dim == "Y")
            {
                values.Add("User4_ID");
            }

            if (IsUserElement1Dim == "Y")
            {
                values.Add("UserElement1_ID");
            }

            if (IsUserElement2Dim == "Y")
            {
                values.Add("UserElement2_ID");
            }

            if (IsSubAcctDim == "Y")
            {
                values.Add("C_SubAcct_ID");
            }

            if (IsProjectPhaseDim == "Y")
            {
                values.Add("C_ProjectPhase_ID");
            }

            if (IsProjectTaskDim == "Y")
            {
                values.Add("C_ProjectTask_ID");
            }

            foreach (var dim in values)
            {
                insert.Append(", " + dim);
                select.Append(", f." + dim);
                groups.Append(", f." + dim);
            }

            var sql = insert.Append(select).Append(from).Append(groups).ToString();
            Log.Log(LogLevel.Fine, sql);

            object?[] parameters =
            [
                Get_ValueAsInt(GetColumnIndex("PA_ReportCube_ID")),
                Get_ValueAsInt(GetColumnIndex("C_Calendar_ID"))
            ];

            start = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            var rows = DB.ExecuteUpdateEx(sql, parameters, Get_TrxName());
            var seconds = (DateTimeOffset.Now.ToUnixTimeMilliseconds() - start) / 1000;

            var insertResult = "Inserted " + rows + " in " + seconds + " s.";
            Log.Log(LogLevel.Fine, insertResult);
            result += insertResult;

            // Set timestamp.
            var tsSql = "SELECT max(fas.Updated)"
                        + " FROM Fact_Acct_Summary fas"
                        + " WHERE fas.PA_ReportCube_ID = " + Get_ValueAsInt(GetColumnIndex("PA_ReportCube_ID"));
            ts = DB.GetSQLValueTS(Get_TrxName(), tsSql);
            Log.Log(LogLevel.Fine, "Last updated: " + ts);
        }
        catch (DBException ex)
        {
            // Failure results in null timestamp => rebuild on next run.
            Log.Log(LogLevel.Fine, Name + " update failed:" + ex.Message);
        }
        finally
        {
            // Unlock.
            var unlockSql = "UPDATE PA_ReportCube SET Processing = 'N', "
                            + "LastRecalculated = " + (ts is null ? "null" : "?")
                            + " WHERE PA_ReportCube_ID = " + Get_ValueAsInt(GetColumnIndex("PA_ReportCube_ID"));
            object?[] unlockParameters = ts is null ? [] : [ts];
            DB.ExecuteUpdateEx(unlockSql, unlockParameters, Get_TrxName());
        }

        return result;
    }
}
