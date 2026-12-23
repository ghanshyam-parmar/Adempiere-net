using Adempiere.Core.Domains.Models;
using Compiere.Cm;
using Compiere.Model.Core;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Deploy Web Project.
/// Line-for-line port of <c>org.compiere.cm.WebProjectDeploy</c> (195 Java lines), Java package
/// <c>org.compiere.cm</c> → C# namespace <see cref="Compiere.Model"/> (namespace assigned by this batch; the port's
/// package mapping would be <c>Compiere.Cm</c>, which is where the helper <see cref="CacheHandler"/> lives).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Compiere.Model</c> files of the same batch; the namespace (not the folder) follows the Java
/// package.</para>
/// <para><b>Ported members</b> (Java line ranges): the three fields (45-52), <c>prepare</c> (58-71), <c>doIt</c> (78-147)
/// and <c>copyStage</c> (155-193).</para>
/// <para><b>Base class</b>: Java extends <c>SvrProcess</c>, which is ported: <c>prepare()</c> →
/// <see cref="SvrProcess.Prepare"/>, <c>doIt()</c> → <see cref="SvrProcess.DoIt"/> (returns <see cref="string"/>?), the
/// inherited <c>getCtx()</c>/<c>get_TrxName()</c>/<c>getParameter()</c>/<c>addLog(...)</c> and the inherited
/// <c>protected CLogger log</c> keep their Java semantics (<c>log.log(Level.SEVERE, ...)</c> →
/// <c>log.Log(LogLevel.Severe, ...)</c>). Java's <c>doIt() throws Exception</c> has no C# counterpart (no checked
/// exceptions).</para>
/// <para><b>Java → C# substitutions</b>: <c>java.util.HashMap&lt;Integer, MCStage&gt;</c> →
/// <see cref="Dictionary{TKey,TValue}"/> of <see cref="int"/>/<see cref="MCStage"/>; <c>java.util.ArrayList&lt;Integer&gt;</c>
/// → <see cref="List{T}"/> of <see cref="int"/>; <c>m_map.get(id)</c> → <see cref="Dictionary{TKey,TValue}.TryGetValue"/>
/// (the Java null result becomes <see langword="null"/>, so the Java <c>stage == null</c> test is kept verbatim);
/// <c>List.contains</c> → <see cref="List{T}.Contains"/>; <c>MTree_NodeCMS.getTree</c>/<c>MTree_NodeCMC.getTree</c> →
/// <see cref="MTree_NodeCMS.GetTree"/>/<see cref="MTree_NodeCMC.GetTree"/> (same arrays); <c>MContainer.copy</c> →
/// <see cref="MContainer.Copy"/>; <c>container.delete(true)</c> → <see cref="PO.Delete(bool)"/>;
/// <c>stage.save(trxName)</c> → <see cref="PO.Save(string?)"/>; <c>stage.saveEx()</c> → <see cref="PO.SaveEx()"/>;
/// <c>addLog(0,null,null,msg)</c> → <see cref="SvrProcess.AddLog(int,DateTime?,decimal?,string?)"/>; the generated
/// getters <c>getCM_CStage_ID</c>/<c>getCM_Container_ID</c>/<c>getName</c>/<c>get_ID</c>/<c>getAD_TreeCMS_ID</c>/
/// <c>getAD_TreeCMC_ID</c> are the generated <c>CM_CStage_ID</c>/<c>CM_Container_ID</c>/<c>Name</c>/<c>GetID</c>/
/// <c>AD_TreeCMS_ID</c>/<c>AD_TreeCMC_ID</c> properties; <c>getCtx().getProperty("java.naming.provider.url")</c> → a
/// context-dictionary lookup (the same substitution the ported <c>MTemplate</c> uses, including its
/// <c>?? string.Empty</c> because the ported <see cref="CacheHandler"/> constructor parameter is non-nullable).
/// </para>
/// <para><b>Java source defect preserved as intent (<c>copyStage</c>)</b>: the Java inner loop reads
/// <c>MTree_NodeCMC nodeCMC = nodesCMS[c];</c> while indexing the CMC array with <c>c</c> — an element-type error that
/// cannot compile in either language. The port indexes <c>nodesCMC[c]</c> (the array whose length guards the loop), which
/// is the only compilable form of the same lookup.</para>
/// <para><b>Documented substitutions in <c>copyStage</c>:</b></para>
/// <list type="bullet">
/// <item><c>MTreeNode.getChildAt(i)</c> has no port counterpart: the ported <see cref="MTreeNode"/> exposes
/// <see cref="MTreeNode.PreorderEnumeration"/> and <see cref="MTreeNode.GetChildCount"/> but no direct-children
/// indexer. <see cref="DirectChildren"/> reproduces the direct children by keeping exactly the pre-order nodes one level
/// below the node (the same helper the ported <c>SynchronizeEntityType</c> documents), and the index loop becomes a
/// <c>foreach</c> over that sequence — so the Java <c>int size = node.getChildCount()</c> loop bound has no port
/// counterpart.</item>
/// <item><c>stage.isActive()</c>/<c>stage.isModified()</c> → the generated Y/N text columns compared to <c>"Y"</c>;
/// <c>stage.setIsModified(false)</c> writes the getter-only generated column through
/// <see cref="PO.Set_ValueOfColumn"/> as <c>"N"</c> (house rule for getter-only columns).</item>
/// <item><c>nodeCMC.setParent_ID(...)</c> → <see cref="MTree_NodeCMC.SetParent_ID"/>: Java's <c>MTree_NodeCMC</c>
/// overrides the generated setter so that a parent id of 0 is allowed (the override is the ported helper);
/// <c>nodeCMC.setSeqNo(...)</c> is the generated <c>SeqNo</c> property.</item>
/// <item>The ported <see cref="MContainer.Copy"/> returns a non-nullable container, so Java's
/// <c>if (cc != null) { addLog; m_idList.add(ID); }</c> guard is dropped and its body is emitted unconditionally (the
/// Java null path is the <c>MContainer.copy</c> failure branch, which the ported method does not have). The repeated
/// <c>stage != null</c> half of Java's <c>if (stage != null &amp;&amp; stage.isModified())</c> is likewise folded into the
/// preceding null test, which already <c>continue</c>s for a missing stage.</item>
/// <item><c>path + stage.getRelativeURL() + "/"</c> repeats upstream's <c>"null"</c> text for a null relative URL
/// (<c>?? "null"</c>) — the same normalization the ported <c>MContainer.SetStage</c> applies; the column is required, so
/// the branch does not trigger in practice.</item>
/// <item><c>if (para[i].getParameter() == null) ; else if (...) ...</c> is restructured to
/// <c>if (para[i].GetParameter() is null) { continue; }</c> followed by <c>if/else</c>: the house rules forbid the empty
/// <c>if (x) ; else</c> statement, and the control flow (skip the parameter, otherwise dispatch on its name) is
/// identical.</item>
/// </list>
/// <para><b>Omitted Java members</b>: none.</para>
/// </remarks>
public class WebProjectDeploy : SvrProcess
{
    /// <summary>WebProject (Java <c>p_CM_WebProject_ID</c>).</summary>
    private int p_CM_WebProject_ID = 0;

