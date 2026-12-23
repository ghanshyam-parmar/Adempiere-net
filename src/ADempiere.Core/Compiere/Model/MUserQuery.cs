using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// User Query Model.
/// Line-for-line port of <c>org.compiere.model.MUserQuery</c> (450 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>java.math.BigDecimal</c> → <see cref="decimal"/>;
/// <c>PreparedStatement.setInt/setString</c> → the positional parameter array of
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}, string?)"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>org.adempiere.exceptions.AdempiereException</c> →
/// <see cref="AdempiereException"/>; <c>toUpperCase()</c> → <see cref="string.ToUpperInvariant"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Env.parseContext(Env.getCtx(), targetWindowNo, "", false)</c> is not ported (the ported <c>Env</c> slice
/// has no <c>parseContext</c>; see the private copies in <c>MRelationType</c>/<c>MLookupFactory</c>). Parsing the empty
/// string yields the empty string, and <see cref="MQuery.AddRestriction(string?)"/> ignores an empty clause, so the call
/// site is kept with the equivalent empty clause — it adds no restriction, exactly as in Java.</item>
/// <item><c>code.split(Pattern.quote(SEPARATOR), -1)</c> → <see cref="string.Split(string?)"/>: both keep trailing empty
/// segments. The field split of Java drops trailing empty segments while .NET keeps them; the port's per-index
/// <c>length &gt; 0</c> guards make the extra trailing empty strings inert, and <c>j == 0</c>/<c>j == 1</c> are still the
/// first two segments, so the parsed query is identical.</item>
/// <item><c>DisplayType.getNumberFormat(dt).parse(text)</c>: the ported <see cref="DecimalFormat"/> only formats, so the
/// equivalent <see cref="decimal.Parse(string, NumberStyles, IFormatProvider)"/> is used with the format's culture.</item>
/// <item><c>DisplayType.getDateFormat_JDBC().parse(...).getTime()</c> →
/// <see cref="DisplayType.GetDateFormat_Jdbc"/><c>.Parse(...)</c> (<see cref="DateTime"/>).</item>
/// <item>Java declares <c>GridField field</c> inside the value branches and again after the loop; C# forbids two locals
/// of that name in nested scopes (CS0136), so the branch locals are named <c>valueField</c>/<c>value2Field</c>.</item>
/// <item>Java passes a possibly-null <c>getTargetMField(...)</c> result to <c>parseString</c>, which dereferences it and
/// therefore throws when the column is not found; the port passes the same value with the null-forgiving operator so
/// the identical failure surfaces.</item>
/// <item>Java's <c>ValueNamePair.equals(Object)</c> only matches another <c>ValueNamePair</c> (it returns false for a
/// <c>String</c>), so the operator guards that compare <c>MQuery.OPERATORS[...]</c> with the operator string are always
/// false in Java; <see cref="ValueNamePair.Equals(object?)"/> has the same contract in the port, so the line-for-line
/// comparison preserves that behaviour exactly.</item>
/// </list>
/// <para>Absent classes: none used by this port. The optional <c>MUserQueryColumn</c> helper class of Java's UI layer is
/// not referenced by this model; the query columns are read through the ported <see cref="GridField"/>.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MUserQuery : X_AD_UserQuery
{
    /// <summary>Field separator.</summary>
    public const string FIELD_SEPARATOR = "<^>";

    /// <summary>Segment separator.</summary>
    public const string SEGMENT_SEPARATOR = "<~>";

    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MUserQuery));

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MUserQuery));

    /// <summary>
    /// Get all active queries of client for Tab.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Tab_ID">tab.</param>
    /// <returns>array of queries.</returns>
    public static MUserQuery[] Get(IDictionary<string, object?> ctx, int AD_Tab_ID)
    {
        var AD_User_ID = Env.GetAD_User_ID(ctx);
        var sql = "SELECT * FROM AD_UserQuery "
                  + "WHERE AD_Client_ID=? AND AD_Tab_ID=? AND IsActive='Y' "
                  + "AND AD_User_ID in (0, " + AD_User_ID + ") "
                  + "ORDER BY Name";
        var AD_Client_ID = Env.GetAD_Client_ID(ctx);
        var list = new List<MUserQuery>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_Client_ID, AD_Tab_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MUserQuery(ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
        return [.. list];
    }

    /// <summary>
    /// Get Specific Tab Query.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Tab_ID">tab.</param>
    /// <param name="name">name.</param>
    /// <returns>query or null.</returns>
    public static MUserQuery? Get(IDictionary<string, object?> ctx, int AD_Tab_ID, string? name)
    {
        var AD_User_ID = Env.GetAD_User_ID(ctx);
        var sql = "SELECT * FROM AD_UserQuery "
                  + "WHERE AD_Client_ID=? AND AD_Tab_ID=? AND UPPER(Name) LIKE ? AND IsActive='Y' "
                  + "AND AD_User_ID in (0, " + AD_User_ID + ") "
                  + "ORDER BY Name";
        var AD_Client_ID = Env.GetAD_Client_ID(ctx);
        if (name is null)
        {
            name = "%";
        }
        MUserQuery? retValue = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                new object?[] { AD_Client_ID, AD_Tab_ID, name.ToUpperInvariant() });
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MUserQuery(ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
        return retValue;
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_UserQuery_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MUserQuery(IDictionary<string, object?> ctx, int AD_UserQuery_ID, string? trxName)
        : base(ctx, AD_UserQuery_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MUserQuery(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parses the stored code of this user query into a <see cref="MQuery"/>.
    /// </summary>
    /// <param name="AD_Table_ID">table id.</param>
    /// <param name="targetWindowNo">target window number.</param>
    /// <param name="gridFields">grid fields.</param>
    /// <returns>The parsed query.</returns>
    public MQuery GetQuery(int AD_Table_ID, int targetWindowNo, GridField[] gridFields)
    {
        var openBrackets = 0;
        var m_query = new MQuery(AD_Table_ID);
        // Java: m_query.addRestriction(Env.parseContext(Env.getCtx(), targetWindowNo, "", false));
        // Env.parseContext is not ported; parsing the empty string returns "", which adds no restriction (see the type
        // remarks).
        m_query.AddRestriction("");
        //m_query.addRestriction(Env.parseContext(Env.getCtx(), m_targetWindowNo, m_whereExtended, false));

        var code = Code;
        Log.Fine("Parse user query: " + code);
        var segments = code!.Split(SEGMENT_SEPARATOR);

        for (var i = 0; i < segments.Length; i++)
        {
            string? columnName = null;
            string? @operator = null;
            object? value = null;
            object? value2 = null;
            string? andor = null;
            string? left_bracket = null;
            string? right_bracket = null;
            var fields = segments[i].Split(FIELD_SEPARATOR);
            for (var j = 0; j < fields.Length; j++)
            {
                // column
                if (j == 0)
                {
                    //for (ValueNamePair vnp : columnValueNamePairs)
                    //{
                    //	if (vnp.getValue().equals(fields[j]))
                    //	{
                    columnName = fields[j];
                    continue;
                    //}
                    //}
                }
                // operator
                else if (j == 1)
                {
                    foreach (var vnp in MQuery.OPERATORS)
                    {
                        if (vnp.Value.Equals(fields[j], StringComparison.Ordinal))
                        {
                            @operator = vnp.Value;
                            break;
                        }
                    }
                }
                // value
                else if (j == 2 && fields[j].Length > 0)
                {
                    var valueField = GetTargetMField(gridFields, columnName);
                    value = ParseString(valueField!, fields[j]);
                }
                // value 2
                else if (j == 3 && fields[j].Length > 0)
                {
                    var value2Field = GetTargetMField(gridFields, columnName);
                    value2 = ParseString(value2Field!, fields[j]);
                }
                // and/or
                else if (j == 4 && fields[j].Length > 0)
                {
                    if (i != 0)
                    {
                        andor = fields[j];
                    }
                }
                else if (j == 5 && fields[j].Length > 0)
                {
                    left_bracket = fields[j];
                }
                else if (j == 6 && fields[j].Length > 0)
                {
                    right_bracket = fields[j];
                }
            }

            //
            var field = GetTargetMField(gridFields, columnName);
            if (field is null)
            {
                continue;
            }
            //boolean isProductCategoryField = isProductCategoryField(field.getAD_Column_ID());
            var columnSql = field.GetColumnSQL(false);

            var lBrackets = left_bracket;
            if (lBrackets is not null)
            {
                openBrackets += lBrackets.Length;
            }
            var rBrackets = right_bracket;
            if (rBrackets is not null)
            {
                openBrackets -= rBrackets.Length;
            }

            var and = true;
            if (i > 0)
            {
                and = !"OR".Equals(andor, StringComparison.Ordinal);
            }
            //	Op
            var op = (object?)@operator;
            if (op is null)
            {
                continue;
            }

            if (value is null)
            {
                if (MQuery.OPERATORS[MQuery.EQUAL_INDEX].Equals(op)
                    || MQuery.OPERATORS[MQuery.NOT_EQUAL_INDEX].Equals(op))
                {
                    m_query.AddRestriction(columnSql, @operator!, null,
                        columnName!, null, and, openBrackets);
                }
                else
                {
                    continue;
                }
            }
            else
            {
                var parsedValue = ParseValue(field, value);
                if (parsedValue is null)
                {
                    continue;
                }
                var infoDisplay = value.ToString();
                if (field.IsLookup())
                {
                    infoDisplay = field.GetLookup()!.GetDisplay(value);
                }
                else if (field.GetDisplayType() == DisplayType.YesNo)
                {
                    infoDisplay = Msg.GetMsg(Env.GetCtx(), infoDisplay);
                }

                if (MQuery.OPERATORS[MQuery.BETWEEN_INDEX].Equals(op))
                {
                    if (value2 is null)
                    {
                        continue;
                    }
                    var parsedValue2 = ParseValue(field, value2);
                    var infoDisplay_to = value2.ToString();
                    if (parsedValue2 is null)
                    {
                        continue;
                    }
                    m_query.AddRangeRestriction(columnSql, parsedValue, parsedValue2,
                        columnName!, infoDisplay, infoDisplay_to, and, openBrackets);
                }
                else
                {
                    m_query.AddRestriction(columnSql, @operator!, parsedValue,
                        columnName!, infoDisplay, and, openBrackets);
                }
            }
        }
        return m_query;
    }

    /// <summary>
    /// Get Target MField.
    /// </summary>
    /// <param name="fields">Array of GridField.</param>
    /// <param name="columnName">column name.</param>
    /// <returns>GridField.</returns>
    public GridField? GetTargetMField(GridField[] fields, string? columnName)
    {
        if (columnName is null)
        {
            return null;
        }
        for (var c = 0; c < fields.Length; c++)
        {
            var field = fields[c];
            if (columnName.Equals(field.GetColumnName(), StringComparison.Ordinal))
            {
                return field;
            }
        }
        return null;
    }

    /// <summary>
    /// Parse String.
    /// </summary>
    /// <param name="field">column.</param>
    /// <param name="input">value.</param>
    /// <returns>data type corrected value.</returns>
    private object? ParseString(GridField field, string? input)
    {
        Log.Log(LogLevel.Fine, "Parse: " + field + ":" + input);
        if (input is null)
        {
            return null;
        }
        var dt = field.GetDisplayType();
        try
        {
            //	Return Integer
            if (dt == DisplayType.Integer
                || (DisplayType.IsID(dt) && field.GetColumnName().EndsWith("_ID", StringComparison.Ordinal)))
            {
                var i = int.Parse(input, CultureInfo.InvariantCulture);
                return i;
            }
            //	Return BigDecimal
            else if (DisplayType.IsNumeric(dt))
            {
                return decimal.Parse(input, NumberStyles.Number, DisplayType.GetNumberFormat(dt).Culture);
            }
            //	Return Timestamp
            else if (DisplayType.IsDate(dt))
            {
                var time = default(DateTime);
                try
                {
                    time = DisplayType.GetDateFormat_Jdbc().Parse(input);
                    return time;
                }
                catch (Exception e)
                {
                    Log.Log(LogLevel.Severe, input + "(" + input.GetType() + ")" + e);
                    time = DisplayType.GetDateFormat(dt).Parse(input);
                }
                return time;
            }
            else if (dt == DisplayType.YesNo)
            {
                return input == "Y";
            }
            else
            {
                return input;
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "Object=" + input, ex);
            return null;
        }
    }

    /// <summary>
    /// Parse Value.
    /// </summary>
    /// <param name="field">column.</param>
    /// <param name="input">value.</param>
    /// <returns>data type corrected value.</returns>
    private object? ParseValue(GridField field, object? input)
    {
        if (input is null)
        {
            return null;
        }
        var dt = field.GetDisplayType();
        try
        {
            //	Return Integer
            if (dt == DisplayType.Integer
                || (DisplayType.IsID(dt) && field.GetColumnName().EndsWith("_ID", StringComparison.Ordinal)))
            {
                if (input is int)
                {
                    return input;
                }
                var i = int.Parse(input.ToString()!, CultureInfo.InvariantCulture);
                return i;
            }
            //	Return BigDecimal
            else if (DisplayType.IsNumeric(dt))
            {
                if (input is decimal)
                {
                    return input;
                }
                return decimal.Parse(input.ToString()!, NumberStyles.Number,
                    DisplayType.GetNumberFormat(dt).Culture);
            }
            //	Return Timestamp
            else if (DisplayType.IsDate(dt))
            {
                if (input is DateTime)
                {
                    return input;
                }
                var time = default(DateTime);
                try
                {
                    time = DisplayType.GetDateFormat_Jdbc().Parse(input.ToString()!);
                    return time;
                }
                catch (Exception e)
                {
                    Log.Log(LogLevel.Severe, input + "(" + input.GetType() + ")" + e);
                    time = DisplayType.GetDateFormat(dt).Parse(input.ToString()!);
                }
                return time;
            }
            //	Return Y/N for Boolean
            else if (input is bool booleanValue)
            {
                return booleanValue ? "Y" : "N";
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "Object=" + input, ex);
            var error = ex.Message;
            if (string.IsNullOrEmpty(error))
            {
                error = ex.ToString();
            }
            var errMsg = new StringBuilder();
            errMsg.Append(field.GetColumnName()).Append(" = ").Append(input).Append(" - ").Append(error);
            //
            throw new AdempiereException(errMsg.ToString());
            //return null;
        }

        return input;
    }
}
