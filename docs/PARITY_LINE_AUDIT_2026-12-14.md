# Line-by-line parity audit — 2026-12-14

Scope: the 48 largest ported client classes (C# under `csharp/src/ADempiere.Client.WinForms`, mapped by class name to their Java original under
`client/src` or `base/src`, sorted by Java line count), audited by 8 parallel agents, Java file read first and the C# port compared statement by
statement. Result: **49 classes audited, 100 deviations** (10 high, ~30 medium, rest low).

## High-severity findings (all fixed in this session)

| class | finding | fix |
| --- | --- | --- |
| `Eevolution/Grid/Browser.cs` `getBrowseValues` | Java reads JDBC columns 1..4; `JdbcRead` is 0-based, so the port read the wrong columns and the last read addressed a fifth column | ordinals 0..3 |
| `Eevolution/Grid/Browser.cs` export (`exportXLS`) | same off-by-one with `colOffset = 1` on a 0-based accessor — exported rows were shifted and the last field threw | `colOffset = 0` |
| `Eevolution/Grid/Browser.cs` `getAxisRecordIds` | Java `rs.getString(3)` is the third JDBC column; the port read ordinal 3 (fourth) | ordinal 2 |
| `Compiere/Apps/Form/FormFrame.cs` `OpenForm` | Java `rs.getString(1..4)`; the port passed 1..4 to the 0-based accessor, so Name/Description/ClassName/Help shifted and the 4th read threw — no AD_Form could ever open | ordinals 0..3 |

## Medium/high findings still open (from the same audit)

- `VAccountDialog`: the account-combination grid is still a "not ported" label although `GridController` **is** ported and used by `APanel`; the
  double-click adapter is defined but never attached.
- `SmallViewController.createField`: the range ("To") GridField is never created (`m_fieldsTo.Add(null)`), so smart-browser range criteria lose
  their upper bound; the created VO is `MBrowseField.createGridFieldVO` instead of Java's `createVO`.
- `VBrowserTable`: no `Sort` override (Java suppresses sorting on writable browse fields), no `BrowserRow`→table push, wrong field index mapping
  in totals.
- `Info`/`InfoBPartner`: `ConfirmPanel.AddActionListener` only stores the listener, so OK/Cancel/Refresh/History/Zoom do nothing in an Info window.
- `InvoiceHistory`: same `ConfirmPanel` wiring gap — its OK button has no click handler.
- `VTreePanel`: the favourites/shortcut bar is unconditionally collapsed (`Panel1Collapsed = true`), so `hasBar=true` can never show it and the
  divider is persisted as 0 instead of 80.
- `VNumber`: `MDocNumber` filter and the Calculator dialog are not ported (numeric fields accept unfiltered text; the calculator button is a no-op).
- `Viewer`: send-mail and process-parameter paths show "not ported" dialogs although `EMailDialog` and `ProcessModalDialog` are ported.
- `AMenu.Logout`: exits the process instead of returning to the login (`base.Dispose()` reaches `AEnv.Exit(0)` before `AEnv.Logout()`).
- `AcctViewer.Zoom`: passes an `AD_Table_ID` to `AWindow.InitWindow(AD_Window_ID, …)` and discards the record id.

