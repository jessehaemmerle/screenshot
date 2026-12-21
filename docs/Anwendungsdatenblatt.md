# Anwendungsdatenblatt: Screenshot

Stand: 21.12.2026 · gilt für Version 1.0.0

Felder mit dem Vermerk *vom Betreiber festzulegen* hängen von Ihrer Organisation ab
und lassen sich aus dem Programm nicht ableiten.

## Stammdaten

| | |
| --- | --- |
| **Name** | Screenshot |
| **Version** | 1.0.0 |
| **Zweck** | Bildschirmfotos per Tastendruck: Bereich, Fenster oder ganzer Bildschirm; danach kopieren, speichern oder drucken |
| **Kategorie** | Arbeitsplatz-Werkzeug (Desktop-Anwendung, Einzelplatz) |
| **Zielgruppe** | alle Windows-Benutzer; keine Vorkenntnisse nötig |
| **Herkunft** | Quelloffen, GitHub-Repository `jessehaemmerle/screenshot` |
| **Lizenz** | GNU General Public License v3.0 (GPL-3.0); kostenlos, keine Lizenzschlüssel, keine Aktivierung |
| **Sprachen** | Deutsch auf deutschem Windows, sonst Englisch (automatisch, nicht umschaltbar) |
| **Anwendungsverantwortlicher** | *vom Betreiber festzulegen* |
| **Support im Haus** | *vom Betreiber festzulegen* |
| **Fehlermeldungen an den Hersteller** | über die Issues des GitHub-Repositorys |

## Technik

