using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Management; 
using System.Windows.Forms;
using System.IO;
using System.Threading.Tasks;
using LibreHardwareMonitor.Hardware;


namespace CATOPS
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            txtOutput.BackColor = Color.Black;
            txtOutput.ForeColor = Color.White;
        }

        #region Log-System (Terminal-Optik)

        private void Log(string message, Color color)
        {
            if (txtOutput.InvokeRequired)
            {
                txtOutput.Invoke(new Action(() => Log(message, color)));
                return;
            }

            txtOutput.SelectionStart = txtOutput.TextLength;
            txtOutput.SelectionLength = 0;
            txtOutput.SelectionColor = color;
            txtOutput.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
            txtOutput.SelectionColor = txtOutput.ForeColor;
            txtOutput.ScrollToCaret();
        }

        private async Task<bool> RunCommand(string command, string taskName)
        {
            try
            {
                Log($"[START] {taskName}...", Color.Cyan);
                
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c " + command)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                using (Process p = Process.Start(psi))
                {
                    string error = await p.StandardError.ReadToEndAsync();
                    await Task.Run(() => p.WaitForExit());

                    if (p.ExitCode == 0)
                    {
                        Log($"[ OK ] {taskName} erfolgreich.", Color.LimeGreen);
                        return true;
                    }
                    else
                    {
                        Log($"[FAIL] {taskName} fehlgeschlagen.", Color.Red);
                        if (!string.IsNullOrEmpty(error)) Log($"Details: {error.Trim()}", Color.LightPink);
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"[ERROR] {taskName}: {ex.Message}", Color.Red);
                return false;
            }
        }

        #endregion

        #region Hauptmenü-Steuerung (Sidebar)

        private void btnDrucker_Click(object sender, EventArgs e)
        {
            Log("Menü: Druckerwartung geladen.", Color.Yellow);
            ResetSubmenu();

            // Die gewünschten Unterkategorien
            tableSubmenu.Controls.Add(CreateSubBtn("Spooler STOPPEN", async (s, ev) => await RunCommand("net stop spooler", "Spooler Dienst Stopp")));
            tableSubmenu.Controls.Add(CreateSubBtn("Spooler STARTEN", async (s, ev) => await RunCommand("net start spooler", "Spooler Dienst Start")));
            tableSubmenu.Controls.Add(CreateSubBtn("Warteschlange öffnen", async (s, ev) => await RunCommand("control printers", "Geräte und Drucker öffnen")));
            tableSubmenu.Controls.Add(CreateSubBtn("Treiber anzeigen", async (s, ev) => await RunCommand("rundll32 printui.dll,PrintUIEntry /s /t2", "Druckserver-Eigenschaften")));
            tableSubmenu.Controls.Add(CreateSubBtn("Drucker anzeigen (Log)", (s, ev) => ShowPrintersInLog()));
            tableSubmenu.Controls.Add(CreateSubBtn("Status anzeigen (Log)", (s, ev) => ShowPrinterStatus()));
            tableSubmenu.Controls.Add(CreateSubBtn("FORCED DELETE", (s, ev) => ForceRemovePrinter()));
        }

        // Dummy-Events für die anderen Sidebar-Buttons (verhindert CS1061)
        private void btnErstanalyse_Click(object sender, EventArgs e) => Log("Erstanalyse ausgewählt.", Color.White);
        private void btnSystem_Click(object sender, EventArgs e) => Log("Systemwartung ausgewählt.", Color.White);
        private void btnDiagnose_Click(object sender, EventArgs e) => Log("Diagnose ausgewählt.", Color.White);
        private void btnNetzwerk_Click(object sender, EventArgs e) => Log("Netzwerktools ausgewählt.", Color.White);
        private void btnRestartComputer_Click(object sender, EventArgs e) => RunCommand("shutdown /r /t 0", "Systemneustart");
        private void btnExit_Click(object sender, EventArgs e) => Application.Exit();
        private void btnClearLog_Click(object sender, EventArgs e) => txtOutput.Clear();

        #endregion

        #region Drucker-Spezialfunktionen

        private void ShowPrintersInLog()
        {
            Log("Frage Druckerliste ab...", Color.Cyan);
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT Name, DriverName FROM Win32_Printer"))
                {
                    foreach (ManagementObject printer in searcher.Get())
                    {
                        Log($"> Drucker: {printer["Name"]} (Treiber: {printer["DriverName"]})", Color.White);
                    }
                }
            }
            catch (Exception ex) { Log("WMI Fehler: " + ex.Message, Color.Red); }
        }

        private void ShowPrinterStatus()
        {
            Log("Prüfe Status aller Drucker...", Color.Cyan);
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT Name, WorkOffline, PrinterStatus FROM Win32_Printer"))
                {
                    foreach (ManagementObject printer in searcher.Get())
                    {
                        bool isOffline = (bool)printer["WorkOffline"];
                        Color statusColor = isOffline ? Color.Red : Color.LimeGreen;
                        Log($"> {printer["Name"]}: {(isOffline ? "OFFLINE" : "ONLINE")}", statusColor);
                    }
                }
            }
            catch (Exception ex) { Log("WMI Fehler: " + ex.Message, Color.Red); }
        }

        private void ForceRemovePrinter()
        {
            string pName = Microsoft.VisualBasic.Interaction.InputBox("Welcher Drucker soll RESTLOS gelöscht werden?", "Force Remove");
            if (string.IsNullOrEmpty(pName)) return;

            if (MessageBox.Show($"Drucker '{pName}' und dessen Treiber wirklich erzwingen zu löschen?", "WARNUNG", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                _ = Task.Run(async () => {
                    await RunCommand("net stop spooler", "Dienst Stopp");
                    await RunCommand($"rundll32 printui.dll,PrintUIEntry /dl /n \"{pName}\"", "Drucker löschen");
                    await RunCommand($"rundll32 printui.dll,PrintUIEntry /dd /m \"{pName}\"", "Treiber löschen");
                    await RunCommand("net start spooler", "Dienst Start");
                    Log("Löschvorgang für " + pName + " beendet.", Color.Yellow);
                });
            }
        }

        #endregion

        #region UI Helfer

        private void ResetSubmenu()
        {
            tableSubmenu.SuspendLayout();
            tableSubmenu.Controls.Clear();
            tableSubmenu.ResumeLayout();
        }

        private Button CreateSubBtn(string text, EventHandler clickHandler)
        {
            Button btn = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(45, 45, 48),
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.Click += clickHandler;
            return btn;
        }

        #endregion
    }
}