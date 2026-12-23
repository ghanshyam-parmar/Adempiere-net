using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Compiere.Util;

namespace Compiere.Impexp;

/// <summary>
/// Parser for OFX bank statements.
/// Port of <c>org.compiere.impexp.OFXBankStatementHandler</c> (839 Java lines).
/// </summary>
/// <remarks>
/// This class is a parser for OFX bank statements. OFX versions from 102 to 202 and MS-Money OFC message sets are
/// supported. Only fully XML compliant OFX data is parsed; files that are not XML compliant, e.g. OFX versions older
/// than 200, are preprocessed by <see cref="OFX1ToXML"/> before parsing. The class is extended by a class that obtains
/// the data to be parsed, for example from a file or using HTTP.
/// <para>Java extends the SAX <c>DefaultHandler</c> and is driven by <c>startElement</c>/<c>characters</c>/
/// <c>endElement</c> callbacks. The port replaces SAX with <see cref="System.Xml.Linq.XDocument"/>: <see cref="LoadLines"/>
/// loads the document and <see cref="ProcessNode"/> walks it in the same document order (start element, children, end
/// element), so the field assignments happen in exactly the Java order. The SAX-only members are omitted and noted
/// below.</para>
/// <para>Type substitutions:</para>
/// <list type="bullet">
/// <item><c>java.io.BufferedReader</c>/<c>InputStream</c> → <see cref="TextReader"/>; a <c>Stream</c> is read once and
/// buffered, which replaces the Java <c>mark(HEADER_SIZE + 100)</c>/<c>reset()</c> pair of <see cref="AttachInput"/>.</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>java.math.BigDecimal</c> → <c>decimal?</c>;
/// <c>StringBuffer m_valueBuffer</c> → not needed, the text of an element is supplied by
/// <see cref="XElement.Value"/>.</item>
/// <item><c>java.text.SimpleDateFormat("yyyyMMdd")</c> → <see cref="SimpleDateFormat"/>; <c>ParseException</c> →
/// <see cref="FormatException"/> (Java's checked exception has no C# counterpart); <c>SAXException</c> →
/// <see cref="XmlException"/>.</item>
/// <item><c>Env.ZERO</c> (a <c>BigDecimal</c>; <c>Env.ZERO</c> is not part of the ported <c>Env</c>) → the literal
/// <c>0m</c> in <see cref="GetInterestAmt"/>.</item>
/// </list>
/// <para>Deviations / omitted members:</para>
/// <list type="bullet">
/// <item><c>SAXParser m_parser</c> and the <c>SAXParserFactory</c> setup of <c>init</c> are omitted: parsing no longer
/// goes through SAX. Consequently the two Java failure branches of <c>init</c> ("Unable to configure SAX parser" /
/// "Unable to initialize SAX parser") cannot occur and are omitted.</item>
/// <item><c>startElement(String uri, String localName, String qName, Attributes attributes)</c>,
/// <c>characters(char[], int, int)</c> and <c>endElement(String uri, String localName, String qName)</c> become the
/// private <see cref="StartElement"/>/<see cref="EndElement"/>(string, string) helpers called by
/// <see cref="ProcessNode"/>; the unused SAX arguments (uri, localName, attributes) are dropped and
/// <see cref="Characters"/> is dropped along with the buffer it fed.</item>
/// <item>The unreachable validation block of <c>startElement</c> (<c>boolean validOFX = true; if (!validOFX) ...</c>) is
/// omitted; it could never execute in Java either.</item>
/// <item>The controller field is typed <see cref="IBankStatementLoaderController"/> instead of the unported
/// <c>org.compiere.model.MBankStatementLoader</c>; see <see cref="BankStatementLoaderInterface"/>.</item>
/// <item><c>getStmtAmt</c>/<c>getTrxAmt</c>/<c>getChargeAmt</c> are nullable because the Java fields start as
/// <c>null</c> and are only assigned when the corresponding OFX tag is seen. The getters use <c>!</c> on
/// <see cref="m_line"/> because Java dereferences it unconditionally and therefore throws
/// <c>NullPointerException</c> when no <c>STMTTRN</c> was seen.</item>
/// <item>The public <c>XML_*</c> tag constants are the complete Java tag table. They are public API (the concrete
/// loader classes and subclasses use them), so they are all kept even though this class only compares a subset.</item>
/// </list>
/// </remarks>
public abstract class OFXBankStatementHandler
{
    /// <summary>Reference to the bank statement loader controller (Java <c>MBankStatementLoader</c>).</summary>
    protected IBankStatementLoaderController? m_controller;

