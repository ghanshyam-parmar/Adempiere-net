using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Imports attribute set instances (and their products, attribute sets, attributes and attribute values) from the
/// <c>I_Product_ASI</c> import table.
/// Port of <c>org.eevolution.process.ImportProductASI</c> (Java package <c>org.eevolution.process</c>, 480 lines) —
/// the namespace therefore is <see cref="Adempiere.Eevolution.Process"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>What is preserved.</b> All import logic is ported one-to-one: both process parameters, the optional deletion of
/// previously imported rows, the ID resolution from search keys (<c>fillIDValues</c>), the import loop with its
/// imported/not-imported counters and <c>I_IsImported</c>/<c>Processed</c>/<c>I_ErrorMsg</c> bookkeeping, the
/// product ↔ attribute-set ↔ attribute ↔ attribute-value creation chain, the attribute-use check, the attribute-set
/// instance resolution, the list/number/string attribute-instance writing, and the error-message assembly.
/// </para>
/// <para>
/// <b>Java → C# substitutions.</b>
/// </para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.math.BigDecimal</c> → <see cref="decimal"/>;
/// <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>.</description></item>
/// <item><description><c>throws SQLException</c> is a checked-exception declaration; .NET has no checked exceptions, so
/// the declarations disappear and the database exceptions propagate as they are (documented, not swallowed).</description></item>
/// <item><description><c>Query.firstId()</c> does not exist in the port; as the port's other call sites do, the first
/// element of <see cref="Query.GetIDsAsList"/> is returned (<c>-1</c> when nothing matches, which preserves Java's
/// "≤ 0 means not found" contract). <c>DB.getSQLValue(trxName, sql, params)</c> → <see cref="DB.GetSQLValue"/>.</description></item>
/// <item><description><c>Query.setParameters(Boolean)</c>: Java's <c>DB.setParameter</c> writes <c>"Y"</c>/<c>"N"</c>
/// for a <see cref="bool"/>, while the port's parameter binder keeps it as <c>DbType.Boolean</c>; the flag value is
/// therefore converted to <c>"Y"</c>/<c>"N"</c> before binding, which is the value the
/// <c>I_IsImported</c> character column compares against.</description></item>
/// <item><description>Generated Java navigation getters are not emitted by the port's domain generator, so they are
/// substituted by the same load Java performed: <c>ip_asi.getM_Product()</c> →
/// <c>new MProduct(ctx, M_Product_ID, trxName)</c> (<see langword="null"/> and a Java
/// <c>NullPointerException</c> for ID 0, exactly like Java's <c>MTable.getPO(0, …)</c>); <c>product.getM_AttributeSet()</c> →
/// <see cref="MProduct.GetAttributeSet()"/> (the port's equivalent model method); <c>product.getM_AttributeSetInstance()</c>
/// → <c>M_AttributeSetInstance_ID == 0 ? null : new MAttributeSetInstance(…)</c> (Java's <c>MTable.getPO(0, …)</c>
/// answers <see langword="null"/>); <c>ip_asi.getM_Attribute()</c> → <c>new MAttribute(ctx, M_Attribute_ID, trxName)</c>.
/// </description></item>
/// <item><description>Some generated C# FK properties are getter-only (the generator only emits a setter for
/// updateable columns): <c>X_I_Product_ASI.M_AttributeSetInstance_ID</c>/<c>M_AttributeValue_ID</c>,
/// <c>X_M_AttributeUse.M_AttributeSet_ID</c>/<c>M_Attribute_ID</c>, <c>X_M_AttributeValue.M_Attribute_ID</c> and
/// <c>X_M_AttributeInstance.M_Attribute_ID</c>/<c>M_AttributeSetInstance_ID</c>. Java's generated setters
/// (<c>setM_…</c>) call <c>set_Value</c>; the port's public <see cref="PO.Set_ValueOfColumn"/> is the equivalent
/// entry point and is used for those columns.</description></item>
/// <item><description>Java's generated boolean flag setters (<c>setI_IsImported(boolean)</c>,
/// <c>setProcessed(boolean)</c>, <c>setIsLot(boolean)</c>, …) are not generated in the port — the flag columns are
/// <see cref="string"/>? properties — so the exact values the Java setters stored are written: <c>"Y"</c>/<c>"N"</c>.
/// </description></item>
/// <item><description><c>ip_asi.deleteEx(true)</c> → <see cref="PO.DeleteEx(bool, string?)"/> with the current
/// transaction; <c>commitEx()</c> → <see cref="SvrProcess.CommitEx"/>; <c>Msg.parseTranslation</c> →
/// <see cref="Msg.ParseTranslation"/>; <c>get_TrxName()</c>/<c>getCtx()</c> →
/// <see cref="SvrProcess.Get_TrxName"/>/<see cref="SvrProcess.GetCtx"/>.</description></item>
/// <item><description><c>new BigDecimal(String)</c> → <see cref="decimal.Parse(string, IFormatProvider)"/> with the
/// invariant culture and <see cref="NumberStyles.Any"/>, matching the Java literal grammar.</description></item>
/// </list>
/// <para>
/// <b>Renamed member.</b> Java's <c>private MAttributeInstance importProductASI(X_I_Product_ASI)</c> cannot keep its
/// name once the port uses PascalCase: a C# member may not have the same name as its enclosing type (CS0542, the type
/// is <see cref="ImportProductASI"/>). It is renamed <c>ImportProductASIRecord</c>; the body is unchanged.
/// </para>
/// <para>
/// <b>Omitted dead code.</b> Java's <c>fillIDValues</c> computes a local <c>M_AttributeSetInstance_ID</c> with
/// <c>getID(MAttributeSetInstance.Table_Name, …)</c> and never reads it again. The query has no side effect and an
/// unused local would be a compiler warning in this repository (warnings are errors), so the dead local is omitted;
/// everything else in <c>fillIDValues</c> is kept.
/// </para>
/// <para>
/// <b>Preserved Java quirk.</b> <c>importRecords</c> tests <c>if (ai != null || ai.get_ID() &gt; 0)</c>; because
/// <c>importProductASI</c> never returns <see langword="null"/>, the first operand is always true. The port keeps the
/// expression exactly as written (it is browse/process behaviour, not a typo to "fix" silently).
/// </para>
/// </remarks>
public class ImportProductASI : SvrProcess
{
    private bool m_DeleteOldImported;
    private bool m_IsImportOnlyNoErrors = true;
    private bool isImported;
    private int imported;
    private int notimported;

