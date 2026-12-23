using System.Data.Common;
using System;
using System.Collections.Generic;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Acct
{
    /// <summary>
    /// Post Invoice Documents.
    /// <code>
    /// Table:              C_BankStatement (392)
    /// Document Types:     CMB
    /// </code>
    /// </summary>
    /// <remarks>
    /// <para>Line-for-line port of <c>org.compiere.acct.Doc_BankStatement</c> (310 Java lines), including the
    /// commented-out <c>isInterOrg</c> method (kept as a comment, exactly as in Java) and
    /// <c>getDateAcctColumnName()</c>.</para>
    /// <para>Substitutions and documented gaps (absent model classes, see the batch brief):</para>
    /// <list type="bullet">
    /// <item><description><c>MBankStatement</c> is not ported: the document row is the generated
    /// <see cref="X_C_BankStatement"/> from <c>GetPO()</c>; <c>getLines(false)</c> becomes a <see cref="Query"/> over
    /// <see cref="X_C_BankStatementLine"/> for <c>C_BankStatement_ID</c> ordered by <c>Line</c>.</description></item>
    /// <item><description><c>MBankStatementLine</c> is not ported: <see cref="DocLine_Bank"/> takes the generated
    /// <see cref="X_C_BankStatementLine"/> in this batch.</description></item>
    /// <item><description><c>MBankAccount</c> is not ported: <c>MBankAccount.get(ctx, id)</c> becomes a
    /// <see cref="Query"/> over <see cref="X_C_BankAccount"/> (same row; <c>C_Currency_ID</c>/<c>AD_Org_ID</c> columns).
    /// No new model class is created.</description></item>
    /// <item><description><c>getStatementDate()</c>/<c>getStatementDifference()</c>/<c>getC_BankAccount_ID()</c> →
    /// generated properties of <see cref="X_C_BankStatement"/>; <c>BigDecimal</c> → <see cref="decimal"/>
    /// (<c>decimal?</c> where a column can be null); <c>Env.ZERO</c> → <c>0m</c>.</description></item>
    /// <item><description><c>I_C_BankStatement.COLUMNNAME_StatementDate</c> → the generated
    /// <see cref="I_C_BankStatement.COLUMNNAME_StatementDate"/> constant.</description></item>
    /// </list>
    /// <para>Base contract members relied on (written against the parallel <c>Compiere.Acct.Doc</c>/<c>DocLine</c>/
    /// <c>Fact</c>/<c>FactLine</c> ports):</para>
    /// <list type="bullet">
    /// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType, string? trxName)</c> and the subclass ctor <c>(MAcctSchema[] ass, DbDataReader rs, string? trxName)</c> that <c>DocFactory</c> resolves reflectively.</description></item>
    /// <item><description>fields <c>p_lines</c> (alias <c>PLines</c>), <c>p_Error</c>, <c>log</c> (alias <c>Log</c>); members <c>GetPO()</c>, <c>GetCtx()</c>,
    /// <c>GetTrxName()</c>, <c>LoadDocumentDetails()</c>, <c>GetBalance()</c>, <c>CreateFacts(MAcctSchema)</c>,
    /// <c>GetAccount(int, MAcctSchema)</c>, <c>SetDateDoc(DateTime?)</c>, <c>SetDateAcct(DateTime?)</c>,
    /// <c>GetDateAcct()</c>, <c>SetAmount(int, decimal?)</c>, <c>GetAmount(int)</c>,
    /// <c>SetC_Currency_ID(int)</c>, <c>GetC_Currency_ID()</c>, <c>GetAD_Org_ID()</c>, <c>ToString()</c>;
    /// constants <c>DOCTYPE_BankStatement</c>, <c>AMTTYPE_Gross</c>, <c>ACCTTYPE_*</c>; static
    /// <c>GetDateAcctColumnName()</c> (hidden here with <c>new</c>, as Java hides the static).</description></item>
    /// <item><description><c>DocLine_Bank</c> (same batch): <c>GetC_Payment_ID()</c>, <c>GetAD_Org_ID(bool)</c>,
    /// <c>GetInterestAmt()</c>, <c>GetStmtAmt()</c>, <c>GetTrxAmt()</c>, <c>GetC_Currency_ID()</c>,
    /// <c>GetC_BPartner_ID()</c>, <c>SetC_Period_ID(int)</c>; base <c>DocLine</c>: <c>GetChargeAmt()</c> (decimal),
    /// <c>GetChargeAccount(MAcctSchema, decimal?)</c>, <c>GetAD_Org_ID()</c>.</description></item>
    /// <item><description><c>Fact</c>: ctor, <c>POST_Actual</c>, <c>CreateLine(DocLine?, MAccount?, int, decimal?, decimal?)</c>,
    /// <c>CreateLine(DocLine?, MAccount?, MAccount?, int, decimal?)</c>.</description></item>
    /// <item><description><c>FactLine</c>: <c>GetStmtAmt</c> is on <c>DocLine_Bank</c>; <c>SetAD_Org_ID(int)</c>,
    /// <c>SetC_BPartner_ID(int)</c>.</description></item>
    /// </list>
    /// </remarks>
    public class Doc_BankStatement : Doc
    {
        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="ass">accounting schemata</param>
        /// <param name="rs">Reader positioned on the <c>C_BankStatement</c> row</param>
        /// <param name="trxName">trx</param>
        public Doc_BankStatement(MAcctSchema[] ass, DbDataReader rs, string? trxName)
            : base(ass, typeof(X_C_BankStatement), rs, DOCTYPE_BankStatement, trxName)
        {
        }	//	Doc_Bank

        /// <summary>Bank Account.</summary>
        private int m_C_BankAccount_ID = 0;

        /// <summary>
        /// Load Specific Document Details.
        /// </summary>
        /// <returns>error message or null</returns>
        protected override string? LoadDocumentDetails()
        {
            //	Substitution: MBankStatement is not ported - the C_BankStatement row arrives as X_C_BankStatement.
            var bs = (X_C_BankStatement)GetPO()!;
            SetDateDoc(bs.StatementDate);
            SetDateAcct(bs.StatementDate);	//	Overwritten on Line Level

            m_C_BankAccount_ID = bs.C_BankAccount_ID;
            //	Amounts
            SetAmount(AMTTYPE_Gross, bs.StatementDifference);

            //  Set Bank Account Info (Currency)
            //	Substitution: MBankAccount.get(ctx, id) - same row through the generated X_C_BankAccount.
            var ba = GetBankAccount(m_C_BankAccount_ID);
            SetC_Currency_ID(ba?.C_Currency_ID ?? 0);

            //	Contained Objects
            PLines = LoadLines(bs);
            Log.Fine("Lines=" + (PLines?.Length ?? 0));
            return null;
        }   //  loadDocumentDetails

        /// <summary>
        /// Load Invoice Line. 4 amounts: AMTTYPE_Payment, AMTTYPE_Statement2, AMTTYPE_Charge, AMTTYPE_Interest.
        /// </summary>
        /// <param name="bs">bank statement</param>
        /// <returns>DocLine Array</returns>
        private DocLine[] LoadLines(X_C_BankStatement bs)
        {
            var list = new List<DocLine>();
            //	Substitution: MBankStatement.getLines(false) - same table/order.
            var lines = new Query(GetCtx(), X_C_BankStatementLine.Table_Name, "C_BankStatement_ID=?", GetTrxName())
                .SetParameters(bs.C_BankStatement_ID)
                .SetOrderBy("Line")
                .List<X_C_BankStatementLine>();
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var docLine = new DocLine_Bank(line, this);
                //	Set Date Acct
                if (i == 0)
                    SetDateAcct(line.DateAcct);
                var period = MPeriod.Get(GetCtx(), line.DateAcct, line.AD_Org_ID);
                if (period is not null && period.IsOpen(DOCTYPE_BankStatement, line.DateAcct))
                    docLine.SetC_Period_ID(period.C_Period_ID);
                //
                list.Add(docLine);
            }

            //	Return Array
            return list.ToArray();
        }	//	loadLines

        /// <summary>
        /// Get Source Currency Balance - subtracts line amounts from total - no rounding.
        /// </summary>
        /// <returns>positive amount, if total invoice is bigger than lines</returns>
        public override decimal GetBalance()
        {
            var retValue = 0m;
            var sb = new System.Text.StringBuilder(" [");
            //  Total
            retValue += GetAmount(AMTTYPE_Gross) ?? 0m;
            sb.Append(GetAmount(AMTTYPE_Gross));
            //  - Lines
            var pLines = PLines ?? Array.Empty<DocLine>();
            for (var i = 0; i < pLines.Length; i++)
            {
                var lineBalance = ((DocLine_Bank)pLines[i]).GetStmtAmt() ?? 0m;
                retValue -= lineBalance;
                sb.Append("-").Append(lineBalance);
            }
            sb.Append("]");
            //
            Log.Fine(ToString() + " Balance=" + retValue + sb);
            return retValue;
        }   //  getBalance

        /// <summary>
        /// Create Facts (the accounting logic) for CMB.
        /// <code>
        ///      BankAsset       DR      CR  (Statement)
        ///      BankInTransit   DR      CR              (Payment)
        ///      Charge          DR          (Charge)
        ///      Interest        DR      CR  (Interest)
        /// </code>
        /// </summary>
        /// <param name="as_">accounting schema</param>
        /// <returns>Fact</returns>
        public override List<Fact>? CreateFacts(MAcctSchema as_)
        {
            //  create Fact Header
            var fact = new Fact(this, as_, Fact.POST_Actual);
            // boolean isInterOrg = isInterOrg(as);

            //  Header -- there may be different currency amounts

            var AD_Org_ID = GetBank_Org_ID();	//	Bank Account Org
            //  Lines
            var pLines = PLines ?? Array.Empty<DocLine>();
            for (var i = 0; i < pLines.Length; i++)
            {
                var line = (DocLine_Bank)pLines[i];
                var C_BPartner_ID = line.GetC_BPartner_ID();

                // Avoid usage of clearing accounts
                // If both accounts BankAsset and BankInTransit are equal
                // then remove the posting

                var acct_bank_asset = GetAccount(Doc.ACCTTYPE_BankAsset, as_);
                var acct_bank_in_transit = GetAccount(Doc.ACCTTYPE_BankInTransit, as_);

                // if ((!as.isPostIfClearingEqual()) && acct_bank_asset.equals(acct_bank_in_transit) && (!isInterOrg)) {
                // don't validate interorg on banks for this - normally banks are balanced by orgs
                if (!(as_.IsPostIfClearingEqual == "Y") && acct_bank_asset!.Equals(acct_bank_in_transit))
                {
                    // Not using clearing accounts
                    // just post the difference (if any)

                    var amt_stmt_minus_trx = (line.GetStmtAmt() ?? 0m) - (line.GetTrxAmt() ?? 0m);
                    if (amt_stmt_minus_trx.CompareTo(decimal.Zero) != 0)
                    {
                        //  BankAsset       DR      CR  (Statement minus Payment)
                        var fl = fact.CreateLine(line,
                            GetAccount(Doc.ACCTTYPE_BankAsset, as_),
                            line.GetC_Currency_ID(), amt_stmt_minus_trx);
                        if (fl is not null && AD_Org_ID != 0)
                            fl.SetAD_Org_ID(AD_Org_ID);
                        if (fl is not null && C_BPartner_ID != 0)
                            fl.SetC_BPartner_ID(C_BPartner_ID);
                    }
                }
                else
                {
                    // Normal Adempiere behavior -- unchanged if using clearing accounts

                    //  BankAsset       DR      CR  (Statement)
                    var fl = fact.CreateLine(line,
                        GetAccount(Doc.ACCTTYPE_BankAsset, as_),
                        line.GetC_Currency_ID(), line.GetStmtAmt() ?? 0m);
                    if (fl is not null && AD_Org_ID != 0)
                        fl.SetAD_Org_ID(AD_Org_ID);
                    if (fl is not null && C_BPartner_ID != 0)
                        fl.SetC_BPartner_ID(C_BPartner_ID);

                    //  BankInTransit   DR      CR              (Payment)
                    fl = fact.CreateLine(line,
                        GetAccount(Doc.ACCTTYPE_BankInTransit, as_),
                        line.GetC_Currency_ID(), -(line.GetTrxAmt() ?? 0m));
                    if (fl is not null)
                    {
                        if (C_BPartner_ID != 0)
                            fl.SetC_BPartner_ID(C_BPartner_ID);
                        if (AD_Org_ID != 0)
                            fl.SetAD_Org_ID(AD_Org_ID);
                        else
                            fl.SetAD_Org_ID(line.GetAD_Org_ID(true)); // from payment
                    }
                }
                // End Avoid usage of clearing accounts

                //  Charge          DR          (Charge)
                if (line.GetChargeAmt() > 0m)
                {
                    var fl = fact.CreateLine(line,
                        line.GetChargeAccount(as_, -line.GetChargeAmt()),
                        line.GetC_Currency_ID(), null, line.GetChargeAmt());
                    if (fl is not null && C_BPartner_ID != 0)
                        fl.SetC_BPartner_ID(C_BPartner_ID);
                }
                else
                {
                    var fl = fact.CreateLine(line,
                        line.GetChargeAccount(as_, -line.GetChargeAmt()),
                        line.GetC_Currency_ID(), -line.GetChargeAmt(), null);
                    if (fl is not null && C_BPartner_ID != 0)
                        fl.SetC_BPartner_ID(C_BPartner_ID);
                }

                //  Interest        DR      CR  (Interest)
                if ((line.GetInterestAmt() ?? 0m) < 0m)
                {
                    var fl = fact.CreateLine(line,
                        GetAccount(Doc.ACCTTYPE_InterestExp, as_), GetAccount(Doc.ACCTTYPE_InterestExp, as_),
                        line.GetC_Currency_ID(), -(line.GetInterestAmt() ?? 0m));
                    if (fl is not null && C_BPartner_ID != 0)
                        fl.SetC_BPartner_ID(C_BPartner_ID);
                }
                else
                {
                    var fl = fact.CreateLine(line,
                        GetAccount(Doc.ACCTTYPE_InterestRev, as_), GetAccount(Doc.ACCTTYPE_InterestRev, as_),
                        line.GetC_Currency_ID(), -(line.GetInterestAmt() ?? 0m));
                    if (fl is not null && C_BPartner_ID != 0)
                        fl.SetC_BPartner_ID(C_BPartner_ID);
                }
                //
                //	fact.createTaxCorrection();
            }
            //
            var facts = new List<Fact>();
            facts.Add(fact);
            return facts;
        }   //  createFact

        /** Verify if the posting involves two or more organizations
        @return true if there are more than one org involved on the posting
        private boolean isInterOrg(MAcctSchema as) {
            MAcctSchemaElement elementorg = as.getAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Organization);
            if (elementorg == null || !elementorg.isBalanced()) {
                // no org element or not need to be balanced
                return false;
            }

            if (p_lines.length <= 0) {
                // no lines
                return false;
            }

            int startorg = getBank_Org_ID();
            if (startorg == 0)
                startorg = p_lines[0].getAD_Org_ID();
            // validate if the allocation involves more than one org
            for (int i = 0; i < p_lines.length; i++) {
                if (p_lines[i].getAD_Org_ID() != startorg)
                    return true;
            }

            return false;
        }
         */

        /// <summary>
        /// Get AD_Org_ID from Bank Account.
        /// </summary>
        /// <returns>AD_Org_ID or 0</returns>
        private int GetBank_Org_ID()
        {
            if (m_C_BankAccount_ID == 0)
                return 0;
            //
            var ba = GetBankAccount(m_C_BankAccount_ID);
            return ba?.AD_Org_ID ?? 0;
        }	//	getBank_Org_ID

        /// <summary>
        /// Substitution for the unported <c>MBankAccount.get(ctx, id)</c>: the same row as the generated
        /// <see cref="X_C_BankAccount"/>.
        /// </summary>
        /// <param name="cBankAccountId">bank account</param>
        /// <returns>the row, or null when it does not exist</returns>
        private X_C_BankAccount? GetBankAccount(int cBankAccountId)
        {
            if (cBankAccountId == 0)
                return null;
            return new Query(GetCtx(), X_C_BankAccount.Table_Name, "C_BankAccount_ID=?", GetTrxName())
                .SetParameters(cBankAccountId)
                .First<X_C_BankAccount>();
        }

        /// <summary>
        /// The column name used for the accounting date.
        /// </summary>
        /// <returns><c>StatementDate</c></returns>
        public static new string GetDateAcctColumnName()
        {
            return I_C_BankStatement.COLUMNNAME_StatementDate;
        }
    }   //  Doc_Bank
}
