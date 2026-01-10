using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;              // Wichtig für den Datei-Export
using System.Text;            // Wichtig für den StringBuilder

namespace CATOPS
{
    public static class Doku
    {
        // Erstellt das Menü mit den 8 orangen Buttons
        public static void LadeDokuMenue(TableLayoutPanel dashboard, Action<string, Color> logMethod)
        {
            if (dashboard == null) return;

            dashboard.Controls.Clear();
            dashboard.ColumnStyles.Clear();
            dashboard.RowStyles.Clear();

            dashboard.ColumnCount = 4;
            dashboard.RowCount = 2;

            for (int i = 0; i < 4; i++)
                dashboard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            for (int i = 0; i < 2; i++)
                dashboard.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            string[] dokuThemen = {
                "Tipps Wartung", "Tipps Netzwerk", "Tipps Diagnose", "Tipps Drucker",
                "Tipps Lenovo", "Tipps Erste Hilfe", "Tipps Analyse", "Ganze Doku"
            };

            for (int i = 0; i < dokuThemen.Length; i++)
            {
                Button tile = new Button();
                tile.Text = dokuThemen[i];
                tile.Dock = DockStyle.Fill;
                tile.Margin = new Padding(6);
                tile.FlatStyle = FlatStyle.Flat;
                tile.BackColor = Color.FromArgb(180, 80, 5);
                tile.ForeColor = Color.White;
                tile.Font = new Font("Segoe UI Bold", 11F);
                tile.FlatAppearance.BorderSize = 1;
                tile.FlatAppearance.BorderColor = Color.FromArgb(255, 120, 0);
                tile.Cursor = Cursors.Hand;

                string thema = dokuThemen[i];
                tile.Click += (s, ev) => { ZeigeHilfe(thema, logMethod); };

                dashboard.Controls.Add(tile, i % 4, i / 4);
            }
            logMethod("[OK] Dokumentations-Menü geladen.", Color.Lime);
        }

