using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;
using org.zkoss.image;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WebEditorFactory</c> (Java 236 lines): the editor factory. It maps a grid
/// field's display type to the matching ported W*Editor: String/PrinterName (and Text/TextLong in table editors) to
/// WPasswordEditor (encrypted) or WStringEditor; FileName/FilePathOrName to WFilenameEditor; FilePath to
/// WFileDirectoryEditor; numeric types to WNumberEditor; YesNo to WYesNoEditor (label cleared in table editors); Text/
/// Memo/TextLong to WStringEditor; dates to WTimeEditor (Time), WDatetimeEditor (DateTime) or WDateEditor; Button to
/// WButtonEditor (with the field's AD_Image loaded from MImage as the button image content); TableDir/Table/List/ID to
/// WTableDirEditor; URL to WUrlEditor; Search to WSearchEditor; Location to WLocationEditor; Locator to WLocatorEditor;
/// Account to WAccountEditor; Image to WImageEditor; Binary to WBinaryEditor; PAttribute to WPAttributeEditor;
/// Assignment to WAssignmentEditor; Chart to WChartEditor; anything else to WUnknownEditor. Heading fields and a
/// null field return null. Finally the User1_ID..User4_ID labels are replaced by the C_AcctSchema element name when the
/// context has a C_AcctSchema_ID and the schema element exists.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>DisplayType.String</c> is the port's <see cref="DisplayType.StringType"/> (the C# keyword <c>string</c>
/// keeps the Java name from being used as a constant).</item>
/// <item><c>org.zkoss.image.AImage</c> is the port stand-in <see cref="AImage"/> carrying the image bytes; the button
/// keeps it through <see cref="Component.Button.setImageContent"/> (the ZK client image rendering is not ported). A
/// failure to wrap the bytes is logged at warning level as in Java.</item>
/// <item><c>gridField.getVO().ctx</c> is <see cref="Compiere.Model.GridFieldVO.ctx"/> (the port's context dictionary);
/// <c>Env.getCtx()</c>/<c>Env.getContextAsInt</c> are <see cref="Env.GetCtx()"/>/
/// <see cref="Env.GetContextAsInt(IDictionary{string, object?}?, string?)"/>.</item>
/// <item><c>MAcctSchema.get</c>/<c>getAcctSchemaElement</c>/<c>MAcctSchemaElement.getName</c> are
/// <see cref="MAcctSchema.Get(IDictionary{string, object?}, int)"/>/<see cref="MAcctSchema.GetAcctSchemaElement"/>/
/// <see cref="MAcctSchemaElement.Name"/>; the element type constants are
/// <see cref="MAcctSchemaElement.ELEMENTTYPE_UserList1"/>..<c>UserList4</c>.</item>
/// <item>Java calls <c>gridTab.getWindowNo()</c> for Chart fields and passes the grid tab to WPAttributeEditor; when
/// the field-only overload is used the grid tab is null (Java would throw), the port passes window number 0 for the
/// chart editor and an empty grid tab reference to the attribute editor as before (the same behaviour as the previous
/// partial factory).</item>
/// <item>Java returns null for a null or heading field. The port keeps that null return (the callers test for it), but
/// the return type is annotated non-nullable <see cref="WEditor"/> because the existing callers
/// (<see cref="WAccountDialog"/>, ProcessPanel) pass the result to non-null editor parameters; the null is returned
/// through <c>null!</c>.</item>
/// </list>
/// </remarks>
public static class WebEditorFactory
{
    /// <summary>Logger (Java static logger).</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(WebEditorFactory));

    /// <summary>Java <c>getEditor(GridField gridField, boolean tableEditor)</c>.</summary>
    public static WEditor getEditor(GridField? gridField, bool tableEditor)
    {
        return getEditor(null, gridField, tableEditor);
    }

