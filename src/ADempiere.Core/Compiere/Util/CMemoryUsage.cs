using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Memory Usage Info.
/// Port of <c>org.compiere.util.CMemoryUsage</c> (125 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java extends <c>java.lang.management.MemoryUsage</c>, a JDK class with no .NET counterpart. The port keeps the four
/// amounts and exposes the inherited <c>getInit()</c>/<c>getUsed()</c>/<c>getCommitted()</c>/<c>getMax()</c> as members of
/// this class (<see cref="GetInit"/>, <see cref="GetUsed"/>, <see cref="GetCommitted"/>, <see cref="GetMax"/>); the
/// second Java constructor <c>CMemoryUsage(MemoryUsage)</c> is not ported because there is no <c>MemoryUsage</c> type to
/// accept.
/// </para>
/// <para>
/// Java's <c>getMax()</c> returns <c>-1</c> when the maximum is undefined; that convention is unchanged, so
/// <see cref="GetCommittedPercent"/> keeps Java's division by that value. Java's local variable named <c>base</c> is a
/// C# keyword and is renamed <c>baseValue</c> (the arithmetic is unchanged). <c>DecimalFormat</c>/<c>DisplayType</c> are
/// the ported classes from <c>Compiere.Util</c>.
/// </para>
/// </remarks>
public class CMemoryUsage
{
    /// <summary>Initial amount of memory (bytes).</summary>
    private readonly long m_init;

    /// <summary>Used amount of memory (bytes).</summary>
    private readonly long m_used;

    /// <summary>Committed amount of memory (bytes).</summary>
    private readonly long m_committed;

    /// <summary>Maximum amount of memory (bytes), <c>-1</c> when undefined.</summary>
    private readonly long m_max;

    /// <summary>Format.</summary>
    private static readonly DecimalFormat s_format = DisplayType.GetNumberFormat(DisplayType.Integer);

    /// <summary>
    /// Detail Constructor.
    /// </summary>
    /// <param name="init">Init.</param>
    /// <param name="used">Used.</param>
    /// <param name="committed">Committed.</param>
    /// <param name="max">Max.</param>
    public CMemoryUsage(long init, long used, long committed, long max)
    {
        m_init = init;
        m_used = used;
        m_committed = committed;
        m_max = max;
    }	//	CMemoryUsage

    /// <summary>Get Initial memory.</summary>
    /// <returns>The initial amount (bytes).</returns>
    public long GetInit() => m_init;

    /// <summary>Get Used memory.</summary>
    /// <returns>The used amount (bytes).</returns>
    public long GetUsed() => m_used;

    /// <summary>Get Committed memory.</summary>
    /// <returns>The committed amount (bytes).</returns>
    public long GetCommitted() => m_committed;

    /// <summary>Get Max memory.</summary>
    /// <returns>The maximum amount (bytes), <c>-1</c> when undefined.</returns>
    public long GetMax() => m_max;

    /// <summary>
    /// Get Free (Committed-Used) Memory.
    /// </summary>
    /// <returns>Memory.</returns>
    public long GetFree()
    {
        return GetCommitted() - GetUsed();
    }	//	getFree

    /// <summary>
    /// Get Free (Committed-Used) Memory Percent.
    /// </summary>
    /// <returns>Memory percent.</returns>
    public int GetFreePercent()
    {
        var baseValue = GetCommitted();
        var no = GetFree() * 100;
        if (no == 0)
        {
            return 0;
        }

        var percent = no / baseValue;
        return (int)percent;
    }	//	getFree

    /// <summary>
    /// Get Committed (Max-Committed) Memory Percent.
    /// </summary>
    /// <returns>Memory percent.</returns>
    public int GetCommittedPercent()
    {
        var baseValue = GetMax();
        var no = GetCommitted() * 100;
        if (no == 0)
        {
            return 0;
        }

        var percent = no / baseValue;
        return (int)percent;
    }	//	getCommittedPercent

    /// <summary>
    /// Format k/M.
    /// </summary>
    /// <param name="info">Memory amount.</param>
    /// <returns>String info.</returns>
    private string Format(long info)
    {
        var infoK = info / 1024;
        if (infoK == 0)
        {
            return info.ToString(CultureInfo.InvariantCulture);
        }

        var infoM = infoK / 1024;
        if (infoM == 0)
        {
            return s_format.Format(info);
        }

        return s_format.Format(infoK) + "k";
    }	//	format

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.Append("Init=").Append(Format(GetInit()))
            .Append(", Used=").Append(Format(GetUsed()))
            .Append(", Free=").Append(Format(GetFree()))
            .Append(" ").Append(GetFreePercent())
            .Append("%, Committed=").Append(Format(GetCommitted()))
            .Append(" ").Append(GetCommittedPercent())
            .Append("%, Max=").Append(Format(GetMax()));
        return sb.ToString();
    }	//	toString
}	//	CMemoryUsage
