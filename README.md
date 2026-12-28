# QmiPhone

Native Windows WinUI 3 Phone & SMS dialer for Qualcomm QMI cellular modems (calls, contacts, SMS, call history, tray background mode). Works on any Windows device exposing a Qualcomm QMI modem interface.

## Downloads
Grab prebuilt `QmiPhone-arm64.zip` from [Releases](../../releases).

## Build from Source
Requires .NET SDK (Windows App SDK / WinUI 3):
```powershell
dotnet publish src/app/CerroPhone.csproj -c Release -r win-arm64 --self-contained true
```