    /// <summary>
    /// Prepares the process: reads the parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        foreach (var para in parameters)
        {
            var name = para.GetParameterName();
            if (para.GetParameter() is null)
            {
                // Java: empty statement (parameter not set).
            }
            else if (name == "IsImportOnlyNoErrors")
            {
                m_IsImportOnlyNoErrors = "Y".Equals(para.GetParameter());
            }
            else if (name == "DeleteOldImported")
            {
                m_DeleteOldImported = "Y".Equals(para.GetParameter());
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    } // Prepare

    /// <summary>
    /// Performs the process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        if (m_DeleteOldImported)
        {
            var no = 0;
            foreach (var ipAsi in GetRecords(true, false))
            {
                ipAsi.DeleteEx(true, Get_TrxName());
                no++;
            }

            log.Fine("Delete Old Impored =" + no);
        }

        FillIDValues();
        ImportRecords();
        return "Imported: " + imported + ", Not imported: " + notimported;
    } // DoIt

    /// <summary>
    /// Imports records from the <c>I_Product_ASI</c> table.
    /// </summary>
    private void ImportRecords()
    {
        foreach (var ipAsi in GetRecords(false, m_IsImportOnlyNoErrors))
        {
            isImported = false;
            var ai = ImportProductASIRecord(ipAsi);
            // Java's expression is kept verbatim: the right operand would only run when the left one is false, i.e.
            // for a null result, and Java's importProductASI never returns null. The null-forgiveness is exactly where
            // Java would throw a NullPointerException.
            if (ai != null || ai!.GetID() > 0)
            {
                isImported = true;
            }

            if (isImported)
            {
                ipAsi.I_IsImported = "Y";
                ipAsi.Processed = "Y";
                ipAsi.I_ErrorMsg = "";
                ipAsi.SaveEx();
                imported++;
                ipAsi.SaveEx();
            }
            else
            {
                ipAsi.I_IsImported = "N";
                ipAsi.Processed = "N";
                ipAsi.SaveEx();
                notimported++;
            }
        }
    }

