using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Item (field, text, image, box) of a print format.
/// Port of <c>org.compiere.print.MPrintFormatItem</c>.
/// </summary>
/// <remarks>
/// Documented gap: <c>isDisplayed(PrintData)</c> needs <c>PrintData</c>, which is not ported yet.
/// The <c>PRINTFORMATTYPE_*</c>/<c>FIELDALIGNMENTTYPE_*</c>/<c>LINEALIGNMENTTYPE_*</c>/<c>PRINTAREATYPE_*</c>/<c>SHAPETYPE_*</c>
/// reference-list constants are not emitted by the generator and are declared here with the Java values.
/// </remarks>
public class MPrintFormatItem : X_AD_PrintFormatItem
{
    /// <summary>Print format type: field.</summary>
    public const string PRINTFORMATTYPE_Field = "F";

    /// <summary>Print format type: text.</summary>
    public const string PRINTFORMATTYPE_Text = "T";

    /// <summary>Print format type: print format.</summary>
    public const string PRINTFORMATTYPE_PrintFormat = "P";

    /// <summary>Print format type: image.</summary>
    public const string PRINTFORMATTYPE_Image = "I";

    /// <summary>Print format type: rectangle.</summary>
    public const string PRINTFORMATTYPE_Rectangle = "R";

    /// <summary>Print format type: line.</summary>
    public const string PRINTFORMATTYPE_Line = "L";

    /// <summary>Field alignment: default.</summary>
    public const string FIELDALIGNMENTTYPE_Default = "D";

    /// <summary>Field alignment: leading left.</summary>
    public const string FIELDALIGNMENTTYPE_LeadingLeft = "L";

    /// <summary>Field alignment: trailing right.</summary>
    public const string FIELDALIGNMENTTYPE_TrailingRight = "T";

    /// <summary>Field alignment: block.</summary>
    public const string FIELDALIGNMENTTYPE_Block = "B";

    /// <summary>Field alignment: center.</summary>
    public const string FIELDALIGNMENTTYPE_Center = "C";

    /// <summary>Line alignment: leading left.</summary>
    public const string LINEALIGNMENTTYPE_LeadingLeft = "L";

    /// <summary>Line alignment: center.</summary>
    public const string LINEALIGNMENTTYPE_Center = "C";

    /// <summary>Line alignment: trailing right.</summary>
    public const string LINEALIGNMENTTYPE_TrailingRight = "T";

    /// <summary>Line alignment: none.</summary>
    public const string LINEALIGNMENTTYPE_None = "X";

    /// <summary>Print area: content.</summary>
    public const string PRINTAREATYPE_Content = "C";

    /// <summary>Print area: header.</summary>
    public const string PRINTAREATYPE_Header = "H";

    /// <summary>Print area: footer.</summary>
    public const string PRINTAREATYPE_Footer = "F";

    /// <summary>Shape type: 3D rectangle.</summary>
    public const string SHAPETYPE_3DRectangle = "3";

    /// <summary>Shape type: oval.</summary>
    public const string SHAPETYPE_Oval = "O";

    /// <summary>Shape type: round rectangle.</summary>
    public const string SHAPETYPE_RoundRectangle = "R";

    /// <summary>Shape type: normal rectangle.</summary>
    public const string SHAPETYPE_NormalRectangle = "N";

