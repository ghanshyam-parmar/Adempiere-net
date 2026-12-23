using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Model.Process;

namespace Adempiere.Process;

/// <summary>
/// Generated Process for (Synchronize Entity Type).
/// Port of <c>org.adempiere.process.SynchronizeEntityType</c> (160 Java lines), the concrete process of the already
/// ported generated abstract <see cref="SynchronizeEntityTypeAbstract"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into the compile-isolated staging folder <c>Adempiere\Process\Staging</c>, which is
/// excluded from <c>ADempiere.Core.csproj</c> compilation until integration.</para>
/// <para><b>Companion</b>: <see cref="SynchronizeEntityTypeAbstract"/> is already ported, so this file completes the
/// Java pair: the same <c>prepare()</c> delegation and the same <c>getMenuId()</c>/<c>getEntityTypeId()</c> parameter
/// reads.</para>
/// <para><b>Language mappings</b>: <c>Optional.ofNullable(x).ifPresent(this::m)</c> → a <see langword="null"/> test that
/// then calls the same method (a pure absence marker, no behaviour change); <c>Arrays.asList(array).forEach(...)</c> →
/// <c>foreach</c> over the same array; Java's generated <c>getEntityType()</c>/<c>setEntityType()</c> of
/// <c>AD_Menu</c>, <c>AD_Window</c>, <c>AD_Tab</c>, <c>AD_Field</c>, <c>AD_Form</c>, <c>AD_Process</c>,
/// <c>AD_Process_Para</c>, <c>AD_Wf_Node</c>, <c>AD_Wf_NodeNext</c>, <c>AD_Browse_Field</c> and <c>AD_Workflow</c> are
/// the generated <c>EntityType</c> property reads/writes; <c>isSummary()</c> of the generated <c>AD_Menu</c> is the
/// port's <c>IsSummary</c> string column compared to <c>"Y"</c> (house Y/N rule); <c>saveEx()</c> →
/// <see cref="PO.SaveEx()"/>.</para>
/// <para><b>Substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>treeMenu.getRoot()</c> is <see cref="MTree.GetRoot"/>, which returns <see cref="MTreeNode"/>? in the port, so
/// the Optional becomes a null test.</item>
/// <item><c>MTreeNode.children()</c> has no counterpart: the ported <see cref="MTreeNode"/> exposes
/// <see cref="MTreeNode.PreorderEnumeration"/> and <see cref="MTreeNode.GetChildCount"/> but no direct-children
/// enumerator. <see cref="DirectChildren"/> reproduces <c>children()</c> by keeping exactly the pre-order nodes one level
/// below the item, which is the same direct-children set.</item>
/// <item><c>MWindow.getTabs(...)</c> returns the generated <c>X_AD_Tab</c> rows in the port (Java returns
/// <c>MTab[]</c>), and <c>X_AD_Tab</c> has no <c>getFields</c>. The tab row is loaded as
/// <see cref="MTab"/> by its <c>AD_Tab_ID</c> before <c>getFields()</c>, which reads the same record and then calls the
/// same method.</item>
/// <item><c>MMenu.getFromId</c> and <c>MWorkflow.get</c> return <see langword="null"/> when absent in the port; Java
/// dereferences <c>getRoot()</c>/<c>getFromId()</c> results only through the Optional (kept as the null test) and
/// dereferences the workflow unconditionally, so the workflow is taken with the null-forgiving operator at the same
/// failure point.</item>
/// <item><c>menu.getEntityType().equals(entityType.getEntityType())</c> → ordinal
/// <see cref="string.Equals(string?, string?, StringComparison)"/>, which treats <see langword="null"/> as unequal where
/// Java's <c>String.equals</c> would throw on a null receiver; the columns are mandatory in the dictionary, so the same
/// comparison is made for every non-null value.</item>
/// </list>
/// </remarks>
public class SynchronizeEntityType : SynchronizeEntityTypeAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <summary>
    /// Synchronizes the menu tree of the selected menu and entity type.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        var treeMenu = new MTree(GetCtx(), 10, false, Get_TrxName());
        var treeRoot = treeMenu.GetRoot();
        if (treeRoot is not null)
        {
            Synchronize(treeRoot);
        }

        return "@Ok@";
    }

    /// <summary>
    /// Synchronizes the tree root of the menu selected by the process parameters.
    /// </summary>
    /// <param name="treeRoot">Menu tree root.</param>
    private void Synchronize(MTreeNode treeRoot)
    {
        var menu = MMenu.GetFromId(GetCtx(), GetMenuId());
        var entityType = new MEntityType(GetCtx(), GetEntityTypeId(), Get_TrxName());
        if (menu is not null)
        {
            Synchronize(treeRoot, menu, entityType);
        }
    }

    /// <summary>
    /// Synchronizes the menu (and, when it is a summary, its child menus) to the entity type.
    /// </summary>
    /// <param name="treeRoot">Menu tree root.</param>
    /// <param name="menu">Menu to synchronize.</param>
    /// <param name="entityType">Target entity type.</param>
    private void Synchronize(MTreeNode treeRoot, MMenu menu, MEntityType entityType)
    {
        var treeItem = treeRoot.FindNode(menu.AD_Menu_ID);
        //Synchronize Menu Childs
        if (menu.IsSummary == "Y")
        {
            if (!string.Equals(menu.EntityType, entityType.EntityType, StringComparison.Ordinal))
            {
                menu.EntityType = entityType.EntityType;
                menu.SaveEx();
            }

            if (treeItem is not null)
            {
                foreach (var childNode in DirectChildren(treeItem))
                {
                    var childMenu = MMenu.GetFromId(GetCtx(), childNode.GetNode_ID());
                    if (childMenu is not null)
                    {
                        Synchronize(treeRoot, childMenu, entityType);
                    }
                }
            }
        }
        else
        {
            //Synchronize Window
            if (menu.AD_Window_ID > 0)
            {
                var window = MWindow.Get(GetCtx(), menu.AD_Window_ID);
                if (!string.Equals(window.EntityType, entityType.EntityType, StringComparison.Ordinal))
                {
                    window.EntityType = entityType.EntityType;
                    window.SaveEx();
                }

                //Synchronize Tabs
                foreach (var tabRow in window.GetTabs(true, Get_TrxName()))
                {
                    var tab = new MTab(GetCtx(), tabRow.AD_Tab_ID, Get_TrxName());
                    if (!string.Equals(tab.EntityType, entityType.EntityType, StringComparison.Ordinal))
                    {
                        tab.EntityType = entityType.EntityType;
                        tab.SaveEx();
                    }

                    //Synchronize Fields
                    foreach (var field in tab.GetFields(true, Get_TrxName()))
                    {
                        if (!string.Equals(field.EntityType, entityType.EntityType, StringComparison.Ordinal))
                        {
                            field.EntityType = entityType.EntityType;
                            field.SaveEx();
                        }
                    }
                }
            }

            if (menu.AD_Form_ID > 0)
            {
                //Synchronize From
                var form = new MForm(GetCtx(), menu.AD_Form_ID, Get_TrxName());
                if (!string.Equals(form.EntityType, entityType.EntityType, StringComparison.Ordinal))
                {
                    form.EntityType = entityType.EntityType;
                    form.SaveEx();
                }
            }

            //Synchronize Process
            if (menu.AD_Process_ID > 0)
            {
                var process = MProcess.Get(GetCtx(), menu.AD_Process_ID);
                if (!string.Equals(process.EntityType, entityType.EntityType, StringComparison.Ordinal))
                {
                    process.EntityType = entityType.EntityType;
                    process.SaveEx();
                }

                foreach (var processPara in process.GetParameters())
                {
                    if (!string.Equals(processPara.EntityType, entityType.EntityType, StringComparison.Ordinal))
                    {
                        processPara.EntityType = entityType.EntityType;
                        processPara.SaveEx();
                    }
                }
            }

            //Synchronize Browser
            if (menu.AD_Browse_ID > 0)
            {
                var browse = MBrowse.get(GetCtx(), menu.AD_Browse_ID);
                if (!string.Equals(browse.EntityType, entityType.EntityType, StringComparison.Ordinal))
                {
                    browse.EntityType = entityType.EntityType;
                    browse.SaveEx();
                }

                foreach (var field in browse.getFields())
                {
                    if (!string.Equals(field.EntityType, entityType.EntityType, StringComparison.Ordinal))
                    {
                        field.EntityType = entityType.EntityType;
                        field.SaveEx();
                    }
                }
            }

            //Synchronize Workflow
            if (menu.AD_Workflow_ID > 0)
            {
                var workflow = MWorkflow.Get(GetCtx(), menu.AD_Workflow_ID)!;
                if (!string.Equals(workflow.EntityType, entityType.EntityType, StringComparison.Ordinal))
                {
                    workflow.EntityType = entityType.EntityType;
                    workflow.SaveEx();
                }

                //Synchronize Node
                foreach (var node in workflow.GetNodes(true, GetAD_Client_ID()))
                {
                    if (!string.Equals(node.EntityType, entityType.EntityType, StringComparison.Ordinal))
                    {
                        node.EntityType = entityType.EntityType;
                        node.SaveEx();
                    }

                    //Synchronize Transition
                    foreach (var next in node.GetTransitions(GetAD_Client_ID()))
                    {
                        if (!string.Equals(next.EntityType, entityType.EntityType, StringComparison.Ordinal))
                        {
                            next.EntityType = entityType.EntityType;
                            next.SaveEx();
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Java's <c>MTreeNode.children()</c>: the direct children of the node.
    /// </summary>
    /// <param name="treeItem">Parent node.</param>
    /// <returns>The direct children, in tree order.</returns>
    private static IEnumerable<MTreeNode> DirectChildren(MTreeNode treeItem)
    {
        var childLevel = treeItem.GetLevel() + 1;
        foreach (var node in treeItem.PreorderEnumeration())
        {
            if (node.GetLevel() == childLevel)
            {
                yield return node;
            }
        }
    }
}
