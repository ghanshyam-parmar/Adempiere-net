using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Column Encryption Test.
/// Port of <c>org.compiere.process.ColumnEncryption</c> (409 Java lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.Connection</c> →
/// <see cref="TransactionConnection"/> (the port's managed connection wrapper); <c>PreparedStatement</c> →
/// <see cref="System.Data.Common.DbCommand"/> created through <see cref="TransactionConnection.CreateCommand"/> and
/// bound with <see cref="SqlParameterBinder"/>, or <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>Trx</c> → <see cref="Trx"/>;
/// <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>m_conn.setAutoCommit(false)</c> has no ADO.NET counterpart. Transactions are explicit here: the connection
/// returned by <see cref="Trx.GetConnection"/> is created with <c>autoCommit: false</c> by the port's
/// <see cref="DB.GetConnectionID"/> and the transaction starts when the connection is obtained, so there is no
/// equivalent call to make (documented rather than dropped silently).</item>
/// <item><c>PreparedStatement</c> result-set concurrency flags (<c>TYPE_FORWARD_ONLY</c>, <c>CONCUR_UPDATABLE</c>) have no
/// provider-neutral ADO.NET equivalent; the select command is a plain forward-only reader, which is all the Java code
/// uses.</item>
/// <item><c>m_conn.prepareStatement(...)</c> → <see cref="TransactionConnection.CreateCommand"/> plus
/// <see cref="SqlParameterBinder.Bind"/>; the Java positional placeholders are bound positionally, exactly where
/// <c>setString</c>/<c>setInt</c> were called.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the project convention uses
/// <see cref="AdempiereException"/> with the same message.</item>
/// <item>The ported <see cref="MColumn"/> derives from <see cref="PO"/> (not the generated <c>X_AD_Column</c>), so the
/// optional <c>IsIdentifier</c> flag has no typed accessor; it is read through
/// <see cref="PO.Get_ValueAsString(string?)"/> / <see cref="PO.GetColumnIndex(string?)"/>, the same value the Java
/// generated accessor returns.</item>
/// <item><c>SecureEngine.encrypt/decrypt</c> return <see cref="string"/>? in the port (Java's are non-null for non-null
/// input); the encrypted test strings therefore use <c>?? string.Empty</c> where Java assumes non-null.</item>
/// <item><c>DB.close(rs, stmt)</c> → the <c>using</c> declarations that dispose the reader and command.</item>
/// </list>
/// </remarks>
public class ColumnEncryption : SvrProcess
{
    /// <summary>Enable/Disable Encryption.</summary>
    private bool p_IsEncrypted;

    /// <summary>Change Encryption Settings.</summary>
    private bool p_ChangeSetting;

    /// <summary>Maximum Length.</summary>
    private int p_MaxLength;

    /// <summary>Test Value.</summary>
    private string? p_TestValue;

    /// <summary>The Column.</summary>
    private int p_AD_Column_ID;

    /// <summary>
    /// All the resizing and encrypting database work is managed by this transaction.
    /// </summary>
    private Trx? m_trx;

    /// <summary>
    /// All the resizing and encrypting database work goes through this connection.
    /// </summary>
    private TransactionConnection? m_conn;

