using Compiere.Util;
using org.adempiere.webui.apps;
using org.zkoss.zk.ui.@event;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;
using ZText = org.zkoss.zhtml.Text;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.Messagebox</c> (Java 285 lines): the ZK-like message box. It builds the
/// dialog in <see cref="init"/>: the message text in the styled message panel, the seven buttons (Cancel, Ok, Yes, No,
/// Abort, Retry, Ignore) created through <see cref="WAppsAction"/> with their click listeners (and the Java id/name
/// assignments), the "#enter" key listener on ctrl-key / onCancel, the icon image, the north/south Hboxes, the bar
/// separator, border/content style and initial position. <see cref="show"/> records the message/icon, initialises the
/// UI, hides all buttons and shows only the ones in the button mask, sets title/position/closable/mode
/// (modal inside an event listener, highlighted otherwise)/sizable/visible and shows the dialog centred via
/// <see cref="AEnv.showCenterScreen"/>. <see cref="onEvent"/> maps an onCtrlKey Enter, the Ok/Cancel (or onOK/onCancel)
/// events, and the Yes/No/Abort/Retry/Ignore button targets to the return values and detaches the dialog.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / upstream quirks:</b></para>
/// <list type="bullet">
/// <item>The ZK modal dialog blocks the caller until <see cref="onEvent"/> sets the return value. The port has no ZK
/// event loop, so <see cref="show"/> records the dialog, builds and shows it, and returns the value selected through a
/// dispatched <see cref="onEvent"/> when one was raised; otherwise it returns the compatibility default for the button
/// mask (<see cref="YES"/>, <see cref="RETRY"/> or <see cref="OK"/>), preserving the previous partial port's behaviour
/// for the synchronous FDialog callers. The compatibility <see cref="LastMessage"/>/<see cref="LastTitle"/>/
/// <see cref="LastButtons"/>/<see cref="LastIcon"/> records are kept.</item>
/// <item><c>org.zkoss.zhtml.Text</c> is the port stand-in <see cref="org.zkoss.zhtml.Text"/>;
/// <c>Events.inEventListener()</c> is the port's false (no ZK event thread); the ported <see cref="Event"/> /
/// <see cref="ZkEvent"/> / event-name string and the ported <see cref="KeyEvent"/> supply the name/target/key code.
/// Buttons can also be matched by their id/name string (the WAppsAction id, e.g. "Ok"/"Cancel"/"btnYes").</item>
/// <item><c>WAppsAction.getButton()</c> may be null in the port; the field button keeps its initial instance then. The
/// Java quirk assigning the "btnNo" name/id on <c>btnYes</c> (and leaving the No button unnamed) is reproduced.</item>
/// </list>
/// </remarks>
public class Messagebox : Window
{
    /// <summary>Java <c>MESSAGE_PANEL_STYLE</c>.</summary>
    private const string MESSAGE_PANEL_STYLE = "text-align:left; word-break: break-all; overflow: auto; max-height: 350pt; min-width: 230pt; max-width: 450pt;";

    /// <summary>The message (Java <c>msg</c>).</summary>
    private string msg = "";

    /// <summary>The icon source (Java <c>imgSrc</c>).</summary>
    private string imgSrc = "";

    /// <summary>Logger (Java public static CLogger log).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(Messagebox));

    /// <summary>The message text (Java <c>Text lblMsg</c>).</summary>
    private readonly ZText lblMsg = new();

    private Button btnOk = new();
    private Button btnCancel = new();
    private Button btnYes = new();
    private Button btnNo = new();
    private Button btnAbort = new();
    private Button btnRetry = new();
    private Button btnIgnore = new();

    /// <summary>The icon (Java <c>Image img</c>).</summary>
    private readonly Image img = new();

    /// <summary>The return value (Java <c>returnValue</c>).</summary>
    private int returnValue;

    /// <summary>OK (Java <c>OK</c>).</summary>
    public const int OK = 0x0001;

    /// <summary>CANCEL (Java <c>CANCEL</c>).</summary>
    public const int CANCEL = 0x0002;

    /// <summary>YES (Java <c>YES</c>; deprecated upstream).</summary>
    public const int YES = 0x0010;

    /// <summary>NO (Java <c>NO</c>; deprecated upstream).</summary>
    public const int NO = 0x0020;

    /// <summary>ABORT (Java <c>ABORT</c>; deprecated upstream).</summary>
    public const int ABORT = 0x0100;

    /// <summary>RETRY (Java <c>RETRY</c>; deprecated upstream).</summary>
    public const int RETRY = 0x0200;

    /// <summary>IGNORE (Java <c>IGNORE</c>; deprecated upstream).</summary>
    public const int IGNORE = 0x0400;

    /// <summary>Question icon.</summary>
    public const string QUESTION = "/images/dark/Question-btn.png";

    /// <summary>Exclamation icon.</summary>
    public const string EXCLAMATION = "/images/dark/Warning-btn.png";

    /// <summary>Information icon.</summary>
    public const string INFORMATION = "/images/dark/Info-btn.png";

    /// <summary>Error icon.</summary>
    public const string ERROR = "/images/dark/Stop-btn.png";

