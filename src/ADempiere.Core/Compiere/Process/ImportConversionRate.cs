using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Cost;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Currency Conversion Rates.
/// Port of <c>org.compiere.process.ImportConversionRate</c> (302 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>DB.TO_DATE(Timestamp)</c> →
/// <see cref="DB.To_Date(DateTime)"/>.</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> → <see cref="DB.ExecuteUpdate"/> with <c>parameters: null</c>
/// (the port's second positional parameter is the parameter list, not the transaction name);
/// <c>DB.prepareStatement(sql, get_TrxName())</c> → <see cref="DB.PrepareStatement(string, string?)"/>.</item>
/// <item><c>commitEx()</c> → <see cref="CommitEx"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> closing and the Java "close again in finally" block become
/// <c>using</c> declarations, as in the already-ported <c>CostUpdate</c>/<c>ImportBPartner</c>.</item>
/// <item><b>Reader/connection rule</b>: Java keeps the <c>I_Conversion_Rate</c> <c>ResultSet</c> open while saving
/// <c>C_Conversion_Rate</c> records. ADO.NET allows a single active reader per connection, and the port's
/// <see cref="DB.PrepareStatement(string, string?)"/> runs on the process transaction's connection, so the import rows
/// are materialized first and then processed in the same order (the same substitution documented by
/// <c>ImportBPartner</c>).</item>
/// <item>The generated row class is the port's <see cref="X_I_Conversion_Rate"/>; the Java boolean accessors
/// (<c>isCreateReciprocalRate</c>) are the generated <c>"Y"</c>/<c>"N"</c> flag columns compared to <c>"Y"</c>.</item>
/// <item>Java's <c>catch (Exception)</c> around the reader loop stays <c>catch (Exception)</c>; the port's
/// <c>MConversionRate</c> lives in <c>Compiere.Model.Cost</c> (its documented staging location).</item>
/// </list>
/// </remarks>
public class ImportConversionRate : SvrProcess
{
    /// <summary>Client to be imported to.</summary>
    private int p_AD_Client_ID;

    /// <summary>Organization to be imported to.</summary>
    private int p_AD_Org_ID;

    /// <summary>Conversion Type to be imported to.</summary>
    private int p_C_ConversionType_ID;

    /// <summary>Default Date.</summary>
    private DateTime? p_ValidFrom;

    /// <summary>Default Reciprocal.</summary>
    private bool p_CreateReciprocalRate;