    /// <summary>Prepare - e.g., get Parameters.</summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("IsEncrypted".Equals(name))
            {
                p_IsEncrypted = "Y".Equals(para[i].GetParameter());
            }
            else if ("ChangeSetting".Equals(name))
            {
                p_ChangeSetting = "Y".Equals(para[i].GetParameter());
            }
            else if ("MaxLength".Equals(name))
            {
                p_MaxLength = para[i].GetParameterAsInt();
            }
            else if ("TestValue".Equals(name))
            {
                p_TestValue = para[i].GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_AD_Column_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>Process.</summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        log.Info("AD_Column_ID=" + p_AD_Column_ID + ", IsEncrypted="
                 + p_IsEncrypted + ", ChangeSetting=" + p_ChangeSetting
                 + ", MaxLength=" + p_MaxLength);
        var column = new MColumn(GetCtx(), p_AD_Column_ID, Get_TrxName());
        if (column.GetID() == 0 || column.GetID() != p_AD_Column_ID)
        {
            throw new AdempiereException("@NotFound@ @AD_Column_ID@ - " + p_AD_Column_ID);
        }

        //
        var columnName = column.GetColumnName();
        var dt = column.GetAD_Reference_ID();

        //	Can it be enabled?
        //	MColumn derives from PO (not the generated X_AD_Column), so the optional IsIdentifier flag is read through the
        //	PO value layer, the same value the Java generated accessor reads.
        if (column.IsKey() || column.IsParent() || column.IsStandardColumn()
            || column.IsVirtualColumn()
            || column.Get_ValueAsString(column.GetColumnIndex("IsIdentifier")) == "Y"
            || column.IsTranslated() || DisplayType.IsLookup(dt)
            || DisplayType.IsLOB(dt)
            || "DocumentNo".Equals(column.GetColumnName(), StringComparison.OrdinalIgnoreCase)
            || "Value".Equals(column.GetColumnName(), StringComparison.OrdinalIgnoreCase)
            || "Name".Equals(column.GetColumnName(), StringComparison.OrdinalIgnoreCase))
        {
            if (column.IsEncrypted())
            {
                column.SetIsEncrypted(false);
                column.SaveEx();
            }

            return columnName + ": cannot be encrypted";
        }

        //	Start
        AddLog(0, null, null, "Encryption Class = "
                             + SecureEngine.GetClassName());
        var error = false;

        //	Test Value
        if (p_TestValue is not null && p_TestValue.Length > 0)
        {
            var encString = SecureEngine.Encrypt(p_TestValue) ?? string.Empty;
            AddLog(0, null, null, "Encrypted Test Value=" + encString);
            var clearString = SecureEngine.Decrypt(encString) ?? string.Empty;
            if (p_TestValue.Equals(clearString, StringComparison.Ordinal))
            {
                AddLog(0, null, null, "Decrypted=" + clearString
                                      + " (same as test value)");
            }
            else
            {
                AddLog(0, null, null, "Decrypted=" + clearString
                                      + " (NOT the same as test value - check algorithm)");
                error = true;
            }

            var encLength = encString.Length;
            AddLog(0, null, null, "Test Length=" + p_TestValue.Length
                                  + " -> " + encLength);
            if (encLength <= column.GetFieldLength())
            {
                AddLog(0, null, null, "Encrypted Length (" + encLength
                                      + ") fits into field (" + column.GetFieldLength() + ")");
            }
            else
            {
                AddLog(0, null, null, "Encrypted Length (" + encLength
                                      + ") does NOT fit into field ("
                                      + column.GetFieldLength() + ") - resize field");
                error = true;
            }
        }

        //	Length Test
        if (p_MaxLength != 0)
        {
            var testClear = "1234567890abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";
            while (testClear.Length < p_MaxLength)
            {
                testClear += testClear;
            }

            testClear = testClear.Substring(0, p_MaxLength);
            log.Config("Test=" + testClear + " (" + p_MaxLength + ")");
            //
            var encString = SecureEngine.Encrypt(testClear) ?? string.Empty;
            var encLength = encString.Length;
            AddLog(0, null, null, "Test Max Length=" + testClear.Length
                                  + " -> " + encLength);
            if (encLength <= column.GetFieldLength())
            {
                AddLog(0, null, null, "Encrypted Max Length (" + encLength
                                      + ") fits into field (" + column.GetFieldLength() + ")");
            }
            else
            {
                AddLog(0, null, null, "Encrypted Max Length (" + encLength
                                      + ") does NOT fit into field ("
                                      + column.GetFieldLength() + ") - resize field");
                error = true;
            }
        }

        //	If only user chooses both encrypt the contents and override current
        //	settings resize the physical column and encrypt all its contents.
        if (p_IsEncrypted && p_ChangeSetting)
        {
            //	If the column has already been encrypted, show a warning message
            //	and exit.
            if (column.IsEncrypted())
            {
                log.Severe("EncryptError: Column already encrypted.");
                throw new Exception();
            }

            //	Init the transaction and setup the connection.
            var trxName = Get_TrxName();
            if (trxName is null)
            {
                //	Java Trx.get(null, true) fails the same way; the SvrProcess always provides one.
                throw new InvalidOperationException("Cannot create transaction");
            }

            m_trx = Trx.Get(trxName, true)
                    ?? throw new InvalidOperationException("Cannot create transaction");
            m_conn = m_trx.GetConnection();
            if (m_conn is null)
            {
                log.Warning("EncryptError: No connections available");
                throw new Exception();
            }

            //	m_conn.setAutoCommit(false) - the transaction connection is already non-auto-commit (see remarks).

            var columnID = column.GetID();
            var table = MTable.Get(GetCtx(), column.GetAD_Table_ID());
            var tableName = table?.GetTableName() ?? string.Empty;

            //	Check if the encryption exceeds the current length.
            var oldLength = column.GetFieldLength();
            var newLength = EncryptedColumnLength(oldLength);
            if (newLength > oldLength)
            {
                if (ChangeFieldLength(columnID, columnName, newLength, tableName) == -1)
                {
                    log.Warning("EncryptError [ChangeFieldLength]: "
                                + "ColumnID=" + columnID + ", NewLength="
                                + newLength);
                    throw new Exception();
                }
            }

            //	Encrypt column contents.
            if (EncryptColumnContents(columnName, column.GetAD_Table_ID()) == -1)
            {
                log.Warning("EncryptError: No records encrypted.");
                throw new Exception();
            }

            if (p_IsEncrypted != column.IsEncrypted())
            {
                if (error || !p_ChangeSetting)
                {
                    AddLog(0, null, null, "Encryption NOT changed - Encryption="
                                          + (column.IsEncrypted() ? "true" : "false"));
                }
                else
                {
                    column.SetIsEncrypted(p_IsEncrypted);
                    if (column.Save())
                    {
                        AddLog(0, null, null, "Encryption CHANGED - Encryption="
                                              + (column.IsEncrypted() ? "true" : "false"));
                    }
                    else
                    {
                        AddLog(0, null, null, "Save Error");
                    }
                }
            }
        }

        return "Encryption=" + (column.IsEncrypted() ? "true" : "false");
    }   //	doIt

