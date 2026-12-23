using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Commission definition (has lines).
/// Port of <c>org.compiere.model.MCommission</c> (199 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>.</para>
/// <para>The <c>DOCBASISTYPE_*</c>/<c>FREQUENCYTYPE_*</c> reference-list constants are inherited from Java's
/// generated <c>X_C_Commission</c>, which the C# generator does not emit (same approach as <c>MDocType</c>); they are
/// declared here with the Java values.</para>
/// <para><c>getC_BPartner()</c> is a <c>PO</c> helper that the ported <c>PO</c> slice does not have; the equivalent
/// <see cref="MBPartner"/> row is loaded from <c>C_BPartner_ID</c> instead.</para>
/// <para><c>PO.copyValues(from, to, AD_Client_ID, AD_Org_ID)</c> (Java, protected) has no 4-argument counterpart in
/// the ported <see cref="PO"/>; <c>copyValues(from, to, true)</c> is used followed by
/// <see cref="PO.SetClientOrg(PO)"/>, exactly what the Java overload does.</para>
/// </remarks>
public class MCommission : X_C_Commission
{
    /// <summary>Reference id of the document basis type list.</summary>
    public const int DOCBASISTYPE_AD_Reference_ID = 224;

    /// <summary>Document basis: order.</summary>
    public const string DOCBASISTYPE_Order = "O";

    /// <summary>Document basis: invoice.</summary>
    public const string DOCBASISTYPE_Invoice = "I";

    /// <summary>Document basis: receipt.</summary>
    public const string DOCBASISTYPE_Receipt = "R";

    /// <summary>Document basis: forecast vs invoice.</summary>
    public const string DOCBASISTYPE_ForecastVsInvoice = "F";

    /// <summary>Document basis: forecast vs order.</summary>
    public const string DOCBASISTYPE_ForecastVsOrder = "G";

    /// <summary>Document basis: custom query.</summary>
    public const string DOCBASISTYPE_Custom = "C";

    /// <summary>Reference id of the frequency type list.</summary>
    public const int FREQUENCYTYPE_AD_Reference_ID = 225;

    /// <summary>Frequency: weekly.</summary>
    public const string FREQUENCYTYPE_Weekly = "W";

    /// <summary>Frequency: monthly.</summary>
    public const string FREQUENCYTYPE_Monthly = "M";

    /// <summary>Frequency: quarterly.</summary>
    public const string FREQUENCYTYPE_Quarterly = "Q";

    /// <summary>Frequency: yearly.</summary>
    public const string FREQUENCYTYPE_Yearly = "Y";

    /// <summary>Frequency: biweekly.</summary>
    public const string FREQUENCYTYPE_Biweekly = "B";

    /// <summary>Frequency: six-monthly.</summary>
    public const string FREQUENCYTYPE_Six_Monthly = "S";

    /// <summary>Static logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCommission));

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cCommissionId">Commission or 0 for a new one.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommission(IDictionary<string, object?> ctx, int cCommissionId, string? trxName = null)
        : base(ctx, cCommissionId, trxName)
    {
        if (cCommissionId == 0)
        {
            //	setName (null);
            //	setC_BPartner_ID (0);
            //	setC_Charge_ID (0);
            //	setC_Commission_ID (0);
            //	setC_Currency_ID (0);
            DocBasisType = DOCBASISTYPE_Invoice; //	I
            FrequencyType = FREQUENCYTYPE_Monthly; //	M
            ListDetails = "N";
        }
    }	//	MCommission

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommission(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }	//	MCommission

