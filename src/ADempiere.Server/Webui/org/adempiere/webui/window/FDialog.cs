using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.FDialog</c> (349 J, partial): the static dialog helpers (warn/error/ask/info).
/// The Java methods show ZK message boxes and (ask) block for the answer; the port records the last message and returns the default
/// answer (ask -> false) - the UI layer raises the dialog (see Messagebox).
/// </summary>
public class FDialog
{
    /// <summary>The last message requested.</summary>
    public static string? LastMessage { get; private set; }

    /// <summary>The last title requested.</summary>
    public static string? LastTitle { get; private set; }

    /// <summary>Java <c>warn(int windowNo, String adMessage, String title)</c>.</summary>
    public static void warn(int windowNo, string? adMessage, string? title = null)
    {
        LastMessage = adMessage;
        LastTitle = title;
    }

    /// <summary>Java <c>warn(int windowNo, String adMessage)</c>.</summary>
    public static void warn(int windowNo, string? adMessage) => warn(windowNo, adMessage, null);

    /// <summary>Java <c>warn(int windowNo, Component comp, String adMessage, String message)</c>: the component is
    /// accepted for signature compatibility (the port records <paramref name="adMessage"/> as LastMessage and the
    /// detail <paramref name="message"/> as LastTitle instead of showing the ZK message box).</summary>
    public static void warn(int windowNo, object? comp, string? adMessage, string? message)
        => warn(windowNo, adMessage, message);

    /// <summary>Java <c>error(int windowNo, String adMessage)</c>.</summary>
    public static void error(int windowNo, string? adMessage) => warn(windowNo, adMessage, "Error");

    /// <summary>Java <c>error(int windowNo, String adMessage, String msg)</c>.</summary>
    public static void error(int windowNo, string? adMessage, string? message) => warn(windowNo, adMessage, "Error");

    /// <summary>Java <c>error(int windowNo, Component comp, String adMessage)</c>: component overload used by the
    /// ported dialogs (e.g. WAccountDialog); the component is accepted for signature compatibility.</summary>
    public static void error(int windowNo, object? comp, string? adMessage) => error(windowNo, comp, adMessage, null);

    /// <summary>Java <c>error(int windowNo, Component comp, String adMessage, String msg)</c>: the component is accepted
    /// for signature compatibility (the port records the message instead of showing the ZK message box).</summary>
    public static void error(int windowNo, object? comp, string? adMessage, string? message)
        => error(windowNo, adMessage, message);

    /// <summary>Java <c>ask(int windowNo, Component comp, String adMessage, String msg)</c> - default answer false.</summary>
    public static bool ask(int windowNo, object? comp, string? adMessage, string? msg)
    {
        LastMessage = adMessage;
        return false;
    }

    /// <summary>Java <c>ask(int windowNo, Component comp, String adMessage)</c>.</summary>
    public static bool ask(int windowNo, object? comp, string? adMessage) => ask(windowNo, comp, adMessage, null);

    /// <summary>Java <c>info(int windowNo, Component comp, String adMessage)</c>.</summary>
    public static void info(int windowNo, object? comp, string? adMessage) => warn(windowNo, adMessage, null);

    /// <summary>Java <c>info(int windowNo, Component comp, String adMessage, String message)</c>.</summary>
    public static void info(int windowNo, object? comp, string? adMessage, string? message) => warn(windowNo, adMessage, null);
}
