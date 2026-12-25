using Component = org.adempiere.webui.component;
using Compiere.Model;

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
    public Component.Combinationbox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;
}

