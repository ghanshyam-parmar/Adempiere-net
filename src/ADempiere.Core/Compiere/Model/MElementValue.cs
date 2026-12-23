using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Account element value.
/// Port of <c>org.compiere.model.MElementValue</c>.
/// </summary>
/// <remarks>
/// Documented gaps (both depend on <c>MAccount</c>, which is not ported yet):
/// <list type="bullet">
/// <item><c>beforeSave</c>'s valid-combination cleanup deletes the <c>C_ValidCombination</c> rows for a summary account;
/// the port performs the same deletes through <see cref="PO"/> instances (Java scrolls a typed result set).</item>
/// <item><c>afterSave</c>'s <c>MAccount.updateValueDescription(...)</c> calls are omitted.</item>
/// </list>
/// The <c>ACCOUNTTYPE_*</c>/<c>ACCOUNTSIGN_*</c> reference-list constants (<c>X_C_ElementValue</c>) are declared here with
/// the Java values because the generator does not emit them.
/// </remarks>
public class MElementValue : X_C_ElementValue
{
    /// <summary>Account sign: natural.</summary>
    public const string ACCOUNTSIGN_Natural = "N";

    /// <summary>Account sign: debit.</summary>
    public const string ACCOUNTSIGN_Debit = "D";

    /// <summary>Account sign: credit.</summary>
    public const string ACCOUNTSIGN_Credit = "C";

    /// <summary>Account type: asset.</summary>
    public const string ACCOUNTTYPE_Asset = "A";

    /// <summary>Account type: liability.</summary>
    public const string ACCOUNTTYPE_Liability = "L";

    /// <summary>Account type: revenue.</summary>
    public const string ACCOUNTTYPE_Revenue = "R";

    /// <summary>Account type: expense.</summary>
    public const string ACCOUNTTYPE_Expense = "E";

    /// <summary>Account type: owner's equity.</summary>
    public const string ACCOUNTTYPE_OwnerSEquity = "O";

    /// <summary>Account type: memo.</summary>
    public const string ACCOUNTTYPE_Memo = "M";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MElementValue));

    /// <summary>Loads an element value by ID.</summary>
    public MElementValue(IDictionary<string, object?> ctx, int cElementValueId, string? trxName = null)
        : base(ctx, cElementValueId, trxName)
    {
        if (cElementValueId == 0)
        {
            IsSummary = "N";
            Set_ValueNoCheck("AccountSign", ACCOUNTSIGN_Natural);
            Set_ValueNoCheck("AccountType", ACCOUNTTYPE_Expense);
            IsDocControlled = "N";
            IsForeignCurrency = "N";
            IsBankAccount = "N";
            //
            Set_ValueNoCheck("PostActual", "Y");
            Set_ValueNoCheck("PostBudget", "Y");
            Set_ValueNoCheck("PostEncumbrance", "Y");
            Set_ValueNoCheck("PostStatistical", "Y");
        }
    }

    /// <summary>Creates an element value from the current reader row.</summary>
    public MElementValue(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates an element value from its fields.</summary>
    public MElementValue(IDictionary<string, object?> ctx, string? value, string? name, string? description,
        string? accountType, string? accountSign, bool isDocControlled, bool isSummary, string? trxName)
        : this(ctx, 0, trxName)
    {
        Value = value;
        Name = name;
        Description = description;
        Set_ValueNoCheck("AccountType", accountType);
        Set_ValueNoCheck("AccountSign", accountSign);
        IsDocControlled = isDocControlled ? "Y" : "N";
        IsSummary = isSummary ? "Y" : "N";
    }

    /// <summary>Creates an element value from an import record.</summary>
    public MElementValue(X_I_ElementValue imp)
        : this(imp.GetCtx(), 0, imp.Get_TrxName())
    {
        SetClientOrg(imp);
        Set(imp);
    }

    /// <summary>Copies the fields of an import record.</summary>
    public void Set(X_I_ElementValue imp)
    {
        Value = imp.Value;
        Name = imp.Name;
        Description = imp.Description;
        Set_ValueNoCheck("AccountType", imp.AccountType);
        Set_ValueNoCheck("AccountSign", imp.AccountSign);
        IsSummary = imp.IsSummary;
        IsDocControlled = imp.IsDocControlled;
        Set_ValueNoCheck("C_Element_ID", imp.Get_ValueAsInt(GetColumnIndex("C_Element_ID")));
        //
        Set_ValueNoCheck("PostActual", imp.PostActual);
        Set_ValueNoCheck("PostBudget", imp.PostBudget);
        Set_ValueNoCheck("PostEncumbrance", imp.PostEncumbrance);
        Set_ValueNoCheck("PostStatistical", imp.PostStatistical);
    }

    /// <summary>Whether the account is a balance-sheet account.</summary>
    public bool IsBalanceSheet()
    {
        var accountType = AccountType;
        return ACCOUNTTYPE_Asset.Equals(accountType)
               || ACCOUNTTYPE_Liability.Equals(accountType)
               || ACCOUNTTYPE_OwnerSEquity.Equals(accountType);
    }

    /// <summary>Whether the account is an asset (activa).</summary>
    public bool IsActiva() => ACCOUNTTYPE_Asset.Equals(AccountType);

    /// <summary>Whether the account is a liability/equity (passiva).</summary>
    public bool IsPassiva()
    {
        var accountType = AccountType;
        return ACCOUNTTYPE_Liability.Equals(accountType) || ACCOUNTTYPE_OwnerSEquity.Equals(accountType);
    }

    /// <inheritdoc />
    public override string ToString() => Value + " - " + Name;

    /// <summary>The detailed text form.</summary>
    public string ToStringX() => "MElementValue[" + GetID() + "," + Value + " - " + Name + "]";

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (AD_Org_ID != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        // Transform to a summary-level account.
        if (!newRecord && IsSummary == "Y" && Is_ValueChanged(COLUMNNAME_IsSummary))
        {
            // Check whether we have accounting facts.
            var match = new Query(GetCtx(), I_Fact_Acct.Table_Name,
                    I_Fact_Acct.COLUMNNAME_Account_ID + "=?", Get_TrxName())
                .SetParameters(Get_ValueAsInt(GetColumnIndex("C_ElementValue_ID")))
                .Match();
            if (match)
            {
                throw new AdempiereException("@AlreadyPostedTo@");
            }

            // Check valid combinations - teo_sarca FR [ 1883533 ].
            // Java scrolls a POResultSet<MAccount>; the port lists the C_ValidCombination rows (MAccount is unported)
            // and deletes them, which is the same effect.
            var whereClause = I_C_ValidCombination.COLUMNNAME_Account_ID + "=?";
            var combinations = new Query(GetCtx(), I_C_ValidCombination.Table_Name, whereClause, Get_TrxName())
                .SetParameters(GetID())
                .List<PO>();
            foreach (var combination in combinations)
            {
                combination.DeleteEx(true, Get_TrxName());
            }
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // Documented gap: Java calls MAccount.updateValueDescription(...) for the account and user columns when the
        // value/name changes; MAccount is not ported yet.
        if (!newRecord && (Is_ValueChanged(COLUMNNAME_Value) || Is_ValueChanged(COLUMNNAME_Name)))
        {
            Log.Fine("Value/Name changed - account description refresh pending (MAccount not ported)");
        }

        return success;
    }
}