## Raw audit result
workflow "client-java-line-audit" completed (8 agents).
Return value:
{
  "audited": 49,
  "deviationCount": 100,
  "high": [
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Eevolution/Grid/Browser.cs",
      "kind": "altered-logic",
      "detail": "getBrowseValues column indexes are off by one. Java reads the four columns of 'SELECT ColumnName, Value_String, Value_Date, Value_Number' with the JDBC 1-based ordinals rs.getString(1..2)/getTimestamp(3)/getBigDecimal(4) (java 115-118). The port passes the same 1..4 to JdbcRead, which is 0-based on a DbDataReader (cs 122-125): ColumnName is never read (ordinal 0), Value_String is read as column valueString, Value_Date as valueDate, and GetDecimal(rs,4) addresses a fifth column that does not exist and throws (wrapped into DBException).",
      "javaRef": "Browser.java:114-128",
      "csRef": "Browser.cs:120-141",
      "severity": "high"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Eevolution/Grid/Browser.cs",
      "kind": "altered-logic",
      "detail": "Exporter cell loading is off by one. Java builds colIndex = col + 1 for the 1-based ResultSet and then reads getInt/getString/getTimestamp/getBigDecimal(colIndex) (java 1660, 1670, 1674-1690). The port keeps colIndex = col + 1 (cs 1912-1923) but feeds it to the 0-based JdbcRead accessors (cs 1928, 1940, 1944, 1949, 1953, 1957), so every field reads the next SQL column and the last field reads ordinal n, which is beyond the SELECT list. exportXLS therefore produces shifted/partial rows (exception is swallowed by the catch and logged).",
      "javaRef": "Browser.java:1649-1700",
      "csRef": "Browser.cs:1907-1971",
      "severity": "high"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Grid/Tree/VTreePanel.cs",
      "kind": "altered-logic",
      "severity": "high",
      "javaRef": "VTreePanel.java:231 (divider 80) and VTreePanel.java:378-424 (build the JToolBar/JXTaskPane shortcut bar)",
      "csRef": "VTreePanel.cs:616 (Panel1Collapsed=true unconditionally), VTreePanel.cs:439 (guard skips bar build), VTreePanel.cs:698-703 (ApplyDividerLocation early return)",
      "detail": "Java always displays the Outlook-style shortcut (favourites) bar when the panel is built with hasBar=true â€” AMenu does exactly that (client/src/org/compiere/apps/AMenu.java:142 `new VTreePanel(m_WindowNo,true,false)`), sets divider location 80 and fill bar from AD_TreeBar rows. The port collapses the split container's left pane unconditionally in InitComponents, so the constructor's hasBar branch (SetDividerLocation(80)) hits the Panel1Collapsed early return and InitTree's `if (m_hasBar && !m_centerSplitPane.Panel1Collapsed)` is never true. m_bar/m_toolbarList therefore stay empty: favourites added through BarAdd are written to AD_TreeBar but never shown, UpdateInfo/BarRefresh are no-ops, and GetDividerLocation returns 0 so AMenu.cs:830 persists divider 0 where Java persists 80 (AMenu.java:517). The explanatory comment at VTreePanel.cs:612-616 even refers to SetHasBar/RestoreBar methods that do not exist in the class."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Grid/Ed/VAccountDialog.cs",
      "kind": "unported-java-code",
      "severity": "high",
      "javaRef": "VAccountDialog.java:302-306 (new GridController(), initGrid(m_mTab,true,m_WindowNo,null,null), setPreferredSize(300,100), panel.add(...)) and VAccountDialog.java:483-484",
      "csRef": "VAccountDialog.cs:475-487 (placeholder Panel + 'NotPortedFeature' label) and VAccountDialog.cs:679-682",
      "detail": "The account-combination grid is replaced by an explanatory label. The port documents this as 'GridController is not ported yet', but GridController IS ported in this workspace (csharp/src/ADempiere.Client.WinForms/Compiere/Grid/GridController.cs, InitGrid(GridTab,bool,int,APanel?,GridWindow?) at line 403) and is already used by APanel (APanel.cs:1161). Consequently the dialog cannot display, browse or double-click-select the C_ValidCombination rows that are the whole point of window 153; the data-status listener is moved from the grid controller to the tab and the controller's Dispose is omitted. The documented gap is stale and the substitution does not preserve the Java behaviour."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Grid/Ed/VAccountDialog.cs",
      "kind": "missing-member",
      "severity": "high",
      "javaRef": "VAccountDialog.java:483 (m_gridController.getTable().addMouseListener(new VAccountDialog_mouseAdapter(this)))",
      "csRef": "VAccountDialog.cs:307-328 (adapter defined) â€” never subscribed; see VAccountDialog.cs:679-682",
      "detail": "Java registers the mouse adapter on the grid table so a double click sets m_changed=true and disposes the dialog (i.e. selects the clicked combination and closes). The port defines the identical VAccountDialog_mouseAdapter class but never attaches it to any table or control, so the 'double click to select' path is dead code and the adapter can never fire."
    },
    {
      "cs": "Adempiere.Controller.SmallViewController (csharp/src/ADempiere.Client.WinForms/Adempiere/Controller/SmallViewController.cs)",
      "kind": "missing-member",
      "severity": "high",
      "detail": "Range (\"To\") fields are never created for browse fields: Java createField(MBrowseField,int) calls createVO(field,false,windowNo), and when voBase.IsRange is true it also builds GridField_To via createVO(field,true,...) and adds it to fieldsTo; otherwise it adds null. The port delegates the base field to MBrowseField.createGridFieldVO and unconditionally executes m_fieldsTo.Add(null), so a range browse field never gets its 'To' GridField/editor. The header remark claims 'only reproduces the range (\"To\") half'; the code does not. Consequence: ported VBrowserSearch.cs:246 ('GetFieldTo(index) is null ? null : GetEditorTo(index)') always gets null, so smart-browser range criteria lose the upper-bound editor.",
      "javaRef": "SmallViewController.java:386-401 (range branch 393-400)",
      "csRef": "SmallViewController.cs:272-280"
    },
    {
      "cs": "Compiere.Acct.AcctViewer (csharp/src/ADempiere.Client.WinForms/Compiere/Acct/AcctViewer.cs)",
      "kind": "altered-logic",
      "severity": "high",
      "detail": "Zoom is broken: Java calls AEnv.zoom(tableKeyPair.getKey(), recordId) where the KeyNamePair comes from the result-table column 'AD_Table_ID', so the first argument is an AD_Table_ID; AEnv.zoom(int AD_Table_ID, int Record_ID) (AEnv.java:561) reads AD_Table.AD_Window_ID/PO_Window_ID and opens that window restricted with <tableName>_ID=<recordId>. The port calls a new private Zoom(tableKeyPair.Key, recordId) (C# 958-969) that treats the table id as an AD_Window_ID for AWindow.InitWindow(adWindowId, null) and then discards the record (`_ = recordId;`), so the Zoom button opens the wrong/no window and never selects the accounting document. The faithful ported AEnv.Zoom(int AD_Table_ID, int Record_ID) already exists (Compiere/Apps/AEnv.cs:533) but is unused here.",
      "javaRef": "AcctViewer.java:916 (AEnv.java:561)",
      "csRef": "AcctViewer.cs:947, 958-969"
    },
    {
      "cs": "InvoiceHistory.cs",
      "kind": "missing-member",
      "severity": "high",
      "detail": "Java registers the dialog as listener of the ConfirmPanel (java:173) and its actionPerformed disposes the dialog on A_OK (java:368-372). The port calls confirmPanel.AddActionListener(ActionPerformed) only (cs:203). In the ported ConfirmPanel, AddActionListener just stores the handler in m_listeners; a button's Click is connected exclusively by WireButton (ConfirmPanel.cs:434-454), and ConfirmPanel never wires its own OK/Cancel buttons. The dialog's OK button (and form AcceptButton which is set to it) therefore has no click handler: actionPerformed/Dispose is unreachable and the dialog can only be closed via the window X.",
      "javaRef": "InvoiceHistory.java:173, 368-372",
      "csRef": "InvoiceHistory.cs:203; ConfirmPanel.cs:434-454"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Eevolution/Grid/VBrowserTable.cs",
      "kind": "missing-member",
      "severity": "high",
      "javaRef": "VBrowserTable.java:662-673",
      "csRef": "VBrowserTable.cs (no Sort member); CTable.cs:330; compare VTable.cs:179",
      "detail": "Java overrides sort(int): it calls super.sort only when every browse field is read-only, and returns without sorting when any field is writable (sorting would desynchronise the row model from the grid). The port has no Sort override at all, so every header click sorts. The class remark justifies this with 'the ported CTable.Sort(int) is not virtual', but CTable.Sort is declared protected virtual (CTable.cs:330) and VTable already overrides it (VTable.cs:179), so the guard could have been ported. Consequence: on an editable browse, CTable.Sort rebuilds the DataGridView rows while BrowserRow (indexed by row) keeps its original order, so subsequent cell edits, SaveResultSelection and key lookups read the wrong browse row."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Form/FormFrame.cs",
      "kind": "altered-logic",
      "detail": "JdbcRead's integer accessors take a 0-based ADO.NET ordinal (JdbcRead.cs:17-21, 41-56 use reader.IsDBNull(ordinal)/reader.GetValue(ordinal)), but OpenForm passes Java's 1-based column numbers for the four-column SELECT \"Name, Description, ClassName, Help\" (Java reads rs.getString(1)..(4) at java 299-302). The port therefore stores Description as name, ClassName as description and Help as className (cs 405-407), and the fourth read â€” ordinal 4 against a four-column row â€” throws IndexOutOfRangeException, which the catch at cs 411-414 swallows after logging. className is then the Help text (or null), so OpenForm(AD_Form_ID, className, name) always fails and no AD_Form can be opened from any caller (AMenuStartItem.cs:476, APanel.Actions.cs:1344, VPaySelect.cs:626, VAttributeGrid.cs:668, AArchive.cs:177).",
      "severity": "high",
      "javaRef": "FormFrame.java:277-303 (rs.getString(1)..(4) at 299-302)",
      "csRef": "FormFrame.cs:388-409 (reads at 405-408, catch at 411-414); JdbcRead.cs:17-21, 41-56"
    }
  ],
  "medium": [
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/MiniGrid/MiniTable.cs",
      "kind": "wrong-constant",
      "detail": "autoSize: Java measures each column itself with SLACK = 8 and MAXSIZE = 300 over the first 30 rows and sets the preferred width (MiniTable.java:483-484, 1386-1402). The port delegates to CTable.PackColumn, whose documented constants are slack 15 / cap 250 / first 20 rows, then only applies the old m_minWidth values as a floor (MiniTable.cs:114-118, 366-387, 377-385). Column widths therefore differ from Java and may exceed Java's 300-px cap.",
      "javaRef": "MiniTable.java:476-508 (SLACK/MAXSIZE at 483-484, row cap at 1389, width cap at 1401)",
      "csRef": "MiniTable.cs:114-118, 366-387",
      "severity": "medium"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/MiniGrid/MiniTable.cs",
      "kind": "missing-member",
      "detail": "VHeaderRenderer and VCellRenderer are not ported: setColumnClass in Java installs them (MiniTable.java:734-880) giving the sort-arrow icon, the multi-selection 'select all' header check box with its ChangeListener, and number/date formatting of the cells. The port only maps alignment/value-type onto DataGridViewColumn styles and lists both renderers as documented gaps (MiniTable.cs:45-50, 127-134, 561-570), so headers/cells render unformatted.",
      "javaRef": "MiniTable.java:734-880, 1457-1495",
      "csRef": "MiniTable.cs:45-50, 127-134",
      "severity": "medium"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Search/Info.cs",
      "kind": "altered-logic",
      "detail": "Constructor: Java derives the tab number from the owning window when it is an AWindow (`p_TabNo = tab.getTabNo()`, Info.java:350-359), so criteria defaults and parsed context are read tab-scoped. The port hard-codes p_TabNo = 0 under `if (frame is AWindow)` (Info.cs:530-535, documented as a gap because APanel keeps its current tab private), so Info opened from a non-first tab no longer sees that tab's context.",
      "javaRef": "Info.java:350-359",
      "csRef": "Info.cs:530-535",
      "severity": "medium"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Eevolution/Grid/Browser.cs",
      "kind": "altered-logic",
      "detail": "getAxisRecordIds reads the wrong columns. Java gets the key with rs.getObject(axisLookupInfo.KeyColumn.replace(TableName + \".\", \"\")) (by column name) and the display text with rs.getString(3), the third column (java 1331). The port uses rs.GetValue(0) (assumes the key is the first column) and JdbcRead.GetString(rs, 3), which under 0-based ordinals is the fourth column (cs 1542-1543); depending on the lookup SQL this is the wrong value or an out-of-range ordinal, so the axis browse fields are built empty/mislabeled (exception caught and logged).",
      "javaRef": "Browser.java:1327-1339",
      "csRef": "Browser.cs:1536-1551",
      "severity": "medium"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Print/Viewer.cs",
      "kind": "stub",
      "detail": "cmd_sendMail does not send the report. Java obtains the report PDF (reportEngine.getPDF(null)) and opens EMailDialog(this, \"SendMail\", from, to, subject, message, attachment) (java 1074-1091). The port keeps the PDF fetch but replaces the dialog with an ADialog.Info text saying 'EMailDialog is not ported; the report was not sent' and discards the attachment (cs 1373-1399). EMailDialog is in fact ported (Compiere/Apps/EMailDialog.cs, ctor (Form?, string?, MUser?, string?, string?, string?, FileInfo?)), so the Java dialog could be shown and the feature is lost unnecessarily.",
      "javaRef": "Viewer.java:1074-1091",
      "csRef": "Viewer.cs:1373-1399",
      "severity": "medium"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Print/Viewer.cs",
      "kind": "altered-logic",
      "detail": "launchProcessPara no longer opens the process parameter dialog nor waits for OK. Java builds ProcessModalDialog, requires isValidDialog() and isOK(), shows it, then runs ProcessCtl synchronously and returns false when the dialog is invalid or cancelled (java 1416-1445). The port logs 'ProcessModalDialog is not ported', always calls ServerProcessCtl.Process(null, pi, null) and proceeds without collecting parameters or user confirmation (cs 1820-1849). Both ProcessModalDialog (IsValidDialog/IsOK) and ProcessCtl(parent, windowNo, pi, isOnlyProcess, trx)/Run are ported, so Java's flow is reproducible; the port's unconditional run is a real behaviour change.",
      "javaRef": "Viewer.java:1411-1445",
      "csRef": "Viewer.cs:1814-1849",
      "severity": "medium"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Grid/Tree/VTreePanel.cs",
      "kind": "unported-java-code",
      "severity": "medium",
      "javaRef": "VTreePanel.java:353-375",
      "csRef": "VTreePanel.cs:445-449",
      "detail": "Java builds a dedicated AD_RecentItem shortcut category (deleteExtraItems + getFromUserAndRole + addToBar(recentItem,...)) into the bar on every initTree. The port deliberately drops that block and only calls MRecentItem.DeleteExtraItems, while keeping the recent-item action handling and AddToBar(MRecentItem,...) (VTreePanel.cs:1117-1143, 1409-1458) â€” so a recent-item button can never be created/displayed by the panel."
    },
    {
      "cs": "Adempiere.Controller.SmallViewController (csharp/src/ADempiere.Client.WinForms/Adempiere/Controller/SmallViewController.cs)",
      "kind": "altered-logic",
      "severity": "medium",
      "detail": "The GridFieldVO built for browse fields is Java's MBrowseField.createGridFieldVO, not the SmallViewController.createVO that Java's createField used, and the two bodies differ in values: alias is \"Table_\"+columnName (MBrowseField.cs:127) vs plain uniqueName(+_To) (SmallViewController.java:451/469); IsDisplayed = field.IsDisplayed=='Y' (MBrowseField.cs:115) vs true (J 454); IsReadOnly = field.IsReadOnly=='Y' (116) vs false (J 455); IsAlwaysUpdateable = false (145) vs true (J 473); missing IsColumnSQLReference = true (J 495), DisplayLength (J 483), the MAXDISPLAY_LENGTH=30 field-length default (J 479-481), and the DefaultValue2/'To' Header handling (J 476/494). The remark 'already carries that same createVO body' is not accurate, and the resulting field metadata/parameter-map keys differ from Java.",
      "javaRef": "SmallViewController.java:446-501 (createVO), 386-391 (caller)",
      "csRef": "SmallViewController.cs:274; ADempiere.Core/Adempiere/Model/MBrowseField.cs:111-183"
    },
    {
      "cs": "VTreeBOM.cs",
      "kind": "altered-logic",
      "severity": "medium",
      "detail": "Java overrides VLookup.setValue in an anonymous subclass so that every programmatic setValue() also runs action_loadBOM() (java:255-261); both popup actions therefore reload the tree after fieldProduct.setValue(m_selected_id) (java:496-507). The port substitutes an AddVetoableChangeListener (cs:231), but VLookup.SetValue never raises the vetoable change: it sets m_settingValue around the combo update and ActionPerformed returns early on that flag (VLookup.cs:774-861, 952-955). Consequently m_fieldProduct.SetValue (cs:513 and cs:522) only changes the field: clicking 'BOM' while Implosion is unchecked (or 'Implosion' while it is checked) does not rebuild the tree/table, unlike Java. (User selection from the combo still works because that path does raise the vetoable change.)",
      "javaRef": "VTreeBOM.java:255-261, 496-507",
      "csRef": "VTreeBOM.cs:228-231, 511-527"
    },
    {
      "cs": "VTreeBOM.cs",
      "kind": "layout",
      "severity": "medium",
      "detail": "Java places the ConfirmPanel in the south panel's BorderLayout.SOUTH, i.e. a full-width bottom row (java:357-358). The port adds m_confirmPanel to m_southPanel without any Dock (cs:334), although every sibling ported form sets the confirm panel's Dock explicitly (e.g. VBOMDrop.cs:196 Dock=Bottom); the OK/Cancel bar therefore keeps its default 200x32 size/position instead of filling the bottom, and overlaps the expand/search row that m_southPanel2 docks at Top (cs:336-343).",
      "javaRef": "VTreeBOM.java:355-367",
      "csRef": "VTreeBOM.cs:327-343"
    },
    {
      "cs": "InvoiceHistory.cs",
      "kind": "layout",
      "severity": "medium",
      "detail": "Java puts the label row in a BorderLayout.NORTH northPanel above the tabs (java:152-155). The port adds northPanel (Dock=Top) to mainPanel BEFORE the Fill child (cs:183 vs centerTabbedPane at cs:189), although its own comment (cs:187) and the port-wide idiom state that WinForms docks in reverse z-order so the Fill child must be added first (e.g. Find.cs:546, AMenu.cs:31). Docking order is therefore confirmPanel(Bottom), centerTabbedPane(Fill), northPanel(Top) last, so the header row gets no space and the BP/product label is not shown as in Java; northPanel also has no AutoSize/height and the label is Dock=Left rather than the Java FlowLayout label.",
      "javaRef": "InvoiceHistory.java:152-155",
      "csRef": "InvoiceHistory.cs:180-190"
    },
    {
      "cs": "VPAttributeDialog.cs",
      "kind": "altered-logic",
      "severity": "medium",
      "detail": "Java's attributeSetInstance.createLot(M_Product_ID) sets M_Lot_ID and also the Lot text: setM_Lot_ID(lot.getM_Lot_ID()); setLot(lot.getName()) (MAttributeSetInstance.java:279-291). The local reproduction in CreateLot sets only m_attributeSetInstance.M_Lot_ID and returns the pair (cs:1115-1127), dropping the setLot(lot.Name) statement. As a consequence the bLot branch (java:575-582 â†’ cs:757-763) does fieldLotString.Text = m_attributeSetInstance.Lot, which still holds the old/empty lot instead of the newly created lot number, and saveSelection then writes that stale text back into Lot.",
      "javaRef": "VPAttributeDialog.java:573-583; MAttributeSetInstance.java:279-291",
      "csRef": "VPAttributeDialog.cs:755-765, 1115-1127"
    },
    {
      "cs": "VNumber.cs",
      "kind": "unported-java-code",
      "severity": "medium",
      "detail": "Java installs its MDocNumber document filter in setDisplayType (m_text.setDocument(new MDocNumber(displayType, m_format, m_text, m_title)), java:314) and exposes setDocument for it (java:196-199). MDocNumber (~320 lines) removes thousands separators while typing, keeps a single decimal separator, suppresses decimals and minus signs for DisplayType.Integer, converts a trailing '%' and routes '= + - / *' to the calculator. The port installs no filter: SetDisplayType only picks the format (cs:498-507) and SetDocument is an empty hook (cs:357-360), so numeric fields accept and store unfiltered text that Java would have normalised/rejected during typing.",
      "javaRef": "VNumber.java:196-199, 308-315",
      "csRef": "VNumber.cs:347-360, 488-507"
    },
    {
      "cs": "VNumber.cs",
      "kind": "unported-java-code",
      "severity": "medium",
      "detail": "Java's calculator: actionPerformed on the button calls startCalculator, which creates and shows the Calculator dialog and returns format.format(calc.getNumber()), falling back to the original value only if the dialog is aborted (java:574-586, 728-762). The Calculator dialog is not ported: the port's StartCalculator parses the start value and finds the owner frame, then only logs \"Calculator dialog not ported - value unchanged\" (cs:995-998) and returns the input value, so the calculator button (cs:780-798) is a no-op operation for the user.",
      "javaRef": "VNumber.java:559-587, 718-762",
      "csRef": "VNumber.cs:754-798, 943-1000"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Wf/WFActivity.cs",
      "kind": "unported-java-code",
      "detail": "cmd_button's ACTION_UserForm branch: Java opens the node's form (new FormFrame(0); ff.openForm(AD_Form_ID); ff.pack(); AEnv.addToWindowManager(ff); AEnv.showCenterScreen(ff)). The port only shows an informational dialog 'Forms are not ported yet', although FormFrame.OpenForm is ported in this checkout (Compiere/Apps/Form/FormFrame.cs:383), so the user-window/form answer button does nothing for the 'UserForm' node action.",
      "severity": "medium",
      "javaRef": "WFActivity.java:690-698",
      "csRef": "WFActivity.cs:822-826"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Wf/WFActivity.cs",
      "kind": "unported-java-code",
      "detail": "cmd_button's ACTION_SmartBrowse branch: Java calls VBrowser.openBrowse(0, node.getAD_Browse_ID(), \"\", m_activity.isSOTrx()), packs and shows it. The port only shows 'Smart Browse is not ported yet', although the static VBrowser.OpenBrowse is ported (Eevolution/Form/VBrowser.cs:158), so smart-browse workflow nodes cannot be opened from the activity.",
      "severity": "medium",
      "javaRef": "WFActivity.java:699-705",
      "csRef": "WFActivity.cs:827-831"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Wf/WFActivity.cs",
      "kind": "altered-logic",
      "detail": "Java's cmd_OK ends with loadActivities() after the commit and result dialog (the '// Next' step), so the completed/forwarded activity disappears from the list and the info panel is reset. The port comments this call out and relies on AMenu.OnCenterTabChanged instead, so after pressing OK the list still shows the processed activity and the form keeps its old content until the user switches tabs.",
      "severity": "medium",
      "javaRef": "WFActivity.java:819-820",
      "csRef": "WFActivity.cs:965-969"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/AMenu.cs",
      "kind": "altered-logic",
      "detail": "Java logout() = windowManager.close(); preDispose(); super.dispose(); AEnv.logout() (AEnv.logout restarts the login). The port's Logout calls base.Dispose(), which dispatches to the overridden Dispose(bool) where AEnv.Exit(0) runs Environment.Exit(0); the process therefore terminates inside base.Dispose() and the following AEnv.Logout() (Application.Restart) is never reached, so 'Logout' exits the application instead of returning to the login. (Reached from AEnv.Menus.cs:145-147 -> GetAMenu().Logout().)",
      "severity": "medium",
      "javaRef": "AMenu.java:531-537",
      "csRef": "AMenu.cs:854-861 (base.Dispose at 859) with the override at 811-824"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/ProcessPanel.cs",
      "kind": "altered-logic",
      "severity": "medium",
      "javaRef": "ProcessPanel.java:497,655,660,761 (ADialog.java error(int,Container,String,String) appends the detail after '\\n')",
      "csRef": "ProcessPanel.cs:542,726,734,855",
      "detail": "Java calls the 4-argument ADialog.error(windowNo, panel, token, detail), which shows Msg.getMsg(token) + \"\\n\" + detail, so the user sees 'Fill mandatory fields:' plus the list of missing fields (and 'Error:' plus the save error). The port instead formats the token with the detail as an argument: Msg.GetMsg(ctx,\"FillMandatory\",[validError]) / Msg.GetMsg(ctx,\"Error\",[saveError]). The AD_Message texts are 'Fill mandatory fields: ' (AD_MESSAGE_ID 269) and 'Error: ' (id 240) with no {0} placeholder, so MessageFormatCompat.Format discards the detail: the missing-field list / save error is no longer displayed. The class remark claims the ported ADialog has only the 3-argument form, but ADialog.Error(int, IWin32Window, string, string) does exist (Compiere/Apps/ADialog.cs:128), so the documented substitution was unnecessary and changes behaviour."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Grid/Ed/VLocationDialog.cs",
      "kind": "altered-logic",
      "severity": "medium",
      "javaRef": "VLocationDialog.java:439",
      "csRef": "VLocationDialog.cs:626",
      "detail": "Java shows ADialog.error(0, this, \"FillMandatory\", Msg.parseTranslation(ctx, msg)), i.e. the message 'Fill mandatory fields: ' followed by the translated list of missing mandatory labels. The port formats the token with the list as a format argument (Msg.GetMsg(ctx,\"FillMandatory\",[missing])); 'FillMandatory' has no {0} placeholder, so the list of missing fields is dropped from the dialog. (The ported ADialog.Error 4-argument overload exists â€” ADialog.cs:128 â€” so the documented 'no ported counterpart' premise is incorrect.)"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Eevolution/Grid/VBrowserTable.cs",
      "kind": "missing-member",
      "severity": "medium",
      "javaRef": "VBrowserTable.java:121 (new BrowserRow(this)), 286/318/344 (m_Table.setValueAt pushes changed fields back into the grid); base/src/org/eevolution/grid/BrowserRow.java:73-74",
      "csRef": "VBrowserTable.cs:96",
      "detail": "Java constructs BrowserRow with the table adapter (`this`), so BrowserRow.setValue/setValueOfColumn/setValue(row,columnName,value) push changed fields back into the grid via m_Table.setValueAt(row, getDisplayIndex(...), gridField). The port constructs `new BrowserRow()` and never subscribes to BrowserRow.ValueAtChanged (there is no subscriber anywhere in the tree), so callout/BrowserRow-driven cell updates only change the row model and the displayed cell is not refreshed."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Eevolution/Grid/VBrowserTable.cs",
      "kind": "altered-logic",
      "severity": "medium",
      "javaRef": "VBrowserTable.java:544 and 576-577 (browserRows.getBrowserField(browserRows.getTableIndex(col)))",
      "csRef": "VBrowserTable.cs:482 and 516-517 (m_browserFields[col])",
      "detail": "Java maps the displayed column index to the browse-field index before reading AD_Reference_ID / building the GridField (BrowserRow.addBrowserField stores fieldIndexes for displayed columns only). The port indexes the full field list directly (m_browserFields[col], col being the displayed-column counter). As soon as a browse has non-displayed fields before displayed ones, addTotals sums the wrong fields' numeric types and writes the total/Î£ GridField to the wrong columns; the documented 'layout entry of the same ordinal' gap is behaviour-changing, not just a simplification."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Grid/VPanel.cs",
      "kind": "layout",
      "severity": "medium",
      "javaRef": "VPanel.java:317-321 and 354 (long field gets ',spanx')",
      "csRef": "VPanel.cs:396-402 and AddPair at VPanel.cs:1155-1174",
      "detail": "Java appends ',spanx' to the field constraints for a long field, so its editor spans all remaining columns of the MigLayout row. The port only sets fieldControl.Dock = Fill and AddPair always places the editor in the single editor cell (slot*2+1) without SetColumnSpan; no AddField code path spans long fields (only AddFullWidthRow calls SetColumnSpan). Long fields therefore render as ordinary one-column editors. The remark says 'spanx maps to TableLayoutPanel.SetColumnSpan', but that mapping is not applied here."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Preference.cs",
      "kind": "altered-logic",
      "detail": "After a look-and-feel/theme change Java calls AEnv.updateUI() (java 642 and 657), which re-installs the L&F on the base UI and repaints every window in the WindowManager (AEnv.java updateUI/updateBaseUI). The port calls AdempierePLAF.UpdateUI(this) (cs 864, invoked at cs 839 and 851), which only re-lays-out the Preference dialog and its owner chain. The port DOES declare AEnv.UpdateUI() (AEnv.cs:788-803), so windows that are already open keep the old L&F colours until they are reopened; the class remark claiming AEnv.updateUI is not ported (cs 84-85, 861-862) is outdated.",
      "severity": "medium",
      "javaRef": "Preference.java:632-661 (AEnv.updateUI at 642, 657); AEnv.java updateUI()",
      "csRef": "Preference.cs:828-864 (UpdateUIAfterPlafChange at 864); AEnv.cs:788-803"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Search/InfoBPartner.cs",
      "kind": "altered-logic",
      "detail": "Java's Info base registers itself on the confirm panel (Info.java:523 confirmPanel.addActionListener(this)), and Java's ConfirmPanel.addActionListener sets the delegate on bOK/bCancel/bRefresh/bReset/bCustomize/bHistory/bZoom (ConfirmPanel.java:694-718), so OK, Cancel, Refresh, History and Zoom raise A_OK/A_CANCEL/A_REFRESH/A_HISTORY/A_ZOOM into this class's inherited actionPerformed. The ported ConfirmPanel.AddActionListener only records the listener (ConfirmPanel.cs:434-445) and the ported Info base never calls the port-only WireButton (Info.cs:667 is its only registration), so none of those buttons does anything in an Info window: showHistory (java 621-630) can no longer be reached at all â€” its only trigger was the History button â€” and zoom (java 644-657) is only reachable from the right-click zoom menu, which the port wires separately (Info.cs:695). Other ported dialogs compensate with explicit WireButton calls; this window's base does not.",
      "severity": "medium",
      "javaRef": "InfoBPartner.java:112 (Info base) + Info.java:523; ConfirmPanel.java:694-718",
      "csRef": "InfoBPartner.cs:136 (base call) + Info.cs:667; ConfirmPanel.cs:434-445"
    }
  ],
  "low": [
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/APanel.cs (+ APanel.Actions.cs)",
      "kind": "altered-logic",
      "detail": "stateChanged: Java calls setBusy(true,true) (APanel.java:1388) and, when the selected tab is unchanged, returns immediately without clearing it (APanel.java:1425 `if (tpIndex == currentTabIndex) return;`). The port adds SetBusy(false, true) before that early return (APanel.cs:1962-1965), so a no-op tab-selection change no longer leaves the window in the busy state.",
      "javaRef": "APanel.java:1388, 1425",
      "csRef": "APanel.cs:1962-1965",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/APanel.cs (+ APanel.Actions.cs)",
      "kind": "missing-member",
      "detail": "dataStatusChanged no longer appends the tab transaction-info text: Java reads `String trxInfo = currentTab.getTrxInfo()` (APanel.java:1264) and puts it on the status bar; the port's DataStatusChanged only calls ReloadFieldTrxInfo() and documents that GridTab.getTrxInfo/getFieldTrxInfo are not ported (APanel.cs:1895-1899, remarks 101-103), so that part of the status line is never shown.",
      "javaRef": "APanel.java:1264-1290",
      "csRef": "APanel.cs:1895-1899",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Search/Find.cs",
      "kind": "altered-logic",
      "detail": "initFindAdvanced: Java sets the client property `advancedTable.putClientProperty(\"terminateEditOnFocusLost\", Boolean.TRUE)` (Find.java:819) so an in-progress advanced-table edit is committed when focus leaves a cell. The port explicitly does not reproduce it (comment at Find.cs:1016, no WinForms counterpart), so the advanced query grid keeps its editor running on focus loss.",
      "javaRef": "Find.java:819",
      "csRef": "Find.cs:1016",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Search/Find.cs",
      "kind": "altered-logic",
      "detail": "dispose: Java removes the action listener it registered on every CTextField editor (`((CTextField)editor).removeActionListener(this)`, Find.java:975-978). The port only clears the editor lists (Find.cs:1976-1979) and documents that the listeners were installed as KeyDown lambdas that cannot be removed, so those handlers stay registered until the controls are collected.",
      "javaRef": "Find.java:965-987",
      "csRef": "Find.cs:1191-1211",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Search/Info.cs",
      "kind": "altered-logic",
      "detail": "testCount: Java logs the count at FINE as `log.fine(\"#\" + no + \" - \" + elapsed + \"ms\")` (Info.java:749); the port logs at Info level with a different text `log.Info(\"testCount: rows=\" + no + \" - \" + elapsed + \"ms\")` (Info.cs:909). This raises the log level and changes the message format compared with the rest of the class, which keeps Java's Fine/Finer levels.",
      "javaRef": "Info.java:749",
      "csRef": "Info.cs:909",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Search/Info.cs",
      "kind": "layout",
      "detail": "prepareTable: Java fixes the dialog proportions with setPreferredSize on the parameter panel (INFO_WIDTH Ã— current height) and the scroll pane (INFO_WIDTH Ã— 300) (Info.java:682, 684). The port sets MinimumSize on both instead (Info.cs:840, 842), so the width is only a floor and the table area can be laid out differently (the substitution is noted inline as 'PreferredSize is read-only in WinForms').",
      "javaRef": "Info.java:682, 684",
      "csRef": "Info.cs:840, 842",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Search/VLookup.cs",
      "kind": "altered-logic",
      "detail": "getDisplay: Java returns null when there is no active combo, no lookup and no value (`retValue` stays null; VLookup.java:596-607). The port's GetDisplay always returns a non-null string, converting the null to string.Empty (VLookup.cs:894-912 `return retValue ?? string.Empty;`), so callers can no longer distinguish 'no display' from 'empty display' (Java's callers only log it, hence low).",
      "javaRef": "VLookup.java:596-607",
      "csRef": "VLookup.cs:894-912",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Search/VLookup.cs",
      "kind": "altered-logic",
      "detail": "ActionZoom error path loses Java's detail text: Java calls the four-argument ADialog.error(WindowNo, this, msg, pp==null ? \"\" : pp.getName()) (java 1666-1668). The port resolves the error and then calls ADialog.Error(WindowNo, this, message) without pp.Name (cs 1788-1790), so the second/informational line of the dialog Java shows is dropped. Every other statement of actionZoom is ported (including the AD_Ref_List and AD_Ref_Table queries with correct 0-based JdbcRead ordinals).",
      "javaRef": "VLookup.java:1662-1669",
      "csRef": "VLookup.cs:1784-1791",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Print/Viewer.cs",
      "kind": "unported-java-code",
      "detail": "The Window menu loses its window list. Java builds the standard WindowMenu over the main frame's WindowManager and adds it to the menu bar (java 764-767). The port makes 'Window' a plain menu whose Click calls AEnv.GetAMenu()?.ShowAllDocuments() (cs 896-900); the WindowManager-backed WindowMenu items are gone, although WindowMenu(WindowManager, CFrame) and AMenu.GetWindowManager() are ported.",
      "javaRef": "Viewer.java:763-768",
      "csRef": "Viewer.cs:895-900",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Print/Viewer.cs",
      "kind": "stub",
      "detail": "cmd_pageSetup no longer changes the page setup. Java calls reportEngine.pageSetupDialog() and then revalidate()/cmd_drill() (java 1115-1121). The port only logs a warning and shows an ADialog.Info (cs 1431-1440), so the Page Setup menu/toolbar button is a no-op. This is a documented gap of the ported ReportEngine (pageSetupDialog omitted), so the dependency is genuinely missing, but the Java behaviour is not preserved.",
      "javaRef": "Viewer.java:1111-1121",
      "csRef": "Viewer.cs:1427-1440",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Print/Viewer.cs",
      "kind": "altered-logic",
      "detail": "Exception detail text is no longer localized. Java uses e.getLocalizedMessage() when reporting the XLS/HTML creation, constructor and export failures (java 219, 238, 1166). The port passes e.Message (cs 347, 373, 1513); the ported AdempiereException keeps Exception.Message untranslated and exposes GetLocalizedMessage() separately, so @token@ message keys are not translated in these dialogs/log entries.",
      "javaRef": "Viewer.java:217-220,236-239,1163-1167",
      "csRef": "Viewer.cs:345-347,370-374,1510-1514",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Grid/GridController.cs",
      "kind": "altered-logic",
      "detail": "The port implements isNeedToSaveParent even though the Java method is commented out. In Java the whole method is inside a /* ... */ block (java 739-743, and GridTab.isNeedToSaveParent is likewise commented out); the port restores it as a public member (cs 1208-1226) and adds the GridTab delegate. Per the audit rule, commented-out Java code must not be reimplemented; the port even documents that it deliberately restores it.",
      "javaRef": "GridController.java:739-743",
      "csRef": "GridController.cs:1208-1226",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Adempiere/Controller/Form/BOMDropController.cs",
      "kind": "altered-logic",
      "detail": "Exception text loses Java's localization. All Java log/dialog sites use e.getLocalizedMessage() (java 207, 246, 265, 286, 807, 1021); the port concatenates e.Message instead (cs 271, 315, 336, 359, 900, 1126). The ported AdempiereException leaves Message untranslated and provides GetLocalizedMessage() separately, so error messages containing @token@ keys are not translated in the log and in the error dialog. Everything else in this port is a documented null-guard/rounding substitution (missing default BOM, null editors from a document, null old quantity, BigDecimal RoundingMode approximation) and preserves the Java intent.",
      "javaRef": "BOMDropController.java:207,246,265,286,807,1021",
      "csRef": "BOMDropController.cs:271,315,336,359,900,1126",
      "severity": "low"
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Grid/Tree/VTreePanel.cs",
      "kind": "altered-logic",
      "severity": "low",
      "javaRef": "VTreePanel.java:891 (AEnv.zoom) whose body honours Ini.P_OPEN_WINDOW_MAXIMIZED (AEnv.java:687-694)",
      "csRef": "VTreePanel.cs:1140 and the private Zoom at VTreePanel.cs:1978-1990",
      "detail": "Java opens a recent-item record with AEnv.zoom(invoker, windowId, query), which shows the window maximized when the user preference P_OPEN_WINDOW_MAXIMIZED is set. The port calls a local Zoom helper that always calls AEnv.ShowCenterScreen, so the preference is ignored. The rationale comment says the ported AEnv has no query-aware zoom, but AEnv.Zoom(Control?, int, MQuery?) is ported (AEnv.cs:660-684), so the substitution is unnecessary."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/AEnv.cs (+ AEnv.Menus.cs)",
      "kind": "altered-logic",
      "severity": "low",
      "javaRef": "AEnv.java:1199",
      "csRef": "AEnv.Menus.cs:384",
      "detail": "canAccessInfo catches an exception, prints it and logs it at Level.SEVERE in Java; the port logs the same failure at CLogger.Warning. The returned value (false) and the \"ALLOW_INFO_<name>\" SQL are identical, only the log level differs."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Apps/AEnv.cs (+ AEnv.Menus.cs)",
      "kind": "altered-logic",
      "severity": "low",
      "javaRef": "AEnv.java:746-754",
      "csRef": "AEnv.cs:856-862",
      "detail": "Java's logout() runs Env.logout() (ends the MSession, final cache reset, clears the app-server credentials), re-shows the splash and constructs a new AMenu in the same process. The port only sets IsExit, closes windows and calls Application.Restart(), i.e. a whole-process restart; the Env.logout session/cache/credential work is not performed. The class remarks do not list this as a documented substitution."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Grid/Ed/VAccountDialog.cs",
      "kind": "altered-logic",
      "severity": "low",
      "javaRef": "VAccountDialog.java:641-643 (selected row of the grid) and VAccountDialog.java:484 (addDataStatusListener on the grid controller)",
      "csRef": "VAccountDialog.cs:875-887 (m_mTab.GetCurrentRow()) and VAccountDialog.cs:682 (m_mTab.AddDataStatusListener)",
      "detail": "saveSelection reads the tab's current row instead of the grid's selected row, and the DataStatusListener is registered on the tab rather than on the grid controller. This is only coherent while the grid host is missing; once the Java selection path is restored the OK result (m_C_ValidCombination_ID) must come from the grid selection."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Adempiere/Controller/PaymentFormController.cs",
      "kind": "altered-logic",
      "severity": "low",
      "javaRef": "PaymentFormController.java:907 (`new_paymentAmount.equals(Env.ZERO)`)",
      "csRef": "PaymentFormController.cs:1083 (`new_paymentAmount == 0m`)",
      "detail": "Java uses BigDecimal.equals, which is scale-sensitive: an amount of 0.00 is NOT equal to Env.ZERO and therefore does not raise MSG_ZeroPaymentAmount. The port's decimal == 0m treats every numerically zero amount as zero and flags the amount fields plus MSG_ZeroPaymentAmount. Everything else in checkMandatory (order of the mandatory/error flags, message keys, \"PaymentNoProcessor\" literal, SEVERE on unknown payment rule) and in saveChangesInTrx/saveChanges matches the Java statement by statement."
    },
    {
      "cs": "csharp/src/ADempiere.Client.WinForms/Compiere/Plaf/CompiereTabbedPaneUI.cs",
      "kind": "layout",
      "severity": "low",
      "javaRef": "CompiereTabbedPaneUI.java:306,310,313-314,326,329-330 (integer `h/2` polygon vertices)",
      "csRef": "CompiereTabbedPaneUI.cs:583,591-592,597,616,622 (float `h / 2f`)",
      "detail": "For odd tab heights Java computes the half-height with integer division (Polygon points y+h/2, mid-edge y+h/2), while the port builds the upper/lower shapes with h / 2f. The rendered triangle/rectangle midpoint is therefore shifted by up to half a pixel. The gradient end points themselves still use integer h/2 (cs:604,630), so only the filled shape edges differ; the drawing commands, colours, insets (Padding(4,0,4,1) / Padding(2,3,2,0) = Java Insets(0,4,1,4) / (3,2,0,2)), tab-run and tab-level layout (level*5 shift) reproduce the Java bodies."
    },
    {
      "cs": "Compiere.Apps.Forms.Allocation (csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Form/Allocation.cs)",
      "kind": "altered-logic",
      "severity": "low",
      "detail": "saveData invoice re-read: Java DB.getSQLValueBD(trxName, sql, C_Invoice_ID) is the non-throwing variant (DB.java:1541 catches SQLException, logs Level.SEVERE and returns null, so the row simply logs 'not paid'). The port calls DB.GetSQLValueBDEx(...) (ADempiere.Core/Compiere/Util/DB.cs:340), which wraps failures in a DBException, so a SQL error now aborts SaveData instead of being logged and ignored. The ported DB has no non-throwing overload, but the call-site behaviour is changed.",
      "javaRef": "Allocation.java:1017",
      "csRef": "Allocation.cs:1325"
    },
    {
      "cs": "Compiere.Apps.Forms.Allocation (csharp/src/ADempiere.Client.WinForms/Compiere/Apps/Form/Allocation.cs)",
      "kind": "altered-logic",
      "severity": "low",
      "detail": "writeOff auto-write-off warning: Java evaluates writeOff.doubleValue()/open.doubleValue() > .30 unconditionally, so open == 0 yields +Infinity (or NaN) and the 'AllocationWriteOffWarn' message is still produced. The port adds an extra `open != 0m` guard, so the warning is suppressed when the open amount is zero. The guard is not listed among the documented substitutions.",
      "javaRef": "Allocation.java:776",
      "csRef": "Allocation.cs:990"
    },
    {
      "cs": "Compiere.Swing.CComboBox (csharp/src/ADempiere.Client.WinForms/Compiere/Swing/CComboBox.cs)",
      "kind": "altered-logic",
      "severity": "low",
      "detail": "KeyPressed modifier gate: Java's ReducibleKeyListener only skips the handler when the pressed key itself is Ctrl/Alt/Shift or when ALT is held ((ke.getModifiersEx() & ALT_DOWN_MASK) == 0); a Shift+Enter or Ctrl+Enter is therefore processed. The port returns early for any e.Control/e.Alt/e.Shift, so the Enter/Tab/Escape/Up/Down branches no longer run with Ctrl or Shift held. Java also handles the keypad keys VK_KP_UP/VK_KP_DOWN (L973-976); the port switch only has Keys.Up/Keys.Down.",
      "javaRef": "CComboBox.java:952-957 (and 973-976)",
      "csRef": "CComboBox.cs:813-822 (switch 825-851)"
    },
    {
      "cs": "Compiere.Swing.CComboBox (csharp/src/ADempiere.Client.WinForms/Compiere/Swing/CComboBox.cs)",
      "kind": "altered-logic",
      "severity": "low",
      "detail": "Keystroke selection clearing: Java's keyPressed default branch queues the deferred filter AND calls setSelectedItem(null) on every ordinary key. The port's default branch is empty (its filter is driven from TextUpdate), and the port's BindVisibleItems re-selects the previous item whenever it is still present in the filtered list, so after typing a narrowing character the old selection/value remains selected where Java had cleared it.",
      "javaRef": "CComboBox.java:981-985",
      "csRef": "CComboBox.cs:158-163, 847-850, 513-525"
    },
    {
      "cs": "Adempiere.Controller.SmallViewController (csharp/src/ADempiere.Client.WinForms/Adempiere/Controller/SmallViewController.cs)",
      "kind": "altered-logic",
      "severity": "low",
      "detail": "DynamicDisplay default/no-value branch: Java updates the editor error background (manMissing || field.isError()) only in the ELSE of the default-value assignment, i.e. only when no default was applied. The port executes the noValue/manMissing/SetBackground lines unconditionally right after the assignment if-block, so the background is also refreshed when a default value was just set. (The To branch is correct: it is inside the if.)",
      "javaRef": "SmallViewController.java:594-601",
      "csRef": "SmallViewController.cs:390-393"
    },
    {
      "cs": "Compiere.Apps.ALogin (csharp/src/ADempiere.Client.WinForms/Compiere/Apps/ALogin.cs)",
      "kind": "altered-logic",
      "severity": "low",
      "detail": "InitLogin adds a port-only fallback: after loading Ini.P_LANGUAGE into languageCombo it calls LanguageComboChanged() when SelectedIndex < 0. Java's initLogin has no such call, so the port localises all labels/tooltips, fills the txt_* status texts and sets dateField to 'now' during initialisation when no language is saved, whereas Java leaves the jbInit literals and only runs languageComboChanged on the user's change/action event.",
      "javaRef": "ALogin.java:358-386 (no equivalent; languageCombo handling ends at 374)",
      "csRef": "ALogin.cs:614-620"
    },
    {
      "cs": "Compiere.Apps.ALogin (csharp/src/ADempiere.Client.WinForms/Compiere/Apps/ALogin.cs)",
      "kind": "missing-member",
      "severity": "low",
      "detail": "languageComboChanged omits the two panel tooltips Java sets after the label texts: defaultPanel.setToolTipText(res.getString(\"Defaults\")) and connectionPanel.setToolTipText(res.getString(\"Connection\")). The port sets every other label/tooltip but not these, so the two tab panels have no tooltip after a language change.",
      "javaRef": "ALogin.java:936-937",
      "csRef": "ALogin.cs:1328-1372 (omission)"
    },
    {
      "cs": "Compiere.Acct.AcctViewer (csharp/src/ADempiere.Client.WinForms/Compiere/Acct/AcctViewer.cs)",
 
â€¦ [truncated: 18715 more characters]