    /// <summary>
    /// Imports a product attribute set instance from an <c>I_Product_ASI</c> row.
    /// </summary>
    /// <param name="ipAsi">Product ASI import row.</param>
    /// <returns>Attribute instance.</returns>
    private MAttributeInstance ImportProductASIRecord(X_I_Product_ASI ipAsi)
    {
        // Java: (MProduct) ip_asi.getM_Product() — the generated FK getter answers null for ID 0, which Java then
        // dereferences; see the type remarks. The null-forgiveness is exactly where Java would throw.
        var product = (ipAsi.M_Product_ID == 0
            ? null
            : new MProduct(ipAsi.GetCtx(), ipAsi.M_Product_ID, ipAsi.Get_TrxName()))!;
        MAttributeSet attributeSet;
        if (ipAsi.M_AttributeSet_ID <= 0)
        {
            attributeSet = GetAttributeSet(ipAsi);
            product.M_AttributeSet_ID = attributeSet.GetID();
            product.SaveEx();
            ipAsi.M_AttributeSet_ID = attributeSet.M_AttributeSet_ID;
            ipAsi.SaveEx();
        }
        else
        {
            // Java's cast would fail (NullPointerException) when the product has no attribute set; kept as a null check.
            attributeSet = product.GetAttributeSet()!;
        }

        // Attribute.
        MAttribute attribute;
        if (ipAsi.M_Attribute_ID <= 0)
        {
            attribute = GetAttribute(ipAsi);
            ipAsi.M_Attribute_ID = attribute.M_Attribute_ID;
            ipAsi.SaveEx();
        }
        else
        {
            // Java: (MAttribute) ip_asi.getM_Attribute().
            attribute = new MAttribute(ipAsi.GetCtx(), ipAsi.M_Attribute_ID, ipAsi.Get_TrxName());
        }

        // Check Attribute in Attribute Set.
        CheckAttributeUse(attributeSet, attribute);

        // Java: (MAttributeSetInstance) product.getM_AttributeSetInstance(); the generated getter maps ID 0 to null.
        MAttributeSetInstance? asi = product.M_AttributeSetInstance_ID == 0
            ? null
            : new MAttributeSetInstance(product.GetCtx(), product.M_AttributeSetInstance_ID, product.Get_TrxName());
        if (asi is null || asi.GetID() <= 0)
        {
            asi = GetAttributeSetInstance(product, attributeSet);
            product.M_AttributeSetInstance_ID = asi.GetID();
            product.SaveEx();
            ipAsi.Set_ValueOfColumn(X_I_Product_ASI.COLUMNNAME_M_AttributeSetInstance_ID,
                asi.M_AttributeSetInstance_ID);
            ipAsi.SaveEx();
        }

        var ai = AddAttributeLine(asi, attribute, ipAsi);
        ipAsi.SaveEx();
        CommitEx();
        return ai;
    }

