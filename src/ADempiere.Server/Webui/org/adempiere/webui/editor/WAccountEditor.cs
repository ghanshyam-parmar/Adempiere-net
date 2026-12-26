using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WAccountEditor</c> (227 J, partial): account field editor.</summary>
public class WAccountEditor : WEditor
{
    private object? value;

    /// <summary>The account lookup (Java m_mAccount: MAccountLookup).</summary>
    private Compiere.Model.Lookup.MAccountLookup? m_mAccount;

    /// <summary>The combination box component (Java getComponent).</summary>
    public Component.Combinationbox? component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WAccountEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Combinationbox();
        m_mAccount = new Compiere.Model.Lookup.MAccountLookup(Compiere.Util.Env.GetCtx(), gridField?.GetWindowNo() ?? 0);
    }

    /// <summary>Java <c>getDisplay()</c>: the combination box text.</summary>
    public override string getDisplay() => getComponent()?.getText() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: the lookup's C_ValidCombination_ID, -1 when there is no lookup.</summary>
    public override object? getValue()
    {
        if (m_mAccount == null)
        {
            return -1;
        }

        return m_mAccount.C_ValidCombination_ID;
    }

    /// <summary>Java <c>setValue(Object)</c>: show the account display text + tooltip description.</summary>
    public override void setValue(object? newValue)
    {
        value = newValue;
        getComponent()?.setText(m_mAccount?.GetDisplay(newValue));
        getComponent()?.setToolTipText(m_mAccount?.GetDescription());
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Combinationbox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>isReadWrite()</c>: getComponent().isEnabled().</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? true;

    /// <summary>Java <c>setReadWrite(boolean readWrite)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>cmd_button()</c>: opens the account dialog for the current C_AcctSchema_ID, sets the picked value and
    /// fires the value change event.</summary>
    public void cmd_button()
    {
        var ctx = Compiere.Util.Env.GetCtx();
        var C_AcctSchema_ID = Compiere.Util.Env.GetContextAsInt(ctx, gridField?.GetWindowNo() ?? 0, "C_AcctSchema_ID");
        if (C_AcctSchema_ID <= 0)
        {
            C_AcctSchema_ID = Compiere.Util.Env.GetContextAsInt(ctx, "$C_AcctSchema_ID");
        }

        var ad = new org.adempiere.webui.window.WAccountDialog(gridField?.GetHeader(), m_mAccount!, C_AcctSchema_ID);
        var newValue = ad.getValue();
        if (newValue is null)
        {
            return;
        }

        var oldValue = value;
        setValue(newValue);
        fireValueChange(new ValueChangeEvent(this, getColumnName(), newValue, oldValue));
    }

    /// <summary>Java <c>cmd_text()</c>: searches C_ValidCombination by Alias/Combination (single match only), otherwise opens
    /// the account dialog.</summary>
    public void cmd_text()
    {
        var text = getComponent()?.getText();
        if (string.IsNullOrEmpty(text) || text == "%")
        {
            cmd_button();
            return;
        }

        if (!text.EndsWith("%", StringComparison.Ordinal))
        {
            text += "%";
        }

        var sql = "SELECT C_ValidCombination_ID FROM C_ValidCombination"
            + " WHERE C_AcctSchema_ID=?"
            + " AND (UPPER(Alias) LIKE ? OR UPPER(Combination) LIKE ?)";
        sql = Compiere.Model.Core.MRole.GetDefault().AddAccessSQL(sql, "C_ValidCombination",
            Compiere.Model.Core.MRole.SQL_NOTQUALIFIED, Compiere.Model.Core.MRole.SQL_RO);
        var C_AcctSchema_ID = Compiere.Util.Env.GetContextAsInt(Compiere.Util.Env.GetCtx(), gridField?.GetWindowNo() ?? 0, "C_AcctSchema_ID");
        var C_ValidCombination_ID = 0;
        try
        {
            var upper = text.ToUpperInvariant();
            var count = Compiere.Util.DB.GetSQLValue(null, "SELECT COUNT(*) FROM (" + sql + ") t", C_AcctSchema_ID, upper, upper);
            if (count == 1)
            {
                C_ValidCombination_ID = Compiere.Util.DB.GetSQLValue(null, sql, C_AcctSchema_ID, upper, upper);
            }
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("[WAccountEditor] cmd_text: " + e.Message);
        }

        if (C_ValidCombination_ID > 0)
        {
            var newValue = C_ValidCombination_ID;
            var oldValue = value;
            value = newValue;
            fireValueChange(new ValueChangeEvent(this, getColumnName(), newValue, oldValue));
        }
        else
        {
            cmd_button();
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: onChange/onOK -> cmd_text, onClick -> cmd_button (the ZK Event type is
    /// not ported).</summary>
    public override void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: CHANGE_LOG_EVENT opens the record info.</summary>
    public void onMenu(ContextMenuEvent evt)
    {
        if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(evt.getContextEvent()))
        {
            _ = new org.adempiere.webui.window.WRecordInfo(gridField);
        }
    }
}
