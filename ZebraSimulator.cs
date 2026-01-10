using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Linq;

namespace CATOPS
{
    public class ZebraSimulator
    {
        // Datenbank mit ZPL-Befehlen und Erklärungen
        private Dictionary<string, string> commandExplanations = new Dictionary<string, string>()
        {
            { "^XA", "Etiketten-Start: Beginnt ein neues Etikett" },
            { "^XZ", "Etiketten-Ende: Beendet das Etikett und startet den Druck" },
            { "^PW", "Print Width: Setzt die Druckbreite in Dots" },
            { "^LL", "Label Length: Setzt die Etikettenlänge in Dots" },
            { "^PR", "Print Rate: Geschwindigkeit in ips (inches per second)" },
            { "^MD", "Media Darkness: Druckkopf-Temperatur (0-30)" },
            { "^MMT", "Print Mode Tear-Off: Abreiß-Modus" },
            { "^MMP", "Print Mode Peel-Off: Spende-Modus" },
            { "^MMC", "Print Mode Cutter: Schneide-Modus" },
            { "^MTD", "Media Type Direct: Thermodirekt (ohne Farbband)" },
            { "^MTT", "Media Type Transfer: Thermotransfer (mit Farbband)" },
            { "^MNY", "Media Tracking: Auto-Erkennung (Gap/Notch)" },
            { "^CI28", "Character Encoding: UTF-8 für Umlaute" },
            { "^JUS", "Configuration Save: Speichert dauerhaft im EEPROM" },
            { "~JC", "Auto Calibration: Kalibriert Sensoren" },
            { "^FO", "Field Origin: Positioniert Text/Barcode (X,Y)" },
            { "^A0", "Font: Skalierbare Schriftart" },
            { "^FD", "Field Data: Der eigentliche Text" },
            { "^FS", "Field Separator: Beendet ein Feld" },
            { "^BY", "Barcode Settings: Breite der Barcode-Striche" },
            { "^BC", "Code 128 Barcode" },
            { "^B3", "Code 39 Barcode" },
            { "^PQ", "Print Quantity: Anzahl der Etiketten" }
        };

        // Häufige Fehler und deren Lösungen
        private Dictionary<string, string> commonMistakes = new Dictionary<string, string>()
        {
            { "^PWohne Wert", "^PW benötigt einen Wert! Beispiel: ^PW812" },
            { "~JC im Block", "~JC sollte NACH ^XZ stehen, sonst verzögert es den Druck!" },
            { "^JUS ohne ^XZ", "^JUS muss VOR ^XZ stehen, um gespeichert zu werden!" },
            { "Umlaute ohne ^CI28", "Deutsche Zeichen brauchen ^CI28 am Anfang!" },
            { "^FD ohne ^FS", "Jedes ^FD braucht ein ^FS zum Abschluss!" }
        };

        public List<Feedback> GetWelcomeMessage()
        {
            var welcome = new List<Feedback>();
            welcome.Add(new Feedback("=== CATOPS ZPL Ultimate Designer [ZD620 Edition] ===", Color.LimeGreen));
            welcome.Add(new Feedback("Status: Simulator bereit. System stabil.", Color.White));
            welcome.Add(new Feedback("\n📚 LERNMODUS AKTIV:", Color.Yellow));
            welcome.Add(new Feedback("Dieses Tool analysiert, erklärt und korrigiert ZPL-Code.", Color.LightGray));
            welcome.Add(new Feedback("Nutzen Sie 'Logik-Check' für detaillierte Analysen.", Color.LightGray));
            welcome.Add(new Feedback("\n💡 TIPP: Bewege Maus über Befehle für Erklärungen!", Color.DeepSkyBlue));
            return welcome;
        }

