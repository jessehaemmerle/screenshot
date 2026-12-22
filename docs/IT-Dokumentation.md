# IT-Dokumentation: Screenshot

Stand: 21.12.2026 · gilt für Version 1.0.0

Für Administratoren und IT-Teams, die das Programm verteilen, vorkonfigurieren und
betreuen. Die Bedienung beschreibt das [Benutzerhandbuch](Benutzerhandbuch.md), die
Eckdaten stehen im [Anwendungsdatenblatt](Anwendungsdatenblatt.md).

## Das Wichtigste in Kürze

- **Eine Datei, keine Installation:** `Screenshot.exe` kopieren und starten. Kein
  Installer, kein Dienst, kein Treiber, keine Administratorrechte.
- **Kein Netzwerk:** Das Programm öffnet keine Verbindungen. Es sind keine
  Firewall-Regeln nötig.
- **Alles je Benutzer:** Einstellungen liegen in `%AppData%\Screenshot\settings.ini`,
  der Autostart unter `HKCU`. Maschinenweit wird nichts geschrieben.
- **Nicht signiert:** Die EXE trägt keine Codesignatur. Für SmartScreen, AppLocker
  oder WDAC ist das zu berücksichtigen (siehe [Sicherheit](#sicherheit)).
- **Windows 11:** Die Druck-Taste gehört dort standardmäßig dem Snipping Tool
  (siehe [Druck-Taste unter Windows 11](#druck-taste-unter-windows-11)).

## Aufbau

Das Programm ist ein einzelner Prozess je angemeldetem Benutzer. Er zeigt ein Symbol
im Infobereich und wartet auf seine Tastenkürzel.

```
Tastenkürzel (Windows-Hotkey) ─┐
Menü am Symbol im Infobereich ─┴─► Bildschirm aufnehmen ─► Bereich/Fenster/Monitor ausschneiden
                                                                    │
                           ┌────────────────────────────────────────┤
                           ▼                    ▼                   ▼
                     Zwischenablage      PNG-Datei im Ordner     Drucker
```

- **Technik:** C#, Windows Forms, .NET Framework 4.8. Keine Fremdbibliotheken.
- **Einzelinstanz:** Ein zweiter Start in derselben Sitzung zeigt nur einen Hinweis
  und beendet sich (benannter Mutex im Namensraum `Local\`, also je Sitzung).
- **Aufnahme:** Das Programm fotografiert beim Tastendruck den gesamten Desktop in den
  Arbeitsspeicher und schneidet daraus den gewünschten Teil aus. Während der
  Bereichsauswahl liegen zwei Kopien des Desktops im Speicher (bei einem
  4K-Monitor je rund 33 MB).
- **DPI:** Der Prozess ist „Per-Monitor-DPI-aware“; Aufnahmen sind auf jedem Monitor
  pixelgenau.

## Systemvoraussetzungen

| | |
| --- | --- |
| Betriebssystem | Windows 10 oder Windows 11; Windows Server mit Desktopdarstellung |
| Laufzeit | .NET Framework 4.8 (in Windows 10 ab Version 1903 und in Windows 11 enthalten) |
| Rechte | Standardbenutzer |
| Netzwerk | nicht erforderlich |

Ältere Windows-10-Versionen benötigen ein nachinstalliertes .NET Framework 4.8.

## Bezug und Prüfung

Bezugsquellen:

- die **Releases** des GitHub-Repositorys `jessehaemmerle/screenshot`
  (`Screenshot.exe` und `Screenshot.exe.sha256`),
- das Artefakt **Screenshot** eines Laufs des Workflows „Build and test“,
- oder [selbst bauen](#build-und-release).

Prüfsumme vergleichen:

```powershell
Get-FileHash .\Screenshot.exe -Algorithm SHA256
```

Der Wert muss mit dem Inhalt von `Screenshot.exe.sha256` übereinstimmen.

Aus dem Internet geladene Dateien tragen eine Herkunftsmarkierung; Windows SmartScreen
warnt deshalb beim ersten Start einer unsignierten EXE. Nach geprüfter Prüfsumme lässt
sich die Markierung entfernen:

```powershell
Unblock-File -Path .\Screenshot.exe
```

## Verteilung

### Ablageort

Die EXE gehört in einen **eigenen Ordner, in den Benutzer nicht schreiben können**,
zum Beispiel:

```
C:\Program Files\Screenshot\Screenshot.exe
```

Der Grund steht unter [Sicherheit](#sicherheit) (Suchreihenfolge für DLLs). Das
Programm selbst schreibt nie in seinen Programmordner.

Für eine Einzelplatz-Nutzung ohne Administratorrechte genügt ein eigener Ordner im
Benutzerprofil, etwa `Dokumente\Screenshot`.

### Autostart

Der Schalter „Mit Windows starten“ in den Einstellungen legt diesen Wert an:

| | |
| --- | --- |
| Schlüssel | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` |
| Name | `Screenshot` |
| Typ | `REG_SZ` |
| Wert | der vollständige Pfad der EXE in Anführungszeichen |

Denselben Wert können Sie zentral setzen, zum Beispiel per Gruppenrichtlinie oder
Anmeldeskript:

```powershell
New-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Screenshot' -Value '"C:\Program Files\Screenshot\Screenshot.exe"' -PropertyType String -Force
```

Stimmt der Wert genau mit dem Pfad der laufenden EXE überein, zeigt das Programm den
Schalter als eingeschaltet an. Ein Autostart auf anderem Weg (etwa `HKLM\…\Run`
oder der Autostart-Ordner) funktioniert ebenfalls; der Schalter in den Einstellungen
steht dann aber auf „aus“, weil das Programm nur den Wert unter `HKCU` prüft.

## Konfiguration

Alle Einstellungen stehen in einer Textdatei je Benutzer:

```
%AppData%\Screenshot\settings.ini
```

Format: eine Zeile je Einstellung in der Form `Name=Wert`, Kodierung UTF-8. Zeilen,
die mit `#` beginnen, sind Kommentare. Das Programm liest die Datei beim Start und
schreibt sie beim Speichern der Einstellungen neu (zuerst in `settings.ini.tmp`,
dann wird ersetzt).

| Name | Werte | Standard | Bedeutung |
| --- | --- | --- | --- |
| `RegionHotkey` | Tastenkürzel oder leer | `PrintScreen` | Bereich oder Fenster auswählen |
| `WindowHotkey` | Tastenkürzel oder leer | `Alt+PrintScreen` | aktives Fenster aufnehmen |
| `FullScreenHotkey` | Tastenkürzel oder leer | `Ctrl+PrintScreen` | ganzen Bildschirm aufnehmen |
| `SaveFolder` | absoluter Pfad oder leer | leer | Speicherordner; leer bedeutet `Bilder\Screenshots` des Benutzers |
| `AfterCapture` | `ShowPreview`, `Copy`, `Save`, `Print` | `ShowPreview` | Vorschau zeigen oder sofort kopieren, speichern, drucken |
| `FullScreenMode` | `MonitorWithCursor`, `AllMonitors` | `MonitorWithCursor` | was „ganzer Bildschirm“ bei mehreren Monitoren aufnimmt |
| `ClosePreviewAfterAction` | `true`, `false` | `true` | Vorschau nach einer Aktion schließen |
| `PrintWithoutDialog` | `true`, `false` | `false` | ohne Druckdialog auf dem Standarddrucker drucken |
| `WelcomeShown` | `true`, `false` | `false` | `false` zeigt beim nächsten Start das Begrüßungsfenster |

### Schreibweise der Tastenkürzel

Zusatztasten `Ctrl`, `Alt`, `Shift`, `Win`, dann genau eine Taste, verbunden mit `+`,
zum Beispiel `Ctrl+Shift+S`. Ein leerer Wert schaltet das Tastenkürzel ab.

Erlaubte Tasten: `PrintScreen`, `Pause`, `ScrollLock`, `Insert`, `Home`, `End`,
`PageUp`, `PageDown`, `F1` bis `F24`, `A` bis `Z`, `0` bis `9`.

Damit kein Tastenkürzel das Tippen oder Windows stört, gelten diese Regeln:

- `PrintScreen`, `Pause`, `ScrollLock` und `F13` bis `F24` dürfen allein stehen.
- Alle anderen Tasten brauchen `Ctrl`, `Alt` oder `Win`.
- Buchstaben und Ziffern brauchen zwei Zusatztasten (also nicht `Ctrl+C`).
- `Alt+F4` ist ausgeschlossen.

### Verhalten bei fehlerhaften Werten

Das Lesen schlägt nie fehl. Unbekannte Namen werden übergangen; ungültige oder
unzulässige Werte fallen auf den Standard zurück. Im Einzelnen:

- Als `SaveFolder` gelten nur normale absolute Pfade (`C:\…` oder `\\server\freigabe\…`).
  Relative Pfade, `..`, Gerätepfade (`\\?\`, `\\.\`) und reservierte Namen werden verworfen.
- Ist dasselbe Tastenkürzel mehrfach vergeben, gilt das erste; die weiteren werden abgeschaltet.
- Eine Datei über 64 KB wird nicht gelesen.

### Vorkonfigurieren

Legen Sie die Datei vor dem ersten Start im Profil des Benutzers ab. Beispiel: ohne
Begrüßungsfenster, Aufnahmen landen sofort auf einem Netzlaufwerk.

```ini
# Screenshot settings
RegionHotkey=PrintScreen
WindowHotkey=Alt+PrintScreen
FullScreenHotkey=Ctrl+PrintScreen
SaveFolder=\\server\freigabe\Screenshots
AfterCapture=Save
FullScreenMode=MonitorWithCursor
ClosePreviewAfterAction=true
PrintWithoutDialog=false
WelcomeShown=true
```

Zu beachten:

- Es gibt **keine Sperre und keine Richtlinien**: Der Benutzer kann alle Einstellungen
  im Programm ändern.
- Mit `WelcomeShown=true` entfällt auch der Hinweis des Begrüßungsfensters zur
  Druck-Taste unter Windows 11.
- Der Speicherordner wird beim ersten Speichern angelegt, wenn er fehlt.

## Druck-Taste unter Windows 11

Windows 11 öffnet mit der Druck-Taste in der Standardeinstellung das Snipping Tool.
Laut Microsofts Dokumentation zu `RegisterHotKey` erhält ein Programm im Hintergrund
die Taste dann nicht, obwohl die Registrierung des Tastenkürzels gelingt.

Das Programm erkennt die Lage beim ersten Start (Windows-Einstellung, ersatzweise
die Windows-Version) und bietet im Begrüßungsfenster an, die passende Seite der
Windows-Einstellungen zu öffnen. Es ändert die Windows-Einstellung nicht selbst.

Wege für die IT:

1. **Von Hand:** *Einstellungen → Barrierefreiheit → Tastatur*, dort die Option
   ausschalten, mit der die Druck-Taste die Bildschirmaufnahme öffnet.
2. **Zentral:** Die Option entspricht nach Angaben aus Microsofts Support-Forum
   diesem Wert:

   ```powershell
   Set-ItemProperty -Path 'HKCU:\Control Panel\Keyboard' -Name 'PrintScreenKeyForSnippingEnabled' -Type DWord -Value 0
   ```

   Das Programm liest genau diesen Wert für seine Erkennung. Das Setzen des Werts
   haben wir nicht erprobt; rechnen Sie damit, dass er erst nach erneuter Anmeldung
   wirkt, und prüfen Sie es an einem Testgerät.
3. **Ausweichen:** in `settings.ini` andere Tastenkürzel vorgeben, zum Beispiel
   `RegionHotkey=Ctrl+Shift+S`.

`Alt+Druck` und `Strg+Druck` sind laut Dokumentation nicht ausdrücklich betroffen;
verifiziert ist das Verhalten auf einem Windows-11-Arbeitsplatz nicht.

## Was das Programm im System berührt

| Bereich | Zugriff |
| --- | --- |
| **Dateien, schreibend** | `%AppData%\Screenshot\settings.ini` (und kurzzeitig `settings.ini.tmp`); PNG-Dateien im Speicherordner |
| **Dateien, lesend** | `settings.ini` |
| **Registrierung, schreibend** | nur `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, Wert `Screenshot` – und nur, wenn der Benutzer den Autostart umschaltet |
| **Registrierung, lesend** | `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize`, Wert `AppsUseLightTheme` (helles oder dunkles Design); `HKCU\Control Panel\Keyboard`, Wert `PrintScreenKeyForSnippingEnabled`; der eigene Autostart-Wert |
| **Gestartete Programme** | `explorer.exe` aus dem Windows-Ordner, um den Speicherordner zu zeigen; die Windows-Einstellungen über `ms-settings:easeofaccess-keyboard`. Beides nur auf Klick des Benutzers |
| **Tastenkürzel** | bis zu drei globale Hotkeys über `RegisterHotKey`; zusätzlich `Esc`, solange die Bereichsauswahl offen ist |
| **Windows-Bibliotheken** | direkte Aufrufe in `user32.dll`, `kernel32.dll`, `dwmapi.dll`, `shcore.dll`, `uxtheme.dll` |
| **Netzwerk** | nichts |
| **Protokolle** | nichts (keine Logdatei, kein Ereignisprotokoll) |

Dateinamen der Aufnahmen: `Screenshot_JJJJ-MM-TT_HH-MM-SS.png`, bei gleichem
Zeitstempel mit ` (2)`, ` (3)` und so weiter. Vorhandene Dateien werden nie
überschrieben.

## Sicherheit

### Was das Programm zusichert

- **Kein Netzwerkcode.** Es gibt keinen Upload, keine Telemetrie und keine Update-Prüfung.
- **Keine erhöhten Rechte.** Das Manifest verlangt `asInvoker`.
- **Kein Tastatur-Hook.** Windows meldet dem Programm nur, dass eines seiner
  registrierten Tastenkürzel gedrückt wurde.
- **Aufnahmen nur im Arbeitsspeicher**, bis der Benutzer kopiert, speichert oder
  druckt. Keine temporären Bilddateien, kein Verlauf.
- **Kein Überschreiben.** Dateien werden mit „neu anlegen“ geöffnet.
- **Geprüfte Eingaben.** Einstellungsdatei und Speicherordner werden wie oben
  beschrieben geprüft. Der Aufruf des Explorers wird so gebaut, dass immer genau ein
  Ordner oder eine Datei darin übergeben wird.

### Was Sie beachten sollten

- **Keine Codesignatur.** SmartScreen kann beim ersten Start warnen. Für AppLocker
  oder WDAC eignet sich eine Hash-Regel (die SHA-256-Prüfsumme liegt jeder Version
  bei) oder eine Pfadregel auf einen schreibgeschützten Ordner. Eine
  Herausgeberregel ist nicht möglich.
- **DLL-Suchreihenfolge.** Die Windows-Funktionen, die das Programm selbst aufruft,
  lädt es ausschließlich aus dem Systemordner. Für Bibliotheken, die das .NET
  Framework intern nachlädt, gilt die übliche Windows-Regel: zuerst der Ordner der
  EXE. Liegt die EXE in einem Ordner, in den andere schreiben können (typisch:
  Downloads), könnte dort eine untergeschobene DLL geladen werden. Deshalb: eigener,
  für Benutzer schreibgeschützter Ordner.
- **Zwischenablage.** Nach „Kopieren“ liegt das Bild in der Windows-Zwischenablage.
  Sind Zwischenablageverlauf oder dessen geräteübergreifende Synchronisierung
  eingeschaltet, gelangt es wie jede andere Kopie auch dorthin.
- **Netzwerkordner.** Ein UNC-Pfad als Speicherordner ist erlaubt. Mit
  `AfterCapture=Save` schreibt das Programm dann jede Aufnahme ohne Rückfrage
  dorthin. Die Einstellungsdatei kann nur ändern, wer bereits im Benutzerkonto
  arbeitet.
- **Inhalt der Aufnahmen.** Bildschirmfotos können vertrauliche oder
  personenbezogene Daten enthalten. Das Programm unterscheidet nicht, was
  aufgenommen wird; maßgeblich sind Ihre Regeln zum Umgang mit solchen Daten.

### Datenschutz

Das Programm erhebt und überträgt selbst keine Daten. Verarbeitet werden
ausschließlich die Bildschirminhalte, die der Benutzer aufnimmt, und zwar lokal.
Verantwortlich für Zweck, Speicherort und Löschung der Bilder ist der Betreiber
bzw. der Benutzer.

## Betrieb

### Aktualisieren

Es gibt kein automatisches Update. Vorgehen:

1. Programm beenden (Menü am Symbol → „Beenden“) oder den Prozess `Screenshot.exe` beenden.
2. EXE durch die neue Version ersetzen.
3. Programm wieder starten.

Die Einstellungsdatei bleibt erhalten. Unbekannte Einträge einer neueren oder
älteren Version werden ignoriert.

### Entfernen

```powershell
Stop-Process -Name Screenshot -ErrorAction SilentlyContinue
Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Screenshot' -ErrorAction SilentlyContinue
Remove-Item "$env:APPDATA\Screenshot" -Recurse -Force -ErrorAction SilentlyContinue
```

Danach die EXE löschen. Die drei Befehle wirken auf den angemeldeten Benutzer. Die
gespeicherten Bilder bleiben unberührt.

### Sicherung und Überwachung

Zu sichern ist nichts außer den gespeicherten Bildern und, wenn gewünscht,
`settings.ini`. Das Programm schreibt keine Protokolle und meldet nichts an ein
Überwachungssystem; Fehler erscheinen dem Benutzer als Meldungsfenster.

## Fehlersuche

| Beobachtung | Ursache und Abhilfe |
| --- | --- |
| Beim Drücken von „Druck“ erscheint das Snipping Tool | Windows 11 behält die Taste für sich, siehe [Druck-Taste unter Windows 11](#druck-taste-unter-windows-11) |
| Meldung „Diese Tastenkürzel sind schon von einem anderen Programm belegt“ | Ein anderes Programm (anderes Screenshot-Werkzeug, OneDrive-Option „Screenshots speichern“ u. Ä.) hat das Kürzel registriert. Dort abschalten oder hier ein anderes wählen |
| Tastenkürzel reagieren nicht, solange ein bestimmtes Fenster aktiv ist | Bei als Administrator gestarteten Programmen im Vordergrund ist das von vergleichbaren Werkzeugen bekannt; von uns nicht nachgestellt. Die Aufnahme über das Symbol im Infobereich bleibt möglich |
| „Screenshot läuft bereits“ | Das Programm ist schon gestartet; das Symbol kann im Überlauf des Infobereichs (Pfeil neben der Uhr) liegen |
| Kein Symbol zu sehen | im Überlauf des Infobereichs nachsehen; in den Taskleisteneinstellungen lässt es sich dauerhaft einblenden |
| „Der Screenshot konnte nicht gespeichert werden“ | Speicherordner nicht erreichbar oder schreibgeschützt (Netzlaufwerk getrennt, fehlende Rechte). Die Meldung nennt Ordner und Ursache |
| „Es ist kein Standarddrucker eingerichtet“ | Tritt nur mit „Ohne Druckdialog drucken“ auf; Standarddrucker festlegen oder die Option abschalten |
| „Die Aufnahme ist nicht möglich“ | Windows erlaubt gerade keine Aufnahme, typischerweise bei gesperrtem Bildschirm oder einer Abfrage der Benutzerkontensteuerung |
| Einstellungen gehen nach dem Neustart verloren | `%AppData%\Screenshot` ist nicht beschreibbar; das Programm meldet das beim Speichern |
| Alle Einstellungen zurücksetzen | Programm beenden, `settings.ini` löschen, neu starten |

## Bekannte Einschränkungen und Prüfstand

Automatisch geprüft wird bei jeder Änderung auf Windows Server 2025 (gleiche
Fensterdarstellung wie Windows 11): 144 Tests der Programmlogik sowie 28 Tests am
laufenden Programm, je mit deutscher und englischer Oberfläche. Dazu gehört ein
Durchlauf von Tastendruck über Vorschau bis zur gespeicherten Datei.

Nicht erprobt sind:

- Drucken auf einem echten Drucker (geprüft ist nur das Seitenlayout),
- mehrere Monitore mit unterschiedlicher Skalierung,
- das Windows-Kontrastdesign,
- Terminalserver- und VDI-Umgebungen (RDS, Citrix),
- die Bedienung von Hand auf einem Windows-10- oder Windows-11-Arbeitsplatz.

Planen Sie vor einer breiten Verteilung einen kurzen Test auf Ihren Geräten ein,
besonders zu diesen Punkten.

## Build und Release

Voraussetzung ist das .NET SDK 10; gebaut werden kann unter Windows, Linux und macOS.

```bash
dotnet build src/Screenshot -c Release
```

Ergebnis: `src/Screenshot/bin/Release/net48/Screenshot.exe`

Der GitHub-Workflow „Build and test“ baut und testet bei jeder Änderung auf Windows
und legt EXE und Prüfsumme als Artefakt ab. Die verwendeten Build-Schritte sind auf
feste Commit-IDs festgelegt; der Workflow hat nur Leserechte. Ein Tag der Form
`v1.0.0` stößt zusätzlich den Release-Schritt an, der EXE und Prüfsumme als
GitHub-Release ablegt (nur dieser Schritt darf ins Repository schreiben). Das Tag
lässt sich per `git tag` und `git push` setzen oder indem man auf GitHub ein
Release mit neuem Tag anlegt; im zweiten Fall hängt der Workflow die Dateien an
das vorhandene Release an.

## Unterstützung

Fehler und Wünsche nimmt das GitHub-Repository `jessehaemmerle/screenshot` als
Issue entgegen. Hilfreich sind Windows-Version, Skalierung und Anzahl der Monitore
sowie der genaue Wortlaut einer Meldung.