    private static readonly CCache<int, MPrintFormatItem> printFormatItemCacheIds = new(Table_Name, 30);
    private static readonly CCache<int, string> s_columns = new("AD_PrintFormatItem", 200);
    private static readonly CCache<int, int[]> s_processes = new("AD_PrintFormatItemProcess", 100);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPrintFormatItem));

    private string? m_columnName;
    private Dictionary<string, string?>? m_translationLabel;
    private Dictionary<string, string?>? m_translationSuffix;

    /// <summary>Loads a print-format item with the new-record defaults.</summary>
    public MPrintFormatItem(IDictionary<string, object?> ctx, int adPrintFormatItemId, string? trxName = null)
        : base(ctx, adPrintFormatItemId, trxName)
    {
        // Default setting.
        if (adPrintFormatItemId == 0)
        {
            FieldAlignmentType = FIELDALIGNMENTTYPE_Default;
            LineAlignmentType = LINEALIGNMENTTYPE_None;
            PrintFormatType = PRINTFORMATTYPE_Text;
            PrintAreaType = PRINTAREATYPE_Content;
            ShapeType = SHAPETYPE_NormalRectangle;
            //
            IsCentrallyMaintained = "Y";
            IsRelativePosition = "Y";
            IsNextLine = "N";
            IsNextPage = "N";
            IsSetNLPosition = "N";
            IsFilledRectangle = "N";
            IsImageField = "N";
            XSpace = 0;
            YSpace = 0;
            XPosition = 0;
            YPosition = 0;
            MaxWidth = 0;
            IsFixedWidth = "N";
            IsHeightOneLine = "N";
            MaxHeight = 0;
            LineWidth = 1;
            ArcDiameter = 0;
            //
            IsOrderBy = "N";
            SortNo = 0;
            IsGroupBy = "N";
            IsPageBreak = "N";
            IsSummarized = "N";
            IsAveraged = "N";
            IsCounted = "N";
            IsMinCalc = "N";
            IsMaxCalc = "N";
            IsVarianceCalc = "N";
            IsDeviationCalc = "N";
            IsRunningTotal = "N";
            ImageIsAttached = "N";
            IsSuppressNull = "N";
        }
    }

    /// <summary>Creates an item from the current reader row.</summary>
    public MPrintFormatItem(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The cached print-format item, or <see langword="null"/>.</summary>
    public static MPrintFormatItem? GetById(IDictionary<string, object?> ctx, int printFormatItemId, string? trxName)
    {
        if (printFormatItemId <= 0)
        {
            return null;
        }

        var printFormatItem = printFormatItemCacheIds.Get(printFormatItemId);
        if (printFormatItem is not null && printFormatItem.GetID() > 0)
        {
            return printFormatItem;
        }

        printFormatItem = new Query(ctx, Table_Name, COLUMNNAME_AD_PrintFormatItem_ID + "=?", trxName)
            .SetParameters(printFormatItemId)
            .First<MPrintFormatItem>();
        if (printFormatItem is not null && printFormatItem.GetID() > 0)
        {
            printFormatItemCacheIds.Put(printFormatItem.GetID(), printFormatItem);
        }

        return printFormatItem;
    }

    /// <summary>The print name in a language (base language falls back to the column).</summary>
    public string? GetPrintName(Language? language)
    {
        if (language is null || Env.IsBaseLanguage(language, "AD_PrintFormatItem"))
        {
            return PrintName;
        }

        LoadTranslations();
        var retValue = m_translationLabel!.GetValueOrDefault(language.GetAD_Language());
        return string.IsNullOrEmpty(retValue) ? PrintName : retValue;
    }

    /// <summary>The print-name suffix in a language.</summary>
    public string? GetPrintNameSuffix(Language? language)
    {
        if (language is null || Env.IsBaseLanguage(language, "AD_PrintFormatItem"))
        {
            return PrintNameSuffix;
        }

        LoadTranslations();
        var retValue = m_translationSuffix!.GetValueOrDefault(language.GetAD_Language());
        return string.IsNullOrEmpty(retValue) ? PrintNameSuffix : retValue;
    }

    private void LoadTranslations()
    {
        if (m_translationLabel is not null)
        {
            return;
        }

        m_translationLabel = [];
        m_translationSuffix = [];
        const string Sql = "SELECT AD_Language, PrintName, PrintNameSuffix FROM AD_PrintFormatItem_Trl WHERE AD_PrintFormatItem_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [GetID()], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var language = reader.IsDBNull(0) ? "" : reader.GetString(0);
                m_translationLabel[language] = reader.IsDBNull(1) ? null : reader.GetString(1);
                m_translationSuffix[language] = reader.IsDBNull(2) ? null : reader.GetString(2);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "loadTrl", e);
        }
    }

    /// <summary>Whether the item is a field.</summary>
    public bool IsTypeField() => PrintFormatType == PRINTFORMATTYPE_Field;

    /// <summary>Whether the item is text.</summary>
    public bool IsTypeText() => PrintFormatType == PRINTFORMATTYPE_Text;

    /// <summary>Whether the item is a nested print format.</summary>
    public bool IsTypePrintFormat() => PrintFormatType == PRINTFORMATTYPE_PrintFormat;

    /// <summary>Whether the item is an image.</summary>
    public bool IsTypeImage() => PrintFormatType == PRINTFORMATTYPE_Image;

    /// <summary>Whether the item is a line or rectangle.</summary>
    public bool IsTypeBox()
        => PrintFormatType == PRINTFORMATTYPE_Line || PrintFormatType == PRINTFORMATTYPE_Rectangle;

    /// <summary>Whether the field is centered.</summary>
    public bool IsFieldCenter() => FieldAlignmentType == FIELDALIGNMENTTYPE_Center;

    /// <summary>Whether the field is left-aligned.</summary>
    public bool IsFieldAlignLeading() => FieldAlignmentType == FIELDALIGNMENTTYPE_LeadingLeft;

    /// <summary>Whether the field is right-aligned.</summary>
    public bool IsFieldAlignTrailing() => FieldAlignmentType == FIELDALIGNMENTTYPE_TrailingRight;

    /// <summary>Whether the field is block-aligned.</summary>
    public bool IsFieldAlignBlock() => FieldAlignmentType == FIELDALIGNMENTTYPE_Block;

    /// <summary>Whether the field uses the default alignment.</summary>
    public bool IsFieldAlignDefault() => FieldAlignmentType == FIELDALIGNMENTTYPE_Default;

    /// <summary>Whether the line is centered.</summary>
    public bool IsLineAlignCenter() => LineAlignmentType == LINEALIGNMENTTYPE_Center;

    /// <summary>Whether the line is left-aligned.</summary>
    public bool IsLineAlignLeading() => LineAlignmentType == LINEALIGNMENTTYPE_LeadingLeft;

    /// <summary>Whether the line is right-aligned.</summary>
    public bool IsLineAlignTrailing() => LineAlignmentType == LINEALIGNMENTTYPE_TrailingRight;

    /// <summary>Whether the item is in the header area.</summary>
    public bool IsHeader() => PrintAreaType == PRINTAREATYPE_Header;

    /// <summary>Whether the item is in the content area.</summary>
    public bool IsContent() => PrintAreaType == PRINTAREATYPE_Content;

    /// <summary>Whether the item is in the footer area.</summary>
    public bool IsFooter() => PrintAreaType == PRINTAREATYPE_Footer;

    /// <summary>Whether the item uses a barcode type.</summary>
    public bool IsBarcode() => !string.IsNullOrEmpty(BarcodeType);

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MPrintFormatItem[");
        sb.Append("ID=").Append(GetID())
            .Append(",Name=").Append(Name)
            .Append(",Print=").Append(PrintName)
            .Append(", Seq=").Append(SeqNo)
            .Append(",Sort=").Append(SortNo)
            .Append(", Area=").Append(PrintAreaType)
            .Append(", MaxWidth=").Append(MaxWidth)
            .Append(",MaxHeight=").Append(MaxHeight)
            .Append(",OneLine=").Append(IsHeightOneLine == "Y")
            .Append(", Relative=").Append(IsRelativePosition == "Y");
        if (IsRelativePosition == "Y")
        {
            sb.Append(",X=").Append(XSpace).Append(",Y=").Append(YSpace)
                .Append(",LineAlign=").Append(LineAlignmentType)
                .Append(",NewLine=").Append(IsNextLine == "Y")
                .Append(",NewPage=").Append(IsPageBreak == "Y");
        }
        else
        {
            sb.Append(",X=").Append(XPosition).Append(",Y=").Append(YPosition);
        }

        sb.Append(",FieldAlign=").Append(FieldAlignmentType);
        //
        sb.Append(", Type=").Append(PrintFormatType);
        if (IsTypeText())
        {
            // nothing
        }
        else if (IsTypeField())
        {
            sb.Append(",AD_Column_ID=").Append(AD_Column_ID);
        }
        else if (IsTypePrintFormat())
        {
            sb.Append(",AD_PrintFormatChild_ID=").Append(AD_PrintFormatChild_ID)
                .Append(",AD_Column_ID=").Append(AD_Column_ID);
        }
        else if (IsTypeImage())
        {
            sb.Append(",ImageIsAttached=").Append(ImageIsAttached == "Y").Append(",ImageURL=").Append(ImageURL);
        }

        //
        sb.Append(", Printed=").Append(IsPrinted == "Y")
            .Append(",SeqNo=").Append(SeqNo)
            .Append(",OrderBy=").Append(IsOrderBy == "Y")
            .Append(",SortNo=").Append(SortNo)
            .Append(",Summarized=").Append(IsSummarized == "Y");
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>The column name of the item's column (cached).</summary>
    public string? GetColumnName()
    {
        if (m_columnName is null)
        {
            // Get column name from AD_Column, not from the index.
            m_columnName = GetColumnName(AD_Column_ID);
        }

        return m_columnName;
    }

    private static string? GetColumnName(int adColumnId)
    {
        if (adColumnId == 0)
        {
            return null;
        }

        var retValue = s_columns.Get(adColumnId);
        if (retValue is null)
        {
            retValue = DB.GetSQLValueStringEx(null, "SELECT ColumnName FROM AD_Column WHERE AD_Column_ID=?",
                adColumnId);
            if (retValue is not null)
            {
                s_columns.Put(adColumnId, retValue);
            }
        }

        return retValue;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Order.
        if (IsOrderBy != "Y")
        {
            SortNo = 0;
            IsGroupBy = "N";
            IsPageBreak = "N";
        }

        // Relative position.
        if (IsRelativePosition == "Y")
        {
            XPosition = 0;
            YPosition = 0;
        }
        else
        {
            XSpace = 0;
            YSpace = 0;
        }

        // Image.
        if (IsImageField == "Y")
        {
            ImageIsAttached = "N";
            ImageURL = null;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // Set the translation from the element.
        if (newRecord && !string.IsNullOrEmpty(PrintName))
        {
            var sql = "UPDATE AD_PrintFormatItem_Trl trl "
                      + "SET PrintName = (SELECT e.PrintName "
                      + "FROM AD_Element_Trl e, AD_Column c "
                      + "WHERE e.AD_Language=trl.AD_Language"
                      + " AND e.AD_Element_ID=c.AD_Element_ID"
                      + " AND c.AD_Column_ID=" + AD_Column_ID + ") "
                      + "WHERE AD_PrintFormatItem_ID = " + GetID()
                      + " AND EXISTS (SELECT * "
                      + "FROM AD_Element_Trl e, AD_Column c "
                      + "WHERE e.AD_Language=trl.AD_Language"
                      + " AND e.AD_Element_ID=c.AD_Element_ID"
                      + " AND c.AD_Column_ID=" + AD_Column_ID
                      + " AND trl.AD_PrintFormatItem_ID = " + GetID() + ")"
                      + " AND EXISTS (SELECT * FROM AD_Client "
                      + "WHERE AD_Client_ID=trl.AD_Client_ID AND IsMultiLingualDocument='Y')";
            var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            Log.Fine("translations updated #" + no);
        }

        return success;
    }

    /// <summary>The processes attached to the item's column, or <see langword="null"/>.</summary>
    public int[]? GetExecuteProcess()
    {
        var p = s_processes.Get(Get_ValueAsInt(GetColumnIndex("AD_PrintFormatItem_ID")));
        if (p is null)
        {
            const string Sql = "SELECT DISTINCT(AD_Process_ID)  "
                               + "FROM AD_ColumnProcess p "
                               + "INNER JOIN AD_PrintFormatItem pfi on pfi.ad_column_id = p.ad_column_id "
                               + "WHERE pfi.AD_PrintFormatItem_ID = ? "
                               + "AND EXISTS (SELECT * FROM AD_Process_Access WHERE AD_Process_ID = p.AD_Process_ID AND AD_Role_ID = ?)";
            var role = MRole.GetDefault();
            p = DB.GetIDsEx(Get_TrxName(), Sql,
                Get_ValueAsInt(GetColumnIndex("AD_PrintFormatItem_ID")),
                role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")));
            s_processes.Put(Get_ValueAsInt(GetColumnIndex("AD_PrintFormatItem_ID")), p);
        }

        return p.Length == 0 ? null : p;
    }

    /// <summary>Creates a print-format item from a table column (Java's <c>createFromColumn</c>).</summary>
    public static MPrintFormatItem? CreateFromColumn(MPrintFormat format, int adColumnId, int seqNo)
    {
        var pfi = new MPrintFormatItem(format.GetCtx(), 0, format.Get_TrxName());
        pfi.Set_ValueNoCheck("AD_PrintFormat_ID", format.GetID());
        pfi.SetClientOrg(format);
        pfi.Set_ValueNoCheck("AD_Column_ID", adColumnId);
        pfi.PrintFormatType = PRINTFORMATTYPE_Field;

        // Translation is done by trigger.
        var sql = "SELECT c.ColumnName,e.Name,e.PrintName, " // 1..3
                  + "c.AD_Reference_ID,c.IsKey,c.SeqNo " // 4..6
                  + "FROM AD_Column c, AD_Element e "
                  + "WHERE c.AD_Column_ID=?"
                  + " AND c.AD_Element_ID=e.AD_Element_ID";
        // Translate the base entry when single language - the trigger copies to the trl tables.
        var language = format.GetLanguage();
        var trl = !Env.IsMultiLingualDocument(format.GetCtx()) && !language.IsBaseLanguage();
        if (trl)
        {
            sql = "SELECT c.ColumnName,e.Name,e.PrintName, " // 1..3
                  + "c.AD_Reference_ID,c.IsKey,c.SeqNo " // 4..6
                  + "FROM AD_Column c, AD_Element_Trl e "
                  + "WHERE c.AD_Column_ID=?"
                  + " AND c.AD_Element_ID=e.AD_Element_ID"
                  + " AND e.AD_Language=?";
        }

        try
        {
            object?[] parameters = trl ? [adColumnId, language.GetAD_Language()] : [adColumnId];
            using var statement = DB.PrepareStatement(sql, parameters, format.Get_TrxName());
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                var columnName = reader.IsDBNull(0) ? "" : reader.GetString(0);
                pfi.Name = reader.IsDBNull(1) ? null : reader.GetString(1);
                pfi.PrintName = reader.IsDBNull(2) ? null : reader.GetString(2);
                var displayType = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                if (DisplayType.IsNumeric(displayType))
                {
                    pfi.FieldAlignmentType = FIELDALIGNMENTTYPE_TrailingRight;
                }
                else if (displayType == DisplayType.Text || displayType == DisplayType.Memo)
                {
                    pfi.FieldAlignmentType = FIELDALIGNMENTTYPE_Block;
                }
                else
                {
                    pfi.FieldAlignmentType = FIELDALIGNMENTTYPE_LeadingLeft;
                }

                var isKey = "Y".Equals(reader.IsDBNull(4) ? null : reader.GetString(4));
                //
                if (isKey
                    || columnName.StartsWith("Created", StringComparison.Ordinal)
                    || columnName.StartsWith("Updated", StringComparison.Ordinal)
                    || columnName == "AD_Client_ID" || columnName == "AD_Org_ID"
                    || columnName == "IsActive"
                    || displayType == DisplayType.Button || displayType == DisplayType.Binary
                    || displayType == DisplayType.ID || displayType == DisplayType.Image
                    || displayType == DisplayType.RowID
                    || seqNo == 0)
                {
                    pfi.IsPrinted = "N";
                    pfi.SeqNo = 0;
                }
                else
                {
                    pfi.IsPrinted = "Y";
                    pfi.SeqNo = seqNo;
                }

                var idSeqNo = reader.IsDBNull(5) ? 0 : reader.GetInt32(5); // IsIdentifier SortNo
                if (idSeqNo > 0)
                {
                    pfi.IsOrderBy = "Y";
                    pfi.SortNo = idSeqNo;
                }
            }
            else
            {
                Log.Log(LogLevel.Severe, "Not Found AD_Column_ID=" + adColumnId
                                         + " Trl=" + trl + " " + language.GetAD_Language());
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        return pfi.Save() ? pfi : null;
    }

    /// <summary>Copies the item to another client/format (Java's <c>copyToClient</c>).</summary>
    public MPrintFormatItem CopyToClient(int toClientId, int adPrintFormatId)
    {
        var to = new MPrintFormatItem(GetCtx(), 0, null);
        CopyValues(this, to);
        to.SetClientOrg(toClientId, 0);
        to.Set_ValueNoCheck("AD_PrintFormat_ID", adPrintFormatId);
        to.SaveEx();

        var childId = Get_ValueAsInt(GetColumnIndex("AD_PrintFormatChild_ID"));
        if (childId > 0 && PrintFormatType == PRINTFORMATTYPE_PrintFormat)
        {
            var childCopy = MPrintFormat.CopyToClient(GetCtx(), childId, toClientId);
            if (childCopy is not null)
            {
                to.Set_ValueNoCheck("AD_PrintFormatChild_ID", childCopy.GetID());
                to.SaveEx();
            }
        }

        return to;
    }
}
