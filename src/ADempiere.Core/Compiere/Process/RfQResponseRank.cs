using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Rank RfQ Responses.
/// Line-for-line port of <c>org.compiere.process.RfQResponseRank</c> (279 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> →
/// <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>;
/// <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c>;
/// <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?)"/> over
/// <see cref="System.Data.Common.DbDataReader"/> (Java's explicit closes are the <c>using</c> declarations);
/// <c>BigDecimal.compareTo(x) != 0 / &gt; 0 / &lt; 0</c> → <c>!= 0m / &gt; 0m / &lt; 0m</c>;
/// <c>BigDecimal.signum()</c>-style tests are the same zero comparisons; <c>IllegalArgumentException</c> →
/// <see cref="ArgumentException"/> (the port's house rule for that Java type);
/// <c>log.info</c>/<c>log.fine</c>/<c>log.warning</c>/<c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Fine(string)"/>/<see cref="CLogger.Warning(string)"/>/
/// <see cref="CLogger.Log(LogLevel,string)"/>.</para>
/// <para><b>Absent dependencies — <c>MRfQ</c>, <c>MRfQLine</c>, <c>MRfQLineQty</c>, <c>MRfQResponseLine</c>,
/// <c>MRfQResponseLineQty</c>:</b> those models are not ported (only <see cref="MRfQResponse"/> is, in the ported
/// model set). The Java bodies this process calls are reproduced against the generated rows, with the same SQL,
/// filters, ordering and formulas:</para>
/// <list type="bullet">
/// <item><c>rfq</c> is loaded as <see cref="X_C_RfQ"/> (the same <c>C_RfQ</c> row Java's <c>new MRfQ(...)</c> loads;
/// the model cache is not reproduced). <c>MRfQ.isQuoteTotalAmtOnly()</c>/<c>isQuoteSelectedLines()</c> are
/// <see cref="IsQuoteTotalAmtOnly"/> / <see cref="IsQuoteSelectedLines"/> (the same <c>QuoteType</c> comparisons) and
/// <c>MRfQ.checkQuoteTotalAmtOnly()</c> is <see cref="CheckQuoteTotalAmtOnly"/>. <c>MRfQ.getLines()</c> is
/// <see cref="GetLines"/> and <c>MRfQ.getResponses(true,true)</c> is <see cref="GetResponses"/>; the response objects
/// are the ported <see cref="MRfQResponse"/> rows (same constructor from the result-set row).</item>
/// <item><c>MRfQLine.getQtys()</c> is <see cref="GetQtys(X_C_RfQLine)"/> (same query, same default-quantity creation
/// Java performs when a line has no quantity — reproduced as a new generated row with the same
/// <c>setClientOrg</c>/<c>C_RfQLine_ID</c> assignments, since the generated key column is getter-only). Java caches the
/// quantity array on the line; the port caches it per line id.</item>
/// <item><c>MRfQLineQty.getResponseQtys(boolean)</c> is <see cref="GetResponseQtys"/> (same query and
/// <c>onlyValidAmounts</c> filter; Java's empty <c>if (...) ; else list.add(...)</c> is inverted to
/// <c>if (!onlyValidAmounts || isValidAmt) add</c> because a bare <c>if (x) ;</c> is a C# error, CS0642).</item>
/// <item><c>MRfQResponseLine.getQtys(boolean)</c> is the overload <see cref="GetQtys(X_C_RfQResponseLine,bool)"/> (same
/// query, per-line cache) and <c>MRfQResponseLine.getRfQLine()</c> is not needed by this process — Java reads the RfQ
/// line quantity through <c>getRfQLineQty()</c>, reproduced as <see cref="GetRfQLineQty"/>.
/// <c>response.getLines(false)</c> is the ported <see cref="MRfQResponse.GetLines(bool)"/>.</item>
/// <item><c>MRfQResponseLineQty.isValidAmt()</c>/<c>getNetAmt()</c> and its <c>Comparator.compare</c> are
/// <see cref="IsValidAmt"/>, <see cref="GetNetAmt"/> and <see cref="RfQResponseLineQtyComparer"/> (same warnings,
/// same <c>-99/+99</c> invalid and <c>-9/+9</c> null-net results, same net comparison). Java's
/// <c>Arrays.sort(respQtys, respQtys[0])</c> passes the first row as the comparator because the model implements
/// <c>Comparator</c>; the port sorts with the equivalent <see cref="RfQResponseLineQtyComparer"/> instance. The Java
/// <c>ClassCastException</c> branches cannot occur with <see cref="IComparer{T}"/> and are documented, not
/// reproduced.</item>
/// <item><c>MRfQLineQty.isRfQQty()</c>/<c>isPurchaseQty()</c> and the generated Java boolean accessors become the
/// generated <c>IsRfQQty</c>/<c>IsPurchaseQty</c>/<c>IsActive</c>/<c>IsSelectedWinner</c> flag strings compared to
/// <c>"Y"</c>, and Java's generated setters become the same properties' setters (<c>setRanking</c>,
/// <c>setBestResponseAmt</c>, <c>setIsSelectedWinner</c>).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class RfQResponseRank : SvrProcess
{
    /// <summary>Quote type: total amount only.</summary>
    private const string QUOTETYPE_QuoteTotalOnly = "T";

    /// <summary>Quote type: quote selected lines.</summary>
    private const string QUOTETYPE_QuoteSelectedLines = "S";

    /// <summary>RfQ.</summary>
    private int p_C_RfQ_ID;

    /// <summary>RfQ line quantities cache (Java caches them on <c>MRfQLine</c>).</summary>
    private readonly Dictionary<int, X_C_RfQLineQty[]> m_qtys = [];

    /// <summary>Response line quantities cache (Java caches them on <c>MRfQResponseLine</c>).</summary>
    private readonly Dictionary<int, X_C_RfQResponseLineQty[]> m_responseQtys = [];

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	Java: `if (getParameter() == null) ; else log(...)`. The empty statement is inverted here because a bare
            //	`if (x) ;` is a C# error (CS0642): only a non-null parameter is an unknown parameter.
            if (para[i].GetParameter() is not null)
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_C_RfQ_ID = GetRecord_ID();
    } //	prepare

    /// <summary>
    /// Process.
    /// <para>
    /// - ignore 0 or invalid responses
    /// - rank among qty
    /// - for selected PO qty select winner
    /// - if all lines are winner - select that
    /// </para>
    /// </summary>
    /// <returns>message.</returns>
    protected override string? DoIt()
    {
        var rfq = new X_C_RfQ(GetCtx(), p_C_RfQ_ID, Get_TrxName());
        if (rfq.GetID() == 0)
        {
            throw new ArgumentException("No RfQ found");
        }

        log.Info(rfq.ToString());
        var error = CheckQuoteTotalAmtOnly(rfq);
        if (error is not null && error.Length > 0)
        {
            throw new Exception(error);
        }

        //	Get Completed, Active Responses
        var responses = GetResponses(rfq, true, true);
        log.Fine("doIt - #Responses=" + responses.Length);
        if (responses.Length == 0)
        {
            throw new ArgumentException("No completed RfQ Responses found");
        }

        if (responses.Length == 1)
        {
            responses[0].IsSelectedWinner = "Y";
            responses[0].SaveEx();
            return "Only one completed RfQ Response found";
        }

        //	Rank
        if (IsQuoteTotalAmtOnly(rfq))
        {
            RankResponses(rfq, responses);
        }
        else
        {
            RankLines(rfq, responses);
        }

        return "# " + responses.Length;
    } //	doIt

    /// <summary>
    /// Rank Lines.
    /// </summary>
    /// <param name="rfq">RfQ.</param>
    /// <param name="responses">responses.</param>
    private void RankLines(X_C_RfQ rfq, MRfQResponse[] responses)
    {
        var rfqLines = GetLines(rfq);
        if (rfqLines.Length == 0)
        {
            throw new ArgumentException("No RfQ Lines found");
        }

        //	 for all lines
        for (var i = 0; i < rfqLines.Length; i++)
        {
            //	RfQ Line
            var rfqLine = rfqLines[i];
            if (rfqLine.IsActive != "Y")
            {
                continue;
            }

            log.Fine("rankLines - " + rfqLine);
            var rfqQtys = GetQtys(rfqLine);
            for (var j = 0; j < rfqQtys.Length; j++)
            {
                //	RfQ Line Qty
                var rfqQty = rfqQtys[j];
                if (rfqQty.IsActive != "Y" || rfqQty.IsRfQQty != "Y")
                {
                    continue;
                }

                log.Fine("rankLines Qty - " + rfqQty);
                var respQtys = GetResponseQtys(rfqQty, false);
                for (var kk = 0; kk < respQtys.Length; kk++)
                {
                    //	Response Line Qty
                    var respQty = respQtys[kk];
                    if (respQty.IsActive != "Y" || !IsValidAmt(respQty))
                    {
                        respQty.Ranking = 999;
                        respQty.SaveEx();
                        log.Fine("  - ignored: " + respQty);
                    }
                } //	for all respones line qtys

                //	Rank RfQ Line Qtys
                respQtys = GetResponseQtys(rfqQty, false);
                if (respQtys.Length == 0)
                {
                    log.Fine("  - No Qtys with valid Amounts");
                }
                else
                {
                    //	Java: Arrays.sort(respQtys, respQtys[0]) - the model implements Comparator. The port sorts with
                    //	the equivalent comparer instance (see the type remarks).
                    Array.Sort(respQtys, new RfQResponseLineQtyComparer(this));
                    var lastRank = 1; //	multiple rank #1
                    var lastAmt = 0m;
                    var rank = 0;
                    for (var k = 0; k < respQtys.Length; k++)
                    {
                        var qty = respQtys[k];
                        if (qty.IsActive != "Y" || qty.Ranking == 999)
                        {
                            continue;
                        }

                        var netAmt = GetNetAmt(qty);
                        if (netAmt is null)
                        {
                            qty.Ranking = 999;
                            qty.SaveEx();
                            log.Fine("  - Rank 999: " + qty);
                            continue;
                        }

                        if (lastAmt != netAmt)
                        {
                            lastRank = rank + 1;
                            lastAmt = GetNetAmt(qty).GetValueOrDefault();
                        }

                        qty.Ranking = lastRank;
                        log.Fine("  - Rank " + lastRank + ": " + qty);
                        qty.SaveEx();
                        //	
                        if (rank == 0) //	Update RfQ
                        {
                            rfqQty.BestResponseAmt = GetNetAmt(qty);
                            rfqQty.SaveEx();
                        }

                        rank++;
                    }
                }
            } //	for all rfq line qtys
        } //	 for all rfq lines

        //	Select Winner based on line ranking
        MRfQResponse? winner = null;
        for (var ii = 0; ii < responses.Length; ii++)
        {
            var response = responses[ii];
            if (response.IsSelectedWinner == "Y")
            {
                response.IsSelectedWinner = "N";
            }

            var ranking = 0;
            var respLines = response.GetLines(false);
            for (var jj = 0; jj < respLines.Length; jj++)
            {
                //	Response Line
                var respLine = respLines[jj];
                if (respLine.IsActive != "Y")
                {
                    continue;
                }

                if (respLine.IsSelectedWinner == "Y")
                {
                    respLine.IsSelectedWinner = "N";
                }

                var respQtys = GetQtys(respLine, false);
                for (var kk = 0; kk < respQtys.Length; kk++)
                {
                    //	Response Line Qty
                    var respQty = respQtys[kk];
                    if (respQty.IsActive != "Y")
                    {
                        continue;
                    }

                    ranking += respQty.Ranking;
                    if (respQty.Ranking == 1
                        && GetRfQLineQty(respQty).IsPurchaseQty == "Y")
                    {
                        respLine.IsSelectedWinner = "Y";
                        respLine.SaveEx();
                        break;
                    }
                }
            }

            response.Ranking = ranking;
            response.SaveEx();
            log.Fine("- Response Ranking " + ranking + ": " + response);
            if (!IsQuoteSelectedLines(rfq)) //	no total selected winner if not all lines
            {
                if (winner is null && ranking > 0)
                {
                    winner = response;
                }

                if (winner is not null
                    && response.Ranking > 0
                    && response.Ranking < winner.Ranking)
                {
                    winner = response;
                }
            }
        }

        if (winner is not null)
        {
            winner.IsSelectedWinner = "Y";
            winner.SaveEx();
            log.Fine("- Response Winner: " + winner);
        }
    } //	rankLines

    /// <summary>
    /// Rank Response based on Header.
    /// </summary>
    /// <param name="rfq">RfQ (unused by Java's body, kept for the Java signature).</param>
    /// <param name="responses">responses.</param>
    private void RankResponses(X_C_RfQ rfq, MRfQResponse[] responses)
    {
        var ranking = 1;
        //	Responses Ordered by Price
        for (var ii = 0; ii < responses.Length; ii++)
        {
            var response = responses[ii];
            if (response.Price is not null
                && response.Price > 0m)
            {
                if ((response.IsSelectedWinner == "Y") != (ranking == 1))
                {
                    response.IsSelectedWinner = ranking == 1 ? "Y" : "N";
                }

                response.Ranking = ranking;
                //
                ranking++;
            }
            else
            {
                response.Ranking = 999;
                if (response.IsSelectedWinner == "Y")
                {
                    response.IsSelectedWinner = "N";
                }
            }

            response.SaveEx();
            log.Fine("rankResponse - " + response);
        }
    } //	rankResponses

    // ---------------------------------------------------------------- substitutes for the absent RfQ models

    /// <summary>
    /// Is Quote Total Amt Only (Java <c>MRfQ.isQuoteTotalAmtOnly</c>).
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <returns>true if the quote type is <c>T</c>.</returns>
    private static bool IsQuoteTotalAmtOnly(X_C_RfQ rfq)
        => string.Equals(QUOTETYPE_QuoteTotalOnly, rfq.QuoteType, StringComparison.Ordinal);

    /// <summary>
    /// Is Quote Selected Lines (Java <c>MRfQ.isQuoteSelectedLines</c>).
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <returns>true if the quote type is <c>S</c>.</returns>
    private static bool IsQuoteSelectedLines(X_C_RfQ rfq)
        => string.Equals(QUOTETYPE_QuoteSelectedLines, rfq.QuoteType, StringComparison.Ordinal);

    /// <summary>
    /// Is "Quote Total Amt Only" valid (Java <c>MRfQ.checkQuoteTotalAmtOnly</c>).
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <returns>null or error message.</returns>
    private string? CheckQuoteTotalAmtOnly(X_C_RfQ rfq)
    {
        if (!IsQuoteTotalAmtOnly(rfq))
        {
            return null;
        }

        //	Need to check Line Qty
        var lines = GetLines(rfq);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var qtys = GetQtys(line);
            if (qtys.Length > 1)
            {
                log.Warning("isQuoteTotalAmtOnlyValid - #" + qtys.Length + " - " + line);
                var msg = "@Line@ " + line.Line
                          + ": #@C_RfQLineQty@=" + qtys.Length + " - @IsQuoteTotalAmt@";
                return msg;
            }
        }

        return null;
    } //	checkQuoteTotalAmtOnly

    /// <summary>
    /// Get active RfQ lines (Java <c>MRfQ.getLines</c>).
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <returns>the active lines ordered by Line.</returns>
    private X_C_RfQLine[] GetLines(X_C_RfQ rfq)
    {
        var list = new List<X_C_RfQLine>();
        const string Sql = "SELECT * FROM C_RfQLine "
                           + "WHERE C_RfQ_ID=? AND IsActive='Y' "
                           + "ORDER BY Line";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { rfq.C_RfQ_ID }, rfq.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new X_C_RfQLine(GetCtx(), rs, rfq.Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    } //	getLines

    /// <summary>
    /// Get RfQ responses (Java <c>MRfQ.getResponses</c>).
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <param name="activeOnly">active responses only.</param>
    /// <param name="completedOnly">complete responses only.</param>
    /// <returns>the responses ordered by Price.</returns>
    private MRfQResponse[] GetResponses(X_C_RfQ rfq, bool activeOnly, bool completedOnly)
    {
        var list = new List<MRfQResponse>();
        var sql = "SELECT * FROM C_RfQResponse "
                  + "WHERE C_RfQ_ID=?";
        if (activeOnly)
        {
            sql += " AND IsActive='Y'";
        }

        if (completedOnly)
        {
            sql += " AND IsComplete='Y'";
        }

        sql += " ORDER BY Price";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { rfq.C_RfQ_ID }, rfq.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MRfQResponse(GetCtx(), rs, rfq.Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return [.. list];
    } //	getResponses

    /// <summary>
    /// Get the quantities of an RfQ line (Java <c>MRfQLine.getQtys()</c>), creating the default quantity when the line
    /// has none (exactly what Java's model does).
    /// </summary>
    /// <param name="line">RfQ line.</param>
    /// <returns>the active quantities ordered by Qty.</returns>
    private X_C_RfQLineQty[] GetQtys(X_C_RfQLine line)
    {
        if (m_qtys.TryGetValue(line.C_RfQLine_ID, out var cached))
        {
            return cached;
        }

        var list = new List<X_C_RfQLineQty>();
        const string Sql = "SELECT * FROM C_RfQLineQty "
                           + "WHERE C_RfQLine_ID=? AND IsActive='Y' "
                           + "ORDER BY Qty";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { line.C_RfQLine_ID },
                line.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new X_C_RfQLineQty(GetCtx(), rs, line.Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, Sql, e);
        }

        //	Create Default (1) - Java's MRfQLineQty(MRfQLine) constructor body
        if (list.Count == 0)
        {
            var qty = new X_C_RfQLineQty(GetCtx(), 0, line.Get_TrxName());
            qty.SetClientOrg(line);
            //	The generated C_RfQLine_ID column is getter-only, so Java's generated setter is the public
            //	Set_ValueOfColumn (never the protected Set_ValueNoCheck on another instance).
            qty.Set_ValueOfColumn("C_RfQLine_ID", line.C_RfQLine_ID);
            qty.SaveEx();
            list.Add(qty);
        }

        var result = list.ToArray();
        m_qtys[line.C_RfQLine_ID] = result;
        return result;
    } //	getQtys

    /// <summary>
    /// Get the active response quantities of an RfQ line quantity (Java <c>MRfQLineQty.getResponseQtys</c>).
    /// </summary>
    /// <param name="rfqQty">RfQ line quantity.</param>
    /// <param name="onlyValidAmounts">only valid amounts.</param>
    /// <returns>the response line quantities.</returns>
    private X_C_RfQResponseLineQty[] GetResponseQtys(X_C_RfQLineQty rfqQty, bool onlyValidAmounts)
    {
        var list = new List<X_C_RfQResponseLineQty>();
        const string Sql = "SELECT * FROM C_RfQResponseLineQty WHERE C_RfQLineQty_ID=? AND IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { rfqQty.C_RfQLineQty_ID },
                rfqQty.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var qty = new X_C_RfQResponseLineQty(GetCtx(), rs, rfqQty.Get_TrxName());
                //	Java's `if (onlyValidAmounts && !qty.isValidAmt()) ; else list.add(qty)` is inverted because a bare
                //	`if (x) ;` is a C# error (CS0642).
                if (!onlyValidAmounts || IsValidAmt(qty))
                {
                    list.Add(qty);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    } //	getResponseQtys

    /// <summary>
    /// Get the quantities of a response line (Java <c>MRfQResponseLine.getQtys(boolean)</c>).
    /// </summary>
    /// <param name="line">response line.</param>
    /// <param name="requery">requery.</param>
    /// <returns>the active quantity rows.</returns>
    private X_C_RfQResponseLineQty[] GetQtys(X_C_RfQResponseLine line, bool requery)
    {
        if (!requery && m_responseQtys.TryGetValue(line.C_RfQResponseLine_ID, out var cached))
        {
            return cached;
        }

        var list = new List<X_C_RfQResponseLineQty>();
        const string Sql = "SELECT * FROM C_RfQResponseLineQty "
                           + "WHERE C_RfQResponseLine_ID=? AND IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { line.C_RfQResponseLine_ID },
                line.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new X_C_RfQResponseLineQty(GetCtx(), rs, line.Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, Sql, e);
        }

        var result = list.ToArray();
        m_responseQtys[line.C_RfQResponseLine_ID] = result;
        return result;
    } //	getQtys

    /// <summary>
    /// Get the RfQ line quantity of a response quantity (Java <c>MRfQResponseLineQty.getRfQLineQty</c>).
    /// </summary>
    /// <param name="respQty">response line quantity.</param>
    /// <returns>the RfQ line quantity row.</returns>
    private X_C_RfQLineQty GetRfQLineQty(X_C_RfQResponseLineQty respQty)
        => new(GetCtx(), respQty.C_RfQLineQty_ID, respQty.Get_TrxName());

    /// <summary>
    /// Is the Amount (price - discount) Valid (Java <c>MRfQResponseLineQty.isValidAmt</c>).
    /// </summary>
    /// <param name="qty">response line quantity.</param>
    /// <returns>true if valid.</returns>
    private bool IsValidAmt(X_C_RfQResponseLineQty qty)
    {
        var price = qty.Price;
        if (price is null || price == 0m)
        {
            log.Warning("No Price - " + price);
            return false;
        }

        var discount = qty.Discount;
        if (discount is not null)
        {
            if (Math.Abs(discount.GetValueOrDefault()) > 100m)
            {
                log.Warning("Discount > 100 - " + discount);
                return false;
            }
        }

        var net = GetNetAmt(qty);
        if (net is null)
        {
            log.Warning("Net is null");
            return false;
        }

        if (net <= 0m)
        {
            log.Warning("Net <= 0 - " + net);
            return false;
        }

        return true;
    } //	isValidAmt

    /// <summary>
    /// Get Net Amt (price minus discount in %) (Java <c>MRfQResponseLineQty.getNetAmt</c>).
    /// </summary>
    /// <param name="qty">response line quantity.</param>
    /// <returns>net amount or null.</returns>
    private static decimal? GetNetAmt(X_C_RfQResponseLineQty qty)
    {
        var price = qty.Price;
        if (price is null || price == 0m)
        {
            return null;
        }

        //
        var discount = qty.Discount;
        if (discount is null || discount == 0m)
        {
            return price;
        }

        //	Calculate
        //	double result = price.doubleValue() * (100.0 - discount.doubleValue()) / 100.0;
        var factor = 100m - discount.GetValueOrDefault();
        return Math.Round(price.GetValueOrDefault() * factor / 100m, 2, MidpointRounding.AwayFromZero);
    } //	getNetAmt

    /// <summary>
    /// Java <c>MRfQResponseLineQty.compare(Object, Object)</c>: compares by net amount, with the same special results
    /// for invalid amounts/nulls. Java's <c>ClassCastException</c> branches cannot occur with
    /// <see cref="IComparer{T}"/>.
    /// </summary>
    private sealed class RfQResponseLineQtyComparer : IComparer<X_C_RfQResponseLineQty>
    {
        /// <summary>Owner (for the warnings and the net-amount helper).</summary>
        private readonly RfQResponseRank owner;

        /// <summary>Creates the comparer.</summary>
        /// <param name="owner">owner.</param>
        public RfQResponseLineQtyComparer(RfQResponseRank owner)
        {
            this.owner = owner;
        }

        /// <inheritdoc />
        public int Compare(X_C_RfQResponseLineQty? o1, X_C_RfQResponseLineQty? o2)
        {
            if (o1 is null)
            {
                throw new ArgumentException("o1 = null");
            }

            if (o2 is null)
            {
                throw new ArgumentException("o2 = null");
            }

            //
            if (!owner.IsValidAmt(o1))
            {
                return -99;
            }

            if (!owner.IsValidAmt(o2))
            {
                return +99;
            }

            var net1 = GetNetAmt(o1);
            if (net1 is null)
            {
                return -9;
            }

            var net2 = GetNetAmt(o2);
            if (net2 is null)
            {
                return +9;
            }

            return net1.GetValueOrDefault().CompareTo(net2.GetValueOrDefault());
        }
    } //	compare
} //	RfQResponseRank