        public List<Feedback> Simulate(string zpl)
        {
            var feedbackList = new List<Feedback>();
            string upperZpl = zpl.ToUpper();

            feedbackList.Add(new Feedback("=== ZPL CODE ANALYSE GESTARTET ===", Color.Cyan));
            feedbackList.Add(new Feedback("", Color.White));

            // --- 1. STRUKTURPRÜFUNG ---
            feedbackList.Add(new Feedback("📋 STRUKTUR-CHECK:", Color.Yellow));

            bool hasStart = upperZpl.Contains("^XA");
            bool hasEnd = upperZpl.Contains("^XZ");

            if (!hasStart)
                feedbackList.Add(new Feedback("  ❌ ^XA (Start) fehlt! Der Drucker ignoriert den Code.", Color.Red));
            else
                feedbackList.Add(new Feedback("  ✅ ^XA (Etiketten-Start) gefunden.", Color.LimeGreen));

            if (!hasEnd)
                feedbackList.Add(new Feedback("  ❌ ^XZ (Ende) fehlt! Das Etikett wird nicht gedruckt.", Color.Red));
            else
                feedbackList.Add(new Feedback("  ✅ ^XZ (Etiketten-Ende) gefunden.", Color.LimeGreen));

            feedbackList.Add(new Feedback("", Color.White));

            // --- 2. BEFEHLS-ERKENNUNG & ERKLÄRUNG ---
            feedbackList.Add(new Feedback("🔍 ERKANNTE BEFEHLE:", Color.Yellow));

            var foundCommands = new List<string>();
            foreach (var cmd in commandExplanations.Keys)
            {
                if (upperZpl.Contains(cmd))
                {
                    foundCommands.Add(cmd);
                    feedbackList.Add(new Feedback($"  • {cmd}: {commandExplanations[cmd]}", Color.Cyan));
                }
            }

            if (foundCommands.Count == 0)
                feedbackList.Add(new Feedback("  ℹ️ Keine bekannten Befehle gefunden.", Color.Gray));

            feedbackList.Add(new Feedback("", Color.White));

            // --- 3. HARDWARE-SPEZIFISCHE CHECKS ---
            feedbackList.Add(new Feedback("🖨️ HARDWARE-ANALYSE (ZD620):", Color.Yellow));

            // Druckbreite Check
            var widthMatch = Regex.Match(upperZpl, @"\^PW(\d+)");
            if (widthMatch.Success)
            {
                int width = int.Parse(widthMatch.Groups[1].Value);
                if (width > 812)
                    feedbackList.Add(new Feedback($"  ⚠️ Breite {width} überschreitet ZD620-Maximum (812 dots bei 203 DPI)!", Color.Orange));
                else
                    feedbackList.Add(new Feedback($"  ✅ Druckbreite: {width} dots (Passt für ZD620)", Color.LimeGreen));
            }

            // Geschwindigkeit Check
            var speedMatch = Regex.Match(upperZpl, @"\^PR(\d+)");
            if (speedMatch.Success)
            {
                int speed = int.Parse(speedMatch.Groups[1].Value);
                if (speed > 8)
                    feedbackList.Add(new Feedback($"  ⚠️ Tempo {speed} ips ist sehr schnell! Qualität könnte leiden.", Color.Orange));
                else if (speed < 3)
                    feedbackList.Add(new Feedback($"  ℹ️ Tempo {speed} ips ist langsam, aber gut für kleine Barcodes.", Color.Cyan));
                else
                    feedbackList.Add(new Feedback($"  ✅ Drucktempo: {speed} ips (Optimal)", Color.LimeGreen));
            }

            // Schwärze Check
            var darknessMatch = Regex.Match(upperZpl, @"\^MD(\d+)");
            if (darknessMatch.Success)
            {
                int darkness = int.Parse(darknessMatch.Groups[1].Value);
                if (darkness > 20)
                    feedbackList.Add(new Feedback($"  ⚠️ Schwärze {darkness} ist sehr hoch! Druckkopf-Verschleiß!", Color.Orange));
                else if (darkness < 10)
                    feedbackList.Add(new Feedback($"  ℹ️ Schwärze {darkness} ist niedrig. Druck könnte blass sein.", Color.Cyan));
                else
                    feedbackList.Add(new Feedback($"  ✅ Schwärze: {darkness} (Gut für Standardetiketten)", Color.LimeGreen));
            }

            feedbackList.Add(new Feedback("", Color.White));

            // --- 4. LOGIK & REIHENFOLGE ---
            feedbackList.Add(new Feedback("🧠 LOGIK-PRÜFUNG:", Color.Yellow));

            // Kalibrierung Position
            if (upperZpl.Contains("~JC"))
            {
                int firstXA = upperZpl.IndexOf("^XA");
                int lastXZ = upperZpl.LastIndexOf("^XZ");
                int jcPos = upperZpl.IndexOf("~JC");

                if (jcPos > firstXA && jcPos < lastXZ)
                    feedbackList.Add(new Feedback("  ⚠️ ~JC steht IM Etikett! Besser: Nach ^XZ für schnelleren Druck.", Color.Orange));
                else
                    feedbackList.Add(new Feedback("  ✅ ~JC (Kalibrierung) korrekt positioniert.", Color.LimeGreen));
            }

            // Speicher-Befehl Check
            if (upperZpl.Contains("^JUS"))
            {
                int jusPos = upperZpl.IndexOf("^JUS");
                int xzPos = upperZpl.IndexOf("^XZ");

                if (jusPos < xzPos)
                    feedbackList.Add(new Feedback("  ✅ ^JUS korrekt VOR ^XZ → Einstellungen werden gespeichert.", Color.Gold));
                else
                    feedbackList.Add(new Feedback("  ❌ ^JUS NACH ^XZ → Wird NICHT gespeichert!", Color.Red));
            }

            // UTF-8 Check
            if (upperZpl.Contains("^CI28"))
                feedbackList.Add(new Feedback("  ✅ UTF-8 Modus aktiv → Umlaute werden korrekt gedruckt.", Color.LimeGreen));
            else if (Regex.IsMatch(zpl, "[ÄÖÜäöüß]"))
                feedbackList.Add(new Feedback("  ⚠️ Umlaute gefunden ohne ^CI28 → Zeichensalat-Gefahr!", Color.Red));

            feedbackList.Add(new Feedback("", Color.White));

            // --- 5. HÄUFIGE FEHLER ERKENNEN ---
            feedbackList.Add(new Feedback("🔧 FEHLERSUCHE:", Color.Yellow));

            bool hasErrors = false;

            // Fehlende Werte bei Befehlen
            if (Regex.IsMatch(upperZpl, @"\^PW\s*\^"))
            { feedbackList.Add(new Feedback("  ❌ ^PW ohne Wert! Beispiel: ^PW812", Color.Red)); hasErrors = true; }

            if (Regex.IsMatch(upperZpl, @"\^PR\s*\^"))
            { feedbackList.Add(new Feedback("  ❌ ^PR ohne Wert! Beispiel: ^PR6", Color.Red)); hasErrors = true; }

            // Field Data ohne Field Separator
            int fdCount = Regex.Matches(upperZpl, @"\^FD").Count;
            int fsCount = Regex.Matches(upperZpl, @"\^FS").Count;
            if (fdCount > fsCount)
            { feedbackList.Add(new Feedback($"  ⚠️ {fdCount - fsCount} x ^FD ohne ^FS! Felder werden nicht gedruckt.", Color.Orange)); hasErrors = true; }

            if (!hasErrors)
                feedbackList.Add(new Feedback("  ✅ Keine typischen Fehler gefunden!", Color.LimeGreen));

            feedbackList.Add(new Feedback("", Color.White));

            // --- 6. ZUSAMMENFASSUNG & BEWERTUNG ---
            feedbackList.Add(new Feedback("📊 GESAMT-BEWERTUNG:", Color.Yellow));

            int score = 100;
            if (!hasStart) score -= 50;
            if (!hasEnd) score -= 50;
            if (hasErrors) score -= 20;

            Color scoreColor = score >= 80 ? Color.LimeGreen : score >= 60 ? Color.Orange : Color.Red;
            feedbackList.Add(new Feedback($"  Code-Qualität: {score}%", scoreColor));

            if (score == 100)
                feedbackList.Add(new Feedback("  🏆 PERFEKT! Der Code ist produktionsreif.", Color.Gold));
            else if (score >= 80)
                feedbackList.Add(new Feedback("  ✅ GUT! Kleine Optimierungen möglich.", Color.LimeGreen));
            else if (score >= 50)
                feedbackList.Add(new Feedback("  ⚠️ FUNKTIONIERT, aber Verbesserungen nötig.", Color.Orange));
            else
                feedbackList.Add(new Feedback("  ❌ KRITISCH! Code wird nicht drucken.", Color.Red));

            feedbackList.Add(new Feedback("", Color.White));
            feedbackList.Add(new Feedback("=== ANALYSE ABGESCHLOSSEN ===", Color.Cyan));

            return feedbackList;
        }

