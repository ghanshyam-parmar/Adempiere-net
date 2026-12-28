using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.FDialog</c> (Java 349 lines): the static message-box helpers (warn/error/ask/info).
/// Every method builds the HTML message (<see cref="constructMessage"/>: translated AD_Message plus an optional detail
/// separated by two line breaks, newlines converted to <c>&lt;br&gt;</c>) and raises it through the ported
/// <see cref="Messagebox"/> dialog entry point with the Java buttons/icon and the dialog header (or the explicit title).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Messagebox.showDialog</c> blocking dialog → the ported <see cref="Messagebox.showDialog"/>, which records
/// the request and returns the default button of the button mask (OK for OK, YES for YES, RETRY for RETRY); the UI layer
/// presents the actual modal. This is the same substitution already documented on <see cref="Messagebox"/>.</item>
/// <item>Java's <c>catch (InterruptedException)</c> + <c>Thread.currentThread().interrupt()</c> →
/// <see cref="System.Threading.ThreadInterruptedException"/> and
/// <see cref="System.Threading.Thread.Interrupt()"/>.</item>
/// <item><see cref="LastMessage"/> / <see cref="LastTitle"/> are kept as port-only recorders of the constructed message
/// and the resolved title (the previous partial port exposed them).</item>
/// </list>
/// </remarks>
public class FDialog
{
    /// <summary>Logger (Java <c>private static final CLogger logger</c>).</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(FDialog));

    /// <summary>The last constructed message requested (port-only; the raw request is also recorded by
    /// <see cref="Messagebox.LastMessage"/>).</summary>
    public static string? LastMessage { get; private set; }

    /// <summary>The last resolved dialog title requested (port-only).</summary>
    public static string? LastTitle { get; private set; }

    /// <summary>
    /// Java private <c>constructMessage(String adMessage, String message)</c>: the translated AD_Message followed by
    /// <c>&lt;br&gt;&lt;br&gt;</c> and the additional message (when present), with newlines converted to
    /// <c>&lt;br&gt;</c>.
    /// </summary>
    private static string constructMessage(string? adMessage, string? message)
    {
        var output = new System.Text.StringBuilder();

        if (adMessage != null && adMessage.Length > 0)
        {
            output.Append(Msg.GetMsg(Env.GetCtx(), adMessage));
        }

        if (message != null && message.Length > 0)
        {
            output.Append("<br><br>").Append(message);
        }

        return output.ToString().Replace("\n", "<br>");
    }

    /// <summary>Java <c>warn(int windowNo, String adMessage, String title)</c>.</summary>
    public static void warn(int windowNo, string? adMessage, string? title)
    {
        warn(windowNo, null, adMessage, null, title);
    }

    /// <summary>Java <c>warn(int windowNo, Component comp, String adMessage, String message)</c>.</summary>
    public static void warn(int windowNo, object? comp, string? adMessage, string? message)
    {
        warn(windowNo, comp, adMessage, message, null);
    }

    /// <summary>
    /// Java <c>warn(int windowNo, Component comp, String adMessage, String message, String title)</c>: warning icon,
    /// OK button, dialog header title when no explicit title is given.
    /// </summary>
    public static void warn(int windowNo, object? comp, string? adMessage, string? message, string? title)
    {
        _ = comp;
        var ctx = Env.GetCtx();

        logger.Info(adMessage + " - " + message);

        var newTitle = title ?? AEnv.getDialogHeader(ctx, windowNo);

        var output = constructMessage(adMessage, message);
        LastMessage = output;
        LastTitle = newTitle;

        try
        {
            _ = Messagebox.showDialog(output, newTitle, Messagebox.OK, Messagebox.EXCLAMATION);
        }
        catch (System.Threading.ThreadInterruptedException)
        {
            //  Restore the interrupted status
            System.Threading.Thread.CurrentThread.Interrupt();
        }
    }

    /// <summary>Java <c>warn(int windowNo, String adMessage)</c>.</summary>
    public static void warn(int windowNo, string? adMessage)
    {
        warn(windowNo, null, adMessage, null, null);
    }

