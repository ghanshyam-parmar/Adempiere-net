using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Project Processor Queued.
/// Line-for-line port of <c>org.compiere.model.MProjectProcessorQueued</c> (70 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage16</c>.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>first()</c> → <see cref="Query.First{T}()"/>
/// (the ported <see cref="Query"/> has no <c>first</c> member); <c>getCtx()</c>/<c>get_TrxName()</c> →
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Flags</b>: <c>setSendEMail(false)</c> → <c>SendEMail = "N"</c> (the generated column is the <c>"Y"</c>/<c>"N"</c>
/// string, per the house Y/N rule); <c>getC_ProjectProcessorQueued_ID()</c> is the getter-only generated property.</para>
/// <para><b>Parent type</b>: the <c>org.eevolution.model.MProjectProcessorLog</c> model is ported and used here, so
/// ported, so the two parent constructors and <see cref="GetMProjectProcessorQueued"/> take the generated
/// <see cref="X_C_ProjectProcessorLog"/> row instead. Every member they read — <c>getCtx()</c>, <c>get_TrxName()</c> and
/// <c>getC_ProjectProcessorLog_ID()</c> — exists on <see cref="PO"/> or on the generated row, so no column is
/// invented.</para>
/// </remarks>
public class MProjectProcessorQueued : X_C_ProjectProcessorQueued
{
    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectProcessorQueued(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectProcessorQueued_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectProcessorQueued(IDictionary<string, object?> ctx, int C_ProjectProcessorQueued_ID, string? trxName)
        : base(ctx, C_ProjectProcessorQueued_ID, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">project processor log.</param>
    public MProjectProcessorQueued(MProjectProcessorLog parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        C_ProjectProcessorLog_ID = parent.C_ProjectProcessorLog_ID;
    }

    /// <summary>Parent Constructor for a user.</summary>
    /// <param name="parent">project processor log.</param>
    /// <param name="AD_User_ID">user.</param>
    public MProjectProcessorQueued(MProjectProcessorLog parent, int AD_User_ID)
        : this(parent.GetCtx(), GetMProjectProcessorQueued(parent, AD_User_ID), parent.Get_TrxName())
    {
        if (C_ProjectProcessorQueued_ID == 0)
        {
            this.AD_User_ID = AD_User_ID; //	setAD_User_ID (AD_User_ID)
            C_ProjectProcessorLog_ID = parent.C_ProjectProcessorLog_ID; //	setC_ProjectProcessorLog_ID
            SendEMail = "N"; //	setSendEMail (false)
        }
    }

    /// <summary>Get Queued from user.</summary>
    /// <param name="parent">project processor log.</param>
    /// <param name="AD_User_ID">user.</param>
    /// <returns>id of the queued row, or zero.</returns>
    public static int GetMProjectProcessorQueued(MProjectProcessorLog parent, int AD_User_ID)
    {
        MProjectProcessorQueued? queued = new Query(parent.GetCtx(), MProjectProcessorQueued.Table_Name,
                "C_ProjectProcessorLog_ID = ? AND AD_User_ID = ? ", parent.Get_TrxName())
            .SetParameters(parent.C_ProjectProcessorLog_ID, AD_User_ID)
            .First<MProjectProcessorQueued>();

        if (queued != null)
            return queued.C_ProjectProcessorQueued_ID;

        return 0;
    }
}
