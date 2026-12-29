using System.Globalization;
using Compiere.Util;
using org.adempiere.webui.apps;
using ZhtmlTable = org.zkoss.zhtml.Table;
using ZhtmlTd = org.zkoss.zhtml.Td;
using ZhtmlTr = org.zkoss.zhtml.Tr;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.NumberBox</c> (Java 500 lines): the numeric input with a calculator popup.
/// It builds the ZK layout (a zhtml table with the Decimalbox and the calculator button carrying the popup, editor-button
/// classes, inline-block style), creates the calculator popup (a textbox with the validate action and the AC/C/%/$/digit/
/// operator/equals buttons with their calc.* actions), and exposes the value/text (formatted with the number format),
/// integral/format settings, enabled/readonly (decimal box readonly + button popup on/off), calculator-enabled state,
/// event dispatch (onClick to the button, other events to the decimal box), focus and old-value/change tracking.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>org.zkoss.zhtml.Table/Tr/Td</c> → the ported zhtml stand-ins in <c>org.zkoss.zhtml</c>
/// (<see cref="org.zkoss.zhtml.Table"/>, <see cref="org.zkoss.zhtml.Tr"/>, <see cref="org.zkoss.zhtml.Td"/>);
/// <c>Popup</c>/<c>Vbox</c>/<c>Hbox</c>/<c>Button</c>/<c>Textbox</c>/<c>Decimalbox</c> → the ported components.</item>
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/> (the ported <see cref="Decimalbox"/> stores a
/// <c>decimal?</c>); <c>format.format(value)</c> → <see cref="DecimalFormat.Format(decimal)"/>;
/// <c>new BigDecimal(...)</c> in <c>setValue(Object)</c> → numeric conversion to decimal.</item>
/// <item><c>setValue(String)</c> with a format: Java <c>format.parse(value)</c> may throw ParseException (ignored);
/// the ported <see cref="DecimalFormat"/> has no Parse, so the port parses the string with the format's culture
/// (<see cref="DecimalFormat.Culture"/>) and ignores a parse failure; without a format it parses with the invariant
/// culture (Java <c>new BigDecimal(value)</c> would throw NumberFormatException on bad text — the port also throws
/// <see cref="FormatException"/> through <see cref="decimal.Parse(string, NumberStyles, IFormatProvider)"/>).</item>
/// <item><c>DisplayType.getNumberFormat(DisplayType.Number, Env.getLanguage(Env.getCtx())).getDecimalFormatSymbols().getDecimalSeparator()</c>
/// → the decimal separator character of the resulting <see cref="DecimalFormat.Culture"/>.</item>
/// <item><c>Button.setPopup/setImage/setTabindex/setWidth/setLabel/setDisabled/setAction</c> and
/// <c>Textbox.setAction/setMaxlength/setCols/setId</c> → the ported Button/Textbox members (the action scripts are
/// kept as strings; the ZK client-side calc script is not ported).</item>
/// <item><c>getPopupMenu()</c> returns the ported <see cref="Popup"/>; the previous partial port's properties
/// (<c>Value</c>, <c>Text</c>, <c>Format</c>, <c>Enabled</c>, <c>readOnly</c>, <c>calculatorEnabled</c>,
/// <c>decimalBox</c>, <c>popup</c>, <c>infocus</c>) are kept as port-only conveniences where they do not clash with
/// the Java names, except <c>popup</c> which is the real Java field now exposed as a property with private setter and
/// <c>decimalBox</c> which is typed <see cref="Decimalbox"/>.</item>
/// </list>
/// </remarks>
public class NumberBox : Div
{
    /// <summary>The calculator textbox (Java <c>private Textbox txtCalc</c>).</summary>
    private Textbox txtCalc = new();

    /// <summary>Whether the number is integral (Java package field <c>boolean integral</c>; kept as a property).</summary>
    public bool integral { get; private set; }

    /// <summary>The number format (Java <c>NumberFormat format</c>); port-compatibility property <c>Format</c>.</summary>
    private DecimalFormat? numberFormat;

    /// <summary>The format pattern text (port-compatibility view of <see cref="numberFormat"/>).</summary>
    public string? Format => numberFormat?.ToString();

    private Decimalbox? decimalBox;

    private Button? btn;

    private object? m_oldValue;

    private bool btnEnabled = true;

    /// <summary>Java <c>Popup popup</c> (the calculator popup).</summary>
    public Popup? popup { get; private set; }

    /// <summary>Java <c>NumberBox(boolean integral)</c>: stores the integral flag and builds the components.</summary>
    public NumberBox(bool integral)
    {
        this.integral = integral;
        init();
    }

    /// <summary>Java <c>getPopupMenu()</c>: the calculator popup.</summary>
    public Popup? getPopupMenu()
    {
        return popup;
    }

    /// <summary>
    /// Java private <c>init()</c>: the zhtml table/row/cell layout with the Decimalbox (scale 0 when integral, inline
    /// right-aligned style) and the calculator button ("/images/Calculator10.png", tabindex -1, editor-button class,
    /// popup + center style), appends the popup and sets the inline-block nowrap style.
    /// </summary>
    private void init()
    {
        var grid = new ZhtmlTable();
        appendChild(grid);
        grid.setStyle("border: none; padding: 0px; margin: 0px;");
        grid.setDynamicProperty("border", "0");
        grid.setDynamicProperty("cellpadding", "0");
        grid.setDynamicProperty("cellspacing", "0");

        var tr = new ZhtmlTr();
        grid.appendChild(tr);
        tr.setStyle("border: none; padding: 0px; margin: 0px; white-space:nowrap; ");

        var td = new ZhtmlTd();
        tr.appendChild(td);
        td.setStyle("border: none; padding: 0px; margin: 0px;");
        decimalBox = new Decimalbox();
        if (integral)
        {
            decimalBox.setScale(0);
        }

        //  FR 547
        decimalBox.setStyle("display: inline; text-align: right; padding-right: 2px");
        td.appendChild(decimalBox);

        var btnColumn = new ZhtmlTd();
        tr.appendChild(btnColumn);
        btnColumn.setStyle("border: none; padding: 0px; margin: 0px;");
        btnColumn.setSclass("editor-button");
        btn = new Button();
        btn.setImage("/images/Calculator10.png");
        btn.setTabindex(-1);
        LayoutUtils.addSclass("editor-button", btn);
        btnColumn.appendChild(btn);

        popup = getCalculatorPopup();
        LayoutUtils.addSclass("editor-button", btn);
        btn.setPopup(popup);
        btn.setStyle("text-align: center;");
        appendChild(popup);

        var style = AEnv.isFirefox2() ? "display: inline" : "display: inline-block";
        style = style + ";white-space:nowrap";
        this.setStyle(style);
    }

    /// <summary>Java <c>setFormat(NumberFormat format)</c>: stores the number format.</summary>
    public void setFormat(DecimalFormat? format)
    {
        this.numberFormat = format;
    }

    /// <summary>
    /// Port-compatibility overload of <see cref="setFormat(DecimalFormat?)"/> taking the format pattern (the callers
    /// that keep the pattern text): builds a <see cref="DecimalFormat"/> with that pattern and the login language
    /// culture.
    /// </summary>
    public void setFormat(string? format)
    {
        if (string.IsNullOrEmpty(format))
        {
            numberFormat = null;
            return;
        }

        var df = new DecimalFormat { Culture = Env.GetLanguage(Env.GetCtx()).GetLocale() };
        df.ApplyPattern(format);
        numberFormat = df;
    }

    /// <summary>Java <c>setValue(Object value)</c>: null clears; a decimal/numeric value is set (numbers converted to
    /// decimal); other values are parsed from their text (or null when unparsable).</summary>
    public void setValue(object? value)
    {
        if (decimalBox is null)
        {
            return;
        }

        if (value is null)
        {
            decimalBox.setValue(null);
        }
        else if (value is decimal d)
        {
            decimalBox.setValue(d);
        }
        else if (value is double db)
        {
            decimalBox.setValue((decimal)db);
        }
        else if (value is float f)
        {
            decimalBox.setValue((decimal)f);
        }
        else if (value is int i)
        {
            decimalBox.setValue(i);
        }
        else if (value is long l)
        {
            decimalBox.setValue(l);
        }
        else
        {
            decimalBox.setValue(decimal.TryParse(value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture,
                out var parsed) ? parsed : null);
        }
    }

    /// <summary>Java <c>getValue()</c>: the decimal box value (BigDecimal in Java → <see cref="decimal"/>?).</summary>
    public decimal? getValue()
    {
        return decimalBox?.getValue();
    }

    /// <summary>The value as a decimal (port helper used by the previous partial port; same as the Java BigDecimal
    /// value).</summary>
    public decimal? getDecimalValue() => decimalBox?.getValue();

    /// <summary>Java <c>getText()</c>: null when the value is null, else the formatted value (format) or its plain
    /// string.</summary>
    public string? getText()
    {
        var value = decimalBox?.getValue();
        if (value is null)
        {
            return null;
        }

        if (numberFormat != null)
        {
            return numberFormat.Format(value.Value);
        }
        else
        {
            return value.Value.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Java <c>setValue(String value)</c>: with a format parse the text with the format's culture and set the
    /// number (parse failures ignored); without a format parse with the invariant culture and set the value.</summary>
    public void setValue(string? value)
    {
        if (value is null)
        {
            setValue((object?)null);
            return;
        }

        decimal? numberValue = null;

        if (numberFormat != null)
        {
            try
            {
                if (decimal.TryParse(value, NumberStyles.Any, numberFormat.Culture, out var parsed))
                {
                    numberValue = parsed;
                    setValue(numberValue);
                }
            }
            catch (FormatException)
            {
            }
        }
        else
        {
            var parsed = decimal.Parse(value, NumberStyles.Any, CultureInfo.InvariantCulture);
            setValue(parsed);
        }
    }

    /// <summary>
    /// Java private <c>getCalculatorPopup()</c>: builds the calculator popup — a Vbox with the calculator textbox
    /// (onsKeyPress validate action with the decimal box/txt ids, integral flag, separator char code) and the four Hbox
    /// button rows (AC 7 8 9 *; C 4 5 6 /; % 1 2 3 −; $ (disabled) . (disabled when integral) 0 = +) whose buttons carry
    /// the calc.clearAll/append/clear/percentage/evaluate action scripts.
    /// </summary>
    private Popup getCalculatorPopup()
    {
        var calcPopup = new Popup();

        var vbox = new Vbox();

        var format = DisplayType.GetNumberFormat(DisplayType.Number, Env.GetLanguage(Env.GetCtx()));
        var decimalSeparator = format.Culture.NumberFormat.NumberDecimalSeparator;
        var separatorChar = decimalSeparator.Length > 0 ? decimalSeparator[0] : '.';
        var separator = separatorChar.ToString();

        txtCalc = new Textbox();
        txtCalc.setAction("onKeyPress : return calc.validate('" +
            decimalBox!.getId() + "','" + txtCalc.getId()
            + "'," + (integral ? "true" : "false") + "," + (int)separatorChar + ", event);");
        txtCalc.setMaxlength(250);
        txtCalc.setCols(30);

        var txtCalcId = txtCalc.getId();

        vbox.appendChild(txtCalc);
        var row1 = new Hbox();

        var btnAC = new Button();
        btnAC.setWidth("40px");
        btnAC.setLabel("AC");
        btnAC.setAction("onClick : calc.clearAll('" + txtCalcId + "')");

        var btn7 = new Button();
        btn7.setWidth("30px");
        btn7.setLabel("7");
        btn7.setAction("onClick : calc.append('" + txtCalcId + "', '7')");

        var btn8 = new Button();
        btn8.setWidth("30px");
        btn8.setLabel("8");
        btn8.setAction("onClick : calc.append('" + txtCalcId + "', '8')");

        var btn9 = new Button();
        btn9.setWidth("30px");
        btn9.setLabel("9");
        btn9.setAction("onClick : calc.append('" + txtCalcId + "', '9')");

        var btnMultiply = new Button();
        btnMultiply.setWidth("30px");
        btnMultiply.setLabel("*");
        btnMultiply.setAction("onClick : calc.append('" + txtCalcId + "', ' * ')");

        row1.appendChild(btnAC);
        row1.appendChild(btn7);
        row1.appendChild(btn8);
        row1.appendChild(btn9);
        row1.appendChild(btnMultiply);

        var row2 = new Hbox();

        var btnC = new Button();
        btnC.setWidth("40px");
        btnC.setLabel("C");
        btnC.setAction("onClick : calc.clear('" + txtCalcId + "')");

        var btn4 = new Button();
        btn4.setWidth("30px");
        btn4.setLabel("4");
        btn4.setAction("onClick : calc.append('" + txtCalcId + "', '4')");

        var btn5 = new Button();
        btn5.setWidth("30px");
        btn5.setLabel("5");
        btn5.setAction("onClick : calc.append('" + txtCalcId + "', '5')");

        var btn6 = new Button();
        btn6.setWidth("30px");
        btn6.setLabel("6");
        btn6.setAction("onClick : calc.append('" + txtCalcId + "', '6')");

        var btnDivide = new Button();
        btnDivide.setWidth("30px");
        btnDivide.setLabel("/");
        btnDivide.setAction("onClick : calc.append('" + txtCalcId + "', ' / ')");

        row2.appendChild(btnC);
        row2.appendChild(btn4);
        row2.appendChild(btn5);
        row2.appendChild(btn6);
        row2.appendChild(btnDivide);

        var row3 = new Hbox();

        var btnModulo = new Button();
        btnModulo.setWidth("40px");
        btnModulo.setLabel("%");
        btnModulo.setAction("onClick : calc.percentage('" + decimalBox.getId() + "','"
            + txtCalcId + "','" + separator + "')");

        var btn1 = new Button();
        btn1.setWidth("30px");
        btn1.setLabel("1");
        btn1.setAction("onClick : calc.append('" + txtCalcId + "', '1')");

        var btn2 = new Button();
        btn2.setWidth("30px");
        btn2.setLabel("2");
        btn2.setAction("onClick : calc.append('" + txtCalcId + "', '2')");

        var btn3 = new Button();
        btn3.setWidth("30px");
        btn3.setLabel("3");
        btn3.setAction("onClick : calc.append('" + txtCalcId + "', '3')");

        var btnSubstract = new Button();
        btnSubstract.setWidth("30px");
        btnSubstract.setLabel("-");
        btnSubstract.setAction("onClick : calc.append('" + txtCalcId + "', ' - ')");

        row3.appendChild(btnModulo);
        row3.appendChild(btn1);
        row3.appendChild(btn2);
        row3.appendChild(btn3);
        row3.appendChild(btnSubstract);

        var row4 = new Hbox();

        var btnCurrency = new Button();
        btnCurrency.setWidth("40px");
        btnCurrency.setLabel("$");
        btnCurrency.setDisabled(true);

        var btn0 = new Button();
        btn0.setWidth("30px");
        btn0.setLabel("0");
        btn0.setAction("onClick : calc.append('" + txtCalcId + "', '0')");

        var btnDot = new Button();
        btnDot.setWidth("30px");
        btnDot.setLabel(separator);
        btnDot.setDisabled(integral);
        btnDot.setAction("onClick : calc.append('" + txtCalcId + "', '" + separator + "')");

        var btnEqual = new Button();
        btnEqual.setWidth("30px");
        btnEqual.setLabel("=");
        btnEqual.setAction("onClick : calc.evaluate('" + decimalBox.getId() + "','"
            + txtCalcId + "','" + separator + "')");

        var btnAdd = new Button();
        btnAdd.setWidth("30px");
        btnAdd.setLabel("+");
        btnAdd.setAction("onClick : calc.append('" + txtCalcId + "', ' + ')");

        row4.appendChild(btnCurrency);
        row4.appendChild(btnDot);
        row4.appendChild(btn0);
        row4.appendChild(btnEqual);
        row4.appendChild(btnAdd);

        vbox.appendChild(row1);
        vbox.appendChild(row2);
        vbox.appendChild(row3);
        vbox.appendChild(row4);

        calcPopup.appendChild(vbox);
        return calcPopup;
    }

    /// <summary>Java <c>isIntegral()</c>.</summary>
    public bool isIntegral()
    {
        return integral;
    }

    /// <summary>Java <c>setIntegral(boolean integral)</c>: stores the flag and sets the decimal box scale (0 when
    /// integral, AUTO otherwise).</summary>
    public void setIntegral(bool integral)
    {
        this.integral = integral;
        if (integral)
        {
            decimalBox?.setScale(0);
        }
        else
        {
            decimalBox?.setScale(Decimalbox.AUTO);
        }
    }

    /// <summary>Java <c>setEnabled(boolean enabled)</c>: sets the decimal box readonly to the inverse and the
    /// calculator button enabled to btnEnabled &amp;&amp; enabled, attaching the popup only when enabled.</summary>
    public void setEnabled(bool enabled)
    {
        decimalBox?.setReadonly(!enabled);

        var isCalculatorEnabled = btnEnabled && enabled;
        btn?.setEnabled(isCalculatorEnabled);
        if (isCalculatorEnabled)
        {
            btn?.setPopup(popup);
        }
        else
        {
            btn?.setPopup(null);
        }
    }

    /// <summary>Java <c>isEnabled()</c>: the decimal box readonly flag (as in Java).</summary>
    public bool isEnabled()
    {
        return decimalBox?.isReadonly() ?? true;
    }

    /// <summary>Java <c>isReadonly()</c>: the decimal box readonly flag.</summary>
    public bool isReadonly()
    {
        return decimalBox?.isReadonly() ?? false;
    }

    /// <summary>Java <c>addEventListener(String evtnm, EventListener listener)</c>: onClick goes to the calculator
    /// button, other events to the decimal box.</summary>
    public new bool addEventListener(string? evtnm, object? listener)
    {
        if ("onClick".Equals(evtnm))
        {
            btn?.addEventListener(evtnm, listener);
            return true;
        }
        else
        {
            return decimalBox?.addEventListener(evtnm, listener) ?? false;
        }
    }

    /// <summary>Java <c>focus()</c>: focuses the decimal box.</summary>
    public void focus()
    {
        decimalBox?.focus();
    }

    /// <summary>Java ZK <c>setFocus(boolean)</c>: sets/clears the decimal box focus (the previous partial port kept
    /// the infocus flag).</summary>
    public void setFocus(bool focus)
    {
        if (decimalBox != null)
        {
            if (focus)
            {
                decimalBox.focus();
            }
            else
            {
                decimalBox.setFocus(false);
            }
        }
    }

    /// <summary>Java <c>getDecimalbox()</c>.</summary>
    public Decimalbox? getDecimalbox()
    {
        return decimalBox;
    }

    /// <summary>Java <c>setCalculatorEnabled(boolean enabled)</c>: sets the calculator-enabled flag and the button's
    /// enabled/visible state.</summary>
    public void setCalculatorEnabled(bool enabled)
    {
        btnEnabled = enabled;
        btn?.setEnabled(btnEnabled);
        btn?.setVisible(btnEnabled);
    }

    /// <summary>Java <c>isCalculatorEnabled()</c>.</summary>
    public bool isCalculatorEnabled()
    {
        return this.btnEnabled;
    }

    /// <summary>Java <c>set_oldValue()</c>: stores the current value.</summary>
    public void set_oldValue()
    {
        this.m_oldValue = getValue();
    }

    /// <summary>Java <c>get_oldValue()</c>: the old value.</summary>
    public object? get_oldValue()
    {
        return m_oldValue;
    }

    /// <summary>Java <c>hasChanged()</c>: compares the current value against the old value (either null).</summary>
    public bool hasChanged()
    {
        //  Both or either could be null
        if (getValue() != null)
        {
            if (m_oldValue != null)
            {
                return !m_oldValue.Equals(getValue());
            }
            else
            {
                return true;
            }
        }
        else  //  getValue() is null
        {
            if (m_oldValue != null)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }

    /// <summary>Java <c>getDecimalBox()</c>.</summary>
    public Decimalbox? getDecimalBox()
    {
        return decimalBox;
    }
}
