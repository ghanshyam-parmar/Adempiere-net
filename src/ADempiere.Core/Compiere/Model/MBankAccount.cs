using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Bank Account Model.
/// Line-for-line port of <c>org.compiere.model.MBankAccount</c> (197 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c>;
/// <c>java.util.Optional.ofNullable(...).ifPresent(...)</c> → an <c>is not null</c> pattern;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>org.adempiere.exceptions.AdempiereException</c> →
/// <see cref="AdempiereException"/>.</para>
/// <para>Generated-base surrogate: <c>BANKACCOUNTTYPE_Checking</c> is declared by Java's generated
/// <c>X_C_BankAccount</c> only (the C# generator does not emit reference-list constants), so the identical value
/// (<c>"C"</c>) is declared here with the same name, the substitution used by the sibling ports. The generated
/// <c>IsDefault</c>, <c>BankAccountType</c>, <c>CurrentBalance</c> and <c>CreditLimit</c> properties are settable, so
/// the constructor writes them directly; flag columns are <c>"Y"</c>/<c>"N"</c> strings.</para>
/// <para>Absent dependency — <c>org.apache.commons.validator.routines.IBANValidator</c>: the Apache Commons validator is
/// not ported, so <c>beforeSave</c> uses the private <see cref="IsValidIban"/> structural check instead of
/// <c>IBANValidator.getInstance().isValid(...)</c>. It enforces the ISO 13616 shape (15–34 characters, two letters +
/// two digits, alphanumerics only) and the mod-97 check; the validator's per-country length/regex registry is not
/// reproduced, so an unknown country code with a correct mod-97 checksum is accepted where Apache would reject it.
/// The same <see cref="AdempiereException"/> message (<c>@ValidationError@ (@Invalid@ @IBAN@)</c>) is thrown on
/// failure. This is the only behavioural deviation.</para>
/// <para>Accounting: <c>insert_Accounting</c>/<c>delete_Accounting</c> are the ported <see cref="PO"/> helpers
/// <c>Insert_Accounting</c>/<c>Delete_Accounting</c>; <c>C_BankAccount_Acct</c> and <c>C_AcctSchema_Default</c> are the
/// same table names.</para>
/// <para>Callers that can now be rebased: this real class removes the <c>MBankAccount</c> substitution documented in
/// <c>MBankStatement</c> (Documents), <c>MBankStatementLine</c> (Stage9), <c>MCashLine</c> (Stage8), <c>MPayment</c>/
/// <c>MPaySelection</c>/<c>MInvoice</c> and the callouts/processes that load the generated <c>X_C_BankAccount</c>
/// row directly. The JSON/column data does not change — only the model type (cache, <c>getBank</c>/<c>getName</c>,
/// defaults and accounting hooks) becomes available. <c>MInvoice.getDefaultCashAccount</c> and the postings can now call
/// <see cref="GetDefault"/> instead of their documented <c>GAP</c>.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). The copied reference-list constants
/// <c>BANKACCOUNTTYPE_Savings</c>/<c>BANKACCOUNTTYPE_Cash</c> are not declared because this class only reads
/// <c>BANKACCOUNTTYPE_Checking</c>.</para>
/// </remarks>
public class MBankAccount : X_C_BankAccount
{
    /// <summary>Bank account type: checking ("C"); Java's generated <c>X_C_BankAccount</c> declares it.</summary>
    private const string BANKACCOUNTTYPE_Checking = "C";

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MBankAccount> s_cache = new("C_BankAccount", 5);

    /// <summary>Get BankAccount from Cache.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_BankAccount_ID">id.</param>
    /// <returns>bank account.</returns>
    public static MBankAccount Get(IDictionary<string, object?> ctx, int C_BankAccount_ID)
    {
        var key = C_BankAccount_ID;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MBankAccount(ctx, C_BankAccount_ID, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(key, retValue);
        }

        return retValue;
    }

    /// <summary>Bank Account Model.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_BankAccount_ID">bank account.</param>
    /// <param name="trxName">transaction.</param>
    public MBankAccount(IDictionary<string, object?> ctx, int C_BankAccount_ID, string? trxName)
        : base(ctx, C_BankAccount_ID, trxName)
    {
        if (C_BankAccount_ID == 0)
        {
            IsDefault = "N"; //	setIsDefault (false)
            BankAccountType = BANKACCOUNTTYPE_Checking;
            CurrentBalance = 0m; //	setCurrentBalance (Env.ZERO)
            //	setC_Currency_ID (0);
            CreditLimit = 0m; //	setCreditLimit (Env.ZERO)
            //	setC_BankAccount_ID (0);
        }
    }

