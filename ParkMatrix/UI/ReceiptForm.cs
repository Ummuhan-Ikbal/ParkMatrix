using System.Globalization;
using ParkMatrix.Core.Models;

namespace ParkMatrix.UI
{
    internal class ReceiptForm : Form
    {
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");
        private static readonly Color Ink = Color.FromArgb(30, 41, 59);
        private static readonly Color Dim = Color.FromArgb(100, 116, 139);

        private int row;

        public ReceiptForm(ParkingRecord rec, string ownerName)
        {
            Text = $"Çıkış Fişi #{rec.ReceiptId}";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(18, 22, 30);
            Font = new Font("Segoe UI", 10f);
            AutoScaleMode = AutoScaleMode.None;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(20);

            var root = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var paper = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Padding = new Padding(24, 20, 24, 20),
                BackColor = Color.FromArgb(250, 250, 247),
                MinimumSize = new Size(380, 0),
                Margin = new Padding(0, 0, 0, 14)
            };
            paper.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            paper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Başlık
            Span(paper, new Label
            {
                Text = "PARKMATRIX",
                AutoSize = true,
                ForeColor = Ink,
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                Anchor = AnchorStyles.None
            });
            Span(paper, new Label
            {
                Text = "Üniversite Kampüs Otoparkı",
                AutoSize = true,
                ForeColor = Dim,
                Font = new Font("Segoe UI", 9f),
                Anchor = AnchorStyles.None
            });
            Span(paper, new Label
            {
                Text = $"ÇIKIŞ FİŞİ  #{rec.ReceiptId}",
                AutoSize = true,
                ForeColor = Ink,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Anchor = AnchorStyles.None,
                Margin = new Padding(0, 10, 0, 0)
            });
            Span(paper, Rule());

            // Bilgiler
            Pair(paper, "Plaka", rec.PlateNumber);
            if (!string.IsNullOrWhiteSpace(ownerName)) Pair(paper, "Sahibi", ownerName);
            Pair(paper, "Ünvan", rec.MemberTier);
            Pair(paper, "Park yeri", rec.SpotCode);
            Pair(paper, "Çıkış zamanı", rec.ExitTime.ToString("dd.MM.yyyy HH:mm", Tr));
            Pair(paper, "Kalış süresi", rec.DurationHours.ToString("F1", Tr) + " saat");
            Span(paper, Rule());

            // Ücret kalemleri
            double rate = rec.DurationHours > 0 ? rec.BaseFee / rec.DurationHours : 0;
            double pct = rec.BaseFee > 0 ? rec.DiscountAmount / rec.BaseFee * 100 : 0;
            Pair(paper, "Saatlik ücret", Money(rate));
            Pair(paper, "Ham tutar", Money(rec.BaseFee));
            Pair(paper, $"Ünvan indirimi (%{pct:F0})", "-" + Money(rec.DiscountAmount));
            Span(paper, Rule());

            // Net tutar
            Span(paper, new Label
            {
                Text = "ÖDENEN NET TUTAR",
                AutoSize = true,
                ForeColor = Dim,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Anchor = AnchorStyles.None
            });
            Span(paper, new Label
            {
                Text = Money(rec.FinalFee),
                AutoSize = true,
                ForeColor = Color.FromArgb(21, 128, 61),
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                Anchor = AnchorStyles.None
            });

            // Barkod görünümlü şerit
            var bars = new Panel { Height = 44, Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 6) };
            bars.Paint += (s, e) => DrawBars(e.Graphics, bars.ClientSize, rec.ReceiptId);
            Span(paper, bars);

            Span(paper, new Label
            {
                Text = "Minimum ücretlendirme süresi 1 saattir. Örnek tarife.",
                AutoSize = true,
                MaximumSize = new Size(340, 0),
                ForeColor = Dim,
                Font = new Font("Segoe UI", 8f),
                TextAlign = ContentAlignment.MiddleCenter,
                Anchor = AnchorStyles.None
            });

            var btnOk = new Button
            {
                Text = "TAMAM",
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(6, 10, 6, 10),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(14, 165, 233),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK
            };
            btnOk.FlatAppearance.BorderSize = 0;
            AcceptButton = btnOk;

            root.Controls.Add(paper, 0, 0);
            root.Controls.Add(btnOk, 0, 1);
            Controls.Add(root);
        }

        private static string Money(double v) => v.ToString("N2", Tr) + " ₺";

        private void Span(TableLayoutPanel t, Control c)
        {
            t.RowCount = row + 1;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(c, 0, row);
            t.SetColumnSpan(c, 2);
            row++;
        }

        private void Pair(TableLayoutPanel t, string key, string value)
        {
            t.RowCount = row + 1;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(new Label
            {
                Text = key,
                AutoSize = true,
                ForeColor = Dim,
                UseMnemonic = false,
                Margin = new Padding(0, 3, 20, 3)
            }, 0, row);
            t.Controls.Add(new Label
            {
                Text = value,
                AutoSize = true,
                ForeColor = Ink,
                UseMnemonic = false,
                Font = new Font(Font, FontStyle.Bold),
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 3, 0, 3)
            }, 1, row);
            row++;
        }

        private Panel Rule()
        {
            var p = new Panel { Height = 2, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 10) };
            p.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(180, 190, 205), 1)
                { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
                e.Graphics.DrawLine(pen, 0, 0, p.Width, 0);
            };
            return p;
        }

        private static void DrawBars(Graphics g, Size size, int seed)
        {
            var rnd = new Random(seed * 7919);
            using var brush = new SolidBrush(Ink);
            int x = 0;
            while (x < size.Width)
            {
                int w = rnd.Next(1, 4);
                if (rnd.Next(100) < 62) g.FillRectangle(brush, x, 0, w, size.Height);
                x += w + rnd.Next(1, 3);
            }
        }
    }
}