using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Cm;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Container Model (web-project content container).
/// Port of <c>org.compiere.model.MContainer</c> (544 lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>List.toArray</c> -&gt; collection expression spread; <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>.</description></item>
/// <item><description>The Java <c>I_CM_Container</c>/<c>I_CM_CStageTTable</c>/<c>I_CM_ContainerTTable</c> table-name and
/// column constants are not emitted by the C# generator; the generated <c>X_*</c> <c>Table_Name</c>/
/// <c>COLUMNNAME_*</c> constants are used instead (same values). <c>X_CM_*</c>'s static
/// <c>getAllIDs</c> is not generated either, so <see cref="PO.GetAllIDs(string, string?, string?)"/> is used — it
/// builds the same <c>SELECT &lt;table&gt;_ID FROM &lt;table&gt; WHERE ...</c> statement.</description></item>
/// <item><description>The generated <c>X_CM_Container</c> exposes <c>AD_Client_ID</c>, <c>AD_Org_ID</c>,
/// <c>CM_Container_ID</c> and <c>IsSummary</c> as getter-only properties, so Java's generated setters are written
/// through the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (client/organization/container id) and the
/// protected <see cref="PO.Set_ValueNoCheck(string, object?)"/> on this instance (<c>IsSummary</c>).</description></item>
/// <item><description><c>MContainerElement</c> is not ported: <c>getAllElements</c> returns the generated
/// <see cref="X_CM_Container_Element"/> rows of the same table (same where clause as Java) and
/// <c>beforeDelete</c> deletes them with the generated row's <see cref="PO.Delete(bool)"/>.</description></item>
/// <item><description><c>PO.copyValues(stage, this)</c> is used as-is: the ported <c>CopyValues</c> copies by column
/// name for different classes, exactly the Java behaviour. <c>org.compiere.cm.CacheHandler</c> is ported
/// (<see cref="Compiere.Cm.CacheHandler"/>), including <c>convertJNPURLToCacheURL</c> and
/// <c>cleanContainerElement</c>.</description></item>
/// </list>
/// <para>Gaps (unported members and their reasons):</para>
/// <list type="bullet">
/// <item><description><c>saveNew_getID()</c> cannot be ported: it overrides the protected <see cref="PO"/>
/// hook, but the ported <c>SaveNew_GetID</c> is not virtual and <see cref="PO"/>'s save path assigns the table
/// sequence unconditionally, so a copied container receives a sequence id instead of the stage id. Java's behaviour is
/// documented here only; nothing else in the class depends on it. The Java <c>m_stage</c> field is omitted with it,
/// because <c>saveNew_getID</c> was its only reader; <c>setStage</c> keeps the stage as its parameter.</description></item>
/// <item><description><c>getTemplate()</c>: <c>MTemplate</c> is not on disk, so the cached template model is replaced by
/// a direct load of the generated <see cref="X_CM_Template"/> row when <c>CM_Template_ID &gt; 0</c>; Java's
/// <c>MTemplate.get</c> cache is therefore not used.</description></item>
/// <item><description><c>reIndex</c>'s loop over the container elements (<c>MContainerElement.reIndex(false)</c>) is
/// omitted because <c>MContainerElement</c> is not ported; the container's own eight indexed texts are re-indexed with
/// <see cref="MIndex.ReIndex"/> exactly as Java does. The null column values are passed as empty strings: Java passes
/// <see langword="null"/> and <c>MIndex.RunIndex</c> skips both.</description></item>
/// <item><description>The unused static <c>s_log</c> of the Java class is omitted (Java never uses its own logger; the
/// inherited logger is used instead, as Java does). <c>serialVersionUID</c> is omitted as well.</description></item>
/// </list>
/// </remarks>
public class MContainer : X_CM_Container
{
    /// <summary>Web project.</summary>
    private MWebProject? m_project;

    /// <summary>Template.</summary>
    private X_CM_Template? m_template;