        // NEU: Gibt Tipps basierend auf dem Anwendungsfall
        public List<Feedback> GetRecommendations(string useCase)
        {
            var tips = new List<Feedback>();

            switch (useCase.ToLower())
            {
                case "versand":
                    tips.Add(new Feedback("📦 VERSAND-ETIKETTEN Empfehlungen:", Color.Yellow));
                    tips.Add(new Feedback("  • Größe: 103x150mm (834x1218 dots bei 203 DPI)", Color.Cyan));
                    tips.Add(new Feedback("  • Tempo: 6-8 ips (schnell genug, gute Qualität)", Color.Cyan));
                    tips.Add(new Feedback("  • Modus: ^MMT (Tear-Off für Abreißen)", Color.Cyan));
                    tips.Add(new Feedback("  • Barcode: ^BCN für Code-128", Color.Cyan));
                    break;

                case "lager":
                    tips.Add(new Feedback("📋 LAGER-ETIKETTEN Empfehlungen:", Color.Yellow));
                    tips.Add(new Feedback("  • Größe: 100x50mm (812x406 dots bei 203 DPI)", Color.Cyan));
                    tips.Add(new Feedback("  • Tempo: 4-6 ips (gute Barcode-Qualität)", Color.Cyan));
                    tips.Add(new Feedback("  • Schwärze: 12-15 (für kleine Schrift)", Color.Cyan));
                    tips.Add(new Feedback("  • Barcode: ^B3N für Code-39", Color.Cyan));
                    break;

                case "produkt":
                    tips.Add(new Feedback("🏷️ PRODUKT-ETIKETTEN Empfehlungen:", Color.Yellow));
                    tips.Add(new Feedback("  • Größe: 50x25mm (406x203 dots bei 203 DPI)", Color.Cyan));
                    tips.Add(new Feedback("  • Tempo: 3-4 ips (sehr hohe Qualität)", Color.Cyan));
                    tips.Add(new Feedback("  • Schwärze: 10-12 (schont Material)", Color.Cyan));
                    tips.Add(new Feedback("  • Font: ^A0N,20,20 für Lesbarkeit", Color.Cyan));
                    break;

                default:
                    tips.Add(new Feedback("ℹ️ Verfügbare Use-Cases:", Color.Yellow));
                    tips.Add(new Feedback("  • 'versand' - DHL/UPS Etiketten", Color.Gray));
                    tips.Add(new Feedback("  • 'lager' - Regal/Platz Etiketten", Color.Gray));
                    tips.Add(new Feedback("  • 'produkt' - Kleine Preisetiketten", Color.Gray));
                    break;
            }

            return tips;
        }

