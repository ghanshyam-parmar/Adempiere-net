using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Adempiere.Controller;

/// <summary>
/// Controller of the record-info dialog: it builds the "who/when" info text and the change-log rows for a whole record or
/// for one specific column. Port of <c>org.adempiere.controller.RecordInfoController</c>.
/// </summary>
/// <remarks>
/// <para>The Java split is kept: the controller is free of Swing and only produces text and data, the
/// <c>Compiere.Apps.RecordInfo</c> dialog renders it.</para>
/// <para>The controller data is loaded from <c>AD_ChangeLog</c> when the record id is valid and the current role's
/// preference type is <c>Client</c>, exactly as Java does; <see cref="IsOk"/> reports whether that load completed.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.util.Vector&lt;Vector&lt;String&gt;&gt;</c> → <see cref="List{T}"/> of
/// <see cref="IList{T}"/> (<see cref="GetData"/> returns <see cref="IList{T}"/> of <see cref="IList{T}"/>).</item>
/// <item><c>java.lang.StringBuffer</c> → <see cref="StringBuilder"/> (<see cref="GetInfo"/> returns its
/// <see cref="object.ToString"/>).</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>; <c>java.math.BigDecimal</c> → <see cref="decimal"/>.</item>
/// <item><c>java.text.SimpleDateFormat</c>/<c>java.text.DecimalFormat</c> → the ported
/// <see cref="Compiere.Util.SimpleDateFormat"/> / <see cref="Compiere.Util.DecimalFormat"/>; their format method is
/// <c>Format</c>.</item>
/// <item><c>PreparedStatement</c> + <c>setInt</c> + <c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, null)</c>
/// plus <c>SqlStatement.ExecuteReader()</c>; the JDBC <c>getInt/getTimestamp/getString</c> calls are the
/// <see cref="JdbcRead"/> accessors, which keep JDBC's NULL coercion. The two Java <c>try</c>/<c>catch</c> blocks and the
/// explicit <c>close()</c> calls collapse into the <c>using</c> declarations of the statement and reader.</item>
/// <item><c>Timestamp.valueOf(String)</c> → <see cref="DateTime.TryParse(string?, IFormatProvider?, DateTimeStyles, out DateTime)"/>
/// with the invariant culture: a value that does not parse keeps the raw change-log text, which is what Java's
/// exception handler effectively produced; <c>new BigDecimal(String)</c>/<c>Integer.valueOf(String)</c> likewise become
/// <c>TryParse</c>.</item>
/// <item><c>MRole.PREFERENCETYPE_Client</c> has no constant on the ported <c>MRole</c>, so the same value (<c>"C"</c>) is
/// declared as <c>PreferenceTypeClient</c> and compared against <c>MRole.GetDefault().PreferenceType</c> (the generated
/// property in place of <c>getPreferenceType()</c>).</item>
/// <item>The ported <see cref="MColumn"/> has no <c>getAD_Val_Rule_ID()</c>/<c>getAD_Val_Rule()</c>/<c>getEntityType()</c>, so
/// those values are read from the same <c>AD_Column</c> row through the <c>PO</c> value layer
/// (<c>Get_ValueAsInt</c>/<c>Get_ValueAsString</c>), and the generated getter's cast becomes
/// <c>new X_AD_Val_Rule(ctx, id, null)</c> — the same record the Java getter loaded.</item>
/// <item><c>X_AD_Reference.getAD_Reference_ID()</c> → the generated <c>AD_Reference_ID</c> property;
/// <c>get_Translation("Name")</c> (Java's one-argument overload) → <c>Get_Translation("Name", Env.GetAD_Language(ctx))</c>.</item>
/// <item><c>MTable.getName()</c> and <c>MUser.getName()</c> → the generated <c>Name</c> property of
/// <c>X_AD_Table</c>/<c>X_AD_User</c>.</item>
/// <item><c>isOk()</c> is <c>protected</c> in Java; the port makes it <see langword="public"/> because C# has no
/// package-level access and callers outside the inheritance chain need the load result.</item>
/// <item><c>Util.cleanAmp</c> is written fully qualified (<c>Compiere.Util.Util.CleanAmp</c>): in the
/// <c>Adempiere.Controller</c> namespace the simple name <c>Util</c> would bind to the <c>Adempiere.Util</c> namespace.
/// Its ported return is nullable, so the column-name list coalesces to <see cref="string.Empty"/>.</item>
/// <item><c>dse</c>/<c>mField</c> are nullable: the Java constructors legitimately pass <see langword="null"/> for the
/// field (whole-record info) and for the data status event (column info), and the port marks them so.</item>
/// </list>
/// </remarks>
public class RecordInfoController
{
    /// <summary>
    /// Preference type <c>Client</c> (Java <c>MRole.PREFERENCETYPE_Client</c>). Only a client-level preference may read
    /// the change log.
    /// </summary>
    private const string PreferenceTypeClient = "C";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(RecordInfoController));

    /// <summary>The change-log data, one inner list per row (Java <c>m_data</c>).</summary>
    private readonly List<IList<string?>> m_data = new();

    /// <summary>The info text (Java <c>m_info</c>).</summary>
    private readonly StringBuilder m_info = new();

    /// <summary>The specific field, or <see langword="null"/> for the whole record (Java <c>m_Field</c>).</summary>
    private GridField? m_Field;

    /// <summary>The dialog title (Java <c>m_Title</c>).</summary>
    private string? m_Title;

    /// <summary>Whether the change log was loaded successfully (Java <c>m_IsLoaded</c>).</summary>
    private bool m_IsLoaded;

    /// <summary>Date-time format (Java <c>m_dateTimeFormat</c>).</summary>
    private readonly SimpleDateFormat m_dateTimeFormat =
        DisplayType.GetDateFormat(DisplayType.DateTime, Env.GetLanguage(Env.GetCtx()));

    /// <summary>Date format (Java <c>m_dateFormat</c>, which Java also builds from <c>DisplayType.DateTime</c>).</summary>
    private readonly SimpleDateFormat m_dateFormat =
        DisplayType.GetDateFormat(DisplayType.DateTime, Env.GetLanguage(Env.GetCtx()));

    /// <summary>Number format (Java <c>m_numberFormat</c>).</summary>
    private readonly DecimalFormat m_numberFormat =
        DisplayType.GetNumberFormat(DisplayType.Number, Env.GetLanguage(Env.GetCtx()));

    /// <summary>Amount format (Java <c>m_amtFormat</c>).</summary>
    private readonly DecimalFormat m_amtFormat =
        DisplayType.GetNumberFormat(DisplayType.Amount, Env.GetLanguage(Env.GetCtx()));

    /// <summary>Integer format (Java <c>m_intFormat</c>).</summary>
    private readonly DecimalFormat m_intFormat =
        DisplayType.GetNumberFormat(DisplayType.Integer, Env.GetLanguage(Env.GetCtx()));

    /// <summary>
    /// Standard constructor: loads the info and the change log (Java
    /// <c>RecordInfoController(String, DataStatusEvent, GridField)</c>).
    /// </summary>
    /// <param name="title">the dialog title.</param>
    /// <param name="dse">the data status event, or <see langword="null"/> when <paramref name="mField"/> is given.</param>
    /// <param name="mField">the specific field, or <see langword="null"/> for the whole record.</param>
    public RecordInfoController(string? title, DataStatusEvent? dse, GridField? mField)
    {
        DynInit(dse, title, mField);
    }

    /// <summary>
    /// Dynamic initialisation: builds the info text, the title and the change-log rows (Java
    /// <c>dynInit(DataStatusEvent, String, GridField)</c>).
    /// </summary>
    /// <param name="dse">data status event, or <see langword="null"/>.</param>
    /// <param name="title">the base title.</param>
    /// <param name="mField">the specific field, or <see langword="null"/>.</param>
    private void DynInit(DataStatusEvent? dse, string? title, GridField? mField)
    {
        m_Field = mField;
        //	Yamel Senih FR[ 146 ] Add support to change log in a specific column
        //	2015-12-03
        //	For Field
        var recordId = 0;
        var adTableId = 0;
        var adColumnId = 0;
        string? uuid = null;
        if (m_Field is not null)
        {
            //	Set Values
            recordId = m_Field.GetGridTab()?.GetRecord_ID() ?? 0;
            uuid = m_Field.GetGridTab()?.GetUUID();
            adTableId = m_Field.GetGridTab()?.GetAD_Table_ID() ?? 0;
            adColumnId = m_Field.GetAD_Column_ID();
            //
            var column = MColumn.Get(Env.GetCtx(), adColumnId);
            var reference = new X_AD_Reference(Env.GetCtx(), m_Field.GetDisplayType(), null);
            var format = DisplayType.GetNumberFormat(reference.AD_Reference_ID);
            var table = MTable.Get(Env.GetCtx(), adTableId);
            var infoTable = new StringBuilder();
            infoTable.Append("SELECT * FROM ").Append(table?.GetTableName()).Append(" WHERE ");
            //  Info
            m_info.Append(infoTable).Append(m_Field.GetColumnName()).Append('=').Append(m_Field.GetValue()).Append(';');
            if (uuid is not null)
            {
                m_info.Append('\n').Append(infoTable).Append("UUID='").Append(uuid).Append("';");
            }

            var adLanguage = Env.GetAD_Language(Env.GetCtx());
            m_info.Append('\n').Append(Compiere.Util.Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Name")))
                .Append(": ").Append(m_Field.GetHeader()).Append('\n')
                .Append(Msg.Translate(Env.GetCtx(), "Description"))
                .Append(": ").Append(m_Field.GetDescription()).Append('\n')
                .Append(Msg.Translate(Env.GetCtx(), "AD_Reference_ID"))
                .Append(": ").Append(reference.Get_Translation("Name", adLanguage)).Append('\n');
            //	For Reference Key
            if (m_Field.GetDisplayType() == DisplayType.List
                || m_Field.GetDisplayType() == DisplayType.Table
                || m_Field.GetDisplayType() == DisplayType.Search)
            {
                //	Valid Reference Value
                if (m_Field.GetAD_Reference_Value_ID() != 0)
                {
                    var referenceKey = new X_AD_Reference(Env.GetCtx(), m_Field.GetAD_Reference_Value_ID(), null);
                    m_info.Append(Msg.Translate(Env.GetCtx(), "AD_Reference_Value_ID"))
                        .Append(": ").Append(referenceKey.Get_Translation("Name", adLanguage))
                        .Append(" (").Append(m_Field.GetAD_Reference_Value_ID()).Append(')').Append('\n');
                }
            }

            //	Valid Dynamic Validation
            var valRuleIndex = column.GetColumnIndex("AD_Val_Rule_ID");
            var adValRuleId = valRuleIndex >= 0 ? column.Get_ValueAsInt(valRuleIndex) : 0;
            if (adValRuleId != 0)
            {
                var validation = new X_AD_Val_Rule(Env.GetCtx(), adValRuleId, null);
                m_info.Append(Msg.Translate(Env.GetCtx(), "AD_Val_Rule_ID"))
                    .Append(": ").Append(validation.Get_Translation("Name", adLanguage))
                    .Append(" (").Append(adValRuleId).Append(')').Append('\n');
            }

            m_info.Append(Msg.Translate(Env.GetCtx(), "Length"))
                .Append(": ").Append(format.Format(column.GetFieldLength())).Append('\n');
            //	Add Entity Type for info
            var entity = MEntityType.Get(Env.GetCtx(), column.Get_ValueAsString("EntityType"));
            m_info.Append(Msg.Translate(Env.GetCtx(), "EntityType"))
                .Append(": ").Append(entity?.Get_Translation("Name", adLanguage));
            //	Title
            m_Title = title + " - " + m_Field.GetHeader();
        }
        else
        {
            if (dse is null || dse.CreatedBy is null)
            {
                return;
            }

            //  Info
            var created = dse.Created;
            var createdBy = dse.CreatedBy ?? 0;
            var updated = dse.Updated;
            var updatedBy = dse.UpdatedBy;
            var user = MUser.Get(Env.GetCtx(), createdBy);
            m_info.Append(' ')
                .Append(Msg.Translate(Env.GetCtx(), "CreatedBy"))
                .Append(": ").Append(user.Name)
                .Append(" - ").Append(m_dateTimeFormat.Format(created ?? default)).Append('\n');

            if (!Equals(created, updated)
                || !Equals(dse.CreatedBy, updatedBy))
            {
                if (!Equals(createdBy, updatedBy))
                {
                    user = MUser.Get(Env.GetCtx(), updatedBy ?? 0);
                }

                m_info.Append(' ')
                    .Append(Msg.Translate(Env.GetCtx(), "UpdatedBy"))
                    .Append(": ").Append(user.Name)
                    .Append(" - ").Append(m_dateTimeFormat.Format(updated ?? default)).Append('\n');
            }

            var info = dse.Info;
            if (info is not null && info.Length > 0)
            {
                m_info.Append('\n').Append(info);
            }

            //	Title
            if (dse.AD_Table_ID != 0)
            {
                adTableId = dse.AD_Table_ID;
                var table1 = MTable.Get(Env.GetCtx(), dse.AD_Table_ID);
                m_Title = title + " - " + (table1 is null ? null : table1.Get_ValueAsString(table1.GetColumnIndex(MTable.COLUMNNAME_TableName)));
            }

            //	Set Record ID
            if (dse.Record_ID is int dseRecordId)
            {
                recordId = dseRecordId;
            }
            else
            {
                log.Info("dynInit - Invalid Record_ID=" + dse.Record_ID);
            }
        }

        //	Valid Record Identifier
        if (recordId == 0)
        {
            return;
        }

        //	Only Client Preference can view Change Log
        if (!PreferenceTypeClient.Equals(MRole.GetDefault().PreferenceType, StringComparison.Ordinal))
        {
            return;
        }

        //	Data
        var sql = "SELECT AD_Column_ID, Updated, UpdatedBy, OldValue, NewValue "
            + "FROM AD_ChangeLog "
            + "WHERE AD_Table_ID=? AND Record_ID=? "
            + (adColumnId != 0 ? "AND AD_Column_ID=? " : "")
            + "ORDER BY Updated DESC";
        try
        {
            //	Add support to column: the third positional parameter only exists for a specific column.
            var parameters = adColumnId != 0
                ? new object?[] { adTableId, recordId, adColumnId }
                : new object?[] { adTableId, recordId };
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                AddLine(JdbcRead.GetInt(rs, 0), JdbcRead.GetTimestamp(rs, 1) ?? default, JdbcRead.GetInt(rs, 2),
                    JdbcRead.GetString(rs, 3), JdbcRead.GetString(rs, 4));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //	Set Loaded to Ok
        m_IsLoaded = true;
    }

    /// <summary>Whether the change log was loaded successfully (Java <c>isOk()</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsOk() => m_IsLoaded;

    /// <summary>
    /// The change-log column headers, in display order (Java <c>getColumnNames()</c>). The <c>Name</c> and
    /// <c>AD_Column_ID</c> columns are only present for whole-record info, not for a specific column.
    /// </summary>
    /// <returns>the column names.</returns>
    public IList<string> GetColumnNames()
    {
        //
        var columnNames = new List<string>();
        //	No add for specific column
        if (m_Field is null)
        {
            columnNames.Add(Compiere.Util.Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Name")) ?? string.Empty);
        }

        columnNames.Add(Msg.Translate(Env.GetCtx(), "NewValue"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "OldValue"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "UpdatedBy"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "Updated"));
        //	No add for specific column
        if (m_Field is null)
        {
            columnNames.Add(Msg.Translate(Env.GetCtx(), "AD_Column_ID"));
        }

        //	Default Return
        return columnNames;
    }

    /// <summary>
    /// Adds one change-log row, translating the stored old/new values into display form (Java
    /// <c>addLine(int, Timestamp, int, String, String)</c>).
    /// </summary>
    /// <param name="adColumnId">the changed column (<c>AD_Column_ID</c>).</param>
    /// <param name="updated">the change timestamp.</param>
    /// <param name="updatedBy">the user who made the change.</param>
    /// <param name="oldValue">the stored old value, or <see langword="null"/>.</param>
    /// <param name="newValue">the stored new value, or <see langword="null"/>.</param>
    private void AddLine(int adColumnId, DateTime updated, int updatedBy, string? oldValue, string? newValue)
    {
        var line = new List<string?>();
        //	Column
        var column = MColumn.Get(Env.GetCtx(), adColumnId);
        //	No for specific column
        if (m_Field is null)
        {
            line.Add(Compiere.Util.Util.CleanAmp(Msg.Translate(Env.GetCtx(), column.GetColumnName())));
        }

        //
        if (oldValue is not null && oldValue.Equals(MChangeLog.NULL, StringComparison.Ordinal))
        {
            oldValue = null;
        }

        var showOldValue = oldValue;
        if (newValue is not null && newValue.Equals(MChangeLog.NULL, StringComparison.Ordinal))
        {
            newValue = null;
        }

        var showNewValue = newValue;
        //
        try
        {
            var adReferenceId = column.GetAD_Reference_ID();
            if (DisplayType.IsText(adReferenceId))
            {
                //	Nothing to format: the stored text is the display text.
            }
            else if (adReferenceId == DisplayType.YesNo)
            {
                if (oldValue is not null)
                {
                    var yes = oldValue.Equals("true", StringComparison.Ordinal)
                              || oldValue.Equals("Y", StringComparison.Ordinal);
                    showOldValue = Msg.GetMsg(Env.GetCtx(), yes ? "Y" : "N");
                }

                if (newValue is not null)
                {
                    var yes = newValue.Equals("true", StringComparison.Ordinal)
                              || newValue.Equals("Y", StringComparison.Ordinal);
                    showNewValue = Msg.GetMsg(Env.GetCtx(), yes ? "Y" : "N");
                }
            }
            else if (adReferenceId == DisplayType.Amount)
            {
                if (oldValue is not null
                    && decimal.TryParse(oldValue, NumberStyles.Number, CultureInfo.InvariantCulture,
                        out var oldAmount))
                {
                    showOldValue = m_amtFormat.Format(oldAmount);
                }

                if (newValue is not null
                    && decimal.TryParse(newValue, NumberStyles.Number, CultureInfo.InvariantCulture,
                        out var newAmount))
                {
                    showNewValue = m_amtFormat.Format(newAmount);
                }
            }
            else if (adReferenceId == DisplayType.Integer)
            {
                if (oldValue is not null
                    && int.TryParse(oldValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var oldInteger))
                {
                    showOldValue = m_intFormat.Format(oldInteger);
                }

                if (newValue is not null
                    && int.TryParse(newValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var newInteger))
                {
                    showNewValue = m_intFormat.Format(newInteger);
                }
            }
            else if (DisplayType.IsNumeric(adReferenceId))
            {
                if (oldValue is not null
                    && decimal.TryParse(oldValue, NumberStyles.Number, CultureInfo.InvariantCulture,
                        out var oldNumber))
                {
                    showOldValue = m_numberFormat.Format(oldNumber);
                }

                if (newValue is not null
                    && decimal.TryParse(newValue, NumberStyles.Number, CultureInfo.InvariantCulture,
                        out var newNumber))
                {
                    showNewValue = m_numberFormat.Format(newNumber);
                }
            }
            else if (adReferenceId == DisplayType.Date)
            {
                if (oldValue is not null
                    && DateTime.TryParse(oldValue, CultureInfo.InvariantCulture, DateTimeStyles.None,
                        out var oldDate))
                {
                    showOldValue = m_dateFormat.Format(oldDate);
                }

                if (newValue is not null
                    && DateTime.TryParse(newValue, CultureInfo.InvariantCulture, DateTimeStyles.None,
                        out var newDate))
                {
                    showNewValue = m_dateFormat.Format(newDate);
                }
            }
            else if (adReferenceId == DisplayType.DateTime)
            {
                if (oldValue is not null
                    && DateTime.TryParse(oldValue, CultureInfo.InvariantCulture, DateTimeStyles.None,
                        out var oldDateTime))
                {
                    showOldValue = m_dateTimeFormat.Format(oldDateTime);
                }

                if (newValue is not null
                    && DateTime.TryParse(newValue, CultureInfo.InvariantCulture, DateTimeStyles.None,
                        out var newDateTime))
                {
                    showNewValue = m_dateTimeFormat.Format(newDateTime);
                }
            }
            else if (DisplayType.IsLookup(adReferenceId))
            {
                var lookup = MLookupFactory.Get(Env.GetCtx(), 0,
                    adColumnId, adReferenceId,
                    Env.GetLanguage(Env.GetCtx()), column.GetColumnName() ?? "",
                    column.GetAD_Reference_Value_ID(),
                    column.IsParent(), null);
                if (oldValue is not null)
                {
                    var pp = lookup.Get(oldValue);
                    if (pp is not null)
                    {
                        showOldValue = pp.Name;
                    }
                }

                if (newValue is not null)
                {
                    var pp = lookup.Get(newValue);
                    if (pp is not null)
                    {
                        showNewValue = pp.Name;
                    }
                }
            }
            else if (DisplayType.IsLOB(adReferenceId))
            {
                //	Large objects have no display form.
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Warning, oldValue + "->" + newValue, e);
        }

        //
        line.Add(showNewValue);
        line.Add(showOldValue);
        //	UpdatedBy
        var user = MUser.Get(Env.GetCtx(), updatedBy);
        line.Add(user.Name);
        //	Updated
        line.Add(m_dateFormat.Format(updated));
        //	Column Name
        //	No for specific column
        if (m_Field is null)
        {
            line.Add(column.GetColumnName());
        }

        m_data.Add(line);
    }

    /// <summary>The dialog title (Java <c>getTitle()</c>), or <see langword="null"/> when nothing could be loaded.</summary>
    /// <returns>the title.</returns>
    public string? GetTitle() => m_Title;

    /// <summary>The loaded change-log rows (Java <c>getData()</c>).</summary>
    /// <returns>the rows.</returns>
    public IList<IList<string?>> GetData() => m_data;

    /// <summary>The info text shown above the change log (Java <c>getInfo()</c>).</summary>
    /// <returns>the info text.</returns>
    public string GetInfo() => m_info.ToString();
}
