using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Insert AD_Sequence records that restart sequence at every year into AD_Sequence_No table if the record does not
/// exist.
/// Port of <c>org.adempiere.process.UpdateSequenceNo</c> (76 Java lines, <c>org.adempiere.process</c>).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Stage6</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Stage6\**\*.cs</c> from compilation.</para>
/// <para>Line-for-line port: the same <c>year</c> field, the same parameter loop over <c>CalendarYear</c>, and the same
/// insert statement, bound parameter, explicit <c>commitEx()</c>, rollback-and-rethrow failure path and return
/// message.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>java.sql.PreparedStatement</c> + <c>DB.prepareStatement(sql, trxName)</c> +
/// <c>insertStmt.setString(1, year)</c> + <c>executeUpdate()</c> → the ported
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> with the same positional parameter
/// list, <see cref="SqlStatement.ExecuteUpdate"/>; <c>DB.close(insertStmt)</c> in the Java <c>finally</c> becomes the
/// <c>using</c> declaration, which disposes the same statement.</item>
/// <item><c>getParameter()</c> returns the ported <see cref="ProcessInfoParameter"/> array (empty, never
/// <c>null</c>, per the <c>SvrProcess</c> remarks); <c>p.getParameter().toString()</c> →
/// <c>GetParameter()?.ToString()</c> so a missing value stays <see langword="null"/> instead of throwing.</item>
/// <item><c>commitEx()</c> / <c>rollback()</c> → <see cref="SvrProcess.CommitEx"/> /
/// <see cref="SvrProcess.Rollback"/>; the Java <c>catch (Exception ex) { rollback(); throw ex; }</c> becomes
/// <c>catch (Exception) { Rollback(); throw; }</c>.</item>
/// </list>
/// </remarks>
public class UpdateSequenceNo : SvrProcess
{
    private string? year;

    /// <inheritdoc />
    protected override void Prepare()
    {
        var parameters = GetParameter();
        foreach (var parameter in parameters)
        {
            if (parameter.GetParameterName() == "CalendarYear")
            {
                year = parameter.GetParameter()?.ToString();
            }
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var sql = "INSERT INTO AD_Sequence_No(AD_SEQUENCE_ID, CALENDARYEAR, "
                  + "AD_CLIENT_ID, AD_ORG_ID, ISACTIVE, CREATED, CREATEDBY, "
                  + "UPDATED, UPDATEDBY, CURRENTNEXT) "
                  + "(SELECT AD_Sequence_ID, '" + year + "', "
                  + "AD_Client_ID, AD_Org_ID, IsActive, Created, CreatedBy, "
                  + "Updated, UpdatedBy, StartNo "
                  + "FROM AD_Sequence a "
                  + "WHERE StartNewYear = 'Y' AND NOT EXISTS ( "
                  + "SELECT AD_Sequence_ID "
                  + "FROM AD_Sequence_No b "
                  + "WHERE a.AD_Sequence_ID = b.AD_Sequence_ID "
                  + "AND CalendarYear = ?)) ";
        try
        {
            using var insertStmt = DB.PrepareStatement(sql, new object?[] { year }, Get_TrxName());
            insertStmt.ExecuteUpdate();
            CommitEx();
        }
        catch (Exception)
        {
            Rollback();
            throw;
        }

        return "Sequence No updated successfully";
    }
}
