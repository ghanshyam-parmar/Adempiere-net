using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Copy Browse from other Browse.
/// Line-for-line port of <c>org.eevolution.process.BrowseCopyFrom</c> (82 Java lines); Java package
/// <c>org.eevolution.process</c> → C# namespace <c>Adempiere.Eevolution.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Stage5</c> (the build-isolated staging folder);
/// <c>ADempiere.Core.csproj</c> excludes that folder from compilation, so this file is staged rather than built.</para>
/// <para>Line-for-line port: same <c>p_Record_ID</c>/<c>p_AD_Browse_ID</c> fields, the same parameter loop (including
/// the empty <c>if (para.getParameter() == null) ;</c> statement and the "Unknown Parameter" log), the same
/// snapshot/copy/restore of <c>Name</c> and <c>Value</c>, and the same two-pass <c>AD_Browse</c> /
/// <c>AD_Browse_Field</c> copy.</para>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>org.adempiere.model.MBrowse</c>/<c>MBrowseField</c> are ported (<c>Adempiere.Model</c>); <c>MBrowse</c>
/// exposes the generated <see cref="X_AD_Browse"/> row API, so <c>getName()</c>/<c>setName()</c> →
/// <see cref="X_AD_Browse.Name"/> and <c>getValue()</c>/<c>setValue()</c> → <see cref="X_AD_Browse.Value"/>; the
/// static constant <c>MBrowse.COLUMNNAME_AD_Browse_ID</c> is inherited from <see cref="X_AD_Browse"/> and is used
/// unchanged.</item>
/// <item>Java <c>browseFrom.getFields()</c> returns <c>List&lt;MBrowseField&gt;</c>; the ported
/// <see cref="MBrowse.getFields"/> returns the generated <see cref="X_AD_Browse_Field"/> rows of the same table, so
/// the loop variable is <see cref="X_AD_Browse_Field"/> and each row is copied into a new
/// <see cref="MBrowseField"/> exactly where Java copied <c>MBrowseField</c> to <c>MBrowseField</c> (that constructor
/// is ported unchanged).</item>
/// <item><c>po.copyValues(from, to)</c> is a Java instance method; the port exposes it as the public static
/// <see cref="PO.CopyValues(PO, PO)"/>, which copies the same columns (keys and virtual columns skipped).</item>
/// <item><c>setAD_Browse_ID(int)</c>: the generated <see cref="X_AD_Browse_Field"/> emits <c>AD_Browse_ID</c> as a
/// get-only property, so the Java foreign-key setter is written with the public
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> - the same setter the ported <c>MBrowseField</c> constructor
/// uses for that column.</item>
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>SvrProcess.getCtx/get_TrxName/getRecord_ID/getParameter</c> → the matching <c>SvrProcess</c> members;
/// <c>java.util.logging.Level.SEVERE</c> + <c>log.log</c> → <see cref="LogLevel.Severe"/> +
/// <see cref="CLogger.Log(LogLevel, string)"/>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>doIt()</c> →
/// <see cref="SvrProcess.DoIt"/> (no checked <c>throws</c> in C#); <c>@SuppressWarnings("unchecked")</c> has no C#
/// counterpart.</item>
/// </list>
/// </remarks>
public class BrowseCopyFrom : SvrProcess
{
    /// <summary>Record ID.</summary>
    protected int p_Record_ID;

    /// <summary>Source browse id.</summary>
    protected int p_AD_Browse_ID;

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

            if (MBrowse.COLUMNNAME_AD_Browse_ID.Equals(para.GetParameterName()))
            {
                p_AD_Browse_ID = para.GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <summary>
    /// Copy Browse.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        MBrowse browseFrom = new MBrowse(GetCtx(), p_AD_Browse_ID, Get_TrxName());
        MBrowse browseTo = new MBrowse(GetCtx(), p_Record_ID, Get_TrxName());

        string? name = browseTo.Name;
        string? value = browseTo.Value;

        PO.CopyValues(browseFrom, browseTo);
        browseTo.Name = name;
        browseTo.Value = value;
        browseTo.SaveEx();

        foreach (X_AD_Browse_Field fieldFrom in browseFrom.getFields())
        {
            MBrowseField fieldTo = new MBrowseField(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(fieldFrom, fieldTo);
            fieldTo.Set_ValueOfColumn(MBrowseField.COLUMNNAME_AD_Browse_ID, browseTo.AD_Browse_ID);
            fieldTo.SaveEx();
        }

        return "@Ok@";
    }
}
