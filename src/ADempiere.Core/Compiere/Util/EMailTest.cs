namespace Compiere.Util;

/// <summary>
/// The class <c>EMailTest</c> contains tests for the class <c>EMail</c>.
/// Port of <c>org.compiere.util.EMailTest</c> (145 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class has no live members: the whole test body is commented out in the Java source (lines 35-143). The port
/// keeps the class shell and reproduces the commented test bodies verbatim, so the file stays a line-for-line port and
/// the original JUnit style cases remain visible for a future mail test harness.
/// </para>
/// <para>
/// Original authors: Jorg Janke, Yamel Senih (FR [ 402 ] Mail setup is hardcoded, FR [ 1308 ] Unable To send test mail).
/// </para>
/// </remarks>
public class EMailTest
{
    //  TODO - mock these so the tests will function without a specific email service
    //
    //	/**
    //	 * Construct new test instance
    //	 *
    //	 * @param name the test name
    //	 */
    //	public EMailTest(String name)
    //	{
    //	}
    //
    //	String host = 	"smtp.gmail.com";
    //	String usr = 	"ysenih@erpconsultoresyasociados.com";
    //	String pwd = 	"CorvetteZR2";
    //	//
    //	String from = 	"ysenih@erpconsultoresyasociados.com";
    //	//
    //	String to = 	"ysenih@erpconsultoresyasociados.com";
    //	String to2 = 	"ysenih@erpconsultoresyasociados.com";
    //	String to3 = 	"ysenih@erpconsultoresyasociados.com";
    //
    //	/**
    //	 * Perform pre-test initialization
    //	 * @throws Exception
    //	 * @see TestCase#setUp()
    //	 */
    //	protected void setUp() throws Exception
    //	{
    //		super.setUp();
    //		org.compiere.Adempiere.startup (true);
    //	}	//	setup
    //
    //	/**
    //	 *	Test sending to internal
    //	 *
    //	public void testInternal()
    //	{
    //		EMail emailTest = new EMail(host, from, from, "TestInternal", "Test Internal Message");
    //		assertEquals(emailTest.send(), EMail.SENT_OK);
    //	}	//	testInternal
    //
    //	/**
    //	 *	Test sending to internal authenticated
    //	 *
    //	public void testInternalAuthenticate()
    //	{
    //		EMail emailTest = new EMail(host, from, from, "TestInternalAuthenticate", "Test Internal Authenticate Message");
    //		emailTest.setEMailUser(usr, pwd);
    //		assertEquals(emailTest.send(), EMail.SENT_OK);
    //	}	//	testInternalAuthenticate
    //
    //	/**
    //	 *	Test sending to external
    //	 *
    //	public void testExternal()
    //	{
    //		EMail emailTest = new EMail(host, from, to, "TestExternal", "Test External Message");
    //		assertNotSame(emailTest.send(), EMail.SENT_OK);
    //	}	//	testExternal
    //
    //	/**
    //	 *	Test sending to external authenticated
    //	 *
    //	public void testExternalAuthenticate()
    //	{
    //		EMail emailTest = new EMail(host, from, to, "TestExternalAuthenticate", "Test External Authenticate Message");
    //		emailTest.setEMailUser(usr, pwd);
    //		assertEquals(emailTest.send(), EMail.SENT_OK);
    //	}	//	testExternalAuthenticate
    //
    //	/**
    //	 *	Test sending HTML
    //	 *
    //	public void testHTML()
    //	{
    //		EMail emailTest = new EMail(host, from, to);
    //		emailTest.addCc(to2);
    //		emailTest.setMessageHTML("TestHTML", "Test HTML Message");
    //		emailTest.setEMailUser(usr, pwd);
    //		assertEquals(emailTest.send(), EMail.SENT_OK);
    //	}	//	testHTML
    //
    //	/**
    //	 *	Test sending Attachment
    //	 *
    //	public void testAttachment()
    //	{
    //		EMail emailTest = new EMail(host, from, to, "TestAttachment", "Test Attachment Message");
    //		emailTest.addTo(to2);
    //		emailTest.addCc(to3);
    //		emailTest.addAttachment(new File("C:\\Adempiere\\RUN_Adempiere.sh"));
    //		emailTest.setEMailUser(usr, pwd);
    //		assertEquals(emailTest.send(), EMail.SENT_OK);
    //	}	//	testAttachmentHTML
    //
    //	/**
    //	 *	Test sending Attachment HTML
    //	 */
    //	public void testAttachmentHTML() {
    //		//	FR [ 402 ]
    //		EMail emailTest = new EMail(MClient.get(Env.getCtx()));
    //		if(emailTest.isSmtpAuthorization()) {
    //			emailTest.createAuthenticator(usr, pwd);
    //		}
    //		emailTest.addTo(to2);
    //		emailTest.addCc(to3);
    //		emailTest.setMessageHTML("TestAttachmentHTML", "Test Attachment HTML Message");
    //		emailTest.addAttachment(new File("C:\\Adempiere\\RUN_Adempiere.sh"));
    //		assertEquals(emailTest.send(), EMail.SENT_OK);
    //	}	//	testAttachmentHTML
}	//	EMailTest
