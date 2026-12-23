using System.Data.Common;
using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Compiere.Model.Support;

/// <summary>
/// Request Mail Template Model.
/// Port of <c>org.compiere.model.MMailText</c> (472 lines).
/// Cannot be cached as it holds PO/BPartner/User to parse.
/// </summary>
/// <remarks>
/// <para>
/// <b>Java to C# substitutions</b> applied throughout: <c>Properties ctx</c> becomes
/// <see cref="IDictionary{TKey,TValue}"/> of string/object?; <c>ResultSet</c> becomes <see cref="DbDataReader"/>;
/// <c>HashMap</c> becomes <see cref="Dictionary{TKey,TValue}"/>; <c>StringBuffer</c> becomes
/// <see cref="StringBuilder"/>; <c>BigDecimal</c> becomes <see cref="decimal"/>; <c>Timestamp</c> becomes
/// <see cref="DateTime"/>. <c>StringTokenizer(token, ".")</c> is replaced by
/// <see cref="string.Split(char, StringSplitOptions)"/>: only the first dot-separated token and the fact that one
/// exists are needed, and <c>RemoveEmptyEntries</c> reproduces the tokenizer's skipping of leading/repeated
/// delimiters. <c>String.replaceAll(tableName, "")</c> stays a regular-expression replacement
/// (<see cref="Regex.Replace(string, string, string)"/>, with the table name as the expression), as in Java.
/// </para>
/// <para>
/// <b>Overridden generated getters</b>: Java overrides <c>getMailText()</c>, <c>getMailText(boolean)</c>,
/// <c>getMailText2()</c>, <c>getMailText3()</c> and <c>getMailHeader()</c>. C# properties are not virtual, so the
/// overrides become <see cref="GetMailText()"/>, <see cref="GetMailText(bool)"/>, <see cref="GetMailText2"/>,
/// <see cref="GetMailText3"/> and <see cref="GetMailHeader"/>. Reading the generated properties (<c>MailText</c>,
/// <c>MailHeader</c>, ...) directly still returns the raw, unparsed value (same convention as the MUser/MWFNode
/// ports).
/// </para>
/// <para>
/// <b>Missing dependencies and their handling</b>:
/// </para>
/// <list type="bullet">
/// <item><description><c>org.compiere.model.MBPartner</c> is not on disk. <see cref="SetBPartner(int)"/> loads the
/// <c>C_BPartner</c> row generically through <c>MTable.Get(...).GetPO(...)</c> and <see cref="Translate"/> reads its
/// <c>AD_Language</c> column with <c>PO.Get_Value</c>, so the entity map holds plain <see cref="PO"/> instances where
/// Java holds typed <c>MBPartner</c> objects. <see cref="SetBPartner(PO)"/> therefore takes the generic
/// <see cref="PO"/> instead of <c>MBPartner</c> (the Java overload), and a partner that cannot be loaded leaves the
/// map unchanged instead of adding an empty <c>MBPartner</c>.</description></item>
/// <item><description><c>getTranslation()</c> ends in Java with <c>Query.first()</c>. The C# <see cref="Query"/> port
/// has only the generic <c>First&lt;T&gt;</c>, so the generated <see cref="X_R_MailText_Trl"/> class is used for that
/// typed read.</description></item>
/// <item><description>Java's <c>MMailTextTrl.AD_Language</c> is assigned in <c>getTranslation()</c> and never read;
/// it is omitted per the no-unused-members rule. The <c>MMailTextTrl</c> fields become auto-properties because a C#
/// containing type cannot read the private members of a nested type.</description></item>
/// <item><description><c>serialVersionUID</c> is omitted (no Java serialization in .NET).</description></item>
/// <item><description>The translation block in <see cref="Translate"/> (Java 398-414) is ported verbatim; as in Java,
/// its result is unconditionally overwritten by the base values (Java 415-419), so the translation cache and the
/// <c>_Trl</c> read currently never take effect. That is the Java behaviour, not a port shortcut.</description></item>
/// </list>
/// </remarks>
public class MMailText : X_R_MailText
{
    /// <summary>Parse map: table name to loaded entity. Java <c>entityMap</c>.</summary>
    private readonly Dictionary<string, PO> entityMap = new();

    /// <summary>Translated Header. Java <c>m_MailHeader</c>.</summary>
    private string? m_MailHeader = null;