    /// <summary>Java <c>error(int windowNo, Component comp, String adMessage)</c>.</summary>
    public static void error(int windowNo, object? comp, string? adMessage)
    {
        error(windowNo, comp, adMessage, null);
    }

    /// <summary>Java <c>error(int windowNo, String adMessage)</c>.</summary>
    public static void error(int windowNo, string? adMessage)
    {
        error(windowNo, null, adMessage, null);
    }

    /// <summary>Java <c>error(int windowNo, String adMessage, String msg)</c>.</summary>
    public static void error(int windowNo, string? adMessage, string? msg)
    {
        error(windowNo, null, adMessage, msg);
    }

    /// <summary>
    /// Java <c>error(int windowNo, Component comp, String adMessage, String message)</c>: error icon, OK button, the
    /// dialog header as title; prints the stack when CLogMgt is at FINEST.
    /// </summary>
    public static void error(int windowNo, object? comp, string? adMessage, string? message)
    {
        _ = comp;
        var ctx = Env.GetCtx();

        logger.Info(adMessage + " - " + message);

        if (CLogMgt.IsLevelFinest())
        {
            Trace.PrintStack();
        }

        var output = constructMessage(adMessage, message);
        var newTitle = AEnv.getDialogHeader(ctx, windowNo);
        LastMessage = output;
        LastTitle = newTitle;

        try
        {
            _ = Messagebox.showDialog(output, newTitle, Messagebox.OK, Messagebox.ERROR);
        }
        catch (System.Threading.ThreadInterruptedException)
        {
            //  Restore the interrupted status
            System.Threading.Thread.CurrentThread.Interrupt();
        }
    }

    /// <summary>
    /// Java <c>ask(int windowNo, Component comp, String adMessage, String msg)</c>: question icon with OK/Cancel;
    /// returns true when the response is OK (and true when interrupted, as in Java).
    /// </summary>
    public static bool ask(int windowNo, object? comp, string? adMessage, string? msg)
    {
        _ = comp;
        var output = constructMessage(adMessage, msg);
        var newTitle = AEnv.getDialogHeader(Env.GetCtx(), windowNo);
        LastMessage = output;
        LastTitle = newTitle;

        try
        {
            var response = Messagebox.showDialog(output, newTitle, Messagebox.OK | Messagebox.CANCEL, Messagebox.QUESTION);
            return response == Messagebox.OK;
        }
        catch (System.Threading.ThreadInterruptedException)
        {
            //  Restore the interrupted status
            System.Threading.Thread.CurrentThread.Interrupt();
        }

        return true;
    }

    /// <summary>Java <c>ask(int windowNo, Component comp, String adMessage)</c>.</summary>
    public static bool ask(int windowNo, object? comp, string? adMessage)
    {
        //  Display the message with no clear text component.
        return ask(windowNo, comp, adMessage, null);
    }

    /// <summary>Java <c>info(int windowNo, Component comp, String adMessage)</c>.</summary>
    public static void info(int windowNo, object? comp, string? adMessage)
    {
        info(windowNo, comp, adMessage, null);
    }

    /// <summary>
    /// Java <c>info(int windowNo, Component comp, String adMessage, String message)</c>: information icon, OK button,
    /// the dialog header as title; prints the stack when CLogMgt is at FINEST.
    /// </summary>
    public static void info(int windowNo, object? comp, string? adMessage, string? message)
    {
        _ = comp;
        var ctx = Env.GetCtx();

        logger.Info(adMessage + " - " + message);

        if (CLogMgt.IsLevelFinest())
        {
            Trace.PrintStack();
        }

        var output = constructMessage(adMessage, message);
        var newTitle = AEnv.getDialogHeader(ctx, windowNo);
        LastMessage = output;
        LastTitle = newTitle;

        try
        {
            _ = Messagebox.showDialog(output, newTitle, Messagebox.OK, Messagebox.INFORMATION);
        }
        catch (System.Threading.ThreadInterruptedException)
        {
            //  Restore the interrupted status
            System.Threading.Thread.CurrentThread.Interrupt();
        }
    }
}
