namespace CATOPS
{
    partial class SensorControl
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Timer timer1;
        private System.Windows.Forms.Label lblCpuTemp;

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
            this.components = new System.ComponentModel.Container();
            this.timer1 = new System.Windows.Forms.Timer(this.components);
            this.lblCpuTemp = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // timer1
            // 
            this.timer1.Interval = 2000;
            this.timer1.Tick += new System.EventHandler(this.timer1_Tick);
            // 
            // lblCpuTemp
            // 
            this.lblCpuTemp.AutoSize = true;
            this.lblCpuTemp.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold);
            this.lblCpuTemp.ForeColor = System.Drawing.Color.White;
            this.lblCpuTemp.Location = new System.Drawing.Point(20, 20);
            this.lblCpuTemp.Name = "lblCpuTemp";
            this.lblCpuTemp.Size = new System.Drawing.Size(120, 25);
            this.lblCpuTemp.TabIndex = 0;
            this.lblCpuTemp.Text = "CPU: -- °C";
            // 
            // SensorControl
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(45, 45, 48);
            this.Controls.Add(this.lblCpuTemp);
            this.Name = "SensorControl";
            this.Size = new System.Drawing.Size(300, 100);
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
