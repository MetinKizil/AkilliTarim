; Akıllı Zeytin Tarlası kurulum betiği (Inno Setup 6)
; Önce uygulamayı yayımlayın:
;   dotnet publish AkilliTarim.UI -c Release -r win-x64 --self-contained true -o yayin
; Sonra derleyin:  ISCC.exe kurulum\AkilliZeytinTarlasi.iss
; Yayın klasörü farklıysa: ISCC.exe /DKaynak="C:\yol\yayin" kurulum\AkilliZeytinTarlasi.iss

#ifndef Kaynak
  #define Kaynak "..\yayin"
#endif
#define UygulamaAdi "Akıllı Zeytin Tarlası"
#define Surum "1.0"

[Setup]
AppId={{6B1E2F4A-3C5D-4E7F-9A0B-1C2D3E4F5A6B}
AppName={#UygulamaAdi}
AppVersion={#Surum}
AppPublisher=Muhammed Metin Kızıl
DefaultDirName={autopf}\{#UygulamaAdi}
DefaultGroupName={#UygulamaAdi}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\Kurulum
OutputBaseFilename=AkilliZeytinTarlasi-Kurulum
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#UygulamaAdi}
UninstallDisplayIcon={app}\AkilliTarim.UI.exe
SetupIconFile=..\AkilliTarim.UI\uygulama.ico

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Ek kısayollar:"

[Files]
Source: "{#Kaynak}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#UygulamaAdi}"; Filename: "{app}\AkilliTarim.UI.exe"
Name: "{group}\{#UygulamaAdi} kaldır"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#UygulamaAdi}"; Filename: "{app}\AkilliTarim.UI.exe"; Tasks: masaustu

[Run]
Filename: "{app}\AkilliTarim.UI.exe"; Description: "{#UygulamaAdi} uygulamasını başlat"; Flags: nowait postinstall skipifsilent
