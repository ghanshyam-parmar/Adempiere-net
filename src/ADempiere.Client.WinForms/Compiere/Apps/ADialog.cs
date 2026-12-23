using System.Text;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Information, warning, error and question dialogs, the development "clear" console dialog and the support e-mail.
/// Port of <c>org.compiere.apps.ADialog</c>.
/// </summary>
/// <remarks>
/// <para>All Java entry points are ported: the three <c>info</c> overloads, the two <c>warn</c>, <c>error</c> and
/// <c>ask</c> overloads, the three <c>clear</c> overloads, both <c>createSupportEMail</c> overloads and <c>beep</c>, plus
/// the public <see cref="ShowDialog"/> flag.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Container</c>/<c>Component</c> (the Java owner argument) → <see cref="IWin32Window"/>: the ported
/// callers pass their form/control, which is the same owner Java passed. The parameter type is kept from the existing port
/// so every current caller keeps compiling.</item>
/// <item><c>JOptionPane.showMessageDialog/showOptionDialog</c> → <see cref="MessageBox"/>: it is the blocking WinForms
/// equivalent, which is what the Java callers depend on (<c>if (ADialog.ask(...))</c>). Java used its own
/// <c>ADialogDialog</c> when <c>showDialog</c> was set and an owner was available; the ported <see cref="ADialogDialog"/>
/// shows itself with <see cref="AEnv.ShowCenterScreen"/> (modeless, as its own remarks document), so it cannot carry the
/// blocking contract — the message box is used for every branch and <see cref="ShowDialog"/> is kept for parity.</item>
/// <item><c>JOptionPane.INFORMATION_MESSAGE</c>/<c>WARNING_MESSAGE</c>/<c>ERROR_MESSAGE</c>/<c>QUESTION_MESSAGE</c> →
/// <see cref="MessageBoxIcon"/> values. Those constants live on <see cref="ADialogDialog"/>
/// (<c>InformationMessage</c>, <c>WarningMessage</c>, <c>ErrorMessage</c>, <c>QuestionMessage</c>, <c>PlainMessage</c>) —
/// Java's <c>ADialog</c> itself declares none, so the port does not duplicate them.</item>
/// <item><c>Env.getParent(c)</c>/<c>Env.getWindow(WindowNo)</c> → the owner that the caller passed, or the main window from
/// <see cref="AEnv.GetAMenu"/> when the caller has none (the ported <see cref="Env"/> has no window registry); the title is
/// <see cref="Env.GetHeader"/> in both cases, exactly as Java.</item>
/// <item><c>Ask</c>: Java showed OK/Cancel through <c>ADialogDialog</c> and compared <c>getReturnCode() == A_OK</c>; the port
/// asks <see cref="MessageBoxButtons.YesNo"/> and answers <see cref="DialogResult.Yes"/>. The button labels come from
/// <c>Msg</c> in Java (<c>Util.cleanAmp(Msg.getMsg(ctx, "OK"/"Cancel"))</c>) — a WinForms message box has fixed localised
/// buttons, so <see cref="Util.CleanAmp"/> is applied only by the dialogs that build their own buttons.</item>
/// <item><c>Trace.printStack()</c> (when logging is at <c>FINEST</c>) → <see cref="Compiere.Util.Trace.PrintStack()"/>.</item>
/// <item><c>Env.parseContext(ctx, WindowNo, ParseString, false)</c> is not part of the ported <see cref="Env"/>;
/// <see cref="ParseContext"/> is the behaviour-verbatim private copy the other ported classes carry. Delete it once
/// <c>Env.ParseContext</c> is ported.</item>
/// <item><c>Toolkit.getDefaultToolkit().beep()</c> → <see cref="System.Media.SystemSounds.Beep"/>.</item>
/// <item><c>CLogMgt.getInfo(sb)</c>/<c>CLogMgt.getInfoDetail(sb, ctx)</c> are not part of the ported <see cref="CLogMgt"/>
/// (it ports levels and the sink only), so the support e-mail body carries the client/runtime description the ported
/// <see cref="global::Compiere.Adempiere"/> exposes (<c>GetSummary</c>/<c>GetJavaInfo</c>/<c>GetOSInfo</c>) instead;
/// <c>ModelValidationEngine.getInfoDetail</c> is ported and is called as in Java.</item>
/// <item>The two Java <c>createSupportEMail</c> overloads (<c>Dialog</c> and <c>Frame</c> owners) collapse into one taking
/// <see cref="Form"/>, because WinForms has a single window type (the ported <see cref="CDialog"/> is a form).</item>
/// </list>
/// <para><b>Print-screen helpers</b>: Java's <c>ADialog</c> has none — the print screen / screen shot actions live in
/// <c>ADialogDialog</c> (which calls <see cref="PrintScreenPainter"/> and <see cref="ScreenShot"/>) and both helpers are
/// ported; the only support-dialog member of <c>ADialog</c> is <see cref="CreateSupportEMail(Form?, string?, string?)"/>,
/// ported here.</para>
/// </remarks>
public static class ADialog
{
    /// <summary>
    /// Whether the nicer Adempiere dialog is used instead of a plain message box (Java <c>showDialog</c>).
    /// </summary>
    /// <remarks>The ported <see cref="ADialogDialog"/> cannot block (see the type remarks), so the flag is kept for API
    /// parity and the message box is always used.</remarks>
    public static bool ShowDialog = true;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ADialog));

    /// <summary>
    /// Shows a plain message with an explicit heading (Java <c>info(int, Container, String, String, String)</c>).
    /// </summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="clearHeading">the (already translated) title.</param>
    /// <param name="clearMessage">the (already translated) message.</param>
    /// <param name="clearText">additional text, or <see langword="null"/>.</param>
    public static void Info(int windowNo, IWin32Window? parent, string? clearHeading, string? clearMessage,
        string? clearText)
    {
        Log.Info(clearHeading + ": " + clearMessage + " " + clearText);
        var text = clearMessage ?? string.Empty;
        if (!string.IsNullOrEmpty(clearText))
        {
            text += "\n" + clearText;
        }

        Show(parent, clearHeading ?? string.Empty, text, MessageBoxIcon.Information);
    }

    /// <summary>Shows an information dialog (Java <c>info(int, Container, String, String)</c>).</summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="adMessage">message key or text.</param>
    /// <param name="message">additional message, or <see langword="null"/>.</param>
    public static void Info(int windowNo, IWin32Window? parent, string? adMessage, string? message)
    {
        Log.Info(adMessage + " - " + message);
        Show(windowNo, parent, Compose(adMessage, message), MessageBoxIcon.Information);
    }

    /// <summary>Shows an information dialog (Java <c>ADialog.info</c>).</summary>
    /// <param name="windowNo">window number (for the title).</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="adMessage">message text or <c>@AD_Message@</c> token.</param>
    public static void Info(int windowNo, IWin32Window? parent, string? adMessage)
        => Info(windowNo, parent, adMessage, null);

    /// <summary>Shows a warning dialog (Java <c>warn(int, Container, String, String)</c>).</summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="adMessage">message key or text.</param>
    /// <param name="message">additional message, or <see langword="null"/>.</param>
    public static void Warn(int windowNo, IWin32Window? parent, string? adMessage, string? message)
    {
        Log.Info(adMessage + " - " + message);
        Show(windowNo, parent, Compose(adMessage, message), MessageBoxIcon.Warning);
    }

    /// <summary>Shows a warning dialog (Java <c>ADialog.warn</c>).</summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="adMessage">message text or token.</param>
    public static void Warn(int windowNo, IWin32Window? parent, string? adMessage)
        => Warn(windowNo, parent, adMessage, null);

    /// <summary>Shows an error dialog (Java <c>error(int, Container, String, String)</c>).</summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="adMessage">message key or text.</param>
    /// <param name="message">additional message, or <see langword="null"/>.</param>
    public static void Error(int windowNo, IWin32Window? parent, string? adMessage, string? message)
    {
        Log.Info(adMessage + " - " + message);
        if (CLogMgt.IsLevelFinest())
        {
            Compiere.Util.Trace.PrintStack();
        }

        Show(windowNo, parent, Compose(adMessage, message), MessageBoxIcon.Error);
    }

    /// <summary>Shows an error dialog (Java <c>ADialog.error</c>).</summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="adMessage">message text or token.</param>
    public static void Error(int windowNo, IWin32Window? parent, string? adMessage)
        => Error(windowNo, parent, adMessage, null);

    /// <summary>Asks a question with OK/Cancel (Java <c>ask(int, Container, String, String)</c>).</summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="adMessage">message key or text.</param>
    /// <param name="message">additional message, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the user answered Yes.</returns>
    public static bool Ask(int windowNo, IWin32Window? parent, string? adMessage, string? message)
    {
        Log.Info(adMessage + " - " + message);
        //	"ExitApplication?" is asked from three different places (menu close, menu Exit action, window Exit action). The caller was not
        //	traceable from the log, so the stack is recorded for that message only — it makes an unexpected prompt identifiable.
        if (string.Equals(adMessage, "ExitApplication?", StringComparison.Ordinal))
        {
            Log.Info("ExitApplication? asked from: " + Environment.StackTrace);
        }

        var text = Compose(adMessage, message);
        var owner = Owner(parent);
        if (owner is null)
        {
            return MessageBox.Show(text, GetTitle(windowNo),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        return MessageBox.Show(owner, text, GetTitle(windowNo),
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    /// <summary>Asks a yes/no question (Java <c>ADialog.ask</c>).</summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="parent">owner window.</param>
    /// <param name="adMessage">message text or token.</param>
    /// <returns><see langword="true"/> when the user answered Yes.</returns>
    public static bool Ask(int windowNo, IWin32Window? parent, string? adMessage)
        => Ask(windowNo, parent, adMessage, null);

    /// <summary>
    /// Shows a parsed development message (Java <c>clear(int, Container, String)</c>).
    /// </summary>
    /// <param name="windowNo">window number (0 for no window).</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="parseString">the string to parse.</param>
    public static void Clear(int windowNo, IWin32Window? parent, string? parseString)
    {
        Log.Info("Dialog.clear: " + parseString);
        var ctx = Env.GetCtx();
        var parse = ParseContext(ctx, windowNo, parseString, false);
        if (parse.Length == 0)
        {
            parse = "ERROR parsing: " + parseString;
        }

        Show(parent, GetTitle(windowNo), "=> " + parse, MessageBoxIcon.Information);
    }

    /// <summary>
    /// Shows a parsed development message when a condition holds (Java <c>clear(int, Container, String, boolean)</c>).
    /// </summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="parseString">the string to parse.</param>
    /// <param name="condition">print only when <see langword="true"/>.</param>
    public static void Clear(int windowNo, IWin32Window? parent, string? parseString, bool condition)
    {
        if (!condition)
        {
            return;
        }

        Clear(windowNo, parent, parseString);
        if (windowNo == 0)
        {
            Log.Log(LogLevel.Severe, "WIndowNo == 0");
        }
    }

    /// <summary>Shows a parsed development message without a window (Java <c>clear(String)</c>).</summary>
    /// <param name="parseString">the string to parse.</param>
    public static void Clear(string? parseString) => Clear(0, null, parseString);

    /// <summary>
    /// Creates the support e-mail with the environment summary (Java <c>createSupportEMail</c>).
    /// </summary>
    /// <param name="owner">the owner window, or <see langword="null"/>.</param>
    /// <param name="subject">the subject.</param>
    /// <param name="message">the message preamble.</param>
    /// <remarks>The Java overloads for <c>Frame</c> and <c>Dialog</c> owners collapse into this one (see the type
    /// remarks).</remarks>
    public static void CreateSupportEMail(Form? owner, string? subject, string? message)
    {
        Log.Config("ADialog.createSupportEMail");
        var to = global::Compiere.Adempiere.GetSupportEMail();
        var from = MUser.Get(Env.GetCtx(), Env.GetAD_User_ID(Env.GetCtx()));

        //	Java: myMessage.append("\n"); CLogMgt.getInfo(myMessage); CLogMgt.getInfoDetail(myMessage, ctx);
        var body = new StringBuilder(message ?? string.Empty);
        _ = body.Append('\n');
        _ = body.Append(global::Compiere.Adempiere.GetSummary()).Append('\n');
        _ = body.Append(global::Compiere.Adempiere.GetJavaInfo()).Append('\n');
        _ = body.Append(global::Compiere.Adempiere.GetOSInfo()).Append('\n');
        //	Java: ModelValidationEngine.get().getInfoDetail(myMessage, Env.getCtx())
        _ = ModelValidationEngine.Get().GetInfoDetail(body, Env.GetCtx());

        //	Java keeps the dialog in an unused local; the ported EMailDialog shows itself in its constructor.
        _ = new EMailDialog(owner, Msg.GetMsg(Env.GetCtx(), "EMailSupport"),
            from, to, "Support: " + subject, body.ToString(), null);
    }

    /// <summary>Beeps (Java <c>beep</c>).</summary>
    public static void Beep() => System.Media.SystemSounds.Beep.Play();

    /// <summary>Builds the message of a translated key plus an optional additional text (Java's StringBuffer body).</summary>
    /// <param name="adMessage">the message key or text.</param>
    /// <param name="message">the additional message, or <see langword="null"/>.</param>
    /// <returns>the composed text.</returns>
    private static string Compose(string? adMessage, string? message)
    {
        var text = new StringBuilder();
        if (!string.IsNullOrEmpty(adMessage))
        {
            _ = text.Append(Msg.GetMsg(Env.GetCtx(), adMessage));
        }

        if (!string.IsNullOrEmpty(message))
        {
            _ = text.Append('\n').Append(message);
        }

        return text.ToString();
    }

    /// <summary>Renders one message box (Java's JOptionPane branch).</summary>
    /// <param name="windowNo">window number (for the title).</param>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="text">the message.</param>
    /// <param name="icon">icon to show.</param>
    private static void Show(int windowNo, IWin32Window? parent, string text, MessageBoxIcon icon)
        => Show(parent, GetTitle(windowNo), text, icon);

    /// <summary>Renders one message box with an explicit title.</summary>
    /// <param name="parent">owner window, or <see langword="null"/>.</param>
    /// <param name="title">the title.</param>
    /// <param name="text">the message.</param>
    /// <param name="icon">icon to show.</param>
    private static void Show(IWin32Window? parent, string title, string text, MessageBoxIcon icon)
    {
        var owner = Owner(parent);
        if (owner is null)
        {
            _ = MessageBox.Show(text, title, MessageBoxButtons.OK, icon);
            return;
        }

        _ = MessageBox.Show(owner, text, title, MessageBoxButtons.OK, icon);
    }

    /// <summary>
    /// Resolves the owner window: the caller's window, or the main window — Java's
    /// <c>Env.getParent(c)</c>/<c>Env.getWindow(WindowNo)</c> fallback.
    /// </summary>
    /// <param name="parent">the caller's window, or <see langword="null"/>.</param>
    /// <returns>the owner, or <see langword="null"/>.</returns>
    private static IWin32Window? Owner(IWin32Window? parent) => parent ?? AEnv.GetAMenu();

    /// <summary>Builds the dialog title like Java's <c>Env.getHeader(ctx, windowNo)</c>.</summary>
    /// <param name="windowNo">window number.</param>
    /// <returns>the title.</returns>
    private static string GetTitle(int windowNo) => Env.GetHeader(Env.GetCtx(), windowNo);

    /// <summary>
    /// Replaces <c>@token@</c> context variables (Java <c>Env.parseContext</c> with <c>ignoreUnparsable = false</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="value">the string to parse.</param>
    /// <param name="onlyWindow">when <see langword="true"/>, no defaults are used.</param>
    /// <returns>the parsed string, or <c>""</c> when a variable cannot be resolved.</returns>
    /// <remarks>
    /// A behaviour-verbatim copy of Java's overload with <c>ignoreUnparsable = false</c>, built on the ported
    /// <see cref="Env.GetContext"/> overloads — the same temporary substitute the other ported classes carry. Delete it once
    /// <see cref="Env"/> gains <c>ParseContext</c>.
    /// </remarks>
    private static string ParseContext(IDictionary<string, object?>? ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return string.Empty;
        }

        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            //	Odd number of tags — could be an email address.
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            _ = outStr.Append(inStr[..i]);	//	up to @
            inStr = inStr[(i + 1)..];		//	from first @

            var j = inStr.IndexOf('@');		//	next @
            if (j < 0)
            {
                Log.Severe("No second tag: " + inStr);
                return string.Empty;	//	no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow);	//	get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token);	//	get global context
            }

            if (ctxInfo.Length == 0)
            {
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return string.Empty;	//	token not found (Java's ignoreUnparsable = false)
            }

            _ = outStr.Append(ctxInfo);		//	replace context with Context
            inStr = inStr[(j + 1)..];		//	from second @
            i = inStr.IndexOf('@');
        }

        _ = outStr.Append(inStr);	//	add the rest of the string
        return outStr.ToString();
    }
}
