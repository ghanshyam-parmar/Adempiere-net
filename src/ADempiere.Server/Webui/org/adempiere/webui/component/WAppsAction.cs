using Compiere.Util;
using org.adempiere.webui.apps;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.WAppsAction</c> (Java 155 lines): an application action that creates a
/// toolbar/dialog button. The constructor stores the action name, derives the tooltip text from the passed tooltip or
/// the translated AD_Message of the action, strips a '&amp;' mnemonic (appending "@x" to the accelerator), looks up the
/// 16px action image via <see cref="AEnv.getImage(string, bool)"/> (name + "16" + ".png"), creates the
/// <see cref="Button"/> with tooltip, name "btn"+action, id action, the image and no label when an image exists or the
/// tooltip text as label otherwise, and adds the "action-button" CSS class via
/// <see cref="LayoutUtils.addSclass(string?, ISclassComponent)"/>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / upstream quirks:</b></para>
/// <list type="bullet">
/// <item><c>AEnv.getImage</c> returns a <see cref="Uri"/>; the Java <c>URI.getPath()</c> becomes the URI's absolute
/// path or original string for relative URIs.</item>
/// <item>The Java constructor tests the still-null field <c>m_accelerator</c> instead of the parameter, so the
/// accelerator is always set to "" (the else branch never runs). The port reproduces that behaviour and keeps the
/// compatibility properties (<see cref="Name"/>, <see cref="Accelerator"/>, <see cref="toolTipText"/>,
/// <see cref="Button"/>) that the earlier partial port exposed.</item>
/// <item><c>Msg.getMsg(ctx, action)</c> → <see cref="Msg.GetMsg(IDictionary{string, object?}?, string?)"/>.</item>
/// </list>
/// </remarks>
public class WAppsAction
{
    /// <summary>The action name (Java <c>m_action</c>; accessor <see cref="getName"/>).</summary>
    private readonly string? m_action;

    /// <summary>The accelerator (Java <c>m_accelerator</c>; accessor <see cref="getCtrlKeys"/>).</summary>
    private string? m_accelerator;

    /// <summary>The button (Java <c>m_button</c>; accessor <see cref="getButton"/>).</summary>
    private Button? m_button;

    /// <summary>The action name (Java <c>getName()</c> property).</summary>
    public string Name => m_action ?? string.Empty;

    /// <summary>The accelerator (Java <c>getCtrlKeys()</c> property).</summary>
    public string? Accelerator => m_accelerator;

    /// <summary>The tooltip text (compatibility property).</summary>
    public string? toolTipText { get; private set; }

    /// <summary>The button (Java <c>getButton()</c> property).</summary>
    public Button? Button => m_button;

    /// <summary>Java <c>WAppsAction(String action, String accelerator)</c>.</summary>
    public WAppsAction(string action, string? accelerator) : this(action, accelerator, null)
    {
    }

    /// <summary>Java <c>WAppsAction(String action, String accelerator, String toolTipText)</c>: builds the button.</summary>
    public WAppsAction(string action, string? accelerator, string? toolTipText)
    {
        string? newToolTipText = toolTipText;
        m_action = action;
        //	Java: if (m_accelerator == null) m_accelerator = ""; else m_accelerator = accelerator;
        //	(m_accelerator is null here, so the accelerator is always cleared - upstream quirk kept)
        if (m_accelerator == null)
        {
            m_accelerator = "";
        }
        else
        {
            m_accelerator = accelerator;
        }

        //	Data
        if (newToolTipText == null)
        {
            newToolTipText = Msg.GetMsg(Env.GetCtx(), action);
        }

        int pos = newToolTipText.IndexOf('&');
        if (pos != -1 && newToolTipText.Length > pos) //	We have a mnemonic - creates ALT-_
        {
            if (pos + 1 < newToolTipText.Length)
            {
                char ch = char.ToLowerInvariant(newToolTipText[pos + 1]);
                if (ch != ' ')
                {
                    //	remove ampersand
                    newToolTipText = newToolTipText.Substring(0, pos)
                        + newToolTipText.Substring(pos + 1);
                    //	append ALT-mnemonic to accelerator
                    m_accelerator += "@" + ch;
                }
            }
        }

        //
        Uri? large = getImage(action, true);

        //	Create Button
        m_button = new Button();
        m_button.setTooltiptext(newToolTipText); //	Display
        m_button.setName("btn" + action);
        m_button.setId(action);

        //	Image only if image is available
        if (large != null)
        {
            m_button.setImage(large.IsAbsoluteUri ? large.AbsolutePath : large.OriginalString);
            m_button.setLabel(null);
        }
        else
        {
            m_button.setLabel(newToolTipText);
        }

        LayoutUtils.addSclass("action-button", m_button);
        this.toolTipText = newToolTipText;
    }

    /// <summary>Java <c>getImage(String name, boolean small)</c>: the action image URI (name + "16"/"24" + ".png").</summary>
    private static Uri? getImage(string name, bool small)
    {
        string fullName = name + (small ? "16" : "24");
        return AEnv.getImage(fullName + ".png");
    }

    /// <summary>Java <c>getName()</c>: the action name.</summary>
    public string? getName()
    {
        return m_action;
    }

    /// <summary>Java <c>getButton()</c>: the button.</summary>
    public Button? getButton()
    {
        return m_button;
    }

    /// <summary>Java <c>getCtrlKeys()</c>: the accelerator.</summary>
    public string? getCtrlKeys()
    {
        return m_accelerator;
    }
}
