using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// CStage Element.
/// Port of <c>org.compiere.model.MContainerElement</c> (132 Java lines); Java package <c>org.compiere.model</c> →
/// C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port. Language mappings (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>serialVersionUID</c> is omitted; <c>get_ID()</c>/<c>get_Table_ID()</c>/
/// <c>getAD_Client_ID()</c> → <see cref="PO.GetID"/>/<see cref="PO.Get_Table_ID"/>/<see cref="PO.GetAD_Client_ID"/>;
/// <c>getUpdated()</c> → the generated <c>Updated</c> column.</para>
/// <para><b>Y/N flag</b>: Java's generated <c>setIsValid(false)</c> is the Y/N string column, written as <c>"N"</c>.</para>
/// <para><b>Null-forgiving</b>: <c>MIndex.ReIndex</c> declares its <c>string[]</c> parameter non-nullable while Java
/// passes the possibly-null generated text columns straight through; the three column reads keep that behaviour with the
/// null-forgiving operator, as the ported <c>AbstractExportFormat</c> documents at the same kind of boundary.</para>
/// <para><b>Omitted unused member</b>: Java declares a <c>private static CLogger s_log</c> that the class never reads; it
/// is omitted per the no-unused-members rule (the class has no logging call to route through it).</para>
/// </remarks>
public class MContainerElement : X_CM_Container_Element
{
    /// <summary>
    /// Get Container Element by ID.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="cmContainerElementId">CM_ContainerElement_ID.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>Container element.</returns>
    public static MContainerElement Get(IDictionary<string, object?> ctx, int cmContainerElementId, string? trxName)
    {
        return new MContainerElement(ctx, cmContainerElementId, trxName);
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="cmContainerElementId">CM_Container_Element_ID.</param>
    /// <param name="trxName">transaction.</param>
    public MContainerElement(IDictionary<string, object?> ctx, int cmContainerElementId, string? trxName)
        : base(ctx, cmContainerElementId, trxName)
    {
        if (cmContainerElementId == 0)
        {
            IsValid = "N";
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="reader">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MContainerElement(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Parent.</summary>
    private MContainer? m_parent = null;

    /// <summary>
    /// Get Container get's related Container.
    /// </summary>
    /// <returns>MContainer.</returns>
    public MContainer GetParent()
    {
        if (m_parent is null)
        {
            m_parent = new MContainer(GetCtx(), CM_Container_ID, Get_TrxName());
        }
        return m_parent;
    }

    /// <summary>
    /// After Save. Insert - create / update index.
    /// </summary>
    /// <param name="newRecord">insert.</param>
    /// <param name="success">save success.</param>
    /// <returns>true if saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }
        ReIndex(newRecord);
        return success;
    }

    /// <summary>
    /// ReIndex.
    /// </summary>
    /// <param name="newRecord">new record.</param>
    public void ReIndex(bool newRecord)
    {
        var cmWebProjectId = 0;
        if (GetParent() is not null)
        {
            cmWebProjectId = GetParent().CM_WebProject_ID;
        }
        string[] toBeIndexed = new string[3];
        toBeIndexed[0] = Name!;
        toBeIndexed[1] = Description!;
        toBeIndexed[2] = ContentHTML!;
        MIndex.ReIndex(newRecord, toBeIndexed, GetCtx(),
            GetAD_Client_ID(), Get_Table_ID(), GetID(), cmWebProjectId, Updated);
    }
}
