using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Factory for the <see cref="VEditor"/> of a grid field and for its label, for the single-row display and the multi-row
/// editor. Port of <c>org.compiere.grid.ed.VEditorFactory</c> (<c>@see VCellRenderer</c> for the multi-row display).
/// </summary>
/// <remarks>
/// <para>Java's class is a static utility (no instance state, one static <c>CLogger</c>); the port declares it as a
/// <see langword="static"/> class. <see cref="GetEditor(GridField, bool)"/> and
/// <see cref="GetEditor(GridTab, GridField, bool)"/> keep Java's chain (the two-argument overload delegates with a
/// <see langword="null"/> tab), read the same field properties, test the display types in the same order and perform the same
/// per-editor configuration (<c>setName</c>, <c>setField</c>, the number range, the button icon).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java's <c>GridField</c> accessors map one-to-one to the ported <see cref="GridField"/> members
/// (<c>getDisplayType</c> → <see cref="GridField.GetDisplayType"/>, <c>isMandatory(false)</c> →
/// <see cref="GridField.IsMandatory(bool)"/>, <c>getVFormat</c> → <see cref="GridField.GetVFormat"/>, …); the values are the
/// column name, the mandatory/read-only/updateable flags and the window number, exactly as in Java.</item>
/// <item><c>DisplayType.String</c> → <see cref="DisplayType.StringType"/> (Java's constant name collides with
/// <see cref="string"/> in C#); every other display-type constant keeps its Java name. Java's active first branch
/// (<c>String</c>, <c>PrinterName</c>, and <c>Text</c>/<c>TextLong</c> in a table editor) is reproduced verbatim; the
/// <i>commented-out</i> standalone <c>PrinterName</c> block of the Java source is kept as a comment — it is dead code
/// there too.</item>
/// <item><c>javax.swing.JComponent</c> editors → the ported editor classes of this same namespace / the search namespace:
/// <see cref="VString"/>, <see cref="VPassword"/>, <see cref="VURL"/>, <see cref="VLookup"/> (in
/// <see cref="Compiere.Apps.Search"/>), <see cref="VNumber"/>, <see cref="VCheckBox"/>, <see cref="VText"/>,
/// <see cref="VMemo"/>, <see cref="VDate"/>, <see cref="VLocation"/>, <see cref="VButton"/>, <see cref="VColor"/>,
/// <see cref="VImage"/>, <see cref="VTextLong"/>, <see cref="VBinary"/> and <see cref="VChart"/>. The Java
/// <c>setName</c>/<c>setField</c> calls are the ported <c>SetName</c>/<c>SetField</c> members.</item>
/// <item><b>Parallel editor wave:</b> <c>VFile</c> (<see cref="DisplayType.FilePath"/>/
/// <see cref="DisplayType.FileName"/>/<see cref="DisplayType.FilePathOrName"/>), <c>VLocator</c>
/// (<see cref="DisplayType.Locator"/>), <c>VAccount</c> (<see cref="DisplayType.Account"/>), <c>VAssignment</c>
/// (<see cref="DisplayType.Assignment"/>) and <c>VPAttribute"/> (<see cref="DisplayType.PAttribute"/>) landed in this same
/// editor wave (they were being written while this factory was ported); each is referenced as a normal type with Java's
/// constructor argument list, and no placeholder or stub was created for any of them.</item>
/// <item><c>MImage.get(ctx, AD_Image_ID).getIcon()</c> (the button icon) → the ported <see cref="MImage"/> exposes the
/// image bytes (<see cref="MImage.GetData"/>) but no icon accessor (its remarks record the gap), so the private
/// <see cref="DecodeIcon"/> decodes the bytes into a <see cref="Bitmap"/> and assigns it to the ported button's
/// <see cref="Control.Image"/> — the same local substitution <c>VImage</c>/<c>VImageDialog</c> document.</item>
/// <item><c>CLabel.setName(columnName)</c> → <see cref="Control.Name"/>: the ported <see cref="CLabel"/> declares no
/// <c>SetName</c> method, and the Java call only recorded the dynamic-display name.</item>
/// <item><c>cLogger.log(Level.WARNING, …)</c> → <see cref="CLogger.Warning"/>; the message text is Java's.</item>
/// <item><c>VColor(GridTab, boolean, boolean)</c> receives the tab of the two-argument <see cref="GetEditor(GridField, bool)"/>
/// overload as <see langword="null"/>: Java passed it unchecked and stored <see langword="null"/>, while the ported
/// constructor's parameter is not nullable, so the null-forgiving operator is needed to preserve Java's value.</item>
/// <item><c>VChart</c> is created without <c>setName</c>/<c>setField</c> in Java (the chart is not bound like a data field);
/// the port keeps that difference exactly.</item>
/// <item>Java's <c>getEditor(GridTab, GridField, boolean)</c> returns <see langword="null"/> for a heading field and an
/// unknown display type documents the warning but still returns <see langword="null"/>; the port keeps both paths
/// (<see cref="VEditor"/> is the nullable return type).</item>
/// </list>
/// </remarks>
public static class VEditorFactory
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VEditorFactory));

    /// <summary>
    /// Creates the editor for a field (Java <c>getEditor(GridField, boolean)</c>). The name is set to the column name for
    /// dynamic display management.
    /// </summary>
    /// <param name="mField">the field.</param>
    /// <param name="tableEditor">whether the editor is used as a table-cell editor.</param>
    /// <returns>the grid editor, or <see langword="null"/> when the field has none.</returns>
    public static VEditor? GetEditor(GridField? mField, bool tableEditor)
        => GetEditor(null, mField, tableEditor);

    /// <summary>
    /// Creates the editor for a field inside a tab (Java <c>getEditor(GridTab, GridField, boolean)</c>). The name is set to
    /// the column name for dynamic display management.
    /// </summary>
    /// <param name="mTab">the tab, or <see langword="null"/>.</param>
    /// <param name="mField">the field.</param>
    /// <param name="tableEditor">whether the editor is used as a table-cell editor.</param>
    /// <returns>the grid editor, or <see langword="null"/> when the field has none.</returns>
    public static VEditor? GetEditor(GridTab? mTab, GridField? mField, bool tableEditor)
    {
        if (mField is null)
        {
            return null;
        }

        VEditor? editor = null;
        var displayType = mField.GetDisplayType();
        var columnName = mField.GetColumnName();
        var mandatory = mField.IsMandatory(false);		//	no context check
        var readOnly = mField.IsReadOnly();
        var updateable = mField.IsUpdateable();
        var windowNo = mField.GetWindowNo();

        //  Not a Field
        if (mField.IsHeading())
        {
            return null;
        }

        //	String (clear/password)
        if (displayType == DisplayType.StringType
            || displayType == DisplayType.PrinterName
            || (tableEditor && (displayType == DisplayType.Text || displayType == DisplayType.TextLong)))
        {
            if (mField.IsEncryptedField())
            {
                var vs = new VPassword(columnName, mandatory, readOnly, updateable,
                    mField.GetDisplayLength(), mField.GetFieldLength(), mField.GetVFormat());
                vs.SetName(columnName);
                vs.SetField(mField);
                editor = vs;
            }
            else
            {
                var vs = new VString(columnName, mandatory, readOnly, updateable,
                    mField.GetDisplayLength(), mField.GetFieldLength(),
                    mField.GetVFormat(), mField.GetObscureType());
                vs.SetName(columnName);
                vs.SetField(mField);
                if (mField.IsAutocomplete())
                {
                    ADempiereAutoCompleteDecorator.Decorate(vs, mField.GetEntries(), false);
                }

                editor = vs;
            }
        }
        //	URL
        else if (displayType == DisplayType.URL)
        {
            var vs = new VURL(columnName, mandatory, readOnly, updateable,
                mField.GetDisplayLength(), mField.GetFieldLength());
            vs.SetName(columnName);
            vs.SetField(mField);
            editor = vs;
        }

        /** Printer Name
        else if (displayType == DisplayType.PrinterName)
        {
            VPrinterName vs = new VPrinterName (columnName, mandatory, readOnly, updateable,
                mField.getDisplayLength(), mField.getFieldLength(), mField.getVFormat());
            vs.setName (columnName);
            vs.setField (mField);
            editor = vs;
        }	**/

        //	File Path / Name
        else if (displayType == DisplayType.FilePath || displayType == DisplayType.FileName
            || displayType == DisplayType.FilePathOrName)
        {
            //	The ported VFile of this editor wave; the argument list is Java's (field length, pathOrFile, files).
            var file = new VFile(columnName, mandatory, readOnly, updateable,
                mField.GetFieldLength(), displayType == DisplayType.FilePathOrName,
                displayType == DisplayType.FileName);
            file.SetName(columnName);
            file.SetField(mField);
            editor = file;
        }

        //	Lookup
        else if (Compiere.Util.DisplayType.IsLookup(displayType) || displayType == DisplayType.ID)
        {
            var vl = new VLookup(columnName, mandatory, readOnly, updateable, mField.GetLookup());
            vl.SetName(columnName);
            vl.SetField(mField);
            editor = vl;
        }

        //	Number
        else if (Compiere.Util.DisplayType.IsNumeric(displayType))
        {
            var vn = new VNumber(columnName, mandatory, readOnly, updateable, displayType, mField.GetHeader());
            _ = vn.SetRange(mField.GetValueMin(), mField.GetValueMax());
            vn.SetName(columnName);
            vn.SetField(mField);
            editor = vn;
        }

        //	YesNo
        else if (displayType == DisplayType.YesNo)
        {
            var vc = new VCheckBox(columnName, mandatory, readOnly, updateable,
                mField.GetHeader(), mField.GetDescription(), tableEditor);
            vc.SetName(columnName);
            vc.SetField(mField);
            editor = vc;
        }

        //	Text (single row)
        else if (displayType == DisplayType.Text)
        {
            var vt = new VText(columnName, mandatory, readOnly, updateable,
                mField.GetDisplayLength(), mField.GetFieldLength());
            vt.SetName(columnName);
            vt.SetField(mField);
            editor = vt;
        }

        //	Memo (single row)
        else if (displayType == DisplayType.Memo)
        {
            var vt = new VMemo(columnName, mandatory, readOnly, updateable,
                mField.GetDisplayLength(), mField.GetFieldLength());
            vt.SetName(columnName);
            vt.SetField(mField);
            editor = vt;
        }

        //	Date
        else if (Compiere.Util.DisplayType.IsDate(displayType))
        {
            if (displayType == DisplayType.DateTime)
            {
                readOnly = true;
            }

            var vd = new VDate(columnName, mandatory, readOnly, updateable,
                displayType, mField.GetHeader());
            vd.SetName(columnName);
            vd.SetField(mField);
            editor = vd;
        }

        //	Location
        else if (displayType == DisplayType.Location)
        {
            var loc = new VLocation(mTab, columnName, mandatory, readOnly, updateable,
                (MLocationLookup)mField.GetLookup()!);
            loc.SetName(columnName);
            loc.SetField(mField);
            editor = loc;
        }

        //	Locator — the ported VLocator of this editor wave.
        else if (displayType == DisplayType.Locator)
        {
            var loc = new VLocator(columnName, mandatory, readOnly, updateable,
                (MLocatorLookup)mField.GetLookup()!, windowNo);
            loc.SetName(columnName);
            loc.SetField(mField);
            editor = loc;
        }

        //	Account
        else if (displayType == DisplayType.Account)
        {
            //	hengsin: bug [ 1711795 ] Combination copied itself in Grid mode
            /*
            VAccount acct = new VAccount (columnName, mandatory, readOnly, updateable,
                (MAccountLookup)mField.getLookup(), mField.getHeader());*/
            //	The ported VAccount of this editor wave; Java's bug [ 1711795 ] fix (a fresh lookup instead of the field's).
            var acct = new VAccount(columnName, mandatory, readOnly, updateable,
                new MAccountLookup(mField.GetVO().ctx, mField.GetWindowNo()), mField.GetHeader());
            acct.SetName(columnName);
            acct.SetField(mField);
            editor = acct;
        }

        //	Button
        else if (displayType == DisplayType.Button)
        {
            var button = new VButton(columnName, mandatory, readOnly, updateable,
                mField.GetHeader(), mField.GetDescription(), mField.GetHelp(), mField.GetAD_Process_ID());
            button.SetName(columnName);
            button.SetField(mField);
            if (mField.GetAD_Image_ID() > 0)
            {
                var icon = MImage.Get(mField.GetVO().ctx, mField.GetAD_Image_ID());
                if (icon is not null)
                {
                    //	Java: button.setIcon(icon.getIcon()) — the ported MImage has no icon accessor (see the remarks).
                    button.Image = DecodeIcon(icon);
                }
            }

            editor = button;
        }

        //  Assignment — the ported VAssignment of this editor wave.
        else if (displayType == DisplayType.Assignment)
        {
            var assign = new VAssignment(mandatory, readOnly, updateable);
            assign.SetName(columnName);
            assign.SetField(mField);
            editor = assign;
        }

        //  Color
        else if (displayType == DisplayType.Color)
        {
            //	Java passes mTab unchecked (it may be null); the ported constructor's parameter is not nullable.
            var color = new VColor(mTab!, mandatory, readOnly);
            color.SetName(columnName);
            color.SetField(mField);
            editor = color;
        }

        //  Image
        else if (displayType == DisplayType.Image)
        {
            var image = new VImage(columnName, windowNo);
            image.SetName(columnName);
            image.SetField(mField);
            editor = image;
        }

        //  PAttribute — the ported VPAttribute of this editor wave.
        else if (displayType == DisplayType.PAttribute)
        {
            var attrib = new VPAttribute(mTab, mandatory, readOnly, updateable, windowNo,
                (MPAttributeLookup)mField.GetLookup()!, false);
            attrib.SetName(columnName);
            attrib.SetField(mField);
            editor = attrib;
        }

        //  Long Text (CLob)
        else if (displayType == DisplayType.TextLong)
        {
            var vt = new VTextLong(columnName, mandatory, readOnly, updateable,
                mField.GetDisplayLength(), mField.GetFieldLength());
            vt.SetName(columnName);
            vt.SetField(mField);
            editor = vt;
        }

        //  Binary (BLob)
        else if (displayType == DisplayType.Binary)
        {
            var bin = new VBinary(columnName, windowNo);
            bin.SetName(columnName);
            bin.SetField(mField);
            editor = bin;
        }

        // Chart
        else if (displayType == DisplayType.Chart)
        {
            //	Java does not set the name or the field on the chart editor.
            var chart = new VChart(mField.GetAD_Chart_ID(), windowNo);
            editor = chart;
        }
        else
        {
            log.Warning(columnName + " - Unknown Type: " + displayType);
        }

        return editor;
    }

    /// <summary>
    /// Creates the label for a field — <see langword="null"/> for a field-only label, a check box, a button or a chart (Java
    /// <c>getLabel</c>). The name is set to the column name for dynamic display management.
    /// </summary>
    /// <param name="mField">the field.</param>
    /// <returns>the label, or <see langword="null"/>.</returns>
    public static CLabel? GetLabel(GridField? mField)
    {
        if (mField is null)
        {
            return null;
        }

        var displayType = mField.GetDisplayType();

        //	No Label for FieldOnly, CheckBox, Button.
        if (mField.IsFieldOnly()
            || displayType == DisplayType.YesNo
            || displayType == DisplayType.Button
            || displayType == DisplayType.Chart)
        {
            return null;
        }

        //
        var label = new CLabel(mField.GetHeader(), mField.GetDescription());
        //	Java: label.setName(mField.getColumnName()) — the ported CLabel has no setName method; Control.Name is the
        //	same dynamic-display name (see the remarks).
        label.Name = mField.GetColumnName();
        //	label.setFont(AdempierePLAF.getFont_Label());
        //	label.setForeground(AdempierePLAF.getTextColor_Label());
        return label;
    }

    /// <summary>
    /// Decodes an <see cref="MImage"/>'s bytes into a button icon (the port's replacement for Java's
    /// <c>MImage.getIcon()</c>, which the ported <see cref="MImage"/> does not declare).
    /// </summary>
    /// <param name="image">the image model, or <see langword="null"/>.</param>
    /// <returns>the decoded image, or <see langword="null"/> when there is no data or it cannot be decoded.</returns>
    private static Image? DecodeIcon(MImage? image)
    {
        var data = image?.GetData();
        if (data is null || data.Length == 0)
        {
            return null;
        }

        try
        {
            return new Bitmap(new MemoryStream(data));
        }
        catch (Exception exception) when (exception is ArgumentException or OutOfMemoryException)
        {
            log.Warning("decode image: " + exception.Message);
            return null;
        }
    }
}
