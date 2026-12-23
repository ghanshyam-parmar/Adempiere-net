using Compiere.Process;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// MPrintFormat Process.
/// Performs Copy existing or Create from Table.
/// Called when pressing the Copy/Create button in Window Print Format.
/// Port of <c>org.compiere.print.MPrintFormatProcess</c>.
/// </summary>
/// <remarks>
/// Substitutions: Java extends <c>org.compiere.process.SvrProcess</c> → <see cref="SvrProcess"/> with
/// <see cref="Prepare"/> / <see cref="DoIt"/> overridden (Java's <c>throws Exception</c> has no C# counterpart);
/// <c>BigDecimal</c> → <see cref="decimal"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>;
/// <c>new BigDecimal(pf.getItemCount())</c> → <see cref="decimal"/> conversion in <see cref="AddLog(int, DateTime?, decimal?, string?)"/>.
/// Java's parameters are non-null when the branch is taken, so the ported <c>intValue()</c> reads are explicit casts of
/// the checked non-null values. <see cref="MPrintFormat.CreateFromTable"/> and <see cref="MPrintFormat.Copy"/> answer
/// nullable references; Java dereferences the result, so the port uses the null-forgiving operator exactly where the
/// Java code would throw a <c>NullPointerException</c>.
/// </remarks>
public class MPrintFormatProcess : SvrProcess
{
    /// <summary>PrintFormat.</summary>
    private decimal? m_AD_PrintFormat_ID;

    /// <summary>Table.</summary>
    private decimal? m_AD_Table_ID;

    /// <summary>
    /// Prepare - get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Do nothing.
            }
            else if (name == "AD_PrintFormat_ID")
            {
                m_AD_PrintFormat_ID = (decimal?)para[i].GetParameter();
            }
            else if (name == "AD_Table_ID")
            {
                m_AD_Table_ID = (decimal?)para[i].GetParameter();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter="
                                         + para[i].GetParameterName());
            }
        }
    }   //  prepare

    /// <summary>
    /// Perform process.
    /// <para>If AD_Table_ID is not null, create from table, otherwise copy from AD_PrintFormat_ID.</para>
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        if (m_AD_Table_ID is decimal adTableId && adTableId > 0)
        {
            log.Info("Create from AD_Table_ID=" + m_AD_Table_ID);
            var pf = MPrintFormat.CreateFromTable(GetCtx(), (int)adTableId, GetRecord_ID(), Get_TrxName())!;
            AddLog((int)adTableId, null, new decimal(pf.GetItemCount()), pf.Name);
            return pf.Name + " #" + pf.GetItemCount();
        }

        if (m_AD_PrintFormat_ID is decimal adPrintFormatId && adPrintFormatId > 0)
        {
            log.Info("Copy from AD_PrintFormat_ID=" + m_AD_PrintFormat_ID);
            var pf = MPrintFormat.Copy(GetCtx(), (int)adPrintFormatId, GetRecord_ID());
            AddLog((int)adPrintFormatId, null, new decimal(pf.GetItemCount()), pf.Name);
            return pf.Name + " #" + pf.GetItemCount();
        }

        throw new Exception(MESSAGE_InvalidArguments);
    }   //	doIt
}   //	MPrintFormatProcess
