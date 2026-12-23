using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Base implementation of the "open documents by document number" search.
/// Port of <c>org.compiere.model.AbstractDocumentSearch</c>.
/// </summary>
public abstract class AbstractDocumentSearch
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AbstractDocumentSearch));

    /// <summary>Whether a window was opened by the last search.</summary>
    protected bool windowOpened;

    /// <summary>Searches documents by document number and opens the matching window(s).</summary>
    public bool OpenDocumentsByDocumentNo(string? searchString)
    {
        windowOpened = false;

        Log.Fine("Search started with String: " + searchString);

        // Check if/how many transaction codes are used.
        if (!string.IsNullOrEmpty(searchString))
        {
            var codes = searchString.Trim().Replace("  ", " ").Split(' ');
            var codeList = new List<string>();
            var codeSearch = true;
            searchString = "";

            // Analyze string to separate transaction codes from search string.
            for (var i = 0; i < codes.Length; i++)
            {
                try
                {
                    var s = codes[i];
                    if (MSearchDefinition.IsValidTransactionCode(s) && codeSearch)
                    {
                        codeList.Add(s);
                    }
                    else
                    {
                        // Build the search string with eventually appearing whitespaces.
                        codeSearch = false;
                        searchString += s;
                        if (i != codes.Length - 1)
                        {
                            searchString += " ";
                        }
                    }
                }
                catch (Exception e)
                {
                    Log.Log(LogLevel.Severe, e.ToString());
                }
            }

            // Start the search for every single code.
            if (codeList.Count > 0)
            {
                foreach (var code in codeList)
                {
                    Log.Fine("Search with Transaction: '" + code + "' for: '" + searchString + "'");
                    GetID(code, searchString);
                }
            }
            else
            {
                Log.Fine("Search without Transaction: " + searchString);
                GetID(null, searchString);
            }
        }
        else
        {
            Log.Fine("Search String is invalid");
        }

        return windowOpened;
    }

    private void GetID(string? transactionCode, string? searchString)
    {
        var ctx = Env.GetCtx();
        var role = MRole.Get(ctx, Env.GetAD_Role_ID(ctx), Env.GetAD_User_ID(ctx), true);

        try
        {
            foreach (var msd in MSearchDefinition.GetForCode(transactionCode))
            {
                var table = new MTable(Env.GetCtx(), msd.AD_Table_ID, null);
                var tableName = table.GetTableName() ?? "";
                string? sqlSO = null;
                string? sqlPO = null;
                // SearchDefinition with a given table and column.
                if (MSearchDefinition.SEARCHTYPE_TABLE.Equals(msd.SearchType))
                {
                    var column = new MColumn(Env.GetCtx(), msd.AD_Column_ID, null);
                    sqlSO = "SELECT " + tableName + "_ID FROM " + tableName + " ";
                    // Search for an integer.
                    if (MSearchDefinition.DATATYPE_INTEGER.Equals(msd.DataType))
                    {
                        sqlSO += "WHERE " + column.GetColumnName() + "=?";
                    }
                    else // search for a string
                    {
                        sqlSO += "WHERE UPPER(" + column.GetColumnName() + ") LIKE UPPER(?)";
                    }

                    if (msd.PO_Window_ID != 0)
                    {
                        sqlPO = sqlSO + " AND IsSOTrx='N'";
                        sqlSO += " AND IsSOTrx='Y'";
                    }

                    using var stmtSO = DB.PrepareStatement(sqlSO!, GetIntParameters(msd, searchString));
                    using var stmtPO = sqlPO is null ? null : DB.PrepareStatement(sqlPO!, GetIntParameters(msd, searchString));
                    // Search for an integer.
                    if (MSearchDefinition.DATATYPE_INTEGER.Equals(msd.DataType))
                    {
                        // parameters already bound
                    }
                    else if (MSearchDefinition.DATATYPE_STRING.Equals(msd.DataType))
                    {
                        // parameters already bound
                    }

                    if (stmtSO is not null)
                    {
                        Log.Fine("SQL Sales: " + sqlSO);
                        var idSO = new List<int>();
                        using (var rsSO = stmtSO.ExecuteReader())
                        {
                            while (rsSO.Read())
                            {
                                idSO.Add(rsSO.GetInt32(0));
                            }
                        }

                        if (role.GetWindowAccess(msd.AD_Window_ID) is not null)
                        {
                            Log.Fine("Open Window: " + msd.AD_Window_ID + " / Table: "
                                     + table.GetTableName() + " / Number of Results: " + idSO.Count);
                            if (idSO.Count == 0 && string.IsNullOrWhiteSpace(searchString))
                            {
                                // No search string - open the window with new record.
                                idSO.Add(0);
                            }

                            OpenWindow(idSO, tableName, msd.AD_Window_ID);
                        }
                        else
                        {
                            Log.Warning("Role is not allowed to view this window");
                        }
                    }

                    if (stmtPO is not null)
                    {
                        Log.Fine("SQL Purchase: " + sqlPO);
                        var idPO = new List<int>();
                        using (var rsPO = stmtPO.ExecuteReader())
                        {
                            while (rsPO.Read())
                            {
                                idPO.Add(rsPO.GetInt32(0));
                            }
                        }

                        if (role.GetWindowAccess(msd.PO_Window_ID) is not null)
                        {
                            Log.Fine("Open Window: " + msd.PO_Window_ID + " / Table: "
                                     + table.GetTableName() + " / Number of Results: " + idPO.Count);
                            OpenWindow(idPO, tableName, msd.PO_Window_ID);
                        }
                        else
                        {
                            Log.Warning("Role is not allowed to view this window");
                        }
                    }
                }
                // SearchDefinition with a special query.
                else if (MSearchDefinition.SEARCHTYPE_QUERY.Equals(msd.SearchType))
                {
                    sqlSO = msd.Query;
                    // Count '?' in statement.
                    var count = 1 + (sqlSO?.Count(c => c == '?') ?? 0);
                    var parameters = new List<object?>();
                    for (var i = 1; i < count; i++)
                    {
                        parameters.Add(MSearchDefinition.DATATYPE_INTEGER.Equals(msd.DataType)
                            ? Convert.ToInt32(new string((searchString ?? "").Where(char.IsDigit).ToArray()))
                            : searchString);
                    }

                    using var stmtSO = DB.PrepareStatement(sqlSO!, parameters);
                    if (stmtSO is not null)
                    {
                        Log.Fine("SQL Sales: " + sqlSO);
                        var idSO = new List<int>();
                        using (var rsSO = stmtSO.ExecuteReader())
                        {
                            while (rsSO.Read())
                            {
                                idSO.Add(rsSO.GetInt32(0));
                            }
                        }

                        if (role.GetWindowAccess(msd.AD_Window_ID) is not null)
                        {
                            Log.Fine("Open Window: " + msd.AD_Window_ID + " / Table: "
                                     + table.GetTableName() + " / Number of Results: " + idSO.Count);
                            if (idSO.Count == 0 && string.IsNullOrWhiteSpace(searchString))
                            {
                                idSO.Add(0);
                            }

                            OpenWindow(idSO, tableName, msd.AD_Window_ID);
                        }
                        else
                        {
                            Log.Warning("Role is not allowed to view this window");
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, e.ToString());
        }
    }

    private static object?[] GetIntParameters(MSearchDefinition msd, string? searchString)
    {
        if (MSearchDefinition.DATATYPE_INTEGER.Equals(msd.DataType))
        {
            var digits = new string((searchString ?? "").Where(char.IsDigit).ToArray());
            return [digits.Length == 0 ? 0 : int.Parse(digits)];
        }

        return [searchString];
    }

    private void OpenWindow(List<int> ids, string tableName, int windowId)
    {
        if (ids.Count == 0)
        {
            return;
        }

        string? whereString = " " + tableName + "_ID";
        // Create query string.
        if (ids.Count == 1)
        {
            whereString = ids[0] == 0 ? null : whereString + "=" + ids[0];
        }
        else
        {
            whereString += " IN (";
            for (var i = 0; i < ids.Count; i++)
            {
                whereString += ids[i];
                whereString += i < ids.Count - 1 ? "," : ") ";
            }
        }

        Log.Fine(whereString ?? "");

        var query = new MQuery(tableName);
        query.AddRestriction(whereString ?? "");
        var ok = OpenWindow(windowId, query);
        if (!ok)
        {
            Log.Log(LogLevel.Severe, "Unable to open window: " + whereString);
        }

        if (!windowOpened && ok)
        {
            windowOpened = true;
        }
    }

    /// <summary>Opens the window with the query (implementation supplied by the caller).</summary>
    protected abstract bool OpenWindow(int windowId, MQuery query);
}