    /// <summary>No icon.</summary>
    public const string? NONE = null;

    /// <summary>The key listener (Java <c>Keylistener keyListener</c>).</summary>
    private Keylistener? keyListener;

    /// <summary>Java <c>KEYBOARD_KEY_RETURN</c>.</summary>
    private const int KEYBOARD_KEY_RETURN = 13;

    /// <summary>Whether an event set the result (port-only: the blocking modal dialog has no ZK event loop).</summary>
    private bool eventRaised;

    /// <summary>The last requested message (compatibility record).</summary>
    public static string? LastMessage { get; private set; }

    /// <summary>The last requested title (compatibility record).</summary>
    public static string? LastTitle { get; private set; }

    /// <summary>The last requested button mask (compatibility record).</summary>
    public static int LastButtons { get; private set; }

    /// <summary>The last requested icon (compatibility record).</summary>
    public static string? LastIcon { get; private set; }

    /// <summary>Java <c>Messagebox()</c>.</summary>
    public Messagebox()
    {
    }

    /// <summary>Java <c>init()</c>: builds the message panel, buttons and layout.</summary>
    private void init()
    {
        lblMsg.setValue(msg);

        try
        {
            //	For Cancel
            btnCancel = new WAppsAction(ConfirmPanel.A_CANCEL, null, ConfirmPanel.A_CANCEL).getButton() ?? new Button();
            btnCancel.addEventListener(Events.ON_CLICK, this);
            //	For Ok
            btnOk = new WAppsAction(ConfirmPanel.A_OK, null, ConfirmPanel.A_OK).getButton() ?? new Button();
            btnOk.addEventListener(Events.ON_CLICK, this);
            //	For Yes
            btnYes = new WAppsAction(ConfirmPanel.A_OK, null, ConfirmPanel.A_OK).getButton() ?? new Button();
            btnYes.addEventListener(Events.ON_CLICK, this);
            btnYes.setName("btnYes");
            btnYes.setId("btnYes");
            //	For No
            btnNo = new WAppsAction(ConfirmPanel.A_CANCEL, null, ConfirmPanel.A_CANCEL).getButton() ?? new Button();
            btnNo.addEventListener(Events.ON_CLICK, this);
            //	Upstream quirk: the Yes button is assigned the No name/id here (btnNo stays unnamed)
            btnYes.setName("btnNo");
            btnYes.setId("btnNo");
            //	For Abort
            btnAbort = new WAppsAction(ConfirmPanel.A_CANCEL, null, ConfirmPanel.A_CANCEL).getButton() ?? new Button();
            btnAbort.addEventListener(Events.ON_CLICK, this);
            btnAbort.setLabel("Abort");
            btnAbort.setName("btnAbort");
            btnAbort.setId("btnAbort");
            //	For Retry
            btnRetry = new WAppsAction(ConfirmPanel.A_CANCEL, null, ConfirmPanel.A_CANCEL).getButton() ?? new Button();
            btnRetry.addEventListener(Events.ON_CLICK, this);
            btnRetry.setLabel("Retry");
            btnRetry.setName("btnRetry");
            btnRetry.setId("btnRetry");
            //	For Ignore
            btnIgnore = new WAppsAction(ConfirmPanel.A_CANCEL, null, ConfirmPanel.A_CANCEL).getButton() ?? new Button();
            btnIgnore.addEventListener(Events.ON_CLICK, this);
            btnIgnore.setLabel("Ignore");
            btnIgnore.setName("btnIgnore");
            btnIgnore.setId("btnIgnore");
        }
        catch (Exception e)
        {
            log.Warning("Error loading buttons " + e.Message);
        }

        var pnlMessage = new Panel();
        pnlMessage.setStyle(MESSAGE_PANEL_STYLE);
        pnlMessage.appendChild(lblMsg);

        keyListener = new Keylistener();

        keyListener.setCtrlKeys("#enter");
        keyListener.addEventListener(Events.ON_CTRL_KEY, this);
        addEventListener(Events.ON_CANCEL, this);
        appendChild(keyListener);
        var pnlImage = new Hbox();

        img.setSrc(imgSrc);

        pnlImage.setWidth("72px");
        pnlImage.setAlign("center");
        pnlImage.setPack("center");
        pnlImage.appendChild(img);

        var north = new Hbox();
        north.setAlign("center");
        north.setStyle("margin: 20pt 10pt 20pt 10pt;"); //	trbl
        appendChild(north);
        north.appendChild(pnlImage);
        north.appendChild(pnlMessage);

        var pnlButtons = new Hbox();
        pnlButtons.setHeight("52px");
        pnlButtons.setAlign("center");
        pnlButtons.setPack("end");
        pnlButtons.appendChild(btnCancel);
        pnlButtons.appendChild(btnOk);
        pnlButtons.appendChild(btnYes);
        pnlButtons.appendChild(btnNo);
        pnlButtons.appendChild(btnAbort);
        pnlButtons.appendChild(btnRetry);
        pnlButtons.appendChild(btnIgnore);

        var separator = new Separator();
        separator.setWidth("100%");
        separator.setBar(true);
        appendChild(separator);

        var south = new Hbox();
        south.setPack("end");
        south.setWidth("100%");
        appendChild(south);
        south.appendChild(pnlButtons);

        setBorder("normal");
        setContentStyle("background-color:#ffffff;");
        setPosition("left, top");
    }

