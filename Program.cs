using System;
using System.Windows.Forms;
using System.Security.Principal;
using System.Diagnostics;

namespace CATOPS
{
    static class Program
    {
        /// <summary>
        /// Der Haupteinstiegspunkt für das CATOPS Ultimate Toolkit.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Prüfung auf Administratorrechte VOR allem anderen
            if (!IsAdministrator())
            {
                // Programm wird NICHT gestartet - nur Fehlermeldung
                MessageBox.Show(
                    "CATOPS benötigt Administratorrechte um zu funktionieren.\n\n" +
                    "Bitte starten Sie das Programm als Administrator.",
                    "Admin-Rechte erforderlich",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                // Programm beendet sich sofort
                return;
            }

            // Nur wenn Admin-Rechte vorhanden sind, wird das Programm gestartet
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                // Startet das Hauptfenster
                Application.Run(new Form1());
            }
            catch (Exception ex)
            {
                // Falls Form1 gar nicht erst geladen werden kann
                MessageBox.Show("Kritischer Startfehler: " + ex.Message, "Fehler", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Hilfsfunktion zur Prüfung der Rechte
        private static bool IsAdministrator()
        {
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
    }
}