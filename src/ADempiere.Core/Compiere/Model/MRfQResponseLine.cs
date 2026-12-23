using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// RfQ Response Line Model.
/// Port of <c>org.compiere.model.MRfQResponseLine</c> (234 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt;
/// <see cref="DbDataReader"/>; <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>PreparedStatement</c>/
/// <c>ResultSet</c> -&gt; <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over
/// <see cref="DbDataReader"/> (Java's explicit closes are the <c>using</c> declarations);
/// <c>java.util.logging.Level.SEVERE</c> -&gt; <see cref="LogLevel.Severe"/>; <c>TimeUtil.addDays</c>/
/// <c>TimeUtil.getDaysBetween</c> -&gt; <see cref="TimeUtil.AddDays(DateTime?, int)"/>/
/// <see cref="TimeUtil.GetDaysBetween(DateTime?, DateTime?)"/>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_C_RfQResponseLine"/> cannot be edited): its
/// <c>C_RfQResponse_ID</c> and <c>C_RfQLine_ID</c> columns are getter-only, so the parent constructor writes them with the
/// public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (never the protected <c>Set_ValueNoCheck</c> on another
/// instance). <c>setClientOrg(response)</c> is <see cref="PO.SetClientOrg(PO)"/>; flag columns are <c>"Y"</c>/<c>"N"</c>
/// strings, so Java's <c>setIsSelectedWinner(false)</c>/<c>setIsSelfService(false)</c> are the generated property setters
/// with <c>"N"</c>, and <c>isActive()</c>/<c>isSelectedWinner()</c> are <see cref="X_C_RfQResponseLine.IsActive"/>/
/// <see cref="X_C_RfQResponseLine.IsSelectedWinner"/> compared to <c>"Y"</c>; <c>getDeliveryDays()/getDescription()/
/// getHelp()</c> are the generated column properties.</para>
/// <para><b>Dependencies now ported:</b> <see cref="MRfQ"/>, <see cref="MRfQLine"/>, <see cref="MRfQLineQty"/> and
/// <see cref="MRfQResponse"/> are in the live model set, so the parent constructor takes real <see cref="MRfQResponse"/>/
/// <see cref="MRfQLine"/> records, <see cref="GetRfQLine"/> returns a cached <see cref="MRfQLine"/> through
/// <see cref="MRfQLine.Get(IDictionary{string, object?}, int, string?)"/>, and the quantity creation of the parent
/// constructor instantiates <see cref="MRfQResponseLineQty"/> (ported next to this class in the staging set).</para>
/// <para><b>Gap this class closes</b> (documented by the already-portted models): <see cref="MRfQResponse"/> lines 34-39
/// record that <c>GetLines(bool)</c> returns the generated <see cref="X_C_RfQResponseLine"/> because this model was absent,
/// and it reproduces <c>MRfQResponseLine.getQtys(false)</c>/<c>getRfQLine()</c> as the private helpers
/// <c>GetQtys</c>/<c>GetRfQLine</c>; <c>MRfQResponseLineQty.getRfQLineQty()</c>/<c>getNetAmt()</c> are the private
/// <c>GetRfQLineQty</c>/<c>GetNetAmt</c> helpers there; <see cref="MRfQLineQty"/> lines 27-34 record the same absence for
/// the quantity model; <c>RfQResponseRank</c> lines 24-57 and <c>RfQCreatePO</c> lines 37-44 carry the inline
/// reproductions. All of those become rebasable once this class and <see cref="MRfQResponseLineQty"/> are relocated out of
/// staging (not edited by this port).</para>
/// <para><b>No separate <c>createQtys</c> helper:</b> the Java class has none — its parent constructor's "Also creates qtys
/// if RfQ Qty" loop <b>is</b> the quantity creation, ported verbatim into
/// <see cref="MRfQResponseLine(MRfQResponse, MRfQLine)"/> below (one <see cref="MRfQResponseLineQty"/> per active RfQ
/// quantity with <c>IsRfQQty</c>, the response line saved once before the first quantity is created).</para>
/// <para><b>No Java static <c>get</c>/<c>CCache</c>:</b> this Java class declares neither; the only caches are the
/// instance fields <c>m_rfqLine</c>/<c>m_qtys</c> reproduced below (the <c>CCache</c> lives on
/// <see cref="MRfQLine.Get"/>). Java declares no <c>getRfQResponse()</c> either — the only <c>getRfQResponse</c> in the
/// Java tree is <c>org.compiere.util.WebInfo.getRfQResponse</c>, which is a method of that class and returns an
/// <c>MRfQResponse</c>; no member is invented here.</para>
/// <para><b>Rebase opportunities (callers, not edited here):</b></para>
/// <list type="bullet">
/// <item><see cref="MRfQResponse"/>: <c>GetLines(bool)</c> can return <see cref="MRfQResponseLine"/> records (Java's SQL,
/// active filter and transaction handling already match), <see cref="MRfQResponse.GetRfQ"/> can return a cached
/// <see cref="MRfQ"/> via <see cref="MRfQ.Get"/>, the private <c>GetQtys</c>/<c>GetRfQLine</c>/<c>GetRfQLineQty</c>/
/// <c>GetNetAmt</c> substitutes disappear, and its three omitted parent constructors become portable (their dependencies
/// <see cref="MRfQ"/>, <see cref="MRfQLine"/>, <see cref="MRfQTopicSubscriber"/>, <see cref="Documents.MBPartner"/> and this
/// class all exist; the getter-only <c>C_RfQ_ID</c>/<c>AD_User_ID</c> columns are written with
/// <c>Set_ValueOfColumn</c>).</item>
/// <item><c>Compiere.Process.RfQResponseRank</c> / <c>Compiere.Process.RfQCreatePO</c>: Java's <c>response.getLines(false)</c>
/// returning <c>MRfQResponseLine[]</c>, <c>respLine.getQtys(false)</c> and <c>respQty.getRfQLineQty()</c> replace the
/// generated-row helpers and the per-line-id quantity caches.</item>
/// <item><c>Compiere.Model.MRfQTopicSubscriber</c> lines 26-29: its note that <c>MRfQResponse(MRfQ, MRfQTopicSubscriber)</c>
/// still cannot be ported "until <c>MRfQResponseLine</c> exists" is now obsolete.</item>
/// <item><c>Compiere.Util.WebInfo</c> lines 33-36/1005-1041: its "MRfQResponse is not ported, so no response is created"
/// note and no-response path can be rebased onto <c>new MRfQResponse(rfq, bp)</c> once the parent constructors above are
/// restored.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MRfQResponseLine : X_C_RfQResponseLine
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRfQResponseLine));

    /// <summary>RfQ Line (Java's <c>m_rfqLine</c>).</summary>
    private MRfQLine? m_rfqLine;

    /// <summary>Quantities (Java's <c>m_qtys</c>).</summary>
    private MRfQResponseLineQty[]? m_qtys;

    /// <summary>
    /// Persistency Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQResponseLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    /// <remarks>Java's commented-out <c>if (ignored != 0) throw new IllegalArgumentException("Multi-Key")</c> has no
    /// counterpart (the generated C# class has no multi-key constructor).</remarks>
    public MRfQResponseLine(IDictionary<string, object?> ctx, int C_RfQResponseLine_ID, string? trxName)
        : base(ctx, C_RfQResponseLine_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQResponseLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor. Also creates qtys if RfQ Qty. Is saved if there are qtys(!).
    /// </summary>
    /// <param name="response">response.</param>
    /// <param name="line">line.</param>
    public MRfQResponseLine(MRfQResponse response, MRfQLine line)
        : base(response.GetCtx(), 0, response.Get_TrxName())
    {
        SetClientOrg(response);
        //	The generated C_RfQResponse_ID / C_RfQLine_ID columns are getter-only, so Java's generated setters are
        //	Set_ValueOfColumn here (never the protected Set_ValueNoCheck on another instance).
        Set_ValueOfColumn(COLUMNNAME_C_RfQResponse_ID, response.C_RfQResponse_ID);
        Set_ValueOfColumn(COLUMNNAME_C_RfQLine_ID, line.C_RfQLine_ID);
        //
        DeliveryDays = line.DeliveryDays;
        Description = line.Description;
        Help = line.Help;
        //
        IsSelectedWinner = "N"; //	setIsSelectedWinner (false)
        IsSelfService = "N"; //	setIsSelfService (false)
        //
        var qtys = line.GetQtys();
        foreach (var lineQty in qtys)
        {
            if (lineQty.IsActive == "Y" && lineQty.IsRfQQty == "Y")
            {
                if (GetID() == 0) //	save this line
                {
                    Save();
                }

                var qty = new MRfQResponseLineQty(this, lineQty);
                qty.SaveEx();
            }
        }
    }

    /// <summary>
    /// Get Quantities.
    /// </summary>
    /// <returns>array of quantities.</returns>
    public MRfQResponseLineQty[] GetQtys() => GetQtys(false);

    /// <summary>
    /// Get Quantities.
    /// </summary>
    /// <param name="requery">requery.</param>
    /// <returns>array of quantities.</returns>
    /// <remarks>Java's explicit <c>rs.close()</c>/<c>pstmt.close()</c> pair (and the defensive re-close in the second
    /// <c>try</c> block) is the <c>using</c> declarations. Java does not refresh the transaction name of the cached rows
    /// here (unlike <c>MRfQResponse.getLines</c>), so neither does the port.</remarks>
    public MRfQResponseLineQty[] GetQtys(bool requery)
    {
        if (m_qtys is not null && !requery)
        {
            return m_qtys;
        }

        var list = new List<MRfQResponseLineQty>();
        const string Sql = "SELECT * FROM C_RfQResponseLineQty "
                           + "WHERE C_RfQResponseLine_ID=? AND IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [C_RfQResponseLine_ID], Get_TrxName());
            using var reader = pstmt.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRfQResponseLineQty(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        m_qtys = [.. list];
        return m_qtys;
    }

    /// <summary>
    /// Get RfQ Line.
    /// </summary>
    /// <returns>rfq line.</returns>
    /// <remarks>Java's <c>MRfQLine.get(ctx, id, trxName)</c> is the cached static factory
    /// <see cref="MRfQLine.Get(IDictionary{string, object?}, int, string?)"/> (its <c>CCache</c> is on that class, not on
    /// this one).</remarks>
    public MRfQLine GetRfQLine()
    {
        m_rfqLine ??= MRfQLine.Get(GetCtx(), C_RfQLine_ID, Get_TrxName());
        return m_rfqLine;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MRfQResponseLine[");
        sb.Append(GetID()).Append(",Winner=").Append(IsSelectedWinner == "Y")
            .Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Calculate Complete Date (also used to verify)
        if (DateWorkStart is not null && DeliveryDays != 0)
        {
            DateWorkComplete = TimeUtil.AddDays(DateWorkStart, DeliveryDays);
        }
        //	Calculate Delivery Days
        else if (DateWorkStart is not null && DeliveryDays == 0 && DateWorkComplete is not null)
        {
            DeliveryDays = TimeUtil.GetDaysBetween(DateWorkStart, DateWorkComplete);
        }
        //	Calculate Start Date
        else if (DateWorkStart is null && DeliveryDays != 0 && DateWorkComplete is not null)
        {
            DateWorkStart = TimeUtil.AddDays(DateWorkComplete, DeliveryDays * -1);
        }

        if (IsActive != "Y")
        {
            IsSelectedWinner = "N"; //	setIsSelectedWinner (false)
        }

        return true;
    }

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (IsActive != "Y")
        {
            var qtys = GetQtys(false);
            foreach (var qty in qtys)
            {
                if (qty.IsActive == "Y")
                {
                    qty.IsActive = "N"; //	setIsActive (false)
                    qty.SaveEx();
                }
            }
        }

        return success;
    }
}
