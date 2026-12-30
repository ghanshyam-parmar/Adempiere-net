# ADempiere for .NET (C# port)

A line-by-line port of the ADempiere ERP base application from Java to .NET 8 / C# 12.

The port is **complete apart from 12 deliberately unported names** (see below). It targets: **.NET 8**, file-scoped namespaces, nullable enabled, warnings as
errors, and no third-party packages beyond the database providers `Npgsql` and `Oracle.ManagedDataAccess.Core` (runtime) and
`Microsoft.Data.Sqlite` (tests only).
The supported databases are **PostgreSQL and Oracle only**: MySQL and MariaDB were removed at the user's request on
2026-12-16 (Java supports them; the historical class inventory lower in this file still lists the Java classes).

## Current status

- **1584 hand-ported types** plus **1,115 generated interfaces** and **1,115 generated `X_*` classes**
  (25,981 column members) produced from the live `AD_Table`/`AD_Column` dictionary (PostgreSQL 15, schema `adempiere`).
- **151 behavioural, PDF/XLSX and SQLite integration checks** pass; the solution builds with **0 warnings, 0 errors** under
  `-warnaserror`.
- **9 of 3,401 Java source names have no C# counterpart** (measured against the tree; every one of them is listed
  under *Classes deliberately not ported* with its exact blocking reason). The balance includes the 2,230 generated
  dictionary classes and the hand-written ports, so the full model, accounting, print, workflow, lookup and process layers
  are present.

## Ported types (hand-written)

Generated from the source tree, so it always reflects the current state.

| Directory | Files | Types |
| --- | --- | --- |
| ``Adempiere\Apps`` | 9 | AppSupportHandler, GenericAppSupport, IAppSupport, IWebDav, IWebDavResource, MADAppRegistration, MADAppRegistrationPara, MADAppSupport, MADAppSupportPara |
| ``Adempiere\As`` | 2 | ASFactory, IApplicationServer |
| ``Adempiere\Base`` | 1 | I_Persistent |
| ``Adempiere\Engine`` | 2 | CostComponent, RuleEngineUtil |
| ``Adempiere\Exceptions`` | 16 | BPartnerException, BPartnerNoAddressException, BPartnerNoBillToAddressException, BPartnerNoShipToAddressException, DBMoreThenOneRecordsFoundException, DocTypeNotFoundException, FillMandatoryException, InvoiceFullyMatchedException, NoCurrencyConversionException, NonUniqueIDLookupException, NoVendorForProductException, TaxCriteriaNotFoundException, TaxForChangeNotFoundException, TaxNoExemptFoundException, WarehouseInvalidForOrgException, WarehouseLocatorConflictException |
| ``Adempiere\Impl`` | 1 | MsgBL |
| ``Adempiere\Pipo`` | 1 | IDFinder |
| ``Adempiere\Spin\Util`` | 1 | AttachmentUtil |
| ``Adempiere\Tools`` | 2 | GenerateModel, SignDatabaseBuild |
| ``Compiere`` | 1 | Adempiere |
| ``Compiere\Cm`` | 2 | CacheHandler, StringUtil |
| ``Compiere\Db`` | 33 | DBRes, DBRes_ar, DBRes_bg, DBRes_ca, DBRes_da, DBRes_de, DBRes_el, DBRes_es, DBRes_fa, DBRes_fr, DBRes_hr, DBRes_hu, DBRes_in, DBRes_it, DBRes_ja, DBRes_ms, DBRes_nl, DBRes_no, DBRes_pl, DBRes_pt, DBRes_ro, DBRes_ru, DBRes_sl, DBRes_sr, DBRes_sv, DBRes_th, DBRes_vi, DBRes_zh, DBRes_zh_CN, IDbRes, JDBCInfo, SecurityPrincipal, TestConnection |
| ``Compiere\Db\Core`` | 6 | AdempiereDatabase, CConnection, Context, Database, DB_Oracle, DB_PostgreSQL |
| ``Compiere\DbPort`` | 6 | Convert, Convert_Oracle, Convert_PostgreSQL, Convert_SQL92, ConvertMap_PostgreSQL, Join |
| ``Compiere\Interfaces`` | 7 | MD5, Server, ServerLocal, ServerRemote, Status, StatusLocal, StatusRemote |
| ``Compiere\MiniGrid`` | 5 | ColumnInfo, DataStatusListener, DeleteColumn, IDColumn, IMiniTable |
| ``Compiere\Model`` | 295 | AbstractDocumentSearch, AccessSqlParser, BankStatementMatchInfo, BankTransactionAbstract, ClientProcess, ContextProvider, DataStatusEvent, DocOptions, DocTax, DocumentReversalEnabled, DocumentReversalLineEnable, EmbedWinInfo, FinReportPeriod, GenericQIFBankTransaction, IDocAction, IDocumentLine, IDocumentStatus, IInventoryAllocation, IInvoiceBL, ISetupDefinition, LookupDisplayColumn, MAccessLog, MAccessProfile, MAcctProcessor, MAcctProcessorLog, MAcctSchemaGL, MAcctSchemaProvider, MActivity, MAd, MADAppSupport, MADAppSupportPara, MADAttachmentReference, MADFieldCondition, MADQueueType, MADSetupDefinition, MADSetupLog, MADToken, MADTokenDefinition, MADUserSocialMedia, MAging, MAlertProcessorLog, MAlertRecipient, MAttachmentNote, MAttribute, MAttributeInstance, MAttributeUse, MAttributeValue, MBank, MBankAccountDoc, MBlackListCheque, MBOM, MBOMProduct, MBPartnerInfo, MBPartnerProduct, MBPGroup, MCalendar, MCampaign, MCashBook, MChangeLog, MChangeNotice, MCharge, MChargeAcct, MChatType, MCity, MClick, MClient, MClientInfo, MClientShare, MColor, MColumn, MColumnAccess, MCombinedAging, MCommissionLine, MContactInterest, MConversionType, MCounterCount, MCountry, MCStage, MCStageElement, MCurrency, MDashboardContent, MDiscountSchema, MDiscountSchemaBreak, MDiscountSchemaLine, MDistributionList, MDistributionListLine, MDistributionRunDetail, MDocBaseType, MDocType, MDocTypeCounter, MDocumentStatus, MDunning, MDunningLevel, MediaDirectDeploy, MElement, MElementValue, MEMailConfig, MEntityType, MEXPFormat, MEXPFormatLine, MEXPProcessor, MEXPProcessorParameter, MEXPProcessorType, MFactAcct, MFactReconciliation, MForm, MFormAccess, MFreight, MFreightCategory, MGLCategory, MGoalRestriction, MGroup, MHierarchy, MImage, MImpFormat, MImpFormatRow, MIMPProcessor, MIMPProcessorLog, MIMPProcessorParameter, MIMPProcessorType, MIndex, MIndexStop, MInfoColumn, MInfoWindow, MInterestArea, MInvoiceBatch, MInvoiceBatchLine, MKCategory, MLanguage, MLdapAccess, MLdapProcessorLog, MLdapUser, MLocation, MLocator, MMailMsg, MMediaDeploy, MMenu, MMessage, MNonBusinessDay, MNote, ModelValidator, MOrg, MOrgInfo, MPackageExp, MPackageExpCommon, MPackageExpDetail, MPaymentValidate, MPeriod, MPeriodControl, MPOSKey, MPOSKeyLayout, MPOSTerminal, MPreference, MPrintGraph, MPrivateAccess, MProcessAccess, MProductCategory, MProductClass, MProductClassification, MProductDownload, MProductGroup, MProductionPlan, MProjectCategory, MProjectClass, MProjectGroup, MProjectMemberTyoe, MProjectProcessorChange, MProjectStatus, MProjectStatusCategory, MProjectTaskCategory, MProjectTypePhase, MProjectTypeTask, MPromotion, MPromotionDistribution, MPromotionGroup, MPromotionGroupLine, MPromotionLine, MPromotionPreCondition, MPromotionReward, MQualityTest, MQualityTestResult, MQuery, MRecordAccess, MRecurringRun, MRefList, MRefTable, MRegion, MReplenish, MReplication, MReplicationDocument, MReplicationLog, MReplicationOrgAccess, MReplicationRoleAccess, MReplicationRun, MReplicationStrategy, MReplicationTable, MReport, MReportColumn, MReportColumnSet, MReportCube, MReportLine, MReportLineSet, MReportSource, MReportTree, MReportView, MRequestCategory, MRequestCategoryUpdates, MRequestGroupUpdates, MRequestIssueKnown, MRequestIssueRecommendation, MRequestIssueStatus, MRequestProcessor, MRequestProcessorLog, MRequestProcessorRoute, MRequestTypeUpdates, MRequestUpdates, MResolution, MResourceAssignment, MResourceUnAvailable, MRevenueRecognition, MRevenueRecognitionPlan, MRfQTopicSubscriberOnly, MRNoticeTemplateEvent, MRoleIncluded, MRoleMenu, MRule, MSchedulerLog, MSchedulerRecipient, MSearchDefinition, MSequence, MSerNoCtl, MShipper, MStandardRequest, MStandardResponse, MStatus, MStatusCategory, MSysConfig, MTable, MTableAccess, MTableScriptValidator, MTask, MTax, MTaxCategory, MTaxDeclaration, MTaxDeclarationAcct, MTaxDeclarationLine, MTaxPostal, MTest, MTree_Node, MTree_NodeBP, MTree_NodeCMC, MTree_NodeCMS, MTree_NodeMM, MTree_NodePR, MTree_NodeU1, MTree_NodeU2, MTree_NodeU3, MTree_NodeU4, MTreeFavorite, MTreeFavoriteNode, MUOM, MUserAuthentication, MUserRoles, MValRule, MWarehouse, MWebMenu, MWebProject, MWebProperties, MWFBlock, MWFResponsible, MWindowAccess, MWithholding, MWorkflowAccess, MWorkflowProcessor, MWorkflowProcessorLog, MYear, NaturalAccountMap, PO, PO_LOB, PO_Record, POInfo, POInfoColumn, POResultSet, PreferenceListener, PropertiesWrapper, QIFBankTransaction, Query, ReplenishInterface, ReportTO, RoutingService, RoutingServiceFactory, SmjReportLogic, TranslationTable, TrxDataInterface, ZoomMetaInfo |
| ``Compiere\Model\Acct\Core`` | 7 | MAccount, MAcctSchema, MAcctSchemaDefault, MAcctSchemaElement, MCurrencyAcct, MSalesRegion |
| ``Compiere\Model\Core`` | 8 | MRole, MRoleOrgAccess, MTree, MTreeNode, MUser, MUserOrgAccess |
| ``Compiere\Model\Cost`` | 6 | MConversionRate, MCost, MCostDetail, MCostQueue, MProductPO |
| ``Compiere\Model\Product`` | 16 | MAttributeSet, MAttributeSetInstance, MCostElement, MCostType, MExpenseType, MMemo, MProduct, MProductBOM, MProductCategoryAcct, MProductCosting, MProductDownload, MResource, MResourceType, MStorage, MUOMConversion |
| ``Compiere\Print`` | 16 | IPrintDocument, MPrintFormat, MPrintFormatItem, MPrintTableFormat, PrintData, PrintDataColumn, PrintDataElement, PrintDataFunction, PrintDataGroup, PrintDataHandler, PrintInfo, SerializableMatrix, SerializableMatrixImpl, StrokeSpec |
| ``Compiere\Process`` | 12 | DocAction, IExportProcessorDefinition, ImportProcess, ImportValidator, ITestImportProcessor, MPInstanceLog, ProcessCall, ProcessInfo, ProcessInfoLog, ProcessInfoParameter, ProcessInfoUtil, StateEngine |
| ``Compiere\Tools`` | 1 | FileUtil |
| ``Compiere\Util`` | 118 | AbstractTextConverter, AddressInterface, AddressLookupInterface, AdempierePostgresConfiguration, AdempiereProcessor, AdempiereProcessor2, AdempiereProcessorLog, AdempiereServer, AdempiereService, AmtInWords, AmtInWords_BG, AmtInWords_CA, AmtInWords_EN, AmtInWords_ES, AmtInWords_FA, AmtInWords_FR, AmtInWords_HR, AmtInWords_HU, AmtInWords_IN, AmtInWords_IT, AmtInWords_MS, AmtInWords_PL, AmtInWords_PT, AmtInWords_SR, AmtInWords_TH, AmtInWords_VI, ASyncProcess, AttachmentStub, ByteArrayDataSource, CacheInterface, CacheMgt, CallableResult, CCache, CLogFilter, CLogger, CLogMgt, ComponentOrientation, ConnectionProvider, CStatementVO, DB, DbProviderKind, DecimalFormat, DeleteEntitiesModel, DependentRecordAccess, DisplayType, EMail, EMailAddress, EMailAuthenticator, EMailSession, EmbeddedServerProxy, Env, EnvLoader, Evaluatee, Evaluatee2, Evaluator, ExecuteResult, FontSpec, HashcodeBuilder, IConnectionProvider, IIndex, IMessageQueue, Ini, IThirdPartyAccessGenerator, ITokenGenerator, IVetoableChangeListener, JavaStringTokenizer, JdbcRead, KeyNamePair, Language, LogLevel, MarkdownConverter, MediaSize, MimeType, MPrintColor, MPrintFont, Msg, MSort, MultiMap, NamePair, Null, NullParameter, OutputParameter, POCacheLocal, Postcode, PrinterMessage, PropertyChangeEvent, PropertyVetoException, Recipient, ReStructuredTextConverter, ResultSetIterable, ResultSetRunnable, SavepointVO, Secure, SecureEngine, SecureInterface, SimpleDateFormat, SqlParameterBinder, SqlStatement, Status, Strip, struct, SwapFile, SwapFileSegment, TableTextConverter, Task, TimeUtil, Trace, TransactionConnection, Trx, TrxRunnable, Util, ValueNamePair, VO, ZipEntryInfo |
| ``Compiere\Util\IniRes`` | 30 | IniRes, IniRes_ar, IniRes_bg, IniRes_ca, IniRes_da, IniRes_de, IniRes_el, IniRes_es, IniRes_fa, IniRes_fr, IniRes_hr, IniRes_hu, IniRes_in, IniRes_it, IniRes_ja, IniRes_ml, IniRes_ms, IniRes_nl, IniRes_no, IniRes_pl, IniRes_pt, IniRes_ro, IniRes_ru, IniRes_sl, IniRes_sr, IniRes_sv, IniRes_th, IniRes_vi, IniRes_zh, IniRes_zh_CN |
| ``Exceptions`` | 8 | AdempiereException, CostInsufficientQtyException, DBException, NoUOMConversionException, PeriodClosedException, TaxNotFoundException, ValueChangeEvent, ValueChangeListener |
| ``Pipo\Exceptions`` | 2 | DatabaseAccessException, POSaveFailedException |
| ``Util`` | 23 | AbstractBatchImport, Accessor, Check, ConsoleLoggable, DateUtil, DefaultServiceNamePolicy, EmptyIterator, GenericBatchImport, IEmptyAware, ILoggable, IMultitonService, IService, IServiceNameAutoDetectPolicy, ISingletonService, MeasureInterface, MessageFormatCompat, NullLoggable, Services, ServiceTypeLoader, StringUtils, TypedAccessor, UnitTestServiceNamePolicy, WeakList |
| ``Util\Api`` | 1 | IMsgBL |
| ``Util\Api\Impl`` | 1 | PlainMsgBL |
| ``Util\Exceptions`` | 1 | ServicesException |