    /// <summary>Translated Text. Java <c>m_MailText</c>.</summary>
    private string? m_MailText = null;

    /// <summary>Translated Text 2. Java <c>m_MailText2</c>.</summary>
    private string? m_MailText2 = null;

    /// <summary>Translated Text 3. Java <c>m_MailText3</c>.</summary>
    private string? m_MailText3 = null;

    /// <summary>Translation Cache. Java <c>s_cacheTrl</c>.</summary>
    private static readonly CCache<string, MMailTextTrl> s_cacheTrl = new("", 20);

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">context</param>
    /// <param name="rMailTextId">R_MailText_ID</param>
    /// <param name="trxName">transaction</param>
    public MMailText(IDictionary<string, object?> ctx, int rMailTextId, string? trxName)
        : base(ctx, rMailTextId, trxName)
    {
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">context</param>
    /// <param name="rs">result set</param>
    /// <param name="trxName">transaction</param>
    public MMailText(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get parsed/translated Mail Text.</summary>
    /// <param name="all">concatinate all</param>
    /// <returns>parsed/translated text</returns>
    public string GetMailText(bool all)
    {
        if (m_MailText is null)
        {
            Translate();
        }

        if (!all)
        {
            return Parse(m_MailText);
        }

        //
        var sb = new StringBuilder();
        sb.Append(m_MailText);
        var s = m_MailText2;
        if (s is not null && s.Length > 0)
        {
            sb.Append("\n").Append(s);
        }

        s = m_MailText3;
        if (s is not null && s.Length > 0)
        {
            sb.Append("\n").Append(s);
        }

        //
        return Parse(sb.ToString());
    }

    /// <summary>Get parsed/translated Mail Text.</summary>
    /// <returns>parsed/translated text</returns>
    public string GetMailText()
    {
        if (m_MailText is null)
        {
            Translate();
        }

        return Parse(m_MailText);
    }

    /// <summary>Get parsed/translated Mail Text 2.</summary>
    /// <returns>parsed/translated text</returns>
    public string GetMailText2()
    {
        if (m_MailText is null)
        {
            Translate();
        }

        return Parse(m_MailText2);
    }

    /// <summary>Get parsed/translated Mail Text 3.</summary>
    /// <returns>parsed/translated text</returns>
    public string GetMailText3()
    {
        if (m_MailText is null)
        {
            Translate();
        }

        return Parse(m_MailText3);
    }

    /// <summary>Get parsed/translated Mail Header.</summary>
    /// <returns>parsed/translated text</returns>
    public string GetMailHeader()
    {
        if (m_MailHeader is null)
        {
            Translate();
        }

        return Parse(m_MailHeader);
    }

    /**************************************************************************
     * 	Parse Text
     *	@param text text
     *	@return parsed text
     */
    /// <summary>Parse Text.</summary>
    /// <param name="text">text</param>
    /// <returns>parsed text</returns>
    private string Parse(string? text)
    {
        if (text is null)
        {
            return "";
        }

        if (text.IndexOf('@') == -1)
        {
            return text;
        }

        //	Parse User
        text = Parse(text, GetEntity(I_AD_User.Table_Name));
        //	Parse BP
        text = Parse(text, GetEntity(I_C_BPartner.Table_Name));
        //	Parse PO
        text = Parse(text, null);
        //	Parse All
        //
        return text;
    }

    /// <summary>Parse for all entity.</summary>
    /// <param name="token">token</param>
    /// <returns>value</returns>
    private string ParseVariable(string token)
    {
        foreach (var entry in entityMap)
        {
            var value = ParseVariable(token, entry.Value);
            if (!global::Compiere.Util.Util.IsEmpty(value)
                && (!value.StartsWith("@", StringComparison.Ordinal)
                    && !value.EndsWith("@", StringComparison.Ordinal)))
            {
                return value;
            }
        }

        //	Return
        return "";
    }

    /// <summary>Get Entity from table name.</summary>
    /// <param name="tableName">table name</param>
    /// <returns>entity or null</returns>
    private PO? GetEntity(string tableName)
    {
        entityMap.TryGetValue(tableName, out var entity);
        return entity;
    }

    /// <summary>Parse text.</summary>
    /// <param name="text">text</param>
    /// <param name="po">object</param>
    /// <returns>parsed text</returns>
    private string Parse(string? text, PO? po)
    {
        if (text is null)
        {
            return "";
        }

        if (po is null || text.IndexOf('@') == -1)
        {
            return text;
        }

        var inStr = text;
        string token;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr.Substring(0, i));			// up to @
            inStr = inStr.Substring(i + 1, inStr.Length - (i + 1));	// from first @

            var j = inStr.IndexOf('@');						// next @
            if (j < 0)										// no second tag
            {
                inStr = "@" + inStr;
                break;
            }

            token = inStr.Substring(0, j);
            var value = "";
            var completeToken = token.Split('.', StringSplitOptions.RemoveEmptyEntries);
            if (completeToken.Length > 0)
            {
                var tableName = completeToken[0];
                var columnName = Regex.Replace(token, tableName, "").Replace(".", "");
                if (!global::Compiere.Util.Util.IsEmpty(tableName))
                {
                    value = ParseVariable(columnName, GetEntity(tableName));
                }
            }
            else
            {
                //	for PO
                if (global::Compiere.Util.Util.IsEmpty(value) && po is not null)
                {
                    value = ParseVariable(token, po);	//	replace context
                }
            }

            //	For all entries
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = ParseVariable(token);
            }

            //
            outStr.Append(value);
            inStr = inStr.Substring(j + 1, inStr.Length - (j + 1));	// from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr);									//	add remainder
        return outStr.ToString();
    }

