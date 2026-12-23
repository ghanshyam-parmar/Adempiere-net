using Compiere.Model;
using Compiere.Process;

namespace Adempiere.Spin.Process.Rpl.Imp;

/// <summary>
/// Runs the test hook of the configured import-processor type, used for the (Test Import Processor) process.
/// Port of <c>org.spin.process.rpl.imp.TestImportProcessor</c> (41 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process.rpl.imp</c> -&gt; C# namespace <see cref="Adempiere.Spin.Process.Rpl.Imp"/> (the
/// ported parent <see cref="TestImportProcessorAbstract"/> lives in the same namespace).</para>
/// <para>Line-for-line port. Language mappings: <c>doIt()</c> -&gt; the <see cref="SvrProcess"/> override
/// <c>DoIt</c>; <c>getCtx()</c>/<c>get_TrxName()</c> keep their Java names as <see cref="SvrProcess.GetCtx"/>/
/// <see cref="SvrProcess.Get_TrxName"/>; <c>getProcessorId()</c> -&gt;
/// <see cref="TestImportProcessorAbstract"/>'s <c>GetProcessorId</c>; <c>MIMPProcessor.get(...)</c> -&gt;
/// <see cref="MIMPProcessor.Get"/>; <c>ITestImportProcessor.test(...)</c> -&gt;
/// <see cref="ITestImportProcessor.Test"/>.</para>
/// <para><b>Absent model getter (documented substitution)</b>: Java's
/// <c>MIMPProcessor.getIMP_Processor_Type()</c> (a cached <c>MIMPProcessorType</c> lookup) is not declared by the
/// ported <see cref="MIMPProcessor"/>. The generated
/// <see cref="Compiere.Core.Domains.Models.X_IMP_Processor.IMP_Processor_Type_ID"/> column is used instead, and the
/// type is materialised through its ported constructor <c>new MIMPProcessorType(ctx, id, trxName)</c>, which loads
/// the same record the Java getter loaded; the Java cast <c>(MIMPProcessorType)</c> therefore disappears. This is the
/// same "constructor instead of cached factory" substitution the ported <c>AbstractExportFormat</c> documents for
/// <c>MPrintFormat.get(ctx, id, createNew)</c>.</para>
/// </remarks>
public class TestImportProcessor : TestImportProcessorAbstract
{
    /// <inheritdoc />
    protected override string? DoIt()
    {
        var importProcessor = MIMPProcessor.Get(GetCtx(), GetProcessorId(), Get_TrxName());
        var processorType = new MIMPProcessorType(GetCtx(), importProcessor.IMP_Processor_Type_ID, Get_TrxName());
        var testProcessor = processorType.GetProcessorTestInstance();
        if (testProcessor is not null)
        {
            testProcessor.Test(GetCtx(), importProcessor, Get_TrxName());
        }

        return "OK";
    }
}
