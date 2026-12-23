using Compiere.Util;

// Optional live connectivity and inventory check for the ADempiere PostgreSQL database.
// Configuration comes from ADEMPIERE_DB_* variables; the password has no default and must be supplied.
//
//   $env:ADEMPIERE_DB_PASSWORD = '<password>'
//   dotnet run --project samples\ADempiere.PostgresSmoke

var config = AdempierePostgresConfiguration.FromEnvironment();
config.Configure();

Console.WriteLine($"Target:   {config.Host}:{config.Port}/{config.Database} as {config.Username}");
Console.WriteLine($"Provider: {DB.GetDatabaseInfo()}");

if (string.IsNullOrEmpty(config.Password))
{
    Console.WriteLine("ADEMPIERE_DB_PASSWORD is not set; the server will reject the login.");
}

if (!DB.IsConnected())
{
    Console.Error.WriteLine("Connection failed. Check host, port, credentials and pg_hba.conf.");
    return 1;
}

Console.WriteLine("Connected.");
Console.WriteLine("Server:   " + DB.GetSQLValueStringEx(null, "SELECT version()"));
Console.WriteLine("Database: " + DB.GetSQLValueStringEx(null, "SELECT current_database()"));
Console.WriteLine("User:     " + DB.GetSQLValueStringEx(null, "SELECT current_user"));
Console.WriteLine("Schema:   " + DB.GetSQLValueStringEx(null, "SELECT current_schema()"));
Console.WriteLine();

// Where do the tables actually live? ADempiere may use a non-public schema.
using (var statement = DB.PrepareStatement(
           "SELECT table_schema, COUNT(*) FROM information_schema.tables " +
           "WHERE table_type = 'BASE TABLE' AND table_schema NOT IN ('pg_catalog', 'information_schema') " +
           "GROUP BY table_schema ORDER BY COUNT(*) DESC"))
using (var reader = statement.ExecuteReader())
{
    var any = false;
    Console.WriteLine("Tables by schema:");
    while (reader.Read())
    {
        any = true;
        Console.WriteLine($"  {reader.GetString(0),-24} {reader.GetInt64(1),6}");
    }

    if (!any)
    {
        Console.WriteLine("  (none)");
    }
}

// Does this database contain ADempiere's AD_Table dictionary?
var adTableSchema = DB.GetSQLValueStringEx(
    null,
    "SELECT table_schema FROM information_schema.tables WHERE lower(table_name) = 'ad_table' " +
    "AND table_schema NOT IN ('pg_catalog', 'information_schema') LIMIT 1");

Console.WriteLine();
if (adTableSchema is null)
{
    Console.WriteLine("No AD_Table dictionary found: this database is not an initialized ADempiere instance.");
    return 2;
}

Console.WriteLine($"ADempiere dictionary found in schema '{adTableSchema}'.");
var tableCount = DB.GetSQLValueEx(null, $"SELECT COUNT(*) FROM \"{adTableSchema}\".ad_table");
var clientCount = DB.GetSQLValueEx(null, $"SELECT COUNT(*) FROM \"{adTableSchema}\".ad_client");
Console.WriteLine($"AD_Table rows:  {tableCount}");
Console.WriteLine($"AD_Client rows: {clientCount}");

// Read-only parameterized probes: these exercise the port's ? -> @pN binding against the real schema.
Console.WriteLine();
Console.WriteLine("Clients:");
using (var statement = DB.PrepareStatement(
           "SELECT ad_client_id, name, isactive FROM ad_client WHERE ad_client_id > ? ORDER BY ad_client_id",
           new object?[] { -1L }))
using (var reader = statement.ExecuteReader())
{
    while (reader.Read())
    {
        Console.WriteLine($"  {reader.GetInt64(0),-6} {reader.GetString(1),-32} IsActive={reader.GetString(2)}");
    }
}

var orgCount = DB.GetSQLValueEx(null, "SELECT COUNT(*) FROM ad_org WHERE ad_client_id = ?", 0L);
Console.WriteLine($"Organizations in client 0: {orgCount}");

// Msg reads the real AD_Message dictionary (and enforces Java's "at least 100 records" guard).
Msg.ResetCache();
var messageKey = DB.GetSQLValueStringEx(
    null,
    "SELECT value FROM ad_message WHERE value ~ '^[A-Za-z]' AND msgtext IS NOT NULL ORDER BY value LIMIT 1");
if (messageKey is null)
{
    Console.WriteLine("No messages found in AD_Message.");
    return 3;
}

var messageText = Msg.GetMsg("en_US", messageKey);
Console.WriteLine($"Msg[{messageKey}] = {messageText}");

var messageRows = DB.GetSQLValueEx(null, "SELECT COUNT(*) FROM ad_message");
Console.WriteLine($"AD_Message rows: {messageRows}");

// POInfo reads the column metadata for a table from the dictionary.
using (var ctx = new ContextScope())
{
    var orderInfo = Compiere.Model.POInfo.GetPOInfo(Env.GetCtx(), 259); // C_Order
    Console.WriteLine();
    Console.WriteLine($"POInfo[{orderInfo.GetTableName()}] columns={orderInfo.GetColumnCount()}" +
                      $" key={orderInfo.GetKeyColumnName() ?? "(none)"}" +
                      $" access={orderInfo.GetAccessLevel()}" +
                      $" changeLog={orderInfo.IsChangeLog()}" +
                      $" ignoreMigration={orderInfo.IsIgnoreMigration()}");

    var index = orderInfo.GetColumnIndex("GrandTotal");
    if (index >= 0)
    {
        Console.WriteLine($"  GrandTotal: displayType={orderInfo.GetColumnDisplayType(index)}" +
                          $" class={orderInfo.GetColumnClass(index)?.Name}" +
                          $" fieldLength={orderInfo.GetFieldLength(index)}" +
                          $" allowCopy={orderInfo.IsAllowCopy(index)}");
    }
}

return 0;

/// <summary>Keeps a private context alive for the duration of the block.</summary>
internal sealed class ContextScope : IDisposable
{
    public ContextScope() => Env.ResetCtx();

    public void Dispose() => Env.ResetCtx();
}


