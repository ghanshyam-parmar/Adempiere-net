using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// An included role of another role (role hierarchy entry), with loop detection.
/// Port of <c>org.compiere.model.MRoleIncluded</c>.
/// </summary>
public class MRoleIncluded : X_AD_Role_Included
{
    /// <summary>Loads an included-role entry by ID.</summary>
    public MRoleIncluded(IDictionary<string, object?> ctx, int adRoleIncludedId, string? trxName = null)
        : base(ctx, adRoleIncludedId, trxName)
    {
    }

    /// <summary>Creates an included-role entry from the current reader row.</summary>
    public MRoleIncluded(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))
            == Get_ValueAsInt(GetColumnIndex("Included_Role_ID")))
        {
            throw new AdempiereException("@AD_Role_ID@ == @Included_Role_ID@");
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        if (newRecord || Is_ValueChanged(COLUMNNAME_Included_Role_ID))
        {
            var trace = new List<int>();
            if (HasLoop(Table_Name, COLUMNNAME_Included_Role_ID, COLUMNNAME_AD_Role_ID,
                    Get_ValueAsInt(GetColumnIndex("Included_Role_ID")), trace, Get_TrxName()))
            {
                var roles = new System.Text.StringBuilder();
                foreach (var roleId in trace)
                {
                    var role = MRole.Get(GetCtx(), roleId);
                    if (roles.Length > 0)
                    {
                        roles.Append(" - ");
                    }

                    roles.Append(role.Name);
                }

                throw new AdempiereException("Loop has detected " + roles);
            }
        }

        return true;
    }

    // TODO: refactor this method and move it into the DB class (as Java notes).
    private static bool HasLoop(string tableName, string idColumnName, string parentIdColumnName, int nodeId,
        List<int> trace, string? trxName)
    {
        var trace2 = new List<int>(trace);
        trace2.Add(nodeId);
        //
        var sql = "SELECT " + idColumnName + "," + parentIdColumnName + " FROM " + tableName
                  + " WHERE " + parentIdColumnName + "=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [nodeId], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var childId = reader.GetInt32(0);
                if (trace2.Contains(childId))
                {
                    trace.Clear();
                    trace.AddRange(trace2);
                    trace.Add(childId);
                    return true;
                }

                if (HasLoop(tableName, idColumnName, parentIdColumnName, childId, trace2, trxName))
                {
                    trace.Clear();
                    trace.AddRange(trace2);
                    return true;
                }
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql);
        }

        return false;
    }
}
