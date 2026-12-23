using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Application Dictionary language entry (<c>AD_Language</c>).
/// First slice of <c>org.compiere.model.MLanguage</c>.
/// </summary>
/// <remarks>
/// Ported: both constructors, <c>get</c> by <see cref="Language"/> and by code, <c>getWithLanguage</c>,
/// <c>getMaintainLanguage</c>, <c>getLocale</c>, <c>getDateFormat</c> and <c>toString</c>.
/// <para><c>maintain(ctx)</c> / <c>maintain(boolean)</c> are ported through <see cref="TranslationTable"/>; the private
/// constructor used by the setup utility and the <c>main</c> harness (needs <c>Adempiere.startup</c>) are not.</para>
/// <para>Deviation: Java rebuilds the short date pattern from the JDBC locale; the port uses the configured
/// <c>DatePattern</c> when present and otherwise the pattern <see cref="Language"/> derives, which produces the same
/// result for the standard languages.</para>
/// </remarks>
public class MLanguage : X_AD_Language
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MLanguage));

    private CultureInfo? m_locale;
    private SimpleDateFormat? m_dateFormat;

    /// <summary>Loads a language by ID.</summary>
    public MLanguage(IDictionary<string, object?> ctx, int adLanguageId, string? trxName = null)
        : base(ctx, adLanguageId, trxName)
    {
    }

    /// <summary>Creates a language from the current reader row.</summary>
    public MLanguage(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the dictionary entry for <paramref name="language"/>.</summary>
    public static MLanguage? Get(IDictionary<string, object?> ctx, Language language)
        => Get(ctx, language?.GetAD_Language());

    /// <summary>Returns the dictionary entry for <paramref name="adLanguage"/> (e.g. <c>en_US</c>).</summary>
    public static MLanguage? Get(IDictionary<string, object?> ctx, string? adLanguage)
        => new Query(ctx, Table_Name, COLUMNNAME_AD_Language + "=?", null)
            .SetParameters(adLanguage)
            .First<MLanguage>();

    /// <summary>Returns every variant whose two-letter ISO code is <paramref name="languageIso"/>.</summary>
    public static MLanguage[] GetWithLanguage(IDictionary<string, object?> ctx, string? languageIso)
        => [.. new Query(ctx, Table_Name, COLUMNNAME_LanguageISO + "=?", null)
            .SetParameters(languageIso)
            .List<MLanguage>()];

    /// <summary>Returns the active, maintained (non-base) system languages.</summary>
    /// <remarks>
    /// Java passes <c>true/false</c>; ADempiere stores these flags as <c>CHAR(1)</c> <c>'Y'/'N'</c>, so the port binds
    /// the text values to match the column type on every database.
    /// </remarks>
    public static MLanguage[] GetMaintainLanguage(IDictionary<string, object?> ctx)
        => [.. new Query(ctx, Table_Name, "IsSystemLanguage=? AND IsBaseLanguage=?", null)
            .SetParameters("Y", "N")
            .SetOnlyActiveRecords(true)
            .List<MLanguage>()];

    /// <summary>Maintains all active languages (add or delete their translation rows).</summary>
    public static void Maintain(IDictionary<string, object?> ctx)
    {
        foreach (var language in GetMaintainLanguage(ctx))
        {
            language.Maintain(true);
        }
    }

    /// <summary>Adds (or deletes) the missing translation rows for this language.</summary>
    public int Maintain(bool add)
    {
        const string Sql = "SELECT TableName FROM AD_Table WHERE TableName LIKE '%_Trl' ORDER BY TableName";
        var retNo = 0;

        using var statement = DB.PrepareStatement(Sql);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            var tableName = reader.GetString(0);
            retNo += add ? AddTable(tableName) : DeleteTable(tableName);
        }

        return retNo;
    }

    /// <summary>Deletes this language's rows from a translation table.</summary>
    private int DeleteTable(string tableName)
    {
        var sql = "DELETE  FROM  " + tableName + " WHERE AD_Language=?";
        var no = DB.ExecuteUpdateEx(sql, new object?[] { AD_Language }, Get_TrxName());
        return no;
    }

    /// <summary>Adds the missing rows of this language to a translation table.</summary>
    private int AddTable(string tableName)
    {
        var baseTable = tableName[..^4];
        var columns = new List<string>();

        using (var statement = DB.PrepareStatement(
                   "SELECT c.ColumnName FROM AD_Column c" +
                   " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID) " +
                   "WHERE t.TableName=? AND c.IsTranslated='Y' AND c.IsActive='Y' " +
                   "ORDER BY c.ColumnName",
                   new object?[] { baseTable }))
        {
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                columns.Add(reader.GetString(0));
            }
        }

        if (columns.Count == 0)
        {
            CLogger.GetCLogger(typeof(MLanguage)).Log(LogLevel.Severe, "No Columns found for " + baseTable);
            return 0;
        }

        var cols = new StringBuilder();
        foreach (var column in columns)
        {
            cols.Append(',').Append(column);
        }

        var userId = Env.GetAD_User_ID(GetCtx());
        var keyColumn = baseTable + "_ID";
        var insert = "INSERT INTO " + tableName
            + "(AD_Language,IsTranslated, AD_Client_ID,AD_Org_ID, "
            + "Created,Updated, Createdby,UpdatedBy, "
            + keyColumn + cols + ") "
            + "SELECT '" + AD_Language + "','N', AD_Client_ID,AD_Org_ID, SYSDATE, SYSDATE ,"
            + userId + "," + userId + ", "
            + keyColumn + cols
            + " FROM " + baseTable
            + " WHERE " + keyColumn + " NOT IN (SELECT " + keyColumn
            + " FROM " + tableName + " WHERE AD_Language='" + AD_Language + "')";

        var no = DB.ExecuteUpdateEx(insert, null, Get_TrxName());
        return no;
    }

    /// <summary>Refreshes the active-language count after a save (Java's <c>afterSave</c>).</summary>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        var no = TranslationTable.GetActiveLanguages(true);
        CLogger.GetCLogger(typeof(MLanguage)).Fine("Active Languages=" + no);
        return true;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        var dp = DatePattern;
        if (Is_ValueChanged("DatePattern") && !string.IsNullOrEmpty(dp))
        {
            if (!dp!.Contains("MM", StringComparison.Ordinal))
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@Error@ @DatePattern@ - No Month (MM)"));
                return false;
            }

            if (!dp.Contains("dd", StringComparison.Ordinal))
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@Error@ @DatePattern@ - No Day (dd)"));
                return false;
            }

            if (!dp.Contains("yy", StringComparison.Ordinal))
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@Error@ @DatePattern@ - No Year (yy)"));
                return false;
            }

            try
            {
                m_dateFormat = new SimpleDateFormat(dp);
            }
            catch (Exception ex)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@Error@ @DatePattern@ - " + ex.Message));
                m_dateFormat = null;
                return false;
            }
        }

        if (newRecord)
        {
            SetAD_Language_ID();
        }

        return true;
    }

    /// <summary>Assigns an id above 1000 for a new language.</summary>
    private void SetAD_Language_ID()
    {
        if (AD_Language_ID == 0)
        {
            const string Sql = "SELECT COALESCE(MAX(AD_Language_ID), 999999) FROM AD_Language WHERE AD_Language_ID > 1000";
            var adLanguageId = DB.GetSQLValue(Get_TrxName(), Sql);
            Set_ValueNoCheck("AD_Language_ID", adLanguageId + 1);
        }
    }

    /// <summary>Creates a language definition (Java's private setup constructor).</summary>
    private MLanguage(
        IDictionary<string, object?> ctx,
        string? adLanguage,
        string? name,
        string? countryCode,
        string? languageIso,
        string? trxName)
        : base(ctx, 0, trxName)
    {
        Set_ValueNoCheck("AD_Language", adLanguage);
        Set_ValueNoCheck("IsBaseLanguage", "N");
        Set_ValueNoCheck("IsSystemLanguage", "N");
        Name = name;
        CountryCode = countryCode;
        LanguageISO = languageIso;
    }

    /// <summary>The language code (Java's generated <c>getAD_Language</c>).</summary>
    public string? GetAD_Language() => AD_Language;

    /// <summary>The locale for this language.</summary>
    public CultureInfo GetLocale()
    {
        if (m_locale is not null)
        {
            return m_locale;
        }

        var name = (LanguageISO ?? "") + "-" + (CountryCode ?? "");
        try
        {
            m_locale = CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            m_locale = CultureInfo.InvariantCulture;
        }

        return m_locale;
    }

    /// <summary>The short date format for this language.</summary>
    public SimpleDateFormat GetDateFormat()
    {
        if (m_dateFormat is not null)
        {
            return m_dateFormat;
        }

        var pattern = DatePattern;
        if (!string.IsNullOrEmpty(pattern))
        {
            try
            {
                m_dateFormat = new SimpleDateFormat(pattern!);
                return m_dateFormat;
            }
            catch (Exception ex)
            {
                CLogger.GetCLogger(typeof(MLanguage)).Log(LogLevel.Severe, pattern + " - " + ex.Message, ex);
            }
        }

        m_dateFormat = Language.GetLanguage(UseAD_Language()).GetDateFormat();
        return m_dateFormat;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MLanguage[" + AD_Language + "-" + Name + ",Language=" + LanguageISO + ",Country=" + CountryCode + "]";

    private string UseAD_Language()
        => string.IsNullOrEmpty(AD_Language) ? Language.GetBaseAD_Language() : AD_Language!;
}
