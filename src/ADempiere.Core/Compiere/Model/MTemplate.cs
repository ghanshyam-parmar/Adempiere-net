using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Cm;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Web Template Model.
/// Line-for-line port of <c>org.compiere.model.MTemplate</c> (345 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage11</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere/Model/Stage11/**</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.sql.PreparedStatement</c> -&gt;
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>; <c>StringBuffer</c> -&gt;
/// <see cref="StringBuilder"/>; <c>Hashtable&lt;String,String&gt;</c> -&gt;
/// <see cref="Dictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="string"/> and its <c>Enumeration</c> -&gt;
/// <c>Keys</c>; <c>java.util.logging.Level.SEVERE</c> -&gt; <see cref="LogLevel.Severe"/>.</para>
/// <para><b>Java collection detail</b>: <see cref="StringBuilder"/> has no <c>indexOf</c>/<c>substring</c>, so the
/// private <see cref="IndexOf"/> helper (ordinal, like Java) and <c>ToString().Substring(...)</c> reproduce them with
/// the same arguments and the same exception behaviour on malformed input. Java's <c>StringBuffer.append(String)</c>
/// writes the text <c>"null"</c> for a null argument while <c>StringBuilder.Append(string?)</c> writes nothing; the
/// template body is a required column, so the port keeps the CLR behaviour.</para>
/// <para><b>Absent dependencies — documented substitutions:</b> <c>org.compiere.cm.CacheHandler</c> is ported
/// (<see cref="Compiere.Cm.CacheHandler"/>), and Java's <c>getCtx().getProperty("java.naming.provider.url")</c> is read
/// from the context dictionary. <c>MWebProject</c>, <c>MAd</c> and <c>PO.getAllIDs</c> are ported, so the Java calls are
/// kept. <c>DB.executeUpdate(sql, trxName)</c> -&gt;
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>.</para>
/// <para><b>Gaps</b>: none of the Java members are omitted; <c>serialVersionUID</c> is omitted (no Java serialization in
/// the port). Java's <c>File</c>-independent behaviour is unchanged.</para>
/// <para><b>Rebase note</b>: <c>MContainer.GetTemplate</c> currently returns the generated
/// <see cref="X_CM_Template"/> row and documents that this model is missing. With this model ported the container can
/// load through <see cref="Get"/> (Java's <c>MTemplate.get</c> cache) and return this type; the persisted columns do not
/// change. The already compiled <c>MContainer</c> was not edited by this port.</para>
/// </remarks>
public class MTemplate : X_CM_Template
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MTemplate));

    /// <summary>Web Project.</summary>
    private MWebProject? m_project;

    /// <summary>Prebuild template contains a preset version including needed subtemplates.</summary>
    private StringBuilder? m_preBuildTemplate;

    /// <summary>
    /// Get MTemplate from Cache.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="CM_Template_ID">id.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>template.</returns>
    public static MTemplate Get(IDictionary<string, object?> ctx, int CM_Template_ID, string? trxName)
    {
        var retValue = new MTemplate(ctx, CM_Template_ID, trxName);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MTemplate(ctx, CM_Template_ID, null);
        return retValue;
    }	//	get

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="CM_Template_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MTemplate(IDictionary<string, object?> ctx, int CM_Template_ID, string? trxName)
        : base(ctx, CM_Template_ID, trxName)
    {
    } //	MTemplate

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MTemplate(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MTemplate

    /// <summary>
    /// Get Web Project.
    /// </summary>
    /// <returns>web project.</returns>
    public MWebProject GetWebProject()
    {
        if (m_project is null)
        {
            m_project = MWebProject.Get(GetCtx(), CM_WebProject_ID);
        }

        return m_project;
    }	//	getWebProject

    /// <summary>
    /// Get AD_Tree_ID.
    /// </summary>
    /// <returns>tree.</returns>
    public int GetAD_Tree_ID()
    {
        return GetWebProject().AD_TreeCMT_ID;
    }	//	getAD_Tree_ID;

    /// <summary>
    /// Get the Template we prebuild (this means with added subtemplates).
    /// </summary>
    /// <returns>complete XSL Template.</returns>
    public StringBuilder GetPreBuildTemplate()
    {
        if (m_preBuildTemplate is { } cachedTemplate)
        {
            // Check whether the prebuild exists (i.e. we are from cache)
            return cachedTemplate;
        }
        else
        {
            // We will build the prebuild code, so we check which subs are
            // needed and build it depending on them
            var preBuildTemplate = new StringBuilder(TemplateXST!); //	Java's StringBuffer(null) throws a NullPointerException
            m_preBuildTemplate = preBuildTemplate;
            // Let's see whether the template calls Subtemplates...
            if (IndexOf(preBuildTemplate, "<xsl:call-template", 0) >= 0)
            {
                var subTemplates = new StringBuilder();
                var pos = 0;
                // JJ: if you don't use the value, could you use ArrayList ?
                var subTemplateNames = new Dictionary<string, string>();
                while (IndexOf(preBuildTemplate, "<xsl:call-template", pos) >= 0)
                {
                    string? thisName = null;
                    var beginPos = IndexOf(preBuildTemplate, "<xsl:call-template", pos);
                    var endPos = IndexOf(preBuildTemplate, "/>", beginPos);
                    if (IndexOf(preBuildTemplate, ">", beginPos) < endPos)
                    {
                        endPos = IndexOf(preBuildTemplate, ">", beginPos) + 1;
                    }

                    var tempTemplate = preBuildTemplate.ToString().Substring(beginPos, endPos - beginPos);
                    pos = IndexOf(preBuildTemplate, "<xsl:call-template", pos) + tempTemplate.Length;
                    if (tempTemplate.Contains("name=", StringComparison.Ordinal))
                    {
                        var namePos = tempTemplate.IndexOf("name=\"", StringComparison.Ordinal);
                        thisName = tempTemplate.Substring(namePos + 6,
                            tempTemplate.IndexOf("\"", namePos + 7, StringComparison.Ordinal) - (namePos + 6));
                        if (!subTemplateNames.ContainsKey(thisName))
                        {
                            subTemplateNames[thisName] = "0";
                        }
                    }
                }

                foreach (var thisElement in subTemplateNames.Keys)
                {
                    var templateIDs = GetAllIDs("CM_Template",
                        "Value LIKE '" + thisElement
                        + "' AND CM_WebProject_ID="
                        + CM_WebProject_ID, Get_TrxName());
                    if (templateIDs is null || templateIDs.Length == 0)
                    {
                        // No result, so we will log an error, but can not
                        // help...
                    }
                    else if (templateIDs.Length == 1)
                    {
                        var thisSubTemplate = new MTemplate(GetCtx(), templateIDs[0], Get_TrxName());
                        subTemplates.Append(thisSubTemplate.TemplateXST);
                    }
                    else
                    {
                        // Too many results, we will use the first hit, but
                        // that's not the clue!
                        var thisSubTemplate = new MTemplate(GetCtx(), templateIDs[0], Get_TrxName());
                        subTemplates.Append("\n"
                            + thisSubTemplate.TemplateXST + "\n");
                    }
                }

                preBuildTemplate.Append(subTemplates);
                var completeTemplate = new StringBuilder(
                    preBuildTemplate.ToString().Substring(0,
                        preBuildTemplate.ToString().IndexOf("</xsl:stylesheet>", StringComparison.Ordinal))
                    + subTemplates.ToString() + "\n</xsl:stylesheet>");
                m_preBuildTemplate = completeTemplate;
                return completeTemplate;
            }

            return preBuildTemplate;
        }
    }	//	getPreBuildTemplate

    /// <summary>
    /// Ordinal <c>indexOf</c> over a <see cref="StringBuilder"/> (Java <c>StringBuffer.indexOf</c> has no CLR peer).
    /// </summary>
    /// <param name="builder">Builder.</param>
    /// <param name="value">Text.</param>
    /// <param name="startIndex">Start index.</param>
    /// <returns>Index, or -1.</returns>
    private static int IndexOf(StringBuilder builder, string value, int startIndex)
        => builder.ToString().IndexOf(value, startIndex, StringComparison.Ordinal);

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        return true;
    }	//	beforeSave

    /// <summary>
    /// After Save. Insert - create tree.
    /// </summary>
    /// <param name="newRecord">insert.</param>
    /// <param name="success">save success.</param>
    /// <returns>true if saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        if (newRecord)
        {
            var sb = new StringBuilder(
                "INSERT INTO AD_TreeNodeCMT "
                + "(AD_Client_ID,AD_Org_ID, IsActive,Created,CreatedBy,Updated,UpdatedBy, "
                + "AD_Tree_ID, Node_ID, Parent_ID, SeqNo) " + "VALUES (")
                .Append(GetAD_Client_ID()).Append(
                    ",0, 'Y', SysDate, 0, SysDate, 0,").Append(
                    GetAD_Tree_ID()).Append(",").Append(GetID()).Append(
                    ", 0, 999)");
            var no = DB.ExecuteUpdate(sb.ToString(), parameters: null, Get_TrxName());
            if (no > 0)
            {
                s_log.Fine("#" + no + " - TreeType=CMT");
            }
            else
            {
                s_log.Warning("#" + no + " - TreeType=CMT");
            }

            return no > 0;
        }

        if (!newRecord)
        {
            //	Java Properties.getProperty -> context dictionary lookup (null when absent).
            var jnpUrl = GetCtx().TryGetValue("java.naming.provider.url", out var jnpUrlValue)
                ? jnpUrlValue?.ToString()
                : null;
            //	Java passes the possibly-null cache URL to the CacheHandler; the ported constructor's parameter is
            //	non-nullable, so null becomes the empty string.
            var thisHandler = new CacheHandler(
                CacheHandler.ConvertJNPURLToCacheURL(jnpUrl) ?? string.Empty,
                s_log, GetCtx(), Get_TrxName());
            if (IsInclude != "Y") //	!isInclude ()
            {
                // Clean Main Templates on a single level.
                thisHandler.CleanTemplate(GetID());
            }
            else
            {
                // Since we not know which main templates we will clean up all!
                thisHandler.EmptyTemplate();
            }
        }

        return success;
    }	//	afterSave

    /// <summary>
    /// After Delete.
    /// </summary>
    /// <param name="success">success.</param>
    /// <returns>deleted.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        //
        var sb = new StringBuilder("DELETE FROM AD_TreeNodeCMT ")
            .Append(" WHERE Node_ID=").Append(Get_IDOld()).Append(
                " AND AD_Tree_ID=").Append(GetAD_Tree_ID());
        var no = DB.ExecuteUpdate(sb.ToString(), parameters: null, Get_TrxName());
        if (no > 0)
        {
            s_log.Fine("#" + no + " - TreeType=CMT");
        }
        else
        {
            s_log.Warning("#" + no + " - TreeType=CMT");
        }

        return no > 0;
    }	//	afterDelete

    /// <summary>
    /// Get's all the Ads from Template AD Cat.
    /// </summary>
    /// <returns>Array of MAds.</returns>
    public MAd?[]? GetAds()
    {
        int[]? AdCats = null;
        var sql = "SELECT count(*) FROM CM_Template_AD_Cat WHERE CM_Template_ID=?";
        try
        {
            var numberAdCats = 0;
            using (var pstmt = DB.PrepareStatement(sql, new object?[] { GetID() }, Get_TrxName()))
            {
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    numberAdCats = rs.GetInt32(0);
                }
            }

            AdCats = new int[numberAdCats];
            var i = 0;
            sql = "SELECT CM_Ad_Cat_ID FROM CM_Template_AD_Cat WHERE CM_Template_ID=?";
            using (var pstmt = DB.PrepareStatement(sql, new object?[] { GetID() }, Get_TrxName()))
            {
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    AdCats[i] = rs.GetInt32(0);
                    i++;
                }
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, sql, ex);
        }

        if (AdCats is not null && AdCats.Length > 0)
        {
            var returnAds = new MAd?[AdCats.Length];
            for (var i = 0; i < AdCats.Length; i++)
            {
                returnAds[i] = MAd.GetNext(GetCtx(), AdCats[i],
                    Get_TrxName());
            }

            return returnAds;
        }
        else
        {
            return null;
        }
    }	//	getAds
} //	MTemplate
