using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Tools;

/// <summary>
/// Entry point that regenerates the model interface/class sources for all dictionary tables.
/// Port of <c>org.compiere.model.GenerateModel</c>.
/// </summary>
/// <remarks>
/// Documented deviation: Java instantiates <c>ModelInterfaceGenerator</c> and <c>ModelClassGenerator</c> per table. In this
/// port that job belongs to <c>tools/ADempiere.DomainGenerator</c>, which reads the same <c>AD_Table</c> dictionary and
/// emits <c>I_*</c>/<c>X_*</c>; this entry point therefore enumerates the tables (same SQL) and reports how many would be
/// generated instead of writing files.
/// </remarks>
public class GenerateModel
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(GenerateModel));

    /// <inheritdoc />
    public override string ToString() => "GenerateModel[]";

    /// <summary>Enumerates the dictionary tables that the generator would process.</summary>
    public static void Main(string[] args)
    {
        Log.Info("Generate Model   $Revision: 1.42 $");
        Log.Info("----------------------------------");
        // First parameter.
        string? directory = args.Length > 0 ? args[0] : null;
        if (string.IsNullOrEmpty(directory))
        {
            Console.Error.WriteLine("No Directory");
            return;
        }

        Log.Info("Directory: " + directory);

        // Second parameter.
        var packageName = args.Length > 1 ? args[1] : "Adempiere.Core.Domains.Models";
        if (string.IsNullOrEmpty(packageName))
        {
            Console.Error.WriteLine("No package");
            return;
        }

        Log.Info("Package:   " + packageName);

        // Third parameter.
        var entityType = args.Length > 2
            ? args[2]
            : "'FMS','A','C','D','CRM','PR','ECA01','ECA02','ECA03','ECA12','ECA22','ECA23','ECA34','ECA41','ECA42','EE01','EE02','EE03','EE04','EE05','EE06','EE07','EE08','EE09','EE12','FA'";
        if (string.IsNullOrEmpty(entityType))
        {
            Console.Error.WriteLine("No EntityType");
            return;
        }

        var sql = new System.Text.StringBuilder("EntityType IN (").Append(entityType).Append(')');
        Log.Info(sql.ToString());
        Log.Info("----------------------------------");

        // Fourth parameter.
        var tableLike = args.Length > 3 ? args[3] : "'%'"; // all tables
        Log.Info("Table Like: " + tableLike);

        // Complete SQL.
        sql.Insert(0, "SELECT AD_Table_ID "
                      + "FROM AD_Table "
                      + "WHERE (TableName IN ('RV_WarehousePrice','RV_BPartner')" // special views
                      + " OR IsView='N')"
                      + " AND IsActive = 'Y' AND TableName NOT LIKE '%_Trl' AND ");
        // Autodetect whether an IN or LIKE clause is needed - teo_sarca [ 3020640 ].
        if (tableLike?.IndexOf(',') is null or -1)
        {
            sql.Append(" AND TableName LIKE ").Append(tableLike);
        }
        else
        {
            sql.Append(" AND TableName IN (").Append(tableLike).Append(')'); // only specific tables
        }

        sql.Append(" ORDER BY TableName");

        //
        var count = 0;
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                // Java: new ModelInterfaceGenerator(AD_Table_ID, directory, packageName);
                //       new ModelClassGenerator(AD_Table_ID, directory, packageName);
                _ = reader.GetInt32(0);
                count++;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        Log.Info("Generated = " + count);
    }
}