    /// <summary>
    /// Checks (and creates) the attribute use of an attribute in an attribute set.
    /// </summary>
    /// <param name="attributeSet">Attribute set.</param>
    /// <param name="attribute">Attribute.</param>
    private void CheckAttributeUse(MAttributeSet attributeSet, MAttribute attribute)
    {
        var select = new StringBuilder("FROM M_AttributeUse WHERE ");
        select.Append(I_M_AttributeUse.COLUMNNAME_M_AttributeSet_ID).Append("=? AND ");
        select.Append(I_M_AttributeUse.COLUMNNAME_M_Attribute_ID).Append("=? ");

        var attributeId = DB.GetSQLValue(Get_TrxName(),
            "SELECT M_Attribute_ID " + select.ToString(),
            attributeSet.GetID(), attribute.GetID());
        var seqNo = DB.GetSQLValue(Get_TrxName(),
            "SELECT count(M_Attribute_ID) " + select.ToString(),
            attributeSet.GetID(), attribute.GetID());

        if (attributeId <= 0)
        {
            var attributeUse = new MAttributeUse(GetCtx(), 0, Get_TrxName());
            attributeUse.Set_ValueOfColumn(X_M_AttributeUse.COLUMNNAME_M_AttributeSet_ID, attributeSet.GetID());
            attributeUse.Set_ValueOfColumn(X_M_AttributeUse.COLUMNNAME_M_Attribute_ID, attribute.GetID());
            attributeUse.SeqNo = seqNo == 0 ? 10 : seqNo * 10;
            attributeUse.SaveEx();
        }
    }

    /// <summary>
    /// Resolves (or creates) the attribute set instance of a product.
    /// </summary>
    /// <param name="product">Product.</param>
    /// <param name="attributeSet">Attribute set (Java passed it and never used it; kept for line-for-line parity).</param>
    /// <returns>The attribute set instance.</returns>
    private MAttributeSetInstance GetAttributeSetInstance(MProduct product, MAttributeSet attributeSet)
    {
        var asi = new MAttributeSetInstance(GetCtx(), product.M_AttributeSetInstance_ID, product.Get_TrxName());
        // Java also null-checked the constructor result; only the ID check can fire in the port.
        if (asi.GetID() <= 0)
        {
            asi = new MAttributeSetInstance(product.GetCtx(), 0, product.Get_TrxName());
            asi.M_AttributeSet_ID = product.M_AttributeSet_ID;
            asi.SaveEx();
        }

        return asi;
    }

    /// <summary>
    /// Adds the attribute value line of a row to an attribute set instance.
    /// </summary>
    /// <param name="asi">Attribute set instance.</param>
    /// <param name="attribute">Attribute.</param>
    /// <param name="ipAsi">Product ASI import row.</param>
    /// <returns>The attribute instance.</returns>
    private MAttributeInstance AddAttributeLine(MAttributeSetInstance asi, MAttribute attribute,
        X_I_Product_ASI ipAsi)
    {
        var instance = attribute.GetMAttributeInstance(asi.GetID());
        if (instance is null)
        {
            instance = new MAttributeInstance(GetCtx(), 0, Get_TrxName());
            instance.Set_ValueOfColumn(X_M_AttributeInstance.COLUMNNAME_M_Attribute_ID, attribute.M_Attribute_ID);
            instance.Set_ValueOfColumn(X_M_AttributeInstance.COLUMNNAME_M_AttributeSetInstance_ID,
                asi.M_AttributeSetInstance_ID);
            instance.SaveEx();
        }

        if (MAttribute.ATTRIBUTEVALUETYPE_List.Equals(attribute.AttributeValueType))
        {
            var attributeValue = GetAttributeValue(attribute, ipAsi);
            // Java dereferenced the result without a check; the port keeps that contract.
            var currentValue = attributeValue!;
            attribute.SetMAttributeInstance(instance.GetID(), currentValue.Value);
            ipAsi.Set_ValueOfColumn(X_I_Product_ASI.COLUMNNAME_M_AttributeValue_ID, currentValue.GetID());
            ipAsi.SaveEx();
        }
        else if (MAttribute.ATTRIBUTEVALUETYPE_Number.Equals(attribute.AttributeValueType))
        {
            // Java: new BigDecimal(ip_asi.getAttributeValue()).
            var numericValue = decimal.Parse(ipAsi.AttributeValue!, NumberStyles.Any, CultureInfo.InvariantCulture);
            attribute.SetMAttributeInstance(instance.GetID(), numericValue);
        }
        else if (MAttribute.ATTRIBUTEVALUETYPE_StringMax40.Equals(attribute.AttributeValueType))
        {
            // Java dereferenced the value without a check; the port keeps that contract.
            var attributeValue = ipAsi.AttributeValue!;
            attribute.SetMAttributeInstance(instance.GetID(),
                attributeValue.Length > 40 ? attributeValue[..40] : attributeValue);
        }

        return instance;
    }

