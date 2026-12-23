using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// BP Bank Account Model.
/// Line-for-line port of <c>org.compiere.model.MBPBankAccount</c> (257 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>Util.isEmpty</c> →
/// <see cref="Compiere.Util.Util.IsEmpty(string?)"/> (fully qualified, house rule);
/// <c>org.adempiere.exceptions.AdempiereException</c> → <see cref="AdempiereException"/>; the deprecated Java
/// <c>getOfBPartner</c> keeps an <see cref="ObsoleteAttribute"/>.</para>
/// <para><b>Generated-base substitutions:</b> the C# generator does not emit the Java reference-list constants, so
/// <c>BPBANKACCTUSE_Both</c> (<c>"B"</c>), <c>BPBANKACCTUSE_DirectDebit</c> (<c>"D"</c>),
/// <c>BPBANKACCTUSE_DirectDeposit</c> (<c>"T"</c>), <c>CREDITCARDTYPE_Amex</c> (<c>"A"</c>),
/// <c>CREDITCARDTYPE_Visa</c> (<c>"V"</c>), <c>CREDITCARDTYPE_MasterCard</c> (<c>"M"</c>),
/// <c>CREDITCARDTYPE_Diners</c> (<c>"D"</c>) and <c>CREDITCARDTYPE_Discover</c> (<c>"N"</c>) are declared here with the
/// identical Java values (only the constants this class reads are copied). Flags are the <c>"Y"</c>/<c>"N"</c> strings
/// (<c>setIsACH(false)</c> → <c>"N"</c>, <c>isACH()</c> → <c>IsACH == "Y"</c>).</para>
/// <para><b>Absent dependency — <c>org.apache.commons.validator.routines.IBANValidator</c>:</b> the Apache Commons
/// validator is not ported, so <see cref="BeforeSave"/> uses the private <see cref="IsValidIban"/> structural check —
/// exactly the substitution already documented and implemented in <see cref="MBankAccount"/> (same file shape, same
/// mod-97 checksum, same <c>@ValidationError@ (@Invalid@ @IBAN@)</c> message). The validator's per-country registry is not
/// reproduced, so an unknown country code with a correct mod-97 checksum is accepted where Apache would reject it.</para>
/// <para><b>Absent dependency — <c>org.apache.commons.validator.routines.CreditCardValidator</c>:</b> not ported, so
/// <see cref="IsValidCreditCard"/> reproduces the validator's two checks explicitly (no validator library is invented):
/// the LUHN checksum plus the classic <c>CreditCardType</c> prefix/length rules that Apache's default constructor enables
/// (AMEX/VISA/MASTERCARD/DISCOVER) and that <c>CreditCardValidator.DINERS</c> enables (DINERS only). Java's
/// <c>isValid(...)</c> is <c>LUHN &amp;&amp; any allowed type matches</c>, which is reproduced. The library's newer
/// BIN-range additions and its option bit-mask API are not reproduced (this class never uses them). The same
/// <c>@ValidationError@ (@Invalid@ @CreditCardNumber@)</c> message is thrown on failure.</para>
/// <para><b>Omitted Java members:</b> <c>serialVersionUID</c> (no Java serialization) and the declared-but-never-used
/// private static <c>s_log</c> field (the port has no unused members; Java never logs through it). No other member is
/// omitted.</para>
/// </remarks>
public class MBPBankAccount : X_C_BP_BankAccount
{
    /// <summary>Account use: both ("B"); Java's generated <c>X_C_BP_BankAccount</c> declares it.</summary>
    private const string BPBANKACCTUSE_Both = "B";

    /// <summary>Account use: direct debit ("D"); Java's generated <c>X_C_BP_BankAccount</c> declares it.</summary>
    private const string BPBANKACCTUSE_DirectDebit = "D";

    /// <summary>Account use: direct deposit ("T"); Java's generated <c>X_C_BP_BankAccount</c> declares it.</summary>
    private const string BPBANKACCTUSE_DirectDeposit = "T";

