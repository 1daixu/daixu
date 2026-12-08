@echo off
set CSC=%windir%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if exist bridge.ico (
  "%CSC%" /nologo /platform:x86 /target:winexe /win32icon:bridge.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:BridgeGui9526.exe BridgeGui9526.cs IdCardReader.cs CardScanSender.cs FaceboxSender9526.cs
) else (
  "%CSC%" /nologo /platform:x86 /target:winexe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:BridgeGui9526.exe BridgeGui9526.cs IdCardReader.cs CardScanSender.cs FaceboxSender9526.cs
)
if exist BridgeGui9526.exe (
  echo Build OK: BridgeGui9526.exe
) else (
  echo Build FAILED
)
pause
