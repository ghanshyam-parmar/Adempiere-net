@echo off
REM  The six-step gate for the ADempiere C# port. Fails fast: the first non-zero exit stops the run.
REM  Usage: tools\gate.cmd        (from csharp\)
REM  The client-side checks and the login smoke test project were removed with ADempiere.Client.Core
REM  (the framework-free ViewModel/service layer Java does not have); the desktop client is verified by
REM  its own --selftest and --ui-smoke runs below.
setlocal
set ROOT=%~dp0..
pushd "%ROOT%"

echo [1/6] building the solution (warnaserror)
dotnet build ADempiere.sln -c Release --no-incremental -warnaserror || goto :failed
echo [2/6] core checks
dotnet run --project tests\ADempiere.Core.Checks -c Release || goto :failed
echo [3/6] client self-test (menu, tabs, window tabs, dialogs, processes, report print)
set EXEDIR=src\ADempiere.Client.WinForms\bin\Release\net8.0-windows
if exist "%EXEDIR%\log" rmdir /s /q "%EXEDIR%\log"
"%EXEDIR%\ADempiere.Client.WinForms.exe" --selftest
if errorlevel 1 goto :failed
findstr /c:"selftest: OK" "%EXEDIR%\log\client*.log" >nul || goto :failed
"%EXEDIR%\ADempiere.Client.WinForms.exe" --printers
if errorlevel 1 goto :failed
"%EXEDIR%\ADempiere.Client.WinForms.exe" --report-print "%EXEDIR%\win-report.prn"
if errorlevel 1 goto :failed
if not exist "%EXEDIR%\win-report.prn" goto :failed
del /q "%EXEDIR%\win-report.prn"
"%EXEDIR%\ADempiere.Client.WinForms.exe" --report-print "%EXEDIR%\win-report-bad.prn" "No Such Printer"
if not errorlevel 1 goto :failed
if exist "%EXEDIR%\win-report-bad.prn" goto :failed
if exist "%EXEDIR%\log" rmdir /s /q "%EXEDIR%\log"
"%EXEDIR%\ADempiere.Client.WinForms.exe" --java-window 123 "%EXEDIR%\java-window.png"
if errorlevel 1 goto :failed
if not exist "%EXEDIR%\java-window.png" goto :failed
findstr /c:"java-window: OK" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"menus=7 toolbar=30" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"menuActions=58 hidden=[Lock|Script|WinSize]" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"keys F1=Help F2=New F4=Save F5=Refresh F11=Report F12=Print Shift+F2=Copy Ctrl+D=DeleteSelection Alt+Left=Parent Esc=Ignore" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"editors combos=12 rightAligned=7 dates=1" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"java-window: help html=31262 h2=16 hasWindow=True" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"java-window: find fields=38" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"after FindQuery rows=1 status='Find query: C_BPartner: Value = Standard'" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"after FindQuery cleared rows=17" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"after New+Save rows=18 status='Missing mandatory:" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"after Ignore rows=17 status='Undo changes'" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"after ZoomAcross targets=6 status='ZoomAcross'" "%EXEDIR%\log\client*.log" >nul || goto :failed
del /q "%EXEDIR%\java-window.png"
echo [4/6] ui smoke (menu, lookup, info window, dictionary window)
if exist "%EXEDIR%\log" rmdir /s /q "%EXEDIR%\log"
"%EXEDIR%\ADempiere.Client.WinForms.exe" --ui-smoke
if errorlevel 1 goto :failed
findstr /c:"ui-smoke: OK" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"primaryGridRows=18" "%EXEDIR%\log\client*.log" >nul || echo WARNING: info window rows not 18
echo [5/6] setup checks (properties round-trip, env template parity, ini, port probe, keystore, configs)
set SETUPEXEDIR=src\ADempiere.Setup\bin\Release\net8.0-windows
if exist "%SETUPEXEDIR%\setup-check.log" del /q "%SETUPEXEDIR%\setup-check.log"
"%SETUPEXEDIR%\ADempiere.Setup.exe" --check --template "src\ADempiere.Setup\AdempiereEnvTemplate.properties"
if errorlevel 1 goto :failed
findstr /c:"setup-check: OK" "%SETUPEXEDIR%\setup-check.log" >nul || goto :failed
echo [6/6] application server (gRPC host: startup, status, cacheReset, process, postImmediate)
set SERVEREXEDIR=src\ADempiere.Server\bin\Release\net8.0
if not exist "%SERVEREXEDIR%\Adempiere.properties" copy /y "Adempiere.properties" "%SERVEREXEDIR%\Adempiere.properties" >nul
set SERVERLOG=%TEMP%\adempiere-server-gate.log
if exist "%SERVERLOG%" del /q "%SERVERLOG%"
if exist "%SERVEREXEDIR%\log" rmdir /s /q "%SERVEREXEDIR%\log"
start "adempiere-server-gate" /min cmd /c ""%SERVEREXEDIR%\Adempiere.Server.exe" --port 47199 --seconds 150 > "%SERVERLOG%" 2>&1"
:: Give the host time to boot the Core and start Kestrel.
ping -n 18 127.0.0.1 >nul
"%SERVEREXEDIR%\Adempiere.Server.exe" --probe http://127.0.0.1:47199 > "%TEMP%\adempiere-server-probe.log" 2>&1
if errorlevel 1 (findstr /c:"probe:" "%TEMP%\adempiere-server-probe.log" & goto :failed)
findstr /c:"probe: status ok=True" "%TEMP%\adempiere-server-probe.log" >nul || goto :failed
findstr /c:"probe: cacheReset ok=True" "%TEMP%\adempiere-server-probe.log" >nul || goto :failed
findstr /c:"server: grpc listening" "%SERVERLOG%" >nul || goto :failed
:: Client half: CConnection.getServer() must resolve the gRPC proxy and answer through it.
if exist "%EXEDIR%\log" rmdir /s /q "%EXEDIR%\log"
"%EXEDIR%\ADempiere.Client.WinForms.exe" --grpc-client-probe http://127.0.0.1:47199
if errorlevel 1 goto :failed
findstr /c:"grpc-client: server=ServerGrpcProxy" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"grpc-client: appsServerOK=True" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"grpc-client: OK" "%EXEDIR%\log\client*.log" >nul || goto :failed
:: Remote SQL transport: the DB layer runs through the server's gRPC SQL relay (scalar, reader, parameters, transaction, savepoint).
if exist "%EXEDIR%\log" rmdir /s /q "%EXEDIR%\log"
"%EXEDIR%\ADempiere.Client.WinForms.exe" --grpc-sql-probe http://127.0.0.1:47199
if errorlevel 1 goto :failed
findstr /c:"grpc-sql: provider=PostgreSQL via gRPC" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"grpc-sql: tx count after savepoint rollback -> 1" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"grpc-sql: OK" "%EXEDIR%\log\client*.log" >nul || goto :failed
:: Thin client: the full UI self-test with every SQL statement relayed over gRPC (ADEMPIERE_GRPC_URL).
if exist "%EXEDIR%\log" rmdir /s /q "%EXEDIR%\log"
set ADEMPIERE_GRPC_URL=http://127.0.0.1:47199
"%EXEDIR%\ADempiere.Client.WinForms.exe" --selftest
set ADEMPIERE_GRPC_URL=
if errorlevel 1 goto :failed
findstr /c:"selftest: database=PostgreSQL via gRPC" "%EXEDIR%\log\client*.log" >nul || goto :failed
findstr /c:"selftest: OK" "%EXEDIR%\log\client*.log" >nul || goto :failed
:: The server host must have written its own log file (log\<date>_N.log, isClient=false naming).
dir /b "%SERVEREXEDIR%\log\*.log" >nul 2>nul || goto :failed
:: Wait for the host to reach its --seconds budget and flush the log (up to 120 s).
set WAITSTOP=0
:waitstop
findstr /c:"server: stopped" "%SERVEREXEDIR%\log\*.log" >nul 2>nul && goto :serverstopped
set /a WAITSTOP+=1
if %WAITSTOP% GEQ 120 goto :failed
ping -n 3 127.0.0.1 >nul
goto :waitstop
:serverstopped
:: The flushed server log must contain the lifecycle lines written through the ported CLogFile.
findstr /c:"server: grpc listening" "%SERVEREXEDIR%\log\*.log" >nul || goto :failed
findstr /c:"server: stopped" "%SERVEREXEDIR%\log\*.log" >nul || goto :failed
echo GATE GREEN
popd
exit /b 0

:failed
echo GATE FAILED
popd
exit /b 1