    /// <summary>Credit card type: Amex ("A"); Java's generated <c>X_C_BP_BankAccount</c> declares it.</summary>
    private const string CREDITCARDTYPE_Amex = "A";

    /// <summary>Credit card type: Visa ("V"); Java's generated <c>X_C_BP_BankAccount</c> declares it.</summary>
    private const string CREDITCARDTYPE_Visa = "V";

    /// <summary>Credit card type: MasterCard ("M"); Java's generated <c>X_C_BP_BankAccount</c> declares it.</summary>
    private const string CREDITCARDTYPE_MasterCard = "M";

    /// <summary>Credit card type: Diners ("D"); Java's generated <c>X_C_BP_BankAccount</c> declares it.</summary>
    private const string CREDITCARDTYPE_Diners = "D";

    /// <summary>Credit card type: Discover ("N"); Java's generated <c>X_C_BP_BankAccount</c> declares it.</summary>
    private const string CREDITCARDTYPE_Discover = "N";

    /// <summary>
    /// Get Accounts by BPartner.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="partnerId">partner.</param>
    /// <param name="whereClause">additional where clause.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>the accounts.</returns>
    public static List<MBPBankAccount> GetByPartner(IDictionary<string, object?> ctx, int partnerId, string? whereClause,
        string? trxName)
    {
        var finalWhereClause = MBPBankAccount.COLUMNNAME_C_BPartner_ID + "=?";
        if (whereClause is not null
            && whereClause.Length > 0)
        {
            finalWhereClause += " AND " + whereClause;
        }

        return new Query(ctx, I_C_BP_BankAccount.Table_Name, finalWhereClause, trxName)
            .SetParameters(partnerId)
            .SetOnlyActiveRecords(true)
            .List<MBPBankAccount>();
    }	//	getByPartner

    /// <summary>
    /// Get Accounts by BPartner.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="partnerId">partner.</param>
    /// <returns>the accounts.</returns>
    public static List<MBPBankAccount> GetByPartner(IDictionary<string, object?> ctx, int partnerId)
        => GetByPartner(ctx, partnerId, null, null);

