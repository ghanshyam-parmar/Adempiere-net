using System.Text;
using Compiere.Db.Core;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Shared helpers of the "Create From" forms: the business-partner order/receipt loader. Port of
/// <c>org.compiere.apps.form.CreateFromHelper</c>.
/// </summary>
/// <remarks>
/// <para>Java keeps one protected loader here (moved out of <c>org.compiere.grid.CreateFrom</c> by FR [ 114 ]); the port
/// keeps the same visibility and semantics so the <c>VCreateFrom*</c> forms can reuse it.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>ArrayList&lt;KeyNamePair&gt;</c> → <see cref="List{T}"/> of <see cref="KeyNamePair"/>.</item>
/// <item><c>DB.TO_CHAR(column, displayType, AD_Language)</c> is not declared by the ported <see cref="DB"/>; the local
/// <see cref="ToChar"/> helper delegates to the configured database, exactly like the port's other SQL builders (see
/// <c>CreateFrom.ToChar</c> and <c>MSystem.ToChar</c>).</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// (positional <c>?</c> parameters, <see cref="System.Data.Common.DbDataReader"/> results): Java's
/// <c>pstmt.setInt(1, …)</c> becomes the parameter list, Java's 1-based <c>ResultSet</c> ordinals become 0-based reader
/// ordinals and <c>DB.close(rs, pstmt)</c> becomes the <c>using</c> scopes (the port's statement and reader are
/// disposable).</item>
/// <item><c>log.log(Level.SEVERE, sql, e)</c> → <see cref="CLogger.Log(LogLevel,string,Exception?)"/>; Java builds the
/// logger with <c>getCLogger(getClass())</c>, approximated by the declaring type (the class is not sealed in Java, but
/// no subclass changes the logger).</item>
/// </list>
/// <para>The class has no constant, no constructor of its own and no nested type in Java.</para>
/// </remarks>
public class CreateFromHelper
{
    /// <summary>Logger (Java <c>log</c>, created per subclass).</summary>
    protected readonly CLogger log = CLogger.GetCLogger(typeof(CreateFromHelper));

    /// <summary>
    /// Loads the business partner's open orders or material receipts (Java <c>loadOrderData</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    /// <param name="forInvoice">whether the invoiced quantity is compared instead of the delivered one.</param>
    /// <param name="m_Warehouse_ID">the warehouse to restrict to; 0 lists every warehouse.</param>
    /// <returns>the order id/display pairs, ordered by order date.</returns>
    protected List<KeyNamePair> LoadOrderData(int cBPartner_ID, bool forInvoice, int m_Warehouse_ID)
    {
        var list = new List<KeyNamePair>();

        //	Display
        var display = new StringBuilder("o.DocumentNo||' - ' ||")
            .Append(ToChar("o.DateOrdered", DisplayType.Date, Env.GetAD_Language(Env.GetCtx())))
            .Append("||' - '||")
            .Append(ToChar("o.GrandTotal", DisplayType.Amount, Env.GetAD_Language(Env.GetCtx())));
        //
        var column = "ol.QtyDelivered";
        if (forInvoice)
        {
            column = "ol.QtyInvoiced";
        }

        var sql = new StringBuilder("SELECT o.C_Order_ID,").Append(display)
            .Append(" FROM C_Order o "
            + "WHERE o.C_BPartner_ID=? AND o.IsSOTrx='N' AND o.DocStatus IN ('CL','CO')"
            + " AND o.C_Order_ID IN "
                + "(SELECT ol.C_Order_ID FROM C_OrderLine ol"
                + " WHERE ol.QtyOrdered - ").Append(column).Append(" != 0) ");
        if (m_Warehouse_ID > 0)
        {
            sql = sql.Append(" AND o.M_Warehouse_ID=? ");
        }

        sql = sql.Append("ORDER BY o.DateOrdered");
        //
        var parameters = new List<object?> { cBPartner_ID };
        if (m_Warehouse_ID > 0)
        {
            //	only active for material receipts
            parameters.Add(m_Warehouse_ID);
        }

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new KeyNamePair(
                    reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                    reader.IsDBNull(1) ? "" : reader.GetString(1)));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return list;
    }   //	loadOrderData

    /// <summary>
    /// Builds a <c>TO_CHAR</c> expression for a column (the unported <c>DB.TO_CHAR</c>; Java throws
    /// <c>IllegalArgumentException</c> when a required parameter is missing, then delegates to the database).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="adLanguage">the language.</param>
    /// <returns>the SQL expression.</returns>
    private static string ToChar(string columnName, int displayType, string? adLanguage)
    {
        if (columnName.Length == 0 || adLanguage is null)
        {
            throw new ArgumentException("Required parameter missing");
        }

        //	Java: DB.TO_CHAR -> s_cc.getDatabase().TO_CHAR (a NullReferenceException when no connection is configured).
        return CConnection.Get().GetDatabase()!.TO_CHAR(columnName, displayType, adLanguage);
    }
}
