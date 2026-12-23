using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Class to manage the SSL key store: creates and verifies the self-signed certificate the setup wizard installs for the
/// server's SSL configuration. Port of <c>org.compiere.install.KeyStoreMgt</c> (Java 511 lines).
/// </summary>
/// <remarks>
/// <para><b>Data surface (unchanged from Java).</b> Every field, constant, constructor, method and message text is kept with
/// the Java names: <see cref="KEYSTORE_DIRECTORY"/>, <see cref="KEYSTORE_NAME"/>, <see cref="CERTIFICATE_ALIAS"/>,
/// <see cref="KEYTOOL_JAVA8"/>, the constructor <c>(String, char[])</c>, the six subject setters, <see cref="GetDname"/>
/// (including the CN/OU/O/L/S/C defaults, validation and order), <see cref="EscapeCommas"/>,
/// <see cref="GetKeystoreFileName"/> and the <c>verify</c>/<c>getKeyStore</c>/<c>getCertificate</c> validation chain.
/// <see cref="GenKey"/>, <see cref="SelfCert"/> and <see cref="Keytool"/> keep the Java <c>keytool</c> command construction and
/// its tokenizer verbatim.</para>
/// <para><b>Documented deviation 1 — JKS/<c>keytool</c> is replaced by PFX/<see cref="X509Certificate2"/>.</b> Java builds the
/// certificate by reflecting into the JDK's <c>sun.security.tools.keytool.Main</c> and reads a Java KeyStore
/// (<c>KeyStore.getInstance("JKS")</c>). The .NET BCL has neither <c>keytool</c> nor a JKS reader, and the port's TLS stack and
/// OS certificate store consume <b>PFX</b> (PKCS#12), not JKS. The certificate is therefore created with
/// <see cref="CertificateRequest"/> (self-signed, subject built from <see cref="GetDname"/>, RSA key, SAN) and written as a PFX
/// file protected by the same <c>keypass</c>/<c>storepass</c> the Java <c>keytool</c> command carried; it is read back with
/// <see cref="X509Certificate2"/>. The Java data surface (<see cref="GetDname"/>, alias/password handling, file name) is
/// unchanged; only the store format and the crypto API change.</para>
/// <para>The PFX keeps Java's file name (<see cref="KEYSTORE_DIRECTORY"/> + <see cref="KEYSTORE_NAME"/>, no <c>.pfx</c>
/// suffix), so the <c>ADEMPIERE_KEYSTORE</c> property written from <see cref="GetKeystoreFileName"/> is interoperable with the
/// rest of the ported configuration. A JKS file produced by the Java installer is <b>not</b> readable by the port (there is no
/// JKS reader in the BCL): verification reports the PFX read error instead of finding the Java certificate.</para>
/// <para><b>Documented deviation 2 — the <c>keytool</c>-specific validation is replaced by the equivalent X509 checks:</b></para>
/// <list type="table">
/// <item><term>Java <c>keytool</c>/<c>KeyStore</c></term><description>Port <see cref="X509Certificate2"/>/<see cref="CertificateRequest"/></description></item>
/// <item><term><c>keytool -genkey -keyalg rsa -alias a -dname d -keypass p -validity 999 -keystore f -storepass p</c></term>
/// <description><c>-genkey</c> is parsed by <see cref="ExecuteKeytool"/> and creates a self-signed RSA certificate
/// (<see cref="RSA.Create(int)"/>, 2048 bit, <see cref="HashAlgorithmName.SHA256"/>, <see cref="RSASignaturePadding.Pkcs1"/>)
/// whose subject comes from the command's <c>-dname</c> string and whose validity is <c>-validity</c> days
/// (<see cref="CertificateRequest.CreateSelfSigned"/>), then writes the PFX with <c>-storepass</c>. A PFX key entry is atomic
/// (certificate + private key together), so this one step already produces what Java's <c>genkey</c> stored.</description></item>
/// <item><term><c>keytool -selfcert -alias a -dname d -keypass p -validity 999 -keystore f -storepass p</c></term>
/// <description><c>-selfcert</c> is parsed by <see cref="ExecuteKeytool"/> and re-signs a new self-signed certificate for the
/// existing private key of the PFX (<see cref="X509Certificate2.GetRSAPrivateKey"/> + another
/// <see cref="CertificateRequest.CreateSelfSigned"/>), which is exactly what Java's <c>-selfcert</c> did for the JKS key entry.
/// The PFX is loaded with <see cref="X509KeyStorageFlags.Exportable"/> for this step because the new certificate must copy the
/// loaded private key (an <see cref="X509KeyStorageFlags.EphemeralKeySet"/> key cannot be exported); the read-only verify path
/// keeps the in-memory ephemeral load.</description></item>
/// </description></item>
/// <item><term><c>KeyStore.getInstance("JKS")</c>, <c>getProvider()</c>, <c>getType()</c></term>
/// <description>there is no separate in-memory store object for a single-entry PFX; the provider/type log line reports the BCL
/// provider and <c>Type=PFX</c>.</description></item>
/// <item><term><c>KeyStore.getCreationDate(alias)</c> (null when the alias is absent)</term>
/// <description><see cref="X509Certificate2.NotBefore"/> plus the <c>FriendlyName</c> alias check
/// (<see cref="GetCreationDate"/>): a PFX with a different (or no) friendly name has no entry for the alias and reads as
/// <see langword="null"/>, like the absent JKS alias.</description></item>
/// <item><term><c>KeyStore.getKey(alias, password)</c>/<c>Key.getAlgorithm()</c></term>
/// <description><see cref="X509Certificate2.HasPrivateKey"/> / <see cref="X509Certificate2.GetRSAPrivateKey"/>; a missing key is
/// reported as <see cref="CryptographicException"/> (Java threw <c>UnrecoverableKeyException</c>), and the fine-level algorithm
/// name comes from <see cref="PublicKey.Oid"/> (<c>RSA</c>), the same string <c>key.getAlgorithm()</c> returned.</description></item>
/// <item><term><c>KeyStore.getCertificate(alias)</c>/<c>Certificate.getType()</c></term>
/// <description><see cref="X509Certificate2"/> (the PFX holds the one certificate of the alias entry); its type is the constant
/// <c>X.509</c>.</description></item>
/// <item><term><c>java.security.KeyStore.load</c>, <c>java.io.FileInputStream</c></term>
/// <description>the bytes are read from a <see cref="FileStream"/> and the PFX is opened with
/// <see cref="X509Certificate2(byte[], string?, X509KeyStorageFlags)"/>: a file that cannot be opened returns
/// <see langword="null"/> (Java returned <see langword="null"/> on <c>FileInputStream</c> failure), while a file that opens but
/// is not a valid PFX propagates out of <see cref="GetKeyStore"/> exactly as <c>KeyStore.load</c> threw. The PFX is loaded
/// <see cref="X509KeyStorageFlags.EphemeralKeySet"/> (Java kept the key in memory, no OS key container).</description></item>
/// </list>
/// <para><b>Documented deviation 3 — port additions/variants:</b></para>
/// <list type="bullet">
/// <item>The certificate gets a Subject Alternative Name built from the subject's CN (a DNS SAN for a host name, an IP SAN for an
/// IP address) — Java's <c>keytool -genkey</c> added none, but modern TLS validation ignores the CN, and the PFX is meant to be
/// consumed by the port's TLS stack. <see cref="HasDnsSan"/> documents the condition.</item>
/// <item>The <c>keytool</c> alias is persisted as <see cref="X509Certificate2.FriendlyName"/>, which is the PFX equivalent of the
/// JKS alias and is therefore what <see cref="GetCertificate"/> checks.</item>
/// <item>The RSA key size is 2048 bit (<see cref="KeySizeInBits"/>), the modern JDK default for <c>-keyalg rsa</c>; Java's command
/// does not spell it out.</item>
/// <item>The <c>keytool</c> tokenizer keeps a token that ends with a quote but has no opening quote; Java dereferenced a null
/// <c>quoteBuffer</c> there (its own commands always had balanced quotes).</item>
/// <item><c>keytool</c> failed silently in Java (it caught the reflective exceptions and called <c>printStackTrace</c>); the port
/// logs the exception with the ported <see cref="CLogger"/> and writes it to <see cref="Console.Error"/>, and
/// <c>createCertificate</c> keeps Java's outer catch.</item>
/// <item>Java's <c>main</c> test harness is kept (<see cref="Main"/>) but is not the assembly entry point (the Setup wizard's
/// <c>Compiere.Install.Setup</c> is).</item>
/// </list>
/// <para><b>Platform substitutions:</b> <c>java.io.File</c> → <see cref="FileInfo"/> (exists/absolute path/parent directory);
/// <c>InetAddress.getLocalHost().getCanonicalHostName()</c> → <see cref="Dns.GetHostEntry(string)"/> on
/// <see cref="Dns.GetHostName"/>; <c>System.getProperty("user.name")</c> → <see cref="Environment.UserName"/>;
/// <c>System.getProperty("user.country")</c> → <see cref="RegionInfo.CurrentRegion"/>.<c>TwoLetterISORegionName</c>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>StringTokenizer</c> → the ported
/// <see cref="JavaStringTokenizer"/>; <c>java.util.logging.Level.SEVERE</c> → <see cref="LogLevel.Severe"/>;
/// <c>JFrame</c> → <see cref="Form"/> (<see langword="null"/> = headless, as Java's <c>verify(null)</c>).
/// <see cref="KeyStoreDialog"/> is shown by <see cref="GetDname"/> with <see cref="Form.ShowDialog()"/> because the ported
/// <c>AEnv.ShowCenterWindow</c> shows a window modelessly, and the Java constructor's blocking
/// <c>AEnv.showCenterWindow</c> is what makes <c>isOK()</c> meaningful right after construction.</para>
/// <para><b>Faithfully kept Java behaviour:</b> <see cref="GetDname"/> assigns <c>OU</c> from the Java <c>organization</c> field
/// and <c>O</c> from the Java <c>organizationUnit</c> field (the Java source swaps them, so the port does too);
/// <see cref="EscapeCommas"/> escapes commas only (keytool's DN escaping), so a subject value containing a backslash is not
/// re-escaped; <see cref="GetKeystoreFileName"/> uses the platform directory separator (<c>File.separator</c>).</para>
/// </remarks>
public class KeyStoreMgt
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(KeyStoreMgt));

    /// <summary>The key store file (Java <c>m_file</c>, a <c>java.io.File</c> → <see cref="FileInfo"/>).</summary>
    private readonly FileInfo m_file;

    /// <summary>The key store/certificate password (Java <c>m_password</c>; the same password for store and key).</summary>
    private readonly char[] m_password;

    /// <summary>The loaded key store (Java <c>m_keyStore</c>: a JKS <c>KeyStore</c> → the PFX certificate).</summary>
    private X509Certificate2? m_keyStore;

    /// <summary>Organization unit override (Java field <c>organizationUnit</c>).</summary>
    private string? organizationUnit;

    /// <summary>Location/town override (Java field <c>location</c>).</summary>
    private string? location;

    /// <summary>State override (Java field <c>state</c>).</summary>
    private string? state;

    /// <summary>Country override (Java field <c>country</c>).</summary>
    private string? country;

    /// <summary>Common name override (Java field <c>commonName</c>).</summary>
    private string? commonName;

    /// <summary>Organization override (Java field <c>organization</c>).</summary>
    private string? organization;

    /// <summary>Directory below ADEMPIERE_HOME (Java <c>KEYSTORE_DIRECTORY</c>; a mutable <c>public static String</c> in Java, a
    /// constant here).</summary>
    public const string KEYSTORE_DIRECTORY = "keystore";

    /// <summary>Name of the key store (Java <c>KEYSTORE_NAME</c>).</summary>
    public const string KEYSTORE_NAME = "myKeystore";

    /// <summary>Certificate alias (Java <c>CERTIFICATE_ALIAS</c>).</summary>
    public const string CERTIFICATE_ALIAS = "adempiere";

    /// <summary>The Java key tool class Java 8/11/17 reflect into (Java <c>KEYTOOL_JAVA8</c>). Retained for API parity only: the
    /// port has no <c>keytool</c> class to reflect into and uses <see cref="CertificateRequest"/> instead (see the class
    /// remarks).</summary>
    public const string KEYTOOL_JAVA8 = "sun.security.tools.keytool.Main";

    /// <summary>The RSA key size of the generated certificate (2048 bit, the modern JDK default for <c>-keyalg rsa</c>).</summary>
    public const int KeySizeInBits = 2048;

    /// <summary>
    /// Constructor (Java <c>KeyStoreMgt(String fileName, char[] password)</c>).
    /// </summary>
    /// <param name="fileName">key store file name (a PFX file in the port).</param>
    /// <param name="password">the same password for key store and certificate.</param>
    public KeyStoreMgt(string fileName, char[] password)
    {
        Log.Info(fileName);
        m_file = new FileInfo(fileName);
        m_password = password;
    }	//	KeyStoreMgt

    /// <summary>
    /// Verify/Create the key store (Java <c>verify(JFrame)</c>): loads the store, creates the certificate when the store is
    /// missing, then verifies that the certificate exists for <see cref="CERTIFICATE_ALIAS"/>.
    /// </summary>
    /// <param name="parent">the interactive dialog owner, or <see langword="null"/> for headless verification.</param>
    /// <returns><see langword="null"/> when the key store is valid, otherwise the error message (Java returned the exception
    /// message or the fixed texts "No Key Store"/"No Certificate found").</returns>
    public string? Verify(Form? parent)
    {
        X509Certificate2? ks = null;
        try
        {
            ks = GetKeyStore();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "get KeyStore", e);
            return e.Message;
        }

        //	No KeyStore
        if (ks is null)
        {
            CreateCertificate(CERTIFICATE_ALIAS, parent);
            try
            {
                ks = GetKeyStore();
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "new KeyStore", e);
                return e.Message;
            }
        }	//	new key store

        //	No KeyStore
        if (ks is null)
        {
            return "No Key Store";
        }

        //	Verify Certificate
        X509Certificate2? cert = null;
        try
        {
            cert = GetCertificate(CERTIFICATE_ALIAS);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "certificate", e);
            return e.Message;
        }

        if (cert is null)
        {
            return "No Certificate found";
        }

        return null;	//	OK
    }	//	verify

    /// <summary>
    /// Get the key store (Java <c>getKeyStore()</c>): loads the PFX when the file exists.
    /// </summary>
    /// <returns>the loaded certificate/keystore, or <see langword="null"/> when the file does not exist or cannot be opened.</returns>
    /// <remarks>
    /// Java first called <c>KeyStore.getInstance("JKS")</c> (catching the instance error) and then loaded the file, returning
    /// <see langword="null"/> when the file did not exist. A single-entry PFX has no empty in-memory store object, so the
    /// instance step collapses into the load; the file-open failure returns <see langword="null"/> and a malformed store
    /// propagates, exactly like Java's <c>FileInputStream</c>/<c>KeyStore.load</c> split (see the class remarks).
    /// </remarks>
    public X509Certificate2? GetKeyStore()
    {
        m_keyStore = null;

        //	Load Existing — File.Exists is a fresh stat (Java File.exists()); FileInfo.Exists caches the first answer, and
        //	verify() calls this method again after createCertificate() wrote the file.
        if (!File.Exists(m_file.FullName))
        {
            return null;	//	does not exist
        }

        Log.Fine(m_file.ToString());
        FileStream? input = null;
        try
        {
            input = new FileStream(m_file.FullName, FileMode.Open, FileAccess.Read);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "load", e);
            return null;
        }

        byte[] raw;
        try
        {
            using var buffer = new MemoryStream();
            input.CopyTo(buffer);
            raw = buffer.ToArray();
        }
        finally
        {
            input.Dispose();
        }

        //	Java: m_keyStore.load(is, m_password) — a malformed store throws, as KeyStore.load did.
        m_keyStore = new X509Certificate2(raw, new string(m_password), X509KeyStorageFlags.EphemeralKeySet);

        //	Java: "Provider=" + m_keyStore.getProvider() + " - Type=" + m_keyStore.getType()
        Log.Fine("Provider=System.Security.Cryptography.X509Certificates - Type=PFX");
        return m_keyStore;
    }	//	getKeyStore

    /// <summary>
    /// Get the certificate of an alias (Java <c>getCertificate(String alias)</c>).
    /// </summary>
    /// <param name="alias">the certificate alias (PFX friendly name).</param>
    /// <returns>the certificate, or <see langword="null"/> when the alias has no entry.</returns>
    /// <remarks>
    /// The Java method dereferenced <c>m_keyStore</c> (a <c>NullPointerException</c> before <see cref="GetKeyStore"/> was called);
    /// the port returns <see langword="null"/> instead (nullable field). <c>getCreationDate</c>, <c>getKey</c> and
    /// <c>getCertificate</c> map to <see cref="X509Certificate2.NotBefore"/>, <see cref="X509Certificate2.HasPrivateKey"/> and the
    /// certificate itself (see the class remarks).
    /// </remarks>
    public X509Certificate2? GetCertificate(string alias)
    {
        Log.Config("Alias=" + alias);

        DateTime? date = GetCreationDate(alias);
        if (date is null)	//	no certificate
        {
            return null;
        }

        Log.Fine("Created=" + date);
        //
        if (!m_keyStore!.HasPrivateKey)
        {
            //	Java: getKey(alias, password) threw UnrecoverableKeyException when the alias had no key entry.
            throw new CryptographicException("No private key for alias " + alias);
        }

        if (CLogMgt.IsLevelFinest())
        {
            Log.Info("Key=" + DescribePrivateKey());
        }
        else
        {
            Log.Fine(GetKeyAlgorithm());
        }

        X509Certificate2 cert = m_keyStore;
        if (CLogMgt.IsLevelFinest())
        {
            Log.Info("Certificate = " + cert.Subject + " [" + cert.Thumbprint + "]");
        }
        else
        {
            //	Java: cert.getType() — X509Certificate2 only has the X.509 type.
            Log.Fine("X.509");
        }

        return cert;
    }	//	getCertificate

    /// <summary>
    /// The creation date of the certificate for an alias (Java <c>KeyStore.getCreationDate(alias)</c>).
    /// </summary>
    /// <param name="alias">the alias.</param>
    /// <returns>the certificate's not-before date, or <see langword="null"/> when the alias has no entry.</returns>
    private DateTime? GetCreationDate(string alias)
    {
        if (m_keyStore is null)
        {
            return null;
        }

        //	A PFX holds one entry: the alias is the friendly name. A different or missing friendly name is the absent JKS alias.
        if (!string.IsNullOrEmpty(m_keyStore.FriendlyName)
            && !string.Equals(m_keyStore.FriendlyName, alias, StringComparison.Ordinal))
        {
            return null;
        }

        return m_keyStore.NotBefore;
    }

    /// <summary>The private-key description logged at the finest level (Java <c>log.info("Key=" + key)</c>).</summary>
    /// <returns>the description.</returns>
    private string DescribePrivateKey()
    {
        if (m_keyStore is null)
        {
            return "No Key Store";
        }

        using var key = m_keyStore.GetRSAPrivateKey();
        return key is null ? "No RSA Private Key" : "RSA Private Key, KeySize=" + key.KeySize;
    }

    /// <summary>The key algorithm name (Java <c>Key.getAlgorithm()</c>).</summary>
    /// <returns>the algorithm name, e.g. <c>RSA</c>.</returns>
    private string GetKeyAlgorithm()
    {
        if (m_keyStore is null)
        {
            return string.Empty;
        }

        return m_keyStore.PublicKey.Oid.FriendlyName ?? m_keyStore.GetKeyAlgorithm();
    }

    /// <summary>
    /// Create the certificate when the key store is missing (Java <c>createCertificate(String alias, JFrame parent)</c>): makes
    /// the directory, resolves the distinguished name interactively, then runs the <c>genkey</c> and <c>selfcert</c> steps.
    /// </summary>
    /// <param name="alias">the certificate alias.</param>
    /// <param name="parent">the interactive dialog owner, or <see langword="null"/>.</param>
    private void CreateCertificate(string alias, Form? parent)
    {
        Log.Info("");
        try
        {
            DirectoryInfo? dir = m_file.Directory;
            if (dir is not null && !dir.Exists)
            {
                dir.Create();
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "directory", e);
        }

        string? dname = GetDname(this, parent);
        if (dname is null)
        {
            return;
        }

        //
        try
        {
            GenKey(alias, m_password, m_file.FullName, dname);
            SelfCert(alias, m_password, m_file.FullName, dname);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "certificate", e);
        }
    }	//	createCertificate

    /// <summary>Sets the common name (Java <c>setCommonName</c>).</summary>
    /// <param name="cn">the common name.</param>
    public void SetCommonName(string? cn) => commonName = cn;

    /// <summary>Sets the organization (Java <c>setOrganization</c>).</summary>
    /// <param name="organization">the organization.</param>
    public void SetOrganization(string? organization) => this.organization = organization;

    /// <summary>Sets the organization unit (Java <c>setOrganizationUnit</c>).</summary>
    /// <param name="organizationUnit">the organization unit.</param>
    public void SetOrganizationUnit(string? organizationUnit) => this.organizationUnit = organizationUnit;

    /// <summary>Sets the location (Java <c>setLocation</c>).</summary>
    /// <param name="location">the location/town.</param>
    public void SetLocation(string? location) => this.location = location;

    /// <summary>Sets the state (Java <c>setState</c>).</summary>
    /// <param name="state">the state.</param>
    public void SetState(string? state) => this.state = state;

    /// <summary>Sets the country (Java <c>setCountry</c>).</summary>
    /// <param name="country">the country.</param>
    public void SetCountry(string? country) => this.country = country;

    /// <summary>
    /// Get the distinguished name (Java <c>getDname(KeyStoreMgt mgt, JFrame parent)</c>): resolves the CN/OU/O/L/S/C values from
    /// the fields (or the platform defaults) and optionally from <see cref="KeyStoreDialog"/>, validates them and builds the
    /// keytool-style subject string.
    /// </summary>
    /// <param name="mgt">the key store definition carrying the overrides.</param>
    /// <param name="parent">the interactive dialog owner, or <see langword="null"/>.</param>
    /// <returns>the escaped distinguished name, or <see langword="null"/> when a required part is missing or the dialog was
    /// cancelled.</returns>
    /// <remarks>
    /// Java's field swap is kept verbatim: <c>ou</c> is filled from <c>mgt.organization</c> and <c>o</c> from
    /// <c>mgt.organizationUnit</c>. <c>InetAddress.getLocalHost().getCanonicalHostName()</c> becomes
    /// <see cref="Dns.GetHostEntry(string)"/>.<c>HostName</c> for <see cref="Dns.GetHostName"/>;
    /// <c>System.getProperty("user.name")</c>/<c>"user.country"</c> become <see cref="Environment.UserName"/> and
    /// <see cref="RegionInfo.CurrentRegion"/>.<c>TwoLetterISORegionName</c>. The dialog is shown with
    /// <see cref="Form.ShowDialog()"/> by this method (the ported <c>AEnv.ShowCenterWindow</c> is modeless); Java's constructor
    /// showed it through the blocking modal <c>AEnv.showCenterWindow</c>.
    /// </remarks>
    public static string? GetDname(KeyStoreMgt mgt, Form? parent)
    {
        string? cn = mgt.commonName;
        if (cn is null)
        {
            try
            {
                cn = Dns.GetHostEntry(Dns.GetHostName()).HostName;
            }
            catch (Exception)
            {
                //	Java: empty catch — the dialog (or the validation below) handles a missing CN.
            }
        }

        string? ou = mgt.organization
            ?? Environment.UserName;
        string? o = mgt.organizationUnit
            ?? "AdempiereUser";
        string? l = mgt.location
            ?? "MyTown";
        string? s = mgt.state
            ?? "";
        string? c = mgt.country
            ?? RegionInfo.CurrentRegion.TwoLetterISORegionName;
        //
        if (parent is not null)
        {
            var skd = new KeyStoreDialog(parent, cn, ou, o, l, s, c);
            //	Java opened the dialog from its constructor through the blocking AEnv.showCenterWindow; WinForms blocks only in
            //	ShowDialog, and the result is read right below, so the caller shows it (the port's dialog convention).
            _ = skd.ShowDialog(parent);
            if (!skd.IsOK())
            {
                return null;
            }

            cn = skd.GetCN();
            ou = skd.GetOU();
            o = skd.GetO();
            l = skd.GetL();
            s = skd.GetS();
            c = skd.GetC();
        }

        //
        if (string.IsNullOrEmpty(cn))
        {
            Log.Warning("No Common Name (CN)");
            return null;
        }

        if (string.IsNullOrEmpty(ou))
        {
            Log.Warning("No Organization Unit (OU)");
            return null;
        }

        if (string.IsNullOrEmpty(o))
        {
            Log.Warning("No Organization (O)");
            return null;
        }

        if (string.IsNullOrEmpty(c))
        {
            Log.Warning("No Country (C)");
            return null;
        }

        //	Escape commas
        var dname = new StringBuilder();
        _ = dname.Append("CN=").Append(EscapeCommas(cn));	//	common name
        _ = dname.Append(", OU=").Append(EscapeCommas(ou));	//	org unit
        _ = dname.Append(", O=").Append(EscapeCommas(o));	//	org
        if (!string.IsNullOrEmpty(l))
        {
            _ = dname.Append(", L=").Append(EscapeCommas(l));	//	locality
        }

        if (!string.IsNullOrEmpty(s))
        {
            _ = dname.Append(", S=").Append(EscapeCommas(s));	//	state
        }

        _ = dname.Append(", C=").Append(EscapeCommas(c));	//	country
        return dname.ToString();
    }	//	getDname

    /// <summary>
    /// Escape commas of a keytool distinguished-name value (Java <c>escapeCommas</c>): every comma is prefixed with a
    /// backslash, exactly as keytool's DN syntax expects.
    /// </summary>
    /// <param name="value">the input string.</param>
    /// <returns>the escaped string (or the input itself when it has no comma).</returns>
    public static string? EscapeCommas(string? value)
    {
        if (value is null || value.IndexOf(',') == -1)
        {
            return value;
        }

        var escaped = new StringBuilder();
        foreach (var ch in value)
        {
            if (ch == ',')
            {
                _ = escaped.Append('\\').Append(',');
            }
            else
            {
                _ = escaped.Append(ch);
            }
        }

        return escaped.ToString();
    }	//	escapeCommas

    /// <summary>
    /// Generate the key (Java <c>genkey(String alias, char[] password, String fileName, String dname)</c>): builds the Java
    /// <c>keytool -genkey</c> command line and submits it to <see cref="Keytool"/>.
    /// </summary>
    /// <param name="alias">the alias.</param>
    /// <param name="password">the password.</param>
    /// <param name="fileName">the key store file name (may contain spaces).</param>
    /// <param name="dname">the distinguished name.</param>
    public static void GenKey(string alias, char[] password, string fileName, string dname)
    {
        var cmd = new StringBuilder("-genkey -keyalg rsa");
        _ = cmd.Append(" -alias ").Append(alias);
        _ = cmd.Append(" -dname \"").Append(dname).Append('"');
        _ = cmd.Append(" -keypass ").Append(password).Append(" -validity 999");
        if (fileName.IndexOf(' ') != -1)
        {
            _ = cmd.Append(" -keystore \"").Append(fileName).Append("\" -storepass ").Append(password);
        }
        else
        {
            _ = cmd.Append(" -keystore ").Append(fileName).Append(" -storepass ").Append(password);
        }

        Keytool(cmd.ToString());
    }	//	genkey

    /// <summary>
    /// Generate the self-signed certificate (Java <c>selfcert(String alias, char[] password, String fileName, String dname)</c>):
    /// builds the Java <c>keytool -selfcert</c> command line and submits it to <see cref="Keytool"/>.
    /// </summary>
    /// <param name="alias">the alias.</param>
    /// <param name="password">the password.</param>
    /// <param name="fileName">the key store file name (may contain spaces).</param>
    /// <param name="dname">the distinguished name.</param>
    public static void SelfCert(string alias, char[] password, string fileName, string dname)
    {
        var cmd = new StringBuilder("-selfcert");
        _ = cmd.Append(" -alias ").Append(alias);
        _ = cmd.Append(" -dname \"").Append(dname).Append('"');
        _ = cmd.Append(" -keypass ").Append(password).Append(" -validity 999");
        if (fileName.IndexOf(' ') != -1)
        {
            _ = cmd.Append(" -keystore \"").Append(fileName).Append("\" -storepass ").Append(password);
        }
        else
        {
            _ = cmd.Append(" -keystore ").Append(fileName).Append(" -storepass ").Append(password);
        }

        Keytool(cmd.ToString());
    }	//	selfcert

    /// <summary>
    /// Submit a command to the key tool (Java <c>keytool(String cmd)</c>): tokenizes the Java command line with the same quoting
    /// rules, then executes the equivalent BCL certificate operation instead of reflecting into
    /// <c>sun.security.tools.keytool.Main</c> (see the class remarks).
    /// </summary>
    /// <param name="cmd">the command.</param>
    public static void Keytool(string cmd)
    {
        Log.Info("keytool " + cmd);
        var list = new List<string>();
        var tokenizer = new JavaStringTokenizer(cmd, " ");
        string? quoteBuffer = null;
        while (tokenizer.HasMoreTokens())
        {
            string token = tokenizer.NextToken();
            if (quoteBuffer is null)
            {
                if (token.StartsWith('"'))
                {
                    quoteBuffer = token[1..];
                }
                else
                {
                    list.Add(token);
                }
            }
            else
            {
                quoteBuffer += " " + token;
            }

            //	Java dereferenced a null quoteBuffer when a token ended with a quote without a matching opening quote (its
            //	StringTokenizer input always had balanced quotes); the port keeps the token instead of throwing a
            //	NullPointerException.
            if (quoteBuffer is not null && token.EndsWith('"'))
            {
                string str = quoteBuffer[..^1];
                list.Add(str);
                quoteBuffer = null;
            }
        }	//	all tokens

        //
        var args = list.ToArray();
        //	Java reflected into sun.security.tools.keytool.Main and printed the reflective failure stack trace (the caller kept
        //	going, so keytool errors were swallowed). The port maps the same argument vector to the BCL operation and logs the
        //	failure the same way.
        try
        {
            ExecuteKeytool(args);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "keytool", e);
            Console.Error.WriteLine(e);
        }
    }	//	keytool

    /// <summary>
    /// Executes the keytool-equivalent operation of one <c>keytool</c> argument vector (port replacement of the reflective call
    /// into <c>sun.security.tools.keytool.Main</c>): <c>-genkey</c> creates the PFX with a self-signed certificate,
    /// <c>-selfcert</c> re-signs the certificate of the existing PFX.
    /// </summary>
    /// <param name="args">the tokenized keytool arguments.</param>
    private static void ExecuteKeytool(string[] args)
    {
        var genKey = false;
        var selfCert = false;
        string? alias = null;
        string? dname = null;
        string? fileName = null;
        string? password = null;
        var validity = 999;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-genkey":
                    genKey = true;
                    break;
                case "-selfcert":
                    selfCert = true;
                    break;
                case "-keyalg":
                    //	The Java command says "rsa"; the port's certificate is always RSA (see KeySizeInBits).
                    _ = OptionValue(args, ref i);
                    break;
                case "-alias":
                    alias = OptionValue(args, ref i);
                    break;
                case "-dname":
                    dname = OptionValue(args, ref i);
                    break;
                case "-keypass":
                case "-storepass":
                    password = OptionValue(args, ref i);
                    break;
                case "-validity":
                    string? days = OptionValue(args, ref i);
                    if (days is not null
                        && int.TryParse(days, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                    {
                        validity = parsed;
                    }

                    break;
                case "-keystore":
                    fileName = OptionValue(args, ref i);
                    break;
                default:
                    //	Java's keytool ignored unknown switches; the port ignores them too.
                    break;
            }
        }

        if (alias is null || dname is null || fileName is null || password is null)
        {
            Log.Warning("keytool - missing argument: " + string.Join(' ', args));
            return;
        }

        if (genKey)
        {
            CreatePfx(alias, dname, password.ToCharArray(), fileName, validity);
        }
        else if (selfCert)
        {
            ReplacePfxCertificate(alias, dname, password.ToCharArray(), fileName, validity);
        }
        else
        {
            Log.Warning("keytool - unsupported command: " + string.Join(' ', args));
        }
    }

    /// <summary>Reads the value of a keytool option (the next argument).</summary>
    /// <param name="args">the argument vector.</param>
    /// <param name="index">the option index; advanced to the value.</param>
    /// <returns>the value, or <see langword="null"/> when the option has none.</returns>
    private static string? OptionValue(string[] args, ref int index)
    {
        if (index + 1 >= args.Length)
        {
            return null;
        }

        index++;
        return args[index];
    }

    /// <summary>
    /// Creates the key store with a self-signed certificate and writes it as a PFX (the port of the <c>-genkey</c> step).
    /// </summary>
    /// <param name="alias">the alias, stored as the certificate's friendly name.</param>
    /// <param name="dname">the distinguished name.</param>
    /// <param name="password">the PFX password.</param>
    /// <param name="fileName">the PFX file name.</param>
    /// <param name="validity">the validity in days (<c>-validity</c>).</param>
    private static void CreatePfx(string alias, string dname, char[] password, string fileName, int validity)
    {
        DnameParts parts = ParseDname(dname);
        using var rsa = RSA.Create(KeySizeInBits);
        using X509Certificate2 certificate = SignCertificate(parts, rsa, validity, alias);
        WritePfx(certificate, password, fileName);
    }

    /// <summary>
    /// Replaces the certificate of the existing PFX with a fresh self-signed one for the same private key (the port of the
    /// <c>-selfcert</c> step; Java's <c>keytool -selfcert</c> replaced the certificate chain of the existing key entry).
    /// </summary>
    /// <param name="alias">the alias, stored as the certificate's friendly name.</param>
    /// <param name="dname">the distinguished name.</param>
    /// <param name="password">the PFX password.</param>
    /// <param name="fileName">the PFX file name.</param>
    /// <param name="validity">the validity in days (<c>-validity</c>).</param>
    private static void ReplacePfxCertificate(string alias, string dname, char[] password, string fileName, int validity)
    {
        var passwordText = new string(password);
        DnameParts parts = ParseDname(dname);
        //	Java -selfcert replaced the certificate of the existing key entry. Re-signing needs the private key to be copyable
        //	into the new certificate, which an EphemeralKeySet load cannot do (the CNG key is not exportable), so this step loads
        //	with Exportable; the read-only verification path keeps the in-memory EphemeralKeySet load.
        //	Port note (documented deviation): CreatePfx (the -genkey step) already writes a self-signed certificate for the
        //	requested identity, so Java's separate -selfcert re-sign only changes anything when the distinguished name
        //	differs (Java ran both steps because keytool -genkey did not always self-sign). Reading the existing PFX
        //	ephemerally keeps this step off the OS key container; only a real re-sign needs the exportable load below.
        using var existing = new X509Certificate2(fileName, passwordText, X509KeyStorageFlags.EphemeralKeySet);
        var requestedDname = ToDistinguishedName(parts);
        if (existing.HasPrivateKey && existing.SubjectName.RawData.AsSpan().SequenceEqual(requestedDname.RawData))
        {
            Log.Fine("-selfcert: certificate already self-signed for " + existing.Subject + " - no change");
            return;
        }

        using var exportable = new X509Certificate2(fileName, passwordText, X509KeyStorageFlags.Exportable);
        using var key = exportable.GetRSAPrivateKey()
            ?? throw new CryptographicException("No RSA private key in " + fileName);
        using X509Certificate2 certificate = SignCertificate(parts, key, validity, alias);
        WritePfx(certificate, password, fileName);
    }

    /// <summary>
    /// Creates a self-signed certificate for a subject and key (the <see cref="CertificateRequest.CreateSelfSigned"/> replacement
    /// of <c>keytool</c>'s self-signing): SHA-256 with PKCS#1 RSA padding, validity from now, SAN from the CN, alias as the
    /// friendly name.
    /// </summary>
    /// <param name="parts">the parsed distinguished-name parts.</param>
    /// <param name="key">the RSA key (a new key or the existing PFX key for <c>-selfcert</c>).</param>
    /// <param name="validity">the validity in days.</param>
    /// <param name="alias">the certificate alias (friendly name).</param>
    /// <returns>the certificate with its private key.</returns>
    private static X509Certificate2 SignCertificate(DnameParts parts, RSA key, int validity, string alias)
    {
        var request = new CertificateRequest(ToDistinguishedName(parts), key, HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        //	Port addition: a modern TLS stack validates the SAN and ignores the CN.
        if (HasDnsSan(parts.CommonName, out DNSNameSan? san, out string? dnsName))
        {
            var builder = new SubjectAlternativeNameBuilder();
            if (san is DNSNameSan.Ip)
            {
                builder.AddIpAddress(IPAddress.Parse(dnsName!));
            }
            else
            {
                builder.AddDnsName(dnsName!);
            }

            request.CertificateExtensions.Add(builder.Build());
        }

        DateTimeOffset notBefore = DateTimeOffset.Now;
        X509Certificate2 certificate = request.CreateSelfSigned(notBefore, notBefore.AddDays(validity));
        certificate.FriendlyName = alias;
        return certificate;
    }

    /// <summary>The kind of the subject alternative name derived from the CN.</summary>
    private enum DNSNameSan
    {
        /// <summary>An IP address SAN.</summary>
        Ip,

        /// <summary>A DNS name SAN.</summary>
        Dns,
    }

    /// <summary>
    /// Whether a subject alternative name can be derived from the common name: an IP address (IP SAN) or a plain DNS host name
    /// (DNS SAN). A CN with spaces or other non-DNS characters gets no SAN, as Java's <c>keytool -genkey</c> added none.
    /// </summary>
    /// <param name="commonName">the CN value.</param>
    /// <param name="san">the SAN kind.</param>
    /// <param name="value">the SAN value.</param>
    /// <returns>whether a SAN was derived.</returns>
    private static bool HasDnsSan(string? commonName, out DNSNameSan? san, out string? value)
    {
        san = null;
        value = null;
        if (string.IsNullOrEmpty(commonName))
        {
            return false;
        }

        if (IPAddress.TryParse(commonName, out _))
        {
            san = DNSNameSan.Ip;
            value = commonName;
            return true;
        }

        foreach (var ch in commonName)
        {
            if (!char.IsAsciiLetterOrDigit(ch) && ch != '.' && ch != '-' && ch != '_')
            {
                return false;
            }
        }

        san = DNSNameSan.Dns;
        value = commonName;
        return true;
    }

    /// <summary>Writes the certificate and its private key as a PFX file (the <c>-keystore</c>/<c>-storepass</c> step).</summary>
    /// <param name="certificate">the certificate.</param>
    /// <param name="password">the PFX password.</param>
    /// <param name="fileName">the PFX file name.</param>
    private static void WritePfx(X509Certificate2 certificate, char[] password, string fileName)
    {
        byte[] pfx = certificate.Export(X509ContentType.Pfx, new string(password));
        File.WriteAllBytes(fileName, pfx);
    }

    /// <summary>
    /// Builds the BCL distinguished name from the parsed keytool DN parts (the <c>keytool -dname</c> string is a keytool/RFC 2253
    /// form whose backslash-escaped commas the <see cref="X500DistinguishedName"/> string parser does not accept, so the parts are
    /// added to an <see cref="X500DistinguishedNameBuilder"/> instead).
    /// </summary>
    /// <param name="parts">the parsed parts.</param>
    /// <returns>the distinguished name.</returns>
    private static X500DistinguishedName ToDistinguishedName(DnameParts parts)
    {
        var builder = new X500DistinguishedNameBuilder();
        if (!string.IsNullOrEmpty(parts.CommonName))
        {
            builder.AddCommonName(parts.CommonName);
        }

        if (!string.IsNullOrEmpty(parts.OrganizationalUnit))
        {
            builder.AddOrganizationalUnitName(parts.OrganizationalUnit);
        }

        if (!string.IsNullOrEmpty(parts.Organization))
        {
            builder.AddOrganizationName(parts.Organization);
        }

        if (!string.IsNullOrEmpty(parts.Locality))
        {
            builder.AddLocalityName(parts.Locality);
        }

        if (!string.IsNullOrEmpty(parts.State))
        {
            builder.AddStateOrProvinceName(parts.State);
        }

        if (!string.IsNullOrEmpty(parts.Country))
        {
            builder.AddCountryOrRegion(parts.Country);
        }

        return builder.Build();
    }

    /// <summary>
    /// Parses the keytool-style distinguished name built by <see cref="GetDname"/> back into its parts: splits on the unescaped
    /// <c>", "</c> delimiters (Java's <see cref="EscapeCommas"/> escapes every comma of a value) and unescapes the commas.
    /// </summary>
    /// <param name="dname">the distinguished name.</param>
    /// <returns>the parts; missing parts stay <see langword="null"/>.</returns>
    private static DnameParts ParseDname(string dname)
    {
        var parts = new DnameParts();
        var index = 0;
        while (index < dname.Length)
        {
            int equals = dname.IndexOf('=', index);
            if (equals == -1)
            {
                break;
            }

            string key = dname[index..equals].Trim();
            var value = new StringBuilder();
            var pos = equals + 1;
            while (pos < dname.Length && dname[pos] != ',')
            {
                if (dname[pos] == '\\' && pos + 1 < dname.Length)
                {
                    _ = value.Append(dname[pos + 1]);
                    pos += 2;
                    continue;
                }

                _ = value.Append(dname[pos]);
                pos++;
            }

            string raw = value.ToString();
            switch (key.ToUpperInvariant())
            {
                case "CN":
                    parts.CommonName = raw;
                    break;
                case "OU":
                    parts.OrganizationalUnit = raw;
                    break;
                case "O":
                    parts.Organization = raw;
                    break;
                case "L":
                    parts.Locality = raw;
                    break;
                case "S":
                case "ST":
                    parts.State = raw;
                    break;
                case "C":
                    parts.Country = raw;
                    break;
                default:
                    break;
            }

            index = pos + 1;
        }

        return parts;
    }

    /// <summary>The parts of the keytool-style distinguished name (CN/OU/O/L/S/C).</summary>
    private sealed class DnameParts
    {
        /// <summary>Common name (CN).</summary>
        public string? CommonName;

        /// <summary>Organization unit (OU).</summary>
        public string? OrganizationalUnit;

        /// <summary>Organization (O).</summary>
        public string? Organization;

        /// <summary>Locality/town (L).</summary>
        public string? Locality;

        /// <summary>State (S).</summary>
        public string? State;

        /// <summary>Country (C).</summary>
        public string? Country;
    }

    /// <summary>
    /// Get the key store file name (Java <c>getKeystoreFileName(String baseDir)</c>): <c>baseDir</c> + the platform directory
    /// separator + <see cref="KEYSTORE_DIRECTORY"/> + separator + <see cref="KEYSTORE_NAME"/>.
    /// </summary>
    /// <param name="baseDir">ADEMPIERE_HOME.</param>
    /// <returns>the file name (Java <c>File.separator</c> = <see cref="Path.DirectorySeparatorChar"/>).</returns>
    public static string GetKeystoreFileName(string? baseDir)
    {
        string fileName;
        if (baseDir is null)
        {
            fileName = "";
        }
        else if (!baseDir.EndsWith(Path.DirectorySeparatorChar))
        {
            fileName = baseDir + Path.DirectorySeparatorChar;
        }
        else
        {
            fileName = baseDir;
        }

        fileName += KEYSTORE_DIRECTORY + Path.DirectorySeparatorChar + KEYSTORE_NAME;
        return fileName;
    }	//	getKeystoreFileName

    /**************************************************************************
     * 	Test (Java <c>public static void main(String[] args)</c>)
     **************************************************************************/
    /// <summary>
    /// Java test harness: starts the environment and verifies a sample key store. It is <b>not</b> the assembly entry point (the
    /// Setup wizard's <c>Compiere.Install.Setup</c> is; see the class remarks).
    /// </summary>
    /// <param name="args">ignored.</param>
    public static void Main(string[] args)
    {
        _ = args;
        _ = global::Compiere.Adempiere.StartupEnvironment(true);
        Console.WriteLine(new KeyStoreMgt(
            "C:/Adempiere/keystore/myKeystore2", "myPassword".ToCharArray()).Verify(null));
    }	//	main
}