    /// <summary>Parse Variable.</summary>
    /// <param name="variable">variable</param>
    /// <param name="po">po</param>
    /// <returns>translated variable or if not found the original tag</returns>
    private string ParseVariable(string? variable, PO? po)
    {
        if (variable is null || po is null)
        {
            return "";
        }

        var index = po.GetColumnIndex(variable);
        if (index == -1)
        {
            return "@" + variable + "@";	//	keep for next
        }

        //
        var value = po.Get_Value(index);
        if (value is null)
        {
            return "";
        }

        return value.ToString() ?? "";
    }

    /// <summary>Set User for parse.</summary>
    /// <param name="adUserId">AD_User_ID user</param>
    public void SetUser(int adUserId)
    {
        SetPO(MUser.Get(GetCtx(), adUserId));
    }

    /// <summary>Set User for parse.</summary>
    /// <param name="user">user</param>
    public void SetUser(MUser user)
    {
        SetPO(user);
    }

    /// <summary>Set BPartner for parse.</summary>
    /// <remarks>The <c>MBPartner</c> model class is not on disk; the row is loaded generically (see the type
    /// remarks).</remarks>
    /// <param name="cBPartnerId">C_BPartner_ID bp</param>
    public void SetBPartner(int cBPartnerId)
    {
        SetPO(MTable.Get(GetCtx(), I_C_BPartner.Table_Name)?.GetPO(cBPartnerId, Get_TrxName()));
    }

    /// <summary>Set BPartner for parse.</summary>
    /// <param name="bpartner">bp</param>
    public void SetBPartner(PO bpartner)
    {
        SetPO(bpartner);
    }

    /// <summary>Set PO for parse.</summary>
    /// <param name="entity">po</param>
    public void SetPO(PO? entity)
    {
        if (entity is null)
        {
            return;
        }

        entityMap[entity.Get_TableName() ?? ""] = entity;
        AddReferences(entity);
    }

    /// <summary>Add References for Entity.</summary>
    /// <param name="entity">entity</param>
    private void AddReferences(PO entity)
    {
        var poInfo = POInfo.GetPOInfo(entity.GetCtx(), entity.Get_Table_ID(), entity.Get_TrxName());
        for (var index = 0; index < poInfo.GetColumnCount(); index++)
        {
            //	No SQL
            if (poInfo.IsVirtualColumn(index))
            {
                continue;
            }

            //	No Encrypted
            if (poInfo.IsEncrypted(index))
            {
                continue;
            }

            var columnName = poInfo.GetColumnName(index);
            //	Verify reference
            if (poInfo.IsColumnLookup(index))
            {
                var referenceId = entity.Get_ValueAsInt(entity.GetColumnIndex(columnName));
                if (referenceId <= 0)
                {
                    continue;
                }

                var info = MLookupFactory.GetLookupInfo(entity.GetCtx(), 0, poInfo.GetAD_Column_ID(columnName),
                    poInfo.GetColumnDisplayType(index));
                if (info is null)
                {
                    continue;
                }

                var tableName = info.TableName;
                if (tableName is null || global::Compiere.Util.Util.IsEmpty(tableName))
                {
                    continue;
                }

                var parentEntity = MTable.Get(entity.GetCtx(), tableName)?.GetPO(referenceId, entity.Get_TrxName());
                if (parentEntity is null
                    || parentEntity.GetID() <= 0)
                {
                    continue;
                }

                //	Add to list
                entityMap[tableName] = parentEntity;
            }
        }
    }

