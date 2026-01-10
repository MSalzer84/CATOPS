using System.Windows.Forms;

namespace CATOPS
{
    public class NetzwerkControl : UserControl
    {
        public NetzwerkControl()
        {
            this.BackColor = System.Drawing.Color.FromArgb(52, 61, 80);
            Label lbl = new Label();
            lbl.Text = "Netzwerk-Modul";
            lbl.ForeColor = System.Drawing.Color.White;
            lbl.Dock = DockStyle.Fill;
            lbl.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.Controls.Add(lbl);
        }
    }
}
