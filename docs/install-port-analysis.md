# Port analysis — `install/` (Adempiere Server Setup)

> **Status: PORTED on 2026-12-16** — the whole `install/src` tree now lives in `csharp/src/ADempiere.Setup`
> (namespace `Compiere.Install`, 41 files). The user fixed the scope of §5 as **no Java runtime and no J2EE application
> server**: the JVM/J2EE checks were *replaced* by .NET/ASP.NET (Kestrel) ones (`ConfigVMDotNet`, `ConfigAspNet`), Ant is
> replaced by the native `Deployment` step, keystores are PFX (`CertificateRequest`, no keytool/JKS), **Oracle is supported**
> (`Oracle.ManagedDataAccess.Core` is bundled and `ConfigOracle` runs Java's real connection tests), and the wizard writes
> `DOTNET_ROOT`/`ADEMPIERE_DOTNET_VERSION`/`ADEMPIERE_HTTP_PORT`/
> `ADEMPIERE_HTTPS_PORT`/`ASPNETCORE_URLS` instead of the `JAVA_*`/JNP/web/SSL keys. Verification (build 0/0, a five-step
> gate with the new `--check` mode, a silent round-trip) is recorded in the 2026-12-16 entry of `CLIENT_PORT_PLAN.md`;
> `docs/install-port-analysis.md` remains the original assessment and is not updated line by line.
> **Database scope:** the user later limited the port to **PostgreSQL and Oracle**; `ConfigMySQL`/`ConfigMariaDB` and the
> MySQL/MariaDB dialects were removed (see the corresponding entry in `CLIENT_PORT_PLAN.md`), so §5.4's Oracle reduction is
> obsolete and §2's MySQL/MariaDB rows describe Java, not this port.

Analysis of the Java installer that ships with ADempiere (`<repo>/install`) with respect to the C# port in `csharp/`.
**Nothing has been ported yet**; this document is the assessment and the plan.

---

## 1. What this code is

`install/` is **not** part of the client runtime. It is the standalone **server setup wizard** that

1. collects the environment (Java home, ADempiere home, application-server type/paths/ports, database type/server/port/name/credentials,
   mail server, keystore + certificate subject, FTP defaults),
2. *tests* every entry (directories exist, ports accept TCP, JDBC connects, mail server answers and accepts a test message),
3. *writes* two files into `ADEMPIERE_HOME`:
   - `AdempiereEnv.properties` — plain `java.util.Properties` of the `ADEMPIERE_*` keys,
   - `Adempiere.properties` — merged by `Ini`, with the encrypted `Connection=` value produced by `SecureEngine`,
4. then runs **Ant** (`Main.startAnt(new String[]{"setup"})`) which deploys the application server, copies scripts and imports the database.

It ships in two forms: the GUI wizard (`Setup`, launched by `RUN_setup.bat`) and the headless one (`SilentSetup`, launched by
`RUN_silentsetup.bat`, driven by `AdempiereEnv.properties`).

The distribution layout lives next to it (`install/Adempiere/`): `AdempiereEnvTemplate.properties`, the deployment `build.xml`
(948 lines, target `setup` → `setupDeploy`), `RUN_setup.bat/.sh`, `RUN_silentsetup.bat/.sh` and the HTML readme pages.

---

## 2. Inventory — 45 files, 9,188 lines

| Group | Files | Lines | Notes |
| --- | --- | ---: | --- |
| **GUI/controller** | `Setup`, `ConfigurationPanel`, `Setup_Help` | 1,109 | the wizard frame, the 700-line settings panel, the help dialog |
| **Data/model** | `ConfigurationData` (1,794), `Config` (155, abstract) | 1,949 | property keys, load/test/save, port/JDBC/mail tests |
| **Environment configs** (`Config` subclasses) | `ConfigOracle` (498), `ConfigPostgreSQL` (185), `ConfigMySQL` (183), `ConfigMariaDB` (176) | 1,042 | per-database init/test |
| **App-server configs** (`Config` subclasses) | `ConfigJBoss` (187), `ConfigGlassfish` (187), `ConfigWildfly` (179), `ConfigJetty` (163), `ConfigTomcat` (162) | 878 | all J2EE containers |
| **JVM configs** (`Config` subclasses) | `ConfigVMMacOS` (118), `ConfigVMOracle` (111), `ConfigVMOpenJDK` (107) | 336 | JDK home/version detection |
| **Keystore** | `KeyStoreMgt` (511), `KeyStoreDialog` (213) | 724 | SSL keystore + self-signed cert via JDK `keytool` |
| **Entry points** | `Setup` (in GUI group), `SilentSetup` (78) | 246 | GUI vs headless |
| **Translations** | `SetupRes` + 24 `SetupRes_<lang>` | 3,072 | `ListResourceBundle` data, ~100 keys each |

Largest single file: `ConfigurationData.java` (1,794 lines) — half of the whole port's real work.

---

## 3. Dependency check against the existing C# port

Every ADempiere type the installer uses **already exists** in `csharp/src` (verified by name):

| Java dependency | Port status |
| --- | --- |
| `org.adempiere.Adempiere`, `org.compiere.Adempiere` | ✅ `Compiere.Adempiere` (incl. `MAIN_VERSION`, `DATE_VERSION`, `DB_VERSION`, product images) |
| `org.compiere.db.CConnection`, `Database`, `DB_PostgreSQL/MySQL/MariaDB/Oracle` | ✅ `Compiere.Db.Core.*` |
| `org.compiere.util.Ini`, `SecureEngine`, `CLogger`, `CLogMgt`, `CLogFile`, `DB`, `EMail` | ✅ `Compiere.Util.*` |
| `org.compiere.model.MEMailConfig` | ✅ `Compiere.Model.MEMailConfig` |
| `org.compiere.swing.*` (`CFrame`, `CDialog`, `CPanel`, `CLabel`, `CTextField`, `CPassword`, `CCheckBox`, `CComboBox`, `CButton`, `CMenuItem`) | ✅ `Compiere.Swing.*` |
| `org.compiere.apps.AEnv`, `ALayout`, `ALayoutConstraint`, `ConfirmPanel`, `OnlineHelp`, `SwingWorker` | ✅ `Compiere.Apps.*` |
| `SetupRes` / `SetupRes_<lang>` | ❌ not ported (same shape as the 29 `ALoginRes_*` bundles already done) |

So the port **needs no new Core capability** — it is a new WinExe that reuses the existing assemblies. What is missing is entirely
Java-platform API, and every one has a concrete .NET equivalent:

| Java API (occurrences) | .NET substitute used elsewhere in this port |
| --- | --- |
| Swing widgets (62) / AWT GridBag+Insets (205) | ported `C*` controls + `TableLayoutPanel`/`ALayout` — the same mapping as `ALogin`, `ConfigurationPanel`'s 700-line `jbInit` becomes a `TableLayoutPanel` layout |
| `ResourceBundle`/`ListResourceBundle` (53) | static `GetContents()` classes — the established `PlafRes_xx`/`ALoginRes_xx` shape |
| `InetAddress.getByName/getLocalHost` (part of 93) | `Dns.GetHostEntry` / `Dns.GetHostName` |
| `Socket`/`ServerSocket` port tests (part of 93) | `TcpClient.ConnectAsync` + `TcpListener` |
| `URL.openConnection().getContent()` (app-server HTTP probe) | `HttpClient.GetAsync` |
| `java.util.Properties.load/store` (6) | `Ini.GetProperty/SetProperty` + `Ini.SaveProperties` (already exist) |
| `javax.mail.internet.InternetAddress` (4) | `System.Net.Mail.MailAddress`; `EMail` is already ported |
| `JFileChooser(DIRECTORIES_ONLY)` (4 places) | `FolderBrowserDialog` |
| `SwingWorker` (test-on-background-thread) | `Task.Run` + `Control.BeginInvoke` (ported `SwingWorker` also exists) |
| `System.exit` (3) | `Application.Exit` / `Environment.Exit` |
| `KeyStore`/`Certificate`/`keytool` (724 lines) | **no direct equivalent** — see §5 |
| Ant `Main.startAnt` (2) | **no equivalent** — see §5 |
| `oracle.jdbc.OracleDriver`, `sqlplus`, `ORACLE_HOME` (12) | **not applicable** — see §5 |

---

## 4. Proposed port structure

A separate executable project, because the setup tool must run *before* an environment exists (it must not depend on a configured
database, and the client already has `--selftest`/`--open-window` switches in `Program.Main`):

```
csharp/src/ADempiere.Setup/                      (new WinExe, net8.0-windows, references ADempiere.Core + ADempiere.Client.WinForms)
  Program.cs                                     Main(args) → GUI wizard, --silent, --level <LEVEL>
  Compiere/Install/Setup.cs                      CFrame wizard (menu File/Exit, Help, status bar)          [168 Java lines]
  Compiere/Install/ConfigurationPanel.cs         the settings grid (Java 768)                            [768]
  Compiere/Install/ConfigurationData.cs          properties, load/test/save (Java 1,794)                 [1,794]
  Compiere/Install/Config.cs                     abstract base (Java 155)                                [155]
  Compiere/Install/ConfigPostgreSQL.cs           (Java 185)                                              [185]
  Compiere/Install/ConfigMySQL.cs / ConfigMariaDB.cs / ConfigOracle.cs                                  [183/176/498]
  Compiere/Install/ConfigTomcat.cs / ConfigJetty.cs / ConfigWildfly.cs / ConfigJBoss.cs / ConfigGlassfish.cs [162–187]
  Compiere/Install/ConfigVMOpenJDK.cs / ConfigVMOracle.cs / ConfigVMMacOS.cs                             [107–118]
  Compiere/Install/KeyStoreMgt.cs / KeyStoreDialog.cs                                                    [511/213]
  Compiere/Install/Setup_Help.cs                                                                          [173]
  Compiere/Install/SilentSetup.cs                                                                         [78]
  Compiere/Install/SetupRes.cs + SetupRes_<lang>×24                                                       [3,072]
```

Namespace `Compiere.Install` already exists in the client assembly for the *translation* classes
(`Translation`, `TranslationHandler`, `VTranslationDialog`, `LanguageMaintenance`) — those are unrelated and stay where they are;
the wizard lives in the new project so an unconfigured machine can run it.

---

## 5. What cannot be ported literally, and the decision needed

These are the only real decisions in the whole job. Everything else is mechanical.

### 5.1 The Ant deployment step (`Main.startAnt({"setup"})`)

`ConfigurationPanel.save()` and `SilentSetup` both end by running Ant on `ADEMPIERE_HOME/build.xml`, whose `setup` target
(`setupDeploy`) copies the server, configures the J2EE container, imports the database and rewrites scripts.
**There is no .NET counterpart for Ant**, and none is needed for this port:

- the C# client needs none of that (no J2EE container, no WAR/EAR deployment — the client is a WinForms exe plus its DLLs),
- the pieces the wizard genuinely needs are already available: the ported `DB`/`Ini`/`SecureEngine` for configuration and
  `psql`/`pg_restore` (or Npgsql) for the database import.

**Proposal:** replace the Ant call with a small `Deployment` class that performs the equivalent steps natively
(copy/verify the runtime files, write `Adempiere.properties`, optionally import `adempiere_pg.dmp`/`sql` via `psql`), and document the
dropped J2EE deployment as a gap. This is also where the port's scope naturally shrinks.

### 5.2 The J2EE app-server configuration (5 classes, 878 lines)

`ConfigTomcat`, `ConfigJetty`, `ConfigWildfly`, `ConfigJBoss`, `ConfigGlassfish` validate `<container dir>`, deployment dir and the
JNP/web/SSL ports of a Java application server. **A Windows client needs no application server at all**, and the port's
`CConnection` already operates in direct-connection mode (`isServerActive` returns false).
`ConfigGlassfish` is `@Deprecated` in Java itself and already commented out of the arrays.

**Proposal:** port `ConfigTomcat`/`ConfigJetty`/`ConfigWildfly` faithfully *as configuration validators* (they are only
"directory exists + port probe"), keep them out of the default wizard flow (a client-only install), and document `ConfigJBoss` and
`ConfigGlassfish` as dropped-with-reason. This preserves the Java behaviour without pretending a Tomcat deploy exists.

### 5.3 The keystore (`KeyStoreMgt`, 511 lines) and `KeyStoreDialog` (213)

Java generates a self-signed certificate by **reflecting into the JDK's `sun.security.tools.keytool.Main`** and runs it in a
daemon thread; it then reads the keystore with `java.security.KeyStore` (`JKS` format).
.NET has no `keytool` and no JKS reader on the BCL:

- `System.Security.Cryptography.X509Certificates.X509Certificate2` + `CertificateRequest` can create a self-signed cert and save it
  as **PFX** — but not as JKS, and the port's own TLS stack (none today) would consume PFX, not JKS;
- the port's client connects directly to PostgreSQL and never opens a TLS listener, so the keystore is dead weight in the C# client.

**Proposal:** keep `KeyStoreMgt`'s *data* surface (fields, `getDname`, `escapeCommas`, `getKeystoreFileName`, the CN/O/OU/L/ST/C
subject handling) and implement certificate creation with `CertificateRequest` writing a **PFX** file, documenting that the JKS/`keytool`
path is replaced (Java → .NET certificate store). `KeyStoreDialog` (a Swing dialog listing certificate details) ports 1:1 onto a
`Form` using `X509Certificate2` properties.

