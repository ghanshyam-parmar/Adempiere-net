using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Entity type (dictionary ownership marker).
/// Port of <c>org.compiere.model.MEntityType</c>.
/// </summary>
public class MEntityType : X_AD_EntityType
{
    /// <summary>First id that is not system maintained (1000000).</summary>
    private const int MaxAdEntityTypeId = 1000000;

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MEntityType));
    private static MEntityType[]? s_entityTypes;

    private bool isDeleteForced;

    /// <summary>Loads an entity type by ID.</summary>
    public MEntityType(IDictionary<string, object?> ctx, int adEntityTypeId, string? trxName = null)
        : base(ctx, adEntityTypeId, trxName)
    {
    }

    /// <summary>Creates an entity type from the current reader row.</summary>
    public MEntityType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns all active entity types (cached).</summary>
    public static MEntityType[] GetEntityTypes(IDictionary<string, object?> ctx)
    {
        if (s_entityTypes is not null)
        {
            return s_entityTypes;
        }

        var list = new Query(ctx, Table_Name, null, null)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(COLUMNNAME_AD_EntityType_ID)
            .List<MEntityType>();

        s_entityTypes = [.. list];
        Log.Finer("# " + s_entityTypes.Length);
        return s_entityTypes;
    }

    /// <summary>Returns the entity type with <paramref name="entityType"/>, or <see langword="null"/>.</summary>
    public static MEntityType? Get(IDictionary<string, object?> ctx, string? entityType)
    {
        foreach (var entity in GetEntityTypes(ctx))
        {
            if (entity.EntityType == entityType)
            {
                return entity;
            }
        }

        return null;
    }

    /// <summary>Returns the entity type codes.</summary>
    public static string[] GetEntityTypeStrings(IDictionary<string, object?> ctx)
    {
        var entityTypes = GetEntityTypes(ctx);
        var retValue = new string[entityTypes.Length];
        for (var i = 0; i < entityTypes.Length; i++)
        {
            retValue[i] = entityTypes[i].EntityType?.Trim() ?? "";
        }

        Log.Finer(string.Join(",", retValue));
        return retValue;
    }

    /// <summary>Returns the distinct classpaths of all entity types.</summary>
    public static string[] GetClasspaths(IDictionary<string, object?> ctx)
    {
        var entityTypes = GetEntityTypes(ctx);
        var list = new List<string>();

        foreach (var entity in entityTypes)
        {
            var classpath = entity.Classpath;
            if (string.IsNullOrEmpty(classpath))
            {
                continue;
            }

            foreach (var token in classpath.Split([';', ',', ' ', '\t', '\n', '\r', '\f'], StringSplitOptions.RemoveEmptyEntries))
            {
                if (!list.Contains(token))
                {
                    list.Add(token);
                }
            }
        }

        Log.Finer(string.Join(",", list));
        return [.. list];
    }

    /// <summary>Returns the distinct model packages, starting with the default.</summary>
    public static string[] GetModelPackages(IDictionary<string, object?> ctx)
    {
        var entityTypes = GetEntityTypes(ctx);
        var list = new List<string> { "adempiere.model" }; // default

        foreach (var entity in entityTypes)
        {
            var modelPackage = entity.ModelPackage;
            if (string.IsNullOrEmpty(modelPackage))
            {
                continue;
            }

            foreach (var token in modelPackage.Split([';', ',', ' ', '\t', '\n', '\r', '\f'], StringSplitOptions.RemoveEmptyEntries))
            {
                if (!list.Contains(token))
                {
                    list.Add(token);
                }
            }
        }

        Log.Finer(string.Join(",", list));
        return [.. list];
    }

    /// <summary>Sets the delete-forced flag.</summary>
    public void SetIsDeleteForced(bool deleteForced) => isDeleteForced = deleteForced;

    /// <summary>Whether deletion is forced.</summary>
    public bool IsDeleteForced() => isDeleteForced;

    /// <summary>Whether the entity type is system maintained (id below the threshold).</summary>
    public bool IsSystemMaintained() => AD_EntityType_ID < MaxAdEntityTypeId;

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (!newRecord)
        {
            var id = AD_EntityType_ID;
            var systemMaintained = id is 10 or 20; // C/D
            if (systemMaintained)
            {
                Log.SaveError("Error", "You cannot modify a System maintained entity");
                return false;
            }

            if (Is_ValueChanged("EntityType"))
            {
                Log.SaveError("Error", "You cannot modify EntityType");
                return false;
            }

            if (IsSystemMaintained()
                && (Is_ValueChanged("Name") || Is_ValueChanged("Description")
                    || Is_ValueChanged("Help") || Is_ValueChanged("IsActive")))
            {
                Log.SaveError("Error", "You cannot modify Name,Description,Help");
                return false;
            }
        }

        s_entityTypes = null; // reset
        return true;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        // Allow deleting entities when forced.
        if (IsDeleteForced())
        {
            s_entityTypes = null; // reset
            return true;
        }

        if (IsSystemMaintained())
        {
            Log.SaveError("Error", "You cannot delete a System maintained entity");
            return false;
        }

        s_entityTypes = null; // reset
        return true;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_entityTypes = null;
}
