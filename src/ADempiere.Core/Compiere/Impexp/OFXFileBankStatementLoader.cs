using Compiere.Model;

namespace Compiere.Impexp;

/// <summary>
/// Loader for OFX bank statements (file based).
/// Port of <c>org.compiere.impexp.OFXFileBankStatementLoader</c> (88 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; Java package <c>org.compiere.impexp</c> → C#
/// namespace <see cref="Compiere.Impexp"/> (the namespace of the ported <c>Compiere\Impexp\OFXBankStatementHandler.cs</c>),
/// so it belongs in <c>Compiere\Impexp\OFXFileBankStatementLoader.cs</c> after the lead relocates it. The Java class is
/// <c>public final</c> → C# <see langword="sealed"/>.</para>
/// <para><b>Line-for-line port of the two Java methods.</b> Documented substitutions:</para>
/// <list type="bullet">
/// <item><c>java.io.FileInputStream</c> → <see cref="FileStream"/> in <see cref="FileMode.Open"/>/
/// <see cref="FileAccess.Read"/>: it throws <see cref="FileNotFoundException"/> for a missing file, exactly like
/// <c>new FileInputStream(String)</c>, and that exception lands in the same <c>catch (Exception)</c> block.
/// <c>m_stream</c> stays a <see cref="FileStream"/>? local, as in Java.</item>
/// <item><c>controller.getLocalFileName()</c>/<c>getFileName()</c> are the ported controller's
/// <see cref="MBankStatementLoader.GetLocalFileName"/> and the generated
/// <see cref="Compiere.Core.Domains.Models.X_C_BankStatementLoader.FileName"/> property.</item>
/// <item><b>Controller parameter type</b>: Java's <c>init(MBankStatementLoader controller)</c> names the
/// <c>org.compiere.model.MBankStatementLoader</c> PO. The ported <see cref="BankStatementLoaderInterface"/> declares
/// <c>Init(IBankStatementLoaderController)</c> because that was the narrow contract written while the PO was still
/// unported. The PO is now ported (<see cref="MBankStatementLoader : IBankStatementLoaderController"/>), so the port
/// keeps the interface signature and narrows the reference back to <see cref="MBankStatementLoader"/> - exactly the
/// substitution the interface's own remarks prescribe and the ported <c>Adempiere.Spin.Util.Impexp.BankStatementHandler</c>
/// already applies. A controller that is not an <see cref="MBankStatementLoader"/> cannot supply a file name; the file
/// attempt is then skipped and the base initialization decides, whereas Java would have a compile-time-guaranteed
/// <c>MBankStatementLoader</c>.</item>
/// <item><b>Base <c>init</c></b>: Java's <c>super.init(controller)</c> is the protected
/// <c>OFXBankStatementHandler.init(MBankStatementLoader)</c>. The port's base method is the protected
/// <c>Init(IBankStatementLoaderController?)</c> (its SAX-parser setup is omitted and already documented there), so
/// <c>base.Init(controller)</c> is called. Because the port's override takes exactly the same parameter types as the
/// protected base method, the member is a C# hiding declaration and is marked <see langword="new"/>; the Java
/// <c>@Override</c>-like relationship is preserved by the explicit <c>base.Init</c> call.</item>
/// <item><b>Omitted method - <c>characters(char[], int, int)</c></b>: Java overrides the SAX callback
/// <c>characters(char ch[], int start, int length)</c> and only forwards to <c>super.characters(...)</c> (its own comment
/// says there is nothing additional to do for a file import). The port's <see cref="OFXBankStatementHandler"/> does not
/// go through SAX at all - it parses with <c>XDocument</c>, and its <c>Characters</c> member is explicitly dropped with
/// that reason in its own remarks - so there is no callback to override and nothing to forward. The Java method is a pure
/// pass-through, so its omission changes no behaviour; this is the only Java member not carried.</item>
/// <item><c>m_errorMessage</c>/<c>m_errorDescription</c> are the protected fields of the ported handler (both
/// <see cref="string"/>, initialized to <c>""</c>); <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.
/// <c>throws SAXException</c> on <c>characters</c> disappears with the method (C# has no checked exceptions anyway).</item>
/// </list>
/// <para>Everything else - the file-name precedence (process parameter first, loader configuration second), the
/// <c>super.init</c> ordering, the <c>null</c>-stream guard, <c>attachInput</c>, and the
/// <c>"ErrorReadingData"</c>/localized-message error assignment - is ported in the Java order.</para>
/// </remarks>
public sealed class OFXFileBankStatementLoader : OFXBankStatementHandler, BankStatementLoaderInterface
{
    /// <summary>
    /// Initializes the loader with the file named by the controller.
    /// </summary>
    /// <param name="controller">Reference to the controller object (Java <c>MBankStatementLoader</c>).</param>
    /// <returns>Initialized successfully.</returns>
    public new bool Init(IBankStatementLoaderController controller)
    {
        var result = false;
        FileStream? m_stream = null;
        try
        {
            //	Java's parameter type is MBankStatementLoader; see the type remarks for this narrowing.
            var bankStatementLoader = controller as MBankStatementLoader;
            //	Try to open the file specified as a process parameter
            if (bankStatementLoader is not null && bankStatementLoader.GetLocalFileName() is not null)
            {
                m_stream = new FileStream(bankStatementLoader.GetLocalFileName()!, FileMode.Open, FileAccess.Read);
            }
            //	Try to open the file specified as part of the loader configuration
            else if (bankStatementLoader is not null && bankStatementLoader.FileName is not null)
            {
                m_stream = new FileStream(bankStatementLoader.FileName, FileMode.Open, FileAccess.Read);
            }

            if (!base.Init(controller))
            {
                return result;
            }

            if (m_stream is null)
            {
                return result;
            }

            result = AttachInput(m_stream);
        }
        catch (Exception e)
        {
            m_errorMessage = "ErrorReadingData";
            m_errorDescription = e.Message;
        }

        return result;
    } //	Init
} //	OFXFileBankStatementLoader