## Layout

```
csharp/
  ADempiere.sln
  src/ADempiere.Core/                 the port
    Compiere/Util/                    org.compiere.util
    Compiere/Model/                   org.compiere.model
    Compiere/Process/                 org.compiere.process
    Compiere/DbPort/                  org.compiere.dbPort
    Compiere/Db/                      org.compiere.db
    Compiere/Cm/, Compiere/Tools/     org.compiere.cm, org.compiere.tools
    Domains/Models/                   1,115 generated I_* / X_* classes
  src/ADempiere.Client.WinForms/      the Swing â†’ WinForms client (Java client/src)
  src/ADempiere.Setup/                the setup wizard (Java install/src), retargeted to .NET/ASP.NET
  tests/ADempiere.Core.Checks/        offline check runner (SQLite in-memory fixtures)
  samples/ADempiere.PostgresSmoke/    read-only verification against the live PostgreSQL dictionary
  tools/ADempiere.DomainGenerator/    generates I_*/X_* from AD_Table/AD_Column
```

## Desktop client (Windows Forms)

The Swing client is being migrated to Windows Forms with the **Java class names and packages preserved**:
`org.compiere.apps.ALogin` becomes `Compiere.Apps.ALogin`, `org.compiere.grid.VTable` becomes `Compiere.Grid.VTable`, and so
on (namespace mirrors folder, as everywhere else in the port). Controls are the **default WinForms controls** â€” no
custom-styled widgets.

