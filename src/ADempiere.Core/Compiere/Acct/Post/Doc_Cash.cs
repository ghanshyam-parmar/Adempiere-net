using System.Data.Common;
using System;
using System.Collections.Generic;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Acct
{
    /// <summary>
    /// Post Invoice Documents.
    /// <code>
    /// Table:              C_Cash (407)
    /// Document Types:     CMC
    /// </code>
    /// </summary>
    /// <remarks>
    /// <para>Line-for-line port of <c>org.compiere.acct.Doc_Cash</c> (259 Java lines).</para>
    /// <para>Substitutions and documented gaps (absent model classes, see the batch brief):</para>
    /// <list type="bullet">
    /// <item><description><c>MCash</c> is not ported: the document row is the generated <see cref="X_C_Cash"/> returned by
    /// <c>GetPO()</c> (the factory resolves the table to <c>X_C_Cash</c>). Its <c>getLines(false)</c> becomes a
    /// <see cref="Query"/> over <see cref="X_C_CashLine"/> for <c>C_Cash_ID</c> ordered by <c>Line</c> — the same rows and
    /// order as <c>MCash.getLines(false)</c>.</description></item>
    /// <item><description><c>MCashLine</c> is not ported: <see cref="DocLine_Cash"/> takes the generated
    /// <see cref="X_C_CashLine"/> in this batch (see that class). No new model class is created.</description></item>
    /// <item><description><c>MCashBook.get(ctx, id)</c> is ported as <c>MCashBook.Get(ctx, id)</c>; <c>getStatementDate</c>/
    /// <c>getStatementDifference</c> → generated properties <c>StatementDate</c>/<c>StatementDifference</c>.</description></item>
    /// <item><description><c>BigDecimal</c> → <see cref="decimal"/> (<c>decimal?</c> where the column may be null);
    /// <c>Env.ZERO</c> → <c>0m</c>; the <c>StringBuffer</c> balance trace in <c>getBalance</c> → <see cref="StringBuilder"/>
    /// (its value is only logged, exactly as in Java, and the method still returns zero).</description></item>
    /// <item><description><c>Level.SEVERE</c> → <see cref="LogLevel.Severe"/>.</description></item>
    /// </list>
    /// <para>Base contract members relied on (written against the parallel <c>Compiere.Acct.Doc</c>/<c>DocLine</c>/
    /// <c>Fact</c>/<c>FactLine</c> ports):</para>
    /// <list type="bullet">
    /// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType, string? trxName)</c> and the subclass ctor <c>(MAcctSchema[] ass, DbDataReader rs, string? trxName)</c> that <c>DocFactory</c> resolves reflectively.</description></item>
    /// <item><description>fields <c>p_lines</c> (<c>DocLine[]?</c>, alias <c>PLines</c>), <c>p_Error</c>, <c>log</c> (alias <c>Log</c>); members <c>GetPO()</c>,
    /// <c>GetCtx()</c>, <c>GetTrxName()</c>, <c>LoadDocumentDetails()</c>, <c>GetBalance()</c>,
    /// <c>CreateFacts(MAcctSchema)</c>, <c>GetAccount(int, MAcctSchema)</c>, <c>SetDateDoc(DateTime?)</c>,
    /// <c>SetAmount(int, decimal?)</c>, <c>GetAmount(int)</c>, <c>SetC_CashBook_ID(int)</c>,
    /// <c>GetC_CashBook_ID()</c>, <c>SetC_BankAccount_ID(int)</c>, <c>GetC_BankAccount_ID()</c>,
    /// <c>SetC_Currency_ID(int)</c>, <c>GetC_Currency_ID()</c>, <c>ToString()</c>; constants <c>DOCTYPE_CashJournal</c>,
    /// <c>AMTTYPE_Gross</c>, <c>ACCTTYPE_*</c>.</description></item>
    /// <item><description><c>DocLine_Cash</c> (same batch): <c>GetCashType()</c>, <c>GetAmount()</c>,
    /// <c>GetC_BankAccount_ID()</c>, the <c>CASHTYPE_*</c> constants; base <c>DocLine</c>: <c>GetC_Currency_ID()</c>,
    /// <c>GetChargeAccount(MAcctSchema, decimal?)</c>, <c>GetAmtSource()</c> (decimal).</description></item>
    /// <item><description><c>Fact</c>: <c>Fact(Doc, MAcctSchema, string)</c>, <c>POST_Actual</c>,
    /// <c>CreateLine(DocLine?, MAccount?, int, decimal?, decimal?)</c>, <c>CreateLine(DocLine?, MAccount?, int, decimal?)</c>.</description></item>
    /// </list>
    /// </remarks>
    public class Doc_Cash : Doc
    {
        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="ass">accounting schemata</param>
        /// <param name="rs">Reader positioned on the <c>C_Cash</c> row</param>
        /// <param name="trxName">trx</param>
        public Doc_Cash(MAcctSchema[] ass, DbDataReader rs, string? trxName)
            : base(ass, typeof(X_C_Cash), rs, DOCTYPE_CashJournal, trxName)
        {
        }	//	Doc_Cash

        /// <summary>
        /// Load Specific Document Details.
        /// </summary>
        /// <returns>error message or null</returns>
        protected override string? LoadDocumentDetails()
        {
            //	Substitution: MCash is not ported - the C_Cash row arrives as the generated X_C_Cash.
            var cash = (X_C_Cash)GetPO()!;
            SetDateDoc(cash.StatementDate);

            //	Amounts
            SetAmount(AMTTYPE_Gross, cash.StatementDifference);

            //  Set CashBook Org & Currency
            var cb = MCashBook.Get(GetCtx(), cash.C_CashBook_ID);
            SetC_CashBook_ID(cb.C_CashBook_ID);
            SetC_Currency_ID(cb.C_Currency_ID);

            //	Contained Objects
            PLines = LoadLines(cash, cb);
            Log.Fine("Lines=" + (PLines?.Length ?? 0));
            return null;
        }   //  loadDocumentDetails

        /// <summary>
        /// Load Cash Line.
        /// </summary>
        /// <param name="cash">cash journal</param>
        /// <param name="cb">cash book</param>
        /// <returns>DocLine Array</returns>
        private DocLine[] LoadLines(X_C_Cash cash, MCashBook cb)
        {
            var list = new List<DocLine>();
            //	Substitution: MCash.getLines(false) - same table/order.
            var lines = new Query(GetCtx(), X_C_CashLine.Table_Name, "C_Cash_ID=?", GetTrxName())
                .SetParameters(cash.C_Cash_ID)
                .SetOrderBy("Line")
                .List<X_C_CashLine>();
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var docLine = new DocLine_Cash(line, this);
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
            var sb = new StringBuilder(" [");
            //  Total
            retValue += GetAmount(AMTTYPE_Gross) ?? 0m;
            sb.Append(GetAmount(AMTTYPE_Gross));
            //  - Lines
            var pLines = PLines ?? Array.Empty<DocLine>();
            for (var i = 0; i < pLines.Length; i++)
            {
                retValue -= pLines[i].GetAmtSource();
                sb.Append("-").Append(pLines[i].GetAmtSource());
            }
            sb.Append("]");
            //
            Log.Fine(ToString() + " Balance=" + retValue + sb);
            //	return retValue;
            return 0m;    //  Lines are balanced
        }   //  getBalance

        /// <summary>
        /// Create Facts (the accounting logic) for CMC.
        /// <code>
        ///  Expense
        ///          CashExpense     DR
        ///          CashAsset               CR
        ///  Receipt
        ///          CashAsset       DR
        ///          CashReceipt             CR
        ///  Charge
        ///          Charge          DR
        ///          CashAsset               CR
        ///  Difference
        ///          CashDifference  DR
        ///          CashAsset               CR
        ///  Invoice
        ///          CashAsset       DR
        ///          CashTransfer            CR
        ///  Transfer
        ///          BankInTransit   DR
        ///          CashAsset               CR
        /// </code>
        /// </summary>
        /// <param name="as_">account schema</param>
        /// <returns>Fact</returns>
        public override List<Fact>? CreateFacts(MAcctSchema as_)
        {
            //  Need to have CashBook
            if (GetC_CashBook_ID() == 0)
            {
                p_Error = "C_CashBook_ID not set";
                Log.Log(LogLevel.Severe, "C_CashBook_ID not set");
                return null;
            }

            //  create Fact Header
            var fact = new Fact(this, as_, Fact.POST_Actual);

            //  Header posting amt as Invoices and Transfer could be differenet currency
            //  CashAsset Total
            decimal assetAmt = 0m;

            //  Lines
            var pLines = PLines ?? Array.Empty<DocLine>();
            for (var i = 0; i < pLines.Length; i++)
            {
                var line = (DocLine_Cash)pLines[i];
                var cashType = line.GetCashType();

                if (DocLine_Cash.CASHTYPE_EXPENSE.Equals(cashType))
                {   //  amount is negative
                    //  CashExpense     DR
                    //  CashAsset               CR
                    fact.CreateLine(line, GetAccount(Doc.ACCTTYPE_CashExpense, as_),
                        GetC_Currency_ID(), -(line.GetAmount() ?? 0m), null);
                    //	fact.createLine(line, getAccount(Doc.ACCTTYPE_CashAsset, as),
                    //		p_vo.C_Currency_ID, null, line.getAmount().negate());
                    assetAmt -= -(line.GetAmount() ?? 0m);
                }
                else if (DocLine_Cash.CASHTYPE_RECEIPT.Equals(cashType))
                {   //  amount is positive
                    //  CashAsset       DR
                    //  CashReceipt             CR
                    //	fact.createLine(line, getAccount(Doc.ACCTTYPE_CashAsset, as),
                    //		p_vo.C_Currency_ID, line.getAmount(), null);
                    assetAmt += line.GetAmount() ?? 0m;
                    fact.CreateLine(line, GetAccount(Doc.ACCTTYPE_CashReceipt, as_),
                        GetC_Currency_ID(), null, line.GetAmount());
                }
                else if (DocLine_Cash.CASHTYPE_CHARGE.Equals(cashType))
                {   //  amount is negative
                    //  Charge          DR
                    //  CashAsset               CR
                    fact.CreateLine(line, line.GetChargeAccount(as_, -(line.GetAmount() ?? 0m)),
                        GetC_Currency_ID(), -(line.GetAmount() ?? 0m));
                    //	fact.createLine(line, getAccount(Doc.ACCTTYPE_CashAsset, as),
                    //		p_vo.C_Currency_ID, null, line.getAmount().negate());
                    assetAmt -= -(line.GetAmount() ?? 0m);
                }
                else if (DocLine_Cash.CASHTYPE_DIFFERENCE.Equals(cashType))
                {   //  amount is pos/neg
                    //  CashDifference  DR
                    //  CashAsset               CR
                    fact.CreateLine(line, GetAccount(Doc.ACCTTYPE_CashDifference, as_),
                        GetC_Currency_ID(), -(line.GetAmount() ?? 0m));
                    //	fact.createLine(line, getAccount(Doc.ACCTTYPE_CashAsset, as),
                    //		p_vo.C_Currency_ID, line.getAmount());
                    assetAmt += line.GetAmount() ?? 0m;
                }
                else if (DocLine_Cash.CASHTYPE_INVOICE.Equals(cashType))
                {   //  amount is pos/neg
                    //  CashAsset       DR      dr      --   Invoice is in Invoice Currency !
                    //  CashTransfer    cr      CR
                    if (line.GetC_Currency_ID() == GetC_Currency_ID())
                        assetAmt += line.GetAmount() ?? 0m;
                    else
                        fact.CreateLine(line,
                            GetAccount(Doc.ACCTTYPE_CashAsset, as_),
                            line.GetC_Currency_ID(), line.GetAmount() ?? 0m);
                    fact.CreateLine(line,
                        GetAccount(Doc.ACCTTYPE_CashTransfer, as_),
                        line.GetC_Currency_ID(), -(line.GetAmount() ?? 0m));
                }
                else if (DocLine_Cash.CASHTYPE_TRANSFER.Equals(cashType))
                {   //  amount is pos/neg
                    //  BankInTransit   DR      dr      --  Transfer is in Bank Account Currency
                    //  CashAsset       dr      CR
                    var temp = GetC_BankAccount_ID();
                    SetC_BankAccount_ID(line.GetC_BankAccount_ID());
                    fact.CreateLine(line,
                        GetAccount(Doc.ACCTTYPE_BankInTransit, as_),
                        line.GetC_Currency_ID(), -(line.GetAmount() ?? 0m));
                    SetC_BankAccount_ID(temp);
                    if (line.GetC_Currency_ID() == GetC_Currency_ID())
                        assetAmt += line.GetAmount() ?? 0m;
                    else
                        fact.CreateLine(line,
                            GetAccount(Doc.ACCTTYPE_CashAsset, as_),
                            line.GetC_Currency_ID(), line.GetAmount() ?? 0m);
                }
            }	//  lines

            if (assetAmt.CompareTo(decimal.Zero) != 0)
            {  // Carlos Ruiz - globalqss [BF 2904269]
                //  Cash Asset
                fact.CreateLine(null, GetAccount(Doc.ACCTTYPE_CashAsset, as_),
                    GetC_Currency_ID(), assetAmt);
            }

            //
            var facts = new List<Fact>();
            facts.Add(fact);
            return facts;
        }   //  createFact
    }   //  Doc_Cash
}