    /// <summary>Error message (translatable).</summary>
    protected string m_errorMessage = "";

    /// <summary>Error description (not translatable).</summary>
    protected string m_errorDescription = "";

    /// <summary>Reader over the OFX input (Java's <c>BufferedReader</c>).</summary>
    protected TextReader? m_reader;

    /// <summary>Whether the import succeeded.</summary>
    protected bool m_success;

    /// <summary>Current statement line.</summary>
    protected StatementLine? m_line;

    /// <summary>Routing number (or SWIFT code) for this set of statement lines.</summary>
    protected string m_routingNo = "0";

    /// <summary>Bank account number for this set of statement lines.</summary>
    protected string? m_bankAccountNo;

    /// <summary>Default currency for this set of statement lines.</summary>
    protected string? m_currency;

    /// <summary>Number of header lines inspected to detect OFX1 (Java field, not a constant).</summary>
    protected int HEADER_SIZE = 20;

    /// <summary>Test mode: do not call the controller.</summary>
    protected bool m_test;

    /// <summary>Last date for this set of statement lines (OFX <c>DTEND</c>).</summary>
    protected DateTime? m_dateLastRun;

    /// <summary>Statement date (OFX <c>DTASOF</c>).</summary>
    protected DateTime? m_statementDate;

    /// <summary>XML OFX Tag.</summary>
    public const string XML_OFX_TAG = "OFX";

    /// <summary>XML SIGNONMSGSRSV2 Tag.</summary>
    public const string XML_SIGNONMSGSRSV2_TAG = "SIGNONMSGSRSV2";

    /// <summary>XML SIGNONMSGSRSV1 Tag.</summary>
    public const string XML_SIGNONMSGSRSV1_TAG = "SIGNONMSGSRSV1";

    /// <summary>Record-response aggregate.</summary>
    public const string XML_SONRS_TAG = "SONRS";

    /// <summary>Date and time of the server response.</summary>
    public const string XML_DTSERVER_TAG = "DTSERVER";

    /// <summary>Use USERKEY instead of USERID and USEPASS.</summary>
    public const string XML_USERKEY_TAG = "USERKEY";

    /// <summary>Date and time that USERKEY expires.</summary>
    public const string XML_TSKEYEXPIRE_TAG = "TSKEYEXPIRE";

    /// <summary>Language.</summary>
    public const string XML_LANGUAGE_TAG = "LANGUAGE";

    /// <summary>Date and time of last update to profile information.</summary>
    public const string XML_DTPROFUP_TAG = "DTPROFUP";

    /// <summary>Status aggregate.</summary>
    public const string XML_STATUS_TAG = "STATUS";

    /// <summary>Statement-response aggregate.</summary>
    public const string XML_STMTRS_TAG = "STMTRS";

    /// <summary>XML CURDEF Tag.</summary>
    public const string XML_CURDEF_TAG = "CURDEF";

    /// <summary>Account-from aggregate.</summary>
    public const string XML_BANKACCTFROM_TAG = "BANKACCTFROM";

    /// <summary>Bank identifier.</summary>
    public const string XML_BANKID_TAG = "BANKID";

    /// <summary>Branch identifier.</summary>
    public const string XML_BRANCHID_TAG = "BRANCHID";

    /// <summary>XML ACCTID Tag.</summary>
    public const string XML_ACCTID_TAG = "ACCTID";

    /// <summary>Type of account.</summary>
    public const string XML_ACCTTYPE_TAG = "ACCTTYPE";

