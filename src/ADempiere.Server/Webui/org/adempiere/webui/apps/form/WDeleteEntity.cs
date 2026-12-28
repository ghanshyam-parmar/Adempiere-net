using Adempiere.Core.Domains.Models;
using Compiere.Apps.Forms;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.@event;
using org.adempiere.webui.desktop;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using LogLevel = Compiere.Util.LogLevel;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WDeleteEntity</c> (Java 394 lines): the "Delete Entities" form. It extends
/// the ported <see cref="DeleteEntityControler"/> (clients/tables/clean-definition combos, child-graph loading, dry-run
/// delete) and adds the web UI: a parameter grid (client, is-table-based and dry-run checkboxes, table/definition
/// pickers, refresh button), a tree of the entities to delete with their mandatory-link children, the confirm panel
/// (OK/Cancel) and the event handling (checkbox toggles the pickers, Refresh reloads values/view after the client check,
/// OK pushes the root items on the delete stack, deletes, reports the count and reloads the view, Cancel closes the
/// active window).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>DeleteEntityControler</c> (Java <c>org.compiere.apps.form</c>) → the ported
/// <see cref="DeleteEntityControler"/> (now in the Core project, same namespace <c>Compiere.Apps.Forms</c>), with its
/// PascalCase method names (<see cref="DeleteEntityControler.LoadChilds"/>,
/// <see cref="DeleteEntityControler.GetClients"/>, <see cref="DeleteEntityControler.SetClientId"/>, ...).</item>
/// <item>ZK <c>Tree</c>/<c>Treecols</c>/<c>Treecol</c>/<c>Treechildren</c>/<c>Treeitem</c>/<c>Treerow</c>/
/// <c>Treecell</c> → the ported component stand-ins (<see cref="Component.Tree"/>, <see cref="Component.Treechildren"/>,
/// <see cref="Component.Treecols"/>, <see cref="Component.Treecol"/>, <see cref="Component.Treeitem"/>,
/// <see cref="Component.Treerow"/>, <see cref="Component.Treecell"/>); <c>Grid</c>/<c>Rows</c>/<c>Row</c>/
/// <c>Combobox</c>/<c>Checkbox</c>/<c>Hbox</c>/<c>North</c>/<c>Center</c>/<c>South</c>/<c>Panel</c>/<c>ConfirmPanel</c>
/// are the ported components.</item>
/// <item><c>new ConfirmPanel(false, false, false, false, false, false, false)</c> (7 booleans in Java) → the ported
/// six-boolean constructor with all flags false (the ported ConfirmPanel has no seventh "with OK" flag; OK is always
/// added), and the Refresh button is created on that panel.</item>
/// <item><c>Msg.getElement(Env.getCtx(), ...)</c> → <see cref="Msg.GetElement(IDictionary{string,object?}, string)"/>;
/// <c>Msg.getMsg</c> → <see cref="Msg.GetMsg(IDictionary{string,object?}, string)"/>;
/// <c>DeleteEntitiesModel.isMandatoryLink()</c> → <see cref="DeleteEntitiesModel.IsMandatoryLink"/>.</item>
/// <item><c>event.getTarget()</c> → the <see cref="ZkEvent"/> target (or raw target component / button id string);
/// button ids come from <see cref="Component.Button.getId"/> and the checkbox is compared by identity.</item>
/// <item><b>Java source defects in this deprecated form:</b> the anonymous <c>CustomForm.setProcessInfo</c> references
/// <c>p_WindowNo</c> and <c>validTable(...)</c>, neither of which is declared by <c>WDeleteEntity</c> or the Java
/// <c>DeleteEntityControler</c> in this tree (the form does not compile as-is). The port adds the
/// <c>p_WindowNo</c> field and omits the undefined <c>validTable</c> call (documented on the nested
/// <see cref="DeleteEntityForm"/>).</item>
/// <item><c>form.getWindowNo()</c> → the ported <see cref="ADForm.getWindowNo"/> of the nested
/// <see cref="CustomForm"/>; <c>setProcessInfo(ProcessInfo)</c> is delegated to it as in Java.</item>
/// <item><c>valueChange(ValueChangeEvent)</c> → the ported <see cref="ValueChangeListener"/> from
/// <c>org.adempiere.webui.@event</c>.</item>
/// </list>
/// </remarks>
public class WDeleteEntity : DeleteEntityControler, IFormController, ValueChangeListener
{
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WDeleteEntity));

    private readonly CustomForm form;

    /// <summary>Window number (Java <c>p_WindowNo</c>; referenced by the anonymous form's setProcessInfo).</summary>
    private int p_WindowNo;

    private readonly Component.Borderlayout mainLayout = new();

    private readonly Component.Panel parameterPanel = new();

    private readonly Component.Panel centerPanel = new();

    private readonly Component.Panel southPanel = new();

    private readonly Component.Grid centerLayout = Component.GridFactory.newGridLayout();

    private readonly Component.Grid parameterLayout = Component.GridFactory.newGridLayout();

    private readonly Component.Grid southLayout = Component.GridFactory.newGridLayout();

    private readonly Component.ConfirmPanel confirmPanel = new(true);

    private readonly Component.Label clientLabel = new();

    private readonly Component.Label tableLabel = new();

    private readonly Component.Label definitionLabel = new();

    private Component.Combobox? tablePick = null;

    private Component.Combobox? definitionPick = null;

    private Component.Combobox? clientPick = null;

    private Component.Button? bRefresh;

    /// <summary>The tree (Java <c>public Tree tree</c>).</summary>
    public Component.Tree tree = new();

    /// <summary>The tree columns (Java <c>public Treecols treeCols</c>).</summary>
    public Component.Treecols treeCols = new();

    /// <summary>The first tree column (Java <c>public Treecol treeCol</c>).</summary>
    public Component.Treecol treeCol = new();

    /// <summary>The second tree column (Java <c>public Treecol treeCol2</c>).</summary>
    public Component.Treecol treeCol2 = new();

    /// <summary>The dry-run checkbox (Java <c>public Checkbox dryRun</c>).</summary>
    public Component.Checkbox? dryRun;

    /// <summary>The is-table-based checkbox (Java <c>public Checkbox isTableBased</c>).</summary>
    public Component.Checkbox? isTableBased;

    /// <summary>The tree row (Java <c>public Treerow treeRow</c>).</summary>
    public Component.Treerow? treeRow;

    /// <summary>The tree cell (Java <c>public Treecell treeCell</c>).</summary>
    public Component.Treecell? treeCell;

    /// <summary>Selected tree items (Java <c>Set&lt;Treeitem&gt; setOfItemSelected</c>; unused in Java).</summary>
    public HashSet<Component.Treeitem>? setOfItemSelected = null;

    private readonly List<Component.Treeitem> prevSelectedCol = [];

    /// <summary>Client label -> id map (Java <c>public HashMap&lt;String,Integer&gt; clientMap</c>).</summary>
    public Dictionary<string, int> clientMap = [];

    /// <summary>Java <c>WDeleteEntity()</c>: creates the form, sets IsSOTrx=Y in its window context and runs
    /// dynInit + zkInit (logging any failure).</summary>
    public WDeleteEntity()
    {
        form = new DeleteEntityForm(this);
        Env.SetContext(Env.GetCtx(), form.getWindowNo(), "IsSOTrx", "Y");  //  defaults to no
        try
        {
            dynInit();
            zkInit();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            log.Log(LogLevel.Severe, "", e);
        }
    }

    /// <summary>Java anonymous <c>CustomForm</c> subclass whose <c>setProcessInfo(ProcessInfo)</c> records the window
    /// number and runs dynInit + zkInit.</summary>
    private sealed class DeleteEntityForm : CustomForm
    {
        private readonly WDeleteEntity owner;

        public DeleteEntityForm(WDeleteEntity owner)
        {
            this.owner = owner;
        }

        /// <inheritdoc />
        public override void setProcessInfo(object? processInfo)
        {
            base.setProcessInfo(processInfo);
            owner.p_WindowNo = processInfo is ProcessInfo pi ? pi.GetWindowNo() : 0;
            try
            {
                //  Java: if (pi != null) { validTable(pi.getTable_ID(), pi.getRecord_ID()); }
                //  validTable is not declared by WDeleteEntity or the Java DeleteEntityControler in this tree (a
                //  compile gap of this deprecated form), so the call is omitted; the table/record context is not
                //  validated further.
                //  Java: if (!dynInit()) return;  - the Java dynInit() is declared void in this deprecated form
                //  (a compile gap), so the port calls it without a return-value check.
                owner.dynInit();
                owner.zkInit();
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, "", e);
            }
        }
    }

    /// <summary>Java <c>setProcessInfo(ProcessInfo pi)</c>: delegated to the container form (its setProcessInfo runs
    /// dynInit + zkInit).</summary>
    public void setProcessInfo(ProcessInfo pi) => form.setProcessInfo(pi);

    /// <summary>Java private <c>zkInit()</c>: builds the form layout (parameter grid with the client/isTableBased/
    /// dryRun row and the table/definition + refresh row; center panel with the tree and its two columns; south panel
    /// with the confirm panel), labels and listeners.</summary>
    private void zkInit()
    {
        //  Form Init()
        form.appendChild(mainLayout);
        mainLayout.setWidth("100%");
        mainLayout.setHeight("100%");
        clientLabel.setText(Msg.GetElement(Env.GetCtx(), "AD_Client_ID"));
        tableLabel.setText(Msg.GetElement(Env.GetCtx(), "AD_Table_ID"));
        definitionLabel.setText(Msg.GetElement(Env.GetCtx(), "AD_CleanDefinition_ID"));
        dryRun = new Component.Checkbox(Msg.GetMsg(Env.GetCtx(), "DryRun"));
        dryRun.setChecked(true);
        isTableBased = new Component.Checkbox(Msg.GetElement(Env.GetCtx(), "IsTableBased"));
        isTableBased.setChecked(true);
        //
        var panel = new Component.ConfirmPanel(false, false, false, false, false, false);
        bRefresh = panel.createButton(Component.ConfirmPanel.A_REFRESH);
        bRefresh.addActionListener(this);
        isTableBased.addEventListener("onCheck", this);
        //
        parameterPanel.appendChild(parameterLayout);
        var north = new Component.North();
        north.setStyle("border: none");
        mainLayout.appendChild(north);
        north.appendChild(parameterPanel);
        Component.Rows rows;
        Component.Row row;
        parameterLayout.setWidth("100%");
        rows = parameterLayout.newRows();
        row = rows.newRow();
        row.appendChild(clientLabel.rightAlign());
        row.appendChild(clientPick);
        row.appendChild(new Component.Hbox());
        row.appendChild(isTableBased);
        row.appendChild(new Component.Hbox());
        row.appendChild(dryRun);

        //  For Button
        row = rows.newRow();
        row.appendChild(tableLabel.rightAlign());
        row.appendChild(tablePick);
        row.appendChild(definitionLabel.rightAlign());
        row.appendChild(definitionPick);
        row.appendChild(new Component.Hbox());
        row.appendChild(bRefresh);
        //
        centerPanel.appendChild(centerLayout);
        centerLayout.setWidth("100%");
        var center = new Component.Center();
        mainLayout.appendChild(center);
        center.setStyle("border: none");
        center.appendChild(centerPanel);
        tree = new Component.Tree();
        treeCols = new Component.Treecols();
        treeCol = new Component.Treecol("");
        treeCol2 = new Component.Treecol();
        centerPanel.appendChild(tree);
        treeCols.appendChild(treeCol);
        treeCols.appendChild(treeCol2);
        tree.appendChild(treeCols);
        center.setFlex(true);
        center.setAutoscroll(true);

        var south = new Component.South();
        south.appendChild(southPanel);
        southPanel.appendChild(southLayout);
        southPanel.setWidth("100%");
        mainLayout.appendChild(south);
        var rows2 = southLayout.newRows();
        var south_row = rows2.newRow();
        south_row.appendChild(confirmPanel);
        confirmPanel.addActionListener(this);
    }

    /// <summary>Java <c>dynInit()</c>: creates the client/table/definition comboboxes, fills them from
    /// <c>getClients()</c>/<c>getTables()</c>/<c>getCleanDefinition()</c> (label = name, value = KeyNamePair), selects
    /// the first item of each and hides the definition label/picker.</summary>
    public void dynInit()
    {
        //  Client Pick
        clientPick = new Component.Combobox();
        tablePick = new Component.Combobox();
        definitionPick = new Component.Combobox();
        //  Load Clients
        foreach (var client in GetClients())
        {
            clientPick.appendItem(client.Name, client);
        }

        //
        clientPick.setSelectedIndex(0);
        //  Load Tables
        foreach (var tables in GetTables())
        {
            tablePick.appendItem(tables.Name, tables);
        }

        //
        tablePick.setSelectedIndex(0);
        //  Load Definitions
        foreach (var definition in GetCleanDefinition())
        {
            definitionPick.appendItem(definition.Name, definition);
        }

        //
        definitionPick.setSelectedIndex(0);
        //
        definitionLabel.setVisible(false);
        definitionPick.setVisible(false);
    }  //  dynInit

    /// <summary>Java private <c>createNodes(DeleteEntitiesModel currentNode, Treechildren root, boolean isParent)</c>:
    /// loads the children of the node into the treechildren (through <c>loadChilds</c>) and, for mandatory-link
    /// children, recursively appends a nested treechildren; aborts on a detected parent/child loop.</summary>
    private void createNodes(DeleteEntitiesModel currentNode, Component.Treechildren root, bool isParent)
    {
        //  Load from parent
        LoadChilds(currentNode, root, isParent);

        var collItemChild = root.getItems();
        //
        foreach (var node in collItemChild)
        {
            var rootOfNode = node.getParentItem();
            if (rootOfNode != null && rootOfNode.getParentItem() != null && rootOfNode.getParentItem()!.Equals(node))
            {
                log.Log(LogLevel.Warning, "Loop detected, escaping.");
                break;
            }
            else if (((DeleteEntitiesModel)node.getValue()!).IsMandatoryLink())
            {
                var itemTableData = (DeleteEntitiesModel)node.getValue()!;
                var nodeChild = new Component.Treechildren();
                createNodes(itemTableData, nodeChild, false);
                //
                if (nodeChild.getItemCount() != 0)
                {
                    node.appendChild(nodeChild);
                }
            }
        }
    }

    /// <summary>Java <c>onEvent(Event e)</c>: checkbox toggle switches the definition/table pickers; Cancel disposes;
    /// Refresh loads the values, requires a client (FDialog error otherwise) and reloads the view; OK loads the values,
    /// requires client + table, pushes the root tree items on the delete stack, deletes the selected nodes (FDialog
    /// error on failure), reports the deleted count (FDialog info) and reloads the view.</summary>
    public void onEvent(object? eventArg)
    {
        var zkEvent = eventArg as ZkEvent;
        var target = zkEvent?.getTarget() ?? eventArg;

        if (ReferenceEquals(target, isTableBased))
        {
            definitionPick!.setVisible(!isTableBased!.isChecked());
            definitionLabel.setVisible(!isTableBased.isChecked());
            tablePick!.setVisible(isTableBased.isChecked());
            tableLabel.setVisible(isTableBased.isChecked());
        }
        else
        {
            var targetId = target as string ?? (target as Component.Button)?.getId();
            if (targetId == Component.ConfirmPanel.A_CANCEL)
            {
                dispose();
            }
            else if (targetId == Component.ConfirmPanel.A_REFRESH)
            {
                //  Load current values
                loadValues();
                //
                if (GetClientId() <= 0)
                {
                    FDialog.error(form.getWindowNo(), form, "Error", Msg.GetMsg(Env.GetCtx(), "SelectClient"));
                    return;
                }

                loadView();
            }
            else if (targetId == Component.ConfirmPanel.A_OK)
            {
                //  Load current values
                loadValues();
                //
                if (GetClientId() <= 0 || GetTableId() <= 0)
                {
                    FDialog.error(form.getWindowNo(), "Error",
                        Msg.GetMsg(Env.GetCtx(), "SelectClient"));
                }
                else
                {
                    var items = tree.getItems();
                    //  Add to Delete Stack
                    foreach (var item in items)
                    {
                        AddToStackForDelete((DeleteEntitiesModel)item.getValue()!);
                    }

                    var deleted = 0;
                    try
                    {
                        //  Delete
                        deleted = DeleteSelectedNodes();
                    }
                    catch (Exception ex)
                    {
                        FDialog.error(form.getWindowNo(), "DeleteError", ex.Message);
                        return;
                    }

                    //
                    FDialog.info(form.getWindowNo(), form, "DeleteSuccess",
                        Msg.GetMsg(Env.GetCtx(), "RecordsDeleted") + " #" + deleted);
                    //
                    loadView();
                }
            }
        }
    }  //  onEvent

    /// <summary>Java <c>dispose()</c>: closes the active desktop window.</summary>
    public void dispose()
    {
        if (SessionManager.getAppDesktop() is IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }  //  dispose

    /// <summary>Java private <c>loadValues()</c>: reads the selected client/definition/table KeyNamePairs from the
    /// comboboxes (setting the client, the clean-definition flag and id or the table id), and the dry-run checkbox.</summary>
    private void loadValues()
    {
        //  Client
        var o = clientPick!.getSelectedItem();
        if (o != null)
        {
            SetClientId(((KeyNamePair)o.getValue()!).Key);
        }

        SetCleanDefinition(!isTableBased!.isChecked());
        if (IsCleanDefinition())
        {
            //  Table
            o = definitionPick!.getSelectedItem();
            if (o != null)
            {
                SetCleanDefinitionId(((KeyNamePair)o.getValue()!).Key);
            }

            SetTableId(0);
        }
        else
        {
            //  Table
            o = tablePick!.getSelectedItem();
            if (o != null)
            {
                SetTableId(((KeyNamePair)o.getValue()!).Key);
            }

            SetCleanDefinitionId(0);
        }

        //  Dry Run
        SetDryRun(dryRun!.isChecked());
    }

    /// <summary>Java private <c>loadView()</c>: builds a <see cref="DeleteEntitiesModel"/> for the selected client/table,
    /// clears the tree (removing a second previous root children when present), creates the root item/children, fills
    /// them recursively with <see cref="createNodes"/> and appends them to the tree.</summary>
    private void loadView()
    {
        //
        var data = new DeleteEntitiesModel(GetClientId(), GetTableId());
        //
        tree.clear();
        if (tree.getChildren().Count > 1)
        {
            var treePreviousChild = tree.getChildren();
            tree.removeChild(treePreviousChild[1]);
        }

        //
        var rootTreeChild = new Component.Treechildren();
        var rootTreeItem = new Component.Treeitem();
        rootTreeItem.setValue(data);
        rootTreeItem.setLabel(data.ToString());

        var rootTreeItemChild = new Component.Treechildren();
        createNodes(data, rootTreeItemChild, true);

        rootTreeItem.appendChild(rootTreeItemChild);
        rootTreeChild.appendChild(rootTreeItem);
        tree.appendChild(rootTreeChild);
    }

    /// <summary>Java <c>getForm()</c>: the container form.</summary>
    public ADForm getForm() => form;

    /// <summary><see cref="IFormController"/> explicit member (the port interface uses <c>GetForm</c>).</summary>
    ADForm? IFormController.GetForm() => form;

    /// <summary>The controller's abstract <see cref="DeleteEntityControler.AddToNode"/> (PascalCase in the ported
    /// Core controller): appends a tree item carrying the model (label = its description) to the given treechildren.
    /// </summary>
    public override void AddToNode(DeleteEntitiesModel data, object? rootNode)
    {
        var treeitem = new Component.Treeitem();
        ((Component.Treechildren)rootNode!).appendChild(treeitem);
        treeitem.setLabel(data.ToString());
        treeitem.setValue(data);
    }

    /// <summary>Java <c>addToNode(DeleteEntitiesModel data, Object rootNode)</c>: the Java-cased entry point delegating
    /// to the controller override <see cref="AddToNode"/>.</summary>
    public void addToNode(DeleteEntitiesModel data, object? rootNode) => AddToNode(data, rootNode);

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: empty.</summary>
    public void valueChange(ValueChangeEvent evt)
    {
        _ = evt;
    }
}  //  WDelete