    /// <summary>Delete old Imported.</summary>
    private bool p_DeleteOldImported;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //  Nothing to do
            }
            else if ("AD_Client_ID".Equals(name))
            {
                p_AD_Client_ID = para[i].GetParameterAsInt();
            }
            else if ("AD_Org_ID".Equals(name))
            {
                p_AD_Org_ID = para[i].GetParameterAsInt();
            }
            else if ("C_ConversionType_ID".Equals(name))
            {
                p_C_ConversionType_ID = para[i].GetParameterAsInt();
            }
            else if ("ValidFrom".Equals(name))
            {
                p_ValidFrom = para[i].GetParameterAsTimestamp();
            }
            else if ("CreateReciprocalRate".Equals(name))
            {
                p_CreateReciprocalRate = para[i].GetParameterAsString() == "Y";
            }
            else if ("DeleteOldImported".Equals(name))
            {
                p_DeleteOldImported = para[i].GetParameterAsString() == "Y";
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - AD_Client_ID=" + p_AD_Client_ID
                 + ",AD_Org_ID=" + p_AD_Org_ID
                 + ",C_ConversionType_ID=" + p_C_ConversionType_ID
                 + ",ValidFrom=" + p_ValidFrom
                 + ",CreateReciprocalRate=" + p_CreateReciprocalRate);
        //
        StringBuilder? sql = null;
        var no = 0;
        var clientCheck = " AND AD_Client_ID=" + p_AD_Client_ID;
        //	****	Prepare	****

        //	Delete Old Imported
        if (p_DeleteOldImported)
        {
            sql = new StringBuilder("DELETE I_Conversion_Rate "
                                    + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("Delete Old Impored =" + no);
        }

        //	Set Client, Org, Location, IsActive, Created/Updated
        sql = new StringBuilder("UPDATE I_Conversion_Rate "
                                + "SET AD_Client_ID = COALESCE (AD_Client_ID,").Append(p_AD_Client_ID).Append("),");
        sql.Append(" AD_Org_ID = COALESCE (AD_Org_ID,").Append(p_AD_Org_ID).Append("),");
        if (p_C_ConversionType_ID != 0)
        {
            sql.Append(" C_ConversionType_ID = COALESCE (C_ConversionType_ID,").Append(p_C_ConversionType_ID).Append("),");
        }

        if (p_ValidFrom is { } validFrom)
        {
            sql.Append(" ValidFrom = COALESCE (ValidFrom,").Append(DB.To_Date(validFrom)).Append("),");
        }
        else
        {
            sql.Append(" ValidFrom = COALESCE (ValidFrom,SysDate),");
        }

        sql.Append(" CreateReciprocalRate = COALESCE (CreateReciprocalRate,'").Append(p_CreateReciprocalRate ? "Y" : "N").Append("'),"
                   + " IsActive = COALESCE (IsActive, 'Y'),"
                   + " Created = COALESCE (Created, SysDate),"
                   + " CreatedBy = COALESCE (CreatedBy, 0),"
                   + " Updated = COALESCE (Updated, SysDate),"
                   + " UpdatedBy = ").Append(GetAD_User_ID()).Append(","
                   + " I_ErrorMsg = ' ',"
                   + " Processed = 'N',"
                   + " I_IsImported = 'N' "
                   + "WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Reset =" + no);

        //	Org
        sql = new StringBuilder("UPDATE I_Conversion_Rate o "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Org, '"
                                + "WHERE (AD_Org_ID IS NULL"
                                + " OR EXISTS (SELECT * FROM AD_Org oo WHERE o.AD_Org_ID=oo.AD_Org_ID AND (oo.IsSummary='Y' OR oo.IsActive='N')))"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Org =" + no);
        }

        //	Conversion Type
        sql = new StringBuilder("UPDATE I_Conversion_Rate i "
                                + "SET C_ConversionType_ID = (SELECT C_ConversionType_ID FROM C_ConversionType c"
                                + " WHERE c.Value=i.ConversionTypeValue AND c.AD_Client_ID IN (0,i.AD_Client_ID) AND c.IsActive='Y') "
                                + "WHERE C_ConversionType_ID IS NULL AND ConversionTypeValue IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Fine("Set ConversionType =" + no);
        }

        sql = new StringBuilder("UPDATE I_Conversion_Rate i "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid ConversionType, ' "
                                + "WHERE (C_ConversionType_ID IS NULL"
                                + " OR NOT EXISTS (SELECT * FROM C_ConversionType c "
                                + "WHERE i.C_ConversionType_ID=c.C_ConversionType_ID AND c.IsActive='Y'"
                                + " AND c.AD_Client_ID IN (0,i.AD_Client_ID)))"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid ConversionType =" + no);
        }

        //	Currency
        sql = new StringBuilder("UPDATE I_Conversion_Rate i "
                                + "SET C_Currency_ID = (SELECT C_Currency_ID FROM C_Currency c"
                                + "	WHERE c.ISO_Code=i.ISO_Code AND c.AD_Client_ID IN (0,i.AD_Client_ID) AND c.IsActive='Y') "
                                + "WHERE C_Currency_ID IS NULL AND ISO_Code IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Fine("Set Currency =" + no);
        }

        sql = new StringBuilder("UPDATE I_Conversion_Rate i "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Currency, ' "
                                + "WHERE (C_Currency_ID IS NULL"
                                + " OR NOT EXISTS (SELECT * FROM C_Currency c "
                                + "WHERE i.C_Currency_ID=c.C_Currency_ID AND c.IsActive='Y'"
                                + " AND c.AD_Client_ID IN (0,i.AD_Client_ID)))"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Currency =" + no);
        }

        //	Currency To
        sql = new StringBuilder("UPDATE I_Conversion_Rate i "
                                + "SET C_Currency_ID_To = (SELECT C_Currency_ID FROM C_Currency c"
                                + "	WHERE c.ISO_Code=i.ISO_Code_To AND c.AD_Client_ID IN (0,i.AD_Client_ID) AND c.IsActive='Y') "
                                + "WHERE C_Currency_ID_To IS NULL AND ISO_Code_To IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Fine("Set Currency To =" + no);
        }

        sql = new StringBuilder("UPDATE I_Conversion_Rate i "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Currency To, ' "
                                + "WHERE (C_Currency_ID_To IS NULL"
                                + " OR NOT EXISTS (SELECT * FROM C_Currency c "
                                + "WHERE i.C_Currency_ID_To=c.C_Currency_ID AND c.IsActive='Y'"
                                + " AND c.AD_Client_ID IN (0,i.AD_Client_ID)))"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Currency To =" + no);
        }

        //	Rates
        sql = new StringBuilder("UPDATE I_Conversion_Rate i "
                                + "SET MultiplyRate = 1 / DivideRate "
                                + "WHERE (MultiplyRate IS NULL OR MultiplyRate = 0) AND DivideRate IS NOT NULL AND DivideRate<>0"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Fine("Set MultiplyRate =" + no);
        }

        sql = new StringBuilder("UPDATE I_Conversion_Rate i "
                                + "SET DivideRate = 1 / MultiplyRate "
                                + "WHERE (DivideRate IS NULL OR DivideRate = 0) AND MultiplyRate IS NOT NULL AND MultiplyRate<>0"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Fine("Set DivideRate =" + no);
        }

        sql = new StringBuilder("UPDATE I_Conversion_Rate i "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Rates, ' "
                                + "WHERE (MultiplyRate IS NULL OR MultiplyRate = 0 OR DivideRate IS NULL OR DivideRate = 0)"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Rates =" + no);
        }

        //	Java's commented-out "Inconsistent Rates" block is not ported (commented out in Java).

        CommitEx();
        /*********************************************************************/

        var noInsert = 0;
        sql = new StringBuilder("SELECT * FROM I_Conversion_Rate "
                                + "WHERE I_IsImported='N'").Append(clientCheck)
            .Append(" ORDER BY C_Currency_ID, C_Currency_ID_To, ValidFrom");
        //	Java iterates the ResultSet while saving; ADO.NET allows one active reader per connection, so the rows are
        //	materialized first (see the ImportBPartner remarks).
        var imports = new List<X_I_Conversion_Rate>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                imports.Add(new X_I_Conversion_Rate(GetCtx(), rs, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        foreach (var imp in imports)
        {
            var rate = new MConversionRate(imp,
                imp.C_ConversionType_ID,
                imp.C_Currency_ID, imp.C_Currency_ID_To,
                imp.MultiplyRate, imp.ValidFrom);
            if (imp.ValidTo is not null)
            {
                rate.ValidTo = imp.ValidTo;
            }

            if (rate.Save())
            {
                imp.C_Conversion_Rate_ID = rate.C_Conversion_Rate_ID;
                imp.I_IsImported = "Y";
                imp.Processed = "Y";
                imp.SaveEx();
                noInsert++;
                //
                if (imp.CreateReciprocalRate == "Y")
                {
                    rate = new MConversionRate(imp,
                        imp.C_ConversionType_ID,
                        imp.C_Currency_ID_To, imp.C_Currency_ID,
                        imp.DivideRate, imp.ValidFrom);
                    if (imp.ValidTo is not null)
                    {
                        rate.ValidTo = imp.ValidTo;
                    }

                    if (rate.Save())
                    {
                        noInsert++;
                    }
                }
            }
        }

        //	Set Error to indicator to not imported
        sql = new StringBuilder("UPDATE I_Conversion_Rate "
                                + "SET I_IsImported='N', Updated=SysDate "
                                + "WHERE I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, "@Errors@");
        //
        AddLog(0, null, noInsert, "@C_Conversion_Rate_ID@: @Inserted@");
        return "";
    }	//	doIt
}	//	ImportConversionRate