    /// <summary>Type of account (second form).</summary>
    public const string XML_ACCTTYPE2_TAG = "ACCTTYPE2";

    /// <summary>Checksum.</summary>
    public const string XML_ACCTKEY_TAG = "ACCTKEY";

    /// <summary>XML BANKTRANLIST Tag.</summary>
    public const string XML_BANKTRANLIST_TAG = "BANKTRANLIST";

    /// <summary>XML DTSTART Tag.</summary>
    public const string XML_DTSTART_TAG = "DTSTART";

    /// <summary>XML DTEND Tag.</summary>
    public const string XML_DTEND_TAG = "DTEND";

    /// <summary>XML STMTTRN Tag.</summary>
    public const string XML_STMTTRN_TAG = "STMTTRN";

    /// <summary>XML TRNTYPE Tag.</summary>
    public const string XML_TRNTYPE_TAG = "TRNTYPE";

    /// <summary>XML TRNAMT Tag.</summary>
    public const string XML_TRNAMT_TAG = "TRNAMT";

    /// <summary>Transaction date.</summary>
    public const string XML_DTPOSTED_TAG = "DTPOSTED";

    /// <summary>Effective date.</summary>
    public const string XML_DTAVAIL_TAG = "DTAVAIL";

    /// <summary>XML FITID Tag.</summary>
    public const string XML_FITID_TAG = "FITID";

    /// <summary>XML CHECKNUM Tag.</summary>
    public const string XML_CHECKNUM_TAG = "CHECKNUM";

    /// <summary>XML CHKNUM Tag (MS-Money OFC).</summary>
    public const string XML_CHKNUM_TAG = "CHKNUM";

    /// <summary>XML REFNUM Tag.</summary>
    public const string XML_REFNUM_TAG = "REFNUM";

    /// <summary>Transaction Memo.</summary>
    public const string XML_MEMO_TAG = "MEMO";

    /// <summary>XML NAME Tag.</summary>
    public const string XML_NAME_TAG = "NAME";

    /// <summary>XML PAYEEID Tag.</summary>
    public const string XML_PAYEEID_TAG = "PAYEEID";

    /// <summary>XML PAYEE Tag.</summary>
    public const string XML_PAYEE_TAG = "PAYEE";

    /// <summary>XML LEDGERBAL Tag.</summary>
    public const string XML_LEDGERBAL_TAG = "LEDGERBAL";

    /// <summary>XML BALAMT Tag.</summary>
    public const string XML_BALAMT_TAG = "BALAMT";

    /// <summary>XML DTASOF Tag.</summary>
    public const string XML_DTASOF_TAG = "DTASOF";

    /// <summary>XML AVAILBAL Tag.</summary>
    public const string XML_AVAILBAL_TAG = "AVAILBAL";

    /// <summary>XML MKTGINFO Tag.</summary>
    public const string XML_MKTGINFO_TAG = "MKTGINFO";

    /// <summary>
    /// Initialize the loader.
    /// </summary>
    /// <param name="controller">Reference to the controller (Java's <c>MBankStatementLoader</c>).</param>
    /// <returns>Initialized successfully.</returns>
    /// <remarks>
    /// The Java body creates a <c>SAXParserFactory</c>/<c>SAXParser</c>; the port parses with <see cref="XDocument"/>,
    /// so nothing can fail here and the Java parser-configuration error branches are omitted.
    /// </remarks>
    protected bool Init(IBankStatementLoaderController? controller)
    {
        var result = false;
        if (controller is null)
        {
            m_errorMessage = "ErrorInitializingParser";
            m_errorDescription = "ImportController is a null reference";
            return result;
        }

        m_controller = controller;
        result = true;
        return result;
    }	//	Init

