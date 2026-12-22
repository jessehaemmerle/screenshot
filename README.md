# Screenshot

Ein kleines Screenshot-Werkzeug für Windows: Bereich, Fenster oder ganzen Bildschirm
per Tastendruck aufnehmen und danach **kopieren**, **speichern** oder **drucken**.

Eine einzelne EXE (ca. 200 KB), keine Installation, keine Administratorrechte,
kein Internetzugriff. Das Aussehen folgt dem hellen oder dunklen Modus von Windows.

<p align="center"><img src="docs/images/vorschau.png" alt="Vorschau mit den Knöpfen Kopieren, Speichern und Drucken" width="640"></p>

*English: a small Windows screenshot tool – capture an area, a window or the whole
screen with a hotkey, then copy, save or print. The interface is German on a German
Windows and English everywhere else.*

## Bedienung

Nach dem Start läuft das Programm im Infobereich neben der Uhr.

| Taste | Aufnahme |
| --- | --- |
| **Druck** | Bildschirm wird abgedunkelt: Bereich mit der Maus aufziehen **oder** ein Fenster anklicken |
| **Alt + Druck** | das aktive Fenster |
| **Strg + Druck** | der ganze Bildschirm |

Danach erscheint eine Vorschau mit drei Knöpfen:

| Knopf | Taste | Wirkung |
| --- | --- | --- |
| **Kopieren** | Strg + C | Bild in die Zwischenablage |
| **Speichern** | Strg + S | PNG-Datei im Ordner `Bilder\Screenshots` |
| **Drucken** | Strg + P | Druckdialog, Bild wird auf die Seite eingepasst |

**Esc** bricht jederzeit ab bzw. verwirft die Aufnahme.

Ein Klick auf das Symbol im Infobereich öffnet das Menü (Aufnahme starten,
Speicherordner öffnen, Einstellungen, Beenden).

### Einstellungen

<p align="center"><img src="docs/images/einstellungen-dunkel.png" alt="Einstellungen im dunklen Design" width="480"></p>

- Tastenkürzel ändern: Feld anklicken, gewünschte Kombination drücken
- „Nach der Aufnahme“: Vorschau zeigen (Standard) oder ohne Nachfrage sofort
  kopieren, speichern oder drucken
- Speicherordner wählen
- „Ganzer Bildschirm“ = Monitor mit dem Mauszeiger (Standard) oder alle Monitore
- ohne Druckdialog direkt auf dem Standarddrucker drucken
- mit Windows starten

## Installation

1. `Screenshot.exe` herunterladen (unter *Releases*) und in einen eigenen Ordner legen,
   z. B. `Dokumente\Screenshot` – bitte nicht direkt aus dem Download-Ordner starten
   (siehe „Sicherheit“).
2. Doppelklick. Beim ersten Start erklärt ein Begrüßungsfenster die Tasten:

   <img src="docs/images/erster-start.png" alt="Begrüßungsfenster beim ersten Start" width="460">

3. Optional in den Einstellungen „Beim Anmelden an Windows automatisch starten“ anhaken.

Voraussetzung: Windows 10 oder 11 (das benötigte .NET Framework 4.8 ist dort enthalten).

Die EXE ist nicht digital signiert. Windows SmartScreen zeigt deshalb beim ersten
Start einer heruntergeladenen Datei eventuell „Der Computer wurde durch Windows
geschützt“ an (*Weitere Informationen → Trotzdem ausführen*). Wer sichergehen will,
vergleicht vorher die Prüfsumme mit der mitveröffentlichten `Screenshot.exe.sha256`:

```powershell
Get-FileHash .\Screenshot.exe -Algorithm SHA256
```

Deinstallieren: Programm beenden, EXE löschen, bei Bedarf den Ordner
`%AppData%\Screenshot` (Einstellungen) entfernen.

## Sicherheit

- **Kein Netzwerk.** Das Programm enthält keinerlei Netzwerkcode: kein Upload, keine
  Telemetrie, keine Update-Prüfung. (Wer selbst eine Netzwerkfreigabe als Speicherordner
  wählt, speichert natürlich dorthin.)
- **Keine Administratorrechte.** Es läuft mit den Rechten des angemeldeten Benutzers;
  Einstellungen und Autostart liegen ausschließlich im Benutzerprofil.
- **Kein Tastatur-Mitlesen.** Die Tastenkürzel werden über die Hotkey-Schnittstelle
  von Windows (`RegisterHotKey`) angemeldet, nicht über einen Tastatur-Hook. Das
  Programm erfährt nur, dass eines seiner Kürzel gedrückt wurde – sonst keine Taste.
