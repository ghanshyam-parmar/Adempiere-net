using System.Data.Common;
using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Automatic Matching. Inv
/// Port of <c>org.compiere.acct.Matcher</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>;
/// <c>ResultSet</c> → <see cref="DbDataReader"/>; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>.</item>
/// <item>Java's <c>finally { DB.close(rs, pstmt); }</c> becomes <c>using</c> declarations.</item>
/// <item>JDBC's 1-based <c>ResultSet</c> column numbers are converted to the 0-based
/// <see cref="DbDataReader"/> ordinals (JDBC 1 → .NET 0, and so on).</item>
/// <item>Java would raise a <see cref="NullReferenceException"/> when <c>m1.Qty</c>, <c>m2.Qty</c> or a
/// <c>DateTrx</c> column is SQL <c>NULL</c> (<c>BigDecimal.min</c>/<c>Timestamp.before</c> dereference them). Those
/// columns are mandatory in the M_MatchPO dictionary, so <see cref="ReadDecimal"/> and <see cref="ReadTimestamp"/>
/// coerce <c>NULL</c> to <c>0m</c> / <see cref="DateTime.MinValue"/> instead of throwing, which keeps the port free
/// of <c>Nullable&lt;T&gt;.Value</c> dereferences.</item>
/// <item><c>Env.ZERO</c> is not exposed by the ported <see cref="Env"/>; the Java
/// <c>Qty.compareTo(Env.ZERO) == 0</c> test is written against the <c>0m</c> literal.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; the quantity is appended with the invariant culture so
/// the generated SQL literal is culture-independent, as BigDecimal.toString is in Java.</item>
/// <item><c>SQLException</c> → <see cref="Exception"/> (ADO.NET providers throw provider-specific exceptions).</item>
/// <item>Java's <c>protected CLogger log = CLogger.getCLogger(getClass())</c> is created in the constructor from
/// <see cref="object.GetType"/>, because a C# field initializer cannot call that instance method.</item>
/// </list>
/// </remarks>
public class Matcher
{
    /// <summary>Constructor.</summary>
    /// <param name="adClientId">Client.</param>
    /// <param name="trxName">Transaction.</param>
    public Matcher(int adClientId, string? trxName)
    {
        m_AD_Client_ID = adClientId;
        m_trxName = trxName;
        //	Java's field initializer uses getClass(); C# field initializers cannot call instance members,
        //	so the logger is created here from the runtime type instead.
        log = CLogger.GetCLogger(GetType());
    }   //	Matcher

    /// <summary>Client.</summary>
    private int m_AD_Client_ID;

    /// <summary>Transaction.</summary>
    private string? m_trxName;

    /// <summary>Logger.</summary>
    protected readonly CLogger log;

    /// <summary>
    /// Matching.
    /// <para>
    /// Derive Invoice-Receipt Match from PO-Invoice and PO-Receipt.
    /// Purchase Order (20)
    /// - Invoice1 (10)
    /// - Invoice2 (10)
    /// - Receipt1 (5)
    /// - Receipt2 (15)
    /// </para>
    /// <para>
    /// (a) Creates Directs
    /// - Invoice1 - Receipt1 (5)
    /// - Invoice2 - Receipt2 (10)
    /// </para>
    /// <para>
    /// (b) Creates Indirects
    /// - Invoice1 - Receipt2 (5)
    /// (Not imlemented)
    /// </para>
    /// </summary>
    /// <returns>Number of records created.</returns>
    public int Match()
    {
        var counter = 0;
        //	(a) Direct Matches
        var sql = "SELECT m1.AD_Client_ID,m2.AD_Org_ID, "			//	1..2
                  + "m1.C_InvoiceLine_ID,m2.M_InOutLine_ID,m1.M_Product_ID, "	// 	3..5
                  + "m1.DateTrx,m2.DateTrx, m1.Qty, m2.Qty "					//	6..9
                  + "FROM M_MatchPO m1, M_MatchPO m2 "
                  + "WHERE m1.C_OrderLine_ID=m2.C_OrderLine_ID"
                  + " AND m1.M_InOutLine_ID IS NULL"
                  + " AND m2.C_InvoiceLine_ID IS NULL"
                  + " AND m1.M_Product_ID=m2.M_Product_ID"
                  + " AND m1.AD_Client_ID=?"						//	#1
                  //	Not existing Inv Matches
                  + "	AND NOT EXISTS (SELECT * FROM M_MatchInv mi "
                  + "WHERE mi.C_InvoiceLine_ID=m1.C_InvoiceLine_ID AND mi.M_InOutLine_ID=m2.M_InOutLine_ID)";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { m_AD_Client_ID }, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var qty1 = ReadDecimal(rs, 7);
                var qty2 = ReadDecimal(rs, 8);
                var Qty = decimal.Min(qty1, qty2);
                if (Qty.CompareTo(0m) == 0)
                {
                    continue;
                }

                var dateTrx1 = ReadTimestamp(rs, 5);
                var dateTrx2 = ReadTimestamp(rs, 6);
                var DateTrx = dateTrx1;
                if (dateTrx1 < dateTrx2)
                {
                    DateTrx = dateTrx2;
                }

                //
                var AD_Client_ID = rs.IsDBNull(0) ? 0 : rs.GetInt32(0);
                var AD_Org_ID = rs.IsDBNull(1) ? 0 : rs.GetInt32(1);
                var C_InvoiceLine_ID = rs.IsDBNull(2) ? 0 : rs.GetInt32(2);
                var M_InOutLine_ID = rs.IsDBNull(3) ? 0 : rs.GetInt32(3);
                var M_Product_ID = rs.IsDBNull(4) ? 0 : rs.GetInt32(4);
                //
                if (CreateMatchInv(AD_Client_ID, AD_Org_ID,
                        M_InOutLine_ID, C_InvoiceLine_ID,
                        M_Product_ID, DateTrx, Qty))
                {
                    counter++;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "match", e);
        }
        //	Java's finally DB.close(rs, pstmt) is covered by the using declarations.

