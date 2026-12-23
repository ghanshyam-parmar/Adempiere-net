using System.Data.Common;
using System.Xml;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Represents PO column data for a migration step.
/// Line-for-line port of <c>org.compiere.model.MMigrationData</c> (99 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage17</c>; <c>ADempiere.Core.csproj</c> excludes the
/// <c>Stage*</c> folders from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c>
/// -&gt; <see cref="DbDataReader"/>; <c>org.w3c.dom.Document/Element/Node</c> -&gt;
/// <see cref="XmlDocument"/>/<see cref="XmlElement"/>/<see cref="XmlNode"/>; <c>createElement</c>/<c>createTextNode</c>
/// -&gt; <c>CreateElement</c>/<c>CreateTextNode</c>; <c>getAttribute</c>/<c>setAttribute</c> -&gt;
/// <c>GetAttribute</c>/<c>SetAttribute</c>; <c>getTextContent</c> -&gt; <see cref="XmlNode.InnerText"/>;
/// <c>Integer.toString</c>/<c>Integer.parseInt</c> -&gt; <see cref="int.Parse(string)"/>/<c>ToString()</c>;
/// <c>beforeSave</c> -&gt; <see cref="PO.BeforeSave"/>; <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Generated helper substitution</b>: Java's generated <c>X_AD_MigrationData.getAD_Column()</c> (an
/// <c>I_AD_Column</c> lookup followed by a cast to <c>MColumn</c>) is not emitted by the C# generator, so the port
/// uses the existing <see cref="MColumn.Get(IDictionary{string, object?}, int)"/> for the same
/// <c>AD_Column_ID</c> lookup.</para>
/// <para><b>Y/N flags</b> (house rule): <see cref="X_AD_MigrationData.IsNewNull"/> / <see cref="X_AD_MigrationData.IsOldNull"/>
/// are <c>"Y"</c>/<c>"N"</c> strings in the generated row, so Java's <c>setIsNewNull(boolean)</c> /
/// <c>isOldNull()</c> map to the string assignment / <c>== "Y"</c> comparison. <c>SetAttribute</c> needs a non-null
/// value: a <see langword="null"/> old value is written as <c>""</c>, matching DOM's empty-attribute behaviour.</para>
/// <para><b>Generated getter-only columns</b>: <c>AD_Client_ID</c>, <c>AD_Org_ID</c> and <c>AD_MigrationStep_ID</c> are
/// read-only in <see cref="X_AD_MigrationData"/>, so they are written through the public
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (house rule).</para>
/// </remarks>
public class MMigrationData : X_AD_MigrationData
{
    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_MigrationData_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MMigrationData(IDictionary<string, object?> ctx, int AD_MigrationData_ID, string? trxName)
        : base(ctx, AD_MigrationData_ID, trxName)
    {
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MMigrationData(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Create from parent step.</summary>
    /// <param name="parent">parent step.</param>
    public MMigrationData(MMigrationStep parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_AD_MigrationStep_ID, parent.AD_MigrationStep_ID); //	setAD_MigrationStep_ID
    }

    /// <summary>Create a <c>&lt;Data/&gt;</c> XML node.</summary>
    /// <param name="parent">parent step.</param>
    /// <param name="document">owning document.</param>
    /// <returns>the data node.</returns>
    public XmlNode ToXmlNode(MMigrationStep parent, XmlDocument document)
    {
        MColumn column = MColumn.Get(GetCtx(), AD_Column_ID); //	(MColumn)getAD_Column()
        XmlElement data = document.CreateElement("Data");
        data.SetAttribute("Column", column.GetColumnName() ?? "");
        data.SetAttribute("AD_Column_ID", AD_Column_ID.ToString());
        if (!MMigrationStep.ACTION_Insert.Equals(parent.Action))
        {
            string? oldValue = OldValue;
            if (IsOldNull == "Y")
            {
                data.SetAttribute("isOldNull", "true");
            }
            else
            {
                data.SetAttribute("oldValue", oldValue ?? "");
            }
        }
        string? newValue = NewValue;
        if (IsNewNull == "Y" || newValue is null)
        {
            data.SetAttribute("isNewNull", "true");
        }
        else
        {
            data.AppendChild(document.CreateTextNode(newValue));
        }

        return data;
    }

    /// <summary>Create MMigrationData from an XML <c>&lt;Data/&gt;</c> node.</summary>
    /// <param name="parent">parent step.</param>
    /// <param name="item">node.</param>
    public static void FromXmlNode(MMigrationStep parent, XmlNode item)
    {
        MMigrationData data = new MMigrationData(parent);
        XmlElement element = (XmlElement)item;
        data.IsOldNull = "true".Equals(element.GetAttribute("isOldNull")) ? "Y" : "N"; //	setIsOldNull
        data.OldValue = element.GetAttribute("oldValue");
        data.AD_Column_ID = int.Parse(element.GetAttribute("AD_Column_ID"));
        data.IsNewNull = "true".Equals(element.GetAttribute("isNewNull")) ? "Y" : "N"; //	setIsNewNull
        data.NewValue = element.InnerText; //	getTextContent
        data.SaveEx();
    }

    /// <summary>Before save.</summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (AD_Client_ID > 0)
        {
            Set_ValueOfColumn(COLUMNNAME_AD_Client_ID, 0); // Migrations are always owned by System
        }
        if (AD_Org_ID > 0)
        {
            Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, 0);
        }
        return true;
    }
}
