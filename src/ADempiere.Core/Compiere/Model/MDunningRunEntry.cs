using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Dunning Run Entry Model.
/// Line-for-line port of <c>org.compiere.model.MDunningRunEntry</c> (240 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c>; flags are the <c>"Y"</c>/<c>"N"</c>
/// strings (<c>setProcessed(false)</c> → <c>"N"</c>, <c>isActive()</c> → <c>IsActive == "Y"</c>); the inherited Java
/// <c>log</c> field → a private static <see cref="CLogger"/> (no instance logger on <see cref="PO"/>).</para>
/// <para><b>Generated-base substitutions:</b> the C# generator does not emit the Java reference-list constant
/// <c>SOCREDITSTATUS_CreditStop</c> (declared by Java's generated <c>X_C_BPartner</c>, value <c>"S"</c>), so it is
/// declared here with the identical value. Java's generated <c>X_C_DunningRunEntry.C_DunningRun_ID</c> is getter-only in
/// C#, so its setter is written through the instance <see cref="PO.Set_ValueOfColumn(string, object?)"/>.</para>
/// <para><b>Absent dependency — <c>MDunningRun</c>:</b> the dunning run model is not ported (same documented gap as
/// <c>MDunningRunLine</c>/<c>DunningRunCreate</c>). The parent is kept as the generated <see cref="X_C_DunningRun"/> row of
/// the same table/transaction (the columns Java's model reads), so the parent constructor takes an
/// <see cref="X_C_DunningRun"/> and <see cref="GetParent"/> returns one. Callers can be rebased when the run model is
/// ported; the persisted columns do not change.</para>
/// <para><b>Navigation substitution:</b> Java's generated <c>getC_DunningLevel()</c> is reproduced as
/// <see cref="Get_C_DunningLevel"/>, building the <see cref="MDunningLevel"/> model of the same table/key (the level model
/// is ported, so its real type is used instead of the generated row).</para>
/// <para><b>Absent dependency — <c>BPartnerNoAddressException</c>:</b> the ported exception takes <c>I_C_BPartner</c>,
/// which the generated <c>X_C_BPartner</c> does not implement (the generated interfaces are not implemented by the
/// generated rows), so Java's <c>throw new BPartnerNoAddressException(bp)</c> is raised as an
/// <see cref="AdempiereException"/> with the same <c>@BPartnerNoAddress@</c> message code — the convention already used by
/// the ported <c>MInvoice</c>/<c>DunningRunCreate</c>.</para>
/// <para><b>Omitted Java members:</b> <c>serialVersionUID</c> (no Java serialization). No other member is omitted. Java's
/// <c>getLines().stream().forEach(...)</c> becomes a <c>foreach</c> over the same list.</para>
/// <para><b>Rebase note:</b> this real class removes the <c>MDunningRunEntry</c> gap documented in
/// <c>MDunningRunLine</c> and <c>DunningRunCreate</c>; those compiled files were not edited by this port.</para>
/// </remarks>
public class MDunningRunEntry : X_C_DunningRunEntry
{
    /// <summary>SO credit status: credit stop ("S"); Java's generated <c>X_C_BPartner</c> declares it.</summary>
    private const string SOCREDITSTATUS_CreditStop = "S";

