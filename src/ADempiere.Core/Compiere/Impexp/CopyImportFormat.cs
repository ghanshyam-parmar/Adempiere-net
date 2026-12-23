using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Impexp;

/// <summary>
/// Copy Import Format (lines).
/// Port of <c>org.compiere.impexp.CopyImportFormat</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>BigDecimal.intValue()</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsBigDecimal"/>; <c>SQLException</c>/<c>Exception</c> →
/// <see cref="Exception"/> (no checked exceptions).
/// <para>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item>Java's <c>MImpFormat</c>/<c>MImpFormatRow</c> live in the same package; this port has them in
/// <see cref="Compiere.Model"/> (ported earlier and already compiled), so they are imported rather than shadowed by
/// the staging classes of the same names.</item>
/// <item>The port's <see cref="MImpFormatRow"/> has only the standard and reader constructors; Java's
/// <c>MImpFormatRow(MImpFormat parent, MImpFormatRow original)</c> copy constructor is not on disk there. The same
/// steps are executed inline: create a new row with ID 0, <see cref="PO.CopyValues(PO, PO)"/> from the original,
/// <see cref="PO.SetClientOrg(PO)"/> from the parent format and write <c>AD_ImpFormat_ID</c> (the generated column has
/// no setter, so <see cref="PO.Set_ValueOfColumn(string?, object?)"/> is used). The Java constructor's ID-0 defaults
/// (<c>DecimalPoint="."</c>, <c>DivideBy100=false</c>) are overwritten by the copy in both implementations.</item>
/// <item>Java throws <c>java.lang.Exception</c> for the not-found/copy errors; the port throws
/// <see cref="AdempiereException"/> (the same unchecked path through <see cref="SvrProcess.DoIt"/>).</item>
/// </list>
/// </para>
/// </remarks>
public class CopyImportFormat : SvrProcess
{
    private int from_AD_ImpFormat_ID;
    private int to_AD_ImpFormat_ID;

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
                //	Java: empty statement
            }
            else if (string.Equals(name, "AD_ImpFormat_ID", StringComparison.Ordinal))
            {
                from_AD_ImpFormat_ID = para[i].GetParameterAsBigDecimal() is decimal value ? (int)value : 0;
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        to_AD_ImpFormat_ID = GetRecord_ID();
    }	//	Prepare

    /// <summary>
    /// Process Copy.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        log.Info("doIt = From=" + from_AD_ImpFormat_ID + " To=" + to_AD_ImpFormat_ID);
        var from = new MImpFormat(GetCtx(), from_AD_ImpFormat_ID, Get_TrxName());
        if (from.AD_ImpFormat_ID != from_AD_ImpFormat_ID)
        {
            throw new AdempiereException("From Format not found - " + from_AD_ImpFormat_ID);
        }

        //
        var to = new MImpFormat(GetCtx(), to_AD_ImpFormat_ID, Get_TrxName());
        if (to.AD_ImpFormat_ID != to_AD_ImpFormat_ID)
        {
            throw new AdempiereException("To Format not found - " + from_AD_ImpFormat_ID);
        }

        //
        if (from.AD_Table_ID != to.AD_Table_ID)
        {
            throw new AdempiereException("From-To do Not have same Format Table");
        }

        //
        var rows = from.GetRows();	//	incl. inactive
        for (var i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            //	Java: MImpFormatRow copy = new MImpFormatRow (to, row); (parent/copy constructor, see remarks)
            var copy = new MImpFormatRow(to.GetCtx(), 0, to.Get_TrxName());
            PO.CopyValues(row, copy);
            copy.SetClientOrg(to);
            copy.Set_ValueOfColumn("AD_ImpFormat_ID", to.AD_ImpFormat_ID);
            if (!copy.Save())
            {
                throw new AdempiereException("Copy error");
            }
        }

        var msg = "#" + rows.Length;
        if (!string.Equals(from.FormatType, to.FormatType, StringComparison.Ordinal))
        {
            return msg + " - Note: Format Type different!";
        }

        return msg;
    }	//	DoIt

}	//	CopyImportFormat