    /// <summary>Java <c>show(String message, String title, int buttons, String icon)</c>: configures and shows the
    /// dialog; returns the selected value (or the compatibility default for the mask when no event was dispatched).</summary>
    public int show(string message, string title, int buttons, string? icon)
    {
        msg = message;
        imgSrc = icon ?? "";
        eventRaised = false;
        returnValue = 0;

        init();

        btnOk.setVisible(false);
        btnCancel.setVisible(false);
        btnYes.setVisible(false);
        btnNo.setVisible(false);
        btnRetry.setVisible(false);
        btnAbort.setVisible(false);
        btnIgnore.setVisible(false);

        if ((buttons & OK) != 0)
        {
            btnOk.setVisible(true);
        }

        if ((buttons & CANCEL) != 0)
        {
            btnCancel.setVisible(true);
        }

        if ((buttons & YES) != 0)
        {
            btnYes.setVisible(true);
        }

        if ((buttons & NO) != 0)
        {
            btnNo.setVisible(true);
        }

        if ((buttons & RETRY) != 0)
        {
            btnRetry.setVisible(true);
        }

        if ((buttons & ABORT) != 0)
        {
            btnAbort.setVisible(true);
        }

        if ((buttons & IGNORE) != 0)
        {
            btnIgnore.setVisible(true);
        }

        setTitle(title);
        setPosition("center");
        setClosable(true);
        if (Events.inEventListener())
        {
            setAttribute(Window.MODE_KEY, Window.MODE_MODAL);
        }
        else
        {
            setAttribute(Window.MODE_KEY, Window.MODE_HIGHLIGHTED);
        }

        setSizable(true);

        setVisible(true);
        AEnv.showCenterScreen(this);

        LastMessage = message;
        LastTitle = title;
        LastButtons = buttons;
        LastIcon = icon;
        return eventRaised ? returnValue : defaultButton(buttons);
    }

    /// <summary>Java static <c>showDialog(String message, String title, int buttons, String icon)</c>: creates a
    /// Messagebox and shows it.</summary>
    public static int showDialog(string message, string title, int buttons, string? icon)
    {
        var msg = new Messagebox();
        return msg.show(message, title, buttons, icon);
    }

    /// <summary>Compatibility default for the button mask (used when no dialog event was dispatched).</summary>
    private static int defaultButton(int buttons)
    {
        if ((buttons & YES) != 0)
        {
            return YES;
        }

        if ((buttons & RETRY) != 0)
        {
            return RETRY;
        }

        return OK;
    }

    /// <summary>Java <c>onEvent(Event event)</c>: maps the Enter ctrl-key, Ok/Cancel (and onOK/onCancel), and the
    /// Yes/No/Abort/Retry/Ignore buttons to the return value, then detaches the dialog.</summary>
    public void onEvent(object? eventArg)
    {
        if (eventArg == null)
        {
            return;
        }

        string? name = null;
        object? target = null;
        if (eventArg is ZkEvent zkEvent)
        {
            name = zkEvent.getName();
            target = zkEvent.getTarget();
        }
        else if (eventArg is Event zkUiEvent)
        {
            name = zkUiEvent.getName();
            target = zkUiEvent.getTarget();
        }
        else if (eventArg is string eventName)
        {
            name = eventName;
        }

        if (Events.ON_CTRL_KEY.Equals(name) && ReferenceEquals(target, keyListener))
        {
            if (eventArg is KeyEvent keyEvent)
            {
                int code = keyEvent.getKeyCode();
                if (code == KEYBOARD_KEY_RETURN)
                {
                    returnValue = OK;
                }
            }
        }

        string? targetId = target as string;
        if (ReferenceEquals(target, btnOk) || Events.ON_OK.Equals(name) || "btnOk".Equals(targetId) || ConfirmPanel.A_OK.Equals(targetId))
        {
            returnValue = OK;
        }
        else if (ReferenceEquals(target, btnCancel) || Events.ON_CANCEL.Equals(name) || "btnCancel".Equals(targetId) || ConfirmPanel.A_CANCEL.Equals(targetId))
        {
            returnValue = CANCEL;
        }
        else if (ReferenceEquals(target, btnYes) || "btnYes".Equals(targetId))
        {
            returnValue = YES;
        }
        else if (ReferenceEquals(target, btnNo) || "btnNo".Equals(targetId))
        {
            returnValue = NO;
        }
        else if (ReferenceEquals(target, btnAbort) || "btnAbort".Equals(targetId))
        {
            returnValue = ABORT;
        }
        else if (ReferenceEquals(target, btnRetry) || "btnRetry".Equals(targetId))
        {
            returnValue = RETRY;
        }
        else if (ReferenceEquals(target, btnIgnore) || "btnIgnore".Equals(targetId))
        {
            returnValue = IGNORE;
        }

        eventRaised = true;
        detach();
    }
}
