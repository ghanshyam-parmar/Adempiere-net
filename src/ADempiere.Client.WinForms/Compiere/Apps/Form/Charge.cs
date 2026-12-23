using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Create-charge-from-accounts form: element values of the primary accounting schema, charge creation and the charge account
/// update. Port of <c>org.compiere.apps.form.Charge</c>.
/// </summary>
/// <remarks>
/// <para>Java is the non-visual half of the form; <c>VCharge</c> extends it and owns the Swing components, so the port keeps
/// the same split and the same public fields (<c>m_WindowNo</c>, <c>m_C_Element_ID</c>, <c>listCreated</c>,
/// <c>listRejected</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c> → <see cref="List{T}"/> of <see cref="List{T}"/> of <see cref="object"/>?;
/// <c>Vector&lt;String&gt;</c> → <see cref="List{T}"/> of <see cref="string"/>; <c>StringBuffer</c> →
/// <see cref="System.Text.StringBuilder"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>SQLException</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>,
/// <see cref="System.Data.Common.DbDataReader"/> and <see cref="Exception"/>, with the <see cref="JdbcRead"/> accessors.</item>
/// <item><c>IMiniTable.getValueAt</c> is not declared by the ported <see cref="IMiniTable"/> (only
/// <c>setValueAt</c>): <see cref="CreateAccount"/> reads cells through the concrete <see cref="MiniTable"/> cast, the same
/// reported gap the ported <c>PaySelect</c> documents.</item>
/// <item><c>MElementValue.ACCOUNTTYPE_Expense</c>/<c>ACCOUNTSIGN_Natural</c> are the ported constants; the
/// <c>MElementValue(ctx, value, name, description, accountType, accountSign, isDocControlled, isSummary, trxName)</c>
/// constructor is the ported one.</item>
/// <item><c>MAccount.get(ctx, …)</c> (the 21-argument get-or-create-combination factory) → <see cref="MAccount.Get"/> with the
/// same argument order; the generated <c>X_C_ValidCombination</c> properties replace the Java getters
/// (<c>getC_SubAcct_ID()</c> → <see cref="MAccount.C_SubAcct_ID"/>, etc.).</item>
/// <item><c>DB.executeUpdate(sql, null)</c> → <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?},string?,int)"/>.</item>
/// <item><c>charge.getAD_Client_ID()</c>/<c>getAD_Org_ID()</c> → <see cref="PO.GetAD_Client_ID"/>/
/// <see cref="PO.GetAD_Org_ID"/>.</item>
/// </list>
/// <para>The class has one constant (the Java <c>serialVersionUID</c>) and no nested type.</para>
/// </remarks>
public class Charge
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 2478440763968206819L;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    public int m_WindowNo;

    /// <summary>The account element (Java <c>m_C_Element_ID</c>).</summary>
    public int m_C_Element_ID;

    /// <summary>The accounting schema (Java <c>m_C_AcctSchema_ID</c>).</summary>
    private int m_C_AcctSchema_ID;

    /// <summary>The default charge tax category (Java <c>m_C_TaxCategory_ID</c>).</summary>
    private int m_C_TaxCategory_ID;

    /// <summary>The client id (Java <c>m_AD_Client_ID</c>).</summary>
    private int m_AD_Client_ID;

    /// <summary>The organisation id (Java <c>m_AD_Org_ID</c>).</summary>
    private int m_AD_Org_ID;

    /// <summary>The creating user (Java <c>m_CreatedBy</c>).</summary>
    private int m_CreatedBy;

    /// <summary>The accounting schema model (Java <c>m_acctSchema</c>).</summary>
    private MAcctSchema? m_acctSchema;

    /// <summary>Logger (Java <c>log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(Charge));

    /// <summary>The names of the created charges (Java <c>listCreated</c>).</summary>
    public System.Text.StringBuilder? listCreated;

    /// <summary>The names of the rejected accounts (Java <c>listRejected</c>).</summary>
    public System.Text.StringBuilder? listRejected;

    /// <summary>
    /// Loads the revenue and expense element values of the selected element (Java <c>getData</c>).
    /// </summary>
    /// <returns>the table rows: <see cref="IDColumn"/>, value, name, expense flag.</returns>
    public List<List<object?>> GetData()
    {
        //  Table
        var data = new List<List<object?>>();
        var sql = "SELECT C_ElementValue_ID,Value, Name, AccountType "
            + "FROM C_ElementValue "
            + "WHERE AccountType IN ('R','E')"
            + " AND IsSummary='N'"
            + " AND C_Element_ID=? "
            + "ORDER BY 2";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_C_Element_ID], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(4)
                {
                    new IDColumn(JdbcRead.GetInt(rs, 1)),	//  0-C_ElementValue_ID
                    JdbcRead.GetString(rs, 2),				//  1-Value
                    JdbcRead.GetString(rs, 3),				//  2-Name
                };
                var isExpenseType = JdbcRead.GetString(rs, 4) == "E";
                line.Add(isExpenseType);	//  3-Expense
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        return data;
    }

    /// <summary>
    /// Finds the element of the current charge (Java <c>findChargeElementID</c>).
    /// </summary>
    public void FindChargeElementID()
    {
        m_C_AcctSchema_ID = Env.GetContextAsInt(Env.GetCtx(), "$C_AcctSchema_ID");
        //  get Element
        var sql = "SELECT C_Element_ID "
            + "FROM C_AcctSchema_Element "
            + "WHERE ElementType='AC' AND C_AcctSchema_ID=?";

        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_C_AcctSchema_ID], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                m_C_Element_ID = JdbcRead.GetInt(rs, 1);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }
    }

    /// <summary>
    /// The table column headers (Java <c>getColumnNames</c>).
    /// </summary>
    /// <returns>the headers.</returns>
    public List<string> GetColumnNames()
    {
        //  Header Info
        var columnNames = new List<string>(4)
        {
            Msg.GetMsg(Env.GetCtx(), " "),
            Msg.Translate(Env.GetCtx(), "Value"),
            Msg.Translate(Env.GetCtx(), "Name"),
            Msg.GetMsg(Env.GetCtx(), "Expense"),
        };

        return columnNames;
    }

    /// <summary>
    /// Configures the mini table columns (Java <c>setColumnClass</c>).
    /// </summary>
    /// <param name="dataTable">the table.</param>
    public void SetColumnClass(IMiniTable dataTable)
    {
        //  Have to include the name string to avoid auto sizing
        dataTable.SetKeyColumnIndex(0);
        dataTable.SetColumnClass(0, typeof(IDColumn), true);	//  0-Selection & key column
        dataTable.SetColumnClass(1, typeof(string), true);		//  1-Value
        dataTable.SetColumnClass(2, typeof(string), true);		//  2-Name
        dataTable.SetColumnClass(3, typeof(bool), true);		//  3-Expense
        //  Table UI
        dataTable.AutoSize();
    }

    /// <summary>
    /// Finds the default tax category of the client (Java <c>findTaxCategoryID</c>).
    /// </summary>
    public void FindTaxCategoryID()
    {
        //  Other Defaults
        m_AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
        m_AD_Org_ID = Env.GetAD_Org_ID(Env.GetCtx());
        m_CreatedBy = Env.GetAD_User_ID(Env.GetCtx());

        //  TaxCategory
        var sql = "SELECT C_TaxCategory_ID FROM C_TaxCategory "
            + "WHERE IsDefault='Y' AND AD_Client_ID=?";
        m_C_TaxCategory_ID = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_AD_Client_ID], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                m_C_TaxCategory_ID = JdbcRead.GetInt(rs, 1);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }
    }

    /// <summary>
    /// Creates an element value for the primary accounting schema (Java <c>createElementValue</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <param name="name">the name.</param>
    /// <param name="isExpenseType">whether the element is an expense account.</param>
    /// <returns>the element value id.</returns>
    protected int CreateElementValue(string? value, string? name, bool isExpenseType)
    {
        log.Config(name ?? string.Empty);
        //
        var ev = new MElementValue(Env.GetCtx(), value, name, null,
            isExpenseType ? MElementValue.ACCOUNTTYPE_Expense : MElementValue.ACCOUNTTYPE_Revenue,
                MElementValue.ACCOUNTSIGN_Natural,
                false, false, null);
        //	Java: ev.setAD_Org_ID(...) / ev.setC_Element_ID(...) — those generated properties are read-only in the port, so
        //	the values are written through the PO column setter.
        ev.Set_ValueOfColumn(MElementValue.COLUMNNAME_AD_Org_ID, m_AD_Org_ID);
        ev.Set_ValueOfColumn(MElementValue.COLUMNNAME_C_Element_ID, m_C_Element_ID);
        if (!ev.Save())
        {
            log.Warning("C_ElementValue_ID not created");
        }

        return ev.C_ElementValue_ID;
    }

    /// <summary>
    /// Creates a charge and its account entries for the primary accounting schema (Java <c>createCharge</c>).
    /// </summary>
    /// <param name="name">the charge name.</param>
    /// <param name="elementValueId">the element value id.</param>
    /// <returns>the charge id, or 0 when no charge was created.</returns>
    protected int CreateCharge(string? name, int elementValueId)
    {
        log.Config(name + " - ");
        // Charge
        var charge = new MCharge(Env.GetCtx(), 0, null);
        charge.Name = name;
        charge.C_TaxCategory_ID = m_C_TaxCategory_ID;
        if (!charge.Save())
        {
            log.Severe(name + " not created");
            return 0;
        }

        RefreshAccountSchema();
        if (!IsAccountSchemaValid())
        {
            return 0;
        }

        //  Target Account
        var account = GetAccount(elementValueId, charge);
        if (account is null)
        {
            return 0;
        }

        UpdateAccount(charge, account);

        return charge.C_Charge_ID;
    }

    /// <summary>
    /// Updates the charge account details (Java <c>updateAccount</c>).
    /// </summary>
    /// <param name="charge">the charge.</param>
    /// <param name="account">the account.</param>
    private void UpdateAccount(MCharge charge, MAccount account)
    {
        var sql = CreateUpdateAccountSql(charge, account);
        //
        var noAffectedRows = DB.ExecuteUpdate(sql.ToString(), null);
        if (noAffectedRows != 1)
        {
            log.Severe("Update #" + noAffectedRows + Environment.NewLine + sql);
        }
    }

    /// <summary>
    /// Whether the current accounting schema is valid (Java <c>isAccountSchemaValid</c>).
    /// </summary>
    /// <returns><see langword="false"/> when the schema is missing or has id 0.</returns>
    private bool IsAccountSchemaValid()
    {
        if (m_acctSchema is null)
        {
            return false;
        }

        return m_acctSchema.C_AcctSchema_ID != 0;
    }

    /// <summary>
    /// Creates the SQL that updates the charge and its account (Java <c>createUpdateAccountSql</c>).
    /// </summary>
    /// <param name="charge">the charge.</param>
    /// <param name="account">the account.</param>
    /// <returns>the DML statement.</returns>
    private System.Text.StringBuilder CreateUpdateAccountSql(MCharge charge, MAccount account)
    {
        var sql = new System.Text.StringBuilder("UPDATE C_Charge_Acct ");
        sql.Append("SET CH_Expense_Acct=").Append(account.C_ValidCombination_ID);
        sql.Append(", CH_Revenue_Acct=").Append(account.C_ValidCombination_ID);
        sql.Append(" WHERE C_Charge_ID=").Append(charge.C_Charge_ID);
        sql.Append(" AND C_AcctSchema_ID=").Append(m_C_AcctSchema_ID);

        return sql;
    }

    /// <summary>
    /// Refreshes the current accounting schema model (Java <c>refreshAccountSchema</c>).
    /// </summary>
    private void RefreshAccountSchema() => m_acctSchema ??= new MAcctSchema(Env.GetCtx(), m_C_AcctSchema_ID, null);

    /// <summary>
    /// Gets the account of a charge and element value, creating it when needed (Java <c>getAccount</c>).
    /// </summary>
    /// <param name="elementValueId">the element value id.</param>
    /// <param name="charge">the charge.</param>
    /// <returns>the account, or <see langword="null"/>.</returns>
    private MAccount? GetAccount(int elementValueId, MCharge charge)
    {
        var defaultAccount = MAccount.GetDefault(m_acctSchema!, true); //  optional null
        var account = MAccount.Get(Env.GetCtx(),
            charge.GetAD_Client_ID(),
            charge.GetAD_Org_ID(),
            m_acctSchema!.C_AcctSchema_ID,
            elementValueId,
            defaultAccount.C_SubAcct_ID,
            defaultAccount.M_Product_ID,
            defaultAccount.C_BPartner_ID,
            defaultAccount.AD_OrgTrx_ID,
            defaultAccount.C_LocFrom_ID,
            defaultAccount.C_LocTo_ID,
            defaultAccount.C_SalesRegion_ID,
            defaultAccount.C_Project_ID,
            defaultAccount.C_Campaign_ID,
            defaultAccount.C_Activity_ID,
            defaultAccount.User1_ID,
            defaultAccount.User2_ID,
            defaultAccount.User3_ID,
            defaultAccount.User4_ID,
            defaultAccount.UserElement1_ID,
            defaultAccount.UserElement2_ID, null);

        return account;
    }

    /// <summary>
    /// Creates the charges for the checked rows and records the created/rejected names (Java <c>createAccount</c>).
    /// </summary>
    /// <param name="dataTable">the table.</param>
    public void CreateAccount(IMiniTable dataTable)
    {
        log.Config("");
        //
        listCreated = new System.Text.StringBuilder();
        listRejected = new System.Text.StringBuilder();
        //
        var rows = dataTable.GetRowCount();
        for (var i = 0; i < rows; i++)
        {
            if (dataTable.IsRowChecked(i))
            {
                var C_ElementValue_ID = dataTable.GetRowKey(i);
                var name = GetValueAt(dataTable, i, dataTable.ConvertColumnIndexToModel(2)) as string;
                //
                var C_Charge_ID = CreateCharge(name, C_ElementValue_ID);
                if (C_Charge_ID == 0)
                {
                    if (listRejected.Length > 0)
                    {
                        listRejected.Append(", ");
                    }

                    listRejected.Append(name);
                }
                else
                {
                    if (listCreated.Length > 0)
                    {
                        listCreated.Append(", ");
                    }

                    listCreated.Append(name);
                }

                //  reset selection
                dataTable.SetRowChecked(i, false);
            }
        }
    }

    /// <summary>
    /// Reads a cell of the mini table: the ported <see cref="IMiniTable"/> declares only the setter, so the getter is taken
    /// from the concrete <see cref="MiniTable"/> (reported gap of the grid interface).
    /// </summary>
    /// <param name="dataTable">the table.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the value, or <see langword="null"/> for a non-<see cref="MiniTable"/> implementation.</returns>
    private static object? GetValueAt(IMiniTable dataTable, int row, int column)
        => dataTable is MiniTable table ? table.GetValueAt(row, column) : null;
}