    /// <summary>
    /// Resolves (or creates) the attribute set of an import row.
    /// </summary>
    /// <param name="ipAsi">Product ASI import row.</param>
    /// <returns>The attribute set.</returns>
    private MAttributeSet GetAttributeSet(X_I_Product_ASI ipAsi)
    {
        var attributeSet = new MAttributeSet(GetCtx(), ipAsi.M_AttributeSet_ID, Get_TrxName());

        if (attributeSet.GetID() <= 0)
        {
            attributeSet = new MAttributeSet(ipAsi.GetCtx(), 0, ipAsi.Get_TrxName());
            attributeSet.Name = ipAsi.AttributeSetName;
            // Java's generated setters take the boolean isLot()/isLotMandatory()/… and store "Y"/"N".
            attributeSet.IsLot = ipAsi.IsLot == "Y" ? "Y" : "N";
            attributeSet.IsLotMandatory = ipAsi.IsLotMandatory == "Y" ? "Y" : "N";
            attributeSet.IsGuaranteeDate = ipAsi.IsGuaranteeDate == "Y" ? "Y" : "N";
            attributeSet.IsGuaranteeDateMandatory = ipAsi.IsGuaranteeDateMandatory == "Y" ? "Y" : "N";
            attributeSet.GuaranteeDays = ipAsi.GuaranteeDays;
            attributeSet.MandatoryType = ipAsi.MandatoryType;
            attributeSet.SaveEx();
        }

        return attributeSet;
    }

    /// <summary>
    /// Resolves (or creates) the attribute of an import row.
    /// </summary>
    /// <param name="ipAsi">Product ASI import row.</param>
    /// <returns>The attribute.</returns>
    private MAttribute GetAttribute(X_I_Product_ASI ipAsi)
    {
        MAttribute attribute;
        var attributeId = GetID(MAttribute.Table_Name, MAttribute.COLUMNNAME_Name + "=?", ipAsi.AttributeName);
        if (attributeId <= 0)
        {
            attribute = new MAttribute(ipAsi.GetCtx(), 0, ipAsi.Get_TrxName());
            attribute.Name = ipAsi.AttributeName;
            attribute.IsMandatory = ipAsi.IsMandatory;
            attribute.AttributeValueType = ipAsi.AttributeValueType;
            // Java assigns IsMandatory twice; kept verbatim.
            attribute.IsMandatory = ipAsi.IsMandatory;
            attribute.SaveEx();
        }
        else
        {
            attribute = new MAttribute(GetCtx(), attributeId, Get_TrxName());
        }

        if (ipAsi.AttributeSearchName is not null)
        {
            var attributeSearch = GetAttributeSearch(ipAsi);
            attribute.M_AttributeSearch_ID = attributeSearch.GetID();
            attribute.SaveEx();
            ipAsi.M_AttributeSearch_ID = attributeSearch.GetID();
            ipAsi.SaveEx();
        }

        if (MAttribute.ATTRIBUTEVALUETYPE_List.Equals(ipAsi.AttributeValueType))
        {
            GetAttributeValue(attribute, ipAsi);
        }

        return attribute;
    }