    /// <summary>
    /// Get Accounts by BPartner (replaced by <see cref="GetByPartner(IDictionary{string,object?},int)"/>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="partnerId">partner.</param>
    /// <returns>the accounts.</returns>
    [Obsolete("Deprecated in Java.")]
    public static MBPBankAccount[] GetOfBPartner(IDictionary<string, object?> ctx, int partnerId)
        => GetByPartner(ctx, partnerId).ToArray();

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="bankAccountId">BP bank account.</param>
    /// <param name="trxName">transaction.</param>
    public MBPBankAccount(IDictionary<string, object?> ctx, int bankAccountId, string? trxName)
        : base(ctx, bankAccountId, trxName)
    {
        if (bankAccountId == 0)
        {
            //	setC_BPartner_ID (0);
            IsACH = "N"; //	setIsACH (false)
            BPBankAcctUse = BPBANKACCTUSE_Both;
        }
    }	//	MBP_BankAccount

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MBPBankAccount(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MBP_BankAccount

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="bp">BP.</param>
    /// <param name="bpc">BP contact.</param>
    /// <param name="location">location.</param>
    public MBPBankAccount(IDictionary<string, object?> ctx, MBPartner bp, MUser bpc, MLocation location)
        : this(ctx, 0, bp.Get_TrxName())
    {
        IsACH = "N"; //	setIsACH (false)
        //
        Set_ValueOfColumn(COLUMNNAME_C_BPartner_ID, bp.C_BPartner_ID); //	setC_BPartner_ID (getter-only in the generated base)
        //
        A_Name = bpc.Name;
        A_EMail = bpc.EMail;
        //
        A_Street = location.Address1;
        A_City = location.City;
        A_Zip = location.Postal;
        A_State = location.GetRegionName(true);
        A_Country = location.GetCountryName();
    }	//	MBP_BankAccount

    /// <summary>Bank link.</summary>
    private MBank? m_bank;

    /// <summary>
    /// Is Direct Deposit.
    /// </summary>
    /// <returns><see langword="true"/> if dd.</returns>
    public bool IsDirectDeposit()
    {
        if (IsACH != "Y") //	!isACH()
        {
            return false;
        }

        var s = BPBankAcctUse;
        if (s is null)
        {
            return true;
        }

        return s == BPBANKACCTUSE_Both || s == BPBANKACCTUSE_DirectDeposit;
    }	//	isDirectDeposit

    /// <summary>
    /// Is Direct Debit.
    /// </summary>
    /// <returns><see langword="true"/> if dd.</returns>
    public bool IsDirectDebit()
    {
        if (IsACH != "Y") //	!isACH()
        {
            return false;
        }

        var s = BPBankAcctUse;
        if (s is null)
        {
            return true;
        }

        return s == BPBANKACCTUSE_Both || s == BPBANKACCTUSE_DirectDebit;
    }	//	isDirectDebit

    /// <summary>
    /// Get Bank.
    /// </summary>
    /// <returns>bank, or <see langword="null"/> when no bank is set.</returns>
    public MBank? GetBank()
    {
        var C_Bank_ID = this.C_Bank_ID;
        if (C_Bank_ID == 0)
        {
            return null;
        }

        if (m_bank is null)
        {
            m_bank = new MBank(GetCtx(), C_Bank_ID, Get_TrxName());
        }

        return m_bank;
    }	//	getBank

    /// <summary>
    /// Get Routing No.
    /// </summary>
    /// <returns>routing No.</returns>
    public string? GetRoutingNo()
    {
        var bank = GetBank();
        var rt = RoutingNo;
        if (bank is not null)
        {
            rt = bank.RoutingNo;
        }

        return rt;
    }	//	getRoutingNo

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns><see langword="true"/>.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	maintain routing on bank level
        if (IsACH == "Y" && GetBank() is not null)
        {
            RoutingNo = null;
        }

        // validate IBAN
        if (!global::Compiere.Util.Util.IsEmpty(IBAN))
        {
            var iban = IBAN!;
            if (!IsValidIban(iban.Trim()))
            {
                throw new AdempiereException("@ValidationError@ (@Invalid@ @IBAN@)");
            }

            IBAN = iban.Trim();
        }

        // validate CreditCardNumber
        if (!global::Compiere.Util.Util.IsEmpty(CreditCardNumber))
        {
            var creditCardNumber = CreditCardNumber!;
            if (CREDITCARDTYPE_Amex == CreditCardType
                || CREDITCARDTYPE_Visa == CreditCardType
                || CREDITCARDTYPE_MasterCard == CreditCardType
                || CREDITCARDTYPE_Discover == CreditCardType)
            {
                //	Java: new CreditCardValidator() - for AMEX, VISA, MASTERCARD and DISCOVER
                if (!IsValidCreditCard(creditCardNumber.Trim(), dinersOnly: false))
                {
                    throw new AdempiereException("@ValidationError@ (@Invalid@ @CreditCardNumber@)");
                }

                CreditCardNumber = creditCardNumber.Trim();
            }

            if (CREDITCARDTYPE_Diners == CreditCardType)
            {
                //	Java: new CreditCardValidator(CreditCardValidator.DINERS)
                if (!IsValidCreditCard(creditCardNumber.Trim(), dinersOnly: true))
                {
                    throw new AdempiereException("@ValidationError@ (@Invalid@ @CreditCardNumber@)");
                }

                CreditCardNumber = creditCardNumber.Trim();
            }
        }

        return true;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MBP_BankAccount[");
        sb.Append(GetID())
            .Append(", Name=").Append(A_Name)
            .Append("]");
        return sb.ToString();
    }	//	toString

    /// <summary>
    /// Substitution for <c>IBANValidator.getInstance().isValid(...)</c>: ISO 13616 structure (15–34 characters,
    /// two country letters + two check digits, alphanumerics) plus the mod-97 checksum — the same helper as
    /// <see cref="MBankAccount"/>.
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

    /// <summary>
    /// Substitution for <c>CreditCardValidator.isValid(...)</c>: the LUHN checksum plus the classic
    /// <c>CreditCardType</c> prefix/length rules. <paramref name="dinersOnly"/> selects Java's
    /// <c>new CreditCardValidator(CreditCardValidator.DINERS)</c>; otherwise the default constructor's
    /// AMEX/VISA/MASTERCARD/DISCOVER set is allowed. Java's <c>isValid</c> is
    /// <c>LUHN &amp;&amp; any allowed type matches</c>.
    /// </summary>
    /// <param name="card">card number (already trimmed).</param>
    /// <param name="dinersOnly">only the DINERS type is allowed.</param>
    /// <returns>whether the number passes the checks.</returns>
    private static bool IsValidCreditCard(string card, bool dinersOnly)
    {
        if (card.Length == 0)
        {
            return false;
        }

        if (!LuhnCheck(card))
        {
            return false;
        }

        if (dinersOnly)
        {
            return IsDiners(card);
        }

        return IsAmex(card) || IsVisa(card) || IsMasterCard(card) || IsDiscover(card);
    }

    /// <summary>LUHN (mod 10) checksum over the card digits (Java <c>CreditCardValidator.luhnCheck</c>).</summary>
    /// <param name="card">card number.</param>
    /// <returns>whether the checksum matches.</returns>
    private static bool LuhnCheck(string card)
    {
        var sum = 0;
        var alternate = false;
        for (var i = card.Length - 1; i >= 0; i--)
        {
            if (card[i] is < '0' or > '9')
            {
                return false;
            }

            var digit = card[i] - '0';
            if (alternate)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
            alternate = !alternate;
        }

        return sum % 10 == 0;
    }

    /// <summary>AMEX: 15 digits, prefix 34/37.</summary>
    /// <param name="card">card number.</param>
    /// <returns>whether it matches.</returns>
    private static bool IsAmex(string card)
        => card.Length == 15
           && (card.StartsWith("34", StringComparison.Ordinal) || card.StartsWith("37", StringComparison.Ordinal));

    /// <summary>VISA: 13 or 16 digits, prefix 4.</summary>
    /// <param name="card">card number.</param>
    /// <returns>whether it matches.</returns>
    private static bool IsVisa(string card)
        => (card.Length == 13 || card.Length == 16)
           && card.StartsWith("4", StringComparison.Ordinal);

    /// <summary>MASTERCARD: 16 digits, first two digits 51–55.</summary>
    /// <param name="card">card number.</param>
    /// <returns>whether it matches.</returns>
    private static bool IsMasterCard(string card)
        => card.Length == 16
           && card[0] == '5'
           && card[1] is >= '1' and <= '5';

    /// <summary>DISCOVER: 16 digits, prefix 6011 or 65.</summary>
    /// <param name="card">card number.</param>
    /// <returns>whether it matches.</returns>
    private static bool IsDiscover(string card)
        => card.Length == 16
           && (card.StartsWith("6011", StringComparison.Ordinal) || card.StartsWith("65", StringComparison.Ordinal));

    /// <summary>DINERS: 14 digits, prefix 300–305, 36 or 38.</summary>
    /// <param name="card">card number.</param>
    /// <returns>whether it matches.</returns>
    private static bool IsDiners(string card)
    {
        if (card.Length != 14)
        {
            return false;
        }

        if (card[0] != '3')
        {
            return false;
        }

        if (card[1] == '6' || card[1] == '8')
        {
            return true;
        }

        if (card[1] != '0')
        {
            return false;
        }

        return card[2] is >= '0' and <= '5';
    }
}	//	MBPBankAccount