        public static void ZeigeHilfe(string kategorie, Action<string, Color> logMethod)
        {
            // Spezialfall: Info System löst den großen Export aus
            if (kategorie == "Ganze Doku")
            {
                ZeigeSystemDokuWithDownload(logMethod);
                return;
            }

            logMethod($"\n======= HILFE: {kategorie.ToUpper()} =======", Color.Cyan);

            switch (kategorie)
            {
                case "Tipps Wartung":
                    logMethod("🛠️ EXPERTEN-WISSEN: SYSTEMWARTUNG & REPARATUR", Color.Yellow);
                    logMethod("----------------------------------------------------------------------", Color.Gray);
                    logMethod("➜ SFC (System File Checker):", Color.Orange);
                    logMethod("  Anwendung: 'sfc /scannow'. Scannt alle geschützten Systemdateien.", Color.White);
                    logMethod("  Details: Vergleicht die Hash-Werte der Dateien mit dem WinSxS-Speicher.", Color.Gray);
                    logMethod("  Ziel: Repariert korrupte DLLs, die Bluescreens oder App-Abstürze verursachen.", Color.Gray);
                    logMethod("\n➜ DISM (Deployment Image Servicing and Management):", Color.Orange);
                    logMethod("  Anwendung: 'dism /online /cleanup-image /restorehealth'.", Color.White);
                    logMethod("  Details: Wenn SFC scheitert, lädt DISM gesunde Dateien direkt von den", Color.Gray);
                    logMethod("  Microsoft-Servern herunter, um das lokale Windows-Image zu heilen.", Color.Gray);
                    logMethod("\n➜ CHKDSK (Check Disk):", Color.Orange);
                    logMethod("  Anwendung: 'chkdsk C: /f /r /x'.", Color.White);
                    logMethod("  Details: /f repariert Fehler, /r sucht defekte Sektoren und stellt Lesbares wieder her.", Color.Gray);
                    logMethod("  Wichtig: SSDs sollten primär mit /f (Dateisystem) geprüft werden, nicht zu oft /r.", Color.Gray);
                    logMethod("\n➜ WinSxS BEREINIGUNG:", Color.Orange);
                    logMethod("  Anwendung: 'dism /online /cleanup-image /startcomponentcleanup'.", Color.White);
                    logMethod("  Ziel: Entfernt alte Versionen von Windows-Updates. Kann 5-15 GB freigeben.", Color.Gray);
                    break;

                case "Tipps Netzwerk":
                    logMethod("🌐 EXPERTEN-WISSEN: NETZWERK-ARCHITEKTUR & FIXES", Color.Yellow);
                    logMethod("----------------------------------------------------------------------", Color.Gray);
                    logMethod("➜ DNS-INFRASTRUKTUR:", Color.Orange);
                    logMethod("  Problem: 'Webseite nicht gefunden', obwohl das Internet aktiv ist.", Color.White);
                    logMethod("  Lösung: 'ipconfig /flushdns' leert den lokalen Resolver-Cache.", Color.Gray);
                    logMethod("  Tipp: Prüfe mit 'nslookup google.com', ob dein DNS-Server antwortet.", Color.Gray);
                    logMethod("\n➜ TCP/IP STACK RESET:", Color.Orange);
                    logMethod("  Befehl: 'netsh int ip reset' & 'netsh winsock reset'.", Color.White);
                    logMethod("  Details: Schreibt die Registry-Schlüssel für die Netzwerkschnittstellen neu.", Color.Gray);
                    logMethod("  Anwendung: Nach Malware-Entfernung oder bei 'Keine gültige IP-Konfiguration'.", Color.Gray);
                    logMethod("\n➜ LATENZ-ANALYSE (Ping & Tracert):", Color.Orange);
                    logMethod("  Ping: Prüft die Antwortzeit (ms). < 30ms = Top, > 100ms = Gaming/VoIP Probleme.", Color.White);
                    logMethod("  Tracert: Zeigt jeden Hop (Router) zum Ziel. Hilft, Engpässe beim Provider zu finden.", Color.Gray);
                    logMethod("\n➜ DHCP-LEASE ERNEUERN:", Color.Orange);
                    logMethod("  Befehl: 'ipconfig /release' gefolgt von '/renew'.", Color.White);
                    logMethod("  Ziel: Erzwingt eine neue IP-Zuweisung vom Router/DHCP-Server.", Color.Gray);
                    break;

                case "Tipps Diagnose":
                    logMethod("🔍 EXPERTEN-WISSEN: HARDWARE-FORENSIK", Color.Yellow);
                    logMethod("----------------------------------------------------------------------", Color.Gray);
                    logMethod("➜ S.M.A.R.T. WERTE (Self-Monitoring, Analysis and Reporting Technology):", Color.Orange);
                    logMethod("  Kritisch: 'Reallocated Sectors Count' (Wiederzugewiesene Sektoren).", Color.White);
                    logMethod("  Bedeutung: Wenn dieser Wert steigt, stirbt die Festplatte physisch. Datensicherung!", Color.Red);
                    logMethod("\n➜ ARBEITSSPEICHER (RAM):", Color.Orange);
                    logMethod("  Symptome: Willkürliche Neustarts, 'Memory Management' Bluescreens.", Color.White);
                    logMethod("  Tool: 'mdsched.exe' (Windows Speicherdiagnose).", Color.Gray);
                    logMethod("  Profi-Info: RAM-Fehler sind oft schleichend und zerstören Dateisysteme.", Color.Gray);
                    logMethod("\n➜ AKKU-GESUNDHEIT (Laptops):", Color.Orange);
                    logMethod("  Analyse: 'powercfg /batteryreport'.", Color.White);
                    logMethod("  Details: Erstellt einen HTML-Bericht im System32 Ordner.", Color.Gray);
                    logMethod("  Wichtig: Prüfe 'Cycle Count'. Akkus verlieren nach 500 Zyklen massiv Kraft.", Color.Gray);
                    break;

                case "Tipps Drucker":
                    logMethod("🖨️ EXPERTEN-WISSEN: DRUCK-INFRASTRUKTUR", Color.Yellow);
                    logMethod("----------------------------------------------------------------------", Color.Gray);
                    logMethod("➜ DRUCKWARTESCHLANGE (Spooler):", Color.Orange);
                    logMethod("  Problem: Dokumente hängen mit Status 'Wird gelöscht...'.", Color.White);
                    logMethod("  Hintergrund: Die Dateien liegen in 'C:\\Windows\\System32\\spool\\PRINTERS'.", Color.Gray);
                    logMethod("  Fix: Dienst stoppen, Ordner leeren, Dienst starten. CATOPS macht das auto.", Color.Gray);
                    logMethod("\n➜ ZEBRA ZPL-PROTOKOLL:", Color.Orange);
                    logMethod("  Details: Zebra-Drucker nutzen eine eigene Drucksprache (ZPL).", Color.White);
                    logMethod("  Tipp: Mit '~WC' druckst du eine Konfigurationskarte direkt am Gerät.", Color.Gray);
                    logMethod("  Fehler: Wenn Etiketten übersprungen werden, hilft meist die 'Media Calibration'.", Color.Gray);
                    logMethod("\n➜ GHOST PRINTERS:", Color.Orange);
                    logMethod("  Problem: Drucker taucht doppelt auf (Kopie 1).", Color.White);
                    logMethod("  Lösung: Entferne alte Treiberleichen über 'printui /s /t2'.", Color.Gray);
                    break;

                case "Tipps Lenovo":
                    logMethod("💻 EXPERTEN-WISSEN: LENOVO ENTERPRISE", Color.Yellow);
                    logMethod("----------------------------------------------------------------------", Color.Gray);
                    logMethod("➜ BIOS & FIRMWARE:", Color.Orange);
                    logMethod("  Wichtig: Lenovo Docks (USB-C/Thunderbolt) benötigen oft eigene Firmware-Updates,", Color.White);
                    logMethod("  um Flackern auf externen Monitoren zu verhindern.", Color.Gray);
                    logMethod("\n➜ LENOVO VANTAGE vs. COMMERCIAL VANTAGE:", Color.Orange);
                    logMethod("  Unterschied: Commercial Vantage ist werbefrei und für IT-Admins optimiert.", Color.White);
                    logMethod("  Feature: 'Battery Threshold' schont den Akku, wenn das Gerät nur am Strom hängt.", Color.Gray);
                    logMethod("\n➜ DIAGNOSE-TOOLS:", Color.Orange);
                    logMethod("  Tipp: Drücke F10 beim Booten, um das Lenovo Hardware-Diagnose-Tool zu starten.", Color.White);
                    logMethod("  Dieses testet Mainboard, CPU und RAM ohne Windows-Abhängigkeit.", Color.Gray);
                    break;

                case "Tipps Erste Hilfe":
                    logMethod("🆘 EXPERTEN-WISSEN: EMERGENCY QUICK-FIXES", Color.Yellow);
                    logMethod("----------------------------------------------------------------------", Color.Gray);
                    logMethod("➜ DESKTOP-FREEZE:", Color.Orange);
                    logMethod("  Aktion: Strg + Umschalt + Win + B setzt den Grafiktreiber zurück.", Color.White);
                    logMethod("  Wirkung: Der Monitor wird kurz schwarz, der Treiber wird neu geladen.", Color.Gray);
                    logMethod("\n➜ SYSTEM-SPEEDUP:", Color.Orange);
                    logMethod("  Schritt 1: Deaktiviere 'Schnellstart' in den Energieoptionen (verhindert saubere Reboots).", Color.White);
                    logMethod("  Schritt 2: Bereinige 'C:\\Windows\\Prefetch' (Vorsicht: Nur für Profis!).", Color.Gray);
                    logMethod("\n➜ UNREACTIONARY APPS:", Color.Orange);
                    logMethod("  Befehl: 'taskkill /f /fi \"status eq not responding\"'.", Color.White);
                    logMethod("  Vorteil: Schließt nur abgestürzte Apps, lässt gesunde Programme offen.", Color.Gray);
                    break;

                case "Tipps Analyse":
                    logMethod("📊 EXPERTEN-WISSEN: SECURITY & AUDIT", Color.Yellow);
                    logMethod("----------------------------------------------------------------------", Color.Gray);
                    logMethod("➜ MICROSOFT DEFENDER (MAPS):", Color.Orange);
                    logMethod("  Details: MAPS (Microsoft Advanced Protection Service) ist die Cloud-Intelligenz.", Color.White);
                    logMethod("  Vorteil: Erkennt Zero-Day Malware innerhalb von Sekunden durch Cloud-Abgleich.", Color.Gray);
                    logMethod("\n➜ EREIGNISANZEIGE (Event Viewer):", Color.Orange);
                    logMethod("  Wichtig: Achte auf 'Kritisch' (ID 41 - Kernel Power).", Color.White);
                    logMethod("  Bedeutung: Das System wurde unerwartet ausgeschaltet (Netzteil- oder Akkufehler).", Color.Gray);
                    logMethod("\n➜ ZERTIFIKATS-CHECK:", Color.Orange);
                    logMethod("  Problem: Abgelaufene Root-Zertifikate verhindern HTTPS-Verbindungen.", Color.White);
                    logMethod("  Lösung: Windows Updates stellen aktuelle Stammzertifikate bereit.", Color.Gray);
                    break;
            }
        }

