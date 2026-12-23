using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// GL category.
/// Port of <c>org.compiere.model.MGLCategory</c>.
/// </summary>
/// <remarks>
/// The category-type constants are declared here because the generator does not emit reference-list constants for
/// <c>GL_Category.CategoryType</c>; the values match Java's <c>X_GL_Category</c>.
/// </remarks>
public class MGLCategory : X_GL_Category
{
    /// <summary>Category type: manual.</summary>
    public const string CATEGORYTYPE_Manual = "M";

    /// <summary>Category type: system generated.</summary>
    public const string CATEGORYTYPE_SystemGenerated = "S";

    private static readonly CCache<int, MGLCategory> s_cache = new("GL_Category", 5);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MGLCategory));

    /// <summary>Returns the cached GL category, loading it when needed.</summary>
    public static MGLCategory Get(IDictionary<string, object?> ctx, int glCategoryId)
    {
        var cached = s_cache.Get(glCategoryId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MGLCategory(ctx, glCategoryId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(glCategoryId, retValue);
        }

        return retValue;
    }

    /// <summary>The default category of a type (or the first default), or <see langword="null"/>.</summary>
    public static MGLCategory? GetDefault(IDictionary<string, object?> ctx, string? categoryType)
    {
        MGLCategory? retValue = null;
        const string Sql = "SELECT * FROM GL_Category WHERE AD_Client_ID=? AND IsDefault='Y'";

        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { Env.GetAD_Client_ID(ctx) });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var temp = new MGLCategory(ctx, reader, null);
                if (categoryType is not null && categoryType == temp.CategoryType)
                {
                    retValue = temp;
                    break;
                }

                retValue ??= temp;
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        return retValue;
    }

    /// <summary>The default system-generated category, creating it when missing.</summary>
    public static MGLCategory GetDefaultSystem(IDictionary<string, object?> ctx)
    {
        var retValue = GetDefault(ctx, CATEGORYTYPE_SystemGenerated);
        if (retValue is null || retValue.CategoryType != CATEGORYTYPE_SystemGenerated)
        {
            retValue = new MGLCategory(ctx, 0, null);
            retValue.Name = "Default System";
            retValue.CategoryType = CATEGORYTYPE_SystemGenerated;
            retValue.IsDefault = "Y";
            if (!retValue.Save())
            {
                throw new InvalidOperationException("Could not save default system GL Category");
            }
        }

        return retValue;
    }

    /// <summary>Loads a GL category by ID.</summary>
    public MGLCategory(IDictionary<string, object?> ctx, int glCategoryId, string? trxName = null)
        : base(ctx, glCategoryId, trxName)
    {
        if (glCategoryId == 0)
        {
            CategoryType = CATEGORYTYPE_Manual;
            IsDefault = "N";
        }
    }

    /// <summary>Creates a GL category from the current reader row.</summary>
    public MGLCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString()
        => "MGLCategory[" + GetID()
           + ", Name=" + Name
           + ", IsDefault=" + IsDefault
           + ", IsActive=" + IsActive
           + ", CategoryType=" + CategoryType
           + "]";
}