    /// <summary>
    /// Encrypt all the contents of a database column.
    /// </summary>
    /// <param name="columnName">The name of the column to be encrypted.</param>
    /// <param name="tableID">The ID of the table which owns the column.</param>
    /// <returns>The number of rows affected or -1 in case of errors.</returns>
    private int EncryptColumnContents(string? columnName, int tableID)
    {
        //	Find the table name
        var tableName = MTable.GetTableName(GetCtx(), tableID);

        return EncryptColumnContents(columnName, tableName ?? string.Empty);
    }   //	encryptColumnContents

    /// <summary>
    /// Encrypt all the contents of a database column.
    /// </summary>
    /// <param name="columnName">The name of the column to be encrypted.</param>
    /// <param name="tableName">The name of the table which owns the column.</param>
    /// <returns>The number of rows affected or -1 in case of errors.</returns>
    private int EncryptColumnContents(string? columnName, string tableName)
    {
        var recordsEncrypted = 0;
        var idColumnName = tableName + "_ID";

        var selectSql = new System.Text.StringBuilder();
        selectSql.Append("SELECT " + idColumnName + "," + columnName);
        selectSql.Append(" FROM " + tableName);
        selectSql.Append(" ORDER BY " + idColumnName);

        var updateSql = new System.Text.StringBuilder();
        updateSql.Append("UPDATE " + tableName);
        updateSql.Append(" SET " + columnName + "=?");
        updateSql.Append(" WHERE " + idColumnName + "=?");

        try
        {
            var selectText = selectSql.ToString();
            var updateText = updateSql.ToString();
            using var selectStmt = m_conn!.CreateCommand(selectText);
            selectStmt.CommandText = SqlParameterBinder.Bind(selectStmt, selectText, null);

            using var rs = selectStmt.ExecuteReader();
            for (recordsEncrypted = 0; rs.Read(); ++recordsEncrypted)
            {
                //	Get the row id and column value
                var id = rs.GetInt32(0);
                var value = rs.IsDBNull(1) ? null : rs.GetString(1);
                //	Encrypt the value
                value = SecureEngine.Encrypt(value);
                //	Update the row
                using var updateStmt = m_conn!.CreateCommand(updateText);
                updateStmt.CommandText = SqlParameterBinder.Bind(updateStmt, updateText, new object?[] { value, id });
                if (updateStmt.ExecuteNonQuery() != 1)
                {
                    log.Warning("EncryptError: Table=" + tableName + ", ID=" + id);
                    throw new Exception();
                }
            }
        }
        catch (Exception exception)
        {
            log.Severe(exception.ToString());
        }

        return recordsEncrypted;
    }   //	encryptColumnContents