    /// <summary>
    /// Attach OFX input source, detect whether we are dealing with OFX1 (SGML) or OFX2 (XML). In case of OFX1, process
    /// the data to create valid XML.
    /// </summary>
    /// <param name="stream">Input stream (Java's <c>InputStream is</c>; "<c>is</c>" is a C# keyword).</param>
    /// <returns><see langword="true"/> if input is valid OFX data.</returns>
    /// <remarks>
    /// Java reads at most <see cref="HEADER_SIZE"/> lines after <c>mark(HEADER_SIZE + 100)</c> and then calls
    /// <c>reset()</c>. The port reads the whole input once (OFX files are small) and re-reads the buffered text from
    /// the beginning, which is what <c>reset()</c> accomplishes; the <see cref="StreamReader"/> is disposed (and the
    /// caller's stream closed) after buffering, whereas Java hands the still-open reader to the SAX parser in the XML
    /// case. The buffered text is then handed to <see cref="OFX1ToXML"/> when the input is SGML, exactly like the Java
    /// <c>new InputStreamReader(new OFX1ToXML(reader))</c>.
    /// </remarks>
    protected bool AttachInput(Stream stream)
    {
        var isOfx1 = true;
        var result = false;

        try
        {
            using var reader = new StreamReader(stream);
            var content = reader.ReadToEnd();

            var header = "";
            using (var headerReader = new StringReader(content))
            {
                for (var i = 0; i < HEADER_SIZE; i++)
                {
                    header += headerReader.ReadLine() ?? "";
                }
            }

            if (header.Contains("<?OFX", StringComparison.Ordinal)
                || header.Contains("<?ofx", StringComparison.Ordinal))
            {
                isOfx1 = false;
            }
            else if (header.Contains("<?XML", StringComparison.Ordinal)
                || header.Contains("<?xml", StringComparison.Ordinal))
            {
                isOfx1 = false;
                //	detect specific OFX version
            }
            else
            {
                isOfx1 = true;
                //	detect specific OFX version
            }

            //	reader.reset()
            m_reader = new StringReader(content);

            if (isOfx1)
            {
                m_reader = new OFX1ToXML(m_reader);
            }

            result = true;
        }
        catch (IOException e)
        {
            m_errorMessage = "ErrorReadingData";
            m_errorDescription = e.Message;
            return result;
        }

        return result;
    }	//	AttachInput

    /// <summary>
    /// Verify the validity of the OFX data.
    /// </summary>
    /// <returns><see langword="true"/> if input is valid OFX data.</returns>
    /// <remarks>The Java body is entirely commented out and returns <see langword="true"/>; kept as-is.</remarks>
    public bool IsValid()
    {
        var result = true;
        /*
        try
        {
            if (loadLines())
            {
                result = true;
                test = false;
            }
            m_reader.reset();
        }
        catch(IOException e)
        {
            m_errorMessage = "ErrorReadingData";
            m_errorDescription = e.getMessage();
        }
        */
        return result;
    }	//	IsValid

    /// <summary>
    /// Check whether the import was successful.
    /// </summary>
    /// <returns><see langword="true"/> if all statement lines have been imported successfully.</returns>
    /// <remarks>
    /// Currently there are no checks after the statement lines are read. Once all lines are read correctly a
    /// successful import is assumed (Java comment kept).
    /// </remarks>
    public bool ImportSuccessfull() => m_success;	//	ImportSuccessfull

    /// <summary>
    /// Read statement lines from the attached reader.
    /// </summary>
    /// <returns>Load success.</returns>
    public bool LoadLines()
    {
        var result = false;
        try
        {
            var document = XDocument.Load(m_reader!);
            var root = document.Root;
            if (root is not null)
            {
                ProcessNode(root);
            }

            result = true;
            m_success = true;
        }
        catch (XmlException e)
        {
            m_errorMessage = "ErrorParsingData";
            m_errorDescription = e.Message;
        }
        catch (IOException e)
        {
            m_errorMessage = "ErrorReadingData";
            m_errorDescription = e.Message;
        }

        return result;
    }	//	LoadLines

    /// <summary>
    /// Method getDateLastRun.
    /// </summary>
    /// <returns>Date last run.</returns>
    public DateTime? GetDateLastRun() => m_dateLastRun;

    /// <summary>
    /// Method getRoutingNo.
    /// </summary>
    /// <returns>Routing number.</returns>
    public string? GetRoutingNo() => m_line!.routingNo;