        log.Fine("Matcher.match - Client_ID=" + m_AD_Client_ID
                 + ", Records created=" + counter);
        return counter;
    }	//	match

    /// <summary>Create MatchInv record.</summary>
    /// <param name="AD_Client_ID">Client.</param>
    /// <param name="AD_Org_ID">Org.</param>
    /// <param name="M_InOutLine_ID">Receipt.</param>
    /// <param name="C_InvoiceLine_ID">Invoice.</param>
    /// <param name="M_Product_ID">Product.</param>
    /// <param name="DateTrx">Date.</param>
    /// <param name="Qty">Qty.</param>
    /// <returns><see langword="true"/> if record created.</returns>
    private bool CreateMatchInv(int AD_Client_ID, int AD_Org_ID,
        int M_InOutLine_ID, int C_InvoiceLine_ID,
        int M_Product_ID, DateTime DateTrx, decimal Qty)
    {
        log.Fine("InvLine=" + C_InvoiceLine_ID + ",Rec=" + M_InOutLine_ID + ", Qty=" + Qty + ", " + DateTrx);

        //	MMatchInv inv = new MMatchInv ();
        var M_MatchInv_ID = DB.GetNextID(AD_Client_ID, "M_MatchInv", m_trxName);
        //
        var sql = new StringBuilder("INSERT INTO M_MatchInv ("
                                    + "M_MatchInv_ID, "
                                    + "AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy, "
                                    + "M_InOutLine_ID,C_InvoiceLine_ID, "
                                    + "M_Product_ID,DateTrx,Qty, "
                                    + "Processing,Processed,Posted) VALUES (")
            .Append(M_MatchInv_ID).Append(", ")
            .Append(AD_Client_ID).Append(",").Append(AD_Org_ID).Append(",'Y',SysDate,0,SysDate,0, ")
            .Append(M_InOutLine_ID).Append(",").Append(C_InvoiceLine_ID).Append(", ")
            .Append(M_Product_ID).Append(",").Append(DB.To_Date(DateTrx, true)).Append(",")
            .Append(Qty.ToString(CultureInfo.InvariantCulture))
            .Append(", 'N','Y','N')");
        var no = DB.ExecuteUpdate(sql.ToString(), null, m_trxName);
        return no == 1;
    }	//	createMatchInv

    /// <summary>Reads a decimal column, mapping SQL <c>NULL</c> to <c>0m</c>.</summary>
    /// <param name="reader">Reader positioned on a row.</param>
    /// <param name="ordinal">0-based column ordinal.</param>
    /// <returns>The value, or <c>0m</c> when the column is <c>NULL</c>.</returns>
    private static decimal ReadDecimal(DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? 0m : reader.GetDecimal(ordinal);

    /// <summary>Reads a timestamp column, mapping SQL <c>NULL</c> to <see cref="DateTime.MinValue"/>.</summary>
    /// <param name="reader">Reader positioned on a row.</param>
    /// <param name="ordinal">0-based column ordinal.</param>
    /// <returns>The value, or <see cref="DateTime.MinValue"/> when the column is <c>NULL</c>.</returns>
    private static DateTime ReadTimestamp(DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? DateTime.MinValue : reader.GetDateTime(ordinal);
}	//	Matcher
