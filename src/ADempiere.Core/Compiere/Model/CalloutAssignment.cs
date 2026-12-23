using System.Data.Common;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Resource Assignment Callout.
/// Line-for-line port of <c>org.compiere.model.CalloutAssignment</c> (113 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the Java method name
/// <c>product</c> dispatches to <see cref="Product"/> (the reflection helper tries the Java name and its PascalCase
/// form).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>GridTab</c>/<c>GridField</c> are the ported
/// <see cref="Compiere.Model.GridTab"/>/<see cref="Compiere.Model.GridField"/>.</description></item>
/// <item><description><c>DB.prepareStatement(sql, null)</c> + <c>setInt(1, …)</c> + <c>executeQuery()</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> with the positional argument list and the
/// ported <see cref="SqlStatement.ExecuteReader()"/>; <c>ResultSet.next()/getInt/getString/getBigDecimal</c> →
/// <see cref="DbDataReader.Read"/>/<see cref="DbDataReader.GetInt32"/>/<see cref="DbDataReader.GetString"/>/
/// <see cref="DbDataReader.GetDecimal"/> guarded with <see cref="DbDataReader.IsDBNull"/> (Java's
/// <c>getBigDecimal</c> may also return null for a nullable column). The Java <c>finally { DB.close(rs, pstmt); }</c>
/// is the <c>using</c> disposal of the same statement and reader, as in the ported <see cref="MChat"/>.</description></item>
/// <item><description><c>java.util.logging.Level</c> → <see cref="LogLevel"/>; Java's inherited
/// <c>log</c> field is the ported <see cref="CalloutEngine"/>'s protected <c>Log</c>.</description></item>
/// <item><description><c>Integer.valueOf(M_Product_ID)</c> → the boxed <see cref="int"/>; <c>BigDecimal</c> →
/// <see cref="decimal"/>?; <c>mTab.getTableName()</c> → <see cref="GridTab.GetTableName()"/>.</description></item>
/// <item><description><b>Null text</b>: Java builds <c>Name += " (" + Description + ")"</c> and would render
/// <c>"null (…)"</c> if the resource assignment had no name; C# string concatenation renders a null operand as
/// <see cref="string.Empty"/>. The guard and every column write are unchanged.</description></item>
/// </list>
/// </remarks>
public class CalloutAssignment : CalloutEngine
{
    /// <summary>
    /// Assignment_Product: sets <c>M_Product_ID</c> and <c>Description</c>, and the quantity field of the tab
    /// (Java <c>product</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Product(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        //	get value
        var s_ResourceAssignment_ID = (int)value;
        if (s_ResourceAssignment_ID == 0)
        {
            return "";
        }

        var m_Product_ID = 0;
        string? name = null;
        string? description = null;
        decimal? qty = null;
        const string Sql = "SELECT p.M_Product_ID, ra.Name, ra.Description, ra.Qty "
                           + "FROM S_ResourceAssignment ra"
                           + " INNER JOIN M_Product p ON (p.S_Resource_ID=ra.S_Resource_ID) "
                           + "WHERE ra.S_ResourceAssignment_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [s_ResourceAssignment_ID]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                m_Product_ID = reader.GetInt32(0);
                name = reader.IsDBNull(1) ? null : reader.GetString(1);
                description = reader.IsDBNull(2) ? null : reader.GetString(2);
                qty = reader.IsDBNull(3) ? null : reader.GetDecimal(3);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "product", e);
        }

        Log.Fine("S_ResourceAssignment_ID=" + s_ResourceAssignment_ID + " - M_Product_ID=" + m_Product_ID);
        if (m_Product_ID != 0)
        {
            mTab.SetValue("M_Product_ID", m_Product_ID);
            if (description is not null)
            {
                name += " (" + description + ")";
            }

            if (!".".Equals(name))
            {
                mTab.SetValue("Description", name);
            }

            //
            var variable = "Qty";	//	TimeExpenseLine
            if (mTab.GetTableName()?.StartsWith("C_Order") == true)
            {
                variable = "QtyOrdered";
            }
            else if (mTab.GetTableName()?.StartsWith("C_Invoice") == true)
            {
                variable = "QtyInvoiced";
            }

            if (qty is not null)
            {
                mTab.SetValue(variable, qty);
            }

            mTab.SetValue("QtyEntered", qty); //	red1 BR2836655-Resource Assignment always return Qty 1
        }

        return "";
    }	//	product
}
