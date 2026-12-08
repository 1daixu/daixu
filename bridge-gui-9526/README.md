# bridge-gui-9526 (sanitized demo)

Hotel front-desk ID card bridge, sanitized for public sharing.

Original: a C# WinForms program that reads Chinese ID cards with a 精伦 iDR210 reader and posts guest data to a hotel all-in-one terminal for police-network upload.

This public copy has all internal IP addresses, internal file paths, and personal data removed:
- Terminal / PMS IPs are replaced with `YOUR_TERMINAL_IP`, `YOUR_PMS_PC_IP`, etc.
- `config.txt` is not included; copy `config.example.txt` to `config.txt` and fill in your own terminal IP.
- `leaders.txt` / `persons.txt` (guest / leader lists) are not included.
- The original internal README is not included.

## Files

- `BridgeGui9526.cs` — main window, floating window, clipboard / leaders UI
- `IdCardReader.cs` — 精伦 iDR210 reader
- `CardScanSender.cs` — guest data structure
- `FaceboxSender9526.cs` — JSON POST to the terminal
- `build_gui9526.bat` — build with csc.exe on Windows 7 / .NET Framework 4.0
- `config.example.txt` — copy to `config.txt` and set your terminal IP

## Build

On Windows, double-click `build_gui9526.bat`. It produces `BridgeGui9526.exe`.

You will also need the ID card reader DLLs (`sdtapi.dll`, `SavePhoto.dll`) from your reader vendor, placed next to the exe.

## Note

This is a sanitized demo copy. The production version running at the front desk keeps its real terminal IP and guest lists in local config files only, never in a public repo.
