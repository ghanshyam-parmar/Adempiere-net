using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Print;

/// <summary>
/// Print format (report/document layout with its items).
/// Port of <c>org.compiere.print.MPrintFormat</c>.
/// </summary>
/// <remarks>
/// Documented gap: <c>getAccessiblePrintFormats(...)</c> returns a JDBC <c>RowSet</c>, which has no ADO.NET counterpart in
/// this port (the other closure classes store row lists when they need scrolling); it is omitted.
/// </remarks>
public partial class MPrintFormat : X_AD_PrintFormat
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPrintFormat));

    private MPrintFormatItem[]? m_items;
    private string? m_translationViewLanguage;
    private Language m_language;
    private MPrintTableFormat? m_tFormat;

    /// <summary>Loads a print format by ID.</summary>
    public MPrintFormat(IDictionary<string, object?> ctx, int adPrintFormatId, string? trxName = null)
        : base(ctx, adPrintFormatId, trxName)
    {
        m_language = Env.GetLanguage(ctx);
        if (adPrintFormatId == 0)
        {
            SetStandardHeaderFooter(true);
            SetIsTableBased(true);
            IsForm = "N";
            IsDefault = "N";
        }

        m_items = GetItems();
    }

    /// <summary>Creates a print format from the current reader row.</summary>
    public MPrintFormat(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        m_language = Env.GetLanguage(ctx);
        m_items = GetItems();
    }

    /// <summary>The language of the format.</summary>
    public Language GetLanguage() => m_language;

    /// <summary>Sets the language.</summary>
    public void SetLanguage(Language? language)
    {
        if (language is not null)
        {
            m_language = language;
        }

        m_translationViewLanguage = null;
    }

    /// <summary>The ordered column ids (by sort number).</summary>
    public int[] GetOrderAD_Column_IDs()
    {
        // SortNo -> AD_Column_ID.
        var map = new SortedDictionary<int, int>();
        foreach (var item in m_items!)
        {
            // Sort order and column must be > 0.
            if (item.SortNo != 0 && item.AD_Column_ID != 0)
            {
                map[item.SortNo] = item.AD_Column_ID;
            }
        }

        return [.. map.Values];
    }

    /// <summary>The ids of the printed columns.</summary>
    public int[] GetAD_Column_IDs()
    {
        var list = new List<int>();
        foreach (var item in m_items!)
        {
            if (item.AD_Column_ID != 0 && item.IsPrinted == "Y")
            {
                list.Add(item.AD_Column_ID);
            }
        }

        return [.. list];
    }

    private void SetItems(MPrintFormatItem[]? items)
    {
        if (items is not null)
        {
            m_items = items;
        }
    }

    /// <summary>The items of the format (active, access-filtered, ordered by sequence).</summary>
    public MPrintFormatItem[] GetItems()
    {
        var list = new List<MPrintFormatItem>();
        const string Sql = "SELECT * FROM AD_PrintFormatItem pfi "
                           + "WHERE pfi.AD_PrintFormat_ID=? AND pfi.IsActive='Y'"
                           // Display restrictions - passwords, etc.
                           + " AND NOT EXISTS (SELECT * FROM AD_Field f "
                           + "WHERE pfi.AD_Column_ID=f.AD_Column_ID"
                           + " AND (f.IsEncrypted='Y' OR f.ObscureType IS NOT NULL))"
                           + "ORDER BY SeqNo";
        var role = MRole.GetDefault(GetCtx(), false);
        try
        {
            using var statement = DB.PrepareStatement(Sql, [GetID()], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var pfi = new MPrintFormatItem(GetCtx(), reader, Get_TrxName());
                if (role.IsColumnAccess(Get_ValueAsInt(GetColumnIndex("AD_Table_ID")),
                        pfi.AD_Column_ID, true))
                {
                    list.Add(pfi);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    }

    /// <summary>The number of items (-1 when unknown).</summary>
    public int GetItemCount() => m_items?.Length ?? -1;

    /// <summary>The item at an index.</summary>
    public MPrintFormatItem GetItem(int index)
    {
        if (index < 0 || index >= m_items!.Length)
        {
            throw new IndexOutOfRangeException("Index=" + index + " - Length=" + m_items!.Length);
        }

        return m_items[index];
    }

    /// <summary>Copies the item translations from the base rows.</summary>
    public void SetTranslation()
    {
        var sql = "UPDATE AD_PrintFormatItem_Trl t"
                  + " SET (PrintName, PrintNameSuffix)="
                  + " (SELECT PrintName, PrintNameSuffix FROM AD_PrintFormatItem i WHERE i.AD_PrintFormatItem_ID=t.AD_PrintFormatItem_ID) "
                  + "WHERE AD_PrintFormatItem_ID IN"
                  + " (SELECT AD_PrintFormatItem_ID FROM AD_PrintFormatItem WHERE AD_PrintFormat_ID=" + GetID() + ")";
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        Log.Fine("setTranslation #" + no);
    }

    /// <summary>Sets the standard header/footer flag (and zeroes the margins when set).</summary>
    public void SetStandardHeaderFooter(bool standardHeaderFooter)
    {
        IsStandardHeaderFooter = standardHeaderFooter ? "Y" : "N";
        if (standardHeaderFooter)
        {
            FooterMargin = 0;
            HeaderMargin = 0;
        }
    }

    /// <summary>Sets the table-based flag (clearing form mode when set).</summary>
    public void SetIsTableBased(bool tableBased)
    {
        Set_ValueNoCheck("IsTableBased", tableBased ? "Y" : "N");
        if (tableBased)
        {
            IsForm = "N";
        }
    }

    /// <summary>Sets the translation-view language.</summary>
    public void SetTranslationLanguage(Language? language)
    {
        if (language is null || language.IsBaseLanguage())
        {
            Log.Info("Ignored - " + language);
            m_translationViewLanguage = null;
        }
        else
        {
            Log.Info("Language=" + language.GetAD_Language());
            m_translationViewLanguage = language.GetAD_Language();
            m_language = language;
        }
    }

    /// <summary>Whether a translation view is active.</summary>
    public bool IsTranslationView() => m_translationViewLanguage is not null;

    /// <summary>Restricts a translation-view query to the current language.</summary>
    public void SetTranslationViewQuery(MQuery? query)
    {
        // Set the table name and add a restriction when the query is a view and a language is set.
        if (m_translationViewLanguage is not null && query is not null
                                                  && query.GetTableName()!.ToUpperInvariant()
                                                      .EndsWith("_V", StringComparison.Ordinal))
        {
            query.SetTableName(query.GetTableName() + "t");
            query.AddRestriction("AD_Language", MQuery.EQUAL, m_translationViewLanguage);
        }
    }

    /// <summary>Sets the table format id (reloading the cached table format).</summary>
    public void SetAD_PrintTableFormat_ID(int adPrintTableFormatId)
    {
        Set_ValueNoCheck("AD_PrintTableFormat_ID", adPrintTableFormatId);
        m_tFormat = MPrintTableFormat.Get(GetCtx(), adPrintTableFormatId,
            Get_ValueAsInt(GetColumnIndex("AD_PrintFont_ID")));
    }

    /// <summary>The table format.</summary>
    public MPrintTableFormat? GetTableFormat()
        => m_tFormat ??= MPrintTableFormat.Get(GetCtx(),
            Get_ValueAsInt(GetColumnIndex("AD_PrintTableFormat_ID")),
            Get_ValueAsInt(GetColumnIndex("AD_PrintFont_ID")));

    /// <inheritdoc />
    public override string ToString()
        => "MPrintFormat[ID=" + GetID() + ",Name=" + Name
           + ",Language=" + GetLanguage() + ",Items=" + GetItemCount() + "]";

    /// <summary>Java's <c>loadSpecial</c> returns <see langword="null"/> (copy support only).</summary>
    protected override object? LoadSpecial(System.Data.Common.DbDataReader reader, int index) => null;

    /// <summary>Java's <c>saveNewSpecial</c> (copy support only).</summary>
    protected override string SaveNewSpecial(object? value, int index) => value?.ToString() ?? "NULL";
}

/// <summary>
/// Print format — part B (creation, copy, caching).
/// Port of <c>org.compiere.print.MPrintFormat</c>.
/// </summary>
public partial class MPrintFormat
{
    private static readonly CCache<int, MPrintFormat> s_formats = new("AD_PrintFormat", 30);

    /// <summary>Creates a print format from a table.</summary>
    public static MPrintFormat? CreateFromTable(IDictionary<string, object?> ctx, int adTableId)
        => CreateFromTable(ctx, adTableId, 0, null);

    /// <summary>Creates a print format from a table, optionally reusing a format id.</summary>
    public static MPrintFormat? CreateFromTable(IDictionary<string, object?> ctx, int adTableId,
        int adPrintFormatId, string? trxName)
    {
        var company = MClient.Get(ctx);
        Log.Info("AD_Table_ID=" + adTableId + " - AD_Client_ID=" + company.GetID());

        var pf = new MPrintFormat(ctx, adPrintFormatId, trxName);
        pf.Set_ValueNoCheck("AD_Table_ID", adTableId);

        // Get info.
        const string Sql = "SELECT TableName,"
                           + " (SELECT COUNT(*) FROM AD_PrintFormat x WHERE x.AD_Table_ID=t.AD_Table_ID AND x.AD_Client_ID=c.AD_Client_ID) AS Count,"
                           + " COALESCE (cpc.AD_PrintColor_ID, pc.AD_PrintColor_ID) AS AD_PrintColor_ID,"
                           + " COALESCE (cpf.AD_PrintFont_ID, pf.AD_PrintFont_ID) AS AD_PrintFont_ID,"
                           + " COALESCE (cpp.AD_PrintPaper_ID, pp.AD_PrintPaper_ID) AS AD_PrintPaper_ID "
                           + "FROM AD_Table t, AD_Client c"
                           + " LEFT OUTER JOIN AD_PrintColor cpc ON (cpc.AD_Client_ID=c.AD_Client_ID AND cpc.IsDefault='Y')"
                           + " LEFT OUTER JOIN AD_PrintFont cpf ON (cpf.AD_Client_ID=c.AD_Client_ID AND cpf.IsDefault='Y')"
                           + " LEFT OUTER JOIN AD_PrintPaper cpp ON (cpp.AD_Client_ID=c.AD_Client_ID AND cpp.IsDefault='Y'),"
                           + " AD_PrintColor pc, AD_PrintFont pf, AD_PrintPaper pp "
                           + "WHERE t.AD_Table_ID=? AND c.AD_Client_ID=?"
                           + " AND pc.IsDefault='Y' AND pf.IsDefault='Y' AND pp.IsDefault='Y'";
        var error = true;
        try
        {
            using var statement = DB.PrepareStatement(Sql, [adTableId, company.GetID()], trxName);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                // Name.
                var tableName = reader.IsDBNull(0) ? "" : reader.GetString(0);
                var columnName = tableName + "_ID";
                var s = columnName;
                if (columnName != "T_Report_ID")
                {
                    s = Msg.Translate(ctx, columnName);
                    if (columnName == s) // not found
                    {
                        s = Msg.Translate(ctx, tableName);
                    }
                }

                var count = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                if (count > 0)
                {
                    s += "_" + (count + 1);
                }

                pf.Name = company.Value + " -> " + s;
                //
                pf.Set_ValueNoCheck("AD_PrintColor_ID", reader.IsDBNull(2) ? 0 : reader.GetInt32(2));
                pf.Set_ValueNoCheck("AD_PrintFont_ID", reader.IsDBNull(3) ? 0 : reader.GetInt32(3));
                pf.Set_ValueNoCheck("AD_PrintPaper_ID", reader.IsDBNull(4) ? 0 : reader.GetInt32(4));
                //
                error = false;
            }
            else
            {
                Log.Log(LogLevel.Severe, "No info found " + adTableId);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        if (error)
        {
            return null;
        }

        // Save and complete.
        if (!pf.Save())
        {
            return null;
        }

        pf.SetItems(CreateItems(ctx, pf));
        return pf;
    }

    /// <summary>Creates a print format from a report view.</summary>
    public static MPrintFormat? CreateFromReportView(IDictionary<string, object?> ctx, int adReportViewId,
        string? reportName)
    {
        var company = MClient.Get(ctx);
        Log.Info("AD_ReportView_ID=" + adReportViewId + " - AD_Client_ID=" + company.GetID() + " - " + reportName);

        var pf = new MPrintFormat(ctx, 0, null);
        pf.Set_ValueNoCheck("AD_ReportView_ID", adReportViewId);

        // Get info.
        const string Sql = "SELECT t.TableName,"
                           + " (SELECT COUNT(*) FROM AD_PrintFormat x WHERE x.AD_ReportView_ID=rv.AD_ReportView_ID AND x.AD_Client_ID=c.AD_Client_ID) AS Count,"
                           + " COALESCE (cpc.AD_PrintColor_ID, pc.AD_PrintColor_ID) AS AD_PrintColor_ID,"
                           + " COALESCE (cpf.AD_PrintFont_ID, pf.AD_PrintFont_ID) AS AD_PrintFont_ID,"
                           + " COALESCE (cpp.AD_PrintPaper_ID, pp.AD_PrintPaper_ID) AS AD_PrintPaper_ID,"
                           + " t.AD_Table_ID "
                           + "FROM AD_ReportView rv"
                           + " INNER JOIN AD_Table t ON (rv.AD_Table_ID=t.AD_Table_ID),"
                           + " AD_Client c"
                           + " LEFT OUTER JOIN AD_PrintColor cpc ON (cpc.AD_Client_ID=c.AD_Client_ID AND cpc.IsDefault='Y')"
                           + " LEFT OUTER JOIN AD_PrintFont cpf ON (cpf.AD_Client_ID=c.AD_Client_ID AND cpf.IsDefault='Y')"
                           + " LEFT OUTER JOIN AD_PrintPaper cpp ON (cpp.AD_Client_ID=c.AD_Client_ID AND cpp.IsDefault='Y'),"
                           + " AD_PrintColor pc, AD_PrintFont pf, AD_PrintPaper pp "
                           + "WHERE rv.AD_ReportView_ID=? AND c.AD_Client_ID=?"
                           + " AND pc.IsDefault='Y' AND pf.IsDefault='Y' AND pp.IsDefault='Y'";
        var error = true;
        try
        {
            using var statement = DB.PrepareStatement(Sql, [adReportViewId, company.GetID()], null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                // Name.
                var name = reportName;
                if (string.IsNullOrEmpty(name))
                {
                    name = reader.IsDBNull(0) ? "" : reader.GetString(0); // TableName
                }

                var count = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                if (count > 0)
                {
                    name += "_" + count;
                }

                pf.Name = company.Value + " -> " + name;
                //
                pf.Set_ValueNoCheck("AD_PrintColor_ID", reader.IsDBNull(2) ? 0 : reader.GetInt32(2));
                pf.Set_ValueNoCheck("AD_PrintFont_ID", reader.IsDBNull(3) ? 0 : reader.GetInt32(3));
                pf.Set_ValueNoCheck("AD_PrintPaper_ID", reader.IsDBNull(4) ? 0 : reader.GetInt32(4));
                //
                pf.Set_ValueNoCheck("AD_Table_ID", reader.IsDBNull(5) ? 0 : reader.GetInt32(5));
                error = false;
            }
            else
            {
                Log.Log(LogLevel.Severe, "Not found: AD_ReportView_ID=" + adReportViewId);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        if (error)
        {
            return null;
        }

        // Save and complete.
        if (!pf.Save())
        {
            return null;
        }

        pf.SetItems(CreateItems(ctx, pf));
        return pf;
    }

    private static MPrintFormatItem[] CreateItems(IDictionary<string, object?> ctx, MPrintFormat format)
    {
        Log.Fine("From window Tab ...");
        var list = new List<MPrintFormatItem>();
        // Get the column list from the tab.
        const string SqlTab = "SELECT AD_Column_ID "
                              + "FROM AD_Field "
                              + "WHERE AD_Tab_ID=(SELECT MIN(AD_Tab_ID) FROM AD_Tab WHERE AD_Table_ID=?)"
                              + " AND IsEncrypted='N' AND ObscureType IS NULL "
                              + " AND AD_Column_ID NOT IN (SELECT pfi.AD_Column_ID FROM AD_PrintFormatItem pfi WHERE pfi.AD_PrintFormat_ID=? AND pfi.AD_Column_ID IS NOT NULL) "
                              + "ORDER BY COALESCE(IsDisplayed,'N') DESC, SortNo, SeqNo, Name";
        try
        {
            using var statement = DB.PrepareStatement(SqlTab,
                [format.AD_Table_ID, format.GetID()], format.Get_TrxName());
            var seqNo = 1;
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var pfi = MPrintFormatItem.CreateFromColumn(format, reader.GetInt32(0), seqNo++);
                if (pfi is not null)
                {
                    list.Add(pfi);
                    Log.Finest("Tab: " + pfi);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "(tab) - " + SqlTab, e);
        }

        // No tab found for the table.
        if (list.Count == 0)
        {
            Log.Fine("From Table ...");
            const string SqlTable = "SELECT AD_Column_ID "
                                    + "FROM AD_Column "
                                    + "WHERE AD_Table_ID=? "
                                    + " AND AD_Column_ID NOT IN (SELECT pfi.AD_Column_ID FROM AD_PrintFormatItem pfi WHERE pfi.AD_PrintFormat_ID=? AND pfi.AD_Column_ID IS NOT NULL) "
                                    + "ORDER BY IsIdentifier DESC, SeqNo, Name";
            try
            {
                using var statement = DB.PrepareStatement(SqlTable,
                    [format.AD_Table_ID, format.GetID()], format.Get_TrxName());
                var seqNo = 1;
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    var pfi = MPrintFormatItem.CreateFromColumn(format, reader.GetInt32(0), seqNo++);
                    if (pfi is not null)
                    {
                        list.Add(pfi);
                        Log.Finest("Table: " + pfi);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "(table) - " + SqlTable, e);
            }
        }

        //
        Log.Info(format + " - #" + list.Count);
        return [.. list];
    }

    private static MPrintFormatItem[] CopyItems(MPrintFormat fromFormat, MPrintFormat toFormat)
    {
        Log.Info("From=" + fromFormat);
        var list = new List<MPrintFormatItem>();
        var items = fromFormat.GetItems();
        foreach (var item in items)
        {
            var pfi = item.CopyToClient(toFormat.AD_Client_ID, toFormat.GetID());
            if (pfi is not null)
            {
                list.Add(pfi);
            }
        }

        var retValue = list.ToArray();
        CopyTranslationItems(items, retValue); // JTP fix
        return retValue;
    }

    private static void CopyTranslationItems(MPrintFormatItem[]? fromItems, MPrintFormatItem[]? toItems)
    {
        if (fromItems is null || toItems is null)
        {
            return; // should not happen
        }

        var counter = 0;
        for (var i = 0; i < fromItems.Length; i++)
        {
            var fromId = fromItems[i].Get_ValueAsInt(fromItems[i].GetColumnIndex("AD_PrintFormatItem_ID"));
            var toId = toItems[i].Get_ValueAsInt(toItems[i].GetColumnIndex("AD_PrintFormatItem_ID"));

            var sql = new System.Text.StringBuilder("UPDATE AD_PrintFormatItem_Trl new ")
                .Append("SET (PrintName, PrintNameSuffix, IsTranslated) = ")
                .Append('(')
                .Append("SELECT PrintName, PrintNameSuffix, IsTranslated ")
                .Append("FROM AD_PrintFormatItem_Trl old ")
                .Append("WHERE old.AD_Language=new.AD_Language")
                .Append(" AND AD_PrintFormatItem_ID =").Append(fromId)
                .Append(") ")
                .Append("WHERE  AD_PrintFormatItem_ID=").Append(toId)
                .Append(" AND EXISTS (SELECT AD_PrintFormatItem_ID ")
                .Append(" FROM AD_PrintFormatItem_trl old")
                .Append(" WHERE old.AD_Language=new.AD_Language")
                .Append(" AND AD_PrintFormatItem_ID =").Append(fromId)
                .Append(')');
            var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, null);
            if (no == 0) // if the first has no translation, the rest does neither
            {
                break;
            }

            counter += no;
        }

        Log.Finest("#" + counter);
    }

    /// <summary>Copies a print format.</summary>
    public static MPrintFormat Copy(IDictionary<string, object?> ctx, int fromAdPrintFormatId,
        int toAdPrintFormatId)
        => Copy(ctx, fromAdPrintFormatId, toAdPrintFormatId, -1);

    /// <summary>Copies a print format to a client.</summary>
    public static MPrintFormat CopyToClient(IDictionary<string, object?> ctx, int adPrintFormatId, int toClientId)
        => Copy(ctx, adPrintFormatId, 0, toClientId);

    private static MPrintFormat Copy(IDictionary<string, object?> ctx, int fromAdPrintFormatId,
        int toAdPrintFormatId, int toClientId)
    {
        var company = MClient.Get(ctx);
        Log.Info("From AD_PrintFormat_ID=" + fromAdPrintFormatId
                 + ", To AD_PrintFormat_ID=" + toAdPrintFormatId
                 + ", To Client_ID=" + toClientId);
        if (fromAdPrintFormatId == 0)
        {
            throw new ArgumentException("From_AD_PrintFormat_ID is 0");
        }

        var from = new MPrintFormat(ctx, fromAdPrintFormatId, null);
        var to = new MPrintFormat(ctx, toAdPrintFormatId, null); // could be 0
        CopyValues(from, to);
        // New.
        if (toAdPrintFormatId == 0)
        {
            if (toClientId < 0)
            {
                toClientId = Env.GetAD_Client_ID(ctx);
            }

            to.SetClientOrg(toClientId, 0);
        }

        // Set name - remove TEMPLATE.
        to.Name = company.Value + " -> " + Compiere.Util.Util.Replace(to.Name, "** TEMPLATE **", "")?.Trim();
        const string Sql = "SELECT count(*) from AD_PrintFormat WHERE AD_Client_ID = ? AND AD_Table_ID = ? AND Name = ?";
        var suggestedName = to.Name;
        var count = 0;
        while (DB.GetSQLValue(to.Get_TrxName(), Sql, to.AD_Client_ID, to.AD_Table_ID, suggestedName) > 0)
        {
            count++;
            suggestedName = to.Name + " (" + count + ")";
        }

        to.Name = suggestedName;
        //
        to.SaveEx();
        // Copy items.
        to.SetItems(CopyItems(from, to));
        return to;
    }

    /// <summary>The cached print format, cloned so callers can change the language.</summary>
    public static MPrintFormat? Get(IDictionary<string, object?> ctx, int adPrintFormatId, bool readFromDisk)
    {
        MPrintFormat? pf = null;
        if (!readFromDisk)
        {
            pf = s_formats.Get(adPrintFormatId);
        }

        if (pf is null)
        {
            pf = new MPrintFormat(ctx, adPrintFormatId, null);
            if (pf.GetID() <= 0)
            {
                pf = null;
            }
            else
            {
                s_formats.Put(adPrintFormatId, pf);
            }
        }

        return pf?.Clone();
    }

    /// <summary>The format of a report view or table, or <see langword="null"/>.</summary>
    public static MPrintFormat? Get(IDictionary<string, object?> ctx, int adReportViewId, int adTableId)
    {
        var sql = "SELECT * FROM AD_PrintFormat WHERE ";
        sql += adReportViewId > 0 ? "AD_ReportView_ID=?" : "AD_Table_ID=?";
        sql += " ORDER BY IsDefault DESC";
        try
        {
            using var statement = DB.PrepareStatement(sql,
                [adReportViewId > 0 ? adReportViewId : adTableId], null);
            using var reader = statement.ExecuteReader();
            return reader.Read() ? new MPrintFormat(ctx, reader, null) : null;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            return null;
        }
    }

    /// <summary>Removes a format from the cache.</summary>
    public static void DeleteFromCache(int adPrintFormatId) => s_formats.Remove(adPrintFormatId);

    /// <summary>The id of a named format for a table and client, or 0.</summary>
    public static int GetPrintFormat_ID(string? formatName, int adTableId, int adClientId)
        => DB.GetSQLValue(null,
            "SELECT AD_PrintFormat_ID FROM AD_PrintFormat"
            + " WHERE Name = ? AND AD_Table_ID = ? AND AD_Client_ID IN (0, ?)"
            + " ORDER BY AD_Client_ID DESC", formatName, adTableId, adClientId);

    /// <summary>A deep copy with its own item array (Java's <c>clone</c>).</summary>
    public MPrintFormat Clone()
    {
        var clone = (MPrintFormat)ShallowClone();
        clone.m_items = m_items is null ? null : new MPrintFormatItem[m_items.Length];
        if (m_items is not null)
        {
            for (var i = 0; i < m_items!.Length; i++)
            {
                clone.m_items![i] = m_items![i];
            }
        }

        clone.m_tFormat = m_tFormat;
        clone.m_language = Env.GetLanguage(Env.GetCtx());
        clone.m_translationViewLanguage = null;
        return clone;
    }
}
