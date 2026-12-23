using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Model;
using Compiere.Model.Product;

namespace Compiere.Model;

/// <summary>
/// Quality Management specification (a set of lines/conditions evaluated against an attribute-set instance).
/// Line-for-line port of <c>org.eevolution.model.MQMSpecification</c> (125 Java lines); Java package
/// <c>org.eevolution.model</c> → C# namespace <see cref="Compiere.Model"/> (namespace directed by the batch
/// instructions; the sibling <c>MQMSpecificationLine</c> is ported under <c>Adempiere.Eevolution.Model</c> and is
/// referenced through the <c>using</c> above — the namespace, not the Java package, decides the file's home at
/// relocation).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c> (compile-isolated until integration); the lead
/// relocates it to its final model folder.</para>
/// <para><b>Base class</b>: Java extends the generated <c>X_QM_Specification</c>; the ported generated row
/// <see cref="X_QM_Specification"/> is the base. The Java generated getters used by the class become generated
/// properties: <c>getQM_Specification_ID()</c> → <see cref="X_QM_Specification.QM_Specification_ID"/> and
/// <c>getM_AttributeSet_ID()</c> (commented out upstream) would be <see cref="X_QM_Specification.M_AttributeSet_ID"/>.</para>
/// <para><b>Ported members</b> (Java line ranges): the standard constructor (39-51), the load constructor (53-61), the
/// lines cache field (63-64), <c>getLines</c> (66-85) and <c>isValid</c> (87-123).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/>; a Java <c>List</c> field initialised with
/// <c>null</c> → a nullable field; <c>Query</c> fluent calls keep their Java names in PascalCase
/// (<see cref="Query.SetClient_ID"/>, <see cref="Query.SetParameters(object?[])"/>, <see cref="Query.SetOrderBy(string?)"/>,
/// <see cref="Query.List{T}"/>); <c>BigDecimal</c> → <see cref="decimal"/>?; <c>MQMSpecificationLine.evaluate</c> →
/// <see cref="MQMSpecificationLine.Evaluate(object?, string?)"/>; <c>MAttributeSet.get</c> →
/// <see cref="MAttributeSet.Get(IDictionary{string,object?}, int)"/> and <c>MAttribute.getMAttributeInstance</c> →
/// <see cref="MAttribute.GetMAttributeInstance(int)"/> (both nullable in the port, so the null-forgiving operator keeps
/// the Java non-null contract at the same call sites); <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Upstream oddities preserved</b>: the Java local <c>as</c> is renamed to <c>attributeSet</c> because
/// <c>as</c> is a C# keyword; the dead <c>if (lines == null) return false;</c> check is kept (the Java <c>getLines</c>
/// never returns <c>null</c>); the commented-out <c>MAttributeSet mas = ...</c> line and the trailing
/// <c>//if(line.evaluate(mas.getValueNumber())</c> comment are kept as comments. Java's empty
/// <c>if (QM_Specification_ID == 0) { }</c> branch is kept as an empty block with a comment so the source shape stays
/// visible.</para>
/// <para><b>Omitted Java members</b>: only <c>serialVersionUID</c> (none is declared in this file); no member or local is
/// dropped.</para>
/// </remarks>
public class MQMSpecification : X_QM_Specification
{
    /// <summary>Lines.</summary>
    private List<MQMSpecificationLine>? m_lines = null;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="QM_Specification_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MQMSpecification(IDictionary<string, object?> ctx, int QM_Specification_ID, string? trxName)
        : base(ctx, QM_Specification_ID, trxName)
    {
        if (QM_Specification_ID == 0)
        {
            //	Java keeps an empty default branch here.
        }
    } //	MQMSpecification

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MQMSpecification(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MQMSpecification

    /// <summary>Get Lines (Java <c>getLines</c>).</summary>
    /// <param name="where">optional additional where clause.</param>
    /// <returns>list of lines.</returns>
    public List<MQMSpecificationLine> GetLines(string? where)
    {
        if (m_lines is not null)
            return m_lines;

        var whereClause = MQMSpecification.COLUMNNAME_QM_Specification_ID + "=? ";
        if (where is not null && where.Length > 0)
            whereClause = whereClause + "AND " + where;

        m_lines = new Query(GetCtx(), I_QM_SpecificationLine.Table_Name, whereClause, Get_TrxName())
            .SetClient_ID()
            .SetParameters(QM_Specification_ID)
            .SetOrderBy("SeqNo")
            .List<MQMSpecificationLine>();
        return m_lines!;
    } //	getLines

    /// <summary>Validate an attribute-set instance against this specification (Java <c>isValid</c>).</summary>
    /// <param name="M_AttributeSetInstance_ID">attribute-set instance.</param>
    /// <returns><see langword="true"/> when all specified lines evaluate.</returns>
    public bool IsValid(int M_AttributeSetInstance_ID)
    {
        //	MAttributeSet mas = MAttributeSet.get (getCtx(), getM_AttributeSet_ID());

        //	Save Instance Attributes
        if (M_AttributeSetInstance_ID == 0)
            return false;
        var asi = new MAttributeSetInstance(GetCtx(), M_AttributeSetInstance_ID, Get_TrxName());
        var attributeSet = MAttributeSet.Get(GetCtx(), asi.M_AttributeSet_ID)!; //	Java local "as" is a C# keyword
        var attributes = attributeSet.GetMAttributes(true);
        for (var i = 0; i < attributes.Length; i++)
        {
            var instance = attributes[i].GetMAttributeInstance(M_AttributeSetInstance_ID)!;
            var lines = GetLines(" M_Attribute_ID=" + attributes[i].M_Attribute_ID);
            if (lines is null)
                return false;

            foreach (var line in lines)
            {
                if (MAttribute.ATTRIBUTEVALUETYPE_Number.Equals(attributes[i].AttributeValueType))
                {
                    decimal? objValue = instance.ValueNumber;
                    if (!line.Evaluate(objValue, instance.Value))
                        return false;
                }
                else
                {
                    var objValue = instance.Value;
                    if (!line.Evaluate(objValue, instance.Value))
                        return false;
                }
                //if(line.evaluate(mas.getValueNumber())
            }
        } //	for all attributes
        return true;
    }
} //	MQMSpecification