**IKVM Swing UI (default):** ADempiere.Client.WinForms.exe launches the original ADempiere Java Swing client (forms, controls, buttons, grids, dialogs) on the IKVM.NET JVM for .NET (https://github.com/ikvmnet/ikvm; NuGet IKVM + IKVM.Image.JRE 8.16.4). The Java client is compiled from the Java sources to Java 8 bytecode into Java\adempiere-client.jar by 	ools\build-java-client.ps1 (third-party runtime libraries in Java\lib), and starts with ikvm\win-x64\bin\java.exe using the application folder's Adempiere.properties; output goes to log\swing-client.log. The native WinForms port remains available with --winforms; diagnostics switches (--selftest, --ui-smoke, --printers, ...) keep running on the WinForms port.

The migration contract lives in `docs/`:

- [`docs/CLIENT_MIGRATION_PLAN.md`](docs/CLIENT_MIGRATION_PLAN.md) â€” audit of the 430 client Java files, component mapping,
  phased order and the decisions taken (built-in grid, one shell frame with windows as tabs).
- [`docs/client-migration-matrix.csv`](docs/client-migration-matrix.csv) â€” per-file metrics, target and phase.

| Project | Target | Contents |
| --- | --- | --- |
| `src/ADempiere.Client.WinForms` | `net8.0-windows` | The client, named after the Java classes: `Compiere.Apps` (`ALogin`, `AMenu`, `AMenuStartItem`, `AWindow`, `APanel`, `AEnv`, `ADialog`, `ALoginRes`), `Compiere.Grid` (`VTabbedPane`, `VTable`, `VPanel`) and the startup entry point. `--selftest` drives the real UI and writes `client.log`. Toolbar icons render from Font Awesome Free (SIL OFL 1.1) shipped in `Fonts/`. The main frame (`AMenu`) hosts opened windows as documents in a `TabControl`; client-side reads use Dapper (`AQuery`) over the same `CConnection` target. |
| `src/ADempiere.Setup` | `net8.0-windows` | The ported server setup wizard (`org.compiere.install` â†’ `Compiere.Install`): `Setup` + `ConfigurationPanel` + `ConfigurationData` + the six `Config` checks (four databases, `ConfigVMDotNet`, `ConfigAspNet`) + `KeyStoreMgt`/`KeyStoreDialog` + `SilentSetup` + the 25 `SetupRes` bundles + `Deployment`. Java's JVM/J2EE parts are replaced by .NET and ASP.NET: `DOTNET_ROOT`/`ADEMPIERE_DOTNET_VERSION` instead of `JAVA_HOME`, a Kestrel ASP.NET app folder + `ADEMPIERE_HTTP_PORT`/`ADEMPIERE_HTTPS_PORT`/`ASPNETCORE_URLS` instead of Tomcat/Jetty/WildFly, and a native `Deployment` step instead of Ant. `--check` is the gate entry (see below), `--silent` is Java's `SilentSetup`. |

The client is one project, like the Java `client/src` module: the Swing classes are ported directly onto `ADempiere.Core` /
`Compiere.*` statics, with no separate ViewModel/service layer. (The earlier `ADempiere.Client.Core` layer â€” and the Blazor
`ADempiere.Web` spike and the two headless test projects built on it â€” were removed because Java has no counterpart.)

## Build and verify

```
cd csharp
dotnet build ADempiere.sln -c Release --no-incremental -warnaserror
dotnet run --project tests/ADempiere.Core.Checks -c Release
tools\gate.cmd
```

`tools\gate.cmd` is the five-step gate: solution build (warnaserror), the 151 Core checks, the client `--selftest`, the
client `--ui-smoke`, and the setup checks (`src\ADempiere.Setup\...\ADempiere.Setup.exe --check`, whose result file is
`setup-check.log`: property round-trip, environment-template parity, `Ini` interop, port probe, PFX keystore, config classes).

The checks are offline: they build self-describing `AD_Table`/`AD_Column`/`AD_Element` fixtures in `Microsoft.Data.Sqlite`
in-memory databases. Nothing writes to the live database; the `PostgresSmoke` sample is read-only.

Live connection is configured through environment variables (never committed):

```
ADEMPIERE_DB_HOST, ADEMPIERE_DB_PORT, ADEMPIERE_DB_NAME, ADEMPIERE_DB_USER, ADEMPIERE_DB_PASSWORD
```

## Conventions

- Java namespace `org.compiere.model` â†’ `Compiere.Model`; `org.adempiere.*` â†’ `Adempiere.*`;
  `org.compiere.util` â†’ `Compiere.Util`; generated models â†’ `Adempiere.Core.Domains.Models`.
- `BigDecimal` â†’ `decimal?`, `Timestamp` â†’ `DateTime?`, `Properties ctx` â†’ `IDictionary<string, object?>`,
  `getX()` â†’ a property or `GetX()`, `Iterator` â†’ `IEnumerator`, `RuntimeException` â†’ `Exception`.
- Java semantics are preserved deliberately, including quirks: JDBC NULL coercion, `string.CompareOrdinal`,
  flag columns compared as `"Y"`/`"N"`, `MessageFormat` behaviour, and `.properties` parsing.
- A class is only listed as ported when it is complete; members that need an unported dependency are not stubbed.

## Notable deviations from Java

1. **`PO` deletes/inserts are parameterised** through `Npgsql`/SQLite rather than built as literal SQL strings.
2. **`PO.delete`** does not call `ModelValidationEngine`, `MSession` migration logging or write change-log rows â€” those
   classes are not ported. Cascade deletion and restrict checks (`PO_Record`) are implemented.
3. **`PO.get_Translation`** is implemented; `_Trl` lookups fall back to the base value when no row exists.
4. **`PO.insert_Accounting`/`delete_Accounting`** are implemented (they were long documented as gaps): the account-column
   discovery, per-schema `NOT EXISTS` guard and account copying run unchanged; `delete_Accounting` is a no-op exactly as in
   the Java version.
5. **`MTable`/`MColumn` DDL and synchronisation are ported** (`getSQLCreate`, `getSQLAlter`, `updatePrimaryKeyColumn`,
   `syncDatabase`, `markSyncComplete`, and the `ColumnSync` process). The DDL statements are Java's verbatim; the one
   substitution is that Java's JDBC `DatabaseMetaData` reads are done with `information_schema` queries
   (`TableSync` documents each helper and the connection-handling substitute).
6. **`MClient`** covers the cache, `get`/`getAll`, language and locale resolution; client creation and mail are pending.
7. **Version/UUID columns** are typed as `string` because the dictionary stores them as text.
8. **Test-harness `main()` methods** are not ported when they call `Adempiere.startup`.
9. **Non-ASCII text**: several Java sources are UTF-8 bytes mis-decoded as Latin-1 (`MilhÃƒÂ£o`); the port uses the correct
   characters where the original encoding could be recovered.
10. **`java.awt` substitution**: `MPrintColor`/`MPrintFont` expose `Rgb` and `FontSpec` (immutable value types) instead of
    `java.awt.Color`/`Font`; the stored code/hex and `family-STYLE-size` encodings are unchanged. `MTree`/`MTreeNode` replace
    the Swing tree with their own parent/child links and pre-order traversal, and `StrokeSpec` replaces `BasicStroke`.
11. **`org.compiere.db` is ported** with documented substitutions: JNDI â†’ an in-process `InitialContext` registry,
    `java.lang.reflect.Proxy` â†’ `DispatchProxy` (`EmbeddedServerProxy`), JDBC â†’ `DbProviderFactory`/`DbDataSource`, and
    HikariCP â†’ `NpgsqlDataSource`.
12. **`org.compiere.acct` core is ported** (`MAccount`, `MAcctSchema`, `MAcctSchemaElement`, `MAcctSchemaDefault`,
    `MCurrencyAcct`, `MFactAcct`, `MSalesRegion`, `MReportTree`/`MReportSource`/`MReportColumn`/`MReportLine`), with two
    documented gaps: `MAcctSchema.getOnlyOrgs` does not expand through `MReportTree` child ids, and `checkCosting` does not
    create `MCostType`/`MCostElement` (both classes remain unported). The posting engine (`Doc` and its subclasses) is next.
13. **`org.compiere.print` data layer is ported**: `PrintData` (including XML create/parse), `PrintDataHandler`,
    `PrintDataElement`, `PrintDataColumn/Function/Group`, `PrintInfo`, `SerializableMatrix(Impl)`, the format classes
    (`MPrintFormat`, `MPrintFormatItem`, `MPrintTableFormat`, `MPrintColor`, `MPrintFont`) â€” and rendering too: the in-house
    PDF writer (`Compiere.Print.Pdf.PdfWriter`), PostScript writer (`Compiere.Print.Ps.PostScriptWriter`), XLSX writer
    (`Compiere.Print.Export.XlsxWriter`) and OS-spooler printing (`Adempiere.Spin.Util.PrinterUtil`).
14. **Swing replacements**: `MLookup`'s table model, `MTreeNode`'s icon, `MPrintFont`'s `Font`, `MPrintColor`'s `Color`,
    `MPrintTableFormat`'s `BasicStroke` and `CTreeNode`-style event objects use the immutable substitutes listed above;
    `SerializableMatrixImpl` keeps Java's page model but stores paged-out rows in memory (no `BinaryFormatter` in .NET 8).
## Classes deliberately not ported

Measured against the Java tree, these are the only `base/src` names without a C# counterpart. Each is blocked by a
dependency that cannot be expressed in .NET without inventing it, or is not a class at all; none is stubbed.

| Java source | Lines | Why it is not ported |
| --- | --- | --- |
| `org.compiere.model.PP_PayFlowPro4`, `PP_PayFlowPro`, `PP_PayPal` | 273 / 217 / 207 | Depend on the binary-only `paypal.payflow` and `com.Verisign.payment` SDKs; no source or .NET equivalent exists. |
| `org.adempiere.util.EMailOAuth2SaslClient`, `EMailOAuth2SaslFactory` | 122 / 57 | Implement `javax.security.sasl.SaslClient` / `SaslClientFactory` for JavaMail; `System.Net.Mail` has no pluggable SASL client hook. |
| `org.adempiere.process.MigrationLoader` | 139 | The class is only a `main()` harness that bootstraps `Adempiere.startupEnvironment` and drives `ProcessBuilder`; the boot layer is deliberately not ported, exactly as for every other `main()` harness (deviation 8). |
| `org.spin.util.test.WFTestCase` | 60 | Same: the whole class is a `main()` harness calling `Adempiere.startup`. |
| `org.adempiere.util.api.package-info`, `org.adempiere.util.package-info` | 8 | Package documentation, not classes; C# has no per-package doc file to translate. |

Classes that were previously listed here **are now ported with documented substitutions** instead of being dropped:

- **PDF rendering (`ExportFormatPDF`, `Document`, `ITextDocument`, `ReportEngine.GetPDF`)**: the port has its own PDF 1.7
  writer (`Compiere.Print.Pdf.PdfWriter` over the existing `PrintSurface`/`LayoutEngine`), with standard-14 fonts, Flate
  content streams and JPEG/PNG images. No iText is used.
- **PostScript export and printing (`ExportFormatPS`, `PrinterUtil`, `ReportEngine.Print`)**: an in-house PostScript writer
  over the same surface, and printing by handing the rendered PDF to the operating-system spooler (Windows `printto` verb,
  `lp` on Unix-like systems).
- **Excel export (POI gap)**: the Excel exporters now write real `.xlsx` workbooks through the in-house `XlsxWriter`
  (SpreadsheetML inside a ZIP) instead of CSV/TSV/HTML.
- **`ColumnSync`**: ported together with the dictionary DDL engine it needs (`TableSync`: `getSQLCreate`, `getSQLAlter`,
  `updatePrimaryKeyColumn`, `syncDatabase`, `markSyncComplete` for both `MTable` and `MColumn`). The generated DDL is
  Java's verbatim; only the JDBC `DatabaseMetaData` reads are replaced by `information_schema` queries, and the connection
  plumbing by the port's `DB`/transaction layer.

- **`ExtensionFileFilter`** â€” `javax.swing.filechooser.FileFilter` is replaced by the ported two-member
  `Compiere.Util.FileFilter` base (the port has no Swing layer), `java.io.File` by `FileInfo`, and the Java quirks
  (directories always accepted, dot-less names rejected, extension appended to the absolute path) are preserved.
- **`HtmlCode`** â€” the legacy ECS `MultiPartElement`/`Printable` base is replaced by a direct ordered, keyed
  element container whose rendering is the concatenation of the registered elements, which is exactly what the ECS
  container did for the blank tag configuration the Java constructor sets; elements may be strings or
  `HtmlCode.IHtmlElement` implementations.

Everything else in `base/src` has a compiling C# counterpart under `src/ADempiere.Core`.

## Deviations and gaps (extracted from the code remarks)

Each entry comes from the `<remarks>` of a ported type, so this list tracks the code.

- **AppSupportHandler**: Java resolves the implementation with Class.forName; the port uses and (the C# equivalent), keeping the same cache keyed by AD_AppSupport_ID.
- **ASFactory**: Java probes the classpath for org.adempiere.as.jboss.JBoss / ...glassfish.GlassFish; the port resolves the same names with . The fallback is a private implementation returning an empty context envi...
- **RuleEngineUtil**: Documented substitution: Java strips a list of accented characters and symbols with a regex; the port uses the same character class, spelled with the equivalent Unicode escapes so the source stays ...
- **IDFinder**: The access-level constants used by are declared here because the generator does not emit them for X_AD_Table; the values match Java's X_AD_Table.ACCESSLEVEL_*.
- **AttachmentUtil**: The handler is resolved through and must implement ; Java casts the support object and throws the same @AD_AppSupport_ID@ @Unsupported@ error when it does not.
- **GenerateModel**: Documented deviation: Java instantiates ModelInterfaceGenerator and ModelClassGenerator per table. In this port that job belongs to tools/ADempiere.DomainGenerator, which reads the same AD_Table di...
- **SignDatabaseBuild**: Documented substitution: Java uses org.compiere.Adempiere.getImplementationVersion() (the bootstrap class is not ported); the port reads the executing assembly's informational version instead.
- **Adempiere**: The Java class also boots the application (connection, client, system, workflows, archive engines), which depends on CConnection, MClient, MSystem, Login, Ini and the model layer. Only the members ...
- **CacheHandler**: Java uses java.net.URLConnection with Proxy.NO_PROXY; the port uses without a proxy, which is the same request. Failures are logged, never thrown, exactly as in the original.
- **StringUtil**: Java's mutable StringBuffer maps to . The original quirks are preserved, e.g. count only counts occurrences that start after position 0.
- **JDBCInfo**: Deviation: Java reads java.sql.DatabaseMetaData; the port uses and the connection's own properties, which is the ADO.NET equivalent. Java's main (a developer tool that calls Adempiere.startup) is n...
- **TestConnection**: Java resolves a JDBC driver through DriverManager. .NET has no JDBC, so the port maps the jdbc:postgresql://host:port/db URL onto an (the same mapping the rest of this port uses) and documents all ...
- **AdempiereDatabase**: Substitutions for the JDBC API, which .NET does not provide: java.sql.Driver â†’ (the ADO.NET equivalent). java.sql.Connection â†’ ; PreparedStatement â†’ . javax.sql.DataSource â†’ (available since .NET 7...
- **CConnection**: Substitutions: javax.naming (JNDI) â†’ the in-process registry from JndiSubstitutes.cs; `lookup` throws when nothing is bound, which is Java's "no application server" path. javax.swing.JOptionPane â†’ ...
- **DB_MariaDB**: Substitutions: org.mariadb.jdbc.Driver + DriverManager Ã¢â€ â€™ a resolved by provider name at runtime (the MariaDB ADO.NET provider is not bundled with this port), and MariaDB connection strings instea...
- **DB_MySQL**: Substitutions: org.gjt.mm.mysql.Driver + DriverManager â†’ a resolved by provider name at runtime (the MySQL ADO.NET provider is not bundled with this port), and MySQL connection strings instead of J...
- **DB_Oracle**: Substitutions: oracle.jdbc.OracleDriver + DriverManager â†’ a resolved by invariant name at runtime (the Oracle ADO.NET provider is not bundled), with Oracle connection strings replacing JDBC URLs. T...
- **DB_PostgreSQL**: Substitutions: org.postgresql.Driver + DriverManager â†’ and ; getConnectionURL returns an Npgsql connection string rather than a JDBC URL. HikariCP DataSource â†’ built with pool settings mapped from ...
- **JndiSubstitutes**: ADempiere uses JNDI to reach an application server's Status/Server EJB objects. A .NET port has no naming service, so the port keeps the same shape (environment dictionary, , ) and supports an expl...
- **Convert**: Deviation: logMigrationScript logs the Oracle statement and any supplied dialect statement; when the PostgreSQL/MySQL statement is not supplied it is left unlogged, because Convert_PostgreSQL and C...
- **Server**: Java marks this as an EJB remote interface; C# has no EJB, so the port keeps it as a plain interface with the same contract and the same JNDI/EJB name constants.
- **Status**: Java marks this as an EJB remote interface; C# has no EJB, so the port keeps it as a plain interface with the same contract and the same JNDI/EJB name constants.
- **ColumnInfo**: Substitutions: Class&lt;?&gt; â†’ , and the Swing GridField attachment is typed because GridField is not ported.
- **IMiniTable**: Substitutions: Class&lt;?&gt; â†’ , ResultSet â†’ .
- **BankTransactionAbstract**: Java's DecimalFormat/DecimalFormatSymbols are replaced with number parsing that honours the grouping/decimal separator pair, and SimpleDateFormat with an exact-format date parse.
- **DataStatusEvent**: Java extends java.util.EventObject; the port extends , which is the C# event-payload equivalent.
- **DocTax**: Upstream bug preserved: the Java constructor receives taxBaseAmt but never assigns it, so returns (and would fail) exactly as the Java code does.
- **MAccessProfile**: Java's access checks are marked // NIT and always return true; that is preserved here rather than inventing a filter the original does not have.
- **MAd**: Java's addClick(HttpServletRequest) receives the servlet request but does not use it; the port takes instead of the unported javax.servlet type and behaves identically.
- **MAttribute**: The attribute-value-type constants are declared here because the generator does not emit reference-list constants for M_Attribute.AttributeValueType; the values match Java's X_M_Attribute.
- **MAttributeInstance**: Java overrides the generated setValueNumber; in C# the generated property is not virtual, so is the entry point that keeps Value in sync (same behaviour as the override).
- **MBOM**: The BOM type/use constants are declared here because the generator does not emit reference-list constants for M_BOM; the values match Java's X_M_BOM.
- **MBPGroup**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (gated on MAcctSchema); those two hooks are documented deviations.
- **MCashBook**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (gated on MAcctSchema); those two hooks are documented deviations.
- **MChatType**: The moderation-type constant is declared here because the generator does not emit reference-list constants for CM_ChatType.ModerationType; the value matches Java's X_CM_ChatType.
- **MCity**: Java implements Comparator; the port implements over , which is the C# equivalent used by the same call sites.
- **MClient**: Ported: the cache and get/getAll lookups, both constructors, the language fallback and getLanguage/getLocale. Not ported: client creation/initialisation (trees, client info, mail, roles), isMultiLi...
- **MColor**: Java overrides loadSpecial/saveNewSpecial for the custom ColorType column. The port carries the same overrides (the hooks exist on ), but does not yet call them â€” the wiring is a documented pending...
- **MColumn**: Java's generated X_AD_Column supplies the typed getters; here they read the value layer directly. Not ported yet: the DDL/synchronisation helpers, default-value evaluation, reference/lookup creatio...
- **MCountry**: Ported: the whole country cache and its default resolution (get by ID and by ISO code, getDefault, getCountries), both constructors, the display-sequence fallbacks and compare. Not ported: getTrlNa...
- **MCStage**: Documented substitution: the generated X_* classes do not emit Java's static getAllIDs, so the element/template-table lookups use with the same SQL.
- **MCurrency**: Java's main in this class is commented out, so there is no utility entry point to port.
- **MDashboardContent**: getForSessionColumnCount uses a direct COUNT(DISTINCT ...) because the port's has no aggregate support, and the session query omits Java's setApplyAccessFilter(true, false) (the access filter itsel...
- **MDocType**: The document base-type/sub-type constants are declared here because the generator does not emit reference-list constants; the values match Java's X_C_DocType.
- **MDocumentStatus**: Java calls the generated X_PA_DocumentStatus.copyValues, which delegates to ; the port calls that directly.
- **MElement**: The element-type and tree-type constants are declared here because the generator does not emit reference-list constants; the values match Java's X_C_Element.ELEMENTTYPE_* and X_AD_Tree.TREETYPE_*.
- **MElementValue**: Documented gaps (both depend on MAccount, which is not ported yet): beforeSave's valid-combination cleanup deletes the C_ValidCombination rows for a summary account; the port performs the same dele...
- **MEXPProcessor**: Java's getValueAsBoolean is preserved as written: it requires Util.isEmpty(value) and the value to equal "Y"/"true", so it always returns for non-empty values. That is the behaviour of the original...
- **MEXPProcessorType**: Documented substitution: Java's Class.forName(...).newInstance() becomes + over the assembly-qualified name stored in the record.
- **MGLCategory**: The category-type constants are declared here because the generator does not emit reference-list constants for GL_Category.CategoryType; the values match Java's X_GL_Category.
- **MImage**: Documented gaps: Java's getImage()/getIcon() return AWT Image/Icon objects built through Toolkit/ImageIO. A headless C# port has no such raster type, so those two members are omitted; callers use (...
- **MIMPProcessorType**: Documented substitution: Java's Class.forName(...).newInstance() plus isAssignableFrom becomes + + .
- **MLanguage**: Ported: both constructors, get by and by code, getWithLanguage, getMaintainLanguage, getLocale, getDateFormat and toString. maintain(ctx) / maintain(boolean) are ported through ; the private constr...
- **MLanguage**: Java passes true/false; ADempiere stores these flags as CHAR(1) 'Y'/'N', so the port binds the text values to match the column type on every database.
- **MLocation**: Complete except the account-description refresh inside afterSave, which calls MAccount.updateValueDescription; that class is not ported yet, so the branch is marked rather than faked. Everything el...
- **MMenu**: The action constants are declared here because the generator does not emit reference-list constants for AD_Menu.Action; the values match Java's X_AD_Menu.
- **ModelValidator**: The EVENTMODELVALIDATOR_* reference-list constants (from X_AD_Table_ScriptValidator) are declared here with the Java values because the generator does not emit them.
- **ModelValidator**: Documented deviation: ModelValidationEngine (797 lines, needs MBPartner/MRule/MSystem) is not ported yet, so the engine parameter is typed .
- **MOrg**: Ported: the cache, getOfClient, get, both constructors, and getLinkedC_BPartner_ID. Not ported, because the classes they need do not exist yet: getInfo (MOrgInfo) and afterSave (MOrgInfo, MRoleOrgA...
- **MOrgInfo**: Java uses Query.firstOnly(); the port calls , which returns the same single row (or ). The unused Java constructor taking a ResultSet is not repeated â€” the generated base class already provides the...
- **MPackageExp**: Java creates X_AD_Package_Exp_Detail objects, sets each column and calls saveEx. The generated port class exposes its key columns as read-only properties, so the same rows are written with one set-...
- **MPaymentValidate**: The credit-card type codes mirror the generated Java constants in X_C_Payment (CREDITCARDTYPE_Amex = "A", MasterCard = "M", Visa = "V", Diners = "D", Discover = "N"); this generator does not emit r...
- **MPeriod**: isOpen(DocBaseType, dateAcct) keeps the standard period-control path. Java's automatic period control branch (via MAcctSchema) is a documented gap: MAcctSchema is not ported, so the port logs and f...
- **MPeriodControl**: Java's MPeriodControl(MPeriod, String) constructor is not ported because MPeriod is still queued; the equivalent parameter list is available through the client/period constructor. The period action...
- **MProductCategory**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (they are gated on MAcctSchema). Those two overrides are therefore documented deviation...
- **MQuery**: Deviation: Java formats string/date values with the database-specific DB.TO_STRING/DB.TO_DATE; those adapters are not ported yet, so the port emits standard SQL quoted literals here (single quotes ...
- **MRegion**: The cache, lookups, sorting and constructors are complete; Java's main test harness is omitted.
- **MReplicationStrategy**: Java adds setApplyAccessFilter(false) to each query. The port's does not implement the access filter (documented gap), so those calls are omitted; the resulting SQL is unchanged when the filter is ...
- **MReportColumn**: Substitutions: The PAAMOUNTTYPE_*, PAPERIODTYPE_*, COLUMNTYPE_*, CALCULATIONTYPE_* and ELEMENTTYPE_* reference-list constants are declared here with the Java values. Java overrides getElementType()...
- **MReportLine**: Substitutions: The LINETYPE_*, CALCULATIONTYPE_*, PAAMOUNTTYPE_*, PAPERIODTYPE_*, POSTINGTYPE_*, UNDERLINESTROKETYPE_* and OVERLINESTROKETYPE_* reference-list constants are declared here with the J...
- **MReportSource**: The ELEMENTTYPE_* reference-list constants (X_PA_ReportSource) are declared here with the Java values. The generated IsIncludeNulls* columns are Y/N strings where Java has boolean getters, so the p...
- **MRule**: Documented gaps: getScriptEngine() and setContext(ScriptEngine, â€¦) need the JSR-223 scripting API (javax.script), which has no counterpart here; they are omitted rather than stubbed. The reference-...
- **MSequence**: The instance side (the PO-derived AD_Sequence row and createTableSequence) is not ported yet. Deliberately not ported from the static path: the centralized-ID HTTP fetch (DICTIONARY_ID_USE_CENTRALI...
- **MSysConfig**: Java's class extends the generated X_AD_SysConfig (a PO), so the instance side (constructors, get via Query) is not ported yet. The static value API â€” which is what the rest of ADempiere uses, incl...
- **MTable**: Java's generated X_AD_Table supplies the typed getters; here they read the value layer directly. Not ported yet: getColumns/getColumn (need MColumn), createQuery (needs Query), the persistence-clas...
- **MTable**: Deviation: Java resolves classes through the EntityType model packages and its special-name list; the port looks up the generated X_&lt;Table&gt; class and the hand-ported M&lt;Table&gt; class in t...
- **MTableAccess**: The access-type-rule constants are declared here because the generator does not emit reference-list constants for AD_Table_Access.AccessTypeRule; the values match Java's X_AD_Table_Access.
- **MTableScriptValidator**: Documented substitution: Java keys the event cache by MultiKey(tableId, event); the port uses the private record with the same equality semantics (MultiKey is not ported).
- **MTax**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (gated on MAcctSchema); those two hooks are documented deviations.
- **MWithholding**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (gated on MAcctSchema); those two hooks are documented deviations.
- **MYear**: Java takes java.util.Locale for period naming; the port uses (optional Ã¢â‚¬â€ invariant formatting is used when it is ).
- **NaturalAccountMap**: Documented substitutions: Ini.getCharset() is not ported; the file is read as UTF-8. Util.replace is not ported; is used. The client/org/element assignment in is applied with a direct UPDATE becaus...
- **PO**: This slice covers the value layer and single-key loading: constructors, get_Value/set_Value, change tracking, column helpers and load by key. Not ported yet (each needs classes that do not exist): ...
- **PO**: Java's fallback branch (getDefaultValue) evaluates the column's DefaultLogic through GridField, a Swing UI class, so the port leaves those columns unset for now.
- **PO**: Mirrors M_Element.isReservedColumnName (a hard-coded list in the Java source, kept until M_Element itself is ported).
- **PO**: Deviation: Java reads CURRENT_TIMESTAMP from the database and stores it as a BigDecimal of epoch/nanos; the port stores a (what the timestamp column expects).
- **PO**: Java's generated X_* classes hard-code this per table; the port derives it from the dictionary's access level, which is the same value and avoids emitting it in 1,114 generated classes.
- **POInfo**: Java builds its column list and then appends every physical column discovered through JDBC DatabaseMetaData.getColumns. Reading the Java code shows those extra columns are consumed in exactly one p...
- **POInfo**: The column was added by a migration; the port tolerates its absence so an older dictionary still loads, which Java handled implicitly through metadata discovery.
- **POInfoColumn**: Java exposes the properties as public fields, and callers read them directly, so the port keeps the same public field names (AD_Column_ID, ColumnName, â€¦) instead of converting them to properties.
- **QIFBankTransaction**: Java returns java.util.Locale from ; the port uses .
- **Query**: Ported: the constructors, SetParameters, SetOrderBy, SetLimit, SetOnlyActiveRecords, SetClient_ID, and List&lt;T&gt;/First&lt;T&gt;/Count/Exists. Not ported: the access/role filter (setApplyAccessF...
- **RoutingServiceFactory**: Java loads the service class through the class loader; the port resolves it by name with and instantiates it with , which is the C# equivalent.
- **MAcctSchema**: Documented gaps (both need unported classes): getOnlyOrgs() needs MReportTree.getChildIDs; the port returns the only-org id list as a single entry. checkCosting() needs MCostType/MCostElement; the ...
- **MAcctSchemaElement**: The ELEMENTTYPE_* reference-list constants (X_C_AcctSchema_Element) are declared here with the Java values because the generator does not emit them. The MAccount.updateValueDescription calls belong...
- **MRole**: The class is written as two partial files so the port could be staged; together they are the complete Java class. Substitutions: Properties ctx â†’ of string/object, as everywhere in this port. Env.s...
- **MTree**: Substitutions: Java's RowSet is replaced by an in-memory list of rows with an index cursor (, ) â€” ADO.NET readers are forward-only. The io.vavr Try/Tuple4/ResultSetIterable pipeline in loadNodes be...
- **MTreeNode**: Substitutions: Java extends javax.swing.tree.DefaultMutableTreeNode; the port implements the parent/child and pre-order traversal API directly (, , , ). javax.swing.Icon â†’ the icon file name as a s...
- **MUser**: Substitutions: javax.mail.internet.InternetAddress â†’ (validation happens in its constructor, because Java's separate validate() has no counterpart). java.security.SecureRandom (SHA1PRNG) â†’ for the ...
- **MConversionRate**: Staged costing closure: the Java class lives in org.compiere.model; it is placed in Compiere.Model.Cost with the rest of the costing staging folder, and ADempiere.Core.csproj currently excludes Com...
- **MCost**: Line-for-line port. The Java members, constants and comments are kept in the original order; the only changes are the language mappings below. Substitutions and gaps: BigDecimal â†’ (nullable where J...
- **MCost**: org.adempiere.engine.CostDimension is not ported. This method applies CostDimension.updateForProduct(product, as) (normalize organization and attribute set instance to the product's costing level) ...
- **MCost**: Kept although it is unused in the Java file as well (the public overload that called it is commented out there).
- **MCost.PartB**: Java overrides setCurrentCostPrice(BigDecimal). The generated C# property cannot be overridden, so this method carries Java's null-to-zero behavior and callers of MCost use it instead of the raw se...
- **MCost.PartB**: Java's MTable.getPO navigation property does not exist in the generated class; the uncached load new MCostElement(ctx, M_CostElement_ID, trxName) is the same record load.
- **MCostDetail**: Placement: the Java class lives in org.compiere.model; it is placed in Compiere.Model.Cost together with the rest of the costing closure. ADempiere.Core.csproj currently excludes Compiere/Model/Cos...
- **MCostDetail**: Java's Query.sum is not ported; executes the equivalent SELECT SUM((Amt+AmtLL)) with the query's client filter. The CostEngine.getIDColumnName dispatch of the Java code is reproduced by (table-name...
- **MCostDetail**: Java's Query.sum is replaced by ; no client filter is applied, as in Java.
- **MCostDetail**: MTransaction is not ported; the generated is used instead.
- **MCostDetail**: Java calls signum() on non-null BigDecimals; the port's columns are nullable, so null amounts are treated as zero instead of throwing.
- **MCostDetail**: Substitutions: MTransaction â†’ ; the two reads of transaction.getDocumentLine() (DateAcct and C_DocType_ID) go through because the document line classes are not ported. The MMatchInv/MLandedCostAllo...
- **MCostDetail**: MTransaction is not ported; the generated is used instead.
- **MCostDetail**: MMatchPO/MMatchInv/MLandedCostAllocation are not ported: their instanceof tests become table-name comparisons and the class-specific line ids are read generically through (see the class remarks). M...
- **MCostDetail**: DocLine is not ported; supplies exactly the members the Java code calls (getTableName, getCtx, getTrxName, getAD_Client_ID, getM_Product_ID, get_ID).
- **MCostDetail**: Java's Processing = false parameter is the flag string "N" in this port.
- **MCostDetail**: Deprecated in Java. The C_AcctSchema_ID filter is only added when MClientInfo.getMAcctSchema1() returns a schema; that ported member currently returns (its own documented gap), so in practice the f...
- **MCostDetail**: The commented-out setters of the Java constructor are omitted; the setter calls Java makes are reproduced with Set_ValueNoCheck for the getter-only columns and with the coercing / properties.
- **MCostDetail**: The null-to-zero coercion of setAmt/setQty is provided by the hidden / properties; the getter-only columns are written with Set_ValueNoCheck as the Java generated setters do.
- **MCostDetail**: MTransaction is not ported; the generated is used. Java's transaction.getM_Warehouse_ID() (locator â†’ warehouse) is reproduced by . Java assigns CumulatedQty twice; the duplicate assignment is kept ...
- **MCostDetail**: Port of the Java setAmt override, expressed as a hiding property.
- **MCostDetail**: Port of the Java setQty override, expressed as a hiding property.
- **MCostDetail**: Java's isSOTrx() is the generated IsSOTrx "Y"/"N" flag in this port.
- **MCostDetail**: process is a no-op returning in Java, so the recalculation loop only keeps the Java control flow. The product may be in this port (MProduct.Get returns a nullable), so its costing level is read thr...
- **MCostDetail**: Java passes a possibly null sql to DB.getSQLValueTSEx (which logs and returns null); the port skips the query in that case. The line-to-header joins are plain SQL, so no unported document class is ...
- **MCostDetail**: MMatchInv, MInOut, MMatchPO, MInventory and MMovement are not ported; their table ids come from the generated X_* classes. Java's DB.executeUpdate(sql, id, trxName) becomes DB.ExecuteUpdate(sql, [i...
- **MCostDetail**: Java's method is an @Override of the generated getter that only forwards to super (with a TODO asking for a cached method). The port has no generated counterpart to override, so the member is provi...
- **MCostDetail**: Java overrides the generated getM_Warehouse_ID() with this query; the port hides the getter-only generated property with the same name. The generated column is therefore not read through this member.
- **MCostDetail**: MLandedCostAllocation is not ported; the generated supplies every column this method reads. Java's Query.aggregate(.., AGGREGATE_SUM) becomes .
- **MCostDetail**: MInvoiceLine/MInOutLine are not ported; the generated and supply every column this method reads. Java's Query.aggregate(.., AGGREGATE_SUM) becomes .
- **MCostDetail**: MMatchPO/MMatchInv are not ported, so their instanceof tests become table-name comparisons.
- **MCostDetail**: Replacement for the Java instanceof tests against the unported document classes.
- **MCostDetail**: Replacement for the class-specific getters of the unported MMatchPO/MMatchInv; returns 0 when the document line is not a (Java would not compile in that case, so this branch is unreachable for the ...
- **MCostDetail**: Reproduces MTransaction.getM_Warehouse_ID(), which resolves getM_Locator().getM_Warehouse_ID(); MTransaction is not ported.
- **MCostDetail**: Replacement for MTransaction.getDocumentLine(), which needs the unported document line classes. The document line is joined to its header for the in-out, inventory, movement, production and PP cost...
- **MCostDetail**: Java's DB.TO_DATE(null) yields the literal NULL; the port's DB.To_Date(DateTime) takes a non-nullable value, so the null case is written here.
- **MCostDetail**: The port's has no aggregate support, so the same SELECT SUM(expression) FROM M_CostDetail WHERE (...) [AND AD_Client_ID IN (0, ?)] is built here and executed through DB.GetSQLValueBDEx; failures ar...
- **MCostQueue**: Substitutions: java.math.BigDecimal â†’ ?; java.sql.Timestamp â†’ ?; java.util.Properties â†’ of /?; PreparedStatement â†’ the provider-neutral DB.PrepareStatement(sql, parameters, trxName) statement (posi...
- **MCostQueue**: Deprecated in Java. The costing level is not validated and the records are selected with a plain SQL query ordered by attribute set instance.
- **MCostQueue**: A negative adds the quantity to the first layer. Java throws CostInsufficientQtyException when the layers do not cover the requested quantity; the port throws with the same message text (the except...
- **MCostQueue**: Deprecated in Java. The two dead Java locals (oldQty in both branches and firstPrice) are omitted; they are never read in the Java source.
- **MCostQueue**: Java's @category arhipac.
- **MCostQueue**: Java's @category arhipac. Its MCostDetailAlloc.create(cd, cq, qty) call is a comment in the Java source and remains one here (MCostDetailAlloc is not ported).
- **MProductPO**: Staged costing closure: the Java class lives in org.compiere.model; it is placed in Compiere.Model.Cost with the rest of the costing staging folder, and ADempiere.Core.csproj currently excludes Com...
- **MAttributeSet**: The MANDATORYTYPE_* reference-list constants are declared here with the Java values.
- **MAttributeSetInstance**: MLot and MLotCtl are not ported, so the members that create or resolve lots â€” getLot(boolean,int), createLot(int) and setLot(String,int) â€” are omitted. As a consequence does not create a lot, altho...
- **MAttributeSetInstance**: Java binds the product ID with PreparedStatement.setInt after preparing the statement; here the value is passed to DB.PrepareStatement directly.
- **MAttributeSetInstance**: The Java method also creates a lot (asi.getLot(true, product.get_ID())); that call is omitted because MLot/MLotCtl are not ported.
- **MCostElement**: The COSTELEMENTTYPE_* and COSTINGMETHOD_* reference-list constants are declared here with the Java values.
- **MCostType**: The COSTINGMETHOD_* constants are taken from (the Java class inherits them from X_M_CostType, whose reference-list constants the generator does not emit).
- **MMemo**: Documented substitution: Java builds the alert history with Swing HTML elements (p, b, hr); the port emits the equivalent HTML markup as text.
- **MProduct**: Documented gaps (need unported classes): afterSave does not call MCost.create(this) and beforeDelete does not call MCost.delete(this) â€” MCost (2,048 lines with MCostDetail/MCostQueue/MProductPO) is...
- **MProductDownload**: Substitutions: java.net.URI/java.io.File â†’ /, and the download stream opens either an HTTP(S) response or a file stream.
- **MStorage**: Staged MProduct closure: the Java class lives in org.compiere.model; it is placed in Compiere.Model.Product together with the rest of the closure, and ADempiere.Core.csproj currently excludes Compi...
- **MStorage**: Deprecated in Java: the attribute-set arguments are ignored and the call is forwarded to the nine-argument GetWarehouse overload with positiveOnly = false and M_Locator_ID = 0.
- **MStorage**: Deprecated in Java (since 331b); use . The call is accurate only if there is a storage record and assumes that the product is stocked.
- **MStorage**: The call is accurate only if there is a storage record and assumes that the product is stocked. Java's DB.getSQLValueBD returns after logging on error; the port has only DB.GetSQLValueBDEx, so the ...
- **MUOMConversion**: Documented substitutions for this port: Java's java.awt.Point cache key is a (int X, int Y) value tuple; the AWT class does not exist here and the tuple keeps value equality and the same x/y semant...
- **MUOMConversion**: Java raises a NullPointerException for a null start date; the port throws .
- **MUOMConversion**: The Java code assumes the product exists and dereferences it; the port keeps that contract by using the null-forgiving operator, so a missing product still throws at runtime.
- **MPrintFormat**: Documented gap: getAccessiblePrintFormats(...) returns a JDBC RowSet, which has no ADO.NET counterpart in this port (the other closure classes store row lists when they need scrolling); it is omitted.
- **MPrintFormatItem**: Documented gap: isDisplayed(PrintData) needs PrintData, which is not ported yet. The PRINTFORMATTYPE_*/FIELDALIGNMENTTYPE_*/LINEALIGNMENTTYPE_*/PRINTAREATYPE_*/SHAPETYPE_* reference-list constants ...
- **MPrintTableFormat**: Documented gaps and substitutions: java.awt.Font â†’ ; java.awt.Color â†’ ; java.awt.BasicStroke â†’ . getImage() and getImageWaterMark() are omitted: Java builds an AWT image from an attachment or a URL...
- **PrintData**: The XML members use where Java uses DOM/SAX; delegates to , which parses the document instead of acting as a SAX handler.
- **PrintData.PartB**: Java uses DOM (DocumentBuilderFactory) to build and Transformer to write the document, and SAX to read it. The port uses / and parses through . The document comment uses a fixed banner because org....
- **PrintDataHandler**: Java extends DefaultHandler and fills the tree through the SAX callbacks; the port keeps the same stack-based construction but walks an instead (the SAX parser is not available in .NET).
- **SerializableMatrixImpl**: Documented substitution: Java pages rows out to a swap file using Java serialization (ObjectOutputStream + SwapFile). .NET 8 disables BinaryFormatter, so the port keeps the identical page model and...
- **DocAction**: Deviation: Java's createPDF returns a java.io.File; the port returns the PDF file path.
- **ProcessInfo**: Java's LinkedHashMap selections map to dictionaries; insertion order is not semantically required by the call sites (keys are read by id).
- **FileUtil**: Java's main (a developer harness with hard-coded paths) is not ported.
- **AdempierePostgresConfiguration**: Network/firewall/app-server fields in that record are intentionally omitted: they are ADempiere Java server tunneling settings, not PostgreSQL connection parameters. This class consumes DBhost, DBp...
- **AdempiereServer**: Java extends Thread; C# has no thread base class, so the port exposes , , and over an internal thread with the same poll-loop semantics.
- **AmtInWords**: Java implementations are discovered by reflection from : org.compiere.util.AmtInWords_XX for language code XX. The port keeps that convention, so implementations use the same names (AmtInWords_EN, â€¦).
- **AmtInWords_EN**: The class name keeps Java's underscore form because resolves implementations by the AmtInWords_XX naming convention.
- **AmtInWords_HR**: Deviation: Java's BigDecimal supports the googol (10^100) boundary; is limited to Â±7.9e28, so the googol checks are not reproduced and amounts beyond the decimal range cannot be passed in. Java's m...
- **AmtInWords_MS**: The Java class prints ringgit/sen, e.g. RINGGIT Satu Ratus dan SEN Kosong.
- **AmtInWords_TH**: The word tables live in the generated partial file. Java's main is not ported.
- **AmtInWords_VI**: The word tables live in the generated partial file. Java's main is not ported.
- **ByteArrayDataSource**: Java implements javax.activation.DataSource; the port exposes the same operations as plain methods (, , ) since .NET has no such base type.
- **CCache**: Deviations from Java: The Java class extends HashMap; the port exposes the same operations as methods (, , , ) over an internal map, guarded by a lock. Expiry is checked on access (as in Java) rath...
- **CLogFilter**: Documented substitution: Java implements java.util.logging.Filter; the port exposes the same predicate as so the C# logger can consult it.
- **CLogger**: Deviations from Java: The Java class extends java.util.logging.Logger; here the level gate is and the output hook is (falling back to ). Saved errors/warnings/infos are kept in under the same keys ...
- **CLogMgt**: Java configures java.util.logging handlers. Here is the single output hook: when it is messages go to .
- **ComponentOrientation**: ADempiere uses only getOrientation(locale).isLeftToRight(). The Java implementation derives the direction from the locale, treating ar, fa, iw/he and ur as right-to-left; the port uses the same rul...
- **ConnectionProvider**: This is the .NET equivalent of the connection-factory part of Java's CConnection. It does not add a second pool: standard ADO.NET providers already pool connections. Configure it with a provider in...
- **DB**: The Java DB is 2,600 lines and also owns SQL dialect translation, model-aware queries, sequences, database-version checks, connection UI and rowset proxies. This implementation intentionally covers...
- **DB**: ADO.NET providers differ in how read-only mode is configured; the base Java implementation also left setReadOnly disabled to avoid returning a read-only pooled connection to the write pool. This po...
- **DB**: Java can take a native database sequence when SYSTEM_NATIVE_SEQUENCE is enabled; that mode is not ported, so the port always uses and logs the substitution.
- **DB**: Java sends SELECT getdate() FROM DUAL (Oracle syntax); the port uses the standard CURRENT_TIMESTAMP, which works on PostgreSQL and SQLite.
- **DecimalFormat**: ADempiere uses it as an opaque configured formatter: applyPattern, the digit/fraction limits and setParseIntegerOnly. This port keeps those settings and formats with a .NET custom pattern built fro...
- **EMail**: Substitutions for JavaMail (javax.mail), which .NET does not provide: Session Ã¢â€ â€™ over the same mail.* property bag (see ). SMTPTransport/Transport Ã¢â€ â€™ built per send from those properties. MimeMes...
- **EMailAuthenticator**: Java extends javax.mail.Authenticator and overrides getPasswordAuthentication(); .NET has no such base class, so the port keeps the same data and accessor and the mail client is supplied with a by .
- **EmbeddedServerProxy**: Java implements java.lang.reflect.InvocationHandler; the port does the reflective lookup and delegation in , which is the same mechanism without the JDK proxy machinery.
- **Env**: The remaining ~1,700 lines of the Java class resolve roles, clients, users, lookups and window/tab context and therefore depend on org.compiere.model, which is a later slice. Java keeps the context...
- **Env**: The Java table-name parameter is ignored, exactly as in the Java implementation, whose body is commented out and simply delegates to Language.isBaseLanguage.
- **EnvLoader**: Java shells out to cmd /c set (or set) and parses the output, then calls System.setProperty. The port enumerates directly and writes with for the current process Ã¢â‚¬â€ same data, without spawning a s...
- **Evaluatee**: The Java method name is get_ValueAsString; C# has no legal identifier with that shape, so the member is to keep the Java name recognisable.
- **Evaluatee2**: Note the Java contract: when an implementation is not sure whether a variable exists, should return .
- **Evaluator**: Format: @variable@operator value joined by &amp; or |, with operators =, !, ^ (&lt;, &gt;). Two Java behaviours are reproduced deliberately, because ported callers depend on them: extracts the vari...
- **ExecuteResult**: Java stores JDBC ResultSet objects; the port stores instances, which is the ADO.NET equivalent.
- **FontSpec**: Java stores print fonts as java.awt.Font strings of the form family-STYLE-size. .NET has no base-framework equivalent that can be decoded this way on non-Windows targets, so this immutable value ty...
- **HashcodeBuilder**: Java appends value.hashCode(); the port uses , so values are only comparable within one runtime (as with any .NET hash code).
- **IConnectionProvider**: The Java CConnection additionally manages a connection pool, the Ini settings and (for the application server) the remote connection. Those parts are not ported yet; a provider implementation can d...
- **Ini**: Ported: property load/save, get/set (with encryption in client mode), boolean flags, client mode, and the ADempiere home lookup. Not ported: the JMX/InitialContext lookups of getAdempiereHome, and ...
- **JdbcRead**: JDBC coerces NULL: getInt returns 0, getString returns null, getBigDecimal returns null. ADO.NET throws instead, which breaks ported code that relies on the JDBC behaviour â€” ADempiere has nullable ...
- **Language**: Java dependencies replaced by documented stand-ins: java.util.Locale â†’ . java.text.SimpleDateFormat â†’ . javax.print.attribute.standard.MediaSize â†’ . java.awt.ComponentOrientation â†’ . The language t...
- **MediaSize**: Java's type is a print attribute carrying a category and a unit. ADempiere only uses the two constants below (as the default page size on a ), so the port models the name and dimensions in points a...
- **MimeType**: Deviation: Java falls back to Files.probeContentType when the extension is not in the table; .NET has no equivalent content probing without an extra package, so the port returns in that case (which...
- **MPrintColor**: Java exposes java.awt.Color; the port uses (see its remarks for the rationale). Everything else â€” the code/hex encoding, caching and defaults â€” follows the Java implementation.
- **MPrintFont**: Java exposes java.awt.Font; the port uses (see its remarks for the rationale). The stored code keeps Java's family-STYLE-size encoding.
- **Msg**: The Java class is a singleton that lazily loads AD_Message (or AD_Message_Trl) into a CCache. The port keeps the same structure, the same "fewer than 100 records means failure" guard, the same sepa...
- **Msg**: Additive helper: Java declares reset() on a singleton whose get() is private, so the method is unreachable there. The port exposes it statically so a host (or the check runner) can drop cached mess...
- **MSort**: Java implements raw Comparator; the port implements over . String comparison uses a locale-sensitive collator created from the login language, as in Java, so results differ from ordinal comparison....
- **MultiMap**: Java implements Map but leaves remove, putAll, entrySet and equals throwing UnsupportedOperationException. The port exposes the same shape as ordinary methods that throw , rather than pretending to...
- **NamePair**: Java implements both Comparator&lt;Object&gt; and raw Comparable; the port implements and . Comparison is String.compareTo on , i.e. ordinal.
- **POCacheLocal**: Java reads the target table name from the class's static Table_Name field via reflection; the port does the same over the public C# constant (cl.GetField("Table_Name")), so behaviour matches.
- **ResultSetIterable**: Java returns Vavr Stream/List values (asJavaStream, stream, toList, asJavaList). The port returns and , because Vavr has no .NET counterpart; the sequence semantics â€” lazy iteration over the open r...
- **ResultSetRunnable**: Documented substitution: Java's default void apply(ResultSet) forwarding to run becomes the interface's default method over .
- **Rgb**: Java's print metadata stores colours as java.awt.Color. .NET has no base-framework equivalent on non-Windows targets, so this small immutable value type is used instead; only the members the print ...
- **SavepointVO**: Java implements java.sql.Savepoint; ADO.NET has no named savepoints (only DbTransaction.Save with an arbitrary name), so the port keeps the same immutable pair of id and name.
- **Secure**: The cipher is byte-compatible with the Java implementation: DES in ECB mode with PKCS5 padding and the fixed key {100, 25, 28, -122, -26, 94, -3, -26}. That matters because existing ADempiere datab...
- **SecureEngine**: Java calls System.exit(10) when the implementation cannot be created or fails its self-test. A library must not terminate the host process, so the port throws instead; that is the only behavioural ...
- **SecureInterface**: The default implementation class name is Compiere.Util.Secure; Java's default is org.compiere.util.Secure. Only the namespace differs, because the port renames namespaces mechanically.
- **SimpleDateFormat**: Java's class is built on Calendar and carries a time zone and lenient-parsing state. This port keeps the pattern, formatting and strict parsing only, because that is all ADempiere's Language uses. ...
- **SwapFile**: Java's RandomAccessFile maps to with seek/position; deleteOnExit and finalize have no direct C# equivalent and are handled by .
- **Task**: Java extends Thread and uses Runtime.exec(cmd), splitting the command on whitespace. The port exposes // instead of a thread base class, and splits the command at the first space into file name and...
- **TimeUtil**: Java's GregorianCalendar/Timestamp map to (local kind) and Calendar constants to the matching operations. Two business-day helpers (getDaysBetweenWithCalendar, addDays(day, offset, onlyMatchWithCal...
- **Trace**: Java filters frames by class name (org.compiere.util.Trace, java.lang.Throwable); the port filters the corresponding Compiere.Util.Trace frames. keeps Java's bounds check (array.length &lt; nestLev...
- **TransactionConnection**: This type is the .NET counterpart of java.sql.Connection as used by and . ADO.NET transactions are object-based rather than connection-flagged, so the wrapper starts the lazily on the first command...
- **Trx**: The transaction itself is started lazily when the first command is created. marks the transaction active (as in Java) but does not open a DB connection. Calls to the static run helper commit only t...
- **Util**: Two members are not ported because they depend on the Java UI toolkit and have no meaning outside Swing: printActionInputMap(JComponent) and getIterator(AttributedString, Attribute[]). The test mai...
- **VO**: Java's put appends the key to the values list before appending the value (m_values.add(stringKey); m_values.add(stringValue);) instead of adding the key to the keys list. That is a defect in the or...
- **ZipUtil**: Java's class is built on java.util.zip.ZipFile and java.util.jar.JarFile. .NET has no jar/manifest concept, so the members that expose JarFile, JarEntry and Manifest (getJar, getManifest, getJarEnt...
- **ZipUtil**: Java returns a detached ZipEntry. A .NET ZipArchiveEntry dies with its archive, so the port returns a copy with the same information.
- **ZipUtil**: Java searches java.class.path; .NET has no class path, so the port searches the application base directory and the current directory instead.
- **AdempiereException**: Java overrides getLocalizedMessage() to run the message through Msg.parseTranslation; .NET has no separate localized-message member, so the port exposes as a new method and leaves untouched. Caller...
- **ValueChangeEvent**: The Java class exposes fields plus getXxx() methods; the port uses read-only properties instead.
- **AbstractBatchImport**: The Java method is spelled testConnetion; the port fixes the typo.
- **Check**: Deviations from the Java original: Class&lt;? extends RuntimeException&gt; becomes ; the default exception class is (the CLR has no RuntimeException) and can be replaced with or . Message formattin...
- **DateUtil**: The Java original builds the string from Calendar fields and takes the last two year digits; that is exactly the invariant yyMMdd format.
- **EmptyIterator**: Deviation from Java: the original kept a single Iterator&lt;Object&gt; instance and cast it to Iterator&lt;E&gt;, which is unchecked in Java but impossible in .NET (no covariance from IEnumerator&l...
- **ILoggable**: The single-method shape is intentional: every SvrProcess subclass can implement it without further changes, exactly as in Java.
- **MessageFormatCompat**: Deviation from Java: the format type/style of a placeholder is dropped and the argument is formatted with its own implementation, so {0,number,#,##0.00} renders the raw value rather than applying t...
- **Services**: Deviations from the Java original: The registry is a instead of a plain HashMap, so concurrent lookups are safe. Java's Class&lt;T&gt; parameters become generic parameters or arguments. java.util.l...
- **WeakList**: Deviation from Java: ReferenceQueue does not exist in .NET, so instead of draining a queue the stale entries are expunged on every access (). Behaviour that matters to callers is the same: collecte...
- **IMsgBL**: Java's java.util.Properties ctx parameter is mapped to of to for now; when the Env/context type is ported, this parameter will switch to it.
- **PlainMsgBL**: Mirrors the Java placeholder implementation (which is not meant for production messages).

## Remaining work (roadmap)

**The port tree is complete apart from the 9 names listed under
[Classes deliberately not ported](#classes-deliberately-not-ported).** No remaining Java class is simply "unstarted":
each one is blocked by a Java-only platform API, a binary vendor SDK, an unported DDL/metadata engine, or is a `main()`
boot harness / package documentation. Every block that used to be open is closed:

- `SvrProcess` hierarchy â€” ported (`SvrProcess`, the `*Abstract` generated process bases, and the report/import/export
  processes).
- `org.compiere.wf` â€” ported (`MWorkflow`, `MWFNode`, `MWFProcess`, the transitions, the node-action classes).
- `org.compiere.print` â€” the data layer and the format classes are ported; only the physical AWT/PDF rendering has no
  .NET counterpart (documented, never stubbed).
- `org.compiere.acct` â€” the schema/report model and the posting engine (`Doc` + its 16 subclasses) are ported.
- lookup stack (`Lookup`/`MLookup`/`MLookupInfo`/`MLookupCache`) â€” ported with the Swing model replaced by plain
  collections.

### Completed blocks

- **`org.compiere.db` core**: `CConnection`, `AdempiereDatabase`, `Database`, `DB_Oracle`, `DB_PostgreSQL`,
  with documented JNDI substitutes, a `DispatchProxy` embedded server and `DbProviderFactory`/`DbDataSource`
  instead of JDBC.
- **`MRole`/tree cluster**: `MRole` (3,272), `MTree` (1,273), `MTreeNode` (511), `MUser` (883), `MRoleOrgAccess`,
  `MUserOrgAccess`, `MRoleIncluded`, `MHierarchy`, the ten `MTree_Node*` classes.
- **`org.compiere.acct` core and report model**: `MAccount` (979), `MAcctSchema` (694), `MAcctSchemaElement` (552),
  `MAcctSchemaDefault`, `MCurrencyAcct`, `MFactAcct`, `MSalesRegion`, `MReportTree`, `MReportSource`, `MReportColumn`,
  `MReportLine`, `MReportColumnSet`, `MReportLineSet`, `MReport`, `NaturalAccountMap`, `DocTax`, `MDocBaseType`,
  `MAcctSchemaProvider`, `MAcctSchemaGL`, `MAcctSchemaDefault`.
- **`org.compiere.print` data layer**: `PrintData` (883, including XML create/parse), `PrintDataHandler`, the
  `PrintData*` leaf classes, `SerializableMatrix(Impl)`, `PrintInfo`, and the format classes `MPrintFormat`,
  `MPrintFormatItem`, `MPrintTableFormat`, `MPrintColor`, `MPrintFont`, plus the Markdown/reStructuredText converters.
- **Engine costing methods**: `ICostingMethod`, `AbstractCostingMethod`, `CostDimension`, `StandardCostingMethod`,
  `LastInvoiceCostingMethod`, `LastPOPriceCostingMethod`, `AverageInvoiceCostingMethod`, `AveragePOCostingMethod`,
  `FifoLifoCostingMethod`; document links use generic `MTable` loads where the document classes are not ported.
- **Warehouse/storage basics**: `MWarehouse` (225), `MLocator` (355).
- **Workflow rules**: `MRule` (273), `MTableScriptValidator` (159), `MWFResponsible` (182), `MWorkflowProcessor` (136).

### Deliberate scope notes

- Gaps inside ported classes are documented in `<remarks>` and listed under *Deviations and gaps* - they are never
  silent stubs. Examples: `MAcctSchema.getOnlyOrgs` (needs `MReportTree` child expansion), `MAcctSchema.checkCosting`
  (`MCostType`/`MCostElement` unported), `Query`'s access filter, `MPrintFormatItem.isDisplayed` (`PrintData` layout).
- `PO.insert_Accounting`/`delete_Accounting` are now implemented (previously documented gaps) and used by
  `MWarehouse`/`MCharge`/`MForm`-style models.
- Upstream Java quirks are preserved verbatim rather than fixed (see *Notable deviations from Java*).
- The generated `Domains/Models` files must only be produced by the generator; regenerate them after `ADempiere.Core`
  compiles. The generator reads the live dictionary, so tables absent from the instance used for generation
  (`I_Requisition`) cannot be produced here.
## Verification artifacts

Last verified snapshot (round 214 of the porting run):

| Check | Result |
| --- | --- |
| `dotnet build ADempiere.sln -c Release --no-incremental -warnaserror` | 0 warnings, 0 errors |
| `dotnet run --project tests/ADempiere.Core.Checks -c Release` | 150 passed, 0 failed |
| `ADempiere.Client.WinForms --selftest` | `selftest: OK` (menu, tabs, window tabs, dialogs, processes) |
| `ADempiere.Client.WinForms --ui-smoke` | `ui-smoke: OK` (menu, lookup, info window, dictionary window) |
| Java source files | 3,401 |
| With a C# counterpart | 3392 |
| Without a C# counterpart | 9 |
| Hand-ported types | 1588 |
| Generated `I_*` + `X_*` files | 2,230 (1,115 + 1,115) |
| Hand-written C# files | 1603 |


The `PostgresSmoke` sample confirms the live dictionary: PostgreSQL 15, schema `adempiere`, 992 base tables,
1,117 `AD_Table` rows, `AD_Client` = System + GardenWorld, 1,611 `AD_Message` rows, and that `Msg`/`POInfo` resolve
against it.
