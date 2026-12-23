using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Document base type, resolved per document type/table.
/// Port of <c>org.compiere.model.MDocBaseType</c>.
/// </summary>
public class MDocBaseType : X_C_DocBaseType
{
    private static readonly CCache<string, MDocBaseType> acct_cache = new(Table_Name, 20);
    private static readonly CCache<int, MDocBaseType> doc_cache = new(Table_Name, 20);
    private static readonly CCache<string, MDocBaseType> cache = new(Table_Name, 20);

    /// <summary>Loads a document base type by ID.</summary>
    public MDocBaseType(IDictionary<string, object?> ctx, int cDocBaseTypeId, string? trxName = null)
        : base(ctx, cDocBaseTypeId, trxName)
    {
    }

    /// <summary>Creates a document base type from the current reader row.</summary>
    public MDocBaseType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The base type of a document type for a table, or <see langword="null"/>.</summary>
    public static MDocBaseType? Get(int cDocTypeId, int adTableId)
    {
        var key = cDocTypeId + "_" + adTableId;
        var docBaseType = acct_cache.Get(key);
        var parameters = new List<object?>();
        if (docBaseType is null)
        {
            var whereClause = "AD_Table_ID = ? ";
            parameters.Add(adTableId);
            if (cDocTypeId > 0)
            {
                whereClause += "AND EXISTS (SELECT 1 "
                               + "FROM C_DocType dt "
                               + "WHERE ((C_DocBaseType.C_DocBaseType_ID = dt.C_DocBaseType_ID) "
                               + "OR (dt.C_DocBaseType_ID IS NULL AND C_DocBaseType.DocBaseType = dt.DocBaseType))"
                               + "AND dt.C_DocType_ID = ?)";
                parameters.Add(cDocTypeId);
            }

            docBaseType = new Query(Env.GetCtx(), Table_Name, whereClause, null)
                .SetParameters(parameters)
                .SetOrderBy("IsDefault DESC")
                .First<MDocBaseType>();
            if (docBaseType is not null)
            {
                acct_cache.Put(key, docBaseType);
            }
        }

        return docBaseType;
    }

    /// <summary>The base type by ID, or <see langword="null"/>.</summary>
    public static MDocBaseType? Get(int cDocBaseTypeId) => Get(cDocBaseTypeId, (string?)null);

    /// <summary>The base type by ID, or <see langword="null"/>.</summary>
    public static MDocBaseType? Get(int cDocBaseTypeId, string? trxName)
    {
        var docBaseType = doc_cache.Get(cDocBaseTypeId);
        if (docBaseType is null)
        {
            const string WhereClause = "C_DocBaseType_ID = ? ";
            docBaseType = new Query(Env.GetCtx(), Table_Name, WhereClause, trxName)
                .SetParameters(cDocBaseTypeId)
                .First<MDocBaseType>();
            if (docBaseType is not null)
            {
                doc_cache.Put(cDocBaseTypeId, docBaseType);
            }
        }

        return docBaseType;
    }

    /// <summary>The base type by value, or <see langword="null"/>.</summary>
    public static MDocBaseType? Get(string? docBaseType) => Get(docBaseType, (string?)null);

    /// <summary>The base type by value, or <see langword="null"/>.</summary>
    public static MDocBaseType? Get(string? docBaseType, string? trxName)
    {
        var result = cache.Get(docBaseType ?? "");
        if (result is null)
        {
            const string WhereClause = "DocBaseType = ? ";
            result = new Query(Env.GetCtx(), Table_Name, WhereClause, trxName)
                .SetParameters(docBaseType ?? "")
                .SetOrderBy("IsDefault DESC")
                .First<MDocBaseType>();
            if (result is not null)
            {
                cache.Put(docBaseType ?? "", result);
            }
        }

        return result;
    }
}