    /// <summary>Get lines.</summary>
    /// <returns>Array of active lines, ordered by <c>Line</c>.</returns>
    public MCommissionLine[] GetLines()
    {
        //	[ 1867477 ]
        //	FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        const string WhereClause = "IsActive='Y' AND C_Commission_ID=?";
        var list = new Query(GetCtx(), X_C_CommissionLine.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(C_Commission_ID)
            .SetOrderBy("Line")
            .List<MCommissionLine>();
        return [.. list];
    }	//	getLines

    /// <summary>Set date last run.</summary>
    /// <param name="dateLastRun">Date, or <see langword="null"/> to leave the value untouched.</param>
    /// <remarks>Java overrides the generated setter to ignore <see langword="null"/>; the generated C# property is
    /// read-only, so the write goes through <c>PO.set_Value</c>.</remarks>
    public void SetDateLastRun(DateTime? dateLastRun)
    {
        if (dateLastRun is not null)
        {
            Set_Value(COLUMNNAME_DateLastRun, dateLastRun);
        }
    }	//	setDateLastRun

    /// <summary>Copy lines from another commission.</summary>
    /// <param name="otherCom">Source commission.</param>
    /// <returns>Number of lines copied.</returns>
    public int CopyLinesFrom(MCommission? otherCom)
    {
        if (otherCom is null)
        {
            return 0;
        }

        var fromLines = otherCom.GetLines();
        var count = 0;
        foreach (var fromLine in fromLines)
        {
            var line = new MCommissionLine(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(fromLine, line, true);
            //	Java's 4-argument copyValues also assigns client/organization.
            line.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
            line.Set_ValueOfColumn(X_C_CommissionLine.COLUMNNAME_C_Commission_ID, C_Commission_ID);
            if (line.Save())
            {
                count++;
            }
        }

        if (fromLines.Length != count)
        {
            s_log.Log(LogLevel.Severe,
                "copyLinesFrom - Line difference - From=" + fromLines.Length + " <> Saved=" + count);
        }

        return count;
    }	//	copyLinesFrom

    /// <summary>Get the sales representatives of this commission.</summary>
    /// <returns>Business partners; the commission partner when set, otherwise the assigned reps.</returns>
    public List<MBPartner> GetSalesRepsOfCommission()
    {
        var salesRepsList = new List<MBPartner>();
        if (C_BPartner_ID != 0)
        {
            salesRepsList.Add(new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName()));
        }
        else
        {
            salesRepsList = new Query(GetCtx(), X_C_BPartner.Table_Name,
                    "EXISTS(SELECT 1 FROM C_CommissionSalesRep csr "
                    + "WHERE csr.C_BPartner_ID = C_BPartner.C_BPartner_ID "
                    + "AND csr.C_Commission_ID = ? "
                    + "AND csr.IsActive = 'Y')", Get_TrxName())
                .SetParameters(C_Commission_ID)
                .SetOnlyActiveRecords(true)
                .List<MBPartner>();
        }

        return salesRepsList;
    }	//	getSalesRepsOfCommission

    /*----------------------------------------------------------------------------------
     * Helper Method for Get Amount from commission
     ----------------------------------------------------------------------------------*/

    /// <summary>Get the commission amount of an employee sales representative from commission runs.</summary>
    /// <param name="bPartnerId">Business partner.</param>
    /// <param name="from">Date from.</param>
    /// <param name="to">Date to.</param>
    /// <param name="docBasisType">Document basis type, or <see langword="null"/> for all.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The summed commission amount.</returns>
    public static decimal? GetCommissionAmt(int bPartnerId, DateTime? from, DateTime? to, string? docBasisType,
        string? trxName)
    {
        var parameters = new List<object?>();
        var whereClause = string.Empty;
        //	Add BPartner
        parameters.Add(bPartnerId);
        //	Add From and To
        parameters.Add(from);
        parameters.Add(to);
        //	For Doc Basis Type
        if (!global::Compiere.Util.Util.IsEmpty(docBasisType, true))
        {
            parameters.Add(docBasisType);
            whereClause = " AND EXISTS(SELECT 1 FROM C_Commission c "
                          + "					INNER JOIN C_CommissionLine cl ON(cl.C_Commission_ID = c.C_Commission_ID) "
                          + "					WHERE cl.C_CommissionLine_ID = cah.C_CommissionLine_ID "
                          + "					AND c.DocBasisType = ?)";
        }

        var sql = "SELECT COALESCE(SUM(cah.CommissionAmt), 0) "
                  + "FROM C_CommissionRun crh "
                  + "INNER JOIN C_CommissionAmt cah ON(cah.C_CommissionRun_ID = crh.C_CommissionRun_ID) "
                  + "WHERE crh.DocStatus IN('CO', 'CL') "
                  + "AND cah.C_BPartner_ID = ? "
                  + "AND crh.DateDoc BETWEEN ? AND ? "
                  + whereClause;
        //	Valid Value
        return DB.GetSQLValueBDEx(null, sql, [.. parameters]);
    }	//	getCommissionAmt
}	//	MCommission
