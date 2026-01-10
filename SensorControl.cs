using LibreHardwareMonitor.Hardware;
using System;
using System.Collections.Generic; // WICHTIG: Fixt Fehler CS0246 (List<>)
using System.Drawing;
using System.Windows.Forms;

namespace CATOPS // WICHTIG: Muss der gleiche Namespace wie Form1 sein
{
    public partial class SensorControl : UserControl
    {
        private Computer _computer;

        public SensorControl()
        {
            InitializeComponent(); // Wenn dieser Fehler bleibt: Designer-Datei prüfen!
            InitHardwareMonitor();
        }

        private void InitHardwareMonitor()
        {
            try
            {
                _computer = new Computer
                {
                    IsCpuEnabled = true,
                    IsGpuEnabled = true,
                    IsMemoryEnabled = true
                };
                _computer.Open();
                timer1.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Bitte als Administrator starten! " + ex.Message);
            }
        }

        private void timer1_Tick(object sender, EventArgs e) => UpdateSensors();

        private void UpdateSensors()
        {
            foreach (IHardware hardware in _computer.Hardware)
            {
                hardware.Update();
                foreach (ISensor sensor in hardware.Sensors)
                {
                    if (sensor.SensorType == SensorType.Temperature && sensor.Name.Contains("Package"))
                    {
                        // Control-Check um Absturz zu verhindern
                        if (lblCpuTemp != null)
                            lblCpuTemp.Text = $"{sensor.Value.GetValueOrDefault():0.0} °C";
                    }
                }
            }
        }
    }
}