    /// <summary>Project (Java <c>m_project</c>).</summary>
    private MWebProject? m_project;

    /// <summary>Stage Hash Map (Java <c>HashMap&lt;Integer, MCStage&gt; m_map</c>).</summary>
    private readonly Dictionary<int, MCStage> m_map = new();

    /// <summary>List of IDs (Java <c>ArrayList&lt;Integer&gt; m_idList</c>).</summary>
    private readonly List<int> m_idList = new();

    /// <summary>Prepare - e.g., get Parameters (Java <c>prepare</c>).</summary>
    protected override void Prepare()
    {
        ProcessInfoParameter[] para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Java skips a parameter without a value (its empty if body).
                continue;
            }

            if ("CM_WebProject_ID".Equals(name))
            {
                p_CM_WebProject_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    } //	prepare

    /// <summary>Process (Java <c>doIt</c>).</summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        //	Java: getCtx().getProperty("java.naming.provider.url") — context dictionary lookup (null when absent).
        var providerUrl = GetCtx().TryGetValue("java.naming.provider.url", out var providerUrlValue)
            ? providerUrlValue?.ToString()
            : null;
        var thisHandler = new CacheHandler(
            CacheHandler.ConvertJNPURLToCacheURL(providerUrl) ?? string.Empty,
            log, GetCtx(), Get_TrxName());

        log.Info("CM_WebProject_ID=" + p_CM_WebProject_ID);
        m_project = new MWebProject(GetCtx(), p_CM_WebProject_ID, Get_TrxName());
        if (m_project.GetID() != p_CM_WebProject_ID)
        {
            throw new AdempiereUserError("@NotFound@ @CM_WebProject_ID@ " + p_CM_WebProject_ID);
        }

        //	Deploy Media
        MMedia[] media = MMedia.GetMedia(m_project);
        MMediaServer[] mserver = MMediaServer.GetMediaServer(m_project);
        for (var i = 0; i < mserver.Length; i++)
        {
            mserver[i].Deploy(media);
        }

        //	Stage
        MCStage[] stages = MCStage.GetStages(m_project);
        for (var i = 0; i < stages.Length; i++)
        {
            m_map[stages[i].CM_CStage_ID] = stages[i];
        }

