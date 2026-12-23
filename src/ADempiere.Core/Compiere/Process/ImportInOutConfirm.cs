using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Confirmations.
/// Port of <c>org.compiere.process.ImportInOutConfirm</c> (200 lines).
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>PreparedStatement</c> → <see cref="SqlStatement"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>.</para>
/// <para>Java binds no parameters in this process; <c>DB.PrepareStatement</c> is used for the
/// unparameterised <c>SELECT * FROM I_InOutLineConfirm</c> and the reader is disposed by a <c>using</c> declaration,
/// which replaces the two Java <c>finally</c> blocks that closed <c>rs</c>/<c>pstmt</c> (the second one closed the
/// statement a second time and swallowed the close exception; a disposed reader/statement is the same end state).</para>
/// <para>Substitutions for classes that are not on disk:</para>
/// <list type="bullet">
/// <item><c>MInOutLineConfirm</c> was not ported when this process was written (it is not part of the compiled model
/// baseline this port targets). The confirmation line is therefore the generated <see cref="X_M_InOutLineConfirm"/>
/// row, so <c>get_ID()</c> → <see cref="PO.GetID"/>, the generated getters/setters
/// become properties (<c>setConfirmationNo</c>, <c>setConfirmedQty</c>, <c>setDifferenceQty</c>, <c>setScrappedQty</c>,
/// <c>setDescription</c>) and <c>save()</c> → <see cref="PO.Save()"/>. The model's <c>beforeSave</c> hook (recomputing
/// <c>DifferenceQty = TargetQty - ConfirmedQty - ScrappedQty</c>) and its <c>beforeDelete</c> veto are not reproduced
/// because the model class is absent from that baseline: only the columns this process assigns are written. That is the
/// behavioural gap of this port. (A parallel model batch now adds <c>Compiere.Model.MInOutLineConfirm</c> under
/// <c>Model\Stage12</c>; if that batch is integrated, the two construction sites can be rebased onto it unchanged.)</item>
/// <item><c>X_I_InOutLineConfirm</c> is on disk and is used unchanged; the Java generated setters
/// (<c>setI_IsImported(boolean)</c>, <c>setI_ErrorMsg(String)</c>, <c>setProcessed(boolean)</c>) become the matching
/// generated properties, written with the <c>"Y"</c>/<c>"N"</c> flags.</item>
/// <item>The null parameter branch (<c>if (para[i].getParameter() == null) ;</c>) is an empty statement in Java and is
/// written as the <c>continue</c> of the null check, which is the same control flow.</item>
/// </list>
/// </remarks>
public class ImportInOutConfirm : SvrProcess
{
    /// <summary>Client to be imported to (Java <c>p_AD_Client_ID</c>).</summary>
    private int p_AD_Client_ID;

    /// <summary>Delete old Imported (Java <c>p_DeleteOldImported</c>).</summary>
    private bool p_DeleteOldImported;