| | |
| --- | --- |
| **Art** | Windows-Desktopprogramm (C#, Windows Forms, .NET Framework 4.8) |
| **Lieferumfang** | eine Datei: `Screenshot.exe` (ca. 200 KB), dazu die Prüfsumme `Screenshot.exe.sha256` |
| **Architektur** | AnyCPU – läuft auf 64-Bit-Windows als 64-Bit-Prozess |
| **Prozess** | `Screenshot.exe`, ein Prozess je angemeldetem Benutzer; kein Dienst, kein Treiber |
| **Fremdbibliotheken** | keine; nur das .NET Framework von Windows |
| **Digitale Signatur** | keine (nicht codesigniert) |
| **Installation** | keine; EXE in einen Ordner kopieren und starten |
| **Benötigte Rechte** | normale Benutzerrechte; fordert nie Administratorrechte an |
| **Kommandozeilenparameter** | keine |

## Systemvoraussetzungen

| | |
| --- | --- |
| **Betriebssystem** | Windows 10 oder Windows 11 (bzw. die entsprechenden Windows-Server-Versionen mit Desktopdarstellung) |
| **Laufzeitumgebung** | .NET Framework 4.8 – in Windows 10 ab Version 1903 und in Windows 11 enthalten |
| **Hardware** | keine besonderen Anforderungen; Arbeitsspeicher wird vor allem für die gerade aufgenommenen Bilder benötigt |
| **Bildschirm** | mehrere Monitore und Skalierungen über 100 % werden unterstützt |
| **Netzwerk** | nicht erforderlich |

## Schnittstellen und Daten

| | |
| --- | --- |
| **Netzwerkverbindungen** | keine – das Programm enthält keinen Netzwerkcode (kein Upload, keine Telemetrie, keine Update-Prüfung) |
| **Ports / Firewall-Freigaben** | keine |
| **Zwischenablage** | schreibt auf Wunsch das Bild in die Windows-Zwischenablage |
| **Drucker** | druckt über die in Windows eingerichteten Drucker |
| **Dateien** | speichert Bilder als PNG, Standardordner `Bilder\Screenshots` des Benutzers (änderbar, auch Netzlaufwerk) |
| **Einstellungen** | `%AppData%\Screenshot\settings.ini` (Textdatei, je Benutzer) |
| **Registrierung** | schreibt nur bei eingeschaltetem Autostart einen Wert unter `HKCU\…\Run`; liest zwei Windows-Einstellungen (App-Modus hell/dunkel, Druck-Taste) |
| **Protokolle** | keine Logdateien, keine Einträge im Ereignisprotokoll |
| **Datenbank** | keine |

## Datenschutz und Sicherheit

| | |
| --- | --- |
| **Verarbeitete Daten** | Bildschirminhalte, die der Benutzer selbst aufnimmt; sie können personenbezogene oder vertrauliche Daten enthalten |
| **Speicherort der Daten** | ausschließlich lokal bzw. in dem Ordner, den der Benutzer wählt; keine Weitergabe an Dritte durch das Programm |
| **Aufbewahrung** | eine Aufnahme liegt nur im Arbeitsspeicher, bis der Benutzer kopiert, speichert oder druckt; gespeicherte Dateien bleiben, bis der Benutzer sie löscht |
| **Tastatureingaben** | werden nicht mitgelesen; die Tastenkürzel laufen über die Hotkey-Schnittstelle von Windows |
| **Schutzbedarf / Klassifizierung** | *vom Betreiber festzulegen* (hängt davon ab, was aufgenommen wird) |
| **Bekannte Sicherheitshinweise** | EXE ist nicht signiert; EXE gehört in einen Ordner ohne fremde Dateien (siehe IT-Dokumentation, Abschnitt „Sicherheit“) |

## Betrieb

| | |
| --- | --- |
| **Verteilung** | Datei kopieren (von Hand oder per Softwareverteilung) |
| **Start** | von Hand oder automatisch bei der Anmeldung (Schalter „Mit Windows starten“) |
| **Aktualisierung** | von Hand: EXE durch die neue Version ersetzen; kein automatisches Update |
| **Datensicherung** | nicht nötig; sicherungswürdig sind allenfalls die gespeicherten Bilder und `settings.ini` |
| **Deinstallation** | Programm beenden, EXE löschen, bei Bedarf `%AppData%\Screenshot` und den Autostart-Eintrag entfernen |
| **Abhängigkeit von anderen Systemen** | keine |
| **Verfügbarkeitsanforderung** | *vom Betreiber festzulegen* |

## Bekannte Einschränkungen

- **Windows 11 und die Druck-Taste:** Windows 11 verwendet die Druck-Taste in der
  Standardeinstellung für sein eigenes Snipping Tool. Damit sie dieses Programm
  startet, muss die Windows-Option abgeschaltet werden; das Programm weist beim
  ersten Start darauf hin. Alternativ lässt sich ein anderes Tastenkürzel wählen.
- Sperrbildschirm und Abfragen der Benutzerkontensteuerung lassen sich nicht aufnehmen.
- Kein Bearbeiten der Aufnahme (Pfeile, Text, Schwärzen) und nur das Format PNG.
- Keine zentrale Verwaltung: Einstellungen gelten je Benutzer und können von ihm geändert werden.

## Geprüft und nicht geprüft

| | |
| --- | --- |
| **Automatisch getestet** | bei jeder Änderung auf Windows Server 2025: Programmlogik, echte Bildschirmaufnahme, Tastenkürzel, Zwischenablage, Speichern, alle Fenster in hellem und dunklem Design, deutsche und englische Oberfläche |
| **Nicht getestet** | Drucken auf einem echten Drucker; mehrere Monitore mit unterschiedlicher Skalierung; Kontrastdesign; Betrieb auf Terminalservern; Bedienung von Hand auf einem Windows-10- oder Windows-11-Arbeitsplatz |

## Weitere Unterlagen

- [Benutzerhandbuch](Benutzerhandbuch.md) – für alle, die das Programm verwenden
- [IT-Dokumentation](IT-Dokumentation.md) – Verteilung, Konfiguration, Sicherheit, Fehlersuche
- [README](../README.md) – Kurzüberblick und Hinweise zum Selbstbauen