    /// <summary>Java <c>getEditor(GridTab gridTab, GridField gridField, boolean tableEditor)</c>.</summary>
    public static WEditor getEditor(GridTab? gridTab, GridField? gridField, bool tableEditor)
    {
        if (gridField == null)
        {
            return null!;
        }

        WEditor? editor = null;
        int displayType = gridField.GetDisplayType();

        //	Not a Field
        if (gridField.IsHeading())
        {
            return null!;
        }

        //	String (clear/password)
        if (displayType == DisplayType.StringType
            || displayType == DisplayType.PrinterName
            || (tableEditor && (displayType == DisplayType.Text || displayType == DisplayType.TextLong)))
        {
            if (gridField.IsEncryptedField())
            {
                editor = new WPasswordEditor(gridField);
            }
            else
            {
                editor = new WStringEditor(gridField, tableEditor);
            }
        }
        //	File
        else if (displayType == DisplayType.FileName)
        {
            editor = new WFilenameEditor(gridField);
        }
        //	File Path
        else if (displayType == DisplayType.FilePath)
        {
            editor = new WFileDirectoryEditor(gridField);
        }
        //	File Path or Name
        else if (displayType == DisplayType.FilePathOrName)
        {
            editor = new WFilenameEditor(gridField);
        }
        //	Number
        else if (DisplayType.IsNumeric(displayType))
        {
            editor = new WNumberEditor(gridField);
        }
        //	YesNo
        else if (displayType == DisplayType.YesNo)
        {
            editor = new WYesNoEditor(gridField);
            if (tableEditor)
            {
                ((WYesNoEditor)editor).getComponent()?.setLabel("");
            }
        }
        //	Text
        else if (displayType == DisplayType.Text || displayType == DisplayType.Memo || displayType == DisplayType.TextLong)
        {
            editor = new WStringEditor(gridField);
        }
        //	Date
        else if (DisplayType.IsDate(displayType))
        {
            if (displayType == DisplayType.Time)
            {
                editor = new WTimeEditor(gridField);
            }
            else if (displayType == DisplayType.DateTime)
            {
                editor = new WDatetimeEditor(gridField);
            }
            else
            {
                editor = new WDateEditor(gridField);
            }
        }
        //	Button
        else if (displayType == DisplayType.Button)
        {
            editor = new WButtonEditor(gridField);
            if (gridField.GetAD_Image_ID() > 0)
            {
                MImage icon = MImage.Get(gridField.GetVO().ctx, gridField.GetAD_Image_ID());
                AImage? imageIcon = null;
                byte[]? image = icon.GetData();
                if (image != null && image.Length > 0)
                {
                    try
                    {
                        imageIcon = new AImage(null, image);
                    }
                    catch (Exception e)
                    {
                        logger.Warning(e.Message);
                    }
                }

                if (imageIcon != null)
                {
                    ((Component.Button)editor.getComponent()!).setImageContent(imageIcon);
                }
            }
        }
        //	Table Direct
        else if (displayType == DisplayType.TableDir
                 || displayType == DisplayType.Table
                 || displayType == DisplayType.List
                 || displayType == DisplayType.ID)
        {
            editor = new WTableDirEditor(gridField);
        }
        else if (displayType == DisplayType.URL)
        {
            editor = new WUrlEditor(gridField);
        }
        else if (displayType == DisplayType.Search)
        {
            editor = new WSearchEditor(gridField);
        }
        else if (displayType == DisplayType.Location)
        {
            editor = new WLocationEditor(gridField);
        }
        else if (displayType == DisplayType.Locator)
        {
            editor = new WLocatorEditor(gridField);
        }
        else if (displayType == DisplayType.Account)
        {
            editor = new WAccountEditor(gridField);
        }
        else if (displayType == DisplayType.Image)
        {
            editor = new WImageEditor(gridField);
        }
        else if (displayType == DisplayType.Binary)
        {
            editor = new WBinaryEditor(gridField);
        }
        else if (displayType == DisplayType.PAttribute)
        {
            editor = new WPAttributeEditor(gridTab!, gridField);
        }
        else if (displayType == DisplayType.Assignment)
        {
            editor = new WAssignmentEditor(gridField);
        }
        else if (displayType == DisplayType.Chart)
        {
            editor = new WChartEditor(gridField, gridTab != null ? gridTab.GetWindowNo() : 0);
        }
        else
        {
            editor = new WUnknownEditor(gridField);
        }

        //	Change the label from the column to a user defined value for specific fields.
        string? columnName = gridField.GetColumnName();
        if (columnName != null
            && (columnName.Equals("User1_ID")
                || columnName.Equals("User2_ID")
                || columnName.Equals("User3_ID")
                || columnName.Equals("User4_ID")))
        {
            int accountSchemaId = Env.GetContextAsInt(Env.GetCtx(), "$C_AcctSchema_ID");
            if (accountSchemaId > 0)
            {
                MAcctSchema accountSchema = MAcctSchema.Get(Env.GetCtx(), accountSchemaId);
                if (accountSchema != null)
                {
                    MAcctSchemaElement? accountSchemaElement = null;
                    if (columnName.Equals("User1_ID"))
                    {
                        accountSchemaElement = accountSchema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList1);
                    }
                    else if (columnName.Equals("User2_ID"))
                    {
                        accountSchemaElement = accountSchema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList2);
                    }
                    else if (columnName.Equals("User3_ID"))
                    {
                        accountSchemaElement = accountSchema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList3);
                    }
                    else if (columnName.Equals("User4_ID"))
                    {
                        accountSchemaElement = accountSchema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList4);
                    }

                    if (accountSchemaElement != null)
                    {
                        editor.setLabel(accountSchemaElement.Name);
                    }
                }
            }
        }

        return editor;
    }
}