    /// <summary>Set PO for parse.</summary>
    /// <param name="po">po</param>
    /// <param name="analyse">if set to true, search for BPartner/User</param>
    public void SetPO(PO po, bool analyse)
    {
        SetPO(po);
        if (analyse)
        {
            var index = po.GetColumnIndex("C_BPartner_ID");
            if (index > 0)
            {
                var oo = po.Get_Value(index);
                if (oo is int cBPartnerId)
                {
                    SetBPartner(cBPartnerId);
                }
            }

            index = po.GetColumnIndex("AD_User_ID");
            if (index > 0)
            {
                var oo = po.Get_Value(index);
                if (oo is int adUserId)
                {
                    SetUser(adUserId);
                }
            }
        }
    }

    /// <summary>Translate to BPartner Language.</summary>
    private void Translate()
    {
        var bpartner = GetEntity(I_C_BPartner.Table_Name);
        var language = bpartner?.Get_Value("AD_Language")?.ToString();
        if (bpartner is not null && language is not null)
        {
            var key = language + GetID();
            var trl = s_cacheTrl.Get(key);
            if (trl is null)
            {
                trl = GetTranslation(language);
                if (trl is not null)
                {
                    s_cacheTrl.Put(key, trl);
                }
            }

            if (trl is not null)
            {
                m_MailHeader = trl.MailHeader;
                m_MailText = trl.MailText;
                m_MailText2 = trl.MailText2;
                m_MailText3 = trl.MailText3;
            }
        }

        //	No Translation
        m_MailHeader = MailHeader;
        m_MailText = MailText;
        m_MailText2 = MailText2;
        m_MailText3 = MailText3;
    }

    /// <summary>Get Translation.</summary>
    /// <param name="language">language</param>
    /// <returns>trl</returns>
    private MMailTextTrl? GetTranslation(string language)
    {
        var translationEntity = new Query(GetCtx(), Table_Name + "_Trl", "R_MailText_ID=? AND AD_Language=?",
                Get_TrxName())
            .SetParameters(R_MailText_ID, language)
            .First<X_R_MailText_Trl>();
        //
        if (translationEntity is not null)
        {
            var translation = new MMailTextTrl
            {
                MailHeader = translationEntity.Get_ValueAsString("MailHeader"),
                MailText = translationEntity.Get_ValueAsString("MailText"),
                MailText2 = translationEntity.Get_ValueAsString("MailText2"),
                MailText3 = translationEntity.Get_ValueAsString("MailText3"),
            };
            return translation;
        }

        //
        return null;
    }

    /// <summary>MailText Translation VO. Java <c>MMailTextTrl</c>.</summary>
    /// <remarks>Java also carries <c>AD_Language</c>, which it assigns and never reads; it is omitted per the
    /// no-unused-members rule. The fields are auto-properties because the containing type cannot read private members
    /// of a nested type in C# (Java's inner-class field access has no counterpart).</remarks>
    private sealed class MMailTextTrl
    {
        /// <summary>Translated Header.</summary>
        public string? MailHeader { get; set; } = null;

        /// <summary>Translated Text.</summary>
        public string? MailText { get; set; } = null;

        /// <summary>Translated Text 2.</summary>
        public string? MailText2 { get; set; } = null;

        /// <summary>Translated Text 3.</summary>
        public string? MailText3 { get; set; } = null;
    }

    /// <summary>String representation.</summary>
    /// <returns>info</returns>
    public override string ToString()
    {
        return "MMailText [getMailHeader()=" + GetMailHeader() + ", getR_MailText_ID()=" + R_MailText_ID + "]";
    }

    /// <summary>Clear the entityMap from the previous context.</summary>
    public void Clear()
    {
        entityMap.Clear();
    }
}
