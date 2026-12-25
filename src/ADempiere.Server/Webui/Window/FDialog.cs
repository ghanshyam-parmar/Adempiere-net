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
    public static void Warn(int windowNo, string? adMessage, string? title = null)
    {
        LastMessage = adMessage;
        LastTitle = title;
    }

    /// <summary>Java <c>warn(int windowNo, String adMessage)</c>.</summary>
    public static void Warn(int windowNo, string? adMessage) => Warn(windowNo, adMessage, null);

    /// <summary>Java <c>error(int windowNo, String adMessage)</c>.</summary>
    public static void Error(int windowNo, string? adMessage) => Warn(windowNo, adMessage, "Error");

    /// <summary>Java <c>error(int windowNo, String adMessage, String msg)</c>.</summary>
    public static void Error(int windowNo, string? adMessage, string? message) => Warn(windowNo, adMessage, "Error");

    /// <summary>Java <c>ask(int windowNo, Component comp, String adMessage, String msg)</c> - default answer false.</summary>
    public static bool Ask(int windowNo, object? comp, string? adMessage, string? msg)
    {
        LastMessage = adMessage;
        return false;
    }

    /// <summary>Java <c>ask(int windowNo, Component comp, String adMessage)</c>.</summary>
    public static bool Ask(int windowNo, object? comp, string? adMessage) => Ask(windowNo, comp, adMessage, null);

    /// <summary>Java <c>info(int windowNo, Component comp, String adMessage)</c>.</summary>
    public static void Info(int windowNo, object? comp, string? adMessage) => Warn(windowNo, adMessage, null);

    /// <summary>Java <c>info(int windowNo, Component comp, String adMessage, String message)</c>.</summary>
    public static void Info(int windowNo, object? comp, string? adMessage, string? message) => Warn(windowNo, adMessage, null);
}