### 5.4 Oracle support (`ConfigOracle`, 498 lines)

It shells out to `sqlplus` (`Runtime.exec`), reads `ORACLE_HOME`, and tests TNS discovery. The port has `DB_Oracle` as a stub
(connection-string/dialect only, no Oracle driver — Npgsql is the only provider referenced).

**Proposal:** drop `ConfigOracle` with a documented gap ("no Oracle provider in this port; PostgreSQL/MySQL/MariaDB only"), or port
the string/label logic and have `test()` return a clear "Oracle is not supported by this build" message. Recommended: the latter, so
the DB type list stays Java-compatible and the wizard explains itself instead of hiding the option.

### 5.5 JDK-specific probes (`ConfigVMOpenJDK`, `ConfigVMOracle`, `ConfigVMMacOS`)

They verify `JAVA_HOME/bin/java(.exe)` exists and the version is 11/17. A .NET client has no JDK; but the server side of the
distribution still does (the ADempiere server remains Java).

**Proposal:** port them faithfully — they are small, purely `File.Exists` + version-string checks — and add a sibling
`ConfigVMDotNet` (port-only) that validates the .NET runtime the client needs. Document the addition.

---

## 6. Effort estimate

| Wave | Content | Java lines | Notes |
| --- | ---: | ---: | --- |
| 1 | `Config`, `ConfigurationData` (keys, load/test/save, port probes, mail test) | 1,949 | the core; needs `Ini`/`SecureEngine`/`EMail` (present) |
| 2 | `ConfigurationPanel` + `Setup` + `Setup_Help` + `SilentSetup` + `Program` | 1,187 | GridBag → `TableLayoutPanel`; the panel is the bulk |
| 3 | 4 database + 3 JVM + 3 app-server `Config` classes | 1,542 | mostly formulaic; `ConfigOracle` reduced per §5.4 |
| 4 | `KeyStoreMgt`, `KeyStoreDialog` | 724 | needs the certificate decision (§5.3) |
| 5 | `SetupRes` + 24 translations | 3,072 | mechanical (same generator shape as `ALoginRes_*`) |
| 6 | `Deployment` replacement for Ant | new | smallest useful version: write properties + optional DB import |

