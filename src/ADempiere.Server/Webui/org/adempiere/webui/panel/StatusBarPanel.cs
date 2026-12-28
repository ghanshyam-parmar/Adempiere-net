using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.StatusBarPanel</c> (Java 369 lines): the status bar of a window/panel. It builds
/// the ZK layout (error image, west status line in a centered vbox, east info line + status DB label in a centered
/// vbox, all in a full-width hbox; widths depend on the embedded flag), keeps the last DB text/data-status event, the
/// error image/style/height toggling of the status line (with the north region height adjustment), the info line
/// visibility, the east visibility, the added status components, and handles the status-DB click (record info window
/// "Who...") and popup click/page-detach cleanup.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK <c>Label</c>/<c>Hbox</c>/<c>Vbox</c>/<c>Div</c>/<c>Image</c>/<c>North</c> → the ported components; the ZK DOM
/// rendering is not ported (the state and structure are kept).</item>
/// <item><c>AEnv.getImage("errormsg.png").toString()</c> → the ported <see cref="AEnv.getImage(string)"/> URI text.
/// </item>
/// <item><c>DataStatusEvent</c> → the ported <see cref="DataStatusEvent"/>; <c>dse.CreatedBy</c> →
/// <see cref="DataStatusEvent.CreatedBy"/>; <c>MRole.getDefault().isShowPreference()</c> →
/// <see cref="MRole.IsShowPreference"/>.</item>
/// <item><c>Events.ON_CLICK</c> → the event name "onClick"; the ZK event is passed as a <see cref="ZkEvent"/> (name +
/// target) or the raw target component; <c>new WRecordInfo(title, m_dse)</c> → the ported
/// <see cref="WRecordInfo"/> constructor.</item>
/// <item>Java's popup creation/show code is commented out in the Java source (the <c>popup</c> field stays null); the
/// port keeps the null-guarded popup branches of <c>onEvent</c>/<c>onPageDetached</c> and the unused style constants
/// are kept as constants.</item>
/// <item>The ported <see cref="IStatusBar"/> interface (in <c>Compiere.Apps</c>) is defined for the Server assembly with
/// the Java camelCase members; the port-only properties <see cref="statusDB"/>, <see cref="statusLine"/>,
/// <see cref="Error"/>, <see cref="infoText"/>, <see cref="infoVisible"/>, <see cref="eastVisible"/>,
/// <see cref="StatusComponents"/> and <see cref="north"/> expose the previous partial port's state.</item>
/// </list>
/// </remarks>
public class StatusBarPanel : Component.Panel, IStatusBar
{
    private const string POPUP_INFO_BACKGROUND_STYLE = "background-color: #262626; -moz-border-radius: 3px; -webkit-border-radius: 3px; border: 1px solid #262626; border-radius: 3px; ";

    private const string POPUP_ERROR_BACKGROUND_STYLE = "background-color: #8B0000; -moz-border-radius: 3px; -webkit-border-radius: 3px; border: 1px solid #8B0000; border-radius: 3px; ";

    private const string POPUP_POSITION_STYLE = "position: absolute; z-index: 99; display: block; visibility: visible;";

    private const string POPUP_TEXT_STYLE = "color: white; background-color: transparent; font-size: 14px; font-weight:bold; position: relative; -moz-box-shadow: 0px 0px 0px #000;-webkit-box-shadow: 0px 0px 0px #000;box-shadow: 0px 0px 0px #000; padding: 5px; width: 590px; min-height: 20px;";

    private const string SHADOW_STYLE = "-moz-box-shadow: 2px 2px 2px #888; -webkit-box-shadow: 2px 2px 2px #888; box-shadow: 2px 2px 2px #888;";

    private Component.Label? statusDBLabel;

    private Component.Label? infoLineLabel;

    private Component.Label? statusLineLabel;

    private DataStatusEvent? m_dse;

    private string? m_text;

    private Component.Div? east;

    private Component.Div? west;

    private Component.Div? popup = null;

    //private Div popupContent;
    //private String popupStyle;
    private bool embedded;

