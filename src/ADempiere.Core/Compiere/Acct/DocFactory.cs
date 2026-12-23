using System.Data.Common;
using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Factory of Accounting Documents.
/// Port of <c>org.compiere.acct.DocFactory</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object (via <see cref="Env.GetCtx"/>);
/// <c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>.</item>
/// <item><c>ResultSet</c> → <see cref="DbDataReader"/>; <c>PreparedStatement</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>;
/// <c>DB.close</c> in a <c>finally</c> block → <c>using</c> declarations.</item>
/// <item>Java's package name <c>org.compiere.acct</c> is <c>Compiere.Acct</c> here, so the reflective document class
/// name is built with that namespace prefix. The convention (and therefore the required class name) is unchanged:
/// <c>Doc_&lt;table name without underscores&gt;</c>, with the first two characters dropped when the table name's first
/// underscore is at index 1.</item>
/// <item><c>Class.forName</c> → <see cref="Type.GetType(string)"/> plus an explicit
/// <see cref="TypeLoadException"/> when the class is missing (Java throws <c>ClassNotFoundException</c>) and
/// <see cref="MissingMethodException"/> when the constructor is missing (Java throws <c>NoSuchMethodException</c>).</item>
/// <item><c>java.util.Optional</c> + <c>AtomicReference</c> used only to write the class name out of a lambda are
/// plain <see langword="null"/> checks and a captured local; C# closures capture locals directly.</item>
/// <item>Java's <c>MColumn.getAD_Column_ID()</c> (generated in <c>X_AD_Column</c>) is <see cref="PO.GetID"/>: the
/// ported <see cref="MColumn"/> derives from <see cref="PO"/> rather than from the generated dictionary class, whose
/// generated classes live in <c>Adempiere.Core.Domains.Models</c> and are not the model's base here.</item>
/// <item><c>AdempiereException</c> is <see cref="AdempiereException"/>; <c>Level.SEVERE</c> is
/// <see cref="LogLevel.Severe"/>.</item>
/// <item>The Java comment block lists the historical <c>Doc_*</c> classes of the <c>org.compiere.acct</c> package.
/// The batch being ported in parallel provides the document classes referenced by the factory convention; classes
/// named by that comment but outside the batch (<c>Doc_BankStatement</c>, <c>Doc_PPOrder</c>,
/// <c>Doc_PPCostCollector</c>, <c>Doc_DDOrder</c>, <c>Doc_HRProcess</c>) are <b>not</b> declared here, so a table of
/// those types raises the same "Doc Class invalid" exception Java raises when the class is absent.</item>
/// </list>
/// </remarks>
public class DocFactory
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(DocFactory));

    /// <summary>Accounting Schemes.</summary>
    private MAcctSchema[]? accountingSchemes;

    /// <summary>Table Identifier.</summary>
    private int tableID;

    /// <summary>Record Identifier.</summary>
    private int recordID;

    /// <summary>Transaction Name.</summary>
    private string? trxName;

    /// <summary>Resultset of PO Document.</summary>
    private DbDataReader? resultSet;

    /// <summary>Constructor.</summary>
    public DocFactory()
    {
    }   //	DocFactory

    /// <summary>Set Accounting Schemes.</summary>
    /// <param name="accountingSchemes">Accounting schemes.</param>
    /// <returns>This factory.</returns>
    public DocFactory WithAccountingSchemes(MAcctSchema[] accountingSchemes)
    {
        this.accountingSchemes = accountingSchemes;
        return this;
    }   //	withAccountingSchemes

    /// <summary>Set Table Identifier.</summary>
    /// <param name="tableID">Table identifier.</param>
    /// <returns>This factory.</returns>
    public DocFactory WithTableID(int tableID)
    {
        this.tableID = tableID;
        return this;
    }   //	withTableID

    /// <summary>Set Record Identifier.</summary>
    /// <param name="recordID">Record identifier.</param>
    /// <returns>This factory.</returns>
    public DocFactory WithRecordID(int recordID)
    {
        this.recordID = recordID;
        return this;
    }   //	withRecordID

    /// <summary>Set Transaction Name.</summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>This factory.</returns>
    public DocFactory WithTrxName(string? trxName)
    {
        this.trxName = trxName;
        return this;
    }   //	withTrxName

    /// <summary>Set ResultSet of PO Document.</summary>
    /// <param name="resultSet">Reader positioned on the document row.</param>
    /// <returns>This factory.</returns>
    public DocFactory WithResultSet(DbDataReader resultSet)
    {
        this.resultSet = resultSet;
        return this;
    }   //	withResultSet

    /// <summary>Get Doc Class Instance.</summary>
    /// <returns>The document, or <see langword="null"/> when the arguments do not identify one.</returns>
    /// <remarks>Java declares <c>AdempiereUserError</c> on the signature; <see cref="GetByResultSet"/> throws
    /// <see cref="AdempiereException"/> instead, which the port keeps unchecked.</remarks>
    public Doc? Get()
    {
        Doc? doc = null;

        if (accountingSchemes is not null)
        {
            if (tableID > 0)
            {
                if (resultSet is not null)
                {
                    doc = GetByResultSet();
                }

                if (doc is null
                    && recordID > 0)
                {
                    doc = GetByID();
                }
            }
        }

        return doc;
    }   //	get

    /// <summary>Get Doc Class Instance by Record Identifier.</summary>
    /// <returns>The document, or <see langword="null"/> when the record is not a processed document.</returns>
    private Doc? GetByID()
    {
        string? tableName = null;
        for (var i = 0; i < Doc.GetDocumentsTableID().Length; i++)
        {
            if (Doc.GetDocumentsTableID()[i] == tableID)
            {
                tableName = Doc.GetDocumentsTableName()[i];
                break;
            }
        }

        if (tableName is null)
        {
            s_log.Severe("Not found AD_Table_ID=" + tableID);
            return null;
        }

        //
        Doc? doc = null;
        var sql = new StringBuilder("SELECT * FROM ")
            .Append(tableName)
            .Append(" WHERE ").Append(tableName).Append("_ID=? AND Processed='Y'");
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { recordID }, trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                resultSet = rs;
                doc = GetByResultSet();
            }
            else
            {
                s_log.Severe("Not Found: " + tableName + "_ID=" + recordID);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql.ToString(), e);
        }
        //	Java's finally DB.close(rs, pstmt) is covered by the using declarations.

        return doc;
    }   //	getByID

    /// <summary>Get Doc Class Instance by ResultSet of PO Document.</summary>
    /// <returns>The document; never <see langword="null"/> unless the constructor returns one.</returns>
    /// <remarks>
    /// Classname of the Doc class follows this convention:
    /// if the prefix (letters before the first underscore _) is 1 character, then the class is
    /// <c>Doc_TableWithoutPrefixWithoutUnderscores</c>;
    /// otherwise <c>Doc_WholeTableWithoutUnderscores</c>.
    /// <para>
    /// i.e. following this query
    /// <code>
    /// SELECT t.ad_table_id, tablename,
    ///        CASE
    ///                WHEN instr(tablename, '_') = 2
    ///                THEN 'Doc_' || substr(tablename, 3)
    ///                WHEN instr(tablename, '_') &gt; 2
    ///                THEN 'Doc_' ||
    ///                ELSE ''
    ///        END AS classname
    /// FROM ad_table t, ad_column C
    /// WHERE t.ad_table_id = C.ad_table_id AND
    ///        C.columnname = 'Posted' AND
    ///        isview = 'N'
    /// ORDER BY 1
    /// </code>
    /// This is:
    /// <list type="table">
    /// <item><term>224</term><description>GL_Journal → Doc_GLJournal</description></item>
    /// <item><term>259</term><description>C_Order → Doc_Order</description></item>
    /// <item><term>318</term><description>C_Invoice → Doc_Invoice</description></item>
    /// <item><term>319</term><description>M_InOut → Doc_InOut</description></item>
    /// <item><term>321</term><description>M_Inventory → Doc_Inventory</description></item>
    /// <item><term>323</term><description>M_Movement → Doc_Movement</description></item>
    /// <item><term>325</term><description>M_Production → Doc_Production</description></item>
    /// <item><term>335</term><description>C_Payment → Doc_Payment</description></item>
    /// <item><term>392</term><description>C_BankStatement → Doc_BankStatement (not in this batch)</description></item>
    /// <item><term>407</term><description>C_Cash → Doc_Cash</description></item>
    /// <item><term>472</term><description>M_MatchInv → Doc_MatchInv</description></item>
    /// <item><term>473</term><description>M_MatchPO → Doc_MatchPO</description></item>
    /// <item><term>623</term><description>C_ProjectIssue → Doc_ProjectIssue</description></item>
    /// <item><term>702</term><description>M_Requisition → Doc_Requisition</description></item>
    /// <item><term>735</term><description>C_AllocationHdr → Doc_AllocationHdr</description></item>
    /// <item><term>53027</term><description>PP_Order → Doc_PPOrder (not in this batch)</description></item>
    /// <item><term>53035</term><description>PP_Cost_Collector → Doc_PPCostCollector (not in this batch)</description></item>
    /// <item><term>53037</term><description>DD_Order → Doc_DDOrder (not in this batch)</description></item>
    /// <item><term>53092</term><description>HR_Process → Doc_HRProcess (not in this batch)</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    private Doc? GetByResultSet()
    {
        Doc? doc = null;

        string? className = null;

        var maybeTable = MTable.Get(Env.GetCtx(), MDocBaseType.Table_Name);
        if (maybeTable is not null)
        {
            var columnDocBaseType = maybeTable.GetColumn(MDocBaseType.COLUMNNAME_C_DocBaseType_ID);
            if (columnDocBaseType is not null)
            {
                if (columnDocBaseType.GetID() > 0)
                {
                    var C_DocType_ID = 0;
                    try
                    {
                        var rs = resultSet!;
                        C_DocType_ID = rs.GetInt32(rs.GetOrdinal(MDocType.COLUMNNAME_C_DocType_ID));
                    }
                    catch (Exception e)
                    {
                        s_log.Warning(e.Message);
                        C_DocType_ID = 0;
                    }
                    finally
                    {
                        var maybeDocBaseType = MDocBaseType.Get(C_DocType_ID, tableID);
                        if (maybeDocBaseType is not null)
                        {
                            className = maybeDocBaseType.AccountingClassname;
                        }
                    }
                }
            }
        }

        if (className is null
            || (className is not null
                && global::Compiere.Util.Util.IsEmpty(className)))
        {
            var tableName = MTable.GetTableName(Env.GetCtx(), tableID)!;
            const string packageName = "Compiere.Acct";

            var firstUnderscore = tableName.IndexOf('_');
            if (firstUnderscore == 1)
            {
                className = packageName + ".Doc_" + tableName.Substring(2).Replace("_", "", StringComparison.Ordinal);
            }
            else
            {
                className = packageName + ".Doc_" + tableName.Replace("_", "", StringComparison.Ordinal);
            }
        }

        try
        {
            var cClass = global::Adempiere.Util.JavaClassNameMapper.Resolve(className!)
                ?? throw new TypeLoadException("Class not found: " + className);
            var cnstr = cClass.GetConstructor(new[] { typeof(MAcctSchema[]), typeof(DbDataReader), typeof(string) })
                ?? throw new MissingMethodException("Constructor not found: " + className);
            doc = (Doc?)cnstr.Invoke(new object?[] { accountingSchemes, resultSet, trxName });
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "Doc Class invalid: " + className + " (" + e + ")");
            throw new AdempiereException("Doc Class invalid: " + className + " (" + e + ")");
        }

        if (doc is null)
        {
            s_log.Log(LogLevel.Severe, "Unknown AD_Table_ID=" + tableID);
        }

        return doc;
    }   //  getByResultSet
}//DocFactory
