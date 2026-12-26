using Compiere.Util;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.Messagebox</c> (322 J, partial): the message-box constants and the dialog entry points.
/// </summary>
/// <remarks>
/// Java <c>showDialog</c> opens a ZK modal <c>Window</c> and blocks until a button is pressed (EventListener). Blazor has no modal ZK
/// window here: the port records the request (LastMessage/LastTitle/LastButtons/LastIcon) and returns the default button for the given
/// button mask (OK for OK, YES for YES, RETRY for RETRY, else OK) - the UI layer raises the dialog itself (e.g. a Razor modal).
/// </remarks>
public class Messagebox : Window
{
    /// <summary>OK.</summary>
    public const int OK = 0x0001;

    /// <summary>CANCEL.</summary>
    public const int CANCEL = 0x0002;

    /// <summary>YES.</summary>
    public const int YES = 0x0010;

    /// <summary>NO.</summary>
    public const int NO = 0x0020;

    /// <summary>ABORT.</summary>
    public const int ABORT = 0x0100;

    /// <summary>RETRY.</summary>
    public const int RETRY = 0x0200;

    /// <summary>IGNORE.</summary>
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

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Messagebox));

    /// <summary>The last requested message.</summary>
    public static string? LastMessage { get; private set; }

    /// <summary>The last requested title.</summary>
    public static string? LastTitle { get; private set; }

    /// <summary>The last requested button mask.</summary>
    public static int LastButtons { get; private set; }

    /// <summary>The last requested icon.</summary>
    public static string? LastIcon { get; private set; }

    /// <summary>Java <c>Messagebox()</c>.</summary>
    public Messagebox()
    {
    }

    /// <summary>Java <c>show(String message, String title, int buttons, String icon)</c>.</summary>
    public int show(string message, string title, int buttons, string? icon)
    {
        LastMessage = message;
        LastTitle = title;
        LastButtons = buttons;
        LastIcon = icon;
        return defaultButton(buttons);
    }

    /// <summary>Java static <c>showDialog(String message, String title, int buttons, String icon)</c>.</summary>
    public static int showDialog(string message, string title, int buttons, string? icon)
    {
        LastMessage = message;
        LastTitle = title;
        LastButtons = buttons;
        LastIcon = icon;
        Log.Fine("showDialog: " + title + " / " + message);
        return defaultButton(buttons);
    }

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

    /// <summary>Java <c>onEvent(Event)</c> (the ZK event type is not ported; the listener bodies are substituted by the
    /// component's public API).</summary>
    public void onEvent(object? eventArg)
    {
    }
}
