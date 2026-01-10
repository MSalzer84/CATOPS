using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CATOPS
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.tableSubmenu = new System.Windows.Forms.TableLayoutPanel();
            this.txtOutput = new System.Windows.Forms.RichTextBox();
            this.panelMenu = new System.Windows.Forms.Panel();
            this.picLogo = new System.Windows.Forms.PictureBox();
            this.btnErstanalyse = new System.Windows.Forms.Button();
            this.btnSystem = new System.Windows.Forms.Button();
            this.btnNetzwerk = new System.Windows.Forms.Button();
            this.btnDiagnose = new System.Windows.Forms.Button();
            this.btnDrucker = new System.Windows.Forms.Button();
            this.btnLenovo = new System.Windows.Forms.Button();
            this.btnSecurity = new System.Windows.Forms.Button(); // Neu initialisiert
            this.btnErsteHilfe = new System.Windows.Forms.Button();
            this.btnClearLog = new System.Windows.Forms.Button();
            this.btnSaveLog = new System.Windows.Forms.Button();
            this.btnRestart = new System.Windows.Forms.Button();
            this.btnExit = new System.Windows.Forms.Button();
            this.panelLine = new System.Windows.Forms.Panel();
            this.btnDoku = new System.Windows.Forms.Button();

            this.panelMenu.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picLogo)).BeginInit();
            this.SuspendLayout();

            // --- SIDEBAR (Modern, Gradient-inspired Dark) ---
            this.panelMenu.BackColor = System.Drawing.Color.FromArgb(28, 28, 32);
            this.panelMenu.Dock = System.Windows.Forms.DockStyle.Left;
            this.panelMenu.Width = 240;
            this.panelMenu.Controls.Add(this.picLogo);

           
            // Logo Setup (Minimalistisch)
            this.picLogo.Location = new System.Drawing.Point(20, 20);
            this.picLogo.Width = 200;
            this.picLogo.Height = 130;
            this.picLogo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picLogo.BackColor = System.Drawing.Color.Transparent;
            if (System.IO.File.Exists("catops_logo.png"))
            {
                this.picLogo.Image = System.Drawing.Image.FromFile("catops_logo.png");
            }

            // --- SIDEBAR BUTTONS (Modern Flat Design) ---
            // btnSecurity wurde hier in das Array eingefügt
            System.Windows.Forms.Button[] sideButtons = {
                btnErstanalyse, btnSystem, btnNetzwerk, btnDiagnose,
                btnDrucker, btnLenovo, btnSecurity, btnErsteHilfe, btnClearLog,
                btnSaveLog, btnRestart, btnExit, btnDoku
            };

            // "🛡️" und "Security" wurden hier hinzugefügt
            string[] sideIcons = { "🚀", "⚙️", "🌐", "🔍", "🖨️", "🏭", "🛡️", "🆘", "🧹", "💾", "🔄", "⏻", "📖" };
            string[] sideTexts = { "Erstanalyse", "Wartung", "Netzwerk", "Diagnose", "Drucker", "Lenovo", "Security + Audit", "Erste Hilfe", "Log leeren", "Log Speichern", "Neustart", "Beenden", "INFOS" };

            int yPos = 180;
            for (int i = 0; i < sideButtons.Length; i++)
            {
                sideButtons[i] = new System.Windows.Forms.Button(); // Sicherstellen, dass Objekt existiert
                sideButtons[i].FlatStyle = System.Windows.Forms.FlatStyle.Flat;
                sideButtons[i].FlatAppearance.BorderSize = 0;
                sideButtons[i].BackColor = System.Drawing.Color.FromArgb(40, 40, 48);
                sideButtons[i].FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(70, 130, 180);
                sideButtons[i].FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(100, 160, 220);
                sideButtons[i].Size = new System.Drawing.Size(220, 38);
                sideButtons[i].Location = new System.Drawing.Point(10, yPos);
                sideButtons[i].Text = "  " + sideIcons[i] + "  " + sideTexts[i];
                sideButtons[i].ForeColor = System.Drawing.Color.FromArgb(200, 200, 200);
                sideButtons[i].Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular);
                sideButtons[i].TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
                sideButtons[i].Cursor = System.Windows.Forms.Cursors.Hand;
                sideButtons[i].Margin = new System.Windows.Forms.Padding(0);

                this.panelMenu.Controls.Add(sideButtons[i]);

                yPos += 42;
                // Abstände angepasst für den zusätzlichen Button
                if (i == 5 || i == 7 || i == 9) yPos += 12;
            }

            // Die Referenzen aus dem Array wieder den Klassenvariablen zuweisen
            this.btnErstanalyse = sideButtons[0];
            this.btnSystem = sideButtons[1];
            this.btnNetzwerk = sideButtons[2];
            this.btnDiagnose = sideButtons[3];
            this.btnDrucker = sideButtons[4];
            this.btnLenovo = sideButtons[5];
            this.btnSecurity = sideButtons[6];
            this.btnErsteHilfe = sideButtons[7];
            this.btnClearLog = sideButtons[8];
            this.btnSaveLog = sideButtons[9];
            this.btnRestart = sideButtons[10];
            this.btnExit = sideButtons[11];
            this.btnDoku = sideButtons[12];

            // --- CLICK EVENTS ---
            this.btnErstanalyse.Click += new System.EventHandler(this.btnErstanalyse_Click);
            this.btnSystem.Click += new System.EventHandler(this.btnSystem_Click);
            this.btnNetzwerk.Click += new System.EventHandler(this.btnNetzwerk_Click);
            this.btnDiagnose.Click += new System.EventHandler(this.btnDiagnose_Click);
            this.btnDrucker.Click += new System.EventHandler(this.btnDrucker_Click);
            this.btnLenovo.Click += new System.EventHandler(this.btnLenovo_Click);
            this.btnSecurity.Click += new System.EventHandler(this.btnSecurity_Click); // Event verknüpft
            this.btnErsteHilfe.Click += new System.EventHandler(this.btnErsteHilfe_Click);
            this.btnClearLog.Click += new System.EventHandler(this.btnClearLog_Click);
            this.btnSaveLog.Click += new System.EventHandler(this.btnSaveLog_Click);
            this.btnRestart.Click += new System.EventHandler(this.btnRestart_Click);
            this.btnExit.Click += new System.EventHandler(this.btnExit_Click);
            this.btnDoku.Click += new System.EventHandler(this.btnDoku_Click);

            // --- DASHBOARD KACHELN (Modern Grid) ---
            this.tableSubmenu.Dock = System.Windows.Forms.DockStyle.Top;
            this.tableSubmenu.Height = 160;
            this.tableSubmenu.BackColor = System.Drawing.Color.FromArgb(32, 32, 36);
            this.tableSubmenu.ColumnCount = 4;
            this.tableSubmenu.RowCount = 3;
            this.tableSubmenu.Padding = new System.Windows.Forms.Padding(15);

            for (int i = 0; i < 4; i++) this.tableSubmenu.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            for (int i = 0; i < 2; i++) this.tableSubmenu.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));

            string[] tiles = { "SFC Scan", "DISM Fix", "Updates", "Cleaner", "Task Manager", "Services", "Registry", "System Info" };
            Color[] tileColors = {
                System.Drawing.Color.FromArgb(66, 135, 245),
                System.Drawing.Color.FromArgb(99, 173, 214),
                System.Drawing.Color.FromArgb(66, 135, 245),
                System.Drawing.Color.FromArgb(99, 173, 214),
                System.Drawing.Color.FromArgb(66, 135, 245),
                System.Drawing.Color.FromArgb(99, 173, 214),
                System.Drawing.Color.FromArgb(66, 135, 245),
                System.Drawing.Color.FromArgb(99, 173, 214)
            };

            for (int i = 0; i < tiles.Length; i++)
            {
                System.Windows.Forms.Button tile = new System.Windows.Forms.Button();
                tile.Text = tiles[i];
                tile.Dock = System.Windows.Forms.DockStyle.Fill;
                tile.Margin = new System.Windows.Forms.Padding(8);
                tile.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
                tile.BackColor = tileColors[i];
                tile.ForeColor = System.Drawing.Color.White;
                tile.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
                tile.FlatAppearance.BorderSize = 0;
                tile.Cursor = System.Windows.Forms.Cursors.Hand;
                tile.Tag = i;
                this.tableSubmenu.Controls.Add(tile, i % 4, i / 4);
            }

            // --- TRENNLINIE (Subtle) ---
            this.panelLine.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelLine.Height = 1;
            this.panelLine.BackColor = System.Drawing.Color.FromArgb(100, 150, 200);

            // --- LOG OUTPUT BEREICH (Terminal Style) ---
            this.txtOutput.BackColor = System.Drawing.Color.FromArgb(20, 20, 24);
            this.txtOutput.ForeColor = System.Drawing.Color.FromArgb(0, 220, 130);
            this.txtOutput.Font = new System.Drawing.Font("Cascadia Code", 10F);
            this.txtOutput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtOutput.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtOutput.Padding = new System.Windows.Forms.Padding(15);

            // --- MAIN FORM ---
            this.ClientSize = new System.Drawing.Size(1250, 800);
            this.Controls.Add(this.txtOutput);
            this.Controls.Add(this.panelLine);
            this.Controls.Add(this.tableSubmenu);
            this.Controls.Add(this.panelMenu);
            this.BackColor = System.Drawing.Color.FromArgb(24, 24, 28);
            this.Text = "CATOPS Ultimate Toolkit";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Icon = null;
            this.MinimumSize = new System.Drawing.Size(900, 600);

            this.panelMenu.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        // --- DECLARATIONS ---
        private System.Windows.Forms.PictureBox picLogo;
        private System.Windows.Forms.TableLayoutPanel tableSubmenu;
        private System.Windows.Forms.RichTextBox txtOutput;
        private System.Windows.Forms.Panel panelMenu;
        private System.Windows.Forms.Panel panelLine;
        private System.Windows.Forms.Button btnErstanalyse;
        private System.Windows.Forms.Button btnSystem;
        private System.Windows.Forms.Button btnNetzwerk;
        private System.Windows.Forms.Button btnDiagnose;
        private System.Windows.Forms.Button btnDrucker;
        private System.Windows.Forms.Button btnLenovo;
        private System.Windows.Forms.Button btnSecurity;
        private System.Windows.Forms.Button btnErsteHilfe;
        private System.Windows.Forms.Button btnClearLog;
        private System.Windows.Forms.Button btnSaveLog;
        private System.Windows.Forms.Button btnRestart;
        private System.Windows.Forms.Button btnExit;
        private System.Windows.Forms.Button btnDoku;
    }
}