    /// <summary>
    /// Method getBankAccountNo.
    /// </summary>
    /// <returns>Bank account number.</returns>
    public string? GetBankAccountNo() => m_line!.bankAccountNo;

    /// <summary>
    /// Method getStatementReference.
    /// </summary>
    /// <returns>Statement reference.</returns>
    public string? GetStatementReference() => m_line!.statementReference;

    /// <summary>
    /// Method getStatementDate.
    /// </summary>
    /// <returns>Statement date.</returns>
    public DateTime? GetStatementDate() => m_statementDate;

    /// <summary>
    /// Method getReference.
    /// </summary>
    /// <returns>Reference.</returns>
    public string? GetReference() => m_line!.reference;

    /// <summary>
    /// Method getStatementLineDate.
    /// </summary>
    /// <returns>Statement line date.</returns>
    public DateTime? GetStatementLineDate() => m_line!.statementLineDate;

    /// <summary>
    /// Method getValutaDate.
    /// </summary>
    /// <returns>Effective date.</returns>
    public DateTime? GetValutaDate() => m_line!.valutaDate;

    /// <summary>
    /// Method getTrxType.
    /// </summary>
    /// <returns>Transaction type.</returns>
    public string? GetTrxType() => m_line!.trxType;

    /// <summary>
    /// Method getIsReversal.
    /// </summary>
    /// <returns>Whether this is a reversal.</returns>
    public bool GetIsReversal() => m_line!.isReversal;

    /// <summary>
    /// Method getCurrency.
    /// </summary>
    /// <returns>Currency.</returns>
    public string? GetCurrency() => m_line!.currency;

    /// <summary>
    /// Method getStmtAmt.
    /// </summary>
    /// <returns>Statement line amount.</returns>
    public decimal? GetStmtAmt() => m_line!.stmtAmt;

    /// <summary>
    /// Method getTrxAmt.
    /// </summary>
    /// <returns>Transaction amount.</returns>
    /// <remarks>Assume total amount = transaction amount; TODO: detect interest and charge amount (Java comment).</remarks>
    public decimal? GetTrxAmt()
    {
        /* assume total amount = transaction amount
         * todo: detect interest & charge amount
         */
        return m_line!.stmtAmt;
    }

    /// <summary>
    /// Method getInterestAmt.
    /// </summary>
    /// <returns>Interest amount.</returns>
    /// <remarks>Java returns <c>Env.ZERO</c>; <c>Env.ZERO</c> is not part of the ported <c>Env</c>, so the literal
    /// <c>0m</c> is returned.</remarks>
    public decimal? GetInterestAmt() => 0m;

    /// <summary>
    /// Method getMemo.
    /// </summary>
    /// <returns>Memo.</returns>
    public string? GetMemo() => m_line!.memo;

    /// <summary>
    /// Method getChargeName.
    /// </summary>
    /// <returns>Charge name.</returns>
    public string? GetChargeName() => m_line!.chargeName;

    /// <summary>
    /// Method getChargeAmt.
    /// </summary>
    /// <returns>Charge amount.</returns>
    public decimal? GetChargeAmt() => m_line!.chargeAmt;

    /// <summary>
    /// Method getTrxID.
    /// </summary>
    /// <returns>Transaction ID.</returns>
    public string? GetTrxID() => m_line!.trxID;

    /// <summary>
    /// Method getPayeeAccountNo.
    /// </summary>
    /// <returns>Payee account number.</returns>
    public string? GetPayeeAccountNo() => m_line!.payeeAccountNo;

    /// <summary>
    /// Method getPayeeName.
    /// </summary>
    /// <returns>Payee name.</returns>
    public string? GetPayeeName() => m_line!.payeeName;

    /// <summary>
    /// Method getCheckNo.
    /// </summary>
    /// <returns>Check number.</returns>
    public string? GetCheckNo() => m_line!.checkNo;

    /// <summary>
    /// Get Payee Description.
    /// </summary>
    /// <returns>Payee description (Java returns the memo).</returns>
    public string? GetPayeeDescription() => m_line!.memo;

