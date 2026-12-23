using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Full-text index entry and helpers.
/// Port of <c>org.compiere.model.MIndex</c>.
/// </summary>
public class MIndex : X_K_Index
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MIndex));

    private static readonly char[] s_char = ['\u00c4', '\u00d6', '\u00dc', '\u00df']; // German umlauts
    private static readonly string[] s_string = ["AE", "OE", "UE", "SS"];

    /// <summary>Loads an index entry by ID.</summary>
    public MIndex(IDictionary<string, object?> ctx, int kIndexId, string? trxName = null)
        : base(ctx, kIndexId, trxName)
    {
    }

    /// <summary>Creates an index entry from the current reader row.</summary>
    public MIndex(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Deletes the index entries of a record.</summary>
    public static int CleanUp(string? trxName, int adClientId, int adTableId, int recordId)
    {
        var sql = new StringBuilder("DELETE FROM K_Index "
                                    + "WHERE AD_Client_ID=" + adClientId + " AND "
                                    + "AD_Table_ID=" + adTableId + " AND "
                                    + "Record_ID=" + recordId);
        return DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName);
    }

    /// <summary>Sets the keyword in standardised form.</summary>
    public void SetKeyword(string? keyword)
    {
        var standardized = StandardizeKeyword(keyword) ?? "?";
        Set_ValueNoCheck("Keyword", standardized);
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord || Is_ValueChanged("Keyword"))
        {
            SetKeyword(Keyword);
        }

        if (Keyword == "?")
        {
            Log.SaveError("FillMandatory", Msg.Translate(GetCtx(), "Keyword"));
            return false;
        }

        return true;
    }

    /// <summary>Indexes the content of a string buffer.</summary>
    public static Dictionary<string, string>? IndexStringBuffer(StringBuilder thisText)
        => IndexString(thisText.ToString());

    /// <summary>Indexes the given text into keyword/excerpt pairs.</summary>
    public static Dictionary<string, string>? IndexString(string? thisText)
    {
        if (thisText is null)
        {
            return null;
        }

        thisText = RemoveHtml(thisText);
        var keywords = Regex.Split(thisText.ToUpperInvariant(), @"\t|\p{P}|\p{Z}");

        var keyhash = new Dictionary<string, string>(keywords.Length);
        var currentPos = 0;
        for (var i = 0; i < keywords.Length; i++)
        {
            if (keywords[i].Length < 2)
            {
                continue;
            }

            if (keyhash.ContainsKey(keywords[i]))
            {
                continue;
            }

            var startExcerpt = thisText.ToUpperInvariant().IndexOf(keywords[i], currentPos, StringComparison.Ordinal);
            if (startExcerpt > 50)
            {
                startExcerpt -= 50;
            }

            if (startExcerpt > thisText.Length && startExcerpt > 50 && thisText.Length > 50)
            {
                startExcerpt = thisText.Length - 50;
            }

            var endExcerpt = thisText.ToUpperInvariant().IndexOf(keywords[i], currentPos, StringComparison.Ordinal)
                             + keywords[i].Length;
            if (endExcerpt > currentPos)
            {
                currentPos = endExcerpt;
            }

            if (endExcerpt < thisText.Length - 50)
            {
                endExcerpt += 50;
            }

            if (endExcerpt > thisText.Length)
            {
                endExcerpt = thisText.Length;
            }

            if (startExcerpt < 0)
            {
                startExcerpt = 0;
            }

            if (endExcerpt < startExcerpt)
            {
                endExcerpt = startExcerpt;
            }

            keyhash[keywords[i]] = thisText[startExcerpt..endExcerpt];
        }

        return keyhash;
    }

    /// <summary>Indexes one text into the K_Index table.</summary>
    public static bool RunIndex(
        string? thisText,
        IDictionary<string, object?> ctx,
        string? trxName,
        int tableId,
        int recordId,
        int cmWebProjectId,
        DateTime? sourceUpdated)
    {
        if (thisText is null)
        {
            return false;
        }

        var keyHash = IndexString(thisText);
        if (keyHash is null)
        {
            return false;
        }

        foreach (var (name, value) in keyHash)
        {
            var thisIndex = new MIndex(ctx, 0, trxName);
            thisIndex.Set_ValueNoCheck("AD_Table_ID", tableId);
            if (cmWebProjectId > 0)
            {
                thisIndex.Set_ValueNoCheck("CM_WebProject_ID", cmWebProjectId);
            }

            thisIndex.Set_ValueNoCheck("Excerpt", value);
            thisIndex.SetKeyword(name);
            thisIndex.Set_ValueNoCheck("Record_ID", recordId);
            thisIndex.Set_ValueNoCheck("SourceUpdated", sourceUpdated);
            thisIndex.SaveEx();
        }

        return true;
    }

    /// <summary>Re-indexes the given texts in one transaction.</summary>
    public static void ReIndex(
        bool runCleanUp,
        string[] toBeIndexed,
        IDictionary<string, object?> ctx,
        int adClientId,
        int adTableId,
        int recordId,
        int cmWebProjectId,
        DateTime? lastUpdated)
    {
        var trxName = "ReIndex_" + adTableId + "_" + recordId;
        try
        {
            if (!runCleanUp)
            {
                CleanUp(trxName, adClientId, adTableId, recordId);
            }

            foreach (var text in toBeIndexed)
            {
                RunIndex(text, ctx, trxName, adTableId, recordId, cmWebProjectId, lastUpdated);
            }

            DB.Commit(true, trxName);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "ReIndex", ex);
            try
            {
                DB.Rollback(true, trxName);
            }
            catch
            {
                // Ignored, as in Java.
            }
        }
    }

    /// <summary>Removes HTML tags from the text.</summary>
    protected static string RemoveHtml(string textElement)
    {
        var retValue = Regex.Replace(textElement, "<\\??\\w+((\\s+\\w+(\\s*=\\s*(?:\"(.|\\n)*?\"|'(.|\\n)*?'|[^'\">\\s]+))?)+\\s*|\\s*)/?>", " ");
        retValue = retValue.Replace("</", " ", StringComparison.Ordinal);
        retValue = retValue.Replace("\\n", " ", StringComparison.Ordinal);
        return retValue;
    }

    /// <summary>Standardises a keyword (uppercase, umlauts expanded).</summary>
    /// <summary>Standardises a keyword (Java's public static <c>standardizeKeyword</c>).</summary>
    public static string? StandardizeKeyword(string? keyword)
    {
        if (keyword is null)
        {
            return null;
        }

        keyword = keyword.Trim();
        if (keyword.Length == 0)
        {
            return null;
        }

        keyword = keyword.ToUpperInvariant();
        var sb = new StringBuilder();
        foreach (var c in keyword)
        {
            sb.Append(StandardizeCharacter(c));
        }

        return sb.ToString();
    }

    /// <summary>Standardises one character.</summary>
    private static string StandardizeCharacter(char c)
    {
        if (c is >= '!' and <= 'Z') // Includes digits.
        {
            return c.ToString();
        }

        var index = Array.BinarySearch(s_char, c);
        return index < 0 ? c.ToString() : s_string[index];
    }
}
