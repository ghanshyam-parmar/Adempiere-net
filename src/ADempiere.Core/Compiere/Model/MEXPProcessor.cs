using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Export processor configuration with typed parameter access.
/// Port of <c>org.compiere.model.MEXPProcessor</c>.
/// </summary>
/// <remarks>
/// Java's <c>getValueAsBoolean</c> is preserved as written: it requires <c>Util.isEmpty(value)</c> <b>and</b> the value
/// to equal <c>"Y"</c>/<c>"true"</c>, so it always returns <see langword="false"/> for non-empty values. That is the
/// behaviour of the original class, not a port defect.
/// </remarks>
public class MEXPProcessor : X_EXP_Processor
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MEXPProcessor));
    private static MEXPProcessor? processor;

    private List<MEXPProcessorParameter>? parameters;

    /// <summary>Clears the singleton instance.</summary>
    public void CleanInstance() => processor = null;

    /// <summary>Returns the cached processor instance, creating it when needed.</summary>
    public static MEXPProcessor Get(IDictionary<string, object?> ctx, int expProcessorId, string? trxName)
    {
        processor ??= new MEXPProcessor(ctx, expProcessorId, trxName);
        return processor;
    }

    /// <summary>Loads a processor by ID.</summary>
    public MEXPProcessor(IDictionary<string, object?> ctx, int expProcessorId, string? trxName = null)
        : base(ctx, expProcessorId, trxName)
    {
    }

    /// <summary>Creates a processor from the current reader row.</summary>
    public MEXPProcessor(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The processor parameters as generated parameter records.</summary>
    public X_EXP_ProcessorParameter[] GetEXP_ProcessorParameters(string? trxName)
    {
        GetProcessorParameters();
        return [.. parameters ?? []];
    }

    /// <summary>The processor parameters (cached).</summary>
    public List<MEXPProcessorParameter> GetProcessorParameters()
    {
        if (parameters is not null)
        {
            return parameters;
        }

        parameters = new Query(GetCtx(), I_EXP_ProcessorParameter.Table_Name,
                I_EXP_ProcessorParameter.COLUMNNAME_EXP_Processor_ID + " = ?", Get_TrxName())
            .SetParameters(EXP_Processor_ID)
            .SetOnlyActiveRecords(true)
            .List<MEXPProcessorParameter>();

        return parameters;
    }

    /// <summary>The parameter value as an integer, or 0.</summary>
    public int GetParameterAsInt(string? key)
    {
        var parameter = Find(key);
        if (parameter is not null && !Compiere.Util.Util.IsEmpty(parameter.ParameterValue))
        {
            if (int.TryParse(parameter.ParameterValue, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }

            Log.Warning("Invalid integer: " + parameter.ParameterValue);
        }

        return 0;
    }

    /// <summary>The parameter value as a string, or <see langword="null"/>.</summary>
    public string? GetParameterAsString(string? key) => Find(key)?.ParameterValue;

    /// <summary>The parameter value as a boolean (see the class remarks: always false in Java).</summary>
    public bool GetValueAsBoolean(string? key)
    {
        var parameter = Find(key);
        if (parameter is not null)
        {
            return Compiere.Util.Util.IsEmpty(parameter.ParameterValue)
                   && (parameter.ParameterValue == "Y" || parameter.ParameterValue == "true");
        }

        return false;
    }

    /// <summary>The parameter value as a decimal, or <see langword="null"/>.</summary>
    public decimal? GetValueAsBigDecimal(string? key)
    {
        var parameter = Find(key);
        if (parameter is not null && !Compiere.Util.Util.IsEmpty(parameter.ParameterValue))
        {
            if (decimal.TryParse(parameter.ParameterValue, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }

            Log.Warning("Invalid decimal: " + parameter.ParameterValue);
        }

        return null;
    }

    /// <summary>The parameter value as a date, or <see langword="null"/>.</summary>
    public DateTime? GetValueAsDate(string? key, string? pattern)
    {
        var parameter = Find(key);
        if (parameter is not null && !Compiere.Util.Util.IsEmpty(parameter.ParameterValue))
        {
            if (DateTime.TryParse(parameter.ParameterValue, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var value))
            {
                return value;
            }

            Log.Warning("Invalid date: " + parameter.ParameterValue);
        }

        return null;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        CleanInstance();
        return true;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        CleanInstance();
        return success;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MEXPProcessor [getEXP_Processor_ID()=" + EXP_Processor_ID + ", getName()=" + Name
           + ", getValue()=" + Value + "]";

    /// <summary>Finds the parameter with the given key.</summary>
    private MEXPProcessorParameter? Find(string? key)
        => GetProcessorParameters().FirstOrDefault(parameter => parameter.Value == key);
}