Roughly **6,250 lines of real logic + 2,940 lines of bundle data**, comparable to the `apps.form` wave already completed.
Risk is concentrated in two places: the certificate story (§5.3) and the Ant replacement (§5.1). The rest is the same
Swing→WinForms/`Ini`/`SecureEngine` mapping this port has already applied ~430 times.

---

## 7. Verification strategy

The installer has an unusually good test surface — it is the one component whose output is fully checkable:

1. **Round-trip test**: run the ported silent setup against a temp directory, then load the produced `Adempiere.properties` with the
   existing ported `Ini` and confirm `Ini.IsPropertyBool(P_TRACEFILE)`, `Ini.GetProperty(P_CONNECTION)` and
   `CConnection.Get().IsDatabaseOK()` all agree. This proves the properties file is *interoperable* with the client, which is the
   only thing that matters.
2. **Key parity test**: every `ADEMPIERE_*` key in `AdempiereEnvTemplate.properties` must be produced by the ported
   `ConfigurationData.save()` (a test can read the template and assert the key set).
3. **Probe tests**: port scanning/URL probe against a local listener; mail test against a local SMTP sink — both already have
   precedent (`LoginSmoke` connects for real).
4. **Silent-setup golden files**: compare the ported output with the Java output for the same inputs (postgres 5432, localhost,
   user adempiere) — the properties file is line-oriented, so a diff is meaningful.

Add these as a new `tests/ADempiere.Setup.Checks` project so the existing five-step gate keeps its meaning.

---

## 8. Recommendation

**Port it, in the order of §6, with these scope decisions taken up front:**

1. **Port** the wizard (`Setup`, `ConfigurationPanel`, `ConfigurationData`, `Config` + database/JVM subclasses), the silent mode,
   the resources, and `Setup_Help` — these are what make the port installable and are ~90% mechanical.
2. **Replace** the Ant deploy with a native `Deployment` step (documented gap for the J2EE part).
3. **Replace** JKS/`keytool` with a PFX certificate via `CertificateRequest` (documented).
4. **Reduce** Oracle to "listed but unsupported in this build" (documented), and keep the J2EE config classes as validators only.
5. **Drop** nothing silently: every reduction above is a `/// <remarks>` entry plus a line in `CLIENT_PORT_PLAN.md`, exactly like the
   JFreeChart/JasperReports/SwingX gaps of the client port.

Doing this closes the last "you cannot install the C# port the way you install ADempiere" gap. It is the only remaining
top-level Java program in the repository that the port has no counterpart for.