        //	Copy Stage Tree
        var treeS = new MTree(GetCtx(), m_project.AD_TreeCMS_ID, false, Get_TrxName());
        MTreeNode root = treeS.GetRoot()!;
        CopyStage(root, "/");

        //	Delete Inactive Containers
        MContainer[] containers = MContainer.GetContainers(m_project);
        for (var i = 0; i < containers.Length; i++)
        {
            var container = containers[i];
            if (!m_idList.Contains(container.CM_Container_ID))
            {
                var name = container.Name;
                if (container.Delete(true))
                {
                    log.Fine("Deleted: " + name);
                }
                else //	e.g. was referenced
                {
                    log.Warning("Failed Delete: " + name);
                    AddLog(0, null, null, "@Error@ @Delete@: " + name);
                }
            }

            // Remove Container from cache
            thisHandler.CleanContainer(container.GetID());
        } //	Delete Inactive

        //	Sync Stage & Container Tree
        MTree_NodeCMS[] nodesCMS = MTree_NodeCMS.GetTree(GetCtx(), m_project.AD_TreeCMS_ID, Get_TrxName());
        MTree_NodeCMC[] nodesCMC = MTree_NodeCMC.GetTree(GetCtx(), m_project.AD_TreeCMC_ID, Get_TrxName());
        for (var s = 0; s < nodesCMS.Length; s++)
        {
            MTree_NodeCMS nodeCMS = nodesCMS[s];
            var nodeId = nodeCMS.Node_ID;
            for (var c = 0; c < nodesCMC.Length; c++)
            {
                MTree_NodeCMC nodeCMC = nodesCMC[c];
                if (nodeCMC.Node_ID == nodeId)
                {
                    //if (nodeCMS.getParent_ID()!=0) 
                    nodeCMC.SetParent_ID(nodeCMS.Parent_ID);
                    nodeCMC.SeqNo = nodeCMS.SeqNo;
                    nodeCMC.SaveEx();
                    break;
                }
            }
        } //	for all stage nodes

        // Clean ContainerTree Cache
        thisHandler.CleanContainerTree(p_CM_WebProject_ID);

        return "@Copied@ @CM_Container_ID@ #" + m_idList.Count;
    } //	doIt

    /// <summary>Copy Stage (Java <c>copyStage</c>).</summary>
    /// <param name="node">node.</param>
    /// <param name="path">path.</param>
    private void CopyStage(MTreeNode node, string path)
    {
        //	Java: getCtx().getProperty("java.naming.provider.url") — context dictionary lookup (null when absent).
        var providerUrl = GetCtx().TryGetValue("java.naming.provider.url", out var providerUrlValue)
            ? providerUrlValue?.ToString()
            : null;
        var thisHandler = new CacheHandler(
            CacheHandler.ConvertJNPURLToCacheURL(providerUrl) ?? string.Empty,
            log, GetCtx(), Get_TrxName());
        var id = node.GetNode_ID();
        m_map.TryGetValue(id, out var stage);
        //
        foreach (MTreeNode child in DirectChildren(node))
        {
            id = child.GetNode_ID();
            m_map.TryGetValue(id, out stage);
            if (stage is null)
            {
                log.Warning("Not Found ID=" + id);
                continue;
            }

            if (stage.IsActive != "Y")
            {
                continue;
            }

            //
            //	Java repeats "stage != null" here; the null test above already skipped a null stage, so only the
            //	IsModified half of the Java condition remains.
            if (stage.IsModified == "Y")
            {
                MContainer cc = MContainer.Copy(m_project!, stage, path);
                //	Java's "if (cc != null)" guard is dropped: the ported MContainer.Copy never returns null (its
                //	Java null path has no counterpart), so the body is unconditional.
                AddLog(0, null, null, "@Copied@: " + cc.Name);
                m_idList.Add(id);

                // Remove Container from cache
                thisHandler.CleanContainer(cc.GetID());
                // Reset Modified flag...
                stage.Set_ValueOfColumn(X_CM_CStage.COLUMNNAME_IsModified, "N");
                stage.Save(stage.Get_TrxName());
            }

            if (child.IsSummary())
            {
                CopyStage(child, path + (stage.RelativeURL ?? "null") + "/");
            }
        }
    } //	copyStage

    /// <summary>Java's <c>MTreeNode.getChildAt(i)</c>: the direct children of a tree node, in tree order.</summary>
    /// <param name="node">parent node.</param>
    /// <returns>the direct children.</returns>
    private static IEnumerable<MTreeNode> DirectChildren(MTreeNode node)
    {
        var childLevel = node.GetLevel() + 1;
        foreach (var child in node.PreorderEnumeration())
        {
            if (child.GetLevel() == childLevel)
            {
                yield return child;
            }
        }
    }
} //	WebProjectDeploy
