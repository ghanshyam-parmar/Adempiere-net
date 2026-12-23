using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Message (translated text) from <c>AD_Message</c>.
/// Port of <c>org.compiere.model.MMessage</c>.
/// </summary>
public class MMessage : X_AD_Message
{
    private static readonly CCache<string, MMessage> s_cache = new("AD_Message", 100);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MMessage));

    /// <summary>Loads a message by ID.</summary>
    public MMessage(IDictionary<string, object?> ctx, int adMessageId, string? trxName = null)
        : base(ctx, adMessageId, trxName)
    {
    }

    /// <summary>Creates a message from the current reader row.</summary>
    public MMessage(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the message with the given value (code), or <see langword="null"/>.</summary>
    public static MMessage? Get(IDictionary<string, object?> ctx, string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        var retValue = s_cache.Get(value!);

        if (retValue is null)
        {
            const string Sql = "SELECT * FROM AD_Message WHERE Value=?";
            try
            {
                using var statement = DB.PrepareStatement(Sql, new object?[] { value });
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    retValue = new MMessage(ctx, reader, null);
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, "get", ex);
            }

            if (retValue is not null)
            {
                s_cache.Put(value!, retValue);
            }
        }

        return retValue;
    }

    /// <summary>Returns the message with the given ID.</summary>
    public static MMessage Get(IDictionary<string, object?> ctx, int adMessageId)
    {
        var key = adMessageId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var retValue = s_cache.Get(key);
        if (retValue is null)
        {
            retValue = new MMessage(ctx, adMessageId, null);
            s_cache.Put(key, retValue);
        }

        return retValue;
    }

    /// <summary>Returns the ID of the message with the given value, or 0.</summary>
    public static int GetAD_Message_ID(IDictionary<string, object?> ctx, string? value)
        => Get(ctx, value)?.AD_Message_ID ?? 0;

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_cache.Clear();
}