    /// <summary>
    /// Determines the length of the encrypted column.
    /// </summary>
    /// <param name="colLength">Current column size.</param>
    /// <returns>The length of the encrypted column.</returns>
    private int EncryptedColumnLength(int colLength)
    {
        var str = new string('1', colLength);
        str = SecureEngine.Encrypt(str) ?? string.Empty;

        return str.Length;
    }   //	encryptedColumnLength

    /// <summary>
    /// Change the column length.
    /// </summary>
    /// <param name="columnID">ID of the column.</param>
    /// <param name="columnName">The name of the column (Java receives it but only uses it in the alter statement).</param>
    /// <param name="length">New length of the column.</param>
    /// <param name="tableName">The name of the table which owns the column.</param>
    /// <returns>The number of rows affected: 0 on success and -1 on failure (Java's counter quirk is kept).</returns>
    private int ChangeFieldLength(int columnID, string? columnName, int length, string tableName)
    {
        var rowsEffected = -1;

        //	Select SQL
        var selectSql = new System.Text.StringBuilder();
        selectSql.Append("SELECT FieldLength");
        selectSql.Append(" FROM AD_Column");
        selectSql.Append(" WHERE AD_Column_ID=?");

        //	Alter SQL
        var alterSql = new System.Text.StringBuilder();
        alterSql.Append("ALTER TABLE " + tableName);
        alterSql.Append(" MODIFY " + columnName);
        alterSql.Append(" NVARCHAR2(");
        alterSql.Append(length + ") ");

        //	Update SQL
        var updateSql = new System.Text.StringBuilder();
        updateSql.Append("UPDATE AD_Column");
        updateSql.Append(" SET FieldLength=" + length);
        updateSql.Append(" WHERE AD_Column_ID=" + columnID);

        try
        {
            var selectText = selectSql.ToString();
            using var selectStmt = m_conn!.CreateCommand(selectText);
            selectStmt.CommandText = SqlParameterBinder.Bind(selectStmt, selectText, new object?[] { columnID });

            using var rs = selectStmt.ExecuteReader();
            if (rs.Read())
            {
                //	Change the column size physically.
                if (DB.ExecuteUpdate(alterSql.ToString(), parameters: null, trxName: m_trx!.TrxName) == -1)
                {
                    log.Warning("EncryptError [ChangeFieldLength]: ColumnID="
                                + columnID + ", NewLength=" + length);
                    throw new Exception();
                }

                //	Change the column size in AD.
                if (DB.ExecuteUpdate(updateSql.ToString(), parameters: null, trxName: m_trx!.TrxName) == -1)
                {
                    log.Warning("EncryptError [ChangeFieldLength]: ColumnID="
                                + columnID + ", NewLength=" + length);
                    throw new Exception();
                }
            }
        }
        catch (Exception exception)
        {
            log.Severe(exception.Message);
        }

        //	Update number of rows effected.
        rowsEffected++;
        return rowsEffected;
    }   //	changeFieldLength
}   //	EncryptionTest