    /// <summary>Gets the container by relative URL.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="relUrl">Relative URL.</param>
    /// <param name="cmWebProjectId">Web project.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Container or <see langword="null"/> if not found.</returns>
    public static MContainer? Get(IDictionary<string, object?> ctx, string? relUrl, int cmWebProjectId, string? trxName)
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1/trifon
        const string WhereClause = "(RelativeURL LIKE ? OR RelativeURL LIKE ?) AND CM_WebProject_ID=?";
        return new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(relUrl, (relUrl ?? "null") + "/", cmWebProjectId)
            .First<MContainer>();
    }

    /// <summary>Gets the container.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cmContainerId">Container id.</param>
    /// <param name="cmWebProjectId">Web project.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Container or <see langword="null"/> if not found.</returns>
    public static MContainer? Get(IDictionary<string, object?> ctx, int cmContainerId, int cmWebProjectId, string? trxName)
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1/trifon
        const string WhereClause = "CM_Container_ID=? AND CM_WebProject_ID=?";
        return new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(cmContainerId, cmWebProjectId)
            .First<MContainer>();
    }

    /// <summary>Copies a stage into a container.</summary>
    /// <param name="project">Web project.</param>
    /// <param name="stage">Stage to copy from.</param>
    /// <param name="path">Relative URL prefix.</param>
    /// <returns>The container.</returns>
    public static MContainer Copy(MWebProject project, MCStage stage, string path)
    {
        var cc = GetDirect(stage.GetCtx(), stage.CM_CStage_ID, stage.Get_TrxName());
        if (cc is null) // new
        {
            cc = new MContainer(stage.GetCtx(), 0, stage.Get_TrxName());
        }

        cc.SetStage(project, stage, path);
        cc.Save();
        if (stage.IsSummary != "Y")
        {
            cc.UpdateElements(project, stage, stage.Get_TrxName());
            cc.UpdateTTables(project, stage, stage.Get_TrxName());
        }

        return cc;
    } // copy

    /// <summary>Gets the container directly from the database (not cached).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cmContainerId">Container id.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Container or <see langword="null"/>.</returns>
    public static MContainer? GetDirect(IDictionary<string, object?> ctx, int cmContainerId, string? trxName)
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1/trifon
        const string WhereClause = "CM_Container_ID=?";
        return new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(cmContainerId)
            .First<MContainer>();
    } // getDirect

    /// <summary>Gets the containers of a web project.</summary>
    /// <param name="project">Project to use.</param>
    /// <returns>The containers.</returns>
    public static MContainer[] GetContainers(MWebProject project)
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1/trifon
        const string WhereClause = "CM_WebProject_ID=?";
        var list = new Query(project.GetCtx(), Table_Name, WhereClause, project.Get_TrxName())
            .SetParameters(project.CM_WebProject_ID)
            .SetOrderBy(COLUMNNAME_CM_Container_ID)
            .List<MContainer>();
        //
        return [.. list];
    } // getContainers

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cmContainerId">Container id.</param>
    /// <param name="trxName">Transaction.</param>
    public MContainer(IDictionary<string, object?> ctx, int cmContainerId, string? trxName = null)
        : base(ctx, cmContainerId, trxName)
    {
        if (cmContainerId == 0)
        {
            IsValid = "N";
            IsIndexed = "N";
            IsSecure = "N";
            Set_ValueNoCheck(COLUMNNAME_IsSummary, "N");
        }
    } // MContainer

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current reader row.</param>
    /// <param name="trxName">Transaction.</param>
    public MContainer(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } // MContainer

    /// <summary>Gets the web project.</summary>
    /// <returns>Web project.</returns>
    public MWebProject GetWebProject()
    {
        m_project ??= MWebProject.Get(GetCtx(), CM_WebProject_ID);
        return m_project;
    } // getWebProject

    /// <summary>Gets the template (loads it when needed).</summary>
    /// <returns>Template, or <see langword="null"/>.</returns>
    public X_CM_Template? GetTemplate()
    {
        if (CM_Template_ID > 0 && m_template is null)
        {
            m_template = new X_CM_Template(GetCtx(), CM_Template_ID, null);
        }

        return m_template;
    } // getTemplate

    /// <summary>Gets the AD_Tree_ID.</summary>
    /// <returns>Tree id.</returns>
    public int GetAD_Tree_ID()
    {
        return GetWebProject().AD_TreeCMC_ID;
    } // getAD_Tree_ID;

    /// <summary>Sets/copies the stage.</summary>
    /// <param name="project">Parent.</param>
    /// <param name="stage">Stage.</param>
    /// <param name="path">Path.</param>
    protected void SetStage(MWebProject project, MCStage stage, string path)
    {
        PO.CopyValues(stage, this);
        Set_ValueOfColumn(COLUMNNAME_AD_Client_ID, project.GetAD_Client_ID());
        Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, project.GetAD_Org_ID());
        IsActive = stage.IsActive == "Y" ? "Y" : "N";
        CM_ContainerLink_ID = stage.CM_CStageLink_ID;
        //
        RelativeURL = path + (stage.RelativeURL ?? "null");
        //
        if (global::Compiere.Util.Util.IsEmpty(Meta_Author))
        {
            Meta_Author = project.Meta_Author;
        }

        if (global::Compiere.Util.Util.IsEmpty(Meta_Content))
        {
            Meta_Content = project.Meta_Content;
        }

        if (global::Compiere.Util.Util.IsEmpty(Meta_Copyright))
        {
            Meta_Copyright = project.Meta_Copyright;
        }

        if (global::Compiere.Util.Util.IsEmpty(Meta_Publisher))
        {
            Meta_Publisher = project.Meta_Publisher;
        }

        if (global::Compiere.Util.Util.IsEmpty(Meta_RobotsTag))
        {
            Meta_RobotsTag = project.Meta_RobotsTag;
        }
    } // setStage

    /// <summary>Updates the container elements from the stage.</summary>
    /// <param name="project">Project.</param>
    /// <param name="stage">Stage.</param>
    /// <param name="trxName">Transaction.</param>
    protected void UpdateElements(MWebProject project, MCStage stage, string? trxName)
    {
        var jnpUrl = GetCtx().TryGetValue("java.naming.provider.url", out var contextValue)
            ? contextValue?.ToString()
            : null;
        var thisHandler = new CacheHandler(
            CacheHandler.ConvertJNPURLToCacheURL(jnpUrl) ?? "",
            Get_Logger(),
            GetCtx(),
            Get_TrxName());
        // First update the new ones...
        var tableKeys = PO.GetAllIDs(X_CM_CStage_Element.Table_Name, "CM_CStage_ID=" + stage.GetID(), trxName);
        if (tableKeys.Length > 0)
        {
            foreach (var tableKey in tableKeys)
            {
                var thisStageElement = new X_CM_CStage_Element(project.GetCtx(), tableKey, trxName);
                var thisContainerElementKeys = PO.GetAllIDs(X_CM_Container_Element.Table_Name,
                    "CM_Container_ID=" + stage.GetID() + " AND Name LIKE '"
                    + thisStageElement.Name + "'", trxName);
                X_CM_Container_Element thisContainerElement;
                if (thisContainerElementKeys.Length > 0)
                {
                    thisContainerElement = new X_CM_Container_Element(project.GetCtx(),
                        thisContainerElementKeys[0], trxName);
                }
                else
                {
                    thisContainerElement = new X_CM_Container_Element(project.GetCtx(), 0, trxName);
                }

                thisContainerElement.Set_ValueOfColumn(X_CM_Container_Element.COLUMNNAME_CM_Container_ID,
                    stage.GetID());
                var stageElement = new X_CM_CStage_Element(project.GetCtx(), tableKey, trxName);
                thisContainerElement.Name = stageElement.Name;
                thisContainerElement.Description = stageElement.Description;
                thisContainerElement.Help = stageElement.Help;
                thisContainerElement.IsActive = stageElement.IsActive == "Y" ? "Y" : "N";
                thisContainerElement.IsValid = stageElement.IsValid == "Y" ? "Y" : "N";
                var contentHtml = thisStageElement.ContentHTML;
                thisContainerElement.ContentHTML = contentHtml;
                // PO.copyValues(new X_CM_CStage_Element(project.getCtx(),tableKeys[i],trxName), thisContainerElement);
                thisContainerElement.Save(trxName);
                // Remove Container from cache
                thisHandler.CleanContainerElement(thisContainerElement.GetID());
            }
        }

        // Now we are checking the existing ones to delete the unneeded ones...
        tableKeys = PO.GetAllIDs(X_CM_Container_Element.Table_Name, "CM_Container_ID=" + stage.GetID(), trxName);
        if (tableKeys.Length > 0)
        {
            foreach (var tableKey in tableKeys)
            {
                var thisContainerElement = new X_CM_Container_Element(project.GetCtx(), tableKey, trxName);
                var thisCStageElementKeys = PO.GetAllIDs(X_CM_CStage_Element.Table_Name,
                    "CM_CStage_ID=" + stage.GetID() + " AND Name LIKE '"
                    + thisContainerElement.Name + "'", trxName);
                // If we cannot find a representative in the Stage we will delete from production
                if (thisCStageElementKeys.Length < 1)
                {
                    // First delete it from cache, then delete the record itself
                    thisHandler.CleanContainerElement(thisContainerElement.GetID());
                    thisContainerElement.Delete(true);
                }
            }
        }
    }

    /// <summary>Updates the container template tables from the stage.</summary>
    /// <param name="project">Project.</param>
    /// <param name="stage">Stage.</param>
    /// <param name="trxName">Transaction.</param>
    protected void UpdateTTables(MWebProject project, MCStage stage, string? trxName)
    {
        var tableKeys = PO.GetAllIDs(X_CM_CStageTTable.Table_Name, "CM_CStage_ID=" + stage.GetID(), trxName);
        if (tableKeys.Length > 0)
        {
            foreach (var tableKey in tableKeys)
            {
                var thisStageTTable = new X_CM_CStageTTable(project.GetCtx(), tableKey, trxName);
                var thisContainerTTableKeys = PO.GetAllIDs(X_CM_ContainerTTable.Table_Name,
                    "CM_Container_ID=" + stage.GetID() + " AND CM_TemplateTable_ID="
                    + thisStageTTable.CM_TemplateTable_ID, trxName);
                X_CM_ContainerTTable thisContainerTTable;
                if (thisContainerTTableKeys.Length > 0)
                {
                    thisContainerTTable = new X_CM_ContainerTTable(project.GetCtx(),
                        thisContainerTTableKeys[0], trxName);
                }
                else
                {
                    thisContainerTTable = new X_CM_ContainerTTable(project.GetCtx(), 0, trxName);
                }

                thisContainerTTable.Set_ValueOfColumn(X_CM_ContainerTTable.COLUMNNAME_CM_Container_ID, stage.GetID());
                PO.CopyValues(new X_CM_CStageTTable(project.GetCtx(), tableKey, trxName), thisContainerTTable);
                thisContainerTTable.Save(trxName);
            }
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MContainer[").Append(GetID())
            .Append('-').Append(Name).Append(']');
        return sb.ToString();
    } // toString

    /// <summary>After save: insert and create the tree node.</summary>
    /// <param name="newRecord">Insert.</param>
    /// <param name="success">Save success.</param>
    /// <returns>True if saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        if (newRecord)
        {
            var sb = new StringBuilder("INSERT INTO AD_TreeNodeCMC ")
                .Append("(AD_Client_ID,AD_Org_ID, IsActive,Created,CreatedBy,Updated,UpdatedBy, ")
                .Append("AD_Tree_ID, Node_ID, Parent_ID, SeqNo) VALUES (")
                .Append(GetAD_Client_ID()).Append(",0, 'Y', SysDate, 0, SysDate, 0,")
                .Append(GetAD_Tree_ID()).Append(',').Append(GetID())
                .Append(", 0, 999)");
            var no = DB.ExecuteUpdate(sb.ToString(), parameters: null, Get_TrxName());
            if (no > 0)
            {
                Get_Logger().Fine("#" + no + " - TreeType=CMC");
            }
            else
            {
                Get_Logger().Warning("#" + no + " - TreeType=CMC");
            }

            return no > 0;
        }

        return success;
    } // afterSave

    /// <summary>Gets all container elements.</summary>
    /// <returns>The elements, or <see langword="null"/> when there are none.</returns>
    protected X_CM_Container_Element[]? GetAllElements()
    {
        var elements = PO.GetAllIDs(X_CM_Container_Element.Table_Name, "CM_Container_ID=" + GetID(), Get_TrxName());
        if (elements.Length > 0)
        {
            var containerElements = new X_CM_Container_Element[elements.Length];
            for (var i = 0; i < elements.Length; i++)
            {
                containerElements[i] = new X_CM_Container_Element(GetCtx(), elements[i], Get_TrxName());
            }

            return containerElements;
        }

        return null;
    }

    /// <summary>Before delete: clean the index, the elements and the tree node.</summary>
    /// <returns>Whether the record can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        // Clean own index
        MIndex.CleanUp(Get_TrxName(), GetAD_Client_ID(), Get_Table_ID(), GetID());
        // Clean ElementIndex
        var theseElements = GetAllElements();
        if (theseElements is not null)
        {
            foreach (var element in theseElements)
            {
                element.Delete(false);
            }
        }

        //
        var sb = new StringBuilder("DELETE FROM AD_TreeNodeCMC ")
            .Append(" WHERE Node_ID=").Append(GetID()).Append(" AND AD_Tree_ID=").Append(GetAD_Tree_ID());
        var no = DB.ExecuteUpdate(sb.ToString(), parameters: null, Get_TrxName());
        if (no > 0)
        {
            Get_Logger().Fine("#" + no + " - TreeType=CMC");
        }
        else
        {
            Get_Logger().Warning("#" + no + " - TreeType=CMC");
        }

        return no > 0;
    }

    /// <summary>After delete: remove the tree node.</summary>
    /// <param name="success">Delete success.</param>
    /// <returns>Deleted.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        //
        var sb = new StringBuilder("DELETE FROM AD_TreeNodeCMC ")
            .Append(" WHERE Node_ID=").Append(Get_IDOld()).Append(" AND AD_Tree_ID=").Append(GetAD_Tree_ID());
        var no = DB.ExecuteUpdate(sb.ToString(), parameters: null, Get_TrxName());
        // If 0 than there is nothing to delete which is okay.
        if (no > 0)
        {
            Get_Logger().Fine("#" + no + " - TreeType=CMC");
        }
        else
        {
            Get_Logger().Warning("#" + no + " - TreeType=CMC");
        }

        return true;
    } // afterDelete

    /// <summary>Re-indexes the container.</summary>
    /// <param name="newRecord">New record.</param>
    public void ReIndex(bool newRecord)
    {
        var toBeIndexed = new string[8];
        toBeIndexed[0] = ToIndexText(Name);
        toBeIndexed[1] = ToIndexText(Description);
        toBeIndexed[2] = ToIndexText(RelativeURL);
        toBeIndexed[3] = ToIndexText(Meta_Author);
        toBeIndexed[4] = ToIndexText(Meta_Copyright);
        toBeIndexed[5] = ToIndexText(Meta_Description);
        toBeIndexed[6] = ToIndexText(Meta_Keywords);
        toBeIndexed[7] = ToIndexText(Meta_Publisher);
        MIndex.ReIndex(newRecord, toBeIndexed, GetCtx(), GetAD_Client_ID(), Get_Table_ID(), GetID(),
            CM_WebProject_ID, Updated);
        //	Java also re-indexes every container element (MContainerElement.reIndex); MContainerElement is not ported.
    } // reIndex

    /// <summary>Returns the value used for indexing: Java passes the (possibly null) column value and
    /// <see cref="MIndex.RunIndex"/> skips both <see langword="null"/> and empty text.</summary>
    /// <param name="value">Column value.</param>
    /// <returns>The index text.</returns>
    private static string ToIndexText(string? value) => value ?? string.Empty;
} // MContainer