    /// <summary>
    /// Resolves (or creates) an attribute value of a list attribute.
    /// </summary>
    /// <param name="attribute">Attribute.</param>
    /// <param name="ipAsi">Product ASI import row.</param>
    /// <returns>The attribute value, or <see langword="null"/> when the attribute is not a list attribute.</returns>
    private MAttributeValue? GetAttributeValue(MAttribute attribute, X_I_Product_ASI ipAsi)
    {
        MAttributeValue? attributeValue = null;
        if (MAttribute.ATTRIBUTEVALUETYPE_List.Equals(ipAsi.AttributeValueType))
        {
            var attributeValues = attribute.GetMAttributeValues() ?? [];
            foreach (var aValue in attributeValues)
            {
                if (aValue is not null && aValue.Name == ipAsi.ElementName)
                {
                    return aValue;
                }
            }

            attributeValue = new MAttributeValue(GetCtx(), 0, Get_TrxName());
            attributeValue.Set_ValueOfColumn(X_M_AttributeValue.COLUMNNAME_M_Attribute_ID, attribute.M_Attribute_ID);
            attributeValue.Value = ipAsi.AttributeValue;
            attributeValue.Name = ipAsi.ElementName;
            attributeValue.SaveEx();
        }

        return attributeValue;
    }

    /// <summary>
    /// Resolves (or creates) the attribute search of an import row.
    /// </summary>
    /// <param name="ipAsi">Product ASI import row.</param>
    /// <returns>The attribute search.</returns>
    /// <remarks>
    /// Java's return type is the <c>I_M_AttributeSearch</c> interface; the port's generated interface carries only the
    /// column metadata, so the concrete generated <see cref="X_M_AttributeSearch"/> is returned (the Java code always
    /// instantiated that same class).
    /// </remarks>
    private X_M_AttributeSearch GetAttributeSearch(X_I_Product_ASI ipAsi)
    {
        X_M_AttributeSearch asearch;
        var attributeSearchId = GetID(I_M_AttributeSearch.Table_Name,
            I_M_AttributeSearch.COLUMNNAME_Name + "=?",
            ipAsi.AttributeSearchName);
        if (attributeSearchId <= 0)
        {
            asearch = new X_M_AttributeSearch(GetCtx(), 0, Get_TrxName());
            asearch.Name = ipAsi.AttributeSearchName;
            asearch.SaveEx();
            ipAsi.M_AttributeSearch_ID = asearch.GetID();
            ipAsi.SaveEx();
        }
        else
        {
            asearch = new X_M_AttributeSearch(GetCtx(), attributeSearchId, Get_TrxName());
        }

        return asearch;
    }

