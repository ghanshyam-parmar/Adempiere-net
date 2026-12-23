using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Import processor configuration with typed parameter access.
/// Port of <c>org.compiere.model.MIMPProcessor</c>.
/// </summary>
public class MIMPProcessor : X_IMP_Processor, AdempiereProcessor
{
    /// <summary>Frequency type: hour.</summary>
    public const string FREQUENCYTYPE_Hour = "H";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MIMPProcessor));
    private static MIMPProcessor? processor;

    private List<MIMPProcessorParameter>? parameters;

    /// <summary>Clears the singleton instance.</summary>
    public void CleanInstance() => processor = null;

    /// <summary>Returns the cached processor instance, creating it when needed.</summary>
    public static MIMPProcessor Get(IDictionary<string, object?> ctx, int impProcessorId, string? trxName)
    {
        processor ??= new MIMPProcessor(ctx, impProcessorId, trxName);
        return processor;
    }

    /// <summary>Loads an import processor by ID.</summary>
    public MIMPProcessor(IDictionary<string, object?> ctx, int importProcessorId, string? trxName = null)
        : base(ctx, importProcessorId, trxName)
    {
        if (importProcessorId == 0)
        {
            Name = "Default Import Processor";
            FrequencyType = FREQUENCYTYPE_Hour;
            Frequency = 1;
            KeepLogDays = 7;
        }
    }

    /// <summary>Creates an import processor from the current reader row.</summary>
    public MIMPProcessor(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The next run, optionally re-read from the database.</summary>
    public DateTime? GetDateNextRun(bool requery)
    {
        if (requery)
        {
            Load(Get_TrxName());
        }

        return DateNextRun;
    }

    /// <summary>The processor logs, newest first.</summary>
    public AdempiereProcessorLog[] GetLogs()
    {
        var list = new List<MIMPProcessorLog>();
        var sql = "SELECT * "
                  + "FROM " + X_IMP_ProcessorLog.Table_Name + " "
                  + "WHERE " + X_IMP_Processor.COLUMNNAME_IMP_Processor_ID + "=? "
                  + "ORDER BY Created DESC";
        try
        {
            using var statement = DB.PrepareStatement(sql,
                new object?[] { Get_ValueAsInt(GetColumnIndex("IMP_Processor_ID")) }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MIMPProcessorLog(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    }

    /// <summary>Deletes logs older than the retention period, returning the count.</summary>
    public int DeleteLog()
    {
        var keepLogDays = Get_ValueAsInt(GetColumnIndex("KeepLogDays"));
        if (keepLogDays < 1)
        {
            return 0;
        }

        var sql = "DELETE FROM "
                  + X_IMP_ProcessorLog.Table_Name + " "
                  + "WHERE " + X_IMP_ProcessorLog.COLUMNNAME_IMP_Processor_ID + "="
                  + Get_ValueAsInt(GetColumnIndex("IMP_Processor_ID"))
                  + " AND (Created+" + keepLogDays + ") < CURRENT_TIMESTAMP";
        return DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
    }

    /// <summary>The server id.</summary>
    public string GetServerID() => "ReplicationProcessor" + GetID();

    /// <summary>The active import processors.</summary>
    public static MIMPProcessor[] GetActive(IDictionary<string, object?> ctx)
    {
        var list = new List<MIMPProcessor>();
        var sql = "SELECT * FROM " + X_IMP_Processor.Table_Name + " WHERE IsActive='Y'";
        try
        {
            using var statement = DB.PrepareStatement(sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MIMPProcessor(ctx, reader, null));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    }

    /// <summary>The processor parameters as generated parameter records.</summary>
    public X_IMP_ProcessorParameter[] GetIMP_ProcessorParameters(string? trxName)
    {
        GetProcessorParameters();
        return [.. parameters ?? []];
    }

    /// <summary>The processor parameters (cached).</summary>
    public List<MIMPProcessorParameter> GetProcessorParameters()
    {
        if (parameters is not null)
        {
            return parameters;
        }

        parameters = new Query(GetCtx(), I_IMP_ProcessorParameter.Table_Name,
                I_IMP_ProcessorParameter.COLUMNNAME_IMP_Processor_ID + " = ?", Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("IMP_Processor_ID")))
            .SetOnlyActiveRecords(true)
            .List<MIMPProcessorParameter>();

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

    /// <summary>The parameter value as a boolean (see remarks: always false in Java).</summary>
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
        => "MIMPProcessor [getIMP_Processor_ID()=" + Get_ValueAsInt(GetColumnIndex("IMP_Processor_ID"))
           + ", getName()=" + Name
           + ", getValue()=" + Value + "]";

    private MIMPProcessorParameter? Find(string? key)
        => GetProcessorParameters().FirstOrDefault(parameter => parameter.Value == key);

    // Explicit implementations because the generated class exposes these as properties.
    int AdempiereProcessor.GetAD_Client_ID() => AD_Client_ID;

    string? AdempiereProcessor.GetName() => Name;

    string? AdempiereProcessor.GetDescription() => Description;

    IDictionary<string, object?> AdempiereProcessor.GetCtx() => GetCtx();

    string? AdempiereProcessor.GetFrequencyType() => FrequencyType;

    int AdempiereProcessor.GetFrequency() => Frequency;

    void AdempiereProcessor.SetDateNextRun(DateTime? dateNextRun) => Set_ValueNoCheck("DateNextRun", dateNextRun);

    DateTime? AdempiereProcessor.GetDateLastRun() => Get_ValueAsDateTime(GetColumnIndex("DateLastRun"));

    void AdempiereProcessor.SetDateLastRun(DateTime? dateLastRun) => Set_ValueNoCheck("DateLastRun", dateLastRun);

    bool AdempiereProcessor.Save() => Save();

    void AdempiereProcessor.SaveEx() => SaveEx();

    void AdempiereProcessor.Set_TrxName(string? trxName) => Set_TrxName(trxName);

    AdempiereProcessorLog[]? AdempiereProcessor.GetLogs() => GetLogs();

    string? AdempiereProcessor.GetServerID() => GetServerID();
}
