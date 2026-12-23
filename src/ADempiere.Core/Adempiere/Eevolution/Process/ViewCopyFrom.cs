using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Copy View from other View.
/// Port of <c>org.eevolution.process.ViewCopyFrom</c> (94 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>. The Java package is <c>org.eevolution.process</c>
/// (not <c>org.compiere.process</c> as the work item listed), so the C# namespace is
/// <c>Adempiere.Eevolution.Process</c> and the eventual home is
/// <c>Adempiere\Eevolution\Process\ViewCopyFrom.cs</c>. The models it copies (<see cref="MView"/>,
/// <see cref="MViewDefinition"/>, <see cref="MViewColumn"/>) are ported in <c>Adempiere\Model</c>.</para>
/// <para><b>Substitutions</b> (house rules):</para>
/// <list type="bullet">
/// <item><c>viewTo.copyValues(viewFrom, viewTo)</c>, <c>viewDefinitionTo.copyValues(...)</c>,
/// <c>viewColumnTo.copyValues(...)</c> → the static <see cref="PO.CopyValues(PO, PO)"/> (Java calls the static
/// <c>PO.copyValues</c> through the instance); same source/target pair and same force semantics.</item>
/// <item><c>viewTo.getName()/setName()/getValue()/setValue()</c> → the generated <see cref="X_AD_View"/>
/// <c>Name</c>/<c>Value</c> properties.</item>
/// <item><c>viewFrom.getViewDefinitions()</c>: the ported <see cref="MView.getViewDefinitions()"/> still returns the
/// generated <see cref="X_AD_View_Definition"/> rows (its documented gap), so each row is re-loaded as
/// <see cref="MViewDefinition"/> by <c>AD_View_Definition_ID</c> before the Java loop body runs; the loop body, order,
/// queries and copies are unchanged.</item>
/// <item><c>viewDefinitionTo.setAD_View_ID(...)</c> and <c>viewColumnTo.setAD_View_Definition_ID(...)</c>: those
/// generated columns are getter-only in the C# port (Java's generated setter uses <c>set_ValueNoCheck</c>), so the same
/// write is made with the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> on the target row — the
/// documented substitution used by the sibling ports (<c>AcctSchemaCopyAcct</c>, <c>MContainer</c>); the other
/// standard values are not touched.</item>
/// <item><c>MView.COLUMNNAME_AD_View_ID.equals(...)</c> is kept as the same constant comparison;
/// <c>getParameterAsInt()</c> is the ported <see cref="ProcessInfoParameter.GetParameterAsInt()"/>;
/// <c>log.log(Level.SEVERE, ...)</c> → <see cref="CLogger.Log(LogLevel, string)"/>.</item>
/// <item>Java's dangling <c>if (para.getParameter() == null) ;</c> is an empty statement and does not gate the name
/// check below it. It is kept as an empty block (never as an <c>if (...) ; else</c> chain) so the Java control flow is
/// preserved exactly.</item>
/// </list>
/// <para><b>Preserved Java behaviour</b>: the target view keeps its own <c>Name</c>/<c>Value</c> (they are captured
/// before the copy and restored after it), definitions and their columns are created new
/// (<c>AD_View_ID</c>/<c>AD_View_Definition_ID</c> = 0), re-parented to the target view, and the process returns
/// <c>"@Ok@"</c>.</para>
/// </remarks>
public class ViewCopyFrom : SvrProcess
{
    /// <summary>Record ID.</summary>
    protected int p_Record_ID = 0;

    /// <summary>Source View ID.</summary>
    protected int p_AD_View_ID = 0;

    /// <inheritdoc />
    protected override void Prepare()
    {
        p_Record_ID = GetRecord_ID();
        var parameters = GetParameter();
        foreach (var para in parameters)
        {
            var name = para.GetParameterName();
            if (para.GetParameter() is null)
            {
                //	Java: empty statement here; the parameter-name check below runs regardless.
            }

            if (MView.COLUMNNAME_AD_View_ID.Equals(name))
            {
                p_AD_View_ID = para.GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var viewFrom = new MView(GetCtx(), p_AD_View_ID, Get_TrxName());
        var viewTo = new MView(GetCtx(), p_Record_ID, Get_TrxName());

        var name = viewTo.Name;
        var value = viewTo.Value;

        PO.CopyValues(viewFrom, viewTo);
        viewTo.Name = name;
        viewTo.Value = value;
        viewTo.SaveEx();

        foreach (var viewDefinitionFromRow in viewFrom.getViewDefinitions())
        {
            var viewDefinitionFrom = new MViewDefinition(GetCtx(),
                viewDefinitionFromRow.AD_View_Definition_ID, Get_TrxName());
            var viewDefinitionTo = new MViewDefinition(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(viewDefinitionFrom, viewDefinitionTo);
            viewDefinitionTo.Set_ValueOfColumn(X_AD_View_Definition.COLUMNNAME_AD_View_ID,
                viewTo.AD_View_ID);
            viewDefinitionTo.SaveEx();

            foreach (var viewColumnFrom in viewDefinitionFrom.GetADViewColumns())
            {
                var viewColumnTo = new MViewColumn(GetCtx(), 0, Get_TrxName());
                PO.CopyValues(viewColumnFrom, viewColumnTo);
                viewColumnTo.Set_ValueOfColumn(X_AD_View_Column.COLUMNNAME_AD_View_Definition_ID,
                    viewDefinitionTo.AD_View_Definition_ID);
                viewColumnTo.SaveEx();
            }
        }

        return "@Ok@";
    }
}
