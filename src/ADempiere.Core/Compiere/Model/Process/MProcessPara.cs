using Adempiere.Core.Domains.Models;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Compiere.Model.Process;

/// <summary>
/// Process parameter model.
/// Port of <c>org.compiere.model.MProcessPara</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object, as everywhere in this port;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>BigDecimal</c> → <see cref="decimal"/>.</item>
/// <item>The generator emits the non-updateable columns (<c>AD_Process_ID</c>, <c>AD_Process_Para_ID</c>) as getter-only
/// properties, so the parent constructor writes <c>AD_Process_ID</c> with <c>Set_ValueNoCheck</c> on this instance and
/// exposes <see cref="SetAD_Process_ID"/> — exactly what the Java generated setter does.</item>
/// <item>The <c>ENTITYTYPE_UserMaintained</c> reference-list constant is not emitted by the generator; the literal
/// <c>"U"</c> (its Java value) is used.</item>
/// <item><c>loadLookup</c>: all branches are ported (<c>MLookup</c>, <c>MLocationLookup</c>, <c>MLocatorLookup</c>,
/// <c>MAccountLookup</c>, <c>MPAttributeLookup</c>).</item>
/// <item><c>getDuplicated</c> uses <see cref="PO.ShallowClone"/>; Java's <c>PO.clone()</c> additionally deep-copies the
/// old/new value arrays and the key-value array, so the clone returned here shares them with the source record.</item>
/// <item><c>MLookupInfo.IsCreadedUpdatedBy</c> and <c>MLookupInfo.DisplayType</c> are public fields in the port and are
/// set exactly as in Java.</item>
/// <item>Placement: the Java class lives in <c>org.compiere.model</c>; it is placed in
/// <c>Compiere.Model.Process</c> as requested. Because <c>MTable.GetClass</c> resolves the conventional
/// <c>Compiere.Model.M&lt;Table&gt;</c> name, this class is not found by table-name resolution; callers must use it
/// explicitly (as the ported code does).</item>
/// </list>
/// </remarks>
public class MProcessPara : X_AD_Process_Para
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProcessPara));

    /// <summary>Cache of parameters by <c>AD_Process_Para_ID</c>.</summary>
    private static readonly CCache<int, MProcessPara> s_cache = new("AD_Process_Para", 20);

    /// <summary>Returns the cached parameter, loading it from the database when necessary.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adProcessParaId">AD_Process_Para_ID.</param>
    /// <returns>The parameter (a new, unsaved instance when the ID does not exist).</returns>
    public static MProcessPara Get(IDictionary<string, object?> ctx, int adProcessParaId)
    {
        var key = adProcessParaId;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MProcessPara(ctx, adProcessParaId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(key, retValue);
        }

        return retValue;
    }

    /// <summary>Loads or creates a process parameter.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adProcessParaId">AD_Process_Para_ID, or 0 for a new parameter.</param>
    /// <param name="trxName">Transaction name.</param>
    public MProcessPara(IDictionary<string, object?> ctx, int adProcessParaId, string? trxName)
        : base(ctx, adProcessParaId, trxName)
    {
        if (adProcessParaId == 0)
        {
            FieldLength = 0;
            SeqNo = 0;
            IsCentrallyMaintained = "Y";
            IsRange = "N";
            IsMandatory = "N";
            EntityType = "U"; // ENTITYTYPE_UserMaintained
        }
    }

    /// <summary>Creates a parameter from the current row of <paramref name="reader"/>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row.</param>
    /// <param name="trxName">Transaction name.</param>
    public MProcessPara(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a parameter for a process, copying client, organization, process and entity type.</summary>
    /// <param name="parent">The process.</param>
    public MProcessPara(MProcess parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        SetAD_Process_ID(parent.AD_Process_ID);
        EntityType = parent.EntityType;
    }

    /// <summary>Virtual window number used for process-parameter lookups (Java's <c>WINDOW_NO</c>).</summary>
    public static int WINDOW_NO = 999;

    /// <summary>Virtual tab number used for process-parameter lookups (Java's <c>TAB_NO</c>).</summary>
    public static int TAB_NO = 0;

    /// <summary>The (lazily loaded) lookup of this parameter.</summary>
    private Compiere.Model.Lookup.Lookup? m_lookup;

    /// <summary>
    /// Sets <c>AD_Process_ID</c> without the updateable check.
    /// </summary>
    /// <param name="adProcessId">AD_Process_ID.</param>
    /// <remarks>
    /// Port of the Java generated <c>X_AD_Process_Para.setAD_Process_ID</c>; the generator omits setters for
    /// non-updateable columns.
    /// </remarks>
    public void SetAD_Process_ID(int adProcessId) => Set_ValueNoCheck(COLUMNNAME_AD_Process_ID, adProcessId);

    /// <summary>Whether this parameter is a lookup field.</summary>
    /// <returns><see langword="true"/> for lookup and Location/Locator/Account/PAttribute parameters.</returns>
    public bool IsLookup()
    {
        var retValue = false;
        var displayType = AD_Reference_ID;
        if (DisplayType.IsLookup(displayType))
        {
            retValue = true;
        }
        else if (displayType == DisplayType.Location
                 || displayType == DisplayType.Locator
                 || displayType == DisplayType.Account
                 || displayType == DisplayType.PAttribute)
        {
            retValue = true;
        }

        return retValue;
    }

    /// <summary>Loads the lookup of columns that have one.</summary>
    /// <remarks>
    /// Gap: the Location, Locator, Account and PAttribute branches of the Java method need <c>MLocationLookup</c>,
    /// <c>MLocatorLookup</c>, <c>MAccountLookup</c> and <c>MPAttributeLookup</c>, which are not ported; they are
    /// omitted, so those display types leave <c>m_lookup</c> unchanged.
    /// </remarks>
    public void LoadLookup()
    {
        if (!IsLookup())
        {
            return;
        }

        Log.Fine("(" + ColumnName + ")");
        var displayType = AD_Reference_ID;
        if (DisplayType.IsLookup(displayType))
        {
            var lookupInfo = MLookupFactory.GetLookupInfo(
                GetCtx(), 0,
                AD_Process_Para_ID, AD_Reference_ID,
                Env.GetLanguage(GetCtx()), ColumnName ?? "",
                AD_Reference_Value_ID, false, "");
            if (lookupInfo is null)
            {
                Log.Log(LogLevel.Severe, "(" + ColumnName + ") - No Compiere.Model.Lookup.LookupInfo");
                return;
            }

            // Prevent loading of CreatedBy/UpdatedBy.
            if (displayType == DisplayType.Table
                && (ColumnName == "CreatedBy" || ColumnName == "UpdatedBy"))
            {
                lookupInfo.IsCreadedUpdatedBy = true;
                lookupInfo.DisplayType = DisplayType.Search;
            }

            m_lookup = new MLookup(lookupInfo, TAB_NO);
        }
        else if (displayType == DisplayType.Location) // not cached
        {
            m_lookup = new MLocationLookup(GetCtx(), WINDOW_NO);
        }
        else if (displayType == DisplayType.Locator)
        {
            m_lookup = new MLocatorLookup(GetCtx(), WINDOW_NO);
        }
        else if (displayType == DisplayType.Account) // not cached
        {
            m_lookup = new MAccountLookup(GetCtx(), WINDOW_NO);
        }
        else if (displayType == DisplayType.PAttribute) // not cached
        {
            m_lookup = new MPAttributeLookup(GetCtx(), WINDOW_NO);
        }

        m_lookup?.LoadComplete();
    }

    /// <summary>Returns the lookup of this parameter, loading it on first use.</summary>
    /// <returns>The lookup, or <see langword="null"/> when the parameter has none or its lookup is not ported.</returns>
    public Compiere.Model.Lookup.Lookup? GetLookup()
    {
        if (m_lookup is null && IsLookup())
        {
            LoadLookup();
        }

        return m_lookup;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MProcessPara[AD_Process_ID = ")
            .Append(GetID()).Append(", ")
            .Append("ColumnName = ").Append(ColumnName).Append(", ")
            .Append("Name = ").Append(Name)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>Copies every setting from <paramref name="source"/>, overwrites the existing data (including the
    /// translations) and saves.</summary>
    /// <param name="source">The parameter to copy from.</param>
    public void CopyFrom(MProcessPara source)
    {
        ArgumentNullException.ThrowIfNull(source);

        Log.Log(LogLevel.Fine, "Copying from:" + source + ", to: " + this);
        AD_Element_ID = source.AD_Element_ID;
        AD_Reference_ID = source.AD_Reference_ID;
        AD_Reference_Value_ID = source.AD_Reference_Value_ID;
        AD_Val_Rule_ID = source.AD_Val_Rule_ID;
        ColumnName = source.ColumnName;
        DefaultValue = source.DefaultValue;
        DefaultValue2 = source.DefaultValue2;
        Description = source.Description;
        DisplayLogic = source.DisplayLogic;
        FieldLength = source.FieldLength;
        Help = source.Help;
        IsActive = source.Get_ValueAsBoolean(COLUMNNAME_IsActive) ? "Y" : "N";
        IsCentrallyMaintained = source.Get_ValueAsBoolean(COLUMNNAME_IsCentrallyMaintained) ? "Y" : "N";
        IsMandatory = source.Get_ValueAsBoolean(COLUMNNAME_IsMandatory) ? "Y" : "N";
        IsRange = source.Get_ValueAsBoolean(COLUMNNAME_IsRange) ? "Y" : "N";
        Name = source.Name;
        ReadOnlyLogic = source.ReadOnlyLogic;
        SeqNo = source.SeqNo;
        ValueMax = source.ValueMax;
        ValueMin = source.ValueMin;
        VFormat = source.VFormat;

        SaveEx();

        // Delete new translations and copy the translations from the source.
        var sql = "DELETE FROM AD_Process_Para_Trl WHERE AD_Process_Para_ID = ?";
        var count = DB.ExecuteUpdateEx(sql, new object?[] { AD_Process_Para_ID }, Get_TrxName());
        Log.Log(LogLevel.Fine, "AD_Process_Para_Trl deleted: " + count);

        sql = "INSERT INTO AD_Process_Para_Trl (AD_Process_Para_ID, AD_Language, "
              + " AD_Client_ID, AD_Org_ID, IsActive, Created, CreatedBy, Updated, UpdatedBy, "
              + " Name, Description, Help, IsTranslated) "
              + " SELECT ?, AD_Language, AD_Client_ID, AD_Org_ID, IsActive, Created, CreatedBy, "
              + " Updated, UpdatedBy, Name, Description, Help, IsTranslated "
              + " FROM AD_Process_Para_Trl WHERE AD_Process_Para_ID = ? ";
        count = DB.ExecuteUpdateEx(sql, new object?[] { AD_Process_Para_ID, source.AD_Process_Para_ID }, Get_TrxName());
        Log.Log(LogLevel.Fine, "AD_Process_Para_Trl inserted: " + count);
    }

    /// <summary>Returns a duplicate of this parameter.</summary>
    /// <returns>The duplicate, or <see langword="null"/> when the copy failed.</returns>
    /// <remarks>
    /// Java's <c>super.clone()</c> → <see cref="PO.ShallowClone"/>, which clears the transaction but does not deep-copy
    /// the value layers (see the type remarks).
    /// </remarks>
    public MProcessPara? GetDuplicated()
    {
        try
        {
            return (MProcessPara)ShallowClone();
        }
        catch (Exception e)
        {
            Log.Warning("Error " + e.Message);
        }

        return null;
    }
}
