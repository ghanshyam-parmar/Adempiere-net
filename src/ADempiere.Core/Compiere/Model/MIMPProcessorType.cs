using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Import-processor type; instantiates the configured test processor class.
/// Port of <c>org.compiere.model.MIMPProcessorType</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java's <c>Class.forName(...).newInstance()</c> plus <c>isAssignableFrom</c> becomes
/// <see cref="Type.GetType(string)"/> + <see cref="Type.IsAssignableTo(Type)"/> + <see cref="Activator.CreateInstance(Type)"/>.
/// </remarks>
public class MIMPProcessorType : X_IMP_Processor_Type
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MIMPProcessorType));

    /// <summary>Loads an import-processor type by ID.</summary>
    public MIMPProcessorType(IDictionary<string, object?> ctx, int expProcessorTypeId, string? trxName = null)
        : base(ctx, expProcessorTypeId, trxName)
    {
    }

    /// <summary>Creates an import-processor type from the current reader row.</summary>
    public MIMPProcessorType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>A new instance of the configured test processor.</summary>
    public ITestImportProcessor GetProcessorTestInstance()
    {
        try
        {
            var type = Type.GetType(JavaClass ?? "");
            if (type is not null && type.IsAssignableTo(typeof(ITestImportProcessor)))
            {
                return (ITestImportProcessor)Activator.CreateInstance(type)!;
            }

            throw new AdempiereException("@UnsupportedClass@");
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, e.ToString());
            throw;
        }
    }
}