    private Component.Borderlayout layout = new();

    private Component.Image image = new();

    private Component.North? northField;

    /// <summary>The last status DB text (Java <c>m_text</c>).</summary>
    public string? statusDB => m_text;

    /// <summary>The status line text (Java <c>statusLine</c>).</summary>
    public string? statusLine => statusLineLabel?.getValue();

    /// <summary>The last status line error flag.</summary>
    public bool Error { get; private set; }

    /// <summary>Java infoLine text.</summary>
    public string? infoText => infoLineLabel?.getValue();

    /// <summary>Java infoLine visibility.</summary>
    public bool infoVisible => infoLineLabel?.isVisible() ?? false;

    /// <summary>Java east visibility.</summary>
    public bool eastVisible => east?.isVisible() ?? true;

    /// <summary>Java north.</summary>
    public object? north => northField;

    /// <summary>Java east panel children.</summary>
    public List<object?> StatusComponents { get; } = [];

    /// <summary>Java <c>StatusBarPanel()</c>.</summary>
    public StatusBarPanel() : this(false)
    {
    }

    /// <summary>Java <c>StatusBarPanel(boolean embedded)</c>.</summary>
    public StatusBarPanel(bool embedded)
    {
        this.embedded = embedded;
        init();
    }

    /// <summary>Java private <c>init()</c>: builds the status bar layout (error image, west status line vbox, east
    /// info line + status DB label vbox in a 100% hbox with widths 5%/80%/10% when embedded or 5%/50%/40% otherwise)
    /// and registers the status-DB click listener.</summary>
    private void init()
    {
        statusDBLabel = new Component.Label("  ");
        statusLineLabel = new Component.Label();

        var hbox = new Component.Hbox();
        hbox.setWidth("100%");
        hbox.setHeight("100%");

        var uri = AEnv.getImage("errormsg.png");
        image.setSrc(uri?.ToString() ?? string.Empty);
        image.setVisible(false);
        hbox.appendChild(image);
        image.setVisible(false);

        if (embedded)
        {
            hbox.setWidths("5%,80%,10%");
        }
        else
        {
            hbox.setWidths("5%,50%,40%");
        }

        west = new Component.Div();
        west.setStyle("text-align: left; ");
        LayoutUtils.addSclass("status-db", statusLineLabel);
        west.appendChild(statusLineLabel);
        var vbox = new Component.Vbox();
        vbox.setPack("center");
        LayoutUtils.addSclass("status", vbox);
        vbox.appendChild(west);
        hbox.appendChild(vbox);

        east = new Component.Div();
        east.setWidth("100%");
        east.setStyle("text-align: right; ");
        if (!embedded)
        {
            infoLineLabel = new Component.Label();
            east.appendChild(infoLineLabel);
            infoLineLabel.setVisible(false);
        }

        east.appendChild(statusDBLabel);

        LayoutUtils.addSclass("status-db", statusDBLabel);
        if (!embedded)
        {
            LayoutUtils.addSclass("status-info", infoLineLabel!);
        }

        vbox = new Component.Vbox();
        vbox.setPack("center");
        LayoutUtils.addSclass("status", vbox);
        vbox.appendChild(east);
        hbox.appendChild(vbox);

        this.appendChild(hbox);

        statusDBLabel.addEventListener("onClick", this);

        //  createPopup();
    }

    /// <summary>Java <c>setStatusDB(String text)</c>.</summary>
    public void setStatusDB(string? text)
    {
        setStatusDB(text, null);
    }

    /// <summary>Java <c>setStatusDB(String text, DataStatusEvent dse)</c>: sets the status DB label (empty, or padded
    /// with one space on both sides) and records the raw text and the event.</summary>
    public void setStatusDB(string? text, DataStatusEvent? dse)
    {
        if (text == null || text.Length == 0)
        {
            statusDBLabel!.setValue("");
        }
        else
        {
            var sb = new System.Text.StringBuilder(" ");
            sb.Append(text).Append(" ");
            statusDBLabel!.setValue(sb.ToString());
        }

        m_text = text;
        m_dse = dse;
    }