    /// <summary>
    /// New XML element detected; starts a statement line for an <c>STMTTRN</c> element.
    /// </summary>
    /// <param name="qName">Qualified element name (Java SAX <c>qName</c>).</param>
    private void StartElement(string qName)
    {
        if (qName == XML_STMTTRN_TAG)
        {
            m_line = new StatementLine(m_routingNo, m_bankAccountNo, m_currency);
        }
    }	//	StartElement

    /// <summary>
    /// Element end detected; assigns the element text to the matching OFX field and saves a completed statement line.
    /// </summary>
    /// <param name="qName">Qualified element name (Java SAX <c>qName</c>).</param>
    /// <param name="value">Element text (Java's accumulated <c>m_valueBuffer</c>).</param>
    private void EndElement(string qName, string value)
    {
        var xmlTag = qName;
        try
        {
            //	Read statement level data

            /*
             * Default currency for this set of statement lines
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>
             */
            if (xmlTag == XML_CURDEF_TAG)
            {
                m_currency = value;
            }

            /* Routing Number (or SWIFT Code) for this set of statement lines
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKACCTFROM>
             */
            else if (xmlTag == XML_BANKID_TAG)
            {
                m_routingNo = value;
            }

            /*
             * Bank Account Number for this set of bank statement lines
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKACCTFROM>
             */
            else if (xmlTag == XML_ACCTID_TAG)
            {
                m_bankAccountNo = value;
            }

            /*
             * Last date for this set of statement lines
             * This is the date that should be specified as the <DTSTART> for the next batch of statement lines, in
             * order not to miss any transactions.
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST>
             */
            else if (xmlTag == XML_DTEND_TAG)
            {
                m_dateLastRun = ParseOfxDate(value);
            }

            /*
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<AVAILBAL>
             */
            else if (xmlTag == XML_DTASOF_TAG)
            {
                m_statementDate = ParseOfxDate(value);
            }

            //	Read statement line level data

            /*
             * Transaction type, e.g. DEBIT, CREDIT, SRVCHG
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST><STMTTRN>
             */
            else if (xmlTag == XML_TRNTYPE_TAG)
            {
                m_line!.trxType = value;
            }

            /*
             * Statement line date
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST><STMTTRN>
             */
            else if (xmlTag == XML_DTPOSTED_TAG)
            {
                m_line!.statementLineDate = ParseOfxDate(value);
            }

            /*
             * Valuta date
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST><STMTTRN>
             */
            else if (xmlTag == XML_DTAVAIL_TAG)
            {
                m_line!.valutaDate = ParseOfxDate(value);
            }

            /*
             * Total statement line amount
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST><STMTTRN>
             */
            else if (xmlTag == XML_TRNAMT_TAG)
            {
                m_line!.stmtAmt = decimal.Parse(
                    value,
                    NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                    CultureInfo.InvariantCulture);
            }

            /*
             * Transaction Identification
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST><STMTTRN>
             */
            else if (xmlTag == XML_FITID_TAG)
            {
                m_line!.trxID = value;
            }

            /*
             * Check number for check transactions
             * CHECKNUM for generic OFX, CHKNUM for MS-Money OFC
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST><STMTTRN>
             */
            else if (xmlTag == XML_CHECKNUM_TAG || xmlTag == XML_CHKNUM_TAG)
            {
                m_line!.checkNo = value;
            }

            /*
             * Statement line reference
             * Additional transaction reference information
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST><STMTTRN>
             */
            else if (xmlTag == XML_REFNUM_TAG)
            {
                m_line!.reference = value;
            }

            /*
             * Transaction memo
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST><STMTTRN>
             */
            else if (xmlTag == XML_MEMO_TAG)
            {
                m_line!.memo = value;
            }

            /*
             * Payee Name
             * <OFX>-<BANKMSGSRSV2>-<STMTTRNRS>-<STMTRS>-<BANKTRANLIST><STMTTRN>
             */
            else if (xmlTag == XML_NAME_TAG)
            {
                m_line!.payeeName = value;
            }
        }
        catch (Exception e)
        {
            m_errorDescription = "Invalid data: " + value + " <-> " + e.Message;
            throw new XmlException("Invalid data: " + value);
        }

        if (qName == XML_STMTTRN_TAG)
        {
            if (!m_test)
            {
                var controller = m_controller!;
                if (!controller.SaveLine())
                {
                    m_errorMessage = controller.GetErrorMessage() ?? "";
                    m_errorDescription = controller.GetErrorDescription() ?? "";
                    throw new XmlException(m_errorMessage);
                }
            }
        }
    }	//	EndElement