        private static void ZeigeSystemDokuWithDownload(Action<string, Color> logMethod)
        {
            logMethod("\n💾 GENERIERE VOLLSTÄNDIGE SYSTEM-DOKUMENTATION...", Color.Yellow);

            StringBuilder dokuContent = new StringBuilder();
            dokuContent.AppendLine("╔════════════════════════════════════════════════════════╗");
            dokuContent.AppendLine("║          CATOPS ULTIMATE TOOLKIT - DOKUMENTATION       ║");
            dokuContent.AppendLine("╚════════════════════════════════════════════════════════╝");
            dokuContent.AppendLine($"Erstellt am: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
            dokuContent.AppendLine("Autor: Martina Salzer / CATOPS Project");
            dokuContent.AppendLine("─────────────────────────────────────────────────────────\n");




            // 1. SYSTEMWARTUNG
            dokuContent.AppendLine("1. SYSTEMWARTUNG - ALLE FUNKTIONEN");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ SFC CHECK & FIX");
            dokuContent.AppendLine("  Befehle: sfc /verifyonly | sfc /scannow");
            dokuContent.AppendLine("  Zweck: Scannt und repariert beschädigte Systemdateien");
            dokuContent.AppendLine("  Einsatz: Bei Instabilität, Bluescreens, fehlenden Funktionen");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ DISM HEALTH");
            dokuContent.AppendLine("  Befehl: dism /online /cleanup-image /restorehealth");
            dokuContent.AppendLine("  Zweck: Repariert das Windows-Systemabbild");
            dokuContent.AppendLine("  Einsatz: Nach fehlgeschlagenen Updates oder SFC-Fehlern");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ WINSXS CLEAN");
            dokuContent.AppendLine("  Befehl: dism /online /cleanup-image /startcomponentcleanup");
            dokuContent.AppendLine("  Zweck: Löscht alte Update-Reste und gibt Speicher frei");
            dokuContent.AppendLine("  Einsatz: Bei vollem Laufwerk (oft 5-10 GB möglich!)");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ DISK CHECK & REPAIR");
            dokuContent.AppendLine("  Befehle: chkdsk C: | chkdsk C: /f /r");
            dokuContent.AppendLine("  Zweck: Prüft HDD/SSD auf Fehler und repariert diese");
            dokuContent.AppendLine("  Einsatz: Nach Stromausfällen, bei Datenzugriffsverzögerungen");
            dokuContent.AppendLine("  ⚠️  Hinweis: /f /r erfordert Neustart!");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ SYSTEM-REINIGUNG");
            dokuContent.AppendLine("  Funktion: Bereinigt Downloads, Temp, %Temp% und Papierkorb");
            dokuContent.AppendLine("  Speichergewinn: Oft 500 MB - 5 GB");
            dokuContent.AppendLine("  Einsatz: Regelmäßig (monatlich empfohlen)");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ AUTO-PILOT");
            dokuContent.AppendLine("  Funktion: Führt DISM, SFC und Reinigung nacheinander aus");
            dokuContent.AppendLine("  Dauer: ca. 45-90 Minuten");
            dokuContent.AppendLine("  Einsatz: Vollständige Wartung (komplettes Programm)");
            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 2. NETZWERK-DIAGNOSE
            dokuContent.AppendLine("2. NETZWERK-DIAGNOSE - CONNECTIVITY CHECK");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ INTERNET-QUALITÄTSCHECK");
            dokuContent.AppendLine("  Messung: 5 Ping-Tests gegen 8.8.8.8 (Google)");
            dokuContent.AppendLine("  Analyse: Latenz (ms), Paketverlust (%), Stabilität");
            dokuContent.AppendLine("  Bewertung:");
            dokuContent.AppendLine("    OPTIMAL: <50ms, 0% Verlust, <10ms Schwankung");
            dokuContent.AppendLine("    GUT: <100ms, 0% Verlust");
            dokuContent.AppendLine("    INSTABIL: >120ms, >5% Verlust");
            dokuContent.AppendLine("    OFFLINE: Keine Verbindung");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ NETZWERK ADAPTER + SECURITY CHECK");
            dokuContent.AppendLine("  Zeigt: IP-Adressen, MAC-Adressen, Adapter-Status");
            dokuContent.AppendLine("  Sicherheit: Defender-Status, Firewall-Profile");
            dokuContent.AppendLine("  Einsatz: Diagnose von Verbindungsproblemen");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ DNS FLUSH");
            dokuContent.AppendLine("  Befehl: ipconfig /flushdns");
            dokuContent.AppendLine("  Wirkung: Löscht den lokalen DNS-Cache");
            dokuContent.AppendLine("  Problem: Websites laden nicht, obwohl Netz funktioniert");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ TOTAL NETWORK FIX + REBOOT");
            dokuContent.AppendLine("  Befehle: netsh winsock reset + ipconfig /release /renew");
            dokuContent.AppendLine("  Wirkung: Setzt ALLE Netzwerkprotokolle auf Werkswerte");
            dokuContent.AppendLine("  ⚠️  PC startet nach 60 Sekunden automatisch neu!");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ LIVE LAN-CHECK");
            dokuContent.AppendLine("  Messung: 10 Sekunden Echtzeit-Datenfluss");
            dokuContent.AppendLine("  Zeigt: Download/Upload Speed und Aktivität");
            dokuContent.AppendLine("  Nutzen: Erkennt unerwartete Hintergrund-Downloads");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ WLAN SSIDs + PASSWÖRTER");
            dokuContent.AppendLine("  Funktion: Zeigt alle gespeicherten WLAN-Schlüssel");
            dokuContent.AppendLine("  Format: Klartext - VORSICHT: Sensible Daten!");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ LIVE WLAN-CHECK (SIGNAL)");
            dokuContent.AppendLine("  Messung: 5x Signalstärke in dBm");
            dokuContent.AppendLine("  Skala:");
            dokuContent.AppendLine("    -30 bis -60 dBm: Exzellent (direkt am Router)");
            dokuContent.AppendLine("    -60 bis -70 dBm: Gut (stabil)");
            dokuContent.AppendLine("    -70 bis -80 dBm: Schwach (Lags möglich)");
            dokuContent.AppendLine("    -80 bis -90 dBm: Kritisch (Abbrüche)");
            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 3. HARDWARE-DIAGNOSE
            dokuContent.AppendLine("3. HARDWARE-DIAGNOSE - SYSTEM-ANALYSE");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ SYSTEM-CHECK (Erstanalyse)");
            dokuContent.AppendLine("  Zeigt:");
            dokuContent.AppendLine("    • Defender-Status (Antivirus aktiv?)");
            dokuContent.AppendLine("    • Windows-Version (Home/Pro/Enterprise)");
            dokuContent.AppendLine("    • CPU + Kernanzahl");
            dokuContent.AppendLine("    • RAM (verfügbar / gesamt)");
            dokuContent.AppendLine("    • Laufwerke (freier Speicher)");
            dokuContent.AppendLine("    • Internet-Verbindung");
            dokuContent.AppendLine("    • Netzwerk-Adapter");
            dokuContent.AppendLine("    • Akku-Gesundheit (Laptops)");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ SMART STATUS (Festplatte)");
            dokuContent.AppendLine("  Prüfung: Selbstdiagnose von HDD/SSD");
            dokuContent.AppendLine("  Status: OK = Healthy | WARNUNG = Fehler möglich | FEHLER = Ausfallrisiko");
            dokuContent.AppendLine("  Wichtig: Regelmäßig prüfen, Backup vor Ausfall!");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ RAM TEST (mdsched.exe)");
            dokuContent.AppendLine("  Funktion: Sucht nach Speicher-Defekten");
            dokuContent.AppendLine("  ⚠️  Erfordert Neustart (läuft vor Windows)");
            dokuContent.AppendLine("  Symptom: Zufällige Abstürze, Memory-Fehler");
            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 4. DRUCKER-VERWALTUNG
            dokuContent.AppendLine("4. DRUCKER-VERWALTUNG - WARTUNG & SUPPORT");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ SPOOLER FIX");
            dokuContent.AppendLine("  Problem: Drucker hängt, Dokumente drucken nicht");
            dokuContent.AppendLine("  Lösung: net stop spooler & net start spooler");
            dokuContent.AppendLine("  Effektivität: 90% aller Druckprobleme gelöst");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ GHOST PRINTER WIPE");
            dokuContent.AppendLine("  Problem: Alte Drucker-Kopien (Kopie 1, Kopie 2) lassen sich nicht entfernen");
            dokuContent.AppendLine("  Lösung: Tiefe Bereinigung via Registry & PowerShell");
            dokuContent.AppendLine("  Nutzen: Erlaubt Neuinstallation");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ DRUCKER LISTE & STATUS");
            dokuContent.AppendLine("  Anzeige: Alle installierten Drucker mit IP-Adressen");
            dokuContent.AppendLine("  Status: ONLINE = einsatzbereit | OFFLINE = nicht erreichbar");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ ZEBRA ZPL CODE GENERATOR");
            dokuContent.AppendLine("  Spezial: Für ZD620 Etiketten-Drucker");
            dokuContent.AppendLine("  Funktion: Sendet ZPL-Befehle direkt an Drucker");
            dokuContent.AppendLine("  Befehle: Kalibrieren, Status, Testdruck, Config speichern");
            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 5. LENOVO SPEZIAL
            dokuContent.AppendLine("5. LENOVO-SUPPORT - HERSTELLER-TOOLS");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ LENOVO UPDATE (TVSU)");
            dokuContent.AppendLine("  Funktion: Stellt BIOS, Firmware, Treiber auf Stand");
            dokuContent.AppendLine("  Wichtig: Monatlich empfohlen für Sicherheit");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ TREIBER PORTAL");
            dokuContent.AppendLine("  Link: pcsupport.lenovo.com");
            dokuContent.AppendLine("  Nutzen: Download aktueller/älterer Treiberversionen");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ AKKU-ANALYSE");
            dokuContent.AppendLine("  Messung: Health % (aktuell) vs. Design-Kapazität");
            dokuContent.AppendLine("  Skala:");
            dokuContent.AppendLine("    90-100%: Hervorragend");
            dokuContent.AppendLine("    80-90%: Sehr gut");
            dokuContent.AppendLine("    70-80%: Gut (Normal)");
            dokuContent.AppendLine("    50-70%: Verschlissen (Austausch in 6-12 Monaten)");
            dokuContent.AppendLine("    <50%: DEFEKT (Gefahr: Aufblähen!)");
            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 6. SICHERHEIT & USER-AUDIT
            dokuContent.AppendLine("6. SICHERHEIT & USER-AUDIT - SCHUTZ-CHECK");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ DEFENDER-STATUS PROFI");
            dokuContent.AppendLine("  Prüfung: Antivirus aktiv, Cloud-Schutz, letzte Updates");
            dokuContent.AppendLine("  Aktion: Auto-Reparatur mit Cloud-Aktivierung");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ ZERTIFIKATS-AUDIT");
            dokuContent.AppendLine("  Prüfung: Gültige Domänen-Zertifikate");
            dokuContent.AppendLine("  Problem: Abgelaufen = Netzwerk-Probleme!");
            dokuContent.AppendLine("  Aktion: Auto-Erneuerung via Group Policy");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ BROWSER-CHECK");
            dokuContent.AppendLine("  Analyse: Cache von Edge & Chrome");
            dokuContent.AppendLine("  Speichergewinn: Oft 200-500 MB");
            dokuContent.AppendLine();
            dokuContent.AppendLine("✓ UNSIGNIERTE PROGRAMME");
            dokuContent.AppendLine("  Warnung: Programme ohne offizielle Signatur");
            dokuContent.AppendLine("  Kritisch: Dateien in %TEMP%, Public, LocalAppData");
            dokuContent.AppendLine("  Nutzen: Malware-Detection");
            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 7. ERSTE HILFE
            // 7. ERSTE HILFE
            dokuContent.AppendLine("7. ERSTE HILFE - SCHNELLE LÖSUNGEN");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();
            dokuContent.AppendLine("Problem: PC SEHR LANGSAM");
            dokuContent.AppendLine("  → Button: 'PC sehr langsam' (Reinigung + Disk Check)");
            dokuContent.AppendLine("  ├─ Löscht: Temp-Dateien, Downloads-Müll");
            dokuContent.AppendLine("  └─ Prüft: Dateisystem auf Fehler");
            dokuContent.AppendLine();

            dokuContent.AppendLine("Problem: WINDOWS FEHLER / INSTABIL");
            dokuContent.AppendLine("  → Button: 'Windows Fehler' (SFC Fix)");
            dokuContent.AppendLine("  ├─ Symptome: Abstürze, fehlende Funktionen");
            dokuContent.AppendLine("  └─ Lösung: Repariert beschädigte Systemdateien");
            dokuContent.AppendLine();

            dokuContent.AppendLine("Problem: SPEICHER VOLL");
            dokuContent.AppendLine("  → Button: 'Speicher voll' (WinSxS Clean)");
            dokuContent.AppendLine("  ├─ Freigabe: 3-10 GB möglich!");
            dokuContent.AppendLine("  └─ Entfernt: Alte Update-Dateien (sicher)");
            dokuContent.AppendLine();

            dokuContent.AppendLine("Problem: KEIN INTERNET");
            dokuContent.AppendLine("  → Button: 'Kein Internet' (DNS + Netzwerk Reset)");
            dokuContent.AppendLine("  ├─ 1. Schritt: DNS-Cache löschen");
            dokuContent.AppendLine("  └─ 2. Schritt: Netzwerk komplett zurücksetzen");
            dokuContent.AppendLine();

            dokuContent.AppendLine("Problem: DRUCKER FIX NÖTIG");
            dokuContent.AppendLine("  → Button: 'Drucker Fix' (Spooler-Reset)");
            dokuContent.AppendLine("  ├─ Symptome: Dokumente drucken nicht, hängen");
            dokuContent.AppendLine("  └─ Lösung: Warteschlange leeren + Neustart");
            dokuContent.AppendLine();

            dokuContent.AppendLine("Problem: PC LANGSAM BEIM HOCHFAHREN");
            dokuContent.AppendLine("  → Button: 'Autostart Check' (Taskmgr öffnen)");
            dokuContent.AppendLine("  ├─ Aktion: Deaktivieren Sie unnötige Programme");
            dokuContent.AppendLine("  └─ Typ: 'Deaktiviert' = schneller Hochfahren");
            dokuContent.AppendLine();

            dokuContent.AppendLine("Problem: MASSIV INSTABIL / SYSTEM AM ENDE");
            dokuContent.AppendLine("  → Button: '!! NOTFALL !!' (Komplette Reparatur)");
            dokuContent.AppendLine("  ├─ Führt aus: DISM + SFC + Cleanup nacheinander");
            dokuContent.AppendLine("  ├─ Dauer: 45-90 Minuten");
            dokuContent.AppendLine("  └─ Erfolgsquote: ~85% bei Software-Problemen");
            dokuContent.AppendLine();

            dokuContent.AppendLine("Problem: PROGRAMME REAGIEREN NICHT / HÄNGEN");
            dokuContent.AppendLine("  → Button: 'Hängende Programme' (Task Killer)");
            dokuContent.AppendLine("  ├─ Funktion: Beendet 'Not Responding' Prozesse");
            dokuContent.AppendLine("  └─ Warnung: Ungespeicherte Daten gehen verloren!");
            dokuContent.AppendLine();

            dokuContent.AppendLine("Problem: BEAMER / MONITOR WIRD NICHT ERKANNT");
            dokuContent.AppendLine("  → Button: 'Monitor / Beamer Fix' (Grafik-Reset)");
            dokuContent.AppendLine("  ├─ Neu startet: Display-Treiber, Grafik-Eingang");
            dokuContent.AppendLine("  └─ Hilft bei: Second Monitor, Presenter-Mode");
            dokuContent.AppendLine();

            dokuContent.AppendLine("Problem: TASKLEISTE KAPUTT / DESKTOP FEHLER");
            dokuContent.AppendLine("  → Button: 'Desktop Refresh' (Explorer-Neustart)");
            dokuContent.AppendLine("  ├─ Symptome: Icons fehlen, Taskleiste eingefroren");
            dokuContent.AppendLine("  └─ Lösung: explorer.exe beenden + neu starten");
            dokuContent.AppendLine();

            dokuContent.AppendLine();
            dokuContent.AppendLine("ENTSCHEIDUNGSHILFE: WELCHER BUTTON?");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();
            dokuContent.AppendLine("Symptom: PC braucht >2 Min zum Hochfahren");
            dokuContent.AppendLine("  →→→ AUTOSTART CHECK");
            dokuContent.AppendLine();
            dokuContent.AppendLine("Symptom: Games/Videos stottern, System fühlt sich träge an");
            dokuContent.AppendLine("  →→→ PC SEHR LANGSAM");
            dokuContent.AppendLine();
            dokuContent.AppendLine("Symptom: Festplatte fast voll, nur noch 1-2 GB frei");
            dokuContent.AppendLine("  →→→ SPEICHER VOLL");
            dokuContent.AppendLine();
            dokuContent.AppendLine("Symptom: Internet funktioniert, aber Webseiten laden nicht");
            dokuContent.AppendLine("  →→→ DNS FLUSH (Netzwerk-Tools, nicht Erste Hilfe!)");
            dokuContent.AppendLine();
            dokuContent.AppendLine("Symptom: Völlig offline, kein Internet, kein LAN");
            dokuContent.AppendLine("  →→→ KEIN INTERNET");
            dokuContent.AppendLine();
            dokuContent.AppendLine("Symptom: Drucker wird nicht erkannt oder druckt nicht");
            dokuContent.AppendLine("  →→→ DRUCKER FIX");
            dokuContent.AppendLine();
            dokuContent.AppendLine("Symptom: PC startet ständig neu, Bluescreens, Abstürze");
            dokuContent.AppendLine("  →→→ WINDOWS FEHLER");
            dokuContent.AppendLine();
            dokuContent.AppendLine("Symptom: System ist TOTAL kaputt, nichts funktioniert mehr");
            dokuContent.AppendLine("  →→→ !! NOTFALL !!");
            dokuContent.AppendLine();

            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 8. ERWEITERTE FUNKTIONEN
            dokuContent.AppendLine("8. ERWEITERTE FUNKTIONEN - PROFI-TOOLS");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();

            dokuContent.AppendLine("✓ DEFENDER-STATUS PROFI");
            dokuContent.AppendLine("  Prüfung: Antivirus aktiv? Cloud-Schutz an?");
            dokuContent.AppendLine("  Status:");
            dokuContent.AppendLine("    TRUE  = Antivirus aktiv + Cloud-Intelligenz");
            dokuContent.AppendLine("    FALSE = Deaktiviert (KRITISCH!)");
            dokuContent.AppendLine("  Auto-Fix: Cloud-Schutz wird automatisch aktiviert");
            dokuContent.AppendLine();

            dokuContent.AppendLine("✓ ZERTIFIKATS-STATUS");
            dokuContent.AppendLine("  Funktion: Prüft Domain-Authentifizierung");
            dokuContent.AppendLine("  Problem: Abgelaufenes Zertifikat = Netzwerk-Probleme");
            dokuContent.AppendLine("  Auto-Fix: gpupdate /force erneuert Zertifikate");
            dokuContent.AppendLine();

            dokuContent.AppendLine("✓ BROWSER-CHECK (Edge + Chrome)");
            dokuContent.AppendLine("  Analyse: Cache-Größe beider Browser");
            dokuContent.AppendLine("  Speichergewinn: 200-500 MB möglich");
            dokuContent.AppendLine("  Warnung: Browser müssen geschlossen sein!");
            dokuContent.AppendLine();

            dokuContent.AppendLine("✓ UNSIGNIERTE PROGRAMME");
            dokuContent.AppendLine("  Warnung: Zeigt Software ohne offizielle Microsoft-Signatur");
            dokuContent.AppendLine("  KRITISCH: Programme in %TEMP% oder AppData");
            dokuContent.AppendLine("  Bewertung: Manuell prüfen - könnte Malware sein");
            dokuContent.AppendLine();

            dokuContent.AppendLine("✓ NETZ-FREIGABEN");
            dokuContent.AppendLine("  Anzeige: Welche Ordner sind im Netzwerk sichtbar?");
            dokuContent.AppendLine("  WARNUNG: C: oder Users-Ordner freigegeben = KRITISCH!");
            dokuContent.AppendLine("  Lösung: Freigaben über Systemsteuerung entfernen");
            dokuContent.AppendLine();

            dokuContent.AppendLine("✓ LIZENZ-AUSLESER");
            dokuContent.AppendLine("  Funktion: Liest Windows-Keys und Office-Installationen aus");
            dokuContent.AppendLine("  Nutzen: Support-Anfragen, Lizenzüberblick");
            dokuContent.AppendLine("  Hinweis: Moderne Abo-Software (Adobe) funktioniert anders");
            dokuContent.AppendLine();

            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 9. TIPPS & TRICKS
            dokuContent.AppendLine("9. PROFI-TIPPS & BEST PRACTICES");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();

            dokuContent.AppendLine("TIPP 1: REGELMÄSSIGE WARTUNG");
            dokuContent.AppendLine("  Monatlich:");
            dokuContent.AppendLine("    • System-Reinigung (2 Min)");
            dokuContent.AppendLine("    • Lenovo Update Check (10 Min)");
            dokuContent.AppendLine("    • Windows Updates (20 Min)");
            dokuContent.AppendLine("  Quartalsweise:");
            dokuContent.AppendLine("    • Akku-Analyse (Laptops)");
            dokuContent.AppendLine("    • SMART-Status prüfen");
            dokuContent.AppendLine("    • AUTO-PILOT Vollwartung (90 Min)");
            dokuContent.AppendLine();

            dokuContent.AppendLine("TIPP 2: BACKUP VOR GROSSEN REPARATUREN");
            dokuContent.AppendLine("  Vor folgenden Buttons: Backup machen!");
            dokuContent.AppendLine("    • Disk Repair (/f /r)");
            dokuContent.AppendLine("    • Total Network Fix");
            dokuContent.AppendLine("    • Ghost Printer Wipe");
            dokuContent.AppendLine("    • !! NOTFALL !!");
            dokuContent.AppendLine();

            dokuContent.AppendLine("TIPP 3: NEUSTART NACH ÄNDERUNGEN");
            dokuContent.AppendLine("  Immer neu starten nach:");
            dokuContent.AppendLine("    • DISM oder SFC Reparatur");
            dokuContent.AppendLine("    • chkdsk /f /r");
            dokuContent.AppendLine("    • Total Network Fix (erzwingt Neustart)");
            dokuContent.AppendLine();

            dokuContent.AppendLine("TIPP 4: LOG-DATEI SPEICHERN");
            dokuContent.AppendLine("  So speichern Sie den Log:");
            dokuContent.AppendLine("    1. Button 'Save Log' (rechts oben)");
            dokuContent.AppendLine("    2. Dateiname eingeben");
            dokuContent.AppendLine("    3. Mit Support-Anfrage mitschicken");
            dokuContent.AppendLine();

            dokuContent.AppendLine("TIPP 5: ADMIN-RECHTE ERFORDERLICH");
            dokuContent.AppendLine("  Einige Funktionen brauchen Admin-Rechte:");
            dokuContent.AppendLine("    • Alle Reparatur-Buttons");
            dokuContent.AppendLine("    • Sicherheits-Audit");
            dokuContent.AppendLine("    • Zertifikats-Erneuerung");
            dokuContent.AppendLine("  Lösung: CATOPS als Admin starten (Rechtsklick)");
            dokuContent.AppendLine();

            dokuContent.AppendLine("TIPP 6: KEINE PANISCHE REAKTION");
            dokuContent.AppendLine("  Was normal ist:");
            dokuContent.AppendLine("    • SFC-Check dauert 15 Minuten");
            dokuContent.AppendLine("    • chkdsk/f/r braucht 1-2 Stunden");
            dokuContent.AppendLine("    • AUTO-PILOT dauert 90 Minuten");
            dokuContent.AppendLine("  → Geduld haben, PC darf nicht ausgeschaltet werden!");
            dokuContent.AppendLine();

            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 10. FEHLERBEHEBUNG
            dokuContent.AppendLine("10. WENN ETWAS NICHT FUNKTIONIERT");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();

            dokuContent.AppendLine("❌ FEHLER: 'Zugriff verweigert'");
            dokuContent.AppendLine("  Ursache: Keine Admin-Rechte");
            dokuContent.AppendLine("  Lösung: CATOPS als Administrator starten");
            dokuContent.AppendLine();

            dokuContent.AppendLine("❌ FEHLER: 'Befehl wird nicht erkannt'");
            dokuContent.AppendLine("  Ursache: PowerShell oder CMD nicht verfügbar");
            dokuContent.AppendLine("  Lösung: Windows-Reparatur (Button: WINDOWS FEHLER)");
            dokuContent.AppendLine();

            dokuContent.AppendLine("❌ FEHLER: SFC/DISM meldet Fehler, kann nicht reparieren");
            dokuContent.AppendLine("  Problem: Bootsektor beschädigt");
            dokuContent.AppendLine("  Lösung: Windows Reparaturmedium (USB-Stick) erforderlich");
            dokuContent.AppendLine("          oder Neuinstallation");
            dokuContent.AppendLine();

            dokuContent.AppendLine("❌ FEHLER: Drucker-Fehler trotz Fix");
            dokuContent.AppendLine("  Tipp 1: Drucker aus- und einstecken");
            dokuContent.AppendLine("  Tipp 2: Button 'Ghost Printer Wipe' versuchen");
            dokuContent.AppendLine("  Tipp 3: Drucker-Treiber von Hersteller neu installieren");
            dokuContent.AppendLine();

            dokuContent.AppendLine("❌ FEHLER: Internet funktioniert trotz 'KEIN INTERNET' Fix");
            dokuContent.AppendLine("  Grund: Hardware-Problem (Netzwerkkarte kaputt)");
            dokuContent.AppendLine("  Prüfung: Button 'Live LAN-Check' ausführen");
            dokuContent.AppendLine("  Lösung: Netzwerktreiber aktualisieren (Lenovo Update)");
            dokuContent.AppendLine();

            dokuContent.AppendLine();
            dokuContent.AppendLine();

            // 11. KONTAKT & SUPPORT
            dokuContent.AppendLine("11. SUPPORT & WEITERE INFORMATIONEN");
            dokuContent.AppendLine("───────────────────────────────────────────────────────");
            dokuContent.AppendLine();

            dokuContent.AppendLine("CATOPS VERSION: 1.0 Ultimate Toolkit");
            dokuContent.AppendLine("Entwickelt von: Martina Salzer");
            dokuContent.AppendLine("Weitere Tools im Modul:");
            dokuContent.AppendLine("  ├─ Systemwartung (6 Funktionen)");
            dokuContent.AppendLine("  ├─ Netzwerk-Tools (8 Funktionen)");
            dokuContent.AppendLine("  ├─ Hardware-Diagnose (7 Funktionen)");
            dokuContent.AppendLine("  ├─ Drucker-Management (7 Funktionen)");
            dokuContent.AppendLine("  ├─ Lenovo Support (8 Funktionen)");
            dokuContent.AppendLine("  ├─ Sicherheits-Audit (6 Funktionen)");
            dokuContent.AppendLine("  └─ Erste Hilfe (12 Schnellprotokolle)");
            dokuContent.AppendLine();

            dokuContent.AppendLine("EXTERNE RESSOURCEN:");
            dokuContent.AppendLine("  • Microsoft Support: support.microsoft.com");
            dokuContent.AppendLine("  • Lenovo Support: pcsupport.lenovo.com");
            dokuContent.AppendLine("  • Windows Docs: docs.microsoft.com/windows");
            dokuContent.AppendLine("  • Zebra ZPL: www.zebra.com/zpl");
            dokuContent.AppendLine();

            // Hier ist der letzte Teil der dokuContent
            dokuContent.AppendLine("═════════════════════════════════════════════════════════");
            dokuContent.AppendLine("DOKUMENTATION ENDE");
            dokuContent.AppendLine("═════════════════════════════════════════════════════════");
            dokuContent.AppendLine();
            dokuContent.AppendLine($"Generiert: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
            dokuContent.AppendLine("© 2024 CATOPS - Alle Rechte vorbehalten");






            // Im Log anzeigen (mit Farben)
            string[] lines = dokuContent.ToString().Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            foreach (string line in lines)
            {
                Color c = line.Contains("╔") || line.Contains("╚") ? Color.Cyan : Color.White;
                logMethod(line, c);
            }

            // --- SPEICHERN DIALOG ---
            logMethod("\n[?] Frage: Dokumentation als Datei exportieren?", Color.Cyan);

            DialogResult result = MessageBox.Show(
                "Möchten Sie die vollständige Dokumentation als TXT-Datei speichern?",
                "CATOPS Export",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                SaveDokuToFile(dokuContent.ToString(), logMethod);
            }
        }

        private static void SaveDokuToFile(string content, Action<string, Color> logMethod)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Textdatei (*.txt)|*.txt";
                sfd.FileName = $"CATOPS_Doku_{DateTime.Now:yyyy-MM-dd}.txt";
                sfd.Title = "Speichere CATOPS Handbuch";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        File.WriteAllText(sfd.FileName, content, Encoding.UTF8);
                        logMethod($"\n✓ Erfolgreich gespeichert: {sfd.FileName}", Color.Lime);

                        // Datei sofort öffnen
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                    }
                    catch (Exception ex)
                    {
                        logMethod($"\n✗ Fehler beim Speichern: {ex.Message}", Color.Red);
                    }
                }
            }
        }
    }
}