- **Aufnahmen bleiben bei Ihnen.** Ein Screenshot liegt nur im Arbeitsspeicher, bis
  Sie kopieren, speichern oder drucken. Das Programm führt keinen Verlauf und legt keine
  temporären Dateien an. Nach „Kopieren“ liegt das Bild in der Windows-Zwischenablage;
  ist in Windows der Zwischenablageverlauf oder dessen Synchronisierung eingeschaltet,
  landet es wie jede andere Kopie auch dort.
- **Nichts wird überschrieben.** Dateien werden mit „neu anlegen“ geschrieben; ist der
  Name vergeben, wird `(2)`, `(3)` … angehängt. Der Dateiname wird vom Programm aus
  Datum und Uhrzeit gebildet.
- **Geprüfte Eingaben.** Die Einstellungsdatei ist einfacher Text (`Name=Wert`).
  Unlesbares oder Unzulässiges fällt auf den Standardwert zurück. Als Speicherordner
  werden nur normale absolute Pfade akzeptiert (keine `..`, keine Gerätepfade).
  Tastenkürzel, die Tippen oder Windows stören würden (z. B. `Strg+C`, ein einzelner
  Buchstabe, `Alt+F4`), lassen sich nicht vergeben.
- **Keine Fremdbibliotheken** in der EXE – nur das .NET Framework von Windows, das
  über Windows Update gepflegt wird. Die Windows-Funktionen, die das Programm selbst
  aufruft, werden ausschließlich aus dem Windows-Systemordner geladen. Für Bibliotheken,
  die das .NET Framework intern nachlädt, gilt die übliche Windows-Regel, dass zuerst
  im Ordner der EXE gesucht wird. Deshalb gehört die EXE in einen eigenen Ordner, in
  dem keine fremden Dateien liegen – nicht in den Download-Ordner.
- **Nachvollziehbarer Build.** Die EXE wird von GitHub Actions aus diesem Quelltext
  gebaut und getestet; die verwendeten Build-Schritte sind auf feste Versionen
  (Commit-IDs) festgelegt, und zu jeder EXE wird die SHA-256-Prüfsumme ausgegeben.

## Gut zu wissen

- **Windows 11 und die Druck-Taste:** Windows 11 verwendet die Druck-Taste in der
  Standardeinstellung für sein eigenes Snipping Tool; ein Programm im Hintergrund
  bekommt die Taste dann nicht. Das Programm erkennt das beim ersten Start und bietet
  an, die passende Windows-Einstellung zu öffnen: unter *Einstellungen →
  Barrierefreiheit → Tastatur* die Option ausschalten, mit der die Druck-Taste die
  Bildschirmaufnahme öffnet (englisch „Use the Print screen key to open screen
  capture“). Später erreicht man sie über den Link in den Einstellungen dieses
  Programms – oder man wählt dort einfach ein anderes Tastenkürzel.
- Ist ein Tastenkürzel schon von einem anderen Programm belegt, meldet das Programm
  das und Sie können ein anderes wählen.
- Reagieren die Tastenkürzel nicht, solange ein als Administrator gestartetes
  Programm im Vordergrund ist (von vergleichbaren Werkzeugen bekannt, hier nicht
  nachgestellt), bleibt die Aufnahme über das Symbol im Infobereich möglich.
- Den Sperrbildschirm und die Abfragen der Benutzerkontensteuerung lässt Windows
  grundsätzlich nicht fotografieren.

## Dokumentation

- [Benutzerhandbuch](docs/Benutzerhandbuch.md) – Bedienung Schritt für Schritt
- [IT-Dokumentation](docs/IT-Dokumentation.md) – Verteilung, Konfiguration, Sicherheit, Fehlersuche
- [Anwendungsdatenblatt](docs/Anwendungsdatenblatt.md) – Eckdaten auf einen Blick

## Selbst bauen

Benötigt das [.NET SDK](https://dotnet.microsoft.com/download) (Version 10); gebaut
werden kann unter Windows, Linux und macOS.

```bash
dotnet build src/Screenshot -c Release
```

Ergebnis: `src/Screenshot/bin/Release/net48/Screenshot.exe`

Tests:

```bash
dotnet test tests/Screenshot.Core.Tests
```

```bash
dotnet test tests/Screenshot.Windows.Tests
```

Die ersten prüfen die Regeln (Tastenkürzel, Einstellungen, Pfade, Dateinamen,
Drucklayout) und laufen überall; die zweiten prüfen das Programm auf einem echten
Windows-Desktop (Bildschirmaufnahme, Hotkeys, Zwischenablage, Fenster).

Eine Version veröffentlichen: ein Tag wie `v1.0.0` pushen – GitHub Actions baut,
testet und legt die EXE samt Prüfsumme als Release ab.

## Lizenz

GPL-3.0, siehe [LICENSE](LICENSE).
