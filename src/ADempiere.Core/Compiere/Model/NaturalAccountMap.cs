using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Map of natural accounts parsed from a seed file, keyed by default-account code.
/// Port of <c>org.compiere.model.NaturalAccountMap</c>.
/// </summary>
/// <remarks>
/// Documented substitutions:
/// <list type="bullet">
/// <item><c>Ini.getCharset()</c> is not ported; the file is read as UTF-8.</item>
/// <item><c>Util.replace</c> is not ported; <see cref="string.Replace(string,string)"/> is used.</item>
/// <item>The client/org/element assignment in <see cref="SaveAccounts"/> is applied with a direct
/// <c>UPDATE</c> because the generated <c>X_C_ElementValue</c> columns are read-only.</item>
/// </list>
/// </remarks>
/// <typeparam name="K">The cache key type.</typeparam>
/// <typeparam name="V">The cache value type.</typeparam>
public sealed class NaturalAccountMap<K, V> : CCache<K, V>
    where K : notnull
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(NaturalAccountMap<K, V>));

    private readonly IDictionary<string, object?> m_ctx;
    private readonly string? m_trxName;
    private readonly Dictionary<string, MElementValue> m_valueMap = [];

    /// <summary>Creates the map.</summary>
    public NaturalAccountMap(IDictionary<string, object?> ctx, string? trxName)
        : base("NaturalAccountMap", 100)
    {
        m_ctx = ctx;
        m_trxName = trxName;
    }

    /// <summary>Parses a seed file, returning an error message or "".</summary>
    public string ParseFile(FileInfo file)
    {
        Log.Config(file.FullName);
        string? line = null;
        try
        {
            using var reader = new StreamReader(file.FullName, System.Text.Encoding.UTF8);
            // Not safe, see p108 Network pgm.
            var errMsg = "";
            // Read lines.
            var lineNo = 1;
            while ((line = reader.ReadLine()) is not null && errMsg.Length == 0)
            {
                errMsg = ParseLine(line, lineNo);
                lineNo++;
            }

            line = null;
            // Error.
            if (errMsg.Length != 0)
            {
                return errMsg;
            }
        }
        catch (Exception e)
        {
            var s = e.Message;
            if (string.IsNullOrEmpty(s))
            {
                s = e.ToString();
            }

            return "Parse Error: Line=" + line + " - " + s;
        }

        return "";
    }

    /// <summary>Parses one line of the seed file, returning an error message or "".</summary>
    public string ParseLine(string? line, int lineNo)
    {
        Log.Config(lineNo + " : " + line);

        if (string.IsNullOrWhiteSpace(line))
        {
            Log.Log(LogLevel.Warning, "Line " + lineNo + " is empty, ignored. ");
            return "";
        }

        // Fields with ',' are enclosed in ".
        var newLine = new System.Text.StringBuilder();
        var parts = line.Split('"').Where(p => p.Length > 0).ToList();
        if (parts.Count == 0)
        {
            Log.Log(LogLevel.Severe, "Parse error: No \\\" found in line: " + lineNo);
            return "";
        }

        newLine.Append(parts[0]); // first part
        var index = 1;
        while (index < parts.Count)
        {
            var s = parts[index]; // enclosed part
            newLine.Append(s.Replace(',', ' ')); // remove ',' with space
            if (index + 1 < parts.Count)
            {
                newLine.Append(parts[index + 1]); // unenclosed
            }

            index += 2;
        }

        // Add space at the end - tokenizer does not count empty fields.
        newLine.Append(' ');

        // Parse line - replace ",," with ", ," - tokenizer does not count empty fields.
        var pLine = newLine.ToString().Replace(",,", ", ,");
        pLine = pLine.Replace(",,", ", ,");
        var fields = pLine.Split(',').Where(p => p.Length > 0).ToList();
        // All fields there?
        if (fields.Count == 1)
        {
            Log.Log(LogLevel.Severe, "Ignored: Require ',' as separator - " + pLine);
            return "";
        }

        if (fields.Count < 9)
        {
            Log.Log(LogLevel.Severe, "Ignored: FieldNumber wrong: " + fields.Count + " - " + pLine);
            return "";
        }

        // Fill variables.
        string? value = null, name = null, description = null,
            accountType = null, accountSign = null, isDocControlled = null,
            isSummary = null, defaultAccount = null;
        //
        for (var i = 0; i < 8 && i < fields.Count; i++)
        {
            var s = fields[i].Trim();
            // Ignore, if it is a header line.
            if (s.StartsWith('[') && s.EndsWith(']'))
            {
                return "";
            }

            switch (i)
            {
                case 0: // A - Value
                    value = s;
                    break;
                case 1: // B - Name
                    name = s;
                    break;
                case 2: // C - Description
                    description = s;
                    break;
                case 3: // D - Type
                    accountType = s.Length > 0 ? s[..1] : "E";
                    break;
                case 4: // E - Sign
                    accountSign = s.Length > 0 ? s[..1] : "N";
                    break;
                case 5: // F - DocControlled
                    isDocControlled = s.Length > 0 ? s[..1] : "N";
                    break;
                case 6: // G - IsSummary
                    isSummary = s.Length > 0 ? s[..1] : "N";
                    break;
                case 7: // H - Default_Account
                    defaultAccount = s;
                    break;
            }
        }

        // Ignore if Value and Name are empty (no error message).
        if (string.IsNullOrEmpty(value) && string.IsNullOrEmpty(name))
        {
            return "";
        }

        // Default account may be blank.
        if (string.IsNullOrEmpty(defaultAccount))
        {
            return "";
        }

        // No summary account.
        if (string.IsNullOrEmpty(isSummary))
        {
            isSummary = "N";
        }

        if (isSummary != "N")
        {
            return "";
        }

        // Validation.
        if (string.IsNullOrEmpty(accountType))
        {
            accountType = "E";
        }

        if (string.IsNullOrEmpty(accountSign))
        {
            accountSign = "N";
        }

        if (string.IsNullOrEmpty(isDocControlled))
        {
            isDocControlled = "N";
        }

        try
        {
            // Try to find - allows same natural account for multiple default accounts.
            if (!m_valueMap.TryGetValue(value ?? "", out var na))
            {
                // Create account - save later.
                na = new MElementValue(m_ctx, value, name, description, accountType, accountSign,
                    isDocControlled.ToUpperInvariant().StartsWith('Y'),
                    isSummary.ToUpperInvariant().StartsWith('Y'), m_trxName);
                m_valueMap[value ?? ""] = na;
            }

            // Add to cache.
            Put((K)(object)defaultAccount.ToUpperInvariant(), (V)(object)na);
        }
        catch (Exception e)
        {
            return e.Message;
        }

        return "";
    }

    /// <summary>Saves all parsed accounts for a client/org/element.</summary>
    public bool SaveAccounts(int adClientId, int adOrgId, int cElementId)
    {
        Log.Config("");
        foreach (var na in Values())
        {
            if (na is not MElementValue account)
            {
                continue;
            }

            if (!account.Save())
            {
                return false;
            }

            // Documented substitution: the generated columns are read-only, so client/org/element are applied by UPDATE.
            DB.ExecuteUpdate(
                "UPDATE C_ElementValue SET AD_Client_ID=?, AD_Org_ID=?, C_Element_ID=? WHERE C_ElementValue_ID=?",
                [adClientId, adOrgId, cElementId, account.GetID()], m_trxName);
        }

        return true;
    }

    /// <summary>The element-value id of a default-account key, or 0.</summary>
    public int GetC_ElementValue_ID(string key)
    {
        var na = Get((K)(object)key);
        return na is MElementValue account ? account.GetID() : 0;
    }
}