    /// <summary>Java <c>setStatusLine(String text)</c>.</summary>
    public void setStatusLine(string? text)
    {
        setStatusLine(text, false);
    }

    /// <summary>Java <c>setStatusLine(String text, boolean error)</c>.</summary>
    public void setStatusLine(string? text, bool error)
    {
        setStatusLine(text, error, error);
    }

    /// <summary>
    /// Java <c>setStatusLine(String text, boolean error, boolean showPopup)</c>: sets the status line text; on error
    /// switches to the error sclass/text style, shows the error image, sets the bar height to 50px (north 83px); otherwise
    /// switches to the info sclass/text style, hides the image and sets the height to 25px (north 68px); sets the tooltip.
    /// (The showPopup branch is commented out in Java.)
    /// </summary>
    public void setStatusLine(string? text, bool error, bool showPopup)
    {
        _ = showPopup;
        statusLineLabel!.setText(text);
        Error = error;

        if (error)
        {
            this.setSclass("message-error");
            statusLineLabel.setSclass("message-error-text");
            image.setVisible(true);
            this.setHeight("50px");
            if (northField != null)
            {
                northField.setHeight("83px");
            }
        }
        else
        {
            this.setSclass("message-info");
            statusLineLabel.setSclass("message-info-text");
            image.setVisible(false);
            this.setHeight("25px");
            if (northField != null)
            {
                northField.setHeight("68px");
            }
        }

        statusLineLabel.setTooltiptext(text);
    }

    /// <summary>Java private <c>createPopup()</c>: body commented out in Java (the popup is never created).</summary>
    private void createPopup()
    {
    }

    /// <summary>Java private <c>showPopup()</c>: body commented out in Java.</summary>
    private void showPopup()
    {
    }

    /// <summary>Java <c>addStatusComponent(Component component)</c>: appends the component to the east (status) area.
    /// </summary>
    public void addStatusComponent(object? component)
    {
        east!.appendChild(component);
        StatusComponents.Add(component);
    }

    /// <summary>Java <c>setInfo(String text)</c>: sets the info line text/tooltip and visibility when not embedded
    /// (empty/whitespace text hides it).</summary>
    public void setInfo(string? text)
    {
        if (!embedded)
        {
            infoLineLabel!.setValue(text != null ? text : "");
            infoLineLabel.setTooltiptext(text);
            if (text == null || text.Trim().Length == 0)
            {
                infoLineLabel.setVisible(false);
            }
            else
            {
                infoLineLabel.setVisible(true);
            }
        }
    }

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: a status-DB click opens the record-info window ("Who" + last status DB text)
    /// when a data-status event with a creator exists and the role shows preference; a popup click hides the popup.
    /// </summary>
    public void onEvent(object? eventArg)
    {
        var zkEvent = eventArg as ZkEvent;
        var target = zkEvent?.getTarget() ?? eventArg;
        var name = zkEvent?.getName();

        if (name == "onClick" && ReferenceEquals(target, statusDBLabel))
        {
            if (m_dse == null
                || m_dse.CreatedBy == null
                || !MRole.GetDefault().IsShowPreference())
            {
                return;
            }

            var title = Msg.GetMsg(Env.GetCtx(), "Who") + m_text;
            _ = new WRecordInfo(title, m_dse);
        }
        else if (name == "onClick" && ReferenceEquals(target, popup))
        {
            popup?.setVisible(false);
        }
    }

    /// <summary>Java <c>onPageDetached(Page page)</c>: detaches the popup when it exists (the ZK page is not ported).</summary>
    public void onPageDetached(object? page)
    {
        _ = page;
        if (popup != null)
        {
            popup.detach();
        }
    }

    /// <summary>Java <c>setEastVisibility(boolean visible)</c>.</summary>
    public void setEastVisibility(bool visible)
    {
        east?.setVisible(visible);
    }

    /// <summary>Java <c>setNorth(North n)</c>.</summary>
    public void setNorth(Component.North n)
    {
        northField = n;
    }
}
