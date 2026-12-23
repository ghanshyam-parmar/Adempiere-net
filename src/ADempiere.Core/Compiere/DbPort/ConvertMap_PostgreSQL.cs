namespace Compiere.DbPort;

/// <summary>
/// Oracle-to-PostgreSQL SQL conversion map.
/// Port of <c>org.compiere.dbPort.ConvertMap_PostgreSQL</c>.
/// </summary>
public static class ConvertMap_PostgreSQL
{
    private static SortedDictionary<string, string>? s_pg;

    /// <summary>The pattern/replacement map for PostgreSQL.</summary>
    public static SortedDictionary<string, string> GetConvertMap()
    {
        if (s_pg is null || s_pg.Count == 0)
        {
            InitConvertMap();
        }

        return s_pg!;
    }

    /// <summary>Initialises the map.</summary>
    private static void InitConvertMap()
    {
        // Oracle pattern -> replacement. Order matters, so keep Java's sort order.
        s_pg = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            // Data types
            ["\\bNUMBER\\b"] = "NUMERIC",
            ["\\bDATE\\b"] = "TIMESTAMP",
            ["\\bVARCHAR2\\b"] = "VARCHAR",
            ["\\bNVARCHAR2\\b"] = "VARCHAR",
            ["\\bNCHAR\\b"] = "CHAR",
            ["\\bBLOB\\b"] = "BYTEA", // BLOB not directly supported
            ["\\bCLOB\\b"] = "TEXT", // CLOB not directly supported
            ["\\bLIMIT\\b"] = "\"limit\"",
            ["\\bACTION\\b"] = "\"action\"",
            ["\\bold\\b"] = "\"old\"",
            ["\\bnew\\b"] = "\"new\"",

            // Storage
            ["\\bCACHE\\b"] = "",
            ["\\bUSING INDEX\\b"] = "",
            ["\\bTABLESPACE\\s\\w+\\b"] = "",
            ["\\bSTORAGE\\([\\w\\s]+\\)"] = "",
            ["\\bBITMAP INDEX\\b"] = "INDEX",

            // Functions
            ["\\bSYSDATE\\b"] = "CURRENT_TIMESTAMP",
            ["\\bDUMP\\b"] = "MD5",
            ["END CASE"] = "END",
            ["\\bgetDate\\b\\(\\)"] = "CURRENT_TIMESTAMP",
            ["\\bNVL\\b"] = "COALESCE",
            ["\\bTO_DATE\\b"] = "TO_TIMESTAMP",
            ["\\bDBMS_OUTPUT.PUT_LINE\\b"] = "RAISE NOTICE",
            ["\\bTO_NCHAR\\b"] = "",

            // Temporary
            ["\\bGLOBAL TEMPORARY\\b"] = "TEMPORARY",
            ["\\bON COMMIT DELETE ROWS\\b"] = "",
            ["\\bON COMMIT PRESERVE ROWS\\b"] = "",

            // DDL: DROP TABLE x CASCADE CONSTRAINTS
            ["\\bCASCADE CONSTRAINTS\\b"] = "",

            // Select
            ["\\sFROM\\s+DUAL\\b"] = "",

            // Statements
            ["\\bELSIF\\b"] = "ELSE IF",
            ["\\bREC \\b"] = "AS REC ",

            // Sequences
            ["\\bSTART WITH\\b"] = "START",
            ["\\bINCREMENT BY\\b"] = "INCREMENT"
        };
    }
}