    /// <summary>
    /// Walk a parsed OFX element like the SAX callbacks did: start element, children, end element.
    /// </summary>
    /// <param name="element">Element to process.</param>
    private void ProcessNode(XElement element)
    {
        StartElement(element.Name.LocalName);

        var hasElements = false;
        foreach (var child in element.Elements())
        {
            hasElements = true;
            ProcessNode(child);
        }

        //	SAX's characters() only sees the text directly inside the element; OFX elements with children carry no such
        //	text, and their end tags match no OFX field, so an empty string preserves the Java behaviour.
        EndElement(element.Name.LocalName, hasElements ? "" : element.Value);
    }	//	ProcessNode

    /// <summary>
    /// Method parseOfxDate.
    /// </summary>
    /// <param name="value">String.</param>
    /// <returns>Date, or <see langword="null"/> for an empty value.</returns>
    /// <remarks>Java's <c>ParseException</c> becomes <see cref="FormatException"/>; the Java
    /// <c>SimpleDateFormat.setLenient(false)</c> contract is the port's default parsing behaviour.</remarks>
    private static DateTime? ParseOfxDate(string? value)
    {
        try
        {
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                return null;
            }

            //	Validate length
            if (value!.Length > 8)
            {
                value = value!.Substring(0, 8);
            }

            var sdf = new SimpleDateFormat("yyyyMMdd");
            return sdf.Parse(value!);
        }
        catch (Exception)
        {
            throw new FormatException("Error parsing date: " + value);
        }
    }   //	ParseOfxDate

    /// <summary>
    /// Method getLastErrorMessage.
    /// </summary>
    /// <returns>Last error message.</returns>
    public string GetLastErrorMessage() => m_errorMessage;

    /// <summary>
    /// Method getLastErrorDescription.
    /// </summary>
    /// <returns>Last error description.</returns>
    public string GetLastErrorDescription() => m_errorDescription;

    /// <summary>
    /// Statement line data.
    /// </summary>
    /// <remarks>
    /// Java declares this as a non-static inner class with <c>protected</c> fields. It is a nested class here (the
    /// constructor receives everything it needs) and the fields are <c>internal</c>, which keeps the same
    /// package-level access the Java fields have without tripping the "protected member in sealed type" compiler
    /// warning. The Java field <c>statementReference</c> is never assigned by this class either.
    /// </remarks>
    protected sealed class StatementLine
    {
        internal string? routingNo = null;
        internal string? bankAccountNo = null;
        internal string? statementReference = null;

        internal DateTime? statementLineDate = null;
        internal string? reference = null;
        internal DateTime? valutaDate;
        internal string? trxType = null;
        internal bool isReversal = false;
        internal string? currency = null;
        internal decimal? stmtAmt = null;
        internal string? memo = null;
        internal string? chargeName = null;
        internal decimal? chargeAmt = null;
        internal string? payeeAccountNo = null;
        internal string? payeeName = null;
        internal string? trxID = null;
        internal string? checkNo = null;

        /// <summary>
        /// Initializes a new instance of the <see cref="StatementLine"/> class.
        /// </summary>
        /// <param name="routingNo">Routing number.</param>
        /// <param name="bankAccountNo">Bank account number.</param>
        /// <param name="currency">Currency.</param>
        public StatementLine(string? routingNo, string? bankAccountNo, string? currency)
        {
            this.bankAccountNo = bankAccountNo;
            this.routingNo = routingNo;
            this.currency = currency;
        }
    }
}
