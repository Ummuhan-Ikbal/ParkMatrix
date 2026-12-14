using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ParkMatrix.UI
{
    public static class UiLayoutHelper
    {
        private static readonly ToolTip SharedToolTip = new ToolTip();

        /// <summary>
        /// Üst menü (Navbar) içindeki buton ve etiketlerin taşmasını, üst üste binmesini engeller.
        /// </summary>
        public static void FixNavbarOverflow(Panel navbarPanel, int horizontalGap = 8, int verticalPadding = 8)
        {
            if (navbarPanel == null) return;

            navbarPanel.SuspendLayout();
            navbarPanel.AutoScroll = false;

            int currentX = horizontalGap;
            int maxHeight = 0;

            foreach (Control ctrl in navbarPanel.Controls)
            {
                if (!ctrl.Visible) continue;

                // Yazı uzunluğuna göre buton/etiket genişliğini otomatik ayarla
                if (ctrl is Button btn)
                {
                    btn.AutoSize = true;
                    btn.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                    btn.Padding = new Padding(10, 4, 10, 4);
                    btn.MinimumSize = new Size(90, 34);
                    btn.FlatStyle = FlatStyle.Flat;
                }
                else if (ctrl is Label lbl)
                {
                    lbl.AutoSize = true;
                    lbl.Padding = new Padding(4, 6, 4, 6);
                }

                // Sağ kenardan taşma olacaksa fontu kontrollü küçült
                if (currentX + ctrl.Width > navbarPanel.ClientSize.Width - horizontalGap)
                {
                    ctrl.Font = new Font(ctrl.Font.FontFamily, Math.Max(8f, ctrl.Font.Size - 1f), ctrl.Font.Style);
                }

                ctrl.Location = new Point(currentX, verticalPadding);
                currentX += ctrl.Width + horizontalGap;
                if (ctrl.Height > maxHeight) maxHeight = ctrl.Height;
            }

            if (maxHeight > 0 && navbarPanel.Height < maxHeight + (verticalPadding * 2))
            {
                navbarPanel.Height = maxHeight + (verticalPadding * 2);
            }

            navbarPanel.ResumeLayout(true);
        }

        /// <summary>
        /// Form genelindeki kart ve panellerde uzun yazıların kutu dışına taşmasını engeller.
        /// </summary>
        public static void PreventTextOverflow(Control container)
        {
            if (container == null) return;

            foreach (Control ctrl in container.Controls)
            {
                if (ctrl is Label lbl && !lbl.AutoSize)
                {
                    lbl.AutoEllipsis = true; // Sığmayan metnin sonuna "..." koyar
                    SharedToolTip.SetToolTip(lbl, lbl.Text); // Üzerine gelince tam metni gösterir
                }
                else if (ctrl is Button btn && !btn.AutoSize)
                {
                    btn.AutoEllipsis = true;
                    SharedToolTip.SetToolTip(btn, btn.Text);
                    FitFontToWidth(btn);
                }

                if (ctrl.HasChildren)
                {
                    PreventTextOverflow(ctrl);
                }
            }
        }

        /// <summary>
        /// Buton içine sığmayan metinlerin font boyutunu taşma bitene kadar 0.5pt küçültür.
        /// </summary>
        private static void FitFontToWidth(Control ctrl)
        {
            if (string.IsNullOrWhiteSpace(ctrl.Text) || ctrl.Width <= 12) return;

            using (Graphics g = ctrl.CreateGraphics())
            {
                float fontSize = ctrl.Font.Size;
                SizeF textSize = g.MeasureString(ctrl.Text, ctrl.Font);

                while (textSize.Width > ctrl.Width - 10 && fontSize > 7.5f)
                {
                    fontSize -= 0.5f;
                    ctrl.Font = new Font(ctrl.Font.FontFamily, fontSize, ctrl.Font.Style);
                    textSize = g.MeasureString(ctrl.Text, ctrl.Font);
                }
            }
        }

        /// <summary>
        /// Canlı simülasyon sırasında harita ve panellerin titremesini (flicker) önler.
        /// </summary>
        public static void EnableDoubleBuffering(Control control)
        {
            typeof(Control).InvokeMember(
                "DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                control,
                new object[] { true });
        }
    }
}