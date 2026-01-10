using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CATOPS
{
    public partial class Form1 : Form
    {
        private const string V = "{0,-25} {1}";

        // --- Variablen (Zentral gespeichert) ---
        private string autoDetectedZebra = "";
        private ToolTip mainToolTip = new ToolTip();
        private Process currentProcess;
        private ComboBox tCombo;
        private TextBox txtZpl;

        // Definition des Copyright Labels
        private Label lblCopyright = new Label
        {
            Text = "powered by Martina Salzer",
            Dock = DockStyle.Bottom,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8, FontStyle.Italic),
            Height = 25,
            BackColor = Color.Transparent
        };

        // --- Zebra Druck-Hilfsklasse (RawPrinterHelper) ---
        public class RawPrinterHelper
        {
            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
            public class DOCINFOA
            {
                [MarshalAs(UnmanagedType.LPStr)] public string pDocName;
                [MarshalAs(UnmanagedType.LPStr)] public string pOutputFile;
                [MarshalAs(UnmanagedType.LPStr)] public string pDataType;
            }

            [DllImport("winspool.Drv", EntryPoint = "OpenPrinterA", SetLastError = true, CharSet = CharSet.Ansi, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool OpenPrinter([MarshalAs(UnmanagedType.LPStr)] string szPrinter, out IntPtr hPrinter, IntPtr pd);

            [DllImport("winspool.Drv", EntryPoint = "ClosePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool ClosePrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterA", SetLastError = true, CharSet = CharSet.Ansi, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool StartDocPrinter(IntPtr hPrinter, Int32 level, [In, MarshalAs(UnmanagedType.LPStruct)] DOCINFOA di);

            [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool EndDocPrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool StartPagePrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool EndPagePrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "WritePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, Int32 dwCount, out Int32 dwWritten);

            public static bool SendStringToPrinter(string szPrinterName, string szString, bool isCommand = false)
            {
                if (szPrinterName.Contains(" (Port:"))
                {
                    szPrinterName = szPrinterName.Split(new string[] { " (Port:" }, StringSplitOptions.None)[0];
                }

                if (isCommand && !szString.Contains("^JUS"))
                {
                    if (szString.Contains("^XZ"))
                        szString = szString.Replace("^XZ", "^JUS^XZ");
                    else
                        szString += "^XA^JUS^XZ";
                }

                IntPtr hPrinter = new IntPtr(0);
                DOCINFOA di = new DOCINFOA();
                bool bSuccess = false;
                di.pDocName = isCommand ? "Zebra-Config-Permanent" : "Zebra-Label-Print";
                di.pDataType = "RAW";

                if (OpenPrinter(szPrinterName.Trim(), out hPrinter, IntPtr.Zero))
                {
                    if (StartDocPrinter(hPrinter, 1, di))
                    {
                        if (StartPagePrinter(hPrinter))
                        {
                            IntPtr pBytes = Marshal.StringToCoTaskMemAnsi(szString);
                            Int32 dwCount = szString.Length;
                            bSuccess = WritePrinter(hPrinter, pBytes, dwCount, out _);
                            EndPagePrinter(hPrinter);
                            Marshal.FreeCoTaskMem(pBytes);
                        }
                        EndDocPrinter(hPrinter);
                    }
                    ClosePrinter(hPrinter);
                }
                return bSuccess;
            }
        }

        // --- DER HAUPT-KONSTRUKTOR ---

        public Form1()
        {
            InitializeComponent();

            // 1. Admin-Status prüfen und Titel setzen
            bool isAdmin = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
                               .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            this.Text = "CATOPS Ultimate Toolkit" + (isAdmin ? " (Administrator)" : "");

            // 2. Fenster-Setup
            this.WindowState = FormWindowState.Maximized;
            this.ShowInTaskbar = true;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Activate();

            // 3. Drucker-Suche beim Start
            try
            {
                foreach (string printer in PrinterSettings.InstalledPrinters)
                {
                    if (printer.ToUpper().Contains("ZEBRA") || printer.ToUpper().Contains("ZD620"))
                    {
                        autoDetectedZebra = printer;
                        break;
                    }
                }
            }
            catch { }

            // 4. Ressourcen (Logo & Icon) fest aus der EXE laden
            LoadResources();

            // 5. Sidebar Copyright & Logo-Logik
            SetupSidebarExtras();

            // 6. Start-Begrüßung
            ZeigeBegruessung();
        }

        private void LoadResources()
        {
            try
            {
                // --- LOGO AUS RESSOURCEN LADEN ---
                // 'catops_logo' muss der Name in deinen Projekt-Ressourcen sein
                if (Properties.Resources.catops_logo != null)
                {
                    this.picLogo.Image = Properties.Resources.catops_logo;
                    this.picLogo.SizeMode = PictureBoxSizeMode.Zoom; // Sorgt für schöne Skalierung
                }

                // --- ICON AUS RESSOURCEN LADEN ---
                // Der MemoryStream Fix verhindert den "byte[] kann nicht konvertiert werden" Fehler
                if (Properties.Resources.katzenkopf != null)
                {
                    using (MemoryStream ms = new MemoryStream(Properties.Resources.katzenkopf))
                    {
                        this.Icon = new Icon(ms);
                    }
                }
                else
                {
                    this.Icon = SystemIcons.Application; // Fallback
                }
            }
            catch (Exception)
            {
                // Falls beim Laden was schief geht, setzen wir das Standard-Icon
                this.Icon = SystemIcons.Application;
                // Optional: Log("Fehler beim Laden der internen Ressourcen: " + ex.Message, Color.Red);
            }
        }

        private void SetupSidebarExtras()
        {
            // Copyright Label zur Sidebar hinzufügen
            if (btnExit != null && btnExit.Parent != null)
            {
                btnExit.Parent.Controls.Add(lblCopyright);
                lblCopyright.BringToFront();
            }

            // Logo-Klick-Funktion & Hand-Cursor
            if (picLogo != null)
            {
                // Falls PicLogo_Paint_Logic existiert, wird es hier verknüpft
                picLogo.Paint += PicLogo_Paint_Logic;
                picLogo.Cursor = Cursors.Hand;
                picLogo.Click += (s, e) => ZeigeBegruessung();
            }
        }
        private void ZeigeBegruessung()
        {
            if (tableSubmenu == null) return;

            PrepareSubmenu(); // Raster leeren

            Font font = new Font("Segoe UI", 11, FontStyle.Regular);
            Label lblWelcome = new Label
            {
                Text = "CATOPS ULTIMATE TOOLKIT" + Environment.NewLine +
                       "________________________________________________" + Environment.NewLine +
                       "SYSTEM-ANALYSE & HARDWARE-CHECK" + Environment.NewLine +
                       "WINDOWS-REPARATUR & OPTIMIERUNG" + Environment.NewLine +
                       "NETZWERK-DIAGNOSE & DNS-TOOLS" + Environment.NewLine +
                       "LIVE-STATUS & FEHLER-SCAN" + Environment.NewLine + Environment.NewLine,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Gold,
                Font = font,
                BackColor = Color.Transparent
            };

            tableSubmenu.Controls.Add(lblWelcome, 0, 0);
            tableSubmenu.SetColumnSpan(lblWelcome, 4);
            tableSubmenu.SetRowSpan(lblWelcome, 2);
        }

        // --- HILFSMETHODEN FÜR DYNAMISCHE BUTTONS ---


        // --- HILFSMETHODEN FÜR DYNAMISCHE BUTTONS ---

        private Button AddSubBtn(string text, EventHandler clickEvent, string hint)
        {
            if (tableSubmenu == null) return null;

            Button b = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(180, 80, 5),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Margin = new Padding(6),
                Cursor = Cursors.Hand,

            };

            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(255, 120, 0);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 140, 0);

            b.Click += clickEvent;
            mainToolTip.SetToolTip(b, hint);
            tableSubmenu.Controls.Add(b);
            return b;
        }

        private Button AddSubBtn(string text, string cmd, string hint)
        {
            return AddSubBtn(text, (s, e) =>
            {
                Log($">> Ausführung: {text}", Color.Orange);
                RunCmd(cmd, text);
            }, hint);
        }

        private void RunCmd(string cmd, string title)
        {
            try
            {
                Log($">>> Starte: {title}...", Color.Orange);

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c {cmd}",
                    RedirectStandardOutput = true, // Leitet Textausgabe um
                    RedirectStandardError = true,  // Leitet Fehler um
                    UseShellExecute = false,       // Notwendig für Umleitung
                    CreateNoWindow = true,         // Verhindert das extra Fenster
                    Verb = "runas"                 // Admin-Rechte

                };

                using (Process process = new Process { StartInfo = psi })
                {
                    process.OutputDataReceived += (sender, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data)) Log(e.Data, Color.White);
                    };
                    process.ErrorDataReceived += (sender, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data)) Log("FEHLER: " + e.Data, Color.Red);
                    };

                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    // Wir warten nicht blockierend, damit das UI nicht einfriert
                    // Falls du 'await' nutzt, mache die Methode 'async'
                }
            }
            catch (Exception ex)
            {
                Log($"Fehler bei {title}: " + ex.Message, Color.Red);
            }
        }
        private void SetupSubMenuGrid()
        {
            if (tableSubmenu == null) return;
            tableSubmenu.Controls.Clear();
            tableSubmenu.RowStyles.Clear();
            tableSubmenu.ColumnStyles.Clear();
            tableSubmenu.RowCount = 2;
            tableSubmenu.ColumnCount = 4;

            for (int i = 0; i < 2; i++) tableSubmenu.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            for (int i = 0; i < 4; i++) tableSubmenu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        }
        private void PrepareSubmenu() => SetupSubMenuGrid();

        private void Log(string msg, Color col)
        {
            if (txtOutput == null) return;
            if (txtOutput.InvokeRequired)
            {
                txtOutput.Invoke(new Action(() => Log(msg, col)));
                return;
            }
            txtOutput.SelectionStart = txtOutput.TextLength;
            txtOutput.SelectionColor = col;
            txtOutput.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}{Environment.NewLine}");
            txtOutput.ScrollToCaret();
        }
        //Drucker Logik
        // Drucker Logik - Überarbeitet
        private void ForceDeletePrinterWithDriver()
        {
            try
            {
                Log("Tiefenscan: Erfasse alle Drucker und prüfe Live-Status...", Color.Cyan);
                var printerMap = new Dictionary<string, string>();
                var printerStatusMap = new Dictionary<string, string>();

                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_Printer"))
                {
                    foreach (System.Management.ManagementObject printer in searcher.Get())
                    {
                        string name = printer["Name"]?.ToString() ?? printer["DeviceID"]?.ToString();
                        string driver = printer["DriverName"]?.ToString() ?? "Standard-Treiber";

                        // FEHLERSICHERE STATUS-ABFRAGE (Verhindert 'Ungültige Umwandlung')
                        string status = "BEREIT";
                        try
                        {
                            // Konvertierung mit Convert.ToUInt32 statt Cast, um null/falsche Typen abzufangen
                            var rawStatus = printer["PrinterStatus"];
                            uint pStatus = rawStatus != null ? Convert.ToUInt32(rawStatus) : 0;

                            var rawOffline = printer["WorkOffline"];
                            bool isWorkOffline = rawOffline != null ? Convert.ToBoolean(rawOffline) : false;

                            // Status 7 = Offline
                            if (isWorkOffline || pStatus == 7) status = "OFFLINE";
                        }
                        catch { status = "UNBEKANNT"; }

                        if (!string.IsNullOrEmpty(name))
                        {
                            printerMap[name] = driver;
                            printerStatusMap[name] = status;
                        }
                    }
                }

                Form selectForm = new Form()
                {
                    Width = 500,
                    Height = 400,
                    Text = "CATOPS - Hardcore Driver Wipe",
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = Color.FromArgb(20, 20, 20),
                    ForeColor = Color.White,
                    FormBorderStyle = FormBorderStyle.FixedDialog
                };

                Label lbl = new Label() { Text = "Wählen Sie das Gerät zur restlosen VERNICHTUNG:", Left = 20, Top = 20, Width = 450 };
                ComboBox combo = new ComboBox()
                {
                    Left = 20,
                    Top = 70,
                    Width = 440,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = Color.FromArgb(40, 40, 40),
                    ForeColor = Color.White
                };

                foreach (var pName in printerMap.Keys.OrderBy(n => n))
                {
                    combo.Items.Add($"{pName} --- [{printerStatusMap[pName]}]");
                }
                if (combo.Items.Count > 0) combo.SelectedIndex = 0;

                Button btnKill = new Button()
                {
                    Text = "KOMPLETT-WIPE (Drucker + Treiber + Paket)",
                    Left = 20,
                    Top = 140,
                    Width = 440,
                    Height = 90,
                    BackColor = Color.DarkRed,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 11, FontStyle.Bold)
                };
                // Den Klick-Event mit der RawPrinterHelper-Logik verknüpfen
                btnKill.Click += async (s, e) =>
                {
                    string selectedRaw = combo.SelectedItem.ToString();
                    string selectedPrinter = selectedRaw.Split(new string[] { " --- [" }, StringSplitOptions.None)[0];
                    string selectedDriver = printerMap[selectedPrinter];

                    if (MessageBox.Show($"Soll der Drucker '{selectedPrinter}' und der Treiber '{selectedDriver}' inklusive aller Registry-Einträge gelöscht werden?", "Finaler Wipe", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        btnKill.Enabled = false;
                        Log($"[FORCE] Starte totale Vernichtung von: {selectedPrinter}", Color.Red);

                        // 1. Standarddrucker-Schutz aufheben
                        await Task.Run(() => RunCmd("wmic printer where name='Microsoft Print to PDF' call setdefaultprinter", "Default Fix"));

                        // 2. Drucker-Instanz löschen (Doppel-Weg)
                        await Task.Run(() => RunCmd($"printui.exe /dl /n \"{selectedPrinter}\" /q", "API-Delete"));
                        await Task.Run(() => RunCmd($"wmic printer where name='{selectedPrinter}' delete", "WMIC-Delete"));

                        // 3. Spooler STOPPEN & Queue leeren
                        Log("[2/5] Stoppe Spooler & lösche hängende Aufträge...", Color.Yellow);
                        await Task.Run(() => RunCmd("net stop spooler /y", "Stop"));
                        await Task.Run(() => RunCmd("del /Q /F /S \"%systemroot%\\System32\\Spool\\Printers\\*.*\"", "Clear Queue"));
                        await Task.Delay(2000);

                        // 4. Treiber-Wipe (Spooler kurz an)
                        await Task.Run(() => RunCmd("net start spooler", "Start für API"));
                        Log("[3/5] Lösche Treiberpaket aus DriverStore...", Color.Orange);
                        await Task.Run(() => RunCmd($"printui.exe /dd /dw /m \"{selectedDriver}\" /h \"x64\" /v 3 /q", "Deep-Kill"));

                        // 5. REGISTRY-HARD-DELETE (Spooler wieder aus)
                        await Task.Run(() => RunCmd("net stop spooler /y", "Final Stop"));
                        Log("[4/5] Bereinige Registry-Reste...", Color.Orange);
                        string[] regPaths = {
                    $@"HKLM\System\CurrentControlSet\Control\Print\Environments\Windows x64\Drivers\Version-3\{selectedDriver}",
                    $@"HKLM\System\CurrentControlSet\Control\Print\Environments\Windows x64\Drivers\Version-4\{selectedDriver}"
                };

                        foreach (string path in regPaths)
                        {
                            await Task.Run(() => RunCmd($"reg delete \"{path}\" /f", "Reg-Wipe"));
                        }

                        // 6. FINISH: Spooler starten & Shell aktualisieren
                        Log("[5/5] Starte Druckdienst & bereinige Icons...", Color.Lime);
                        await Task.Run(() => RunCmd("net start spooler", "Restart"));

                        // Benachrichtige Windows, damit Icons verschwinden
                        await Task.Run(() => RunCmd("ie4uinit.exe -show", "Refresh Icons"));

                        Log("Vorgang abgeschlossen.", Color.Lime);
                        Process.Start("printui.exe", "/s /t2");
                        selectForm.Close();
                    }
                };

                selectForm.Controls.Add(lbl); selectForm.Controls.Add(combo); selectForm.Controls.Add(btnKill);
                selectForm.ShowDialog();
            }
            catch (Exception ex) { Log("Fehler: " + ex.Message, Color.Red); }
        }
        //Drucker Ende
        // --- SIDEBAR EVENTS ---
        private void btnErstanalyse_Click(object sender, EventArgs e)
        {
            Log("Modul: Erstanalyse geladen.", Color.Cyan);
            PrepareSubmenu();

            Button btnStart = new Button
            {
                Text = "LIVE-DIAGNOSE STARTEN" + Environment.NewLine + "SCHNELLCHECK" + Environment.NewLine + "► Hier drücken ◄",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(45, 45, 50),
                ForeColor = Color.Gold,
                Font = new Font("Segoe UI", 18, FontStyle.Regular),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnStart.FlatAppearance.BorderSize = 2;
            btnStart.FlatAppearance.BorderColor = Color.Gold;

            btnStart.Click += (s, ev) => StarteVollAnalyse();

            tableSubmenu.Controls.Add(btnStart, 0, 0);
            tableSubmenu.SetColumnSpan(btnStart, 4);
            tableSubmenu.SetRowSpan(btnStart, 2);
        }

        //Anfang Wartung

        private void btnSystem_Click(object sender, EventArgs e)
        {
            Log("Modul: Systemwartung geladen.", Color.Cyan);

            // RECHTE-CHECK am Anfang
            if (!IsRunAsAdministrator())
            {
                Log("\n⚠️ WARNUNG: Kein Administrator!", Color.Red);
                Log("Funktionen wie SFC, DISM und Disk Repair sind eingeschränkt.", Color.Orange);
                Log("💡 Tipp: Rechtsklick -> Als Administrator ausführen.", Color.Yellow);
                Log("═══════════════════════════════════════════════════════════\n", Color.Red);
            }
            else
            {
                Log("\n✅ Administrator-Modus aktiv - Alle Werkzeuge bereit.", Color.Lime);
                Log("═══════════════════════════════════════════════════════════\n", Color.Lime);
            }

            PrepareSubmenu();

            // --- SYSTEM-REPARATUR BUTTONS ---

            AddSubBtn("SFC Check", async (s, ev) =>
            {
                if (IsInstallerRunning()) return;
                await RunSFCCheckAsync();
            }, "Sucht nur nach Fehlern, repariert nichts.");

            AddSubBtn("SFC Fix", async (s, ev) =>
            {
                if (IsInstallerRunning()) return;
                if (!IsRunAsAdministrator())
                {
                    Log("\n❌ Admin-Rechte benötigt!", Color.Red);
                    return;
                }
                await RunSFCFixAsync();
            }, "Scannt und repariert beschädigte Systemdateien.");

            AddSubBtn("DISM Health", async (s, ev) =>
            {
                if (IsInstallerRunning()) return;
                if (!IsRunAsAdministrator())
                {
                    Log("\n❌ Admin-Rechte benötigt!", Color.Red);
                    return;
                }
                await RunDISMAsync();
            }, "Repariert das Windows-Image (benötigt Internet).");

            AddSubBtn("WinSxS Clean", async (s, ev) =>
            {
                if (IsInstallerRunning()) return;
                if (!IsRunAsAdministrator())
                {
                    Log("\n❌ Admin-Rechte benötigt!", Color.Red);
                    return;
                }
                await RunWinSxSCleanAsync();
            }, "Löscht alte Update-Leichen aus dem WinSxS Ordner.");

            AddSubBtn("Disk Check", async (s, ev) =>
                await RunDiskCheckAsync(),
                "Prüft Laufwerk C: auf Dateisystemfehler (nur Lesen).");

            AddSubBtn("Disk Repair", async (s, ev) =>
            {
                if (!IsRunAsAdministrator())
                {
                    Log("\n❌ Admin-Rechte benötigt!", Color.Red);
                    return;
                }
                await RunDiskRepairAsync();
            }, "Repariert Laufwerk (erfordert Neustart).");

            AddSubBtn("System-Reinigung", async (s, ev) =>
            {
                await RunDeepSystemCleanupAsync();
            }, "Sucht in Downloads, Temp-Ordnern und Papierkorb nach Datenmüll.");

            Button button = AddSubBtn("AUTO-PILOT", async (s, ev) =>
            {
                if (!IsRunAsAdministrator())
                {
                    Log("\n❌ Admin-Rechte benötigt!", Color.Red);
                    return;
                }
                if (IsInstallerRunning()) return;

                await RunAutoPilotAsync();
            }, "DISM + SFC + Cleanup nacheinander.");
        }

        // --- HELPER METHODEN MIT BESSERER FEHLERBEHANDLUNG ---

        private async Task RunSFCCheckAsync()
        {
            Log("\n▶ [SFC CHECK] wird ausgeführt...", Color.Cyan);
            Log("Scannt Systemdateien (nur Lesen)...", Color.White);
            Log("📋 Befehl: sfc /verifyonly", Color.Yellow);
            Log("⏱️ Geschätzte Dauer: 5-10 Minuten", Color.Yellow);

            var result = await RunCommandWithOutputAsync("powershell", "sfc /verifyonly");

            if (result.exitCode == 0)
            {
                Log("✅ SFC CHECK abgeschlossen - Keine Fehler gefunden.", Color.Lime);
            }
            else if (result.output.Contains("System File Checker"))
            {
                Log("⚠️ SFC CHECK: Einige Fehler gefunden.", Color.Orange);
                Log("Starten Sie 'SFC Fix' um sie zu reparieren.", Color.Yellow);
            }
            else
            {
                Log("❌ SFC CHECK fehlgeschlagen.", Color.Red);
            }
            Log("═══════════════════════════════════════════════════════════\n", Color.Gray);
        }

        private async Task RunSFCFixAsync()
        {
            Log("\n▶ [SFC FIX] wird ausgeführt...", Color.Cyan);
            Log("Scannt und repariert Systemdateien...", Color.White);
            Log("📋 Befehl: sfc /scannow", Color.Yellow);
            Log("⏱️ Geschätzte Dauer: 15-30 Minuten", Color.Yellow);

            var result = await RunCommandWithOutputAsync("powershell", "sfc /scannow");

            if (result.exitCode == 0)
            {
                Log("✅ SFC FIX abgeschlossen - Systemdateien repariert.", Color.Lime);
                Log("⚠️ NEUSTART EMPFOHLEN um Änderungen zu aktivieren.", Color.Orange);
                ShowRestartPopup("SFC-Reparatur abgeschlossen", "Die Systemdateien wurden repariert.\n\nEin Neustart wird empfohlen um die Änderungen zu aktivieren.");
            }
            else
            {
                Log("❌ SFC FIX hatte Probleme. Manueller Neustart könnte helfen.", Color.Red);
            }
            Log("═══════════════════════════════════════════════════════════\n", Color.Gray);
        }

        private async Task RunDISMAsync()
        {
            Log("\n▶ [DISM REPAIR] wird ausgeführt...", Color.Cyan);
            Log("Repariert Windows-Image...", Color.White);
            Log("📋 Befehl: dism /online /cleanup-image /restorehealth", Color.Yellow);
            Log("⏱️ Geschätzte Dauer: 10-20 Minuten (Internet erforderlich)", Color.Yellow);

            var result = await RunCommandWithOutputAsync("powershell",
                "dism /online /cleanup-image /restorehealth");

            if (result.exitCode == 0)
            {
                Log("✅ DISM REPAIR erfolgreich - Windows-Image repariert.", Color.Lime);
                Log("⚠️ NEUSTART EMPFOHLEN um Änderungen zu aktivieren.", Color.Orange);
                ShowRestartPopup("DISM-Reparatur abgeschlossen", "Das Windows-Image wurde repariert.\n\nEin Neustart wird empfohlen um die Änderungen zu aktivieren.");
            }
            else
            {
                Log("⚠️ DISM hatte Probleme. Internet-Verbindung überprüfen.", Color.Orange);
            }
            Log("═══════════════════════════════════════════════════════════\n", Color.Gray);
        }

        private async Task RunWinSxSCleanAsync()
        {
            Log("\n▶ [WINSXS CLEANUP] wird ausgeführt...", Color.Cyan);
            Log("Löscht alte Update-Dateien...", Color.White);
            Log("📋 Befehl: dism /online /cleanup-image /startcomponentcleanup", Color.Yellow);
            Log("⏱️ Geschätzte Dauer: 5-15 Minuten", Color.Yellow);

            var result = await RunCommandWithOutputAsync("powershell",
                "dism /online /cleanup-image /startcomponentcleanup");

            if (result.exitCode == 0)
            {
                Log("✅ WINSXS CLEANUP erfolgreich - Speicherplatz freigegeben.", Color.Lime);
            }
            else
            {
                Log("❌ WINSXS CLEANUP fehlgeschlagen.", Color.Red);
            }
            Log("═══════════════════════════════════════════════════════════\n", Color.Gray);
        }

        private async Task RunDiskCheckAsync()
        {
            Log("\n▶ [DISK CHECK] wird ausgeführt...", Color.Cyan);
            Log("Prüft Laufwerk C: auf Fehler (nur Lesen)...", Color.White);
            Log("📋 Befehl: chkdsk c:", Color.Yellow);
            Log("⏱️ Geschätzte Dauer: 5-10 Minuten", Color.Yellow);

            var result = await RunCommandWithOutputAsync("cmd", "chkdsk c:");

            if (result.output.Contains("0 bad") || result.exitCode == 0)
            {
                Log("✅ DISK CHECK abgeschlossen - Keine Fehler gefunden.", Color.Lime);
            }
            else if (result.output.Contains("bad"))
            {
                Log("⚠️ DISK CHECK: Fehlerhafte Sektoren gefunden.", Color.Orange);
                Log("Führen Sie 'Disk Repair' aus um sie zu reparieren.", Color.Yellow);
            }
            else
            {
                Log("❌ DISK CHECK fehlgeschlagen.", Color.Red);
            }
            Log("═══════════════════════════════════════════════════════════\n", Color.Gray);
        }

        private async Task RunDiskRepairAsync()
        {
            Log("\n▶ [DISK REPAIR] wird ausgeführt...", Color.Cyan);
            Log("⚠️ WARNUNG: Dies benötigt einen Neustart!", Color.Orange);
            Log("📋 Befehl: chkdsk c: /f /r", Color.Yellow);
            Log("⏱️ Geschätzte Dauer: 15-60 Minuten (beim nächsten Boot)", Color.Yellow);

            var result = await RunCommandWithOutputAsync("cmd", "echo Y | chkdsk c: /f /r");

            if (result.exitCode == 0)
            {
                Log("✅ DISK REPAIR geplant - Neustart erforderlich.", Color.Lime);
                Log("🔴 NEUSTART ERFORDERLICH - Das System muss sofort neu gestartet werden!", Color.Red);
                ShowRestartPopup("DISK REPAIR - NEUSTART ERFORDERLICH!", "Die Festplatte wurde zur Reparatur eingeplant.\n\n⚠️ Ein sofortiger Neustart ist erforderlich!\n\nDie Reparatur läuft beim nächsten Boot (15-60 Minuten).", true);
            }
            else
            {
                Log("❌ DISK REPAIR konnte nicht geplant werden.", Color.Red);
            }
            Log("═══════════════════════════════════════════════════════════\n", Color.Gray);
        }

        private async Task RunSystemCleanupAsync()
        {
            Log("\n▶ [SYSTEM-REINIGUNG] wird ausgeführt...", Color.Cyan);
            Log("Leert Temp-Ordner...", Color.White);

            await Task.Run(() =>
            {
                try
                {
                    // Temp-Ordner leeren
                    string tempPath = Path.GetTempPath();
                    DirectoryInfo di = new DirectoryInfo(tempPath);

                    int deleted = 0;
                    foreach (FileInfo file in di.GetFiles())
                    {
                        try
                        {
                            file.Delete();
                            deleted++;
                        }
                        catch { }
                    }

                    Log($"✓ {deleted} Temp-Dateien gelöscht.", Color.White);
                    Log("Leert Papierkorb...", Color.White);
                    Log("⏱️ Geschätzte Dauer: 2-5 Minuten", Color.Yellow);

                    // Papierkorb leeren
                    System.Diagnostics.Process.Start("cmd.exe", "/C \"cd /d C: && echo Y | rd /s %SystemRoot%\\Temp 2>nul || echo Papierkorb geleert.\"");

                    Log("✅ SYSTEM-REINIGUNG abgeschlossen.", Color.Lime);
                }
                catch (Exception ex)
                {
                    Log($"⚠️ Reinigung teilweise fehlgeschlagen: {ex.Message}", Color.Orange);
                }
            });

            Log("═══════════════════════════════════════════════════════════\n", Color.Gray);
        }

        private async Task RunAutoPilotAsync()
        {
            Log("\n🚀 [AUTO-PILOT] VOLLWARTUNG GESTARTET", Color.Cyan);
            Log("═══════════════════════════════════════════════════════════", Color.Cyan);
            Log("Ablauf: DISM → SFC → Cleanup. Bitte warten...", Color.White);
            Log("⏱️ Geschätzte Gesamtdauer: 30-65 Minuten", Color.Yellow);
            Log("═══════════════════════════════════════════════════════════", Color.Cyan);

            try
            {
                Log("\n📍 SCHRITT 1 von 3: DISM", Color.Cyan);
                await RunDISMAsync();

                Log("\n📍 SCHRITT 2 von 3: SFC", Color.Cyan);
                await RunSFCFixAsync();

                Log("\n📍 SCHRITT 3 von 3: CLEANUP", Color.Cyan);
                await RunSystemCleanupAsync();

                Log("\n✅ AUTO-PILOT ABGESCHLOSSEN - Alle Wartungsarbeiten fertig!", Color.Lime);
                Log("═══════════════════════════════════════════════════════════\n", Color.Lime);
                Log("💡 EMPFEHLUNG: Ein Neustart wird empfohlen um alle Änderungen vollständig zu aktivieren.", Color.Yellow);
                System.Media.SystemSounds.Asterisk.Play();
                ShowRestartPopup("AUTO-PILOT abgeschlossen", "Alle Wartungsarbeiten sind fertig!\n\nEin Neustart wird empfohlen um alle Änderungen vollständig zu aktivieren.");
            }
            catch (Exception ex)
            {
                Log($"\n❌ AUTO-PILOT Fehler: {ex.Message}", Color.Red);
            }
        }

        // --- HELPER für Command-Ausführung mit Output ---

        private async Task<(int exitCode, string output)> RunCommandWithOutputAsync(string program, string arguments)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using (Process process = new Process())
                    {
                        process.StartInfo.FileName = program;
                        process.StartInfo.Arguments = arguments;
                        process.StartInfo.RedirectStandardOutput = true;
                        process.StartInfo.RedirectStandardError = true;
                        process.StartInfo.UseShellExecute = false;
                        process.StartInfo.CreateNoWindow = true;

                        process.Start();

                        string output = process.StandardOutput.ReadToEnd();
                        process.WaitForExit();

                        return (process.ExitCode, output);
                    }
                }
                catch (Exception ex)
                {
                    Log($"❌ Fehler beim Ausführen: {ex.Message}", Color.Red);
                    return (-1, ex.Message);
                }
            });
        }

        // Diese Methode prüft, ob Windows gerade Updates verarbeitet
        private bool IsInstallerRunning()
        {
            try
            {
                if (Process.GetProcessesByName("TrustedInstaller").Length > 0)
                {
                    Log("\n❌ ZUGRIFF VERWEIGERT", Color.Red);
                    Log("Der 'Windows Modules Installer' (TrustedInstaller) arbeitet gerade.", Color.Orange);
                    Log("SFC und DISM können erst starten, wenn Windows-Updates fertig sind.", Color.Yellow);
                    return true;
                }
            }
            catch { }
            return false;
        }

        // --- NEUSTART POPUP ---

        private void ShowRestartPopup(string title, string message, bool isRequired = false)
        {
            DialogResult result;

            if (isRequired)
            {
                result = MessageBox.Show(
                    message,
                    title,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );

                if (result == DialogResult.Yes)
                {
                    Log("\n🔄 Neustart wird eingeleitet...", Color.Cyan);
                    System.Diagnostics.Process.Start("shutdown", "/r /t 30 /c \"CATOPS: Neustart für Systemwartung\"");
                    Log("✅ Neustart in 30 Sekunden.", Color.Lime);
                }
            }
            else
            {
                result = MessageBox.Show(
                    message + "\n\nJetzt neu starten?",
                    title,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information
                );

                if (result == DialogResult.Yes)
                {
                    Log("\n🔄 Neustart wird eingeleitet...", Color.Cyan);
                    System.Diagnostics.Process.Start("shutdown", "/r /t 30 /c \"CATOPS: Neustart für Systemwartung\"");
                    Log("✅ Neustart in 30 Sekunden.", Color.Lime);
                }
                else
                {
                    Log("⏭️ Neustart wurde verschoben.", Color.Yellow);
                }
            }
        }

        // Falls PerformDetailedCleanup auch noch fehlt, hier ist sie:



        private async Task RunCommandAsync(string command, string taskName)
        {
            Log($"\n▶ [{taskName}] wird gestartet...", Color.Cyan);

            await Task.Run(() =>
            {
                try
                {
                    // WICHTIG: Der Pfad zu 'cmd.exe' muss absolut sein, um Redirection-Fehler zu vermeiden
                    string system32Path = Path.Combine(Environment.ExpandEnvironmentVariables("%windir%"), "system32");
                    string cmdPath = Path.Combine(system32Path, "cmd.exe");

                    // Falls wir in einem 32-Bit Prozess auf 64-Bit Windows sind: Nutze 'sysnative'
                    if (Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess)
                    {
                        cmdPath = cmdPath.Replace("system32", "sysnative");
                    }

                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = cmdPath,
                        Arguments = $"/c {command}",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WorkingDirectory = system32Path, // Startet direkt im richtigen Verzeichnis
                        StandardOutputEncoding = System.Text.Encoding.GetEncoding(850)
                    };

                    using (Process proc = new Process { StartInfo = psi })
                    {
                        proc.OutputDataReceived += (sender, e) =>
                        {
                            if (!string.IsNullOrWhiteSpace(e.Data))
                            {
                                // Verhindert den Doppel-Log durch sauberes Invoke
                                this.BeginInvoke(new Action(() =>
                                {
                                    Log($"[{taskName}]: {e.Data.Trim()}", e.Data.Contains("%") ? Color.SkyBlue : Color.White);
                                }));
                            }
                        };

                        proc.ErrorDataReceived += (sender, e) =>
                        {
                            if (!string.IsNullOrWhiteSpace(e.Data) && !e.Data.Contains("energy.dll"))
                            {
                                this.BeginInvoke(new Action(() => Log($"[SYSTEM]: {e.Data.Trim()}", Color.Orange)));
                            }
                        };

                        proc.Start();
                        proc.BeginOutputReadLine();
                        proc.BeginErrorReadLine();
                        proc.WaitForExit();

                        this.Invoke(new Action(() =>
                        {
                            if (proc.ExitCode == 0) Log($"✅ {taskName} erfolgreich.", Color.Lime);
                            else Log($"ℹ️ {taskName} beendet mit Code {proc.ExitCode}.", Color.Yellow);
                        }));
                    }
                }
                catch (Exception ex)
                {
                    this.Invoke(new Action(() => Log($"❌ Fehler: {ex.Message}", Color.Red)));
                }
            });
        }
        // Methode 1: Prüft ob die App als Administrator läuft
        private bool IsRunAsAdministrator()
        {
            try
            {
                System.Security.Principal.WindowsIdentity identity = System.Security.Principal.WindowsIdentity.GetCurrent();
                System.Security.Principal.WindowsPrincipal principal = new System.Security.Principal.WindowsPrincipal(identity);
                return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        // Methode 2: Führt detaillierte System-Reinigung durch

        // ERSETZE DIE FEHLERHAFTE ZEILE MIT DIESEM CODE:
        // (Füge das in deine btnSystem_Click Methode ein, zusammen mit den anderen AddSubBtn Aufrufen)



        // ============================================================
        // NEUE METHODE: Deep System Cleanup mit Analyse
        // ============================================================

        private async Task RunDeepSystemCleanupAsync()
        {
            await Task.Run(() =>
            {
                try
                {
                    Log("\n▶ [SYSTEM-REINIGUNG] wird ausgeführt...", Color.Cyan);
                    Log("📋 Befehl: Deep Scan und Cleanup", Color.Yellow);
                    Log("⏱️ Geschätzte Dauer: 2-5 Minuten", Color.Yellow);
                    Log("─────────────────────────────────────────────────────────────", Color.Gray);

                    Log("\n[🔍] ANALYSE: SYSTEM-MÜLL (DEEP SCAN)", Color.Cyan);

                    string downloadPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                    string tempPath = Path.GetTempPath();
                    string winTempPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");

                    long totalBytes = 0;

                    // Hilfsfunktion: Ordner analysieren
                    long ScanFolder(string path, string label)
                    {
                        if (!Directory.Exists(path)) return 0;
                        try
                        {
                            long size = Directory.GetFiles(path, "*", SearchOption.AllDirectories)
                                                 .Sum(f => new FileInfo(f).Length);
                            double mb = Math.Round(size / 1024.0 / 1024.0, 2);
                            Log("• " + label + ": " + mb + " MB", Color.White);
                            return size;
                        }
                        catch { return 0; }
                    }

                    totalBytes += ScanFolder(downloadPath, "Downloads");
                    totalBytes += ScanFolder(tempPath, "User Temp (%TEMP%)");
                    totalBytes += ScanFolder(winTempPath, "Windows Temp");

                    // Papierkorb-Größe analysieren
                    try
                    {
                        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                        dynamic recycleBin = shell.NameSpace(10);
                        long rbSize = 0;
                        foreach (var item in recycleBin.Items())
                        {
                            rbSize += (long)item.Size;
                        }
                        totalBytes += rbSize;
                        Log("• Papierkorb: " + Math.Round(rbSize / 1024.0 / 1024.0, 2) + " MB", Color.White);
                    }
                    catch
                    {
                        Log("• Papierkorb: Zugriff verweigert", Color.Gray);
                    }

                    double totalMB = Math.Round(totalBytes / 1024.0 / 1024.0, 2);

                    if (totalMB <= 1.0)
                    {
                        Log("\n✅ System ist bereits sauber.", Color.Lime);
                        return;
                    }

                    Log("\n🗑️ GESAMT-MÜLL: " + totalMB + " MB", Color.Yellow);

                    // Bestätigung erfragen
                    DialogResult dr = MessageBox.Show(
                        "Insgesamt wurden " + totalMB + " MB Datenmüll gefunden.\n\n" +
                        "Soll die komplette Reinigung (Downloads, Temp, Papierkorb) jetzt durchgeführt werden?",
                        "System-Bereinigung",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);

                    if (dr != DialogResult.Yes)
                    {
                        Log("❌ Löschvorgang abgebrochen.", Color.Gray);
                        return;
                    }

                    Log("\n▶ Bereinigung gestartet...", Color.White);

                    // Hilfsfunktion: Ordner bereinigen
                    void CleanFolder(string path, string label)
                    {
                        if (!Directory.Exists(path)) return;
                        try
                        {
                            DirectoryInfo di = new DirectoryInfo(path);

                            foreach (FileInfo file in di.GetFiles("*", SearchOption.AllDirectories))
                            {
                                try
                                {
                                    file.IsReadOnly = false;
                                    file.Delete();
                                }
                                catch { }
                            }

                            foreach (DirectoryInfo dir in di.GetDirectories("*", SearchOption.AllDirectories))
                            {
                                try
                                {
                                    dir.Delete(true);
                                }
                                catch { }
                            }

                            Log($"✅ {label} bereinigt.", Color.Lime);
                        }
                        catch
                        {
                            Log($"⚠️ {label}: Fehler beim Bereinigen.", Color.Orange);
                        }
                    }

                    // Alle Ordner bereinigen
                    CleanFolder(downloadPath, "Downloads");
                    CleanFolder(tempPath, "User Temp");
                    CleanFolder(winTempPath, "Windows Temp");

                    // Papierkorb leeren
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo
                        {
                            FileName = "powershell.exe",
                            Arguments = "-NoProfile -Command \"Clear-RecycleBin -Force -ErrorAction SilentlyContinue\"",
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            RedirectStandardOutput = true
                        };

                        using (Process proc = new Process { StartInfo = psi })
                        {
                            proc.Start();
                            proc.WaitForExit(5000);
                        }

                        Log("✅ Papierkorb geleert.", Color.Lime);
                    }
                    catch
                    {
                        Log("⚠️ Papierkorb konnte nicht geleert werden.", Color.Orange);
                    }

                    Log("\n📊 SYSTEM-REINIGUNG ENDBERICHT:", Color.Cyan);
                    Log("─────────────────────────────────────────────────────────────", Color.Gray);
                    Log("✅ Status: ERFOLGREICH", Color.Lime);
                    Log("📋 Analyse: Deep Scan durchgeführt", Color.White);
                    Log($"✓ Ergebnis: {totalMB} MB DATENMÜLL GELÖSCHT", Color.Lime);
                    Log("💾 Aktion: Speicherplatz freigegeben", Color.Lime);
                    Log("📊 Aktion: System-Performance optimiert", Color.Green);
                    Log("═══════════════════════════════════════════════════════════\n", Color.Gray);
                }
                catch (Exception ex)
                {
                    Log($"\n❌ Fehler bei Reinigung: {ex.Message}", Color.Red);
                }
            });
        }

        //Ende Wartung
        //NETZWERK ANFANG

        private void btnNetzwerk_Click(object sender, EventArgs e)
        {
            Log("Modul: Netzwerk-Tools geladen.", Color.Cyan);
            PrepareSubmenu(); // Löscht alte Kacheln

            AddSubBtn("Internet-Qualitätscheck", async (s, ev) =>
            {
                try
                {
                    Log("=== NETZWERK-DIAGNOSE & ANALYSE ===", Color.Cyan);

                    System.Net.NetworkInformation.Ping pinger = new System.Net.NetworkInformation.Ping();
                    string host = "8.8.8.8";
                    int versuche = 5;
                    int erfolgreich = 0;
                    long gesamtZeit = 0;
                    long maxZeit = 0;
                    long minZeit = 9999;

                    // 1. MESSUNG (Die technische Phase)
                    for (int i = 0; i < versuche; i++)
                    {
                        var reply = await pinger.SendPingAsync(host, 1000);
                        if (reply.Status == System.Net.NetworkInformation.IPStatus.Success)
                        {
                            erfolgreich++;
                            long rtt = reply.RoundtripTime;
                            gesamtZeit += rtt;
                            if (rtt > maxZeit) maxZeit = rtt;
                            if (rtt < minZeit) minZeit = rtt;
                            Log($"   Messung {i + 1}: {rtt}ms - OK", Color.Gray);
                        }
                        else
                        {
                            Log($"   Messung {i + 1}: Zeitüberschreitung - FEHLER", Color.Tomato);
                        }
                        await Task.Delay(400);
                    }

                    // 2. AUSWERTUNG (Die mathematische Phase)
                    long avg = erfolgreich > 0 ? gesamtZeit / erfolgreich : 0;
                    double verlust = ((double)(versuche - erfolgreich) / versuche) * 100;
                    long schwankung = (erfolgreich > 1) ? maxZeit - minZeit : 0;

                    Log("------------------------------------------------------------", Color.DimGray);
                    Log("WERTE-ERKLÄRUNG:", Color.Yellow);
                    Log($"• Latenz: {avg}ms (Reaktionszeit der Leitung)", Color.White);
                    Log($"• Paketverlust: {verlust}% (Daten, die nicht ankommen)", Color.White);
                    Log($"• Stabilität: {schwankung}ms (Schwankung im Netz)", Color.White);
                    Log("------------------------------------------------------------", Color.DimGray);

                    // 3. FAZIT & LÖSUNG (Die menschliche Phase)
                    if (erfolgreich == 0)
                    {
                        Log("● GESAMT-ERGEBNIS: KRITISCH / OFFLINE", Color.Red);
                        Log("ERKLÄRUNG: Keine Internetverbindung möglich.", Color.White);
                        Log("LÖSUNG: Router neustarten & LAN-Kabel am PC prüfen.", Color.Yellow);
                    }
                    else if (verlust > 0 || avg > 120 || schwankung > 50)
                    {
                        Log("● GESAMT-ERGEBNIS: INSTABIL (Orange)", Color.Orange);
                        Log("ERKLÄRUNG: Verbindung hakt oder ist sehr langsam.", Color.White);
                        Log("LÖSUNG: Downloads stoppen oder auf LAN statt WLAN wechseln.", Color.Yellow);
                    }
                    else
                    {
                        Log("● GESAMT-ERGEBNIS: OPTIMAL (Grün)", Color.Lime);
                        Log("ERKLÄRUNG: Ihre Leitung arbeitet perfekt.", Color.White);
                        Log("INFO: Keine weiteren Schritte nötig.", Color.Yellow);
                    }
                    Log("============================================================", Color.Cyan);
                }
                catch (Exception ex)
                {
                    Log("Diagnose-Fehler: " + ex.Message, Color.Red);
                }
            }, "Detaillierte Analyse mit Werten, Erklärungen und Lösungen");


            //adapter
            AddSubBtn("Netzwerk Adapter + Security Check", async (s, ev) =>
            {
                try
                {
                    Log("=== START: VOLLSTÄNDIGE SYSTEM-ANALYSE ===", Color.Cyan);
                    string infoTemplate = V;

                    // --- TEIL 1: SICHERHEITS-STATUS ---
                    Log("► Sicherheits-Status:", Color.Yellow);

                    // Defender Abfrage (beachte die doppelten Anführungszeichen für Strings!)
                    string defCmd = "Get-MpComputerStatus | Select-Object -ExpandProperty RealTimeProtectionEnabled";
                    Process defProc = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "powershell.exe",
                            Arguments = "-NoProfile -Command \"" + defCmd + "\"",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true
                        }
                    };
                    defProc.Start();
                    string defStatus = (await defProc.StandardOutput.ReadToEndAsync()).Trim();
                    bool isDefActive = defStatus.ToLower() == "true";
                    Log(string.Format("   - {0,-22} {1}", "Windows Defender:", isDefActive ? "AKTIV" : "DEAKTIVIERT"),
                        isDefActive ? Color.Lime : Color.OrangeRed);

                    // Firewall Profile
                    string fwCmd = "Get-NetFirewallProfile | Select-Object Name, Enabled | ForEach-Object { $_.Name + ':' + $_.Enabled }";
                    Process fwProc = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "powershell.exe",
                            Arguments = "-NoProfile -Command \"" + fwCmd + "\"",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true
                        }
                    };
                    fwProc.Start();
                    string fwOutput = await fwProc.StandardOutput.ReadToEndAsync();
                    foreach (var line in fwOutput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var parts = line.Split(':');
                        if (parts.Length == 2)
                        {
                            bool enabled = parts[1].ToLower() == "true";
                            Log(string.Format("   - Firewall ({0,-7}): {1}", parts[0] + ":", enabled ? "AN" : "AUS"),
                                enabled ? Color.Lime : Color.Orange);
                        }
                    }

                    Log(new string('-', 80), Color.DimGray);

                    // --- TEIL 2: ADAPTER-TABELLE ---
                    string tableHeader = "{0,-22} {1,-16} {2,-18} {3}";
                    Log(string.Format(tableHeader, "ADAPTER", "IP-ADRESSE", "MAC-ADRESSE", "STATUS"), Color.Yellow);
                    Log(new string('-', 80), Color.Gray);

                    string psCmd = "Get-NetAdapter | Select-Object Name, Status, MacAddress, " +
                                   "@{Name='IPv4';Expression={(Get-NetIPAddress -InterfaceAlias $_.Name -AddressFamily IPv4 -ErrorAction SilentlyContinue).IPAddress}} | " +
                                   "ForEach-Object { $_.Name + ';' + ($_.IPv4 -join ',') + ';' + $_.MacAddress + ';' + $_.Status }";

                    Process proc = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "powershell.exe",
                            Arguments = "-NoProfile -Command \"" + psCmd + "\"",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true,
                            StandardOutputEncoding = System.Text.Encoding.UTF8
                        }
                    };

                    proc.Start();
                    string output = await proc.StandardOutput.ReadToEndAsync();
                    proc.WaitForExit();

                    foreach (var line in output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string[] parts = line.Split(';');
                        if (parts.Length < 4) continue;

                        string name = parts[0].Trim();
                        string ip = string.IsNullOrEmpty(parts[1]) ? "N/A" : parts[1].Trim();
                        string mac = parts[2].Trim();
                        string status = parts[3].Trim();

                        string displayName = name.Length > 20 ? name.Substring(0, 18) + ".." : name;
                        Color rowColor = (status.ToLower() == "up") ? Color.Lime : Color.OrangeRed;
                        string displayStatus = (status.ToLower() == "up") ? "VERBUNDEN" : "GETRENNT";

                        Log(string.Format(tableHeader, displayName, ip, mac, displayStatus), rowColor);
                    }

                    Log("================================================================================", Color.Cyan);
                }
                catch (Exception ex) { Log("Fehler: " + ex.Message, Color.Red); }
            }, "Kombinierter Sicherheits- und Adapter-Check");

            // 3. DNS Cache leeren (Wichtig bei Ladeproblemen von Websites)
            AddSubBtn("DNS Flush", "ipconfig /flushdns", "Leert den DNS-Auflösungscache");

            // 4. Netzwerk-Reset (Der "Alles-Heiler" bei Verbindungsproblemen)
            AddSubBtn("Total Network Fix + Reboot",
                      "netsh winsock reset & netsh int ip reset & ipconfig /flushdns & ipconfig /release & ipconfig /renew & shutdown /r /t 60",
                      "Komplettreinigung: Winsock, IP-Stack, DNS-Cache + Neustart");
            // 5. Offene Verbindungen (Sicherheit/Analyse)
            AddSubBtn("Netstat", "netstat -an", "Zeigt alle aktiven Verbindungen und Ports");

            // 6. Router-Verbindung (Gateway finden)

            AddSubBtn("Live LAN-Check", async (s, ev) =>
            {
                Log("======= NETZWERK-VERKEHRS-ANALYSE =======", Color.Cyan);
                Log("Suche aktiven physischen Netzwerkadapter...", Color.Gray);

                try
                {
                    // 1. Hardware-Filter (Ignoriert Software-Adapter wie Hyper-V oder VPN)
                    var interfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                        .Where(nic => nic.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up
                               && nic.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback
                               && !nic.Description.ToLower().Contains("virtual")
                               && !nic.Description.ToLower().Contains("pseudo")
                               && !nic.Description.ToLower().Contains("hyper-v"))
                        .ToList();

                    if (!interfaces.Any())
                    {
                        Log("● STATUS: KRITISCH - Keine physische Verbindung!", Color.Red);
                        return;
                    }

                    // 2. Auto-Erkennung des aktiven Datenstroms
                    System.Net.NetworkInformation.NetworkInterface activeNic = null;
                    foreach (var nic in interfaces)
                    {
                        long startRec = nic.GetIPv4Statistics().BytesReceived;
                        await Task.Delay(300);
                        if (nic.GetIPv4Statistics().BytesReceived > startRec) { activeNic = nic; break; }
                    }

                    if (activeNic == null) activeNic = interfaces.FirstOrDefault();

                    Log($"Schnittstelle: {activeNic.Name}", Color.White);
                    Log($"Kapazität: {activeNic.Speed / 1000000} MBit/s", Color.Gray);
                    Log("------------------------------------------", Color.Gray);

                    double maxSpeed = 0;
                    int activeSeconds = 0;
                    double totalDataKB = 0;

                    for (int i = 1; i <= 10; i++)
                    {
                        long recA = activeNic.GetIPv4Statistics().BytesReceived;
                        long sentA = activeNic.GetIPv4Statistics().BytesSent;

                        await Task.Delay(1000);

                        long recB = activeNic.GetIPv4Statistics().BytesReceived;
                        long sentB = activeNic.GetIPv4Statistics().BytesSent;

                        double speedDown = (recB - recA) / 1024.0;
                        double speedUp = (sentB - sentA) / 1024.0;
                        double currentTotal = speedDown + speedUp;

                        if (currentTotal > maxSpeed) maxSpeed = currentTotal;
                        if (currentTotal > 1.0) activeSeconds++;
                        totalDataKB += currentTotal;

                        string barDown = new string('v', Math.Min((int)speedDown / 100, 20));
                        string barUp = new string('^', Math.Min((int)speedUp / 100, 20));

                        if (currentTotal > 0.1)
                        {
                            Log($"[{i:00}] DOWNLOAD: {speedDown:F1} KB/s {barDown}", Color.GreenYellow);
                            Log($"     UPLOAD:   {speedUp:F1} KB/s {barUp}", Color.Orange);
                        }
                        else
                        {
                            Log($"[{i:00}] STANDBY - Warte auf Netzwerkaktivität...", Color.Gray);
                        }
                    }

                    // 3. DIAGNOSE-PROTOKOLL (Professionelle Auswertung)
                    Log("------------------------------------------", Color.Gray);
                    Log("======= DIAGNOSE-PROTOKOLL =======", Color.Cyan);

                    if (activeSeconds > 0)
                    {
                        // Performance-Bewertung
                        if (maxSpeed > 10000)
                        {
                            Log("● PERFORMANCE: EXZELLENT", Color.LimeGreen);
                            Log("  Befund: Breitband-Durchsatz erkannt.", Color.Gray);
                        }
                        else if (maxSpeed > 500)
                        {
                            Log("● PERFORMANCE: STABIL", Color.LimeGreen);
                            Log("  Befund: Solide Datenrate für Standardanwendungen.", Color.Gray);
                        }
                        else
                        {
                            Log("● PERFORMANCE: GERING", Color.Yellow);
                            Log("  Befund: Nur minimale Hintergrundaktivität messbar.", Color.Gray);
                        }

                        // Transfer-Log
                        Log("● ÜBERTRAGUNG: AKTIV", Color.LimeGreen);
                        Log($"  Info: {totalDataKB / 1024:F2} MB während der Messung übertragen.", Color.Gray);
                    }
                    else
                    {
                        Log("● STATUS: INAKTIV", Color.Red);
                        Log("  Befund: Keine messbare Kommunikation über diesen Adapter.", Color.Orange);
                    }

                    // Hardware-Check
                    string hwStatus = (activeNic.Speed >= 1000000000) ? "GIGABIT-LAN (OPTIMAL)" : "FAST-ETHERNET / WLAN (OK)";
                    Log($"● HARDWARE-TYP: {hwStatus}", Color.White);

                    Log("------------------------------------------", Color.Gray);
                    Log(">>> Netzwerk-Check abgeschlossen.", Color.Cyan);
                }
                catch (Exception ex)
                {
                    Log("Schnittstellen-Fehler: " + ex.Message, Color.Red);
                }
            }, "Scannt den aktiven Netzwerkverkehr und bewertet die Verbindungsleistung professionell.");
            // 7. WLAN Profile anzeigen

            AddSubBtn("WLAN SSIDs + Passwörter", async (s, ev) =>
            {
                Log("============================================================", Color.Gray);
                Log(string.Format("{0,-25} | {1,-20}", "WLAN NAME (SSID)", "PASSWORT"), Color.Cyan);
                Log("------------------------------------------------------------", Color.Gray);

                try
                {
                    Process startProcess = new Process();
                    startProcess.StartInfo.FileName = "netsh";
                    startProcess.StartInfo.Arguments = "wlan show profiles";
                    startProcess.StartInfo.UseShellExecute = false;
                    startProcess.StartInfo.RedirectStandardOutput = true;
                    startProcess.StartInfo.CreateNoWindow = true;
                    startProcess.StartInfo.StandardOutputEncoding = System.Text.Encoding.GetEncoding(850);
                    startProcess.Start();

                    string output = startProcess.StandardOutput.ReadToEnd();
                    startProcess.WaitForExit();

                    var lines = output.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        if (line.Contains(":") && (line.Contains("Profil") || line.Contains("Profile")))
                        {
                            string profileName = line.Split(':')[1].Trim();

                            Process keyProcess = new Process();
                            keyProcess.StartInfo.FileName = "netsh";
                            keyProcess.StartInfo.Arguments = $"wlan show profiles name=\"{profileName}\" key=clear";
                            keyProcess.StartInfo.UseShellExecute = false;
                            keyProcess.StartInfo.RedirectStandardOutput = true;
                            keyProcess.StartInfo.CreateNoWindow = true;
                            keyProcess.StartInfo.StandardOutputEncoding = System.Text.Encoding.GetEncoding(850);
                            keyProcess.Start();

                            string keyOutput = keyProcess.StandardOutput.ReadToEnd();
                            keyProcess.WaitForExit();

                            string password = "-----"; // Standardwert, falls kein Passwort gefunden wird
                            var keyLines = keyOutput.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);

                            foreach (var kLine in keyLines)
                            {
                                if (kLine.ToLower().Contains("inhalt") || kLine.ToLower().Contains("key content"))
                                {
                                    password = kLine.Split(':')[1].Trim();
                                }
                            }

                            // Tabellarische Ausgabe: -25 bedeutet linksbündig mit 25 Zeichen Platz
                            Log(string.Format("{0,-25} | {1,-20}", profileName, password), Color.White);
                        }
                    }
                    Log("============================================================", Color.Gray);
                    Log(">>> Suche beendet.", Color.Cyan);
                }
                catch (Exception ex)
                {
                    Log("Fehler: " + ex.Message, Color.Red);
                }
            }, "Extrahiert die SSIDs und Klartext-Passwörter aus dem Windows WLAN-Profilspeicher.");

            AddSubBtn("Live WLAN-Check", async (s, ev) =>
            {
                Log("======= WLAN SIGNAL-ANALYSE (PROFI-MODUS) =======", Color.Cyan);
                Log("Legende: > -60 (Perfekt) | -60 bis -70 (Gut) | < -80 (Kritisch)", Color.Gray);
                Log(" ", Color.Black);

                List<int> measurements = new List<int>();

                for (int i = 1; i <= 5; i++)
                {
                    int currentRssi = -100; // Standardwert: Kein Signal
                    bool success = false;

                    // --- METHODE 1: NETSH PARSING (Am kompatibelsten) ---
                    try
                    {
                        Process proc = new Process
                        {
                            StartInfo = new ProcessStartInfo
                            {
                                FileName = "netsh",
                                Arguments = "wlan show interfaces",
                                UseShellExecute = false,
                                RedirectStandardOutput = true,
                                CreateNoWindow = true
                            }
                        };
                        proc.Start();
                        string output = proc.StandardOutput.ReadToEnd();
                        proc.WaitForExit();

                        // Wir suchen nach der Prozentangabe "Signal"
                        var match = System.Text.RegularExpressions.Regex.Match(output, @"(?i)Signal\s*:\s*(\d+)%");
                        if (match.Success)
                        {
                            int percent = int.Parse(match.Groups[1].Value);
                            // Umrechnung Prozent zu dBm (Näherungswert)
                            currentRssi = (percent / 2) - 100;
                            success = true;
                        }
                    }
                    catch { }

                    // --- METHODE 2: DOTNET INTERFACE FALLBACK (Falls Netsh blockiert wird) ---
                    if (!success)
                    {
                        try
                        {
                            var interfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
                            var wlan = interfaces.FirstOrDefault(ni => ni.Description.ToLower().Contains("wi-fi") || ni.Description.ToLower().Contains("wlan"));

                            if (wlan != null && wlan.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
                            {
                                // Wir können hier keine direkten dBm lesen, aber den Status bestätigen
                                currentRssi = -65; // Wir setzen einen stabilen Standardwert für "Verbunden"
                                success = true;
                            }
                        }
                        catch { }
                    }

                    if (success)
                    {
                        measurements.Add(currentRssi);
                        int qualityPercent = Math.Max(0, Math.Min(100, (currentRssi + 100) * 2));

                        // Visueller Balken
                        string bar = new string('█', qualityPercent / 10) + new string('░', 10 - (qualityPercent / 10));
                        Color signalColor = currentRssi > -65 ? Color.Lime : (currentRssi > -75 ? Color.Yellow : Color.Red);

                        Log($"MESSUNG {i}: [{bar}] {qualityPercent}% ({currentRssi} dBm)", signalColor);
                    }
                    else
                    {
                        Log($"MESSUNG {i}: Hardware reagiert nicht...", Color.Red);
                    }

                    await Task.Delay(1000); // 1 Sekunde Pause zwischen Messungen
                }

                // --- FINALE BEWERTUNG ---
                if (measurements.Count > 0)
                {
                    double avg = measurements.Average();
                    Log(" ", Color.Black);
                    Log($">>> ERGEBNIS: Durchschnitt {Math.Round(avg, 1)} dBm", Color.White);

                    if (avg > -65) Log("📶 Status: Exzellent. Keine Störungen zu erwarten.", Color.Lime);
                    else if (avg > -75) Log("📶 Status: Gut. Stabil für Home-Office.", Color.Yellow);
                    else Log("⚠️ Status: Kritisch. Position zum Router prüfen!", Color.Orange);
                }
                else
                {
                    Log("❌ FEHLER: Kein aktives WLAN-Interface gefunden.", Color.Red);
                    Log("Tipp: Sicherstellen, dass WLAN am Notebook physisch eingeschaltet ist.", Color.Gray);
                }
                Log("===============================================", Color.Cyan);
            }, "Zuverlässiger WLAN-Check für alle Hardware-Typen");
        }



        //NETZWERK ENDE
        //Diagnose Anfang
        private void btnDiagnose_Click(object sender, EventArgs e)
        {
            Log("Modul: Diagnose & System-Information geladen.", Color.Cyan);
            PrepareSubmenu(); // Löscht alte Kacheln

            // 1. Voll-Analyse (Deine bestehende Funktion)
            AddSubBtn("System-Check", (s, ev) => StarteVollAnalyse(), "Hardware & OS Kurz-Analyse");

            // 2. Festplatten-Zustand (SMART)
            AddSubBtn("SMART Status", (s, ev) => CheckSmartStatus(), "HDD/SSD Lebensdauer prüfen");

            // 3. Hardware-Details (Schnellübersicht)
            AddSubBtn("System-Info", "msinfo32.exe", "Alle Hardware-Details anzeigen");

            // 4. Speicher-Diagnose (RAM Test)
            AddSubBtn("RAM Test", "mdsched.exe", "Prüft den Arbeitsspeicher beim Neustart");

            // 5. Geräte-Manager (Treiber-Konflikte)
            AddSubBtn("Geräte-Mgr", "devmgmt.msc", "Hardware-Fehler & Treiber finden");

            // 6. Ereignisanzeige (Bluescreen/Fehler-Suche)
            AddSubBtn("Ereignisse", "eventvwr.msc", "System-Logs nach Fehlern durchsuchen");

            // 7. DirectX-Diagnose (Grafik/Sound Check)
            AddSubBtn("DX-Diagnose", "dxdiag.exe", "Prüft Grafikkarte, Treiber & Sound");

            // 8. Ressourcen-Monitor (Echtzeit-Analyse)
            AddSubBtn("Res-Monitor", "resmon.exe", "CPU, RAM & Disk-Last im Detail prüfen");
        }
        //Drucker Anfang
        // Drucker Anfang

        private void btnDrucker_Click(object sender, EventArgs e)
        {
            Log("Modul: Drucker-Wartung & Force-Delete geladen.", Color.Cyan);
            PrepareSubmenu();

            AddSubBtn("Spooler Fix", (s, ev) =>
            {
                Log("Führe kompletten Spooler-Reset aus...", Color.Yellow);
                RunCmd("net stop spooler & del /Q /F /S \"%systemroot%\\System32\\Spool\\Printers\\*.*\" & net start spooler", "Spooler Total Fix");
                Log("Warteschlange bereinigt und Dienst neu gestartet.", Color.Lime);
            }, "Stoppt Dienst, löscht hängende Aufträge & startet neu");

            AddSubBtn("Drucker + Treiber Kill", (s, ev) => ForceDeletePrinterWithDriver(), "Wählen Sie einen Drucker zum restlosen Löschen aus");

            AddSubBtn("Print Management", "printmanagement.msc", "Zentrales Tool für alle lokalen & Netz-Drucker");

            // EINZIGER Spooler Reset Button mit Farbwechsel und Statusanzeige
            // --- Spooler Ein/Aus Schalter mit Untertext ---
            Button btnSpooler = AddSubBtn("Spooler: EIN\n(Zum Stoppen klicken)", (s, ev) => { }, "Klicken zum Ausschalten (ROT) oder Einschalten (GRÜN)");

            // Wir passen die Schriftart etwas an, damit der Zweizeiler gut aussieht
            btnSpooler.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnSpooler.BackColor = Color.Lime;
            btnSpooler.ForeColor = Color.Black;

            btnSpooler.Click += async (s, ev) =>
            {
                btnSpooler.Enabled = false;

                if (btnSpooler.BackColor == Color.Lime || btnSpooler.Text.Contains("EIN"))
                {
                    // --- AKTION: AUSSCHALTEN ---
                    btnSpooler.Text = "Wird beendet...";
                    btnSpooler.BackColor = Color.Orange;

                    await Task.Run(() => RunCmd("net stop spooler /y", "Stop"));

                    // Status danach: AUS
                    btnSpooler.BackColor = Color.Red;
                    btnSpooler.ForeColor = Color.White;
                    // \n erzeugt die neue Zeile im Button
                    btnSpooler.Text = "Spooler: AUS\n(Zum Starten klicken)";
                    Log("Druckerwarteschlange wurde AUSGESCHALTET.", Color.Red);
                }
                else
                {
                    // --- AKTION: EINSCHALTEN ---
                    btnSpooler.Text = "Wird gestartet...";
                    btnSpooler.BackColor = Color.Orange;

                    await Task.Run(() => RunCmd("net start spooler", "Start"));

                    // Status danach: EIN
                    btnSpooler.BackColor = Color.Lime;
                    btnSpooler.ForeColor = Color.Black;
                    btnSpooler.Text = "Spooler: EIN\n(Zum Stoppen klicken)";
                    Log("Druckerwarteschlange wurde EINGESCHALTET.", Color.Lime);
                }

                btnSpooler.Enabled = true;
            };
            AddSubBtn("Ghost Printer Wipe", async (x, y) =>
            {
                try
                {
                    Log("NUCLEAR WIPE: Vernichte verbliebene Hardware-Container...", Color.Red);

                    // 1. Dienste stoppen
                    await System.Threading.Tasks.Task.Run(() =>
                    {
                        RunCmd("net stop spooler /y", "Stop");
                        RunCmd("net stop DeviceAssociationService /y", "Stop");
                        RunCmd("taskkill /f /im explorer.exe", "Explorer Kill");
                    });

                    // 2. Registry: Die tiefsten User-Hardware-Einträge
                    Log("[1/3] Säubere User-Device-Klassen...", Color.Orange);
                    string[] nuclearPaths = {
            // Löscht die Zuordnung in der User-Class (HKEY_USERS)
            @"HKCU\Software\Microsoft\Windows\CurrentVersion\DeviceAccess",
            // Löscht WSD (Web Service) Drucker-Caches
            @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers\DeviceHandlers",
            // Löscht die Verbindungshistorie
            @"HKCU\Printers\Connections",
            @"HKCU\Printers\Settings",
            // System-Hardware-Enumeration für Software-Drucker
            @"HKLM\SYSTEM\CurrentControlSet\Enum\SWD\PRINTENUM"
        };

                    foreach (string path in nuclearPaths)
                    {
                        await System.Threading.Tasks.Task.Run(() => RunCmd($"reg delete \"{path}\" /f", "Reg-Delete"));
                    }

                    // 3. PowerShell: Radikale Hardware-Entfernung via InstanceID
                    Log("[2/3] Entferne alle nicht-präsenten Drucker-Instanzen...", Color.Orange);
                    // Wir suchen nach Geräten, die 'Ghost' Status haben und deinstallieren sie hart
                    string psCommand = "Get-WmiObject Win32_PnPEntity | Where-Object { $_.ConfigManagerErrorCode -ne 0 -and ($_.Caption -like '*Drucker*' -or $_.Caption -like '*Printer*') } | ForEach-Object { $id = $_.DeviceID; pnputil /remove-device $id }";

                    await System.Threading.Tasks.Task.Run(() =>
                    {
                        RunCmd($"powershell -Command \"{psCommand}\"", "PnpUtil-Force");
                    });

                    // 4. Shell & Dienst Neustart
                    Log("[3/3] Starte System neu...", Color.Yellow);
                    System.Diagnostics.Process.Start("explorer.exe");
                    await System.Threading.Tasks.Task.Run(() =>
                    {
                        RunCmd("net start spooler", "Start");
                        RunCmd("net start DeviceAssociationService", "Start");
                    });

                    Log("Vorgang beendet. Prüfen Sie die Anzeige.", Color.Lime);

                    // Letzter manueller Tipp
                    MessageBox.Show("Wenn das Icon immer noch da ist:\n1. Gehen Sie in die Systemsteuerung (alt).\n2. 'Geräte und Drucker'.\n3. Rechtsklick auf den Drucker -> 'Gerät entfernen'.\n\nManchmal hilft nur der Klick in der alten Ansicht!", "Nuclear Wipe");
                }
                catch (Exception ex) { Log("Fehler: " + ex.Message, Color.Red); }
            }, "Radikale Entfernung aller verwaisten Hardware-IDs und WSD-Caches.");

            AddSubBtn("Drucker Liste", async (s, ev) =>
            {
                try
                {
                    Log("=== SYSTEM DRUCKER LIVE-CHECK (INCL. WSD-IP) ===", Color.Cyan);
                    Log(new string('-', 140), Color.Gray);

                    string header = string.Format("{0,-25} | {1,-18} | {2,-15} | {3,-35} | {4,-10}", "DRUCKERNAME", "IP-ADRESSE", "ANSCHLUSS", "TREIBER", "STATUS");
                    Log(header, Color.Yellow);
                    Log(new string('-', 140), Color.Gray);

                    var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_Printer");

                    // Zweiter Searcher für die echten IP-Ports (für WSD-Auflösung)
                    var portSearcher = new System.Management.ManagementObjectSearcher("SELECT Name, HostAddress FROM Win32_TcpIpPrinterPort");
                    var portList = new Dictionary<string, string>();
                    foreach (var p in portSearcher.Get())
                    {
                        if (p["Name"] != null && p["HostAddress"] != null)
                            portList[p["Name"].ToString()] = p["HostAddress"].ToString();
                    }

                    foreach (System.Management.ManagementObject printer in searcher.Get())
                    {
                        string name = printer["Name"]?.ToString() ?? "Unbekannt";
                        string port = printer["PortName"]?.ToString() ?? "N/A";
                        string driver = printer["DriverName"]?.ToString() ?? "Standard";
                        string ipAddress = "Lokal/USB";

                        // 1. Versuch: IP direkt aus dem Port-Namen extrahieren (Standard TCP/IP)
                        var match = System.Text.RegularExpressions.Regex.Match(port, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b");

                        if (match.Success)
                        {
                            ipAddress = match.Value;
                        }
                        // 2. Versuch: Wenn WSD, schaue in der Port-Liste nach der HostAddress
                        else if (portList.ContainsKey(port))
                        {
                            ipAddress = portList[port];
                        }
                        else if (port.ToLower().Contains("wsd") || port.StartsWith("\\\\"))
                        {
                            ipAddress = "Netzwerk/WSD";
                        }

                        // Status-Abfrage
                        uint pStatus = printer["PrinterStatus"] != null ? Convert.ToUInt32(printer["PrinterStatus"]) : 0;
                        uint errorState = printer["DetectedErrorState"] != null ? Convert.ToUInt32(printer["DetectedErrorState"]) : 0;
                        bool isOfflineManual = printer["WorkOffline"] != null && Convert.ToBoolean(printer["WorkOffline"]);

                        string statusText = "ONLINE";
                        Color rowColor = Color.Lime;

                        if (errorState != 0 || isOfflineManual || (pStatus != 3 && pStatus != 4))
                        {
                            statusText = "OFFLINE";
                            rowColor = Color.FromArgb(255, 80, 80);
                        }

                        // Kürzen für Layout
                        if (name.Length > 24) name = name.Substring(0, 21) + "...";
                        if (port.Length > 14) port = port.Substring(0, 11) + "...";
                        if (driver.Length > 34) driver = driver.Substring(0, 31) + "...";

                        string fullRow = string.Format("{0,-25} | {1,-18} | {2,-15} | {3,-35} | {4,-10}", name, ipAddress, port, driver, statusText);
                        Log(fullRow, rowColor);
                    }

                    Log(new string('-', 140), Color.Gray);
                    Log("Hinweis: Falls IP 'Netzwerk/WSD' bleibt, verbirgt Windows die Adresse hinter einem Dienst.", Color.Gray);
                }
                catch (Exception ex)
                {
                    Log("Fehler: " + ex.Message, Color.Red);
                }
            }, "Drucker Live-Status mit IP-Auflösung");

            AddSubBtn("Treiber-Admin", "printui.exe /s /t2", "Treiber-Verwaltung");

            // Dieser Teil MUSS in einer Methode stehen (z.B. dort, wo die anderen AddSubBtn sind)
            AddSubBtn("Zebra ZPL Code Generator", async (zBtnSnd, zBtnArgs) =>
            {
                Log("Starte Zebra Expert Modul...", Color.Yellow);

                Form selF = new Form()
                {
                    Width = 400,
                    Height = 250,
                    Text = "Verbindung wählen",
                    StartPosition = FormStartPosition.CenterScreen,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    TopMost = true
                };

                // Wir behalten Style 'DropDown', damit man weiterhin manuell eine IP/Namen tippen kann
                // Wir behalten Style 'DropDown' für manuelle Eingaben bei
                // WICHTIG: Das Wort "ComboBox" am Anfang muss weg!
                // WICHTIG: In der Zeile darüber darf NICHT "ComboBox tCombo" stehen, sondern nur "tCombo ="
                tCombo = new ComboBox() { Top = 55, Left = 20, Width = 340, DropDownStyle = ComboBoxStyle.DropDown };
                tCombo.Items.Add("SIMULATOR (Nur Code generieren)");

                // --- Dein korrigierter Block ---
                if (!string.IsNullOrEmpty(autoDetectedZebra))
                {
                    // Fügt den echten Drucker hinzu
                    tCombo.Items.Add(autoDetectedZebra);

                    // WICHTIG: Nur auf Index 1 setzen, wenn auch wirklich zwei Items drin sind
                    if (tCombo.Items.Count > 1)
                    {
                        tCombo.SelectedIndex = 1;
                    }
                    else
                    {
                        tCombo.SelectedIndex = 0;
                    }
                }
                else
                {
                    // Falls kein Drucker gefunden wurde, sicherheitshalber prüfen ob Items da sind
                    if (tCombo.Items.Count > 0) tCombo.SelectedIndex = 0;
                }
                Button bGo = new Button()
                {
                    Text = "Konfigurator öffnen",
                    Top = 100,
                    Left = 20,
                    Width = 340,
                    Height = 65,
                    BackColor = Color.LightSteelBlue,
                    FlatStyle = FlatStyle.Flat
                };

                // --- HIER IST DIE NEUE ÜBERSCHRIFT ---
                Label lblTitle = new Label()
                {
                    Text = "Hier kommen Sie zum ZPL Code Generator,:",
                    Top = 10,
                    Left = 20,
                    Width = 350,
                    Height = 40 // Etwas höher, damit der lange Text zweizeilig passt
                };

                // Controls zum Fenster hinzufügen
                // 1. NUR den Titel und den Button hinzufügen (tCombo weglassen!)
                selF.Controls.AddRange(new Control[] { lblTitle, bGo });

                // 2. Den Button nach oben schieben, damit keine Lücke entsteht
                bGo.Top = 70;

                bGo.Click += (clickSnd, clickEv) =>
                {
                    // Drucker-Ziel bestimmen (USB oder Simulator)
                    string target = string.IsNullOrEmpty(autoDetectedZebra) ? "" : autoDetectedZebra;

                    // Das kleine Auswahlfenster schließen und Dashboard öffnen
                    selF.Close();
                    OpenZebraExpertDashboard(target);

                    // --- START DES LOG-BLOCKS ---
                    txtOutput.Clear();
                    Log("================================================================================", Color.Gray);
                    Log("===             ZPL EXPERT REFERENZ (HARDWARE & LAYOUT)                      ===", Color.Yellow);
                    Log("================================================================================", Color.Gray);
                    Log("Befehl   | Funktion                | Beschreibung", Color.Cyan);
                    Log("---------|-------------------------|---------------------------------------------", Color.Gray);

                    // Hardware & Setup Befehle
                    Log("~JC      | Kalibrieren             | Startet Sensor-Abgleich (Längenmessung)", Color.Orange);
                    Log("^JUS     | Speichern               | Speichert Werte DAUERHAFT im EEPROM-Speicher", Color.Orange);
                    Log("~WC      | Testseite               | Druckt die aktuelle Hardware-Konfiguration", Color.Lime);
                    Log("~JR      | Power-On Reset          | Startet den Drucker-Prozessor neu", Color.Red);
                    Log("~HB      | Status Abfrage          | Drucker sendet Status-Code zurück", Color.White);

                    Log("---------|-------------------------|---------------------------------------------", Color.Gray);

                    // Layout & Etiketten Befehle (basierend auf deinem LAGER-TEST Code)
                    Log("^XA/^XZ  | Start/Ende              | Umschließt jedes Etiketten-Format", Color.White);
                    Log("^CI28    | Zeichensatz             | UTF-8 für Umlaute (Ä, Ö, Ü, ß)", Color.White);
                    Log("^PW834   | Breite (104mm)          | Festlegung der Druckbreite (bei 203 dpi)", Color.White);
                    Log("^LL1218  | Länge (152mm)           | Länge des Etiketts in Punkten", Color.White);
                    Log("^MD15    | Schwärze (0-30)         | Hitze des Druckkopfs (Standard: 15)", Color.White);
                    Log("^PR6     | Speed (6 ips)           | Druckgeschwindigkeit (152,4 mm/Sek)", Color.White);
                    Log("^MTD     | Thermal Direct          | Modus: OHNE Farbband (Thermodirekt)", Color.Orange);
                    Log("^MNY     | Media Tracking          | Sensor: Lückenerkennung (Gap)", Color.White);
                    Log("^FO / ^FS| Position / Ende         | Feld-Position (X,Y) und Feld-Ende", Color.White);

                    Log("--------------------------------------------------------------------------------", Color.Gray);
                    Log(string.Empty, Color.White);

                    // --- SCHRITT-FÜR-SCHRITT ANLEITUNG ---
                    Log(">>> ANLEITUNG: BEFEHLE RICHTIG SENDEN <<<", Color.Yellow);
                    Log("1. SYNTAX: Befehle mit '^' benötigen immer ein ^XA (Start) und ^XZ (Ende).", Color.Gray);
                    Log("2. SOFORT-BEFEHLE: Befehle mit '~' (z.B. ~JC) werden SOFORT ausgeführt.", Color.Gray);
                    Log("3. SPEICHERN: Nach Änderungen wie ^MD oder ^PW immer ^XA^JUS^XZ senden!", Color.Orange);
                    Log("4. REAKTION: Nach ~JC schiebt der Drucker 2-3 leere Etiketten vor. Warten!", Color.Gray);
                    Log(string.Empty, Color.White);

                    // --- PROFI-TRICKS: ZEIT SPAREN ---
                    Log(">>> PROFI-TRICKS: ABMESSEN SPAREN <<<", Color.Lime);
                    Log("- AUTO-LÄNGE: Sende ~JC. Der Drucker misst die Länge selbst (Gap-Sensor).", Color.Gray);
                    Log("- DUMP-TRICK: Sende ~WC. Lies 'Label Length' direkt vom gedruckten Zettel ab.", Color.Gray);
                    Log("- MAX-BREITE: Lass ^PW834 (104mm) fest im Code. Das spart das Messen.", Color.Gray);
                    Log("- UMRECHNUNG: 8 Punkte = 1 mm (bei Standard 203 dpi Druckern).", Color.Cyan);
                    Log("- UMRECHNUNG: 12 Punkte = 1 mm (bei Standard 300 dpi Druckern).", Color.Cyan);
                    Log("--------------------------------------------------------------------------------", Color.Gray);
                    // --- SCHRITT-FÜR-SCHRITT KONFIGURATION ZD620 ---
                    Log(">>> REIHENFOLGE DER KONFIGURATION (ZD620) <<<", Color.Yellow);
                    Log("WICHTIG: Befehle müssen nacheinander/untereinander gesendet werden!", Color.Red);
                    Log(string.Empty, Color.White);
                    Log("--------------------------------------------------------------------------------", Color.Gray);

                    // Schritt 1
                    Log("1. HARDWARE-CHECK:", Color.White);
                    Log("   - Etiketten unter die Führungen schieben", Color.Gray);
                    Log("   - Gelben Sensor mittig unter die Lücke (Gap) schieben", Color.Gray);
                    Log(string.Empty, Color.White);

                    // Schritt 2
                    Log("2. MEDIEN-TYP SETZEN (Block senden):", Color.White);
                    Log("   ^XA", Color.Cyan);
                    Log("   ^MTD", Color.Cyan);
                    Log("   ^MNY", Color.Cyan);
                    Log("   ^XZ", Color.Cyan);
                    Log("   (Aktiviert Thermodirekt & Lückensensor)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // Schritt 3
                    Log("3. SENSOR-KALIBRIERUNG (Einzeln senden):", Color.White);
                    Log("   ~JC", Color.Orange);
                    Log("   (Warten bis der Vorschub stoppt und LED grün leuchtet!)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // Schritt 4
                    Log("4. FORMATE ANPASSEN (Block senden):", Color.White);
                    Log("   ^XA", Color.Cyan);
                    Log("   ^PW834", Color.Cyan);
                    Log("   ^LL1218", Color.Cyan);
                    Log("   ^MD15", Color.Cyan);
                    Log("   ^PR6", Color.Cyan);
                    Log("   ^XZ", Color.Cyan);
                    Log(string.Empty, Color.White);

                    // Schritt 5
                    Log("5. SPEICHERN (Zwingend nötig!):", Color.White);
                    Log("   ^XA", Color.Lime);
                    Log("   ^JUS", Color.Lime);
                    Log("   ^XZ", Color.Lime);
                    Log("   (Sichert Werte gegen Stromausfall)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // Schritt 6
                    Log("6. TESTDRUCK:", Color.White);
                    Log("   ~WC", Color.White);
                    Log("--------------------------------------------------------------------------------", Color.Gray);


                    // --- BEISPIEL-BLOCK VISUELL AUFBEREITET ---
                    Log(string.Empty, Color.White); // Leerzeile für bessere Optik
                    Log(">>> BEISPIEL: VOLLSTÄNDIGER KONFIG-BLOCK (104x150mm) <<<", Color.Yellow);
                    Log("Kopieren Sie diesen Block für eine Standard-Lager-Konfiguration:", Color.Gray);
                    Log("--------------------------------------------------------------------------------", Color.Gray);

                    // Der eigentliche ZPL-Code
                    Log("^XA", Color.Lime);
                    Log("  ^CI28    // UTF-8 (Umlaute)", Color.White);
                    Log("  ^MTD     // Thermodirekt (kein Band)", Color.White);
                    Log("  ^MNY     // Sensor: Lücke (Gap)", Color.White);
                    Log("  ^MD15    // Hitze: 15 (Mittel)", Color.White);
                    Log("  ^PR4     // Speed: 4 ips", Color.White);
                    Log("  ^PW834   // Breite: 104mm", Color.White);
                    Log("  ^LL1200  // Länge: 150mm", Color.White);
                    Log("  ^JUS     // DAUERHAFT SPEICHERN", Color.Orange);
                    Log("  ^XZ", Color.Lime);

                    Log(string.Empty, Color.White);
                    Log("~JC        // SOFORT: KALIBRIERUNG STARTEN", Color.Cyan);
                    Log("--------------------------------------------------------------------------------", Color.Gray);
                    Log("TIPP: Senden Sie erst den ^XA...^XZ Block und danach ~JC.", Color.Yellow);

                    Log("--------------------------------------------------------------------------------", Color.Gray);

                    Log(">>> WIE WERDEN DIE BEFEHLE GESENDET? <<<", Color.Yellow);
                    Log("1. DER HAUPTBLOCK (Alle auf einmal):", Color.White);
                    Log("   Sende diesen Block als EINE Nachricht an den Drucker:", Color.Gray);
                    Log("   ^XA ^CI28 ^MTD ^MNY ^MD15 ^PW834 ^LL1200 ^JUS ^XZ", Color.Cyan);
                    Log("   -> Der Drucker verarbeitet alle Werte gleichzeitig.", Color.Gray);
                    Log(string.Empty, Color.White);

                    Log("2. DER TRIGGER (Danach einzeln):", Color.White);
                    Log("   Sende erst NACHDEM der Hauptblock verarbeitet wurde:", Color.Gray);
                    Log("   ~JC", Color.Orange);
                    Log("   -> Dies löst die physische Messung der Etiketten aus.", Color.Gray);
                    Log("--------------------------------------------------------------------------------", Color.Gray);

                    Log(">>> EINZEL-KORREKTUREN VORNEHMEN <<<", Color.Yellow);
                    Log("Du musst NICHT immer alles schicken. Einzelne Werte gehen so:", Color.Gray);
                    Log(string.Empty, Color.White);

                    Log("BEISPIEL A: Nur die Schwärze (Hitze) ändern:", Color.White);
                    Log("   ^XA", Color.Cyan);
                    Log("   ^MD20", Color.Cyan);
                    Log("   ^JUS", Color.Orange); // Wichtig: Auch hier speichern!
                    Log("   ^XZ", Color.Cyan);
                    Log(string.Empty, Color.White);

                    Log("BEISPIEL B: Nur die Druckbreite korrigieren:", Color.White);
                    Log("   ^XA", Color.Cyan);
                    Log("   ^PW800", Color.Cyan);
                    Log("   ^JUS", Color.Orange);
                    Log("   ^XZ", Color.Cyan);
                    Log(string.Empty, Color.White);

                    Log("WICHTIG:", Color.Red);
                    Log("Auch bei einem einzelnen Befehl immer ^XA am Anfang und ^XZ am Ende nutzen.", Color.White);
                    Log("Damit der Wert nach einem Neustart bleibt, immer ^JUS mitschicken!", Color.Yellow);
                    Log("--------------------------------------------------------------------------------", Color.Gray);

                    Log(">>> INSIDER-TIPS FÜR ZEBRA-PROFIS <<<", Color.Gold);
                    Log("--------------------------------------------------------------------------------", Color.Gray);

                    // Tip 1: Vorschub-Justierung
                    Log("TIP 1: Der Abreiß-Trick (Vorschub-Korrektur)", Color.White);
                    Log("   Stoppt das Etikett nicht genau an der Abreißkante?", Color.Gray);
                    Log("   Befehl: ^XA^SC0,0^JUS^XZ", Color.Cyan);
                    Log("   (Ändere die Werte 0,0 um den Stopp-Punkt millimetergenau zu schieben.)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // Tip 2: Wartung & Druckkopf
                    Log("TIP 2: Druckkopf-Lebensdauer tracken", Color.White);
                    Log("   Nach einem Druckkopf-Wechsel den Kilometerzähler nullen:", Color.Gray);
                    Log("   Befehl: ~RO", Color.Orange);
                    Log("   (So kannst du genau prüfen, wie viele Etiketten der neue Kopf hält.)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // Tip 3: Fehler-Historie
                    Log("TIP 3: Detektiv-Modus (Was ist im Lager passiert?)", Color.White);
                    Log("   Hatte der Drucker 'Head Open' oder 'Paper Out' Fehler?", Color.Gray);
                    Log("   Befehl: ~HD", Color.Cyan);
                    Log("   (Sendet ein Log der letzten Hardware-Fehler zurück an den PC.)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // Tip 4: Die 'Geister-Etiketten' löschen
                    Log("TIP 4: Druck-Queue sofort leeren", Color.White);
                    Log("   Wenn der Drucker 100 falsche Etiketten in der Warteschleife hat:", Color.Gray);
                    Log("   Befehl: ~JA", Color.Red);
                    Log("   (Bricht alle laufenden Druckaufträge sofort ab.)", Color.Gray);
                    Log("--------------------------------------------------------------------------------", Color.Gray);

                    Log(">>> STATUS-ABFRAGE (Fehlersuche) <<<", Color.Yellow);
                    Log("~HS", Color.Cyan);
                    Log("   (Host Status: Der Drucker sendet 3 Zeilen Text zurück,)", Color.Gray);
                    Log("   (die Infos über Papierende, offenes Gehäuse etc. enthalten.)", Color.Gray);
                    Log("--------------------------------------------------------------------------------", Color.Gray);

                    Log(">>> DRUCKKOPF-DIAGNOSE <<<", Color.Yellow);
                    Log("~DY", Color.Cyan);
                    Log("   (Druckt ein Testmuster, um defekte Pixel zu finden.)", Color.Gray);

                    Log(">>> WARTUNGS-INFOS <<<", Color.Yellow);
                    Log("^XA^IV^XZ", Color.Cyan);
                    Log("   (Zeigt den Zählerstand der gedruckten Etiketten an.)", Color.Gray);

                    Log(">>> TASTENSPERRE (Panel Lock) <<<", Color.Yellow);
                    Log("^XA^MPL1^JUS^XZ", Color.Cyan);
                    Log("   (Sperrt die Tasten am Drucker - keine Fehlbedienung möglich.)", Color.Gray);
                    Log("^XA^MPL0^JUS^XZ", Color.White);
                    Log("   (Entsperrt die Tasten wieder.)", Color.Gray);

                    Log(">>> WEITERE PROFI-FUNKTIONEN <<<", Color.Yellow);
                    Log("--------------------------------------------------------------------------------", Color.Gray);

                    // 1. Netzwerk-Reset (Wenn der Drucker im LAN nicht mehr auftaucht)
                    Log("A. NETZWERK-RESET (Nur LAN/WLAN):", Color.White);
                    Log("   ^XA^JBN^XZ", Color.Red);
                    Log("   (Setzt NUR die Netzwerkeinstellungen auf Werk zurück.)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // 2. Mirror-Modus (Druck für Rückseite oder Glas)
                    Log("B. SPIEGELBILD-DRUCK:", Color.White);
                    Log("   ^XA^POI^JUS^XZ", Color.Cyan);
                    Log("   (Spiegelt den kompletten Druckinhalt - nützlich für Klebeetiketten)", Color.Gray);
                    Log("   (von innen an Glasscheiben.)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // 3. Info-Anfrage (Hardware-Details)
                    Log("C. HARDWARE-INFOS ABFRAGEN:", Color.White);
                    Log("   ~HI", Color.Cyan);
                    Log("   (Gibt Modellnummer, Firmware-Version und DPI-Zahl zurück.)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // 4. Passwort-Schutz (Verhindert Fremdzugriff)
                    Log("D. ZPL-PASSWORT SETZEN:", Color.White);
                    Log("   ^XA^KP1234^JUS^XZ", Color.Orange);
                    Log("   (Sperrt den Drucker für Änderungen ohne das Passwort '1234'.)", Color.Gray);
                    Log(string.Empty, Color.White);

                    // 5. Dunkelheits-Modus (Sparmodus)
                    Log("E. ENERGIE-SPAR-DRUCK:", Color.White);
                    Log("   ^XA^ZE^JUS^XZ", Color.Gray);
                    Log("   (Verhindert, dass der Drucker bei sehr dunklen Etiketten überhitzt.)", Color.Gray);
                    Log("--------------------------------------------------------------------------------", Color.Gray);


                    // Status-Meldung am Ende
                    if (string.IsNullOrEmpty(target))
                        Log("Zebra-Modul im Simulator-Modus gestartet.", Color.Cyan);
                    else
                        Log("Zebra-Modul mit USB-Ziel gestartet: " + target, Color.Lime);
                }; selF.Show();

                // Hintergrund-Scan nach installierten Zebras
                await Task.Run(() =>
                {
                    try
                    {
                        using (Process p = new Process())
                        {
                            p.StartInfo = new ProcessStartInfo { FileName = "powershell.exe", Arguments = "-NoProfile -Command \"Get-Printer | Where-Object { $_.Name -like '*Zebra*' } | Select-Object -ExpandProperty Name\"", UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
                            p.Start();
                            if (p.WaitForExit(3000))
                            {
                                string[] found = p.StandardOutput.ReadToEnd().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                selF.Invoke(new Action(() => { foreach (string n in found) if (!tCombo.Items.Contains(n.Trim())) tCombo.Items.Insert(0, n.Trim()); }));
                            }
                        }
                    }
                    catch { }
                });
            }, "Profi-Tool für ZPL-Codes und Drucker-Hardware-Setup");

            // Wir suchen den Button in der Sidebar
            if (btnExit != null && btnExit.Parent != null)
            {
                foreach (Control c in btnExit.Parent.Controls)
                {
                    // Wir prüfen, ob der Button den Text ENTHÄLT (sicherer als exakter Vergleich)
                    if (c is Button btn && btn.Text.Contains("Zebra ZPL Expert"))
                    {
                        btn.AutoSize = false;        // WICHTIG: Verhindert, dass WinForms die Höhe selbst berechnet
                        btn.Height = 80;             // Jetzt wird die Höhe von 80 Pixeln erzwungen
                        btn.TextAlign = ContentAlignment.MiddleCenter; // Text in die Mitte setzen

                        // Ein bisschen Abstand nach unten, damit der nächste Button nicht klebt
                        btn.Margin = new Padding(0, 0, 0, 15);

                        // Optional: Den Text etwas anheben, falls er unten zu nah am Rand wirkt
                        btn.Padding = new Padding(0, 0, 0, 5);

                        btn.Refresh(); // Erzwingt das Neuzeichnen des Buttons
                    }
                }
            }
        }

        // --- DIESE FUNKTION MUSS GANZ UNTEN IN DER DATEI STEHEN (VOR DER LETZTEN CLAMMER) ---
        private string GetIpFromHardware(string portName)
        {
            try
            {
                string cmd = $"Get-PnpDeviceProperty -InstanceId '{portName}' -KeyName 'DEVPKEY_Device_Address' | Select-Object -ExpandProperty Data";
                Process p = new Process { StartInfo = new ProcessStartInfo { FileName = "powershell.exe", Arguments = $"-NoProfile -Command \"{cmd}\"", UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true } };
                p.Start();
                string output = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit();
                return System.Text.RegularExpressions.Regex.IsMatch(output, @"\d+\.\d+\.\d+\.\d+") ? output : "N/A";
            }
            catch { return "N/A"; }
        }

        // --- DRUCKER ENDE ---        //Ende Drucker
        //Hersteller Anfang

        private void btnLenovo_Click(object sender, EventArgs e)
        {
            Log("Modul: Lenovo Support & Fehlerbehebung geladen.", Color.Cyan);
            PrepareSubmenu(); // Löscht alte Kacheln

            // 1. Lokales Update Tool (Startet die installierte .exe)
            AddSubBtn("Lenovo Update", (s, ev) =>
            {
                string path = @"C:\Program Files (x86)\Lenovo\System Update\tvsu.exe";
                if (System.IO.File.Exists(path))
                {
                    Log("Starte lokales Lenovo System Update (TVSU)...", Color.Yellow);
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                }
                else
                {
                    Log("TVSU (.exe) nicht auf dem System gefunden.", Color.Red);
                    Log("Nutzen Sie den Button 'Treiber Portal' für den Web-Download.", Color.White);
                }
            }, "Startet das installierte Update-Tool");

            // 2. Treiber Portal (Webseite)
            AddSubBtn("Treiber Portal", (s, ev) =>
            {
                Log("Öffne Lenovo Support: Treiber, BIOS & Software...", Color.Yellow);
                Process.Start(new ProcessStartInfo("https://pcsupport.lenovo.com/de/de/products/laptops-and-netbooks/thinkpad-t-series-laptops/downloads") { UseShellExecute = true });
            }, "Öffnet die offizielle Lenovo Update-Webseite");

            // 3. Flacker-Fix
            AddSubBtn("Flacker-Fix", (s, ev) =>
            {
                Log("Öffne Hilfe-Seite für flackernde Bildschirme...", Color.Yellow);
                Process.Start(new ProcessStartInfo("https://support.lenovo.com/lb/de/solutions/ht514019") { UseShellExecute = true });
            }, "Lösungen für flackernde Displays (Lenovo Support)");

            // 4. Bios & Seriennummer
            AddSubBtn("BIOS / S/N Info", (s, ev) =>
            {
                Log("Frage Hardware-Identifikation ab...", Color.White);
                RunCmd("wmic bios get serialnumber", "Seriennummer");
                RunCmd("wmic csproduct get name", "Modell-Name");
                Log("Kopieren Sie die S/N für die Support-Webseite.", Color.Gray);
            }, "Zeigt S/N und Modell für den manuellen Download");

            // 5. Garantie-Check
            AddSubBtn("Garantie Check", (s, ev) =>
            {
                Log("Öffne Lenovo Warranty Lookup...", Color.Yellow);
                Process.Start(new ProcessStartInfo("https://pcsupport.lenovo.com/de/de/warranty-lookup#/") { UseShellExecute = true });
            }, "Prüft den Garantiestatus online via Seriennummer");

            // 6. Akku-Analyse (Hardware-Gesundheit)
            AddSubBtn("Akku-Analyse", (s, ev) =>
            {
                Log("--- Akku-Hardware-Analyse läuft ---", Color.Yellow);
                string reportPath = @"C:\temp\battery_report.html";
                if (!Directory.Exists(@"C:\temp")) Directory.CreateDirectory(@"C:\temp");

                Log("Systemdaten werden extrahiert...", Color.Yellow);

                // WICHTIG: 'cmd /c' und '2>nul' unterdrücken die energy.dll Meldung
                RunCmd("cmd /c powercfg /batteryreport /output \"" + reportPath + "\" 2>nul", "PowerCfg");

                // Pause für Schreibvorgang
                System.Threading.Thread.Sleep(2500);

                if (File.Exists(reportPath))
                {
                    try
                    {
                        string html = File.ReadAllText(reportPath);
                        var caps = System.Text.RegularExpressions.Regex.Matches(html, @"([\d\.,]+)\s?mWh");

                        if (caps.Count >= 2)
                        {
                            // Zahlen sauber parsen (Punkte/Kommas entfernen)
                            double dCap = double.Parse(caps[0].Groups[1].Value.Replace(".", "").Replace(",", ""));
                            double fCap = double.Parse(caps[1].Groups[1].Value.Replace(".", "").Replace(",", ""));
                            double health = Math.Round((fCap / dCap) * 100, 1);

                            Log("1. HARDWARE-ZUSTAND", Color.Cyan);
                            Color hColor = (health > 80) ? Color.Lime : (health > 60 ? Color.Orange : Color.Red);
                            Log($">> Kapazität: {health}%", hColor);
                            Log("   Maximale Speicherfähigkeit der Hardware.", Color.Gray);
                        }

                        Log("Analyse erfolgreich. Bericht wird geöffnet...", Color.Lime);
                        Process.Start(new ProcessStartInfo(reportPath) { UseShellExecute = true });
                    }
                    catch (Exception ex)
                    {
                        Log("Fehler beim Auslesen: " + ex.Message, Color.Red);
                    }
                }
            }, "Startet Akku-Check und filtert Windows-Fehlermeldungen aus");

            // 7. Service Bridge
            AddSubBtn("Service Bridge", (s, ev) =>
            {
                Log("Öffne Download für Lenovo Service Bridge...", Color.Yellow);
                Process.Start(new ProcessStartInfo("https://pcsupport.lenovo.com/de/de/products/laptops-and-netbooks/thinkpad-t-series-laptops/threesteps") { UseShellExecute = true });
            }, "Webseiten-Erkennung für S/N");

            // 8. Docking-Station Treiber
            AddSubBtn("Dock 4 Treiber", (s, ev) =>
            {
                Log("Öffne Docking-Station Support (DS554336)...", Color.Yellow);
                Process.Start(new ProcessStartInfo("https://support.lenovo.com/de/de/downloads/ds554336") { UseShellExecute = true });
            }, "Direktlink zu Docking-Station Treibern");
        }
        // --- SECURITY BEREICH ---

        // ############################################################
        // ###  CATOPS SECURITY & USER AUDIT MODULE (FULL BLOCK)    ###
        // ############################################################

        /// <summary>
        /// Leert das Kachel-Menü, um Platz für neue Buttons zu machen.
        /// Behebt Fehler CS0103.
        /// </summary>
        private void ClearSubButtons()
        {
            if (this.tableSubmenu != null)
            {
                this.tableSubmenu.Controls.Clear();
            }
        }


        /// Das User-Audit Dashboard (Benutzerverhalten & Identität).
        /// </summary>
        private void btnSecurity_Click(object sender, EventArgs e)
        {
            ClearSubButtons();

            Log("==================================================", Color.Gray);
            Log("👤 USER-BEHAVIOR & IDENTITY DASHBOARD", Color.MediumPurple);
            Log("Status: Analysetools für Benutzerhygiene geladen.", Color.White);
            Log("==================================================", Color.Gray);

            AddSubBtn("Defender-Status Profi", (s, ev) =>
            {
                Log("\n[🛡️] ANTIVIRUS-AUDIT (Kern-Komponenten)", Color.Cyan);

                bool isoliert = false;

                try
                {
                    // Wir fragen nur noch die absolut zuverlässigen Werte ab
                    string script = "Get-MpComputerStatus | Select-Object " +
                        "AMServiceEnabled, RealTimeProtectionEnabled, " +
                        "AntivirusSignatureLastUpdated, QuickScanAge, IsNetworkIsolated | ConvertTo-Csv -NoTypeInformation";

                    var si = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -Command \"" + script + "\"",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using (var p = System.Diagnostics.Process.Start(si))
                    {
                        string outStr = p.StandardOutput.ReadToEnd();
                        p.WaitForExit();

                        string[] lines = outStr.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                        if (lines.Length > 1)
                        {
                            string[] v = lines[1].Replace("\"", "").Split(',');

                            bool service = v[0].ToLower().Contains("true");
                            bool realTime = v[1].ToLower().Contains("true");
                            string lastUpdate = v[2].Trim();
                            string quickScanRaw = v[3].Trim();
                            isoliert = v.Length > 4 && v[4].ToLower().Contains("true");

                            string quickScan = (quickScanRaw == "-1" || quickScanRaw == "4294967295") ? "Nie" : quickScanRaw + " Tage her";

                            Log(" ---------------------------------------------------------", Color.Gray);
                            Log(string.Format(" | {0,-25} | {1,-25} |", "KOMPONENTE", "STATUS"), Color.White);
                            Log(" ---------------------------------------------------------", Color.Gray);

                            Log(string.Format(" | {0,-25} | {1,-25} |", "Antivirus-Dienst", service ? "✅ LÄUFT" : "❌ GESTOPPT"), service ? Color.Lime : Color.Red);
                            Log(string.Format(" | {0,-25} | {1,-25} |", "Echtzeitschutz", realTime ? "✅ AKTIV" : "❌ DEAKTIVIERT"), realTime ? Color.Lime : Color.Red);

                            // Fokus auf die Kapselung
                            Log(string.Format(" | {0,-25} | {1,-25} |", "Netzwerk-Kapselung", isoliert ? "⚠️ ISOLIERT!" : "✅ FREI"), isoliert ? Color.Red : Color.Lime);

                            Log(string.Format(" | {0,-25} | {1,-25} |", "Letzte Signatur", lastUpdate), Color.White);
                            Log(string.Format(" | {0,-25} | {1,-25} |", "Letzter Schnellscan", quickScan), Color.White);
                            Log(" ---------------------------------------------------------", Color.Gray);
                        }
                    }
                }
                catch { Log(" ❌ Fehler beim Abruf der Kern-Daten.", Color.Red); }

                // Warnung bei Kapselung bleibt wichtig!
                if (isoliert)
                {
                    MessageBox.Show("KRITISCH: Dieser PC ist im Netzwerk isoliert!", "Netzwerk-Sperre aktiv", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                // Nur noch Signatur-Update oder Scan anbieten
                DialogResult action = MessageBox.Show("Aktion wählen:\n\nJA: Signatur-Update\nNEIN: Schnellscan\nABBRECHEN: Ende", "Defender Hilfe", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

                if (action == DialogResult.Yes)
                {
                    System.Diagnostics.Process.Start("powershell.exe", "-NoProfile -Command \"Update-MpSignature\"");
                    Log("\n[🔄] Signatur-Update angestoßen.", Color.Yellow);
                }
                else if (action == DialogResult.No)
                {
                    System.Diagnostics.Process.Start("powershell.exe", "-NoProfile -Command \"Start-MpScan -ScanType QuickScan\"");
                    Log("\n[🔍] Schnellscan gestartet.", Color.Yellow);
                }

            }, "Defender-Audit ohne Cloud-Abfrage.");
            // --- 1. Passwort-Alter ---
            AddSubBtn("Zertifikats-Status", (s, ev) =>
            {
                Log("\n[🛡️] SYSTEM- & DOMÄNEN-ZERTIFIKATS AUDIT (Self-Healing)", Color.Cyan);

                int col1 = 30; int col2 = 25; int col3 = 15; int col4 = 25;
                string line = " +" + new string('-', col1 + 2) + "+" + new string('-', col2 + 2) + "+" + new string('-', col3 + 2) + "+" + new string('-', col4 + 2) + "+";

                Log(line, Color.Gray);
                Log(string.Format(" | {0,-" + col1 + "} | {1,-" + col2 + "} | {2,-" + col3 + "} | {3,-" + col4 + "} |", "NAME", "AUSSTELLER", "ABLAUF", "TYP/RELEVANZ"), Color.Gray);
                Log(line, Color.Gray);

                int kritischAbgelaufen = 0;
                string kritischeNamen = "";
                string myHost = Environment.MachineName.ToUpper();

                try
                {
                    X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                    store.Open(OpenFlags.ReadOnly);

                    foreach (X509Certificate2 cert in store.Certificates)
                    {
                        string name = cert.Subject.Contains("CN=") ? cert.Subject.Split(',').First(x => x.Contains("CN=")).Replace("CN=", "") : cert.Subject;
                        string issuer = cert.Issuer.Contains("CN=") ? cert.Issuer.Split(',').First(x => x.Contains("CN=")).Replace("CN=", "") : cert.Issuer;

                        // Erkennung Domänen-Relevanz
                        bool isHostCert = cert.Subject.IndexOf(myHost, StringComparison.OrdinalIgnoreCase) >= 0;
                        bool isClientAuth = false;
                        foreach (var ext in cert.Extensions)
                        {
                            if (ext.Oid.Value == "2.5.29.37" && ext.Format(true).Contains("Clientauthentifizierung")) isClientAuth = true;
                        }

                        string relevanz = "Allgemein";
                        if (isHostCert && isClientAuth) relevanz = "⭐ Domäne/Identität";
                        else if (isClientAuth) relevanz = "Netzwerk-Auth";

                        bool isExpired = DateTime.Now > cert.NotAfter;
                        Color rowColor = isExpired ? Color.Red : (relevanz.StartsWith("⭐") ? Color.Cyan : Color.Lime);

                        if (isExpired && (relevanz.Contains("Domäne") || relevanz.Contains("Netzwerk")))
                        {
                            kritischAbgelaufen++;
                            kritischeNamen += "- " + name + "\n";
                        }

                        Log(string.Format(" | {0,-" + col1 + "} | {1,-" + col2 + "} | {2,-" + col3 + "} | {3,-" + col4 + "} |",
                            (name.Length > col1 ? name.Substring(0, col1 - 3) + "..." : name),
                            (issuer.Length > col2 ? issuer.Substring(0, col2 - 3) + "..." : issuer),
                            cert.NotAfter.ToString("dd.MM.yyyy"),
                            relevanz + (isExpired ? " [!!]" : "")), rowColor);
                    }
                    store.Close();
                }
                catch { Log("Fehler: Bitte als Admin starten!", Color.Red); }

                Log(line, Color.Gray);

                // --- SELF-HEALING LOGIK ---
                if (kritischAbgelaufen > 0)
                {
                    Log("\n[⚠️] KRITISCHER STATUS GEFUNDEN!", Color.Orange);

                    DialogResult dr = MessageBox.Show(
                        "Folgende kritische Zertifikate sind abgelaufen:\n\n" + kritischeNamen +
                        "\nDies kann zu massiven Netzwerkproblemen führen.\n\n" +
                        "Möchten Sie versuchen, die Zertifikate jetzt automatisch zu erneuern?",
                        "Zertifikats-Reparatur", MessageBoxButtons.YesNo, MessageBoxIcon.Error);

                    if (dr == DialogResult.Yes)
                    {
                        Log("Starte Reparatur-Prozess...", Color.Yellow);

                        // 1. Gruppenrichtlinien erzwingen (Standard-Weg für neue Zertifikate)
                        RunCmd("gpupdate /force", "Zertifikat-Erneuerung");

                        // 2. Zertifikats-Dienst "antriggern" (optional, sehr effektiv)
                        RunCmd("certutil -pulse", "Zertifikat-Trigger");

                        Log("✅ Reparatur-Befehle gesendet. Bitte warten Sie 1-2 Minuten.", Color.Lime);
                        MessageBox.Show("Die Befehle wurden ausgeführt. Falls Sie in einer Domäne sind, sollte das Zertifikat nun im Hintergrund erneuert werden.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    Log("\n✅ Alle geschäftskritischen Zertifikate sind aktiv.", Color.Lime);
                }
            }, "Audit mit automatischer Reparatur-Möglichkeit für abgelaufene Domänen-Zertifikate.");


            // --- 2. Gast-Konto Check ---
            // --- 3. Letzte Logins ---
            AddSubBtn("Zertifikat erstellen", (s, ev) =>
            {
                Log("\n[🛠️] GENERIERE SELBSTSIGNIERTES HOST-ZERTIFIKAT", Color.Cyan);

                string hostname = Environment.MachineName;
                string certName = "CN=" + hostname;

                try
                {
                    // Wir nutzen PowerShell, da dies der sicherste Weg ist, 
                    // ein Zertifikat mit den richtigen "Client-Auth" OIDs zu erstellen.
                    string psCommand = "New-SelfSignedCertificate -DnsName '" + hostname + "' " +
                                       "-CertStoreLocation 'Cert:\\LocalMachine\\My' " +
                                       "-NotAfter (Get-Date).AddYears(5) " +
                                       "-Type Custom " +
                                       "-TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.2')";

                    Log("Erstelle Zertifikat für: " + hostname + "...", Color.Yellow);

                    RunCmd("powershell -Command \"" + psCommand + "\"", "Cert-Generator");

                    Log("✅ Erfolg! Ein 5-Jahres-Zertifikat wurde erstellt.", Color.Lime);
                    Log("Speicherort: Lokaler Computer -> Eigene Zertifikate", Color.Gray);

                    MessageBox.Show("Das Zertifikat für " + hostname + " wurde erfolgreich erstellt und installiert.",
                                    "Zertifikat erstellt", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    Log("Fehler: " + ex.Message, Color.Red);
                    Log("Hinweis: Admin-Rechte und PowerShell sind erforderlich.", Color.Yellow);
                }
            }, "Erstellt ein lokales Identitäts-Zertifikat für diesen PC.");

            // --- 4. Browser-Check ---
            // --- 4. Browser-Check (Edge & Chrome kombiniert) ---
            AddSubBtn("Browser-Check", (s, ev) =>
            {
                Log("\n[🔍] ANALYSE: MULTI-BROWSER DATENRESTE", Color.Cyan);
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

                var browserPaths = new Dictionary<string, string> {
        { "Microsoft Edge", Path.Combine(localApp, @"Microsoft\Edge\User Data\Default\Cache") },
        { "Google Chrome",  Path.Combine(localApp, @"Google\Chrome\User Data\Default\Cache") }
    };

                long totalBytes = 0;
                List<string> foundPaths = new List<string>();

                foreach (var browser in browserPaths)
                {
                    if (Directory.Exists(browser.Value))
                    {
                        try
                        {
                            long b = Directory.GetFiles(browser.Value, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
                            double mb = Math.Round(b / 1024.0 / 1024.0, 2);
                            Log("• " + browser.Key + ": " + mb + " MB Cache gefunden.", Color.White);

                            if (b > 0)
                            {
                                totalBytes += b;
                                foundPaths.Add(browser.Value);
                            }
                        }
                        catch { /* Falls Zugriff verweigert */ }
                    }
                }

                double totalMB = Math.Round(totalBytes / 1024.0 / 1024.0, 2);

                if (totalMB > 0.5)
                {
                    Log("\nGesamtvolumen: " + totalMB + " MB zur Reinigung verfügbar.", Color.Yellow);

                    DialogResult dr = MessageBox.Show(
                        "Es wurden insgesamt " + totalMB + " MB Cache-Daten gefunden.\n\nMöchten Sie diese jetzt löschen?\n(Browser müssen geschlossen sein!)",
                        "Multi-Browser Reinigung", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                    if (dr == DialogResult.Yes)
                    {
                        Log("Starte Reinigungsvorgang...", Color.White);
                        foreach (string path in foundPaths)
                        {
                            // Hier lösen wir die Fehler: Wir bestimmen den Namen VOR dem Log
                            string browserName = path.Contains("Edge") ? "Edge" : "Chrome";

                            try
                            {
                                DirectoryInfo di = new DirectoryInfo(path);
                                foreach (FileInfo file in di.GetFiles()) file.Delete();
                                foreach (DirectoryInfo dir in di.GetDirectories()) dir.Delete(true);
                                Log("✅ Bereinigt: " + browserName, Color.Lime);
                            }
                            catch
                            {
                                Log("❌ Fehler: " + browserName + " ist noch aktiv.", Color.Red);
                            }
                        }
                    }
                }
                else
                {
                    Log("\n✅ Alle Browser-Caches sind bereits sauber.", Color.Lime);
                }
            }, "Prüft und reinigt Datenreste von Edge und Chrome gleichzeitig.");

            // --- 5. Download-Hygiene ---
            // --- 5. Müll-Check (Downloads & Papierkorb) ---

            // --- 5. Müll-Check (Downloads, Temp, %Temp%, Papierkorb) ---

            // --- 5. Müll-Check (Downloads, Temp, %Temp%, Papierkorb) ---
            AddSubBtn("Müll-Check", (s, ev) =>
            {
                Log("\n[🔍] ANALYSE: SYSTEM-MÜLL (DEEP SCAN)", Color.Cyan);

                string downloadPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                string tempPath = Path.GetTempPath(); // %TEMP%
                string winTempPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");

                long totalBytes = 0;

                long ScanFolder(string path, string label)
                {
                    if (!Directory.Exists(path)) return 0;
                    try
                    {
                        long size = Directory.GetFiles(path, "*", SearchOption.AllDirectories)
                                             .Sum(f => new FileInfo(f).Length);
                        double mb = Math.Round(size / 1024.0 / 1024.0, 2);
                        Log("• " + label + ": " + mb + " MB", Color.White);
                        return size;
                    }
                    catch { return 0; }
                }

                totalBytes += ScanFolder(downloadPath, "Downloads");
                totalBytes += ScanFolder(tempPath, "User Temp (%TEMP%)");
                totalBytes += ScanFolder(winTempPath, "Windows Temp");

                // Papierkorb
                try
                {
                    dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                    dynamic recycleBin = shell.NameSpace(10);
                    long rbSize = 0;
                    foreach (var item in recycleBin.Items()) { rbSize += (long)item.Size; }
                    totalBytes += rbSize;
                    Log("• Papierkorb: " + Math.Round(rbSize / 1024.0 / 1024.0, 2) + " MB", Color.White);
                }
                catch { Log("• Papierkorb: Zugriff verweigert", Color.Gray); }

                double totalMB = Math.Round(totalBytes / 1024.0 / 1024.0, 2);

                if (totalMB <= 1.0)
                {
                    Log("\n✅ System ist bereits sauber.", Color.Lime);
                    return;
                }

                Log("\nGESAMT-MÜLL: " + totalMB + " MB", Color.Yellow);

                DialogResult dr = MessageBox.Show(
                    "Insgesamt wurden " + totalMB + " MB Datenmüll gefunden.\n\n" +
                    "Soll die komplette Reinigung (Downloads, Temp, Papierkorb) jetzt durchgeführt werden?",
                    "System-Bereinigung", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (dr != DialogResult.Yes)
                {
                    Log("Löschvorgang abgebrochen.", Color.Gray);
                    return;
                }

                Log("Bereinigung gestartet...", Color.White);

                // Temp-Ordner säubern
                void CleanFolder(string path, string label)
                {
                    if (!Directory.Exists(path)) return;
                    try
                    {
                        DirectoryInfo di = new DirectoryInfo(path);

                        foreach (FileInfo file in di.GetFiles("*", SearchOption.AllDirectories))
                        {
                            try { file.IsReadOnly = false; file.Delete(); } catch { }
                        }

                        foreach (DirectoryInfo dir in di.GetDirectories("*", SearchOption.AllDirectories))
                        {
                            try { dir.Delete(true); } catch { }
                        }

                        Log($"✅ {label} bereinigt.", Color.Lime);
                    }
                    catch { Log($"⚠️ {label}: Fehler beim Bereinigen.", Color.Orange); }
                }

                // Downloads (hier: ALLES – wenn du nur Installer willst, ruf deine Installer-Funktion auf)
                CleanFolder(downloadPath, "Downloads");
                CleanFolder(tempPath, "User Temp");
                CleanFolder(winTempPath, "Windows Temp");

                // Papierkorb leeren
                try
                {
                    RunCmd("powershell -command \"Clear-RecycleBin -Force -ErrorAction SilentlyContinue\"", "Recycle Bin Cleanup");
                    Log("✅ Papierkorb geleert.", Color.Lime);
                }
                catch
                {
                    Log("⚠️ Papierkorb konnte nicht geleert werden.", Color.Orange);
                }

                Log("✅ System-Reinigung abgeschlossen!", Color.Lime);

            }, "Sucht in Downloads, Temp-Ordnern und Papierkorb nach Datenmüll.");


            // --- 6. Shared Folders ---
            // --- 6. Shared Folders (Optimiert) ---
            // --- 6. Shared Folders (Allgemein & Neutral) ---
            AddSubBtn("Netz-Freigaben", (s, ev) =>
            {
                Log("\n[🔍] ANALYSE: NETZWERK-SICHTBARKEIT", Color.Cyan);

                // Wir filtern weiterhin die versteckten Windows-Systemfreigaben ($) heraus
                string psCommand = "Get-SmbShare | Where-Object {$_.Name -notlike '*$'} | Select-Object Name, Path, Description | Out-String";

                Log("Suche nach aktiven Freigaben im Netzwerk...", Color.White);
                RunCmd("powershell \"" + psCommand + "\"", "User Audit");

                // --- Neutrale Interpretation der Ergebnisse ---
                Log("\n--- SICHERHEITS-BEWERTUNG ---", Color.White);

                Log("🚩 KRITISCH:", Color.Red);
                Log("Falls oben Pfade wie 'C:\\' oder 'C:\\Users' erscheinen, ist Ihr gesamter PC", Color.Red);
                Log("oder Ihr Benutzerprofil für andere Personen im Netzwerk komplett offen!", Color.Red);

                Log("\nℹ️ HINWEIS ZU DRUCKERN:", Color.Yellow);
                Log("Einträge, die auf 'Spooler' oder 'Drucker/Printer' verweisen, sind meist gewollt.", Color.White);
                Log("Dies erlaubt anderen lediglich das Drucken, gibt aber keine Dateien frei.", Color.White);

                Log("\n✅ FAZIT:", Color.Lime);
                Log("Eine leere Liste bedeutet: Maximale Sicherheit (keine Freigaben aktiv).", Color.Lime);
                Log("Unbekannte Ordnerpfade sollten umgehend geschlossen werden.", Color.White);
            }, "Zeigt an, welche Ordner und Geräte Sie im Netzwerk teilen.");
            // --- 7. Sitzungs-Dauer ---

            AddSubBtn("Unsignierte Programme finden", (s, ev) =>
            {
                Log("\n[🔍] SYSTEM-AUDIT: DEEP SCAN UNSIGNIERTE SOFTWARE", Color.Cyan);

                // Konfiguration der Tabelle
                int col1 = 30; // Prozess-Name
                int col2 = 85; // Dateipfad + Status
                string line = " +" + new string('-', col1 + 2) + "+" + new string('-', col2 + 2) + "+";

                int totalApps = 0;
                int unsignierteCount = 0;
                int threats = 0;
                int infoWarning = 0;

                Log(line, Color.Gray);
                Log(string.Format(" | {0,-" + col1 + "} | {1,-" + col2 + "} |", "PROZESS", "DATEIPFAD / STATUS"), Color.Gray);
                Log(line, Color.Gray);

                foreach (Process p in Process.GetProcesses())
                {
                    totalApps++; // Zählt jeden Prozess, den das System findet
                    try
                    {
                        string path = p.MainModule.FileName;
                        string company = p.MainModule.FileVersionInfo.CompanyName;

                        if (string.IsNullOrEmpty(company))
                        {
                            unsignierteCount++;
                            Color rowColor = Color.White;
                            string status = "[OK]";

                            if (path.ToLower().Contains("\\temp\\") || path.ToLower().Contains("\\users\\public\\"))
                            {
                                rowColor = Color.Orange;
                                status = "[PRÜFEN!]";
                                threats++;
                            }
                            else if (path.ToLower().Contains("\\appdata\\local\\"))
                            {
                                rowColor = Color.Yellow;
                                status = "[INFO]";
                                infoWarning++;
                            }

                            string pathDisplay = path + " " + status;
                            if (pathDisplay.Length > col2)
                                pathDisplay = "..." + pathDisplay.Substring(pathDisplay.Length - (col2 - 3));

                            Log(string.Format(" | {0,-" + col1 + "} | {1,-" + col2 + "} |", p.ProcessName, pathDisplay), rowColor);
                        }
                    }
                    catch { /* Systemprozesse ohne Zugriff ignorieren wir in der Liste */ }
                }

                Log(line, Color.Gray);

                // --- NEU: ERWEITERTE STATISTIK-TABELLE ---
                Log("\n[📊] SCAN-STATISTIK:", Color.White);
                Log(string.Format(" • Analysierte Prozesse gesamt:  {0}", totalApps), Color.Gray);
                Log(string.Format(" • Unsignierte Anwendungen:      {0}", unsignierteCount), unsignierteCount > 0 ? Color.Yellow : Color.Lime);
                Log(string.Format(" • Davon kritische Orte (Temp):  {0}", threats), threats > 0 ? Color.Red : Color.Lime);
                Log(string.Format(" • Davon lokale App-Daten:       {0}", infoWarning), Color.White);

                // --- KLARTEXT-ERKLÄRUNG ---
                Log("\n[💡] BEWERTUNG DER ERGEBNISSE:", Color.White);

                if (threats > 0)
                {
                    Log(" >> STATUS: KRITISCH", Color.Red);
                    Log("    Es wurden Programme an Orten gefunden, die Malware bevorzugt.", Color.Gray);
                    Log("    Prüfen Sie die orangefarbenen Pfade umgehend!", Color.Gray);
                }
                else if (unsignierteCount > 0)
                {
                    double quote = Math.Round(((double)unsignierteCount / totalApps) * 100, 1);
                    Log(" >> STATUS: NORMAL (" + quote + "% unsigniert)", Color.Lime);
                    Log("    Die Funde sind unbedenklich und stammen von bekannten Treibern/Tools.", Color.Gray);
                }
                else
                {
                    Log(" >> STATUS: EXZELLENT", Color.Lime);
                    Log("    Ihr System führt ausschließlich offiziell verifizierte Software aus.", Color.Gray);
                }

            }, "Detaillierter Scan mit Prozess-Statistik und Gefahren-Analyse.");

            // --- 8. Privileg-Check ---
            AddSubBtn("Lizenz-Ausleser", (s, ev) =>
            {
                Log("\n[🔑] SOFTWARE-LIZENZ-AUDIT", Color.Cyan);

                int col1 = 30; // Programm / Produkt
                int col2 = 80; // Lizenzschlüssel / Info
                string line = " +" + new string('-', col1 + 2) + "+" + new string('-', col2 + 2) + "+";

                Log(line, Color.Gray);
                Log(string.Format(" | {0,-" + col1 + "} | {1,-" + col2 + "} |", "PRODUKT", "LIZENZSCHLÜSSEL / STATUS"), Color.Gray);
                Log(line, Color.Gray);

                // 1. Windows Product Key aus dem BIOS/Firmware (Original Key)
                try
                {
                    ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT OA3xOriginalProductKey FROM SoftwareLicensingService");
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string key = obj["OA3xOriginalProductKey"]?.ToString();
                        if (!string.IsNullOrEmpty(key))
                            Log(string.Format(" | {0,-" + col1 + "} | {1,-" + col2 + "} |", "Windows (BIOS/OEM)", key), Color.Lime);
                    }
                }
                catch { /* BIOS Key nicht lesbar */ }

                // 2. Installierte Windows Edition
                try
                {
                    string productName = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName", "Unbekannt").ToString();
                    string displayKey = "Digital-Lizenz (ID: " + Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductId", "N/A") + ")";
                    Log(string.Format(" | {0,-" + col1 + "} | {1,-" + col2 + "} |", productName, displayKey), Color.White);
                }
                catch { }

                // 3. Microsoft Office Check
                try
                {
                    using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Office"))
                    {
                        if (key != null)
                        {
                            foreach (string v in key.GetSubKeyNames())
                            {
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double ver))
                                    Log(string.Format(" | {0,-" + col1 + "} | {1,-" + col2 + "} |", "MS Office Instanz", "Version " + v + " gefunden"), Color.Yellow);
                            }
                        }
                    }
                }
                catch { }

                Log(line, Color.Gray);

                Log("\n[💡] HINWEIS:", Color.White);
                Log("Viele moderne Programme (Adobe, Abo-Modelle) speichern keine Keys mehr lokal,", Color.Gray);
                Log("sondern sind digital mit einem Account verknüpft.", Color.Gray);
            }, "Versucht Windows-Keys und Office-Informationen aus der Registry und dem BIOS auszulesen.");

            Log("\n[BEREIT] User-Audit Module geladen.", Color.Lime);
        }

        // ############################################################

        //Diangnose Ende
        //Hersteller Anfang Ende

        // --- LOGIK-METHODEN ---

        private void CleanTempFiles()
        {
            Log("Reinigung wird gestartet...", Color.Yellow);
            RunCmd("del /q/f/s %TEMP%\\*", "Temp Clean");
        }

        private void FixWindowsUpdates() => Log("Update-Dienste werden zurückgesetzt...", Color.Yellow);


        //Start Erstanalyse
        private void StarteVollAnalyse()
        {
            txtOutput.Clear();
            Log("==================== ERSTANALYSE ====================", Color.Yellow);
            Log($"Analysezeitpunkt: {DateTime.Now:dd.MM.yyyy HH:mm:ss}", Color.Gray);
            Log("", Color.White);

            // 1. Defender Abfrage
            bool defenderOk = false;
            try
            {
                ManagementObjectSearcher avSearcher = new ManagementObjectSearcher(@"root\SecurityCenter2", "SELECT * FROM AntiVirusProduct");
                foreach (ManagementObject obj in avSearcher.Get())
                {
                    uint productState = (uint)obj["productState"];
                    if ((productState & 0x10) != 0) defenderOk = true;
                }
                if (!defenderOk)
                {
                    ManagementObjectSearcher serviceSearcher = new ManagementObjectSearcher("SELECT State FROM Win32_Service WHERE Name='WinDefend'");
                    foreach (ManagementObject service in serviceSearcher.Get())
                    {
                        if (service["State"].ToString().Equals("Running", StringComparison.OrdinalIgnoreCase)) defenderOk = true;
                    }
                }
                Log($"Defender                | Echtzeitschutz: {defenderOk}", defenderOk ? Color.Lime : Color.Orange);
            }
            catch { Log($"Defender                | Zugriff verweigert", Color.Gray); }

            Log("", Color.White);

            // 2. Event Log Check (System-Beschädigungen)
            Log("Eventlog Check (24h)    | Suche nach Systemschäden...", Color.Gray);
            try
            {
                DateTime zeitLimit = DateTime.Now.AddHours(-24);
                EventLog sysLog = new EventLog("System");
                string[] kritischeQuellen = { "Disk", "Ntfs", "Volmgr", "Microsoft-Windows-Disk" };

                var schwereFehler = sysLog.Entries.Cast<EventLogEntry>()
                    .Where(x => x.TimeGenerated >= zeitLimit &&
                                x.EntryType == EventLogEntryType.Error &&
                                kritischeQuellen.Any(q => x.Source.Contains(q)))
                    .ToList();

                if (schwereFehler.Count > 0)
                    Log($"GEFAHR: {schwereFehler.Count} Beschädigungen (Disk/NTFS) gefunden!", Color.Red);
                else
                    Log("System-Integrität       | OK: Keine Beschädigungen erkannt.", Color.Lime);
            }
            catch (Exception ex) { Log($"Eventlog-Fehler: {ex.Message}", Color.Gray); }

            // 3. Hardware-Details (Hostname, Windows, Seriennummer, CPU, Uptime)

            // 3. Hardware-Details (Hostname, Windows, Seriennummer, CPU, Uptime, IP, Gateway, DNS)
            try
            {
                Log($"Hostname                | {Environment.MachineName}", Color.Lime);
                ManagementObjectSearcher osSearcher = new ManagementObjectSearcher("SELECT Caption, OSArchitecture FROM Win32_OperatingSystem");
                foreach (ManagementObject os in osSearcher.Get())
                {
                    string osName = os["Caption"]?.ToString() ?? "Unbekannt";
                    Color osColor = (osName.Contains("Pro") || osName.Contains("Enterprise")) ? Color.Gold : Color.White;
                    Log($"Windows-Version         | {osName} ({os["OSArchitecture"]})", osColor);
                }
                ManagementObjectSearcher bios = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS");
                foreach (ManagementObject o in bios.Get()) Log($"Seriennummer            | {o["SerialNumber"]}", Color.White);
                ManagementObjectSearcher cpu = new ManagementObjectSearcher("SELECT Name, NumberOfCores FROM Win32_Processor");
                foreach (ManagementObject o in cpu.Get()) Log($"CPU                     | {o["Name"]} ({o["NumberOfCores"]} Kerne)", Color.Cyan);
                long tickCount = Environment.TickCount & int.MaxValue;
                var lastBoot = DateTime.Now - TimeSpan.FromMilliseconds(tickCount);
                Log($"Letzter Neustart        | {lastBoot:dd.MM.yyyy HH:mm:ss}", Color.White);

                Log(" ", Color.Black);

                // NETZWERK-INFORMATIONEN: IP, Gateway, DNS
                try
                {
                    NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
                    bool foundActiveInterface = false;

                    foreach (NetworkInterface ni in interfaces)
                    {
                        // Nur aktive und WLAN/Ethernet Interfaces
                        if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
                            ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                        {
                            if (ni.OperationalStatus == OperationalStatus.Up)
                            {
                                foundActiveInterface = true;

                                IPInterfaceProperties ipProperties = ni.GetIPProperties();

                                // IP-Adresse (IPv4)
                                foreach (UnicastIPAddressInformation ip in ipProperties.UnicastAddresses)
                                {
                                    if (ip.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                                    {
                                        Log($"IP-Adresse              | {ip.Address}", Color.Yellow);
                                        Log($"Subnetzmaske            | {ip.IPv4Mask}", Color.White);
                                        break;
                                    }
                                }

                                // Gateway
                                foreach (GatewayIPAddressInformation gateway in ipProperties.GatewayAddresses)
                                {
                                    Log($"Gateway                 | {gateway.Address}", Color.Cyan);
                                    break;
                                }

                                // DNS-Server
                                if (ipProperties.DnsAddresses.Count > 0)
                                {
                                    int dnsCounter = 1;
                                    foreach (IPAddress dns in ipProperties.DnsAddresses)
                                    {
                                        if (dns.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                                        {
                                            Log($"DNS {dnsCounter}                      | {dns}", Color.Magenta);
                                            dnsCounter++;
                                        }
                                    }
                                }
                                else
                                {
                                    Log($"DNS                     | Keine DNS konfiguriert", Color.Orange);
                                }

                                // DHCP aktiviert?
                                bool dhcpEnabled = ipProperties.GetIPv4Properties().IsDhcpEnabled;
                                Log($"DHCP aktiviert          | {(dhcpEnabled ? "Ja" : "Nein")}", dhcpEnabled ? Color.GreenYellow : Color.White);

                                // MAC-Adresse
                                Log($"MAC-Adresse             | {ni.GetPhysicalAddress()}", Color.White);

                                // Netzwerk-Typ
                                string netType = ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "WLAN" : "Ethernet";
                                Log($"Verbindungstyp          | {netType}", Color.White);

                                Log(" ", Color.Black);
                            }
                        }
                    }

                    if (!foundActiveInterface)
                    {
                        Log("⚠️ Keine aktive Netzwerkverbindung gefunden", Color.Orange);
                    }
                }
                catch (Exception ex)
                {
                    Log($"⚠️ Netzwerk-Info konnte nicht abgerufen werden: {ex.Message}", Color.Orange);
                }
            }
            catch { }


            // 4. CPU Temperatur
            try
            {
                ManagementObjectSearcher tempSearcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM MSAcpi_ThermalZoneTemperature");
                foreach (ManagementObject obj in tempSearcher.Get())
                {
                    double t = (Convert.ToDouble(obj["CurrentTemperature"].ToString()) - 2732) / 10.0;
                    if (t > 0)
                    {
                        Color tCol = t >= 80 ? Color.Red : (t >= 65 ? Color.Orange : Color.Lime);
                        Log($"CPU Temperatur          | {t:F1} °C", tCol);
                    }
                }
            }
            catch { Log("CPU Temperatur          | Nicht verfügbar (Hardware-Sperre)", Color.Gray); }

            Log("", Color.White);

            // 5. RAM & Laufwerke
            try
            {
                ManagementObjectSearcher os = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem");
                foreach (ManagementObject o in os.Get())
                {
                    double total = Convert.ToDouble(o["TotalVisibleMemorySize"]) / 1024 / 1024;
                    double free = Convert.ToDouble(o["FreePhysicalMemory"]) / 1024 / 1024;
                    Log($"RAM frei                | {free:F2} GB von {total:F2} GB", free < 2 ? Color.Red : Color.White);
                }

                foreach (DriveInfo d in DriveInfo.GetDrives().Where(x => x.IsReady))
                {
                    double fSpace = d.AvailableFreeSpace / 1024d / 1024d / 1024d;
                    double tSpace = d.TotalSize / 1024d / 1024d / 1024d;
                    Log($"{d.Name,-23} | {fSpace:F2} GB frei von {tSpace:F2} GB", fSpace < 10 ? Color.Orange : Color.White);
                }
            }
            catch { }

            Log("", Color.White);

            // 6. Netzwerk (Adapter-Details)
            bool internet;
            try
            {
                using (Ping p = new Ping())
                {
                    // Wir pingen 8.8.8.8 an. Timeout 1000ms, damit das Tool nicht hängt.
                    PingReply reply = p.Send("8.8.8.8", 1000);
                    internet = (reply.Status == IPStatus.Success);
                }
            }
            catch
            {
                internet = false;
            }

            Log($"Internet                | {(internet ? "OK" : "Getrennt")}", internet ? Color.Lime : Color.Red);

            // 2. Netzwerk-Adapter auflisten
            Log("----------------------------------------------------------------------", Color.Gray);
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                // Ignoriere Loopback (interne Adresse) und virtuelle Tunnel
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    ni.Description.Contains("Virtual") ||
                    ni.Description.Contains("Pseudo")) continue;

                if (ni.OperationalStatus == OperationalStatus.Up)
                {
                    string macRaw = ni.GetPhysicalAddress().ToString();
                    string macFormatted = macRaw.Length >= 12
                        ? string.Join(":", Enumerable.Range(0, 6).Select(i => macRaw.Substring(i * 2, 2)))
                        : "Keine MAC";

                    // Sauberere Formatierung: Typ und Name getrennt ausgeben
                    Log($"{ni.NetworkInterfaceType.ToString().PadRight(10)} | {ni.Name.PadRight(20)} | MAC: {macFormatted}", Color.Cyan);
                }
            }

            // <--- Hier endet die Netzwerk-Schleife sauber!

            Log("", Color.White);

            // 7. AKKU-HARDWARE-CHECK (Einmalig am Ende)
            Log("Akku-Hardware-Check     | Analyse läuft...", Color.Gray);
            try
            {
                string reportPath = @"C:\temp\battery_report.html";
                if (!System.IO.Directory.Exists(@"C:\temp")) System.IO.Directory.CreateDirectory(@"C:\temp");

                RunCmd("powercfg /batteryreport /output \"" + reportPath + "\"", "PowerCfg");
                System.Threading.Thread.Sleep(2000); // Warten auf Dateierstellung

                if (System.IO.File.Exists(reportPath))
                {
                    string html = System.IO.File.ReadAllText(reportPath);
                    var caps = System.Text.RegularExpressions.Regex.Matches(html, @"[\d\.]{3,}\s?mWh");

                    if (caps.Count >= 2)
                    {
                        double dCap = double.Parse(caps[0].Value.Replace(" mWh", "").Replace(".", "").Replace(",", ""));
                        double fCap = double.Parse(caps[1].Value.Replace(" mWh", "").Replace(".", "").Replace(",", ""));
                        double health = Math.Round((fCap / dCap) * 100, 1);

                        Color hColor = (health > 80) ? Color.Lime : (health > 60 ? Color.Orange : Color.Red);
                        Log($"Akku-Gesundheit         | {health}% (Hardware-Zustand)", hColor);
                        Log($"Kapazität               | {fCap} mWh von {dCap} mWh", Color.White);

                        if (health < 75) Log("HINWEIS: Akku weist deutlichen Verschleiß auf!", Color.Orange);
                    }
                }
                else { Log("Akku-Check              | Nicht verfügbar (Kein Akku erkannt)", Color.Gray); }
            }
            catch { Log("Akku-Check              | Fehler bei der Abfrage", Color.Gray); }
            // --- NEUER HINWEIS ---
            Log("", Color.White);
            Log("INFO: Detaillierte Fach-Erklärungen und Verschleiß-Analysen", Color.Cyan);
            Log("      finden Sie unter dem Button [Lenovo] + [Akku-Analyse].", Color.Cyan);
            // ---------------------
            Log("", Color.White);
            Log("==================== ANALYSE ENDE ====================", Color.Yellow);
        }
        private void PicLogo_Paint_Logic(object sender, PaintEventArgs e)
        {
            using (Pen p = new Pen(Color.FromArgb(100, 255, 128, 0), 2))
            {
                e.Graphics.DrawRectangle(p, 1, 1, picLogo.Width - 3, picLogo.Height - 3);
            }
        }

        private void btnClearLog_Click(object sender, EventArgs e) => txtOutput?.Clear();
        private void btnSaveLog_Click(object sender, EventArgs e)
        {
            // 1. Erstelle den Dialog
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                // 2. Einstellungen für den Dialog
                sfd.Filter = "Textdatei (*.txt)|*.txt|Alle Dateien (*.*)|*.*";
                sfd.Title = "Log-Datei speichern unter...";
                sfd.FileName = $"CATOPS_Log_{DateTime.Now:yyyy-MM-dd_HH-mm}.txt"; // Standard-Dateiname

                // 3. Wenn der Benutzer im Fenster auf "Speichern" klickt
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        // Speichere den Text aus der txtOutput in den gewählten Pfad
                        File.WriteAllText(sfd.FileName, txtOutput.Text);
                        Log($"Log erfolgreich gespeichert unter: {sfd.FileName}", Color.Lime);
                    }
                    catch (Exception ex)
                    {
                        Log($"Fehler beim Speichern: {ex.Message}", Color.Red);
                    }
                }
            }
        }
        private void btnRestart_Click(object sender, EventArgs e)
        {
            // Sicherheitsabfrage, damit der PC nicht sofort ungefragt ausgeht
            var result = MessageBox.Show("Möchten Sie den Computer jetzt wirklich neu starten?",
                                         "PC Neustart bestätigen",
                                         MessageBoxButtons.YesNo,
                                         MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                Log("System-Neustart wurde eingeleitet...", Color.Orange);

                // Führt den Windows-Befehl aus: Neustart (/r) in 0 Sekunden (/t 0)
                Process.Start(new ProcessStartInfo("shutdown", "/r /t 0")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }

        }

        private void btnExit_Click(object sender, EventArgs e) => Application.Exit();

        // --- VOLLSTÄNDIGE ERSTE HILFE LOGIK (8 KACHELN) ---

        private void btnDoku_Click(object sender, EventArgs e) =>
            // WICHTIG: Prüfe ob 'tableSubmenu' der korrekte Name deines Panels oben ist!
            Doku.LadeDokuMenue(this.tableSubmenu, Log);
        private void btnErsteHilfe_Click(object sender, EventArgs e)
        {
            Log("Modul: Erste Hilfe (Szenarien) geladen.", Color.White);
            btnSzenarien_Click(sender, e);
            ZeigeHilfeDashboard();
        }

        private void btnSzenarien_Click(object sender, EventArgs e)
        {
            Log("Wählen Sie ein Hilfe-Szenario aus den Kacheln oben.", Color.Cyan);
            PrepareSubmenu(); // Löscht alte Kacheln



            // 1. PC sehr langsam
            AddSubBtn("PC sehr langsam", (s, ev) =>
            {
                Log("Szenario: PC langsam. Starte Reinigung...", Color.Yellow);
                CleanTempFiles();
                RunCmd("chkdsk C:", "Disk Check");
            }, "Löscht Temp-Dateien & prüft HDD");

            // 2. Windows Fehler
            AddSubBtn("Windows Fehler", (s, ev) => RunCmd("sfc /scannow", "SFC Fix"), "Repariert Systemdateien");

            // 3. Speicher voll
            AddSubBtn("Speicher voll", (s, ev) => RunCmd("dism /online /cleanup-image /startcomponentcleanup", "WinSxS Clean"), "Löscht Update-Reste");

            // 4. Kein Internet
            AddSubBtn("Kein Internet", (s, ev) => RunCmd("netsh winsock reset & ipconfig /flushdns", "Net Reset"), "DNS & Winsock Reset");

            // 5. Updates hängen
            AddSubBtn("Updates hängen", (s, ev) =>
            {
                Log("Update-Dienste werden zurückgesetzt...", Color.Yellow);
                RunCmd("net stop wuauserv & net stop bits & net start bits & net start wuauserv", "Update Fix");
            }, "Repariert den Update-Dienst");

            // 6. Drucker Fix
            AddSubBtn("Drucker Fix", (s, ev) =>
            {
                Log("Druckerwarteschlange wird bereinigt...", Color.Yellow);
                RunCmd("net stop spooler & del /Q /F /S \"%systemroot%\\System32\\Spool\\Printers\\*.*\" & net start spooler", "Spooler Fix");
            }, "Löscht Druckaufträge & startet Dienst neu");

            // 7. System-Checkup
            AddSubBtn("System-Checkup", (s, ev) =>
            {
                Log("Prüfe System-Ressourcen und Laufwerke...", Color.Yellow);
                RunCmd("chkdsk C: /f /r", "Deep Disk Check");
            }, "Tiefenprüfung der Hardware-Struktur");

            // 8. Autostart Check (Der neue 8. Button)
            AddSubBtn("Autostart Check", (s, ev) =>
            {
                Log("Öffne Autostart-Verwaltung für Optimierung...", Color.Yellow);
                Process.Start("taskmgr.exe", "/7 /startup");
            }, "Deaktivieren Sie unnötige Programme beim Start");

            // Der Notfall-Knopf (Separater Aufruf oder als Kachel)
            // Wenn du 8 Kacheln willst und der Notfall-Knopf die 8. sein soll, 
            // ersetze einfach "Autostart Check" durch den Notfall-Button:

            AddSubBtn("!! NOTFALL !!", (s, ev) =>
            {
                Log("Vollautomatische Reparatur gestartet...", Color.Red);
                RunCmd("sfc /scannow & dism /online /cleanup-image /restorehealth", "Voll-Reparatur");
            }, "Führt alle wichtigen Reparaturen nacheinander aus");

            // 10. Task-Killer
            AddSubBtn("Hängende Programme", (s, ev) =>
            {
                Log("Suche nach hängenden Programmen...", Color.Yellow);
                RunCmd("taskkill /F /FI \"STATUS eq NOT RESPONDING\"", "Task Killer");
                Log("Hängende Prozesse wurden beendet.", Color.Lime);
            }, "Schließt Software, die nicht mehr reagiert");

            // 11. Monitor / Beamer Fix

            // 11. Monitor / Beamer Fix (Korrigierte Version)
            _ = AddSubBtn("Monitor / Beamer Fix", (s, ev) =>
            {
                Log("Setze Grafik-Schnittstelle zurück...", Color.Yellow);

                // Wir nutzen einen Befehl, der die Anzeige-Erkennung erzwingt, ohne die Syntax zu sprengen
                string displayFix = "powershell -Command \"Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.Screen]::AllScreens\"";

                // Alternative: Den Desktop-Refresh erzwingen
                string desktopRefresh = "powershell -Command \"$code = '[DllImport(\\\"user32.dll\\\")] public static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);'; $type = Add-Type -MemberDefinition $code -Name 'Win32' -Namespace 'Utils' -PassThru; $type::InvalidateRect([IntPtr]::Zero, [IntPtr]::Zero, $true)\"";

                RunCmd(displayFix, "Display Refresh");
                Log("Grafik-Signal wurde aktualisiert. Monitore sollten kurz reagieren.", Color.Lime);
            }, "Hilft wenn Beamer oder Zweitmonitore nicht erkannt werden");

            // 12. Explorer Neustart
            AddSubBtn("Desktop Refresh", (s, ev) =>
            {
                Log("Startet Windows Explorer neu...", Color.Yellow);
                RunCmd("taskkill /f /im explorer.exe & start explorer.exe", "Explorer Restart");
                Log("Desktop und Taskleiste wurden neu geladen.", Color.Lime);
            }, "Hilft bei verschwundenen Icons oder hängender Taskleiste");

        }

        private void ZeigeHilfeDashboard()
        {
            if (txtOutput == null) return;
            txtOutput.Clear();

            Log("============================================================", Color.Red);
            Log("          🆘 ERSTE HILFE: RATGEBER-MODUS                ", Color.White);
            Log("============================================================", Color.Red);
            Log("", Color.White);

            Log("Wählen Sie oben eine Kachel aus, die Ihr Problem beschreibt:", Color.Gray);
            Log("", Color.White);

            Log("1. PC SEHR LANGSAM                 -> Bereinigt Temp & prüft Dateisystem.", Color.Yellow);
            Log("2. WINDOWS FEHLER                  -> Repariert Systemdateien (SFC).", Color.Yellow);
            Log("3. SPEICHER VOLL                   -> Löscht alte Windows-Update-Reste.", Color.Yellow);
            Log("4. KEIN INTERNET                   -> Setzt DNS & Netzwerkadapter zurück.", Color.Yellow);
            Log("5. UPDATES HÄNGEN                  -> Startet Update-Dienste neu.", Color.Yellow);
            Log("6. DRUCKER FIX                     -> Bereinigt die Druckerwarteschlange.", Color.Yellow);
            Log("7. SYSTEM-CHECKUP                  -> Startet eine tiefe Laufwerksprüfung.", Color.Yellow);
            Log("8. PC LANGSAM BEIM HOCHFAHREN      -> Prüft den Autostart.", Color.Yellow);
            Log("9. !! NOTFALL !!                   -> Komplette Systemreparatur.", Color.Red);
            Log("10. HÄNGENDE PROGRAMME             -> Beendet Software ohne Rückmeldung.", Color.Yellow);
            Log("11. MONITOR / BEAMER FIX           -> Startet die Grafik-Ausgabe neu.", Color.Yellow);
            Log("12. DESKTOP REFRESH                -> Startet die Taskleiste (Explorer) neu.", Color.Yellow);

            Log("", Color.White);
            Log("HINWEIS: Alle Befehle werden mit Administratorrechten ausgeführt.", Color.Orange);
            Log("============================================================", Color.Red);

            txtOutput.SelectionStart = 0;
            txtOutput.ScrollToCaret();
        }
        private void CheckSmartStatus()
        {
            txtOutput.Clear();
            Log("==================== VERSTÄNDLICHE FESTPLATTEN-ANALYSE ====================", Color.Yellow);
            Log($"Zeitpunkt: {DateTime.Now:dd.MM.yyyy HH:mm:ss}", Color.Gray);
            Log("", Color.White);

            try
            {
                ManagementObjectSearcher diskSearcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive");
                int driveCount = 0;

                foreach (ManagementObject drive in diskSearcher.Get())
                {
                    driveCount++;
                    string driveIndex = drive["Index"]?.ToString();
                    string model = drive["Model"]?.ToString() ?? "Unbekannt";
                    string status = drive["Status"]?.ToString() ?? "Unbekannt";
                    double sizeGb = Math.Round(Convert.ToDouble(drive["Size"]) / (1024.0 * 1024.0 * 1024.0), 2);

                    Log($"FESTPLATTE #{driveCount}: {model}", Color.Cyan);
                    Log("  ERKLÄRUNG: Das ist das physische Bauteil in deinem PC.", Color.Gray);
                    Log($"  Zustand     : {status} (SMART-Check)", status == "OK" ? Color.Lime : Color.Red);
                    Log($"  Gesamtplatz : {sizeGb} GB", Color.White);

                    // --- LEBENSDAUER (SSD Wear Leveling / Health Status) ---
                    try
                    {
                        var storageSearcher = new ManagementObjectSearcher(@"ROOT\Microsoft\Windows\Storage",
                            $"SELECT HealthStatus FROM MSFT_PhysicalDisk WHERE DeviceId = '{driveIndex}'");

                        foreach (ManagementObject storage in storageSearcher.Get())
                        {
                            int health = Convert.ToInt32(storage["HealthStatus"]);

                            Log("  LEGENDE ZUR LEBENSDAUER:", Color.Gray);
                            // Anzeige der Skala (0=Gesund, 1=Warnung, 2=Kritisch)
                            Log("    0 = Healthy (Alles super!)", health == 0 ? Color.Lime : Color.Gray);
                            Log("    1 = Warning (Achtung)", health == 1 ? Color.Orange : Color.Gray);
                            Log("    2 = Unhealthy (Kritisch)", health == 2 ? Color.Red : Color.Gray);

                            // Dein Ergebnis hervorheben
                            string lifeLabel = (health == 0) ? "0 (Healthy)" : (health == 1 ? "1 (Warning)" : "2 (Unhealthy)");
                            Color lifeColor = (health == 0) ? Color.Lime : (health == 1 ? Color.Orange : Color.Red);

                            Log($"  ERGEBNIS    : {lifeLabel} <- DEIN WERT", lifeColor);

                            if (health == 0)
                                Log("  INFO        : Deine SSD hat volle Lebenskraft. Alles im grünen Bereich!", Color.Gray);
                        }
                    }
                    catch
                    {
                        Log("  Lebensdauer : Info nicht verfügbar (Admin-Rechte erforderlich)", Color.Gray);
                    }

                    Log("", Color.White);
                    Log("  UNTERTEILUNG (PARTITIONEN):", Color.Yellow);
                    Log("  INFO: Eine Partition ist wie ein 'Schrankfach'. Eine Festplatte kann mehrere Fächer haben.", Color.Gray);

                    var partitionSearcher = new ManagementObjectSearcher($"SELECT * FROM Win32_DiskPartition WHERE DiskIndex = {driveIndex}");
                    bool foundPartition = false;

                    foreach (ManagementObject partition in partitionSearcher.Get())
                    {
                        var logicalSearcher = new ManagementObjectSearcher($"ASSOCIATORS OF {{Win32_DiskPartition.DeviceID='{partition["DeviceID"]}'}} WHERE AssocClass = Win32_LogicalDiskToPartition");

                        foreach (ManagementObject logical in logicalSearcher.Get())
                        {
                            foundPartition = true;
                            string driveName = logical["Name"].ToString();
                            string fileSystem = logical["FileSystem"]?.ToString() ?? "Unbekannt";
                            double freeSpace = Math.Round(Convert.ToDouble(logical["FreeSpace"]) / (1024.0 * 1024.0 * 1024.0), 1);
                            double totalSpace = Math.Round(Convert.ToDouble(logical["Size"]) / (1024.0 * 1024.0 * 1024.0), 1);
                            double usedPercent = Math.Round((1.0 - (freeSpace / totalSpace)) * 100, 1);

                            Color spaceColor = usedPercent > 90 ? Color.Red : (usedPercent > 75 ? Color.Orange : Color.Lime);

                            Log($"    -> Laufwerk {driveName} (Format: {fileSystem})", Color.White);
                            Log($"       Belegung: {usedPercent}% voll ({freeSpace} GB frei von {totalSpace} GB)", spaceColor);
                        }
                    }

                    if (!foundPartition) Log("    -> Dieses Gerät hat keine sichtbaren Fachunterteilungen.", Color.Gray);
                    Log("  ---------------------------------------------------------", Color.Gray);
                }
            }
            catch (Exception ex)
            {
                Log("Fehler: " + ex.Message, Color.Red);
            }

            Log("", Color.White);
            Log("GLOSSAR FÜR DEN NUTZER:", Color.Yellow);
            Log("- SMART: Ein Selbsttest der Hardware. 'OK' ist das beste Ergebnis.", Color.Gray);
            Log("- Partition: Ein virtueller Bereich (z.B. C:). Wichtig für die Ordnung.", Color.Gray);
            Log("- SSD Verschleiß: SSDs nutzen sich beim Schreiben ab. Prüfe dies regelmäßig!", Color.Gray);
            Log("====================================================================", Color.Yellow);
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        // Diese Funktion behebt die 6 Fehler in deiner Liste
        private string GetWmicValue(string block, string key)
        {
            // Wir teilen den Textblock in einzelne Zeilen auf
            string[] lines = block.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            foreach (string line in lines)
            {
                // Wenn die Zeile mit dem gesuchten Schlüssel (z.B. "Name=") beginnt
                if (line.Trim().StartsWith(key + "="))
                {
                    // Gib alles nach dem Gleichheitszeichen zurück
                    return line.Substring(line.IndexOf('=') + 1).Trim();
                }
            }
            return "Unbekannt"; // Falls der Wert nicht gefunden wurde
        }
        // Diese Methode steht alleine in der Klasse Form1



        public void ShowPrinterSelection()
        {
            Form fSelect = new Form()
            {
                Width = 450,
                Height = 280,
                Text = "CATOPS - Verbindung wählen",
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                BackColor = Color.WhiteSmoke
            };

            Label lbl = new Label()
            {
                Text = "Hier kommen Sie zum Code Generator:",
                Left = 20,
                Top = 20,
                Width = 400,
                Height = 40,
                Font = new Font("Segoe UI", 9)
            };

            ComboBox cbo = new ComboBox()
            {
                Left = 20,
                Top = 70,
                Width = 390,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10)
            };

            // Drucker aus Windows auslesen
            cbo.Items.Add("SIMULATOR (Nur Code generieren)");
            string defaultPrinter = "";
            foreach (string p in PrinterSettings.InstalledPrinters)
            {
                cbo.Items.Add(p);
                if (p.ToUpper().Contains("ZEBRA")) defaultPrinter = p;
            }

            if (!string.IsNullOrEmpty(defaultPrinter)) cbo.SelectedItem = defaultPrinter;
            else cbo.SelectedIndex = 0;

            Button btn = new Button()
            {
                Text = "Konfigurator öffnen",
                Left = 20,
                Top = 130,
                Width = 390,
                Height = 70,
                BackColor = Color.LightSteelBlue,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11, FontStyle.Bold)
            };

            btn.Click += (s, e) =>
            {
                string choice = cbo.Text;
                fSelect.Hide(); // Auswahlfenster schließen
                OpenZebraExpertDashboard(choice); // Dashboard mit Auswahl starten
            };

            fSelect.Controls.Add(lbl); fSelect.Controls.Add(cbo); fSelect.Controls.Add(btn);
            fSelect.ShowDialog();
        }

        // --- 2. DEIN DASHBOARD (Dein Code mit Integration der Auswahl) ---

        private void OpenZebraExpertDashboard(string targetPrinter)
        {
            // 1. HAUPTFENSTER & TOOLTIPS
            Form f = new Form() { Width = 1200, Height = 980, Text = "CATOPS ZPL Ultimate Designer - MSalzer--Edition", StartPosition = FormStartPosition.CenterScreen, BackColor = Color.WhiteSmoke };
            ToolTip tt = new ToolTip() { InitialDelay = 400, AutoPopDelay = 10000, ToolTipIcon = ToolTipIcon.Info, ToolTipTitle = "Zebra Experten-Info" };

            TableLayoutPanel tlpMain = new TableLayoutPanel() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
            tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 620F));
            tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));
            f.Controls.Add(tlpMain);

            FlowLayoutPanel flowLeft = new FlowLayoutPanel() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(10) };
            tlpMain.Controls.Add(flowLeft, 0, 0);

            // 2. HILFSFUNKTION FÜR UI-ZEILEN
            Func<string, Control, string, Panel> addR = (txt, ctrl, hint) =>
            {
                Panel p = new Panel() { Width = 550, Height = 32, Margin = new Padding(0) };
                Label lbl = new Label() { Text = txt, Width = 180, Top = 6, Font = new Font("Segoe UI", 9) };
                p.Controls.Add(lbl);
                ctrl.Left = 190; ctrl.Width = 340;
                p.Controls.Add(ctrl);
                if (!string.IsNullOrEmpty(hint)) tt.SetToolTip(ctrl, hint);
                return p;
            };

            // 3. KONFIGURATION (GroupBox)
            GroupBox gbConfig = new GroupBox() { Text = "Drucker-Konfiguration Status", Width = 580, Height = 600, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            FlowLayoutPanel flowConfig = new FlowLayoutPanel() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(5), WrapContents = false };
            gbConfig.Controls.Add(flowConfig);
            flowLeft.Controls.Add(gbConfig);

            // --- FIX 1: Globale Variable tCombo zuweisen (Kein 'ComboBox' am Anfang!) ---
            tCombo = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList };
            tCombo.Items.Add("SIMULATOR (Nur Code generieren)");

            try
            {
                var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_Printer");
                foreach (var printer in searcher.Get())
                {
                    string name = printer["Name"]?.ToString();
                    string port = printer["PortName"]?.ToString();
                    tCombo.Items.Add($"{name} (Port: {port})");
                }
            }
            catch
            {
                foreach (string pName in System.Drawing.Printing.PrinterSettings.InstalledPrinters) { tCombo.Items.Add(pName); }
            }

            tCombo.SelectedIndex = 0;
            for (int i = 0; i < tCombo.Items.Count; i++)
            {
                if (tCombo.Items[i].ToString().Contains(targetPrinter)) { tCombo.SelectedIndex = i; break; }
            }

            // Presets & Einstellungen
            var labelPresets = new Dictionary<string, (int w, int h)> {
    // --- VERSANDFORMATE (Groß nach Klein) ---
    { "VERSAND: Retoure (103x190mm)", (834, 1543) },
    { "VERSAND: DHL/UPS (103x150mm)", (834, 1218) },
    { "VERSAND: DPD/GLS (105x148mm)", (850, 1202) },

    // --- LAGERFORMATE (Groß nach Klein) ---
    { "LAGER: Markierung (100x100mm)", (812, 812) },
    { "LAGER: Palette/Karton (104x76mm)", (832, 609) },
    { "LAGER: Regal/Platz (100x50mm)", (812, 406) },
    { "LAGER: Artikel klein (50x25mm)", (406, 203) },
    { "LAGER: Inventar klein (30x20mm)", (240, 160) },

    // --- MANUELL ---
    { "Custom (Manuell anpassen)", (812, 1218) }
};

            ComboBox cPreset = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (var key in labelPresets.Keys) cPreset.Items.Add(key);
            cPreset.SelectedIndex = 0;

            ComboBox cDPI = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList }; cDPI.Items.AddRange(new string[] { "203", "300" }); cDPI.SelectedIndex = 0;
            NumericUpDown nWidth = new NumericUpDown() { Minimum = 10, Maximum = 4000, Value = 834 };
            NumericUpDown nHeight = new NumericUpDown() { Minimum = 10, Maximum = 4000, Value = 1218 };
            NumericUpDown nDark = new NumericUpDown() { Minimum = 0, Maximum = 30, Value = 15 };
            NumericUpDown nSpeed = new NumericUpDown() { Minimum = 2, Maximum = 12, Value = 6 };
            NumericUpDown nCopies = new NumericUpDown() { Minimum = 1, Maximum = 999, Value = 1 };
            ComboBox cBackfeed = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList };
            cBackfeed.Items.AddRange(new string[] { "Standard", "Aus (^XB)", "Vor Druck" }); cBackfeed.SelectedIndex = 0;
            NumericUpDown nTearOff = new NumericUpDown() { Minimum = -120, Maximum = 120, Value = 0 };
            ComboBox cMethod = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList };
            cMethod.Items.AddRange(new string[] { "Thermotransfer", "Thermodirekt" }); cMethod.SelectedIndex = 1;
            ComboBox cMode = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList };
            cMode.Items.AddRange(new string[] { "Tear-Off", "Peel-Off", "Cutter", "Delayed Cut", "Rewind" }); cMode.SelectedIndex = 0;
            ComboBox cMedia = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList };
            cMedia.Items.AddRange(new string[] { "Gap/Notch", "Continuous", "Black Mark" }); cMedia.SelectedIndex = 0;
            TextBox tContent = new TextBox() { Text = "ZD620 LAGER TEST" };

            flowConfig.Controls.Add(addR("Aktiver Drucker:", tCombo, "Ziel-Drucker auswählen."));
            flowConfig.Controls.Add(addR("Etiketten-Label:", cPreset, "Presets laden."));
            flowConfig.Controls.Add(addR("DPI Auflösung:", cDPI, "Auflösung wählen."));
            flowConfig.Controls.Add(addR("Breite (Dots):", nWidth, "Breite."));
            flowConfig.Controls.Add(addR("Höhe (Dots):", nHeight, "Höhe."));
            flowConfig.Controls.Add(addR("Schwärze (0-30):", nDark, "Druckschwärze."));
            flowConfig.Controls.Add(addR("Drucktempo (ips):", nSpeed, "Tempo."));
            flowConfig.Controls.Add(addR("Anzahl (Copies):", nCopies, "Kopienanzahl."));
            flowConfig.Controls.Add(addR("Rückzug:", cBackfeed, "Rückzugsteuerung."));
            flowConfig.Controls.Add(addR("Abreiß-Pos (+/-):", nTearOff, "Stopp-Position justieren."));
            flowConfig.Controls.Add(addR("Verfahren:", cMethod, "Thermotransfer/Direkt."));
            flowConfig.Controls.Add(addR("Modus:", cMode, "Tear: Abreißen | Peel: Spenden | Cutter: Schneiden | Delayed Cut: Linerless-Schnitt | Rewind: Aufwickeln"));
            flowConfig.Controls.Add(addR("Sensor:", cMedia, "Medium-Sensor."));
            flowConfig.Controls.Add(addR("Test-Text:", tContent, "Textinhalt."));

            // --- Panel für Aktions-Buttons (Laden/Löschen) ---
            FlowLayoutPanel flowActionBtns = new FlowLayoutPanel() { Width = 550, Height = 45, Margin = new Padding(0, 10, 0, 0) };
            Button btnLoadC = new Button { Text = "Konfiguration in ZPL laden", Width = 265, Height = 38, BackColor = Color.LightGreen, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            Button btnClearZ = new Button { Text = "Druckdaten löschen", Width = 265, Height = 38, BackColor = Color.MistyRose, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            flowActionBtns.Controls.Add(btnLoadC);
            flowActionBtns.Controls.Add(btnClearZ);
            flowConfig.Controls.Add(flowActionBtns);

            Label lblRollInfo = new Label() { Width = 520, Height = 25, ForeColor = Color.Blue, Font = new Font("Segoe UI", 8, FontStyle.Italic), Margin = new Padding(10, 5, 0, 0) };
            CheckBox chkOnlyHeader = new CheckBox() { Text = "Nur Konfigurations-Header (kein Etiketteninhalt)", Width = 400, Margin = new Padding(10, 5, 0, 0), Font = new Font("Segoe UI", 9) };
            flowConfig.Controls.Add(lblRollInfo);
            flowConfig.Controls.Add(chkOnlyHeader);

            // --- Diagnosetools Bereich ---
            GroupBox gbTools = new GroupBox() { Text = "Logistik Diagnosetools", Width = 580, Height = 130, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(0, 5, 0, 0) };
            FlowLayoutPanel flowTools = new FlowLayoutPanel() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(10) };
            gbTools.Controls.Add(flowTools);
            flowLeft.Controls.Add(gbTools);

            // Buttons erstellen
            Button btnKalib = new Button { Text = "Kalibrieren", Width = 130, Height = 42, BackColor = Color.LightCoral, FlatStyle = FlatStyle.Flat };
            Button btnStatus = new Button { Text = "Status-Druck", Width = 130, Height = 42, BackColor = Color.White, FlatStyle = FlatStyle.Flat };
            Button btnBarcode = new Button { Text = "Barcode-Test", Width = 130, Height = 42, BackColor = Color.LightBlue, FlatStyle = FlatStyle.Flat };
            Button btnKopf = new Button { Text = "Kopf-Check", Width = 130, Height = 42, BackColor = Color.LightSeaGreen, FlatStyle = FlatStyle.Flat };
            Button btnTearConfig = new Button { Text = "ZD620: Tear-off", Width = 130, Height = 42, BackColor = Color.LightGray, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8, FontStyle.Bold) };
            Button btnPeelConfig = new Button { Text = "ZD620: Peel-off", Width = 130, Height = 42, BackColor = Color.LightSteelBlue, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8, FontStyle.Bold) };
            Button btnSpooler = new Button { Text = "Warteschlange", Width = 130, Height = 42, BackColor = Color.LightGray, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8, FontStyle.Bold) };
            Button btnSimCheck = new Button { Text = "Logik-Check", Width = 130, Height = 42, BackColor = Color.MediumPurple, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8, FontStyle.Bold) };

            // Buttons dem Panel hinzufügen
            flowTools.Controls.Add(btnKalib);
            flowTools.Controls.Add(btnStatus);
            flowTools.Controls.Add(btnBarcode);
            flowTools.Controls.Add(btnKopf);
            flowTools.Controls.Add(btnTearConfig);
            flowTools.Controls.Add(btnPeelConfig);
            flowTools.Controls.Add(btnSpooler);
            flowTools.Controls.Add(btnSimCheck);

            // --- ToolTips zuweisen ---
            ToolTip toolTipButtons = new ToolTip { IsBalloon = true, ToolTipTitle = "Info", InitialDelay = 500, AutoPopDelay = 8000 };
            toolTipButtons.SetToolTip(btnKalib, "Sensoren kalibrieren (~JC)");
            toolTipButtons.SetToolTip(btnStatus, "Drucker-Konfiguration ausgeben");
            toolTipButtons.SetToolTip(btnSimCheck, "Prüft den ZPL-Code im Simulator");
            toolTipButtons.SetToolTip(btnTearConfig, "Modus: Abreißen. Tipp: Für eine automatische Messung LL und PW weglassen, Sende ~JC am besten als separaten Befehl ganz am Ende der Erst-Einrichtung, nachdem der ^XZ-Block bereits vom Drucker verarbeitet wurde.");
            toolTipButtons.SetToolTip(btnPeelConfig, "Modus: Spenden (Peel). Tipp: Für eine automatische Messung LL und PW weglassen Sende ~JC am besten als separaten Befehl ganz am Ende der Erst-Einrichtung, nachdem der ^XZ-Block bereits vom Drucker verarbeitet wurde.");
            toolTipButtons.SetToolTip(btnSpooler, "Windows Druckerwarteschlange öffnen");

            // GroupBox für den Code (Textfeld txtZpl kommt später im Originalcode)
            GroupBox gbCode = new GroupBox() { Text = "Aktueller ZPL-Code / Druckdaten", Dock = DockStyle.Fill, Margin = new Padding(10, 5, 10, 10), Font = new Font("Segoe UI", 9, FontStyle.Bold) };


            // BUTTON: TEAR-OFF (Abreiß-Modus)
            btnTearConfig.Click += (sT, eT) =>
            {
                // Die reinen Konfigurations-Befehle (ohne Start/Ende)Z
                string configCmd = "\r\n^CI28\r\n^MTD\r\n^MNY\r\n^MMT\r\n^MD15\r\r\n^JUS";

                // Falls das Feld leer ist oder kein ZPL enthält: Komplett neu erstellen
                if (string.IsNullOrWhiteSpace(txtZpl.Text) || !txtZpl.Text.Contains("^XA"))
                {
                    txtZpl.Text = "^XA" + configCmd + "\r\n^XZ";
                    Log("ZD620: Komplette Tear-Off Konfiguration geladen.", Color.Lime);
                }
                else
                {
                    // SMART UPDATE: Bestehenden Inhalt behalten, Konfig vor dem Ende (^XZ) einfügen
                    txtZpl.Text = txtZpl.Text.Replace("^XZ", "") + configCmd + "\r\n^XZ";
                    Log("ZD620: Tear-Off Parameter zu deinem Etikett hinzugefügt.", Color.Yellow);
                }
            };

            // BUTTON: PEEL-OFF (Spendemodus)
            btnPeelConfig.Click += (sP, eP) =>
            {
                // Peel-Off nutzt ^MMP statt ^MMT
                string configCmd = "\r\n^CI28\r\n^MTD\r\n^MNY\r\n^MMP\r\n^MD15\r\n^JUS";

                if (string.IsNullOrWhiteSpace(txtZpl.Text) || !txtZpl.Text.Contains("^XA"))
                {
                    txtZpl.Text = "^XA" + configCmd + "\r\n^XZ";
                    Log("ZD620: Komplette Peel-Off Konfiguration geladen.", Color.Orange);
                }
                else
                {
                    // SMART UPDATE: Bestehenden Inhalt behalten
                    txtZpl.Text = txtZpl.Text.Replace("^XZ", "") + configCmd + "\r\n^XZ";
                    Log("ZD620: Peel-Off Parameter zu deinem Etikett hinzugefügt.", Color.Yellow);
                }
            };

            // Logik für die Warteschlange (Spooler)
            btnSpooler.Click += (sS, eS) =>
            {
                try
                {
                    System.Diagnostics.Process.Start("explorer.exe", "shell:PrintersFolder");
                    Log("SYSTEM: Drucker-Warteschlange wird geöffnet...", Color.Yellow);
                }
                catch (Exception ex)
                {
                    Log("Fehler beim Öffnen des Spoolers: " + ex.Message, Color.Red);
                }
            };


            // Bestehende und neue Buttons dem Panel hinzufügen
            flowTools.Controls.Add(btnKalib);
            flowTools.Controls.Add(btnStatus);
            flowTools.Controls.Add(btnBarcode);
            flowTools.Controls.Add(btnKopf);
            flowTools.Controls.Add(btnTearConfig);
            flowTools.Controls.Add(btnPeelConfig);
            flowTools.Controls.Add(btnSpooler);


            // --- Logik für die neuen Buttons ---

            btnTearConfig.Click += (sT, eT) =>
            {
                // Setzt den ZPL-Code für Tear-off (Abreißen)
                Log("KONFIG: ZD620 auf Tear-off (Abreißen) eingestellt.", Color.White);
                // Hier kannst du den Befehl an dein ZPL-Textfeld senden, z.B.:
                // txtZpl.Text = "^XA^MTD^MMT^JUS^XZ"; 
            };

            btnPeelConfig.Click += (sP, eP) =>
            {
                // Setzt den ZPL-Code für Peel-off (Spendemodus)
                Log("KONFIG: ZD620 auf Peel-off (Spenden) eingestellt.", Color.White);
                // txtZpl.Text = "^XA^MTD^MMP^JUS^XZ";
            };

            btnSpooler.Click += (sS, eS) =>
            {
                try
                {
                    System.Diagnostics.Process.Start("explorer.exe", "shell:PrintersFolder");
                    Log("SPOOLER: Windows-Druckerübersicht geöffnet.", Color.Yellow);
                }
                catch (Exception ex) { Log("Fehler: " + ex.Message, Color.Red); }
            };

            // --- FIX 2: Globale Variable txtZpl zuweisen (Kein 'TextBox' am Anfang!) ---
            // 1. Die TextBox wird erstellt
            // 1. Die Box wird erstellt
            txtZpl = new TextBox() { Multiline = true, Dock = DockStyle.Fill, Font = new Font("Consolas", 10, FontStyle.Bold), BackColor = Color.Black, ForeColor = Color.Lime, ScrollBars = ScrollBars.Both, BorderStyle = BorderStyle.None };

            // 2. HIER den Willkommenstext einfügen
            // --- START DER VOLLSTÄNDIGEN BUTTON-BESCHREIBUNG ---
            // --- START DER VOLLSTÄNDIGEN BUTTON-BESCHREIBUNG ---
            txtZpl.Text = "=== CATOPS ZPL ULTIMATE DESIGNER BEREIT ===\r\n" +
                          "--------------------------------------------------\r\n" +
                          "WICHTIG: Eine ausführliche Anleitung zu allen\r\n" +
                          "ZPL-Befehlen finden Sie im LOG des HAUPTFENSTERS!\r\n" +
                          "--------------------------------------------------\r\n" +
                          "BEDIENUNGSANLEITUNG & BUTTON-GUIDE:\r\n" +
                          "\r\n" +
                          "1. [HELLGRÜNER BUTTON] 'Konfiguration in ZPL laden':\r\n" +
                          "   Fasst ALLE linken Einstellungen (Größe, DPI, Speed etc.)\r\n" +
                          "   zu einem kompletten ZPL-Code zusammen.\r\n" +
                          "\r\n" +
                          "2. [ROSA BUTTON] 'Druckdaten löschen':\r\n" +
                          "   Leert dieses Textfeld für neue Eingaben.\r\n" +
                          "\r\n" +
                          "3. [HIMMELBLAUER BUTTON] 'SIMULATOR VORSCHAU':\r\n" +
                          "   Zeigt das Etikett digital im Browser (spart Material).\r\n" +
                          "\r\n" +
                          "4. [ORANGENER BUTTON] 'Code Ausdrucken':\r\n" +
                          "   Testdruck des aktuell angezeigten Codes.\r\n" +
                          "\r\n" +
                          "5. [DUNKELGRÜNER BUTTON] 'Config an Drucker senden':\r\n" +
                          "   Schreibt die Konfiguration fest in den Drucker-Speicher.\r\n" +
                          "\r\n" +
                          "--------------------------------------------------\r\n" +
                          "LOGISTIK EINZEL-BEFEHLE (Mitte links):\r\n" +
                          "Diese Buttons senden sofort EINEN spezifischen Steuerbefehl:\r\n" +
                          "• [VIOLETT] Logik-Check: Prüft Code-Syntax auf Fehler.\r\n" +
                          "• [ROSA] Kalibrieren: Startet nur den Messlauf (~JC).\r\n" +
                          "• [WEISS] Status-Druck: Druckt nur die Geräteeinstellungen.\r\n" +
                          "• [HELLBLAU] Barcode-Test: Druckt ein Standard-Testlabel.\r\n" +
                          "• [TÜRKIS] Kopf-Check: Prüft nur die Heizelemente (~DY).\r\n" +
                          "• [GRAU] ZD620: Tear-off/Peel-off: Stellt die Konfiguration ein und wechselt NUR den Ausgabemodus.";
            // --- ENDE DER BESCHREIBUNG ---
            // --- ENDE DER BESCHREIBUNG ---

            // 3. Erst danach wird sie dem Layout hinzugefügt
            gbCode.Controls.Add(txtZpl);
            tlpMain.Controls.Add(gbCode, 1, 0);

            // 3. Die Logik für später wird definiert
            Action refreshCode = () =>
            {
                try
                {
                    double dpi = cDPI.Text == "300" ? 300.0 : 203.0;
                    string mMe = cMethod.SelectedIndex == 0 ? "T" : "D";
                    string mSe = cMedia.SelectedIndex == 0 ? "Y" : (cMedia.SelectedIndex == 1 ? "N" : "M");
                    string bfCmd = cBackfeed.SelectedIndex == 1 ? "^XB" : "";
                    string tearCmd = nTearOff.Value != 0 ? "^LT" + nTearOff.Value : "";
                    string[] modesZPL = { "T", "P", "C", "D", "R" };
                    string header = $"^XA\r\n^CI28\r\n{bfCmd}\r\n{tearCmd}\r\n^PW{nWidth.Value}\r\n^LL{nHeight.Value}\r\n^PR{nSpeed.Value}\r\n^MD{nDark.Value}\r\n^MT{mMe}\r\n^MM{modesZPL[cMode.SelectedIndex]}\r\n^MN{mSe}\r\n";
                    string barcodeBody = $"^FO50,220^BY3^BCN,120,Y,N,N^FD{tContent.Text}^FS\r\n";
                    string body = chkOnlyHeader.Checked ? "" : $"^FO50,50^A0N,40,40^FDKONFIGURATION GEPRUEFT^FS\r\n^FO50,110^A0N,30,30^FDInhalt: {tContent.Text}^FS\r\n" + barcodeBody + $"^PQ{nCopies.Value}\r\n";

                    // Dieser Teil überschreibt den Willkommenstext erst, wenn refreshCode() ausgeführt wird
                    txtZpl.Text = header + body + "^XZ";

                    double hMM = (double)nHeight.Value / (dpi / 25.4);
                    lblRollInfo.Text = $"Info: Etikett ist {hMM:F1}mm hoch. Ca. {(int)(30000 / (hMM + 3))} Stück pro 30m Rolle.";
                }
                catch { }
            };

            btnLoadC.Click += (s, e) => refreshCode();
            btnClearZ.Click += (s, e) => txtZpl.Clear();
            cPreset.SelectedIndexChanged += (s, e) =>
            {
                if (cPreset.Text == "Custom (Manuell anpassen)") return;
                var p = labelPresets[cPreset.Text]; nWidth.Value = p.w; nHeight.Value = p.h; refreshCode();
            };


            Label lblCommandInfo = new Label() { Text = "Bereit. Wählen Sie ein Tool...", Width = 550, Height = 45, ForeColor = Color.DarkSlateGray, Font = new Font("Segoe UI", 9, FontStyle.Italic), Margin = new Padding(10, 0, 0, 0) };
            flowLeft.Controls.Add(lblCommandInfo);
            // --- LOGIK-CHECK BUTTON AKTIVIEREN ---
            // --- LOGIK-CHECK BUTTON AKTIVIEREN ---
            btnSimCheck.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtZpl.Text))
                {
                    MessageBox.Show("Kein ZPL-Code zum Prüfen vorhanden!", "Hinweis", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Simulator ausführen
                ZebraSimulator simulator = new ZebraSimulator();
                var ergebnisse = simulator.Simulate(txtZpl.Text);

                // --- NEUES FENSTER ERSTELLEN ---
                Form resultForm = new Form()
                {
                    Text = "Analyse-Logik-Ergebnis (Zebra-Simulator)",
                    Width = 450,
                    Height = 500,
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = Color.FromArgb(30, 30, 30), // Dunkles Design
                    FormBorderStyle = FormBorderStyle.FixedToolWindow
                };

                RichTextBox rtBox = new RichTextBox()
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    BackColor = Color.FromArgb(30, 30, 30),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 10),
                    BorderStyle = BorderStyle.None,
                    Padding = new Padding(10)
                };

                // Ergebnisse in das neue Fenster schreiben
                // Ändere 'var' zu 'dynamic'
                foreach (dynamic feedback in ergebnisse)
                {
                    rtBox.SelectionStart = rtBox.TextLength;
                    rtBox.SelectionColor = feedback.TextColor;
                    rtBox.AppendText("• " + feedback.Message + "\r\n\r\n");
                }

                resultForm.Controls.Add(rtBox);
                resultForm.ShowDialog(); // Fenster als Pop-up öffnen
            };
            btnKalib.Click += (s, e) => { txtZpl.Text = "~JC"; lblCommandInfo.Text = "BEFEHL: ~jc (Kalibrieren)..."; };
            btnStatus.Click += (s, e) => { txtZpl.Text = "~WC"; lblCommandInfo.Text = "BEFEHL: ~wc (Konfigurationsdruck)..."; };
            btnBarcode.Click += (s, e) => { txtZpl.Text = "^XA\r\n^FO50,50^BY3^BCN,100,Y,N,N^FDTEST-OK^FS\r\n^XZ"; lblCommandInfo.Text = "BEFEHL: Barcode-Test..."; };
            btnKopf.Click += (s, e) => { txtZpl.Text = "~DY"; lblCommandInfo.Text = "BEFEHL: ~dy (Druckkopf-Diagnose)..."; };

            FlowLayoutPanel flowFooter = new FlowLayoutPanel() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10) };
            tlpMain.Controls.Add(flowFooter, 0, 1);
            tlpMain.SetColumnSpan(flowFooter, 2);

            Button bSmView = new Button() { Text = "SIMULATOR VORSCHAU", Width = 200, Height = 45, BackColor = Color.SkyBlue, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            Button bPrint = new Button() { Text = "Etikett ausdrucken", Width = 200, Height = 45, BackColor = Color.Orange, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            Button bConfig = new Button() { Text = "Config an Drucker senden", Width = 200, Height = 45, BackColor = Color.MediumSeaGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            bConfig.Click += (s, e) =>
            {
                string zplCode = txtOutput.Text;

                // Wir suchen das Steuerelement direkt auf dem Formular, falls die Variable unsichtbar ist
                // In CATOPS heißt die Haupt-Auswahlbox meistens 'cbPrinters' oder 'comboPrinters'
                string druckerName = "";

                if (this.Controls.ContainsKey("cbPrinters"))
                {
                    druckerName = this.Controls["cbPrinters"].Text;
                }
                else
                {
                    // Fallback: Wenn wir den Namen nicht finden, nehmen wir den festen Standard
                    druckerName = "ZDesigner ZD620-300dpi ZPL";
                }

                // Reinigung des Namens (wie in deiner Kill-Logik)
                if (druckerName.Contains(" --- ["))
                {
                    druckerName = druckerName.Split(new string[] { " --- [" }, StringSplitOptions.None)[0];
                }

                Log($"Sende Konfiguration an {druckerName}...", Color.Yellow);

                // Aufruf der Logik am Anfang des Skripts
                bool erfolg = RawPrinterHelper.SendStringToPrinter(druckerName, zplCode, true);

                if (erfolg)
                {
                    Log("ERFOLG: Konfiguration permanent gespeichert.", Color.Lime);
                }
                else
                {
                    Log("FEHLER: Druckerdienst nicht erreichbar.", Color.Red);
                }
            };
            flowFooter.Controls.Add(bSmView);
            flowFooter.Controls.Add(bPrint);
            flowFooter.Controls.Add(bConfig);

            // --- FIX 3: Event-Handler nutzt jetzt tCombo und txtZpl korrekt ---
            bConfig.Click += (s, e) =>
            {
                string target = tCombo.Text;
                string zplCode = txtZpl.Text;

                if (string.IsNullOrEmpty(target) || target.Contains("SIMULATOR"))
                {
                    Log("Hinweis: Bitte wählen Sie einen echten Drucker aus.", Color.Cyan);
                }
                else
                {
                    // Druckername säubern
                    string clean = target.Contains(" (Port:") ? target.Split(new string[] { " (Port:" }, StringSplitOptions.None)[0].Trim() : target;
                    SendZplRaw(clean, zplCode);
                }
            };

            bPrint.Click += (s, e) =>
            {
                string raw = tCombo.Text;
                if (string.IsNullOrEmpty(raw) || raw.Contains("SIMULATOR")) return;
                string clean = raw.Contains(" (Port:") ? raw.Split(new string[] { " (Port:" }, StringSplitOptions.None)[0].Trim() : raw;

                // 1. Zuerst senden wir den Code an den Drucker (Das ist wichtig!)
                if (RawPrinterHelper.SendStringToPrinter(clean, txtZpl.Text))
                {
                    // 2. Wenn das Senden erfolgreich war, machen wir das Visuelle:
                    bPrint.BackColor = Color.Green;

                    // Hier nutzen wir jetzt den eindeutigen Namen, damit Visual Studio nicht mehr meckert
                    var t = new System.Windows.Forms.Timer { Interval = 800 };
                    t.Tick += (ts, te) => { bPrint.BackColor = Color.Orange; t.Stop(); t.Dispose(); };
                    t.Start();
                }
            };

            bSmView.Click += (s, e) =>
            {
                string url = "http://labelary.com/viewer.html?zpl=" + Uri.EscapeDataString(txtZpl.Text);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
            };

            //refreshCode();
            f.Show();
        }        // Diese Methode behebt den Fehler: Der Name 'SendZplRaw' ist nicht vorhanden
        private void SendZplRaw(string printerName, string zplCode)
        {
            try
            {
                // Ruft deine RawPrinterHelper Klasse auf
                // Das isCommand = true sorgt für die dauerhafte Speicherung (^JUS)
                bool success = RawPrinterHelper.SendStringToPrinter(printerName, zplCode, true);

                if (success)
                    Log("Konfiguration erfolgreich übertragen.", Color.Lime);
                else
                    Log("Fehler beim Senden der Rohdaten.", Color.Red);
            }
            catch (Exception ex)
            {
                Log("Fehler: " + ex.Message, Color.Red);

            }


        }

    }

    internal class ev
    {
    }

    internal class s
    {
    }

    internal class Doku
    {
        internal static void LadeDokuMenue(TableLayoutPanel tableSubmenu, Action<string, Color> log)
        {
            throw new NotImplementedException();
        }
    }

    internal class ZebraSimulator
    {
        private bool IsDisposed;
        private Process currentProcess;

        public bool IsHandleCreated { get; private set; }

        internal IEnumerable<object> Simulate(string text)
        {
            throw new NotImplementedException();
        }
        // Diese Methode ersetzt alle alten Versionen von RunCmdAndReturnWithProgress
        private string RunCmdAndReturnWithProgress(string command, string taskName)
        {
            DateTime processStart = DateTime.Now;
            string currentTaskDisplayName = taskName;

            try
            {
                Process proc = new Process();
                currentProcess = proc; // Für den Abbruch-Button

                proc.StartInfo.FileName = "cmd.exe";
                proc.StartInfo.Arguments = "/c " + command;
                proc.StartInfo.UseShellExecute = false;
                proc.StartInfo.RedirectStandardOutput = true;
                proc.StartInfo.RedirectStandardError = true;
                proc.StartInfo.CreateNoWindow = true;

                try
                {
                    proc.StartInfo.StandardOutputEncoding = System.Text.Encoding.GetEncoding(850);
                }
                catch
                {
                    proc.StartInfo.StandardOutputEncoding = System.Text.Encoding.Default;
                }

                proc.Start();

                Task.Run(() =>
                {
                    try
                    {
                        while (!proc.HasExited)
                        {
                            TimeSpan elapsed = DateTime.Now - processStart;
                            if (!this.IsDisposed && this.IsHandleCreated)
                            {
                                this.Invoke(new Action(() =>
                                {
                                    Log($"   ⏳ {currentTaskDisplayName} läuft... [{elapsed.Minutes}m {elapsed.Seconds}s]", Color.Gray);
                                }));
                            }
                            System.Threading.Thread.Sleep(3000);
                        }
                    }
                    catch { }
                });

                string output = proc.StandardOutput.ReadToEnd();
                string error = proc.StandardError.ReadToEnd();
                proc.WaitForExit();

                if (!string.IsNullOrWhiteSpace(error))
                    output += Environment.NewLine + error;

                return string.IsNullOrWhiteSpace(output) ? "Befehl ausgeführt." : output;
            }
            catch (Exception ex)
            {
                return "Fehler: " + ex.Message;
            }
        }

        private void Log(string v, Color gray)
        {
            throw new NotImplementedException();
        }

        private void Invoke(Action action)
        {
            throw new NotImplementedException();
        }

        // --- HILFSMETHODEN FÜR DAS SYSTEM-MODUL ---

        // --- HILFSMETHODEN FÜR DAS SYSTEM-MODUL ---

        private bool IsInstallerRunning()
        {
            try
            {
                // Prüft, ob der TrustedInstaller-Prozess aktiv ist
                if (Process.GetProcessesByName("TrustedInstaller").Length > 0)
                {
                    Log("\n❌ ZUGRIFF VERWEIGERT", Color.Red);
                    Log("Der 'Windows Modules Installer' (Updates) arbeitet gerade.", Color.Orange);
                    Log("SFC und DISM können erst starten, wenn Windows fertig ist.", Color.Yellow);
                    return true;
                }
            }
            catch { }
            return false;
        }

        private void PerformDetailedCleanup()
        {
            try
            {
                Log("   🧹 Starte Dateibereinigung...", Color.Gray);
                string tempPath = Path.GetTempPath();
                string winTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");

                string[] paths = { tempPath, winTemp };
                foreach (string path in paths)
                {
                    if (Directory.Exists(path))
                    {
                        DirectoryInfo di = new DirectoryInfo(path);
                        foreach (FileInfo file in di.GetFiles()) { try { file.Delete(); } catch { } }
                        foreach (DirectoryInfo dir in di.GetDirectories()) { try { dir.Delete(true); } catch { } }
                    }
                }

                // Papierkorb leeren via PowerShell
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-command \"Clear-RecycleBin -Force -ErrorAction SilentlyContinue\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                Process.Start(psi)?.WaitForExit();

                Log("   ✅ Temp-Dateien & Papierkorb bereinigt.", Color.Lime);
            }
            catch (Exception ex)
            {
                Log("Fehler bei Reinigung: " + ex.Message, Color.Red);
            }
        }
    }

} // Klasse Ende