    /// <summary>Import (Java <c>p_I_InOutLineConfirm_ID</c>).</summary>
    private int p_I_InOutLineConfirm_ID;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        foreach (var parameter in para)
        {
            var name = parameter.GetParameterName();
            if (parameter.GetParameter() == null)
            {
                continue;
            }

            if (name == "AD_Client_ID")
            {
                p_AD_Client_ID = (int)(parameter.GetParameterAsBigDecimal() ?? 0m);
            }
            else if (name == "DeleteOldImported")
            {
                p_DeleteOldImported = "Y" == parameter.GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_I_InOutLineConfirm_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// doIt.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        log.Info("I_InOutLineConfirm_ID=" + p_I_InOutLineConfirm_ID);
        StringBuilder? sql = null;
        var no = 0;
        var clientCheck = " AND AD_Client_ID=" + p_AD_Client_ID;

        //	Delete Old Imported
        if (p_DeleteOldImported)
        {
            sql = new StringBuilder("DELETE I_InOutLineConfirm "
                                    + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
            log.Fine("Delete Old Impored =" + no);
        }

        //	Set IsActive, Created/Updated
        sql = new StringBuilder("UPDATE I_InOutLineConfirm "
                                + "SET IsActive = COALESCE (IsActive, 'Y'),"
                                + " Created = COALESCE (Created, SysDate),"
                                + " CreatedBy = COALESCE (CreatedBy, 0),"
                                + " Updated = COALESCE (Updated, SysDate),"
                                + " UpdatedBy = COALESCE (UpdatedBy, 0),"
                                + " I_ErrorMsg = ' ',"
                                + " I_IsImported = 'N' "
                                + "WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        log.Info("Reset=" + no);

        //	Set Client from Name
        sql = new StringBuilder("UPDATE I_InOutLineConfirm i "
                                + "SET AD_Client_ID=COALESCE (AD_Client_ID,").Append(p_AD_Client_ID).Append(") "
                                + "WHERE (AD_Client_ID IS NULL OR AD_Client_ID=0)"
                                + " AND I_IsImported<>'Y'");
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        log.Fine("Set Client from Value=" + no);

        //	Error Confirmation Line
        sql = new StringBuilder("UPDATE I_InOutLineConfirm i "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Confirmation Line, '"
                                + "WHERE (M_InOutLineConfirm_ID IS NULL OR M_InOutLineConfirm_ID=0"
                                + " OR NOT EXISTS (SELECT * FROM M_InOutLineConfirm c WHERE i.M_InOutLineConfirm_ID=c.M_InOutLineConfirm_ID))"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid InOutLineConfirm=" + no);
        }

        //	Error Confirmation No
        sql = new StringBuilder("UPDATE I_InOutLineConfirm i "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Missing Confirmation No, '"
                                + "WHERE (ConfirmationNo IS NULL OR ConfirmationNo='')"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid ConfirmationNo=" + no);
        }

        //	Qty
        sql = new StringBuilder("UPDATE I_InOutLineConfirm i "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Target<>(Confirmed+Difference+Scrapped), ' "
                                + "WHERE EXISTS (SELECT * FROM M_InOutLineConfirm c "
                                + "WHERE i.M_InOutLineConfirm_ID=c.M_InOutLineConfirm_ID"
                                + " AND c.TargetQty<>(i.ConfirmedQty+i.ScrappedQty+i.DifferenceQty))"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Qty=" + no);
        }

        CommitEx();

        //*********************************************************************/

        sql = new StringBuilder("SELECT * FROM I_InOutLineConfirm "
                                + "WHERE I_IsImported='N'").Append(clientCheck)
            .Append(" ORDER BY I_InOutLineConfirm_ID");
        no = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var importLine = new X_I_InOutLineConfirm(GetCtx(), rs, Get_TrxName());
                //	Java: new MInOutLineConfirm(...); the model class is not ported, so the generated row is used.
                var confirmLine = new X_M_InOutLineConfirm(GetCtx(),
                    importLine.M_InOutLineConfirm_ID, Get_TrxName());
                if (confirmLine.GetID() == 0
                    || confirmLine.GetID() != importLine.M_InOutLineConfirm_ID)
                {
                    importLine.I_IsImported = "N";	//	Java: setI_IsImported(false)
                    importLine.I_ErrorMsg = "ID Not Found";
                    importLine.SaveEx();
                }
                else
                {
                    confirmLine.ConfirmationNo = importLine.ConfirmationNo;
                    confirmLine.ConfirmedQty = importLine.ConfirmedQty;
                    confirmLine.DifferenceQty = importLine.DifferenceQty;
                    confirmLine.ScrappedQty = importLine.ScrappedQty;
                    confirmLine.Description = importLine.Description;
                    if (confirmLine.Save())
                    {
                        //	Import
                        importLine.I_IsImported = "Y";	//	Java: setI_IsImported(true)
                        importLine.Processed = "Y";	//	Java: setProcessed(true)
                        if (importLine.Save())
                        {
                            no++;
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return "@Updated@ #" + no;
    }	//	doIt
}	//	ImportInOutConfirm
