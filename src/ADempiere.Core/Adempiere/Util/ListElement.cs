using System.Globalization;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Util;

/// <summary>
/// List Item.
/// Port of <c>org.adempiere.util.ListElement</c> (159 Java lines).
/// </summary>
/// <remarks>
/// Substitutions: the Java <c>serialVersionUID</c> field has no C# counterpart and is omitted; <c>String.valueOf(int)</c>
/// is <c>int.ToString()</c> with the invariant culture; the <c>get*</c>/<c>is*</c>/<c>set*</c> members keep their
/// Java names PascalCased (<c>getKey</c> -&gt; <see cref="GetKey"/>, <c>isYes</c> -&gt; <see cref="IsYes"/>, ...), while
/// the inherited <c>NamePair.getName()</c> is the ported <see cref="NamePair.Name"/> property. The initial updateable
/// flag is read through <see cref="MRole.GetDefault()"/> exactly as in Java.
/// </remarks>
public class ListElement : NamePair
{
    /// <summary>Record key.</summary>
    private int m_key;

    /// <summary>Client the record belongs to.</summary>
    private int clientId;

    /// <summary>Organization the record belongs to.</summary>
    private int orgId;

    /// <summary>Initial seq number.</summary>
    private int sortNo;

    /// <summary>Initial selection flag.</summary>
    private bool isYes;

    /// <summary>Whether the role may update the record.</summary>
    private bool updateable;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="key">Record key.</param>
    /// <param name="name">Display name.</param>
    /// <param name="sortNo">Initial sort number.</param>
    /// <param name="isYes">Initial selection flag.</param>
    /// <param name="clientId">Client ID.</param>
    /// <param name="orgId">Organization ID.</param>
    /// <param name="tableId">Table ID.</param>
    public ListElement(int key, string? name, int sortNo, bool isYes, int clientId, int orgId, int tableId)
        : base(name)
    {
        this.m_key = key;
        this.clientId = clientId;
        this.orgId = orgId;
        this.sortNo = sortNo;
        this.isYes = isYes;
        this.updateable = MRole.GetDefault().CanUpdate(clientId, orgId, tableId, m_key, false);
    }

    /// <summary>Get Key.</summary>
    /// <returns>The record key.</returns>
    public int GetKey() => m_key;

    /// <summary>Set Sort No.</summary>
    /// <param name="value">The sort number.</param>
    public void SetSortNo(int value) => sortNo = value;

    /// <summary>Get Sort No.</summary>
    /// <returns>The sort number.</returns>
    public int GetSortNo() => sortNo;

    /// <summary>Set Yes.</summary>
    /// <param name="value">The selection flag.</param>
    public void SetIsYes(bool value) => isYes = value;

    /// <summary>Verify if is yes.</summary>
    /// <returns>The selection flag.</returns>
    public bool IsYes() => isYes;

    /// <summary>Get Client ID.</summary>
    /// <returns>The client ID.</returns>
    public int GetAD_Client_ID() => clientId;

    /// <summary>Get Org ID.</summary>
    /// <returns>The organization ID.</returns>
    public int GetAD_Org_ID() => orgId;

    /// <summary>Is Updateable.</summary>
    /// <returns><see langword="true"/> when the role may update the record.</returns>
    public bool IsUpdateable() => updateable;

    /// <inheritdoc />
    public override string? GetID() => m_key != -1 ? m_key.ToString(CultureInfo.InvariantCulture) : null;

    /// <inheritdoc />
    public override int GetHashCode() => m_key;

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        if (obj is ListElement li)
        {
            return li.GetKey() == m_key
                   && li.Name is not null
                   && li.Name.Equals(Name)
                   && li.GetAD_Client_ID() == clientId
                   && li.GetAD_Org_ID() == orgId;
        }

        return false;
    }	//	equals

    /// <inheritdoc />
    public override string ToString()
    {
        var s = base.ToString();
        if (s is null || s.Trim().Length == 0)
        {
            s = "<" + GetKey() + ">";
        }

        return s;
    }
}