    /// <summary>
    /// Fills the ID values of the import rows from their search keys.
    /// </summary>
    private void FillIDValues()
    {
        foreach (var ipAsi in GetRecords(false, m_IsImportOnlyNoErrors))
        {
            // Product.
            var mProductId = 0;
            if (ipAsi.M_Product_ID > 0)
            {
                mProductId = GetID(MProduct.Table_Name, "M_Product_ID = ?", ipAsi.M_Product_ID);
            }

            if (mProductId <= 0 && ipAsi.ProductValue is not null)
            {
                mProductId = GetID(MProduct.Table_Name, "Value = ?", ipAsi.ProductValue);
                ipAsi.M_Product_ID = mProductId;
            }
            else
            {
                ipAsi.M_Product_ID = mProductId;
            }

            // Attribute Set.
            var mAttributeSetId = 0;
            if (ipAsi.M_AttributeSet_ID > 0)
            {
                mAttributeSetId = GetID(MAttributeSet.Table_Name, "M_AttributeSet_ID = ?", ipAsi.M_AttributeSet_ID);
            }

            if (mAttributeSetId <= 0 && ipAsi.AttributeSetName is not null)
            {
                mAttributeSetId = GetID(MAttributeSet.Table_Name, "Name = ?", ipAsi.AttributeSetName);
                ipAsi.M_AttributeSet_ID = mAttributeSetId;
            }
            else
            {
                ipAsi.M_AttributeSet_ID = mAttributeSetId;
            }

            // Attribute.
            var mAttributeId = 0;
            if (ipAsi.M_Attribute_ID > 0)
            {
                mAttributeId = GetID(MAttribute.Table_Name, "M_Attribute_ID = ?", ipAsi.M_Attribute_ID);
            }

            if (mAttributeId <= 0 && ipAsi.AttributeName is not null)
            {
                mAttributeId = GetID(MAttribute.Table_Name, "Name = ?", ipAsi.AttributeName);
                ipAsi.M_Attribute_ID = mAttributeId;
            }
            else
            {
                ipAsi.M_Attribute_ID = mAttributeId;
            }

            if (MAttribute.ATTRIBUTEVALUETYPE_List.Equals(ipAsi.AttributeValueType) && mAttributeId > 0)
            {
                // Java creates the model and discards it; the construction is kept for line-for-line parity.
                _ = new MAttribute(GetCtx(), mAttributeId, Get_TrxName());
            }

            // Java computed a local M_AttributeSetInstance_ID here and never used it (dead code, see the type remarks).

            var err = new StringBuilder("");
            if (ipAsi.M_Product_ID <= 0)
            {
                err.Append(" @M_Product_ID@ @NotFound@,");
            }

            if (ipAsi.AttributeSetName is null)
            {
                err.Append(" @AttributeSetName@ @NotFound@,");
            }

            if (ipAsi.MandatoryType is null)
            {
                err.Append(" @MandatoryType@ @NotFound@,");
            }

            if (ipAsi.AttributeName is null)
            {
                err.Append(" @AttributeName@ @NotFound@,");
            }

            if (ipAsi.AttributeValueType is null)
            {
                err.Append(" @AttributeValueType@ @NotFound@,");
            }

            if (ipAsi.AttributeValue is null)
            {
                err.Append(" @AttributeValue@ @NotFound@,");
            }

            if (MAttribute.ATTRIBUTEVALUETYPE_List.Equals(ipAsi.AttributeValueType)
                && ipAsi.ElementName is null)
            {
                err.Append(" @ElementName@ @NotFound@,");
            }

            // Java also tested err.toString() != null (a StringBuilder is never null).
            if (err.Length > 0)
            {
                notimported++;
                ipAsi.I_ErrorMsg = Msg.ParseTranslation(GetCtx(), err.ToString());
            }

            ipAsi.SaveEx();
            CommitEx();
        }
    }

    /// <summary>
    /// Gets a record's ID.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="parameters">Parameters.</param>
    /// <returns>Unique record's ID in the table, or <c>-1</c> when no record matches.</returns>
    private int GetID(string tableName, string whereClause, params object?[] parameters)
    {
        var ids = new Query(GetCtx(), tableName, whereClause, Get_TrxName())
            .SetParameters(parameters)
            .GetIDsAsList();
        return ids.Count > 0 ? ids[0] : -1;
    }

    /// <summary>
    /// Gets all records of the <c>I_Product_ASI</c> table.
    /// </summary>
    /// <param name="imported">Whether the imported records are searched (Java's <c>I_IsImported</c> parameter).</param>
    /// <param name="isWithError">Whether only records without an error message are returned.</param>
    /// <returns>Collection of <c>X_I_Product_ASI</c> records.</returns>
    private List<X_I_Product_ASI> GetRecords(bool imported, bool isWithError)
    {
        var whereClause = new StringBuilder(X_I_Product_ASI.COLUMNNAME_I_IsImported).Append("=?");

        if (isWithError)
        {
            whereClause.Append(" AND ")
                .Append(X_I_Product_ASI.COLUMNNAME_I_ErrorMsg)
                .Append(" IS NULL");
        }

        return new Query(GetCtx(), X_I_Product_ASI.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetClient_ID()
            .SetParameters(imported ? "Y" : "N")
            .List<X_I_Product_ASI>();
    }
} // Import Product ASI
