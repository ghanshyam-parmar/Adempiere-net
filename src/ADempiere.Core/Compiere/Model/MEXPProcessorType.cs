using Adempiere.Core.Domains.Models;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Export-processor type; instantiates the configured processor class.
/// Port of <c>org.compiere.model.MEXPProcessorType</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java's <c>Class.forName(...).newInstance()</c> becomes
/// <see cref="Type.GetType(string)"/> + <see cref="Activator.CreateInstance(Type)"/> over the assembly-qualified name
/// stored in the record.
/// </remarks>
public class MEXPProcessorType : X_EXP_Processor_Type
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MEXPProcessorType));

    /// <summary>Loads a processor type by ID.</summary>
    public MEXPProcessorType(IDictionary<string, object?> ctx, int expProcessorTypeId, string? trxName = null)
        : base(ctx, expProcessorTypeId, trxName)
    {
    }

    /// <summary>Creates a processor type from the current reader row.</summary>
    public MEXPProcessorType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>A new instance of the configured processor.</summary>
    public IExportProcessorDefinition GetProcessorInstance()
    {
        try
        {
            var type = Type.GetType(JavaClass ?? "")
                       ?? throw new InvalidOperationException("Class not found: " + JavaClass);
            return (IExportProcessorDefinition)Activator.CreateInstance(type)!;
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, e.ToString());
            throw;
        }
    }
}