    /// <summary>Logger (Java's inherited <c>log</c> field).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MDunningRunEntry));

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_DunningRunEntry_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MDunningRunEntry(IDictionary<string, object?> ctx, int C_DunningRunEntry_ID, string? trxName)
        : base(ctx, C_DunningRunEntry_ID, trxName)
    {
        if (C_DunningRunEntry_ID == 0)
        {
            //	setC_BPartner_ID (0);
            //	setC_BPartner_Location_ID (0);
            //	setAD_User_ID (0);

            //	setSalesRep_ID (0);
            //	setC_Currency_ID (0);
            Amt = 0m; //	setAmt (Env.ZERO)
            Qty = 0m; //	setQty (Env.ZERO)
            Processed = "N"; //	setProcessed (false)
        }
    }	//	MDunningRunEntry

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MDunningRunEntry(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MDunningRunEntry

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="parent">parent (the generated dunning run row; <c>MDunningRun</c> is not ported).</param>
    public MDunningRunEntry(X_C_DunningRun parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueOfColumn(COLUMNNAME_C_DunningRun_ID, parent.C_DunningRun_ID); //	setC_DunningRun_ID (getter-only in the generated base)
        m_parent = parent;
    }	//	MDunningRunEntry

    /// <summary>Parent.</summary>
    private X_C_DunningRun? m_parent;

    /// <summary>
    /// Set BPartner.
    /// </summary>
    /// <param name="bp">partner.</param>
    /// <param name="isSOTrx">SO.</param>
    public void SetBPartner(MBPartner bp, bool isSOTrx)
    {
        C_BPartner_ID = bp.C_BPartner_ID;
        var locations = bp.GetLocations(false);
        //	Location
        if (locations.Length == 1)
        {
            C_BPartner_Location_ID = locations[0].C_BPartner_Location_ID;
        }
        else
        {
            MBPartnerLocation? firstActive = null;
            MBPartnerLocation? firstBillTo = null;
            foreach (var location in locations)
            {
                if (location.IsActive != "Y")
                {
                    continue;
                }
                else if (firstActive is null)
                {
                    firstActive = location;
                }

                if ((location.IsPayFrom == "Y" && isSOTrx)
                    || (location.IsRemitTo == "Y" && !isSOTrx))
                {
                    C_BPartner_Location_ID = location.C_BPartner_Location_ID;
                    break;
                }
                else if (firstBillTo is null && location.IsBillTo == "Y")
                {
                    firstBillTo = location;
                }
            }

            // If IsPayFrom or isRemitTo is not found among the BP Locations, check IsBillTo
            // if that isn't available, we should use any active location
            if (C_BPartner_Location_ID == 0)
            {
                if (firstBillTo is not null)
                {
                    C_BPartner_Location_ID = firstBillTo.C_BPartner_Location_ID;
                }
                else if (firstActive is not null)
                {
                    var msg = "@C_BPartner_ID@ " + bp.Name;
                    if (isSOTrx)
                    {
                        msg += " @No@ @IsPayFrom@";
                    }
                    else
                    {
                        msg += " @No@ @IsRemitTo@";
                    }

                    msg += " & @IsBillTo@";
                    s_log.Info(msg);
                    C_BPartner_Location_ID = firstActive.C_BPartner_Location_ID;
                }
            }
        }

        if (C_BPartner_Location_ID == 0)
        {
            //	Java throws BPartnerNoAddressException; that class takes I_C_BPartner, which the generated row does not
            //	implement, so the same message code is raised as an AdempiereException (see the type remarks).
            throw new AdempiereException("@BPartnerNoAddress@ - " + bp.Value + "_" + bp.Name);
        }

        //	User with location
        var users = MUser.GetOfBPartner(GetCtx(), bp.C_BPartner_ID, Get_TrxName());
        if (users.Length == 1)
        {
            AD_User_ID = users[0].AD_User_ID;
        }
        else
        {
            foreach (var user in users)
            {
                if (user.C_BPartner_Location_ID == C_BPartner_Location_ID)
                {
                    AD_User_ID = user.AD_User_ID;
                    break;
                }
            }
        }

        //
        var salesRepId = bp.SalesRep_ID;
        if (salesRepId != 0)
        {
            SalesRep_ID = salesRepId;
        }
    }	//	setBPartner

    /// <summary>
    /// Get Lines.
    /// </summary>
    /// <returns>array of all lines for this run.</returns>
    public List<MDunningRunLine> GetLines()
        => GetLines(false);

    /// <summary>
    /// Get Lines.
    /// </summary>
    /// <param name="onlyInvoices">only with invoices.</param>
    /// <returns>array of all lines for this run.</returns>
    public List<MDunningRunLine> GetLines(bool onlyInvoices)
    {
        var whereClause = "C_DunningRunEntry_ID=?";
        if (onlyInvoices)
        {
            whereClause += " AND C_Invoice_ID IS NOT NULL";
        }

        //
        return new Query(
                GetCtx(),
                I_C_DunningRunLine.Table_Name,
                whereClause,
                Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(C_DunningRunEntry_ID)
            .List<MDunningRunLine>();
    }	//	getLines

    /// <summary>
    /// Check whether has Invoices.
    /// </summary>
    /// <returns><see langword="true"/> if it has Invoices.</returns>
    public bool HasInvoices()
    {
        const string Sql = "SELECT COUNT(*) FROM C_DunningRunLine WHERE C_DunningRunEntry_ID=? AND C_Invoice_ID IS NOT NULL";
        return DB.GetSQLValue(Get_TrxName(), Sql, C_DunningRunEntry_ID) > 0;
    }	//	hasInvoices

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>dunning run (the generated row; <c>MDunningRun</c> is not ported).</returns>
    public X_C_DunningRun GetParent()
    {
        if (m_parent is null)
        {
            m_parent = new X_C_DunningRun(GetCtx(), C_DunningRun_ID, Get_TrxName());
        }

        return m_parent;
    }	//	getParent

    /// <summary>
    /// Java's generated navigation <c>getC_DunningLevel()</c>: the level model of this entry.
    /// </summary>
    /// <returns>the dunning level.</returns>
    private MDunningLevel Get_C_DunningLevel()
        => new(GetCtx(), C_DunningLevel_ID, Get_TrxName());

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        var level = Get_C_DunningLevel();
        //	Set Amt
        if (Processed == "Y") //	isProcessed()
        {
            foreach (var line in GetLines())
            {
                line.Processed = "Y"; //	setProcessed(true)
                line.SaveEx(Get_TrxName());
            }

            if (level.IsSetCreditStop == "Y" //	isSetCreditStop()
                || level.IsSetPaymentTerm == "Y") //	isSetPaymentTerm()
            {
                var thisBPartner = MBPartner.Get(GetCtx(), C_BPartner_ID)!;
                if (level.IsSetCreditStop == "Y")
                {
                    thisBPartner.SOCreditStatus = SOCREDITSTATUS_CreditStop;
                }

                if (level.IsSetPaymentTerm == "Y")
                {
                    thisBPartner.C_PaymentTerm_ID = level.C_PaymentTerm_ID;
                }

                thisBPartner.SaveEx();
            }
        }

        return true;
    }	//	beforeSave
}	//	MDunningRunEntry
