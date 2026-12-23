using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Create Browse Field.
/// Line-for-line port of <c>org.eevolution.process.CreateBrowseField</c> (87 Java lines); Java package
/// <c>org.eevolution.process</c> → C# namespace <c>Adempiere.Eevolution.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Stage5</c> (the build-isolated staging folder);
/// <c>ADempiere.Core.csproj</c> excludes that folder from compilation, so this file is staged rather than built.</para>
/// <para>Line-for-line port: same <c>p_Record_ID</c> field, the same parameter loop (including the empty
/// <c>if (para.getParameter() == null) ;</c> statement and the "Unknown Parameter" log), the same <c>seq = 10</c>
/// counter, the same skip rules (no <c>AD_Column_ID</c>, existing browse field) and the same field values
/// (<c>IsDisplayed="N"</c>, <c>IsMandatory="N"</c>, incrementing <c>SeqNo</c>).</para>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>MBrowse</c>/<c>MBrowseField</c> are ported (<c>Adempiere.Model</c>). Java
/// <c>browse.getAD_View()</c> returns <c>MView</c>; the ported <see cref="MBrowse.getAD_View"/> returns the generated
/// <see cref="X_AD_View"/> row of the same table (its type remarks document that <c>MView</c> was missing when it was
/// written), so the row is reloaded as <see cref="MView"/> by its id before <c>getViewColumns()</c> is called - the
/// same record the Java method held in memory, with the only extra cost of one row load.</item>
/// <item>Java <c>for (MViewColumn column : view.getViewColumns())</c> → the ported
/// <see cref="MView.getViewColumns"/> returns the generated <see cref="X_AD_View_Column"/> rows of the same table, so
/// the loop variable is <see cref="X_AD_View_Column"/> (the already-ported <c>MBrowseField.get</c>/
/// <c>MBrowseField(MBrowse, X_AD_View_Column)</c> take exactly that type).</item>
/// <item><c>column.getAD_Column_ID()</c> → <see cref="X_AD_View_Column.AD_Column_ID"/> (get-only generated property);
/// <c>column.getColumnName()</c> → <see cref="X_AD_View_Column.ColumnName"/>.</item>
/// <item><c>MBrowseField.get(browse, column)</c> → <see cref="MBrowseField.get(MBrowse, X_AD_View_Column)"/>;
/// <c>new MBrowseField(browse, column)</c> → <see cref="MBrowseField(MBrowse, X_AD_View_Column)"/> (both ported
/// unchanged).</item>
/// <item><c>field.setAD_Browse_ID(int)</c>: the generated <see cref="X_AD_Browse_Field"/> emits <c>AD_Browse_ID</c> as
/// a get-only property, so the Java foreign-key setter is written with the public
/// <see cref="Compiere.Model.PO.Set_ValueOfColumn(string?, object?)"/> (it repeats the value the ported
/// <c>MBrowseField</c> constructor already wrote for the same column, exactly like Java repeats it).</item>
/// <item><c>field.setIsDisplayed(false)</c>/<c>setIsMandatory(false)</c> are flag columns: the generated Java setters
/// write <c>"N"</c>, so the port assigns <c>"N"</c> (Y/N flag rule); <c>setEntityType</c>/<c>setSeqNo</c> map to the
/// generated <see cref="X_AD_Browse_Field.EntityType"/> / <see cref="X_AD_Browse_Field.SeqNo"/> properties and
/// <c>browse.getEntityType()</c> to <see cref="X_AD_Browse.EntityType"/>.</item>
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>SvrProcess.getCtx/get_TrxName/getRecord_ID/getParameter</c> → the matching <c>SvrProcess</c> members;
/// <c>java.util.logging.Level.SEVERE</c> + <c>log.log</c> → <see cref="LogLevel.Severe"/> +
/// <see cref="CLogger.Log(LogLevel, string)"/>; <c>addLog</c> → <see cref="SvrProcess.AddLog(string?)"/>;
/// <c>saveEx()</c> → <c>PO.SaveEx()</c>; <c>doIt()</c> → <see cref="SvrProcess.DoIt"/>; <c>@SuppressWarnings</c> has no
/// C# counterpart.</item>
/// </list>
/// </remarks>
public class CreateBrowseField : SvrProcess
{
    /// <summary>Record ID.</summary>
    protected int p_Record_ID;

    /// <summary>
    /// Get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        p_Record_ID = GetRecord_ID();
        ProcessInfoParameter[] parameters = GetParameter();
        foreach (ProcessInfoParameter para in parameters)
        {
            string? name = para.GetParameterName();
            if (para.GetParameter() is null)
            {
                //	Java keeps an empty statement here.
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <summary>
    /// Process - Generate Export Format.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        MBrowse browse = new MBrowse(GetCtx(), p_Record_ID, Get_TrxName());
        X_AD_View viewRow = browse.getAD_View();
        MView view = new MView(GetCtx(), viewRow.GetID(), Get_TrxName());
        int seq = 10;
        foreach (X_AD_View_Column column in view.getViewColumns())
        {
            if (column.AD_Column_ID <= 0)
            {
                continue;
            }

            MBrowseField? field = MBrowseField.get(browse, column);
            if (field is not null)
            {
                continue;
            }

            field = new MBrowseField(browse, column);
            field.Set_ValueOfColumn(MBrowseField.COLUMNNAME_AD_Browse_ID, browse.GetID());
            field.EntityType = browse.EntityType;
            field.IsDisplayed = "N";
            field.IsMandatory = "N";
            field.SeqNo = seq;
            field.SaveEx();
            seq++;
            AddLog(column.ColumnName);
        }

        return "@Ok@";
    }
}