        // NEU: Generiert Beispiel-Code
        public string GenerateExample(string type)
        {
            switch (type.ToLower())
            {
                case "minimal":
                    return "^XA\n^FO50,50^A0N,30,30^FDHallo Welt!^FS\n^XZ";

                case "versand":
                    return "^XA\n^CI28\n^PW834\n^LL1218\n^PR6\n^MD15\n^MTD\n^MMT\n^MNY\n" +
                           "^FO50,50^A0N,40,40^FDVERSAND-ETIKETT^FS\n" +
                           "^FO50,150^BY3^BCN,100,Y,N,N^FD123456789^FS\n" +
                           "^PQ1\n^XZ";

                case "lager":
                    return "^XA\n^CI28\n^PW812\n^LL406\n^PR4\n^MD12\n^MTD\n^MMT\n^MNY\n" +
                           "^FO50,30^A0N,25,25^FDLAGER: A-12-5^FS\n" +
                           "^FO50,100^BY2^B3N,50,Y,N,N^FDART-001^FS\n" +
                           "^XZ";

                default:
                    return "^XA\n^FO50,50^A0N,30,30^FDBeispiel^FS\n^XZ";
            }
        }
    }

    public class Feedback
    {
        public string Message { get; set; }
        public Color TextColor { get; set; }
        public Feedback(string m, Color c) { Message = m; TextColor = c; }
    }
}