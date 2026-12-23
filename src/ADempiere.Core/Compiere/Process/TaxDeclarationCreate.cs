using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Tax Declaration.
/// Port of <c>org.compiere.process.TaxDeclarationCreate</c> (191 lines) and of its generated parent
/// <c>org.compiere.process.TaxDeclarationCreateAbstract</c>.
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>PreparedStatement</c> → <see cref="SqlStatement"/> (parameters are bound when prepared, because the ported
/// statement has no <c>setTimestamp</c>/<c>setInt</c>); <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>. The Java <c>finally { DB.close(rs, pstmt); }</c> blocks become
/// <c>using</c> declarations.</para>
/// <para><c>TaxDeclarationCreateAbstract</c> is not ported: its parameter constants, fields and <c>prepare()</c> body
/// are folded into this class, and the generated process id/value/name accessors the process never calls are omitted
/// (unused members). <c>super.prepare()</c> therefore reads the three parameters here.</para>
/// <para><c>AdempiereSystemError</c> is not ported as a separate type; the not-found failure is thrown as
/// <see cref="AdempiereException"/> with the same message (the project convention).</para>
/// <para>Substitutions for classes that are not on disk:</para>
/// <list type="bullet">
/// <item><c>MTaxDeclarationLine</c> and <c>MTaxDeclarationAcct</c> exist only as generated-row proxies in the port
/// (id and reader constructors), so their Java parent constructors
/// <c>MTaxDeclarationLine(MTaxDeclaration, MInvoice, MInvoiceTax)</c> and
/// <c>MTaxDeclarationAcct(MTaxDeclaration, MFactAcct)</c> are reproduced in
/// <see cref="NewTaxDeclarationLine"/> and <see cref="NewTaxDeclarationAcct"/> with the same assignments and the same
/// standard-constructor defaults. Columns the generated row exposes read-only are written with
/// <see cref="PO.Set_ValueOfColumn"/> (the public equivalent of Java's <c>set_ValueNoCheck</c>), the
/// updateable ones (<c>Line</c>) with their property.</item>
/// <item>The Java <c>MInvoiceLine[] lines = invoice.getLines();</c> block is commented out in the original
/// (<c>/** ... **/</c>) and is kept as a comment only; only the invoice-tax rows and the <c>Fact_Acct</c> rows are
/// created, exactly as the Java method executes.</item>
/// </list>
/// </remarks>
public class TaxDeclarationCreate : SvrProcess
{
    /// <summary>Tax Declaration (Java <c>taxDeclaration</c>).</summary>
    private MTaxDeclaration taxDeclaration = null!;

    /// <summary>TD Lines (Java <c>m_noLines</c>).</summary>
    private int m_noLines;

    /// <summary>TD Accts (Java <c>m_noAccts</c>).</summary>
    private int m_noAccts;

    /// <summary>Parameter value for Delete old/existing records (Java <c>isDeleteOld</c>).</summary>
    private bool isDeleteOld;

    /// <summary>Parameter value for UseDateAcct (Java <c>isUseDateAcct</c>).</summary>
    private bool isUseDateAcct;

    /// <summary>Parameter value for OnlyPosted (Java <c>isOnlyPosted</c>).</summary>
    private bool isOnlyPosted;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// The body of <c>TaxDeclarationCreateAbstract.prepare()</c>.
    /// </summary>
    protected override void Prepare()
    {
        //	Java: super.prepare();
        isDeleteOld = GetParameterAsBoolean("DeleteOld");
        isUseDateAcct = GetParameterAsBoolean("UseDateAcct");
        isOnlyPosted = GetParameterAsBoolean("OnlyPosted");
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        log.Info("C_TaxDeclaration_ID=" + GetRecord_ID());
        taxDeclaration = new MTaxDeclaration(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (taxDeclaration.GetID() == 0)
        {
            //	Java: throw new AdempiereSystemError (...)
            throw new AdempiereException("@NotFound@ @C_TaxDeclaration_ID@ = " + GetRecord_ID());
        }

        if (isDeleteOld)
        {
            //	Delete old
            var sql = "DELETE C_TaxDeclarationLine WHERE C_TaxDeclaration_ID=?";
            var no = DB.ExecuteUpdate(sql, new object?[] { taxDeclaration.C_TaxDeclaration_ID }, Get_TrxName());
            if (no != 0)
            {
                log.Config("Delete Line #" + no);
            }

            sql = "DELETE C_TaxDeclarationAcct WHERE C_TaxDeclaration_ID=?";
            no = DB.ExecuteUpdate(sql, new object?[] { taxDeclaration.C_TaxDeclaration_ID }, Get_TrxName());
            if (no != 0)
            {
                log.Config("Delete Acct #" + no);
            }
        }

        //	Get Invoices
        var sqlCreate = new StringBuilder("SELECT * FROM C_Invoice i ");

        if (isUseDateAcct)
        {
            sqlCreate.Append(" WHERE TRUNC(i.DateAcct, 'DD') >= ? AND TRUNC(i.DateAcct, 'DD') <= ? ");
        }
        else
        {
            sqlCreate.Append(" WHERE TRUNC(i.DateInvoiced, 'DD') >= ? AND TRUNC(i.DateInvoiced, 'DD') <= ? ");
        }

        sqlCreate.Append(" AND Processed = 'Y' ");
        if (isOnlyPosted)
        {
            sqlCreate.Append(" AND i.Posted = 'Y' ");
        }

        sqlCreate.Append(" AND NOT EXISTS (SELECT * FROM C_TaxDeclarationLine tdl "
                         + "WHERE i.C_Invoice_ID=tdl.C_Invoice_ID)");
        var noInvoices = 0;
        try
        {
            //	Java: pstmt.setTimestamp(1, getDateFrom()); pstmt.setTimestamp(2, getDateTo());
            using var pstmt = DB.PrepareStatement(sqlCreate.ToString(),
                new object?[] { taxDeclaration.DateFrom, taxDeclaration.DateTo }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                Create(new MInvoice(GetCtx(), rs, null));	//	no lock
                noInvoices++;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sqlCreate.ToString(), e);
        }

        return "@C_Invoice_ID@ #" + noInvoices
                                   + " (" + m_noLines + ", " + m_noAccts + ")";
    }	//	doIt

    /// <summary>
    /// Create Data.
    /// </summary>
    /// <param name="invoice">invoice.</param>
    private void Create(MInvoice invoice)
    {
        /*	Lines					**
        MInvoiceLine[] lines = invoice.getLines();
        for (int i = 0; i < lines.length; i++)
        {
            MInvoiceLine line = lines[i];
            if (line.isDescription())
                continue;
            //
            MTaxDeclarationLine tdl = new MTaxDeclarationLine (m_td, invoice, line);
            tdl.setLine((m_noLines+1) * 10);
            if (tdl.save())
                m_noLines++;
        }
        */

        /* Invoice Tax */
        var taxes = invoice.getTaxes(false);
        foreach (var tLine in taxes)
        {
            //
            var tdl = NewTaxDeclarationLine(taxDeclaration, invoice, tLine);
            tdl.Line = (m_noLines + 1) * 10;
            if (tdl.Save())
            {
                m_noLines++;
            }
        }

        /*	Acct					*/
        var sql = "SELECT * FROM Fact_Acct WHERE AD_Table_ID=? AND Record_ID=?";
        try
        {
            //	Java: pstmt.setInt(1, MInvoice.Table_ID); pstmt.setInt(2, invoice.getC_Invoice_ID());
            using var pstmt = DB.PrepareStatement(sql,
                new object?[] { MInvoice.Table_ID, invoice.C_Invoice_ID }, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var fact = new MFactAcct(GetCtx(), rs, null);	//	no lock
                var tda = NewTaxDeclarationAcct(taxDeclaration, fact);
                tda.Line = (m_noAccts + 1) * 10;
                if (tda.Save())
                {
                    m_noAccts++;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
    }	//	invoice

    /// <summary>
    /// Reproduces the Java parent constructor <c>MTaxDeclarationLine(MTaxDeclaration, MInvoice, MInvoiceTax)</c>,
    /// including the defaults of its standard constructor (the ported <see cref="MTaxDeclarationLine"/> proxy only has
    /// the id/reader constructors).
    /// </summary>
    /// <param name="parent">Parent tax declaration.</param>
    /// <param name="invoice">Invoice.</param>
    /// <param name="tLine">Invoice tax line.</param>
    /// <returns>The new, unsaved declaration line.</returns>
    private MTaxDeclarationLine NewTaxDeclarationLine(MTaxDeclaration parent, MInvoice invoice, MInvoiceTax tLine)
    {
        var tdl = new MTaxDeclarationLine(GetCtx(), 0, Get_TrxName());
        //	Standard constructor defaults
        tdl.Set_ValueOfColumn("IsManual", "Y");	//	Java: setIsManual(true)
        tdl.Set_ValueOfColumn("TaxAmt", 0m);	//	Java: setTaxAmt(Env.ZERO)
        tdl.Set_ValueOfColumn("TaxBaseAmt", 0m);	//	Java: setTaxBaseAmt(Env.ZERO)
        //	Parent constructor
        tdl.SetClientOrg(invoice);
        tdl.Set_ValueOfColumn("C_TaxDeclaration_ID", parent.C_TaxDeclaration_ID);
        tdl.Set_ValueOfColumn("IsManual", "N");	//	Java: setIsManual(false)
        //
        tdl.Set_ValueOfColumn("C_Invoice_ID", invoice.C_Invoice_ID);
        tdl.Set_ValueOfColumn("C_BPartner_ID", invoice.C_BPartner_ID);
        tdl.Set_ValueOfColumn("C_Currency_ID", invoice.C_Currency_ID);
        tdl.Set_ValueOfColumn("DateAcct", invoice.DateAcct);
        //
        tdl.Set_ValueOfColumn("C_Tax_ID", tLine.C_Tax_ID);
        tdl.Set_ValueOfColumn("TaxBaseAmt", tLine.TaxBaseAmt);
        tdl.Set_ValueOfColumn("TaxAmt", tLine.TaxAmt);
        return tdl;
    }	//	NewTaxDeclarationLine

    /// <summary>
    /// Reproduces the Java parent constructor <c>MTaxDeclarationAcct(MTaxDeclaration, MFactAcct)</c> (the ported
    /// <see cref="MTaxDeclarationAcct"/> proxy only has the id/reader constructors).
    /// </summary>
    /// <param name="parent">Parent tax declaration.</param>
    /// <param name="fact">Accounting fact.</param>
    /// <returns>The new, unsaved declaration accounting line.</returns>
    private MTaxDeclarationAcct NewTaxDeclarationAcct(MTaxDeclaration parent, MFactAcct fact)
    {
        var tda = new MTaxDeclarationAcct(GetCtx(), 0, Get_TrxName());
        tda.SetClientOrg(fact);
        tda.Set_ValueOfColumn("C_TaxDeclaration_ID", parent.C_TaxDeclaration_ID);
        //
        tda.Set_ValueOfColumn("Fact_Acct_ID", fact.Fact_Acct_ID);
        tda.Set_ValueOfColumn("C_AcctSchema_ID", fact.C_AcctSchema_ID);
        return tda;
    }	//	NewTaxDeclarationAcct
}	//	TaxDeclarationCreate
