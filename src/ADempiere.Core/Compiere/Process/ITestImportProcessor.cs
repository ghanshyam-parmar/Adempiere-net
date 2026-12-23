using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Test hook for import processors.
/// Port of <c>org.compiere.process.ITestImportProcessor</c>.
/// </summary>
public interface ITestImportProcessor
{
    /// <summary>Runs the import processor in test mode.</summary>
    void Test(IDictionary<string, object?> ctx, MIMPProcessor importProcessor, string? trxName);
}
