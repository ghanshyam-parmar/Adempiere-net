using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Process;
using Compiere.Print;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// System Element Model.
/// Line-for-line port of <c>org.compiere.model.M_Element</c> (437 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>StringBuffer</c> -&gt;
/// <see cref="StringBuilder"/>; <c>Util.isEmpty</c> -&gt; <c>global::Compiere.Util.Util.IsEmpty</c>;
/// <c>Query.firstOnly()</c> -&gt; <see cref="Query.First{T}"/> (the ported single-row helper);
/// <c>DB.TO_STRING</c> -&gt; <see cref="DB.To_String(string?)"/>; <c>DB.getSQLValue</c> -&gt;
/// <see cref="DB.GetSQLValue(string?, string, object?[])"/>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_AD_Element"/> cannot be edited): the Java
/// reference-list constants used by <see cref="IsReservedColumnName"/> are literal column names there as well, so they
/// are written here exactly as in Java. Java's protected <c>set_ValueNoCheck</c> is called on <em>other</em> instances
/// (<see cref="MColumn"/>, which does not derive from <see cref="M_Element"/>); C# protected access is inheritance-only,
/// so the ported public <see cref="PO.Set_ValueOfColumn"/> — which has the same no-check semantics — is used instead.</para>
/// <para><b>Absent classes:</b> none of the dependencies this class drives are absent: <see cref="MColumn"/>,
/// <see cref="MField"/>, <see cref="MProcessPara"/> and <see cref="MPrintFormatItem"/> are ported and are used exactly
/// where Java uses them.</para>
/// <para><b>Callers that can now be rebased:</b> the <c>AD_Element</c> table was previously read only through the
/// generated <see cref="X_AD_Element"/> row. <c>Adempiere.Pipo.Handler.AdElementHandler</c> documents exactly that
/// substitution ("<c>M_Element</c> is not ported … so the generated <see cref="X_AD_Element"/> row of the same id is used
/// instead") and can now use this class. <see cref="MField"/> also documents that it loads the <c>AD_Element</c> row
/// generically inside its terminology sync because this class was missing; it can now call
/// <see cref="Get(IDictionary{string, object?}, string?, string?)"/>/<see cref="GetColumnName(string?, string?)"/>.
/// <see cref="PO"/>'s private <c>IsReservedColumnName</c> mirrors this class's hard-coded list and can delegate to
/// <see cref="IsReservedColumnName"/> once <c>PO</c> is rebased.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class M_Element : X_AD_Element
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(M_Element));

    /// <summary>
    /// Get case sensitive Column Name.
    /// </summary>
    /// <param name="columnName">case insensitive column name.</param>
    /// <returns>case sensitive column name.</returns>
    public static string? GetColumnName(string? columnName) => GetColumnName(columnName, null);

    /// <summary>
    /// Get case sensitive Column Name.
    /// </summary>
    /// <param name="columnName">case insensitive column name.</param>
    /// <param name="trxName">optional transaction name.</param>
    /// <returns>case sensitive column name.</returns>
    public static string? GetColumnName(string? columnName, string? trxName)
    {
        if (global::Compiere.Util.Util.IsEmpty(columnName))
        {
            return columnName;
        }

        var element = Get(Env.GetCtx(), columnName, trxName);
        if (element is null)
        {
            return columnName;
        }

        return element.ColumnName;
    }

    /// <summary>
    /// Get Element.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="columnName">case insensitive column name.</param>
    /// <returns>case sensitive column name.</returns>
    public static M_Element? Get(IDictionary<string, object?> ctx, string? columnName) => Get(ctx, columnName, null);

    /// <summary>
    /// Get Element.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="columnName">case insensitive column name.</param>
    /// <param name="trxName">optional transaction name.</param>
    /// <returns>case sensitive column name.</returns>
    public static M_Element? Get(IDictionary<string, object?> ctx, string? columnName, string? trxName)
    {
        if (global::Compiere.Util.Util.IsEmpty(columnName))
        {
            return null;
        }

        //
        // TODO: caching if trxName == null
        const string WhereClause = "UPPER(ColumnName)=?";
        return new Query(ctx, I_AD_Element.Table_Name, WhereClause, trxName)
            .SetParameters(columnName!.ToUpperInvariant())
            .First<M_Element>();
    }

    /// <summary>
    /// Get Element of a column.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="columnId">column id.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>element, or <see langword="null"/>.</returns>
    public static M_Element? GetOfColumn(IDictionary<string, object?> ctx, int columnId, string? trxName)
    {
        if (columnId == 0)
        {
            return null;
        }

        const string WhereClause = "EXISTS (SELECT 1 FROM AD_Column c "
                                   + "WHERE c.AD_Element_ID=AD_Element.AD_Element_ID AND c.AD_Column_ID=?)";
        return new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(columnId)
            .First<M_Element>();
    }

    /// <summary>
    /// Get Element of a column.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="columnId">column id.</param>
    /// <returns>element, or <see langword="null"/>.</returns>
    public static M_Element? GetOfColumn(IDictionary<string, object?> ctx, int columnId)
        => GetOfColumn(ctx, columnId, null);

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Element_ID">element.</param>
    /// <param name="trxName">transaction.</param>
    public M_Element(IDictionary<string, object?> ctx, int AD_Element_ID, string? trxName)
        : base(ctx, AD_Element_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public M_Element(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Minimum Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="columnName">column.</param>
    /// <param name="EntityType">entity type.</param>
    /// <param name="trxName">transaction.</param>
    public M_Element(IDictionary<string, object?> ctx, string columnName, string? EntityType, string? trxName)
        : base(ctx, 0, trxName)
    {
        ColumnName = columnName;
        Name = columnName;
        PrintName = columnName;
        //
        this.EntityType = EntityType; //	U
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Column AD_Element.ColumnName should be unique - teo_sarca [ 1613107 ]
        if (newRecord || Is_ValueChanged(COLUMNNAME_ColumnName))
        {
            var columnName = ColumnName!.Trim();
            if (ColumnName!.Length != columnName.Length)
            {
                ColumnName = columnName;
            }

            var sql = "select count(*) from AD_Element where UPPER(ColumnName)=?";
            if (!newRecord)
            {
                sql += " AND AD_Element_ID<>" + GetID();
            }

            var no = DB.GetSQLValue(null, sql, columnName.ToUpperInvariant());
            if (no > 0)
            {
                Log.SaveError("@SaveErrorNotUnique@", Msg.GetElement(GetCtx(), COLUMNNAME_ColumnName));
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        //	Update Columns, Fields, Parameters, Print Info
        if (!newRecord)
        {
            var whereClause = new StringBuilder();
            var no = 0;

            if (Is_ValueChanged(COLUMNNAME_Name)
                || Is_ValueChanged(COLUMNNAME_Description)
                || Is_ValueChanged(COLUMNNAME_Help)
                || Is_ValueChanged(COLUMNNAME_ColumnName))
            {
                // Use the Column model to trigger the after save and sync of the database.
                whereClause = new StringBuilder(" AD_Element_ID=?");
                var columns = new Query(GetCtx(), MColumn.Table_Name, whereClause.ToString(), Get_TrxName())
                    .SetParameters(GetID())
                    .List<MColumn>();

                foreach (var column in columns)
                {
                    // #213 Use set_ValueNoCheck to make changes to columns that are not updateable.
                    // Java's protected set_ValueNoCheck on another instance is written here through the public
                    // Set_ValueOfColumn (same no-check semantics) - see the type remarks.
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_ColumnName, ColumnName);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_Name, Name);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_Description, Description);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_Help, Help);
                    column.SaveEx();
                    no++;
                }

                Log.Fine("afterSave - Columns updated #" + no);

                //	Update Parameters. Search by column name and AD_Element_ID.
                //  For column name, search by the old name, in case it changed. (See #213)
                //  Column name first - where the record is marked IsCentrallyMaintained='Y' but
                //  the AD_Element_ID is null.
                var oldColumnName = Get_ValueOld(COLUMNNAME_ColumnName) as string;
                if (oldColumnName is not null)
                {
                    whereClause = new StringBuilder("UPPER(ColumnName)=?")
                        .Append(" AND IsCentrallyMaintained=? AND AD_Element_ID IS NULL");
                    var processParas = new Query(GetCtx(), MProcessPara.Table_Name, whereClause.ToString(), Get_TrxName())
                        .SetParameters(DB.To_String(oldColumnName.ToUpperInvariant()), "Y")
                        .List<MProcessPara>();
                    no = 0;
                    foreach (var para in processParas)
                    {
                        para.ColumnName = ColumnName;
                        para.Name = Name;
                        para.Description = Description;
                        para.Help = Help;
                        para.AD_Element_ID = GetID();
                        para.SaveEx();
                        no++;
                    }
                }

                // Then by element ID
                whereClause = new StringBuilder("AD_Element_ID=?")
                    .Append(" AND IsCentrallyMaintained=?");
                var processParasByElement = new Query(GetCtx(), MProcessPara.Table_Name, whereClause.ToString(),
                        Get_TrxName())
                    .SetParameters(GetID(), "Y")
                    .List<MProcessPara>();
                foreach (var para in processParasByElement)
                {
                    para.ColumnName = ColumnName;
                    para.Name = Name;
                    para.Description = Description;
                    para.Help = Help;
                    para.SaveEx();
                    no++;
                }

                Log.Fine("Parameters updated #" + no);
            }

            if (Is_ValueChanged(COLUMNNAME_Name)
                || Is_ValueChanged(COLUMNNAME_Description)
                || Is_ValueChanged(COLUMNNAME_Help))
            {
                //	Field
                whereClause = new StringBuilder("AD_Column_ID IN (SELECT AD_Column_ID FROM AD_Column WHERE AD_Element_ID=?")
                    .Append(") AND IsCentrallyMaintained=?");
                var fields = new Query(GetCtx(), MField.Table_Name, whereClause.ToString(), Get_TrxName())
                    .SetParameters(GetID(), "Y")
                    .List<MField>();
                no = 0;
                foreach (var field in fields)
                {
                    field.Name = Name;
                    field.Description = Description;
                    field.Help = Help;
                    field.SaveEx();
                    no++;
                }

                Log.Fine("Fields updated #" + no);
            }

            if (Is_ValueChanged(COLUMNNAME_PrintName)
                || Is_ValueChanged(COLUMNNAME_Name))
            {
                //	Print Info
                whereClause = new StringBuilder("AD_Column_ID IN (SELECT AD_Column_ID FROM AD_Column WHERE AD_Element_ID=?")
                    .Append(") AND IsCentrallyMaintained=?");
                var items = new Query(GetCtx(), MPrintFormatItem.Table_Name, whereClause.ToString(), Get_TrxName())
                    .SetParameters(GetID(), "Y")
                    .List<MPrintFormatItem>();
                no = 0;
                foreach (var item in items)
                {
                    item.PrintName = PrintName;
                    item.Name = Name;
                    item.SaveEx();
                    no++;
                }

                Log.Fine("PrintFormatItem updated #" + no);
            }
        }

        return success;
    }

    /// <summary>
    /// Validate if column name is reserved.
    /// FR [ 9223372036854775807 ]
    /// </summary>
    /// <param name="columnName">column name.</param>
    /// <returns>true if the column name is reserved.</returns>
    public static bool IsReservedColumnName(string? columnName)
    {
        //	Validate Null
        if (columnName is null)
        {
            return false;
        }

        //	Validation hard code, for support to old implementations
        //	its must be change for dynamic dictionary query
        return columnName == "AD_Client_ID"
               //
               || columnName.StartsWith("Created", StringComparison.Ordinal)
               || columnName.StartsWith("Updated", StringComparison.Ordinal)
               || columnName == "EntityType"
               || columnName == "DocumentNo"
               || columnName == "Processed"
               || columnName == "IsSelfService"
               || columnName == "DocAction"
               || columnName == "DocStatus"
               || columnName == "Posted"
               || columnName == "IsReconciled"
               || columnName == "IsApproved" // BF [ 1943682 ]
               || columnName == "IsGenerated" // BF [ 1943682 ]
               || columnName.StartsWith("Ref_", StringComparison.Ordinal)
               //	Order/Invoice
               || columnName == "GrandTotal"
               || columnName == "TotalLines"
               || columnName == "C_CashLine_ID"
               || columnName == "C_Payment_ID"
               || columnName == "IsPaid"
               || columnName == "IsAllocated"
               // Bug [ 1807947 ]
               || columnName == "C_DocType_ID"
               || columnName == "Line"
               || columnName == "UUID"
               || columnName == "Reversal_ID"
               || columnName == "ReversalLine_ID"
               || columnName == "ProcessedOn"
               || columnName == "Processing"
               || columnName == "Related_ID"
               || columnName == "SeqNo"
               || columnName == "IsActive"
               || columnName == "RelatedPayment_ID"
               || columnName == "RelatedProduct_ID"
               || columnName == "Ref_BPartner_ID"
               || columnName == "Ref_DefinitionPeriod_ID"
               || columnName == "Ref_InOut_ID"
               || columnName == "Ref_InOutLine_ID"
               || columnName == "Ref_Invoice_ID"
               || columnName == "Ref_InvoiceLine_ID"
               || columnName == "Ref_Order_ID"
               || columnName == "Ref_OrderLine_ID"
               || columnName == "Ref_Payment_ID"
               || columnName == "Ref_RMA_ID"
               || columnName == "Ref_RMALine_ID"
               || columnName == "IsReversal"
               || columnName == "DatePrinted"
               || columnName == "IsPrinted"
               || columnName == "IsOverUnderPayment"
               || (columnName.StartsWith("Ref_", StringComparison.Ordinal)
                   && columnName.EndsWith("_ID", StringComparison.Ordinal));
    }

    /// <summary>
    /// Verify if is default table info for column name.
    /// </summary>
    /// <param name="columnName">column name.</param>
    /// <param name="referenceKeyId">reference id.</param>
    /// <returns>true if the column name is a lookup column name.</returns>
    public static bool IsLookupColumnName(string? columnName, int referenceKeyId)
    {
        //	Valid Null
        if (global::Compiere.Util.Util.IsEmpty(columnName, trimWhitespaces: true))
        {
            return false;
        }

        var name = columnName!;
        if (!name.EndsWith("_ID", StringComparison.Ordinal) && referenceKeyId <= 0)
        {
            return false;
        }

        var tableName = name.Substring(0, name.Length - 3);
        var table = MTable.Get(Env.GetCtx(), tableName);
        if (table is null)
        {
            return false;
        }

        if (DisplayType.IsLookup(referenceKeyId))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("M_Element[");
        sb.Append(GetID()).Append("-").Append(ColumnName).Append("]");
        return sb.ToString();
    }
}