    /// <summary>Bank Account Model.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MBankAccount(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>String representation.</summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MBankAccount[");
        sb.Append(GetID())
            .Append("-").Append(AccountNo)
            .Append("]");
        return sb.ToString();
    }

    /// <summary>Get Bank.</summary>
    /// <returns>bank parent.</returns>
    public MBank GetBank() => MBank.Get(GetCtx(), C_Bank_ID);

    /// <summary>Get Bank Name and Account No.</summary>
    /// <returns>Bank/Account.</returns>
    public string GetName() => GetBank().Name + " " + AccountNo;

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">new.</param>
    /// <returns><see langword="true"/>.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        // validate IBAN
        if (newRecord)
        {
            var iban = IBAN;
            if (!global::Compiere.Util.Util.IsEmpty(iban))
            {
                if (!IsValidIban(iban!.Trim()))
                {
                    throw new AdempiereException("@ValidationError@ (@Invalid@ @IBAN@)");
                }
            }
        }

        return true;
    }

    /// <summary>After Save.</summary>
    /// <param name="newRecord">new record.</param>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            return Insert_Accounting("C_BankAccount_Acct", "C_AcctSchema_Default", null);
        }

        return success;
    }

    /// <summary>Before Delete.</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool BeforeDelete() => Delete_Accounting("C_BankAccount_Acct");

    /// <summary>Get the default bank account of an organization for a bank type.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Org_ID">organization.</param>
    /// <param name="BankType">bank type.</param>
    /// <returns>default bank account, or <see langword="null"/>.</returns>
    public static MBankAccount? GetDefault(IDictionary<string, object?> ctx, int AD_Org_ID, string? BankType)
    {
        var parameters = new List<object?>
        {
            AD_Org_ID,
            BankType
        };
        const string whereClause =
            " isDefault = 'Y'  AND AD_Org_ID=? AND Exists (select 1 from C_Bank b where b.banktype =? and b.c_Bank_ID=C_BankAccount.C_Bank_ID)";
        return new Query(ctx, Table_Name, whereClause, null)
            .SetParameters(parameters.ToArray())
            .SetOrderBy(I_C_BankAccount.COLUMNNAME_AccountNo)
            .First<MBankAccount>();
    }

    /// <summary>Set Current Next for Bank Account Document.</summary>
    /// <param name="paymentRule">payment rule.</param>
    /// <param name="currentNext">current next.</param>
    public void SetDocumentCurrentNext(string? paymentRule, int currentNext)
    {
        var maybeBankAccountDoc = MBankAccountDoc.Get(C_BankAccount_ID, paymentRule); //	getC_BankAccount_ID()
        if (maybeBankAccountDoc is not null)
        {
            maybeBankAccountDoc.CurrentNext = currentNext;
            maybeBankAccountDoc.Save();
        }
    }

    /// <summary>
    /// Substitution for <c>IBANValidator.getInstance().isValid(...)</c>: ISO 13616 structure (15–34 characters,
    /// two country letters + two check digits, alphanumerics) plus the mod-97 checksum.
    /// </summary>
    /// <param name="iban">IBAN (already trimmed).</param>
    /// <returns>whether the IBAN passes the structural check.</returns>
    private static bool IsValidIban(string iban)
    {
        var code = iban.Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant();
        if (code.Length < 15 || code.Length > 34)
        {
            return false;
        }

        foreach (var character in code)
        {
            var isDigit = character is >= '0' and <= '9';
            var isLetter = character is >= 'A' and <= 'Z';
            if (!isDigit && !isLetter)
            {
                return false;
            }
        }

        if (code[0] is not (>= 'A' and <= 'Z')
            || code[1] is not (>= 'A' and <= 'Z')
            || code[2] is not (>= '0' and <= '9')
            || code[3] is not (>= '0' and <= '9'))
        {
            return false;
        }

        //	Move the first four characters to the end and compute mod 97 (letters A=10 .. Z=35)
        var rearranged = code[4..] + code[..4];
        var remainder = 0;
        foreach (var character in rearranged)
        {
            if (character is >= '0' and <= '9')
            {
                remainder = (remainder * 10 + (character - '0')) % 97;
            }
            else
            {
                remainder = (remainder * 100 + (character - 'A' + 10)) % 97;
            }
        }

        return remainder == 1;
    }
}
