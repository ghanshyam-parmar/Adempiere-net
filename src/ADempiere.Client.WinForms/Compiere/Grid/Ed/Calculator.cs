using System.Globalization;
using System.Media;
using Adempiere.Plaf;
using Compiere.Model.Cost;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Calculator with currency conversion, started from the number editors. Port of
/// <c>org.compiere.grid.ed.Calculator</c> (682 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class is a modal <c>CDialog</c> built from a display label, a 5x4 grid of buttons and a hidden currency
/// strip. The port keeps the whole input/evaluation state machine — the display string, the operand handling, the
/// percentage operations, the rounding to the format's maximum fraction digits, the currency conversion through
/// <see cref="MConversionRate"/>, the abort/dispose-on-equals flags and the key handling.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/> (the port's numeric type throughout the client; the
/// <c>setScale(..., HALF_UP)</c> calls become <see cref="Math.Round(decimal,int,MidpointRounding)"/> with
/// <see cref="MidpointRounding.AwayFromZero"/>). <c>getNumber</c> returns <see cref="decimal"/>? because Java returns
/// <see langword="null"/> when the calculator was aborted.</item>
/// <item><c>DecimalFormat</c> → the ported <see cref="DecimalFormat"/>: <c>format(Object)</c> → <see cref="DecimalFormat.Format"/>
/// and <c>parse(String)</c> → <see cref="decimal.TryParse(string,NumberStyles,IFormatProvider,out decimal)"/> in the
/// format's culture (the ported <see cref="DecimalFormat"/> formats but does not parse — the same substitution
/// <c>VNumber</c> records, so a failed parse has no <c>ParseException</c> to log).
/// <c>getDecimalFormatSymbols().getDecimalSeparator()</c> → the culture's
/// <see cref="NumberFormatInfo.NumberDecimalSeparator"/>.</item>
/// <item><c>JDialog</c>/<c>Frame</c> → <see cref="Form"/> through the ported <see cref="CDialog"/>; the Java
/// <c>setDefaultCloseOperation(DISPOSE_ON_CLOSE)</c> is the ported dialog's own behaviour.
/// <c>Env.getWindowNo(frame)</c> → <see cref="Env.GetWindowNo"/>.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JButton</c> → the ported <see cref="CButton"/>;
/// <c>JComboBox</c> → the ported <see cref="CComboBox"/>; <c>CPanel</c> → the ported <see cref="CPanel"/>.
/// <c>BorderFactory</c> is the ported factory (<c>createCompoundBorder</c>/<c>createEmptyBorder</c>/
/// <c>createLineBorder</c>); <c>setBackground(Color.white)</c>/<c>setForeground(Color)</c> → <see cref="Control.BackColor"/>/
/// <see cref="Control.ForeColor"/>; <c>setFont(new Font("SansSerif", 0, 14))</c> →
/// <see cref="Font"/> built from <see cref="FontFamily.GenericSansSerif"/>; <c>setHorizontalAlignment(JLabel.RIGHT)</c> →
/// <see cref="Label.TextAlign"/>.</item>
/// <item><c>BorderLayout</c>/<c>GridLayout</c>/<c>FlowLayout</c> have no WinForms counterpart as objects:
/// <see cref="Control.Dock"/> replaces the three border layouts, the key grid becomes a
/// <see cref="TableLayoutPanel"/> (5 columns x 4 rows, filled in Java's row-major order) and the currency strip a
/// <see cref="FlowLayoutPanel"/>. The Java gap settings (<c>setHgap</c>/<c>setVgap</c> and the <c>Insets</c> button margin)
/// become control <see cref="Padding"/> and cell <see cref="Control.Margin"/> values. <c>pack()</c> →
/// <see cref="Form.PerformLayout"/>/an explicit <see cref="Form.ClientSize"/>.</item>
/// <item><c>ActionListener</c> → the port's listener shape <see cref="ActionPerformed"/>(<see cref="string"/>?,
/// <see cref="Control"/>?): a button's Swing action command is its text, so each button click forwards
/// <see cref="Control.Text"/>; <c>curTo.addActionListener(this)</c> → <see cref="ListControl.SelectedIndexChanged"/>.
/// </item>
/// <item><c>KeyListener</c>: Java registers the listener on the panel and on every button, and reads
/// <c>KeyEvent.getKeyChar()</c>. A WinForms <see cref="KeyEventArgs"/> has no character, so
/// <see cref="GetKeyChar"/> derives it from the key code (digits and the numeric keypad map 1:1, the arithmetic keys are
/// mapped explicitly, shift+5 is <c>%</c>) and the dialog's <see cref="Form.KeyPreview"/> routes every key to the single
/// <see cref="OnKeyDown"/> registration — Java's per-button registration would double-handle the same key here.
/// <c>e.consume()</c> → <see cref="KeyEventArgs.SuppressKeyPress"/>. Because only the keys the calculator acts on are
/// consumed, a space still activates a focused button (in Java the button consumed it before the listener saw it), and an
/// unhandled printable key is simply left to the focus chain instead of being beeped.</item>
/// <item><c>java.util.StringTokenizer(display, OPERANDS, true)</c> → the ported
/// <see cref="JavaStringTokenizer"/> with the same delimiter-returning mode; <c>String.indexOf</c> →
/// <see cref="string.IndexOf(string,StringComparison)"/>.</item>
/// <item><c>ADialog.beep()</c> is not a member of the ported <see cref="Compiere.Apps.ADialog"/>; the system beep is played
/// directly in <see cref="Beep"/>.</item>
/// <item><c>java.sql.Statement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string)"/>/
/// <see cref="System.Data.Common.DbDataReader"/> with the JDBC-coercion accessors of <see cref="JdbcRead"/>
/// (<c>getInt</c>/<c>getString</c>); <c>SQLException</c> → the ADO.NET provider exception (caught as
/// <see cref="Exception"/>).</item>
/// <item><c>Env.getContextAsInt(ctx, WindowNo, context)</c> has no counterpart on the ported <see cref="Env"/> (only the
/// global-context overload exists), so <see cref="GetContextAsInt"/> implements it locally with
/// <see cref="Env.GetContext(System.Collections.Generic.IDictionary{string,object},int,string)"/> and
/// <see cref="int.TryParse(string,out int)"/> — Java's own body.</item>
/// <item>Java's <c>m_format.format(m_number)</c> after a failed currency conversion would receive a <see langword="null"/>
/// <c>BigDecimal</c>; the port keeps the previous number when <see cref="MConversionRate.Convert(IDictionary{string,object},decimal?,int,int,int,int)"/>
/// returns <see langword="null"/> (no rate), which is the documented null-handling of that boundary.</item>
/// </list>
/// </remarks>
public sealed class Calculator : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 467225451773238663L;

    /// <summary>The operand characters (Java <c>OPERANDS</c>).</summary>
    private const string OPERANDS = "/*-+%";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(Calculator));

    /// <summary>The current number (Java <c>m_number</c>).</summary>
    private decimal m_number;

    /// <summary>What is displayed (Java <c>m_display</c>).</summary>
    private string m_display = "";

    /// <summary>The display type (Java <c>m_DisplayType</c>).</summary>
    private int m_DisplayType;

    /// <summary>The number format (Java <c>m_format</c>).</summary>
    private readonly DecimalFormat m_format;

    /// <summary>The window number used for the currency defaults (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>Whether the calculator was aborted (Java <c>m_abort</c>).</summary>
    private bool m_abort = true;

    /// <summary>Whether the currency list was loaded (Java <c>m_currencyOK</c>).</summary>
    private bool m_currencyOK;

    /// <summary>Whether an equals press disposes the dialog (Java <c>p_disposeOnEqual</c>; bug [1628773]).</summary>
    private bool p_disposeOnEqual = true;

    /// <summary>The decimal separator of the format (Java <c>m_decimal</c>).</summary>
    private char m_decimal = '.';

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The display panel (Java <c>displayPanel</c>).</summary>
    private readonly CPanel displayPanel = new();

    /// <summary>The key grid (Java <c>keyPanel</c> with <c>keyLayout</c>, a <c>GridLayout</c>).</summary>
    private readonly TableLayoutPanel keyPanel = new();

    /// <summary>The display label (Java <c>display</c>).</summary>
    private readonly CLabel display = new();

    /// <summary>The panel holding the currency strip and the key grid (Java <c>bordPanel</c>).</summary>
    private readonly CPanel bordPanel = new();

    /// <summary>The currency strip (Java <c>currencyPanel</c> with <c>currencyLayout</c>, a <c>FlowLayout</c>).</summary>
    private readonly FlowLayoutPanel currencyPanel = new();

    /// <summary>The conversion source currency (Java <c>curFrom</c>).</summary>
    private readonly CComboBox curFrom = new();

    /// <summary>The conversion target currency (Java <c>curTo</c>).</summary>
    private readonly CComboBox curTo = new();

    /// <summary>The "&gt;&gt;" label between the two currency combos (Java <c>curLabel</c>).</summary>
    private readonly CLabel curLabel = new();

    /// <summary>Button 7 (Java <c>b7</c>).</summary>
    private readonly CButton b7 = new();

    /// <summary>Button 8 (Java <c>b8</c>).</summary>
    private readonly CButton b8 = new();

    /// <summary>Button 9 (Java <c>b9</c>).</summary>
    private readonly CButton b9 = new();

    /// <summary>Button 4 (Java <c>b4</c>).</summary>
    private readonly CButton b4 = new();

    /// <summary>Button 5 (Java <c>b5</c>).</summary>
    private readonly CButton b5 = new();

    /// <summary>Button 6 (Java <c>b6</c>).</summary>
    private readonly CButton b6 = new();

    /// <summary>Button 1 (Java <c>b1</c>).</summary>
    private readonly CButton b1 = new();

    /// <summary>Button 2 (Java <c>b2</c>).</summary>
    private readonly CButton b2 = new();

    /// <summary>Button 3 (Java <c>b3</c>).</summary>
    private readonly CButton b3 = new();

    /// <summary>The currency toggle button (Java <c>bCur</c>).</summary>
    private readonly CButton bCur = new();

    /// <summary>Clear-last button (Java <c>bC</c>).</summary>
    private readonly CButton bC = new();

    /// <summary>Divide button (Java <c>bDiv</c>).</summary>
    private readonly CButton bDiv = new();

    /// <summary>Multiply button (Java <c>bM</c>).</summary>
    private readonly CButton bM = new();

    /// <summary>Minus button (Java <c>bMin</c>).</summary>
    private readonly CButton bMin = new();

    /// <summary>Percent button (Java <c>bProc</c>).</summary>
    private readonly CButton bProc = new();

    /// <summary>Clear-all button (Java <c>bAC</c>).</summary>
    private readonly CButton bAC = new();

    /// <summary>Equals button (Java <c>bResult</c>).</summary>
    private readonly CButton bResult = new();

    /// <summary>Decimal button (Java <c>bDec</c>).</summary>
    private readonly CButton bDec = new();

    /// <summary>Button 0 (Java <c>b0</c>).</summary>
    private readonly CButton b0 = new();

    /// <summary>Plus button (Java <c>bPlus</c>).</summary>
    private readonly CButton bPlus = new();

    /// <summary>Creates the calculator (Java <c>Calculator(Frame, String, int, DecimalFormat, BigDecimal)</c>).</summary>
    /// <param name="frame">the parent.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="displayType">the display type (numeric, or it falls back to <see cref="DisplayType.Number"/>).</param>
    /// <param name="format">the display format, or <see langword="null"/> for the display type's format.</param>
    /// <param name="number">the initial amount, or <see langword="null"/> for 0.</param>
    public Calculator(Form? frame, string? title, int displayType, DecimalFormat? format, decimal? number)
        : base(frame, title, true)
    {
        //	Java: setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE) — the ported CDialog disposes on close.

        //	Get WindowNo for Currency.
        m_WindowNo = Env.GetWindowNo(frame);
        //
        m_DisplayType = displayType;
        if (!DisplayType.IsNumeric(m_DisplayType))
        {
            m_DisplayType = DisplayType.Number;
        }

        //
        m_format = format ?? DisplayType.GetNumberFormat(m_DisplayType);
        //
        m_number = number ?? 0m;
        //
        try
        {
            JbInit();
            FinishSetup();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "Calculator" + ex);
        }
    }

    /// <summary>Abbreviated constructor for a number display (Java <c>Calculator(Frame)</c>).</summary>
    /// <param name="frame">the parent.</param>
    public Calculator(Form? frame)
        : this(frame, Msg.GetMsg(Env.GetCtx(), "Calculator"), DisplayType.Number, null, null)
    {
    }

    /// <summary>Abbreviated constructor with a start amount (Java <c>Calculator(Frame, BigDecimal)</c>).</summary>
    /// <param name="frame">the parent.</param>
    /// <param name="number">the initial amount.</param>
    public Calculator(Form? frame, decimal? number)
        : this(frame, Msg.GetMsg(Env.GetCtx(), "Calculator"), DisplayType.Number, null, number)
    {
    }

    /// <summary>Static init: builds the display, the key grid and the currency strip (Java <c>jbInit</c>).</summary>
    /// <exception cref="Exception">after the Java signature; the bodies only set properties and cannot fail.</exception>
    private void JbInit()
    {
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.SetBorder(BorderFactory.CreateEmptyBorder(2, 2, 2, 2));

        //	Java: mainPanel.addKeyListener(this) — the dialog's KeyPreview routes every key (see the class remarks).
        display.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        display.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        display.SetBorder(BorderFactory.CreateCompoundBorder(
            BorderFactory.CreateEmptyBorder(2, 0, 2, 1),
            BorderFactory.CreateLineBorder(AdempierePLAF.GetPrimary1())));
        display.Text = "0";
        display.TextAlign = ContentAlignment.MiddleRight;
        display.AutoSize = false;
        display.Dock = DockStyle.Fill;

        b7.Text = "7";
        b8.Text = "8";
        b9.Text = "9";
        b4.Text = "4";
        b5.Text = "5";
        b6.Text = "6";
        b1.Text = "1";
        b2.Text = "2";
        b3.Text = "3";
        bCur.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
        bCur.ToolTipText = Msg.GetMsg(Env.GetCtx(), "CurrencyConversion");
        bCur.Text = "$";
        bC.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Issue();
        bC.Text = "C";
        bDiv.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
        bDiv.Text = "/";
        bM.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
        bM.Text = "*";
        bMin.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
        bMin.Text = "-";
        bProc.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
        bProc.Text = "%";
        bAC.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Issue();
        bAC.Text = "AC";
        bResult.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_OK();
        bResult.Text = "=";
        bDec.Text = ".";
        b0.Text = "0";
        bPlus.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
        bPlus.Text = "+";

        //	Java's GridLayout(4 rows, 5 columns, hgap 3, vgap 3): the grid keeps the geometry, the cell gaps become the
        //	button margins.
        keyPanel.ColumnCount = 5;
        keyPanel.RowCount = 4;
        keyPanel.Dock = DockStyle.Fill;

        //	Java's add order (row-major): AC 7 8 9 * / C 4 5 6 / % 1 2 3 - / $ 0 . = +
        AddKey(bAC, 0, 0);
        AddKey(b7, 1, 0);
        AddKey(b8, 2, 0);
        AddKey(b9, 3, 0);
        AddKey(bM, 4, 0);
        AddKey(bC, 0, 1);
        AddKey(b4, 1, 1);
        AddKey(b5, 2, 1);
        AddKey(b6, 3, 1);
        AddKey(bDiv, 4, 1);
        AddKey(bProc, 0, 2);
        AddKey(b1, 1, 2);
        AddKey(b2, 2, 2);
        AddKey(b3, 3, 2);
        AddKey(bMin, 4, 2);
        AddKey(bCur, 0, 3);
        AddKey(b0, 1, 3);
        AddKey(bDec, 2, 3);
        AddKey(bResult, 3, 3);
        AddKey(bPlus, 4, 3);

        //	Currency strip (Java's FlowLayout(3, 2) right after the panel creation).
        currencyPanel.Dock = DockStyle.Top;
        currencyPanel.FlowDirection = FlowDirection.LeftToRight;
        currencyPanel.WrapContents = false;
        currencyPanel.AutoSize = true;
        currencyPanel.Padding = new Padding(3, 2, 3, 2);
        currencyPanel.Controls.Add(curFrom);
        currencyPanel.Controls.Add(curLabel);
        currencyPanel.Controls.Add(curTo);

        curLabel.Text = " >> ";
        curLabel.TextAlign = ContentAlignment.MiddleCenter;
        curLabel.AutoSize = false;
        curLabel.Width = 40;

        displayPanel.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        displayPanel.Dock = DockStyle.Top;
        displayPanel.Padding = new Padding(2);
        displayPanel.Height = display.Font.Height + 8;
        displayPanel.Controls.Add(display);

        bordPanel.Dock = DockStyle.Fill;
        bordPanel.Controls.Add(keyPanel);
        bordPanel.Controls.Add(currencyPanel);

        mainPanel.Controls.Add(bordPanel);
        mainPanel.Controls.Add(displayPanel);
        Controls.Add(mainPanel);
        ClientSize = new Size(250, 220);

        //	Java: mainPanel.addKeyListener(this) and b.addKeyListener(this) on every button. The dialog's KeyPreview routes
        //	every key to this single registration (see the class remarks).
        KeyDown += OnKeyDown;
    }

    /// <summary>Adds a key button to its grid cell (the Java <c>GridLayout</c> placement).</summary>
    /// <param name="button">the button.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private void AddKey(CButton button, int column, int row)
    {
        button.Dock = DockStyle.Fill;
        button.Margin = new Padding(3);
        keyPanel.Controls.Add(button, column, row);
    }

    /// <summary>Finishes the setup: button listeners, currency visibility and the start value (Java <c>finishSetup</c>).</summary>
    private void FinishSetup()
    {
        var insets = new Padding(2, 2, 2, 2);

        //	For all buttons
        foreach (Control control in keyPanel.Controls)
        {
            if (control is CButton button)
            {
                button.Padding = insets;        //	Java: b.setMargin(in)
                button.Click += OnButtonClick;
                //	Java: b.addKeyListener(this) — the dialog's KeyPreview covers every focused button (see remarks).
            }
        }

        //	Currency
        ToggleCurrency();

        //	Format setting
        m_decimal = GetDecimalSeparator();

        //	display start number
        if (m_number != 0.00m)
        {
            m_display = m_format.Format(m_number);
            display.Text = m_display;
        }
    }

    /// <summary>Handles a button click by feeding the button's text into the calculator (Java <c>actionPerformed</c>, button path).</summary>
    /// <param name="sender">the clicked button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnButtonClick(object? sender, EventArgs e)
    {
        _ = e;
        if (sender is CButton button)
        {
            ActionPerformed(button.Text, button);
        }
    }

    /// <summary>
    /// Handles a button or the target-currency combo (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the button's text (its Swing action command).</param>
    /// <param name="source">the control that raised the action.</param>
    /// <remarks>
    /// Java casts the two selected items to <c>KeyNamePair</c> without a null check; the port returns without converting
    /// when a combo has no pair selected (the null-safe counterpart of Java's <c>NullPointerException</c>/<c>ClassCastException</c>).
    /// </remarks>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        //	Handle Button input
        if (source is CButton)
        {
            if (!string.IsNullOrEmpty(actionCommand))
            {
                HandleInput(actionCommand[0]);
            }
        }
        //	Convert Amount
        else if (ReferenceEquals(source, curTo))
        {
            if (curFrom.SelectedItem is not KeyNamePair fromPair)
            {
                return;
            }

            var curFromID = fromPair.Key;
            if (curTo.SelectedItem is not KeyNamePair toPair)
            {
                return;
            }

            var curToID = toPair.Key;

            //	convert
            var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
            var adOrgId = Env.GetAD_Org_ID(Env.GetCtx());
            var converted = MConversionRate.Convert(Env.GetCtx(),
                Evaluate(), curFromID, curToID, adClientId, adOrgId);
            if (converted is not null)
            {
                m_number = converted.Value;
            }

            m_display = m_format.Format(m_number);
            display.Text = m_display;
            curFrom.SetSelectedItem(toPair);
        }
    }

    /// <summary>Handles one input character (Java <c>handleInput</c>).</summary>
    /// <param name="c">the input character.</param>
    public void HandleInput(char c)
    {
        switch (c)
        {
            //	Number		===============================
            case '0':
            case '1':
            case '2':
            case '3':
            case '4':
            case '5':
            case '6':
            case '7':
            case '8':
            case '9':
                m_display += c;
                break;

            //	Decimal		===============================
            case '.':
            case ',':
                m_display += m_decimal;
                break;

            //	Commands	===============================
            case '/':
            case '*':
            case '-':
            case '+':
            case '%':
                if (m_display.Length > 0)
                {
                    var last = m_display[^1];
                    if (OPERANDS.IndexOf(last) == -1)
                    {
                        m_display += c;
                    }
                    else
                    {
                        m_display = m_display[..^1] + c;
                    }
                }

                m_display = m_format.Format(Evaluate());
                if (c != '%')
                {
                    m_display += c;
                }

                break;

            //	Clear last char
            case 'C':
                if (m_display.Length > 0)
                {
                    m_display = m_display[..^1];
                }

                break;

            //	Clear all
            case 'A':
                m_display = "";
                break;

            //	Currency convert toggle
            case '$':
                m_display = m_format.Format(Evaluate());
                ToggleCurrency();
                break;

            //	fini
            case '=':
                m_display = m_format.Format(Evaluate());
                m_abort = false;
                if (IsDisposeOnEqual())
                {
                    //	teo_sarca, bug [1628773]
                    Dispose();
                }

                break;

            //	Error		===============================
            default:
                Beep();
                break;
        }

        if (m_display.Equals("", StringComparison.Ordinal))
        {
            m_display = "0";
        }

        //	Eliminate leading zeroes
        if (m_display.Length > 1 && m_display.StartsWith('0'))
        {
            if (m_display[1] != ',' && m_display[1] != '.')
            {
                m_display = m_display[1..];
            }
        }

        //	Display it
        display.Text = m_display;
    }

    /// <summary>
    /// Evaluates the display content and sets the number (Java <c>evaluate</c>): the first number, one optional operand,
    /// the optional second number, the trailing <c>%</c> operand, then the operation and the final rounding.
    /// </summary>
    /// <returns>the result.</returns>
    /// <remarks>
    /// Java's <c>DecimalFormat.parse</c> throws <c>ParseException</c>, which the Java method logs; the ported
    /// <see cref="DecimalFormat"/> does not parse, so a failed <see cref="decimal.TryParse(string,NumberStyles,IFormatProvider,out decimal)"/>
    /// is logged without an exception object (see the class remarks). A division by zero raises
    /// <see cref="DivideByZeroException"/> where Java raised <c>ArithmeticException</c> from <c>BigDecimal.divide</c>.
    /// </remarks>
    private decimal Evaluate()
    {
        //	nothing or zero
        if (m_display.Length == 0 || m_display.Equals("0", StringComparison.Ordinal))
        {
            m_number = 0m;
            return m_number;
        }

        var st = new JavaStringTokenizer(m_display, OPERANDS, true);

        //	first token
        var token = st.NextToken();

        //	do we have a negative number?
        if (token.Equals("-", StringComparison.Ordinal))
        {
            if (st.HasMoreTokens())
            {
                token += st.NextToken();
            }
            else
            {
                m_number = 0m;
                return m_number;
            }
        }

        //	First Number
        if (!TryParseNumber(token, out var firstNumber))
        {
            log.Log(LogLevel.Severe, "Calculator.evaluate - token: " + token);
            m_number = 0m;
            return m_number;
        }

        //	intermediate result
        m_number = firstNumber;

        //	only one number
        if (!st.HasMoreTokens())
        {
            return m_number;
        }

        //	now we should get an operand
        token = st.NextToken();
        if (!IsOperand(token))
        {
            log.Log(LogLevel.Severe, "Calculator.evaluate - Unknown token: " + token);
            return m_number;
        }

        //	get operand
        var op = token[0];
        var digits = m_format.MaximumFractionDigits;

        if (op == '%')
        {
            firstNumber = Round(firstNumber / 100m, digits);
            m_number = firstNumber;
        }

        //	no second number
        if (!st.HasMoreTokens())
        {
            return m_number;
        }

        token = st.NextToken();
        if (!TryParseNumber(token, out var secondNumber))
        {
            log.Log(LogLevel.Severe, "Calculator.evaluate - token: " + token);
            m_number = 0m;
            return m_number;
        }

        //	Check the next operand
        var op2 = '\0';
        if (st.HasMoreTokens())
        {
            token = st.NextToken();
            if (!IsOperand(token))
            {
                log.Log(LogLevel.Severe, "Calculator.evaluate - Unknown token: " + token);
                return m_number;
            }

            //	get operand
            op2 = token[0];
        }

        //	Percent operation
        if (op2 == '%')
        {
            secondNumber = Round(secondNumber / 100m, digits);
        }

        switch (op)
        {
            case '/':
                m_number = Round(firstNumber / secondNumber, digits);
                break;
            case '*':
                m_number = firstNumber * secondNumber;
                break;
            case '-':
                m_number = firstNumber - secondNumber;
                break;
            case '+':
                m_number = firstNumber + secondNumber;
                break;
            default:
                break;
        }

        return Round(m_number, digits);
    }

    /// <summary>
    /// Rounds to a number of fraction digits with half-up rounding, Java's
    /// <c>setScale(digits, RoundingMode.HALF_UP)</c>/<c>divide(..., HALF_UP)</c>.
    /// </summary>
    /// <param name="value">the value.</param>
    /// <param name="digits">the fraction digits.</param>
    /// <returns>the rounded value.</returns>
    private static decimal Round(decimal value, int digits)
        => Math.Round(value, Math.Clamp(digits, 0, 28), MidpointRounding.AwayFromZero);

    /// <summary>
    /// Parses a number in the format's culture (Java's <c>m_format.parse(token)</c>; the ported
    /// <see cref="DecimalFormat"/> only formats, so the parse uses the same culture with
    /// <see cref="NumberStyles.Number"/> — the substitution <c>VNumber</c> records as well).
    /// </summary>
    /// <param name="token">the token.</param>
    /// <param name="number">the parsed number, or 0.</param>
    /// <returns>whether the token parsed.</returns>
    private bool TryParseNumber(string? token, out decimal number)
    {
        number = 0m;
        return token is not null
               && decimal.TryParse(token, NumberStyles.Number, m_format.Culture, out number);
    }

    /// <summary>Whether a token is one of the operand characters (Java <c>OPERANDS.indexOf(token) != -1</c>).</summary>
    /// <param name="token">the token.</param>
    /// <returns>the flag.</returns>
    private static bool IsOperand(string token) => OPERANDS.IndexOf(token, StringComparison.Ordinal) != -1;

    /// <summary>Displays or hides the currency strip, loading it on first use (Java <c>toggleCurrency</c>).</summary>
    private void ToggleCurrency()
    {
        if (currencyPanel.Visible)
        {
            currencyPanel.Visible = false;
        }
        else
        {
            if (!m_currencyOK)
            {
                LoadCurrency();
            }

            currencyPanel.Visible = true;
        }

        PerformLayout();     //	Java: pack()
    }

    /// <summary>Loads the active currencies into both combos and selects the default (Java <c>loadCurrency</c>).</summary>
    private void LoadCurrency()
    {
        //	Get Default
        var cCurrencyId = GetContextAsInt(m_WindowNo, "C_Currency_ID");
        if (cCurrencyId == 0)
        {
            cCurrencyId = Env.GetContextAsInt(Env.GetCtx(), "$C_Currency_ID");
        }

        var sql = "SELECT C_Currency_ID, ISO_Code FROM C_Currency "
                  + "WHERE IsActive='Y' ORDER BY 2";
        KeyNamePair? defaultValue = null;
        try
        {
            using var stmt = DB.PrepareStatement(sql);
            using var rs = stmt.ExecuteReader();
            while (rs.Read())
            {
                var id = JdbcRead.GetInt(rs, "C_Currency_ID");
                var s = JdbcRead.GetString(rs, "ISO_Code");
                var p = new KeyNamePair(id, s);
                curFrom.AddElement(p);
                curTo.AddElement(p);

                //	Default
                if (id == cCurrencyId)
                {
                    defaultValue = p;
                }
            }
        }
        catch (Exception e)
        {
            //	Java: catch (SQLException e) { log.log(Level.SEVERE, "Calculator.loadCurrency", e); }
            log.Log(LogLevel.Severe, "Calculator.loadCurrency", e);
        }

        //	Set Defaults
        if (defaultValue is not null)
        {
            curFrom.SetSelectedItem(defaultValue);
            curTo.SetSelectedItem(defaultValue);
        }

        //	Set Listener
        curTo.SelectedIndexChanged += OnCurrencyToChanged;
        m_currencyOK = true;
    }

    /// <summary>Handles a change of the target currency by converting the current amount (Java's combo action).</summary>
    /// <param name="sender">the combo.</param>
    /// <param name="e">the event arguments.</param>
    private void OnCurrencyToChanged(object? sender, EventArgs e)
    {
        _ = sender;
        ActionPerformed(null, curTo);
    }

    /// <summary>The number, or <see langword="null"/> when the calculator was aborted (Java <c>getNumber</c>).</summary>
    /// <returns>the result.</returns>
    public decimal? GetNumber() => m_abort ? null : m_number;

    /// <summary>Whether an equals press disposes the dialog (Java <c>isDisposeOnEqual</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsDisposeOnEqual() => p_disposeOnEqual;

    /// <summary>Sets whether an equals press disposes the dialog (Java <c>setDisposeOnEqual</c>).</summary>
    /// <param name="b">the flag.</param>
    public void SetDisposeOnEqual(bool b) => p_disposeOnEqual = b;

    /// <summary>
    /// Handles the keys the calculator acts on (Java <c>keyPressed</c>, see the class remarks for the character derivation
    /// and the consume mapping). Java's sequence comment (pressed - typed(no KeyCode) - released) is kept.
    /// </summary>
    /// <param name="e">the key event.</param>
    public void KeyPressed(KeyEventArgs e)
    {
        var input = GetKeyChar(e);
        var code = e.KeyCode;

        e.SuppressKeyPress = true;       //	Java: e.consume()

        if (code == Keys.Delete)
        {
            input = 'A';
        }
        else if (code == Keys.Back)
        {
            input = 'C';
        }
        else if (code == Keys.Enter)
        {
            input = '=';
        }
        else if (code == Keys.ShiftKey)
        {
            //	ignore
            return;
        }
        //	abort
        else if (code == Keys.Cancel || code == Keys.Escape)
        {
            m_abort = true;
            Dispose();
            return;
        }

        HandleInput(input);
    }

    /// <summary>Key-typed listener — empty, as in Java (Java <c>keyTyped</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyTyped(KeyPressEventArgs e) => _ = e;

    /// <summary>Key-released listener — empty, as in Java (Java <c>keyReleased</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyReleased(KeyEventArgs e) => _ = e;

    /// <summary>
    /// Derives the Java <c>KeyEvent.getKeyChar()</c> character from the WinForms key code: digits and the numeric keypad
    /// map 1:1, the arithmetic keys are mapped explicitly, and shift+5 is the percent sign.
    /// </summary>
    /// <param name="e">the key event.</param>
    /// <returns>the character.</returns>
    private static char GetKeyChar(KeyEventArgs e)
    {
        var code = (int)e.KeyCode;
        if (e.KeyCode == Keys.D5 && e.Shift)
        {
            return '%';
        }

        if (code >= (int)Keys.D0 && code <= (int)Keys.D9)
        {
            return (char)('0' + (code - (int)Keys.D0));
        }

        if (code >= (int)Keys.NumPad0 && code <= (int)Keys.NumPad9)
        {
            return (char)('0' + (code - (int)Keys.NumPad0));
        }

        return e.KeyCode switch
        {
            Keys.Oemplus or Keys.Add => '+',
            Keys.OemMinus or Keys.Subtract => '-',
            Keys.Multiply => '*',
            Keys.Divide => '/',
            Keys.OemPeriod or Keys.Decimal => '.',
            Keys.Oemcomma => ',',
            _ => (char)code,
        };
    }

    /// <summary>
    /// Whether a key is one the calculator handles (its <see cref="KeyPressed"/> mapping covers it). Keys outside this set
    /// keep their normal focus-chain behaviour, so a space still activates a focused button (see the class remarks).
    /// </summary>
    /// <param name="e">the key event.</param>
    /// <returns>the flag.</returns>
    private static bool IsCalculatorKey(KeyEventArgs e)
    {
        var code = (int)e.KeyCode;
        switch (e.KeyCode)
        {
            case Keys.Delete:
            case Keys.Back:
            case Keys.Enter:
            case Keys.ShiftKey:
            case Keys.Cancel:
            case Keys.Escape:
            case Keys.Oemplus:
            case Keys.Add:
            case Keys.OemMinus:
            case Keys.Subtract:
            case Keys.Multiply:
            case Keys.Divide:
            case Keys.OemPeriod:
            case Keys.Decimal:
            case Keys.Oemcomma:
                return true;
        }

        return (code >= (int)Keys.D0 && code <= (int)Keys.D9)
               || (code >= (int)Keys.NumPad0 && code <= (int)Keys.NumPad9);
    }

    /// <summary>Plays the system beep (Java <c>ADialog.beep()</c>, which the ported dialog helper does not provide).</summary>
    private static void Beep() => SystemSounds.Beep.Play();

    /// <summary>
    /// Returns the format's decimal separator (Java
    /// <c>m_format.getDecimalFormatSymbols().getDecimalSeparator()</c>).
    /// </summary>
    /// <returns>the decimal separator, or <c>'.'</c> when the culture defines none.</returns>
    private char GetDecimalSeparator()
    {
        var separator = m_format.Culture.NumberFormat.NumberDecimalSeparator;
        return separator.Length > 0 ? separator[0] : '.';
    }

    /// <summary>
    /// Returns a window-scoped context value as an integer (Java <c>Env.getContextAsInt(ctx, WindowNo, context)</c>),
    /// implemented locally because the ported <see cref="Env"/> only has the global-context overload.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or 0 when unset or unparsable.</returns>
    private static int GetContextAsInt(int windowNo, string? context)
    {
        var s = Env.GetContext(Env.GetCtx(), windowNo, context);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, CultureInfo.InvariantCulture);
        }
        catch (FormatException ex)
        {
            log.Log(LogLevel.Severe, "(" + context + ") = " + s, ex);
            return 0;
        }
    }

    /// <summary>Forwards a calculator key to <see cref="KeyPressed"/> (Java's <c>KeyListener</c> registration).</summary>
    /// <param name="sender">the dialog.</param>
    /// <param name="e">the key event.</param>
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (IsCalculatorKey(e))
        {
            KeyPressed(e);
        }
    }
}
