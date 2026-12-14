using ParkMatrix.Core.Models;
using ParkMatrix.Core.Services;

namespace ParkMatrix.UI
{
    internal class ReservationDialog : Form
    {
        private static readonly Color Bg = Color.FromArgb(18, 22, 30);
        private static readonly Color Field = Color.FromArgb(34, 42, 58);
        private static readonly Color Accent = Color.FromArgb(14, 165, 233);
        private static readonly Color TextDim = Color.FromArgb(148, 163, 184);

        private readonly DateTimePicker dtpStart = new()
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd.MM.yyyy HH:mm"
        };
        private readonly NumericUpDown numHours = new() { Minimum = 1, Maximum = 4, Value = 2 };
        private readonly ComboBox cmbSpot = new() { DropDownStyle = ComboBoxStyle.DropDownList };

        public Reservation? CreatedReservation { get; private set; }

        public ReservationDialog(ReservationManager manager, Member member, ParkingSpot[] spots, int spotCount, DateTime simNow)
        {
            float scale;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                scale = Math.Max(1f, g.DpiX / 96f);

            AutoScaleMode = AutoScaleMode.None;
            Text = "Kapalı Otopark Rezervasyonu (10 ₺ Kapora)";
            ClientSize = new Size((int)(460 * scale), (int)(390 * scale));
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Bg;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10f);

            int fieldW = (int)(396 * scale);
            int fieldH = (int)(36 * scale);

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding((int)(28 * scale), (int)(22 * scale), (int)(28 * scale), (int)(16 * scale)),
                BackColor = Bg
            };

            flow.Controls.Add(new Label
            {
                Text = $"{member.FullName} • {member.PlateNumber} (Kat {member.GetPrimaryFloor()})",
                AutoSize = true,
                ForeColor = Accent,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, (int)(14 * scale))
            });

            flow.Controls.Add(MakeCaption("Başlangıç zamanı (en fazla +24 saat)", scale));
            dtpStart.Value = simNow.AddHours(1);
            dtpStart.Size = new Size(fieldW, fieldH);
            dtpStart.Font = new Font("Segoe UI", 10.5f);
            dtpStart.Margin = new Padding(0, 0, 0, (int)(12 * scale));
            flow.Controls.Add(dtpStart);

            flow.Controls.Add(MakeCaption("Süre (1–4 saat, 15 dk tolerans)", scale));
            numHours.Size = new Size((int)(140 * scale), fieldH);
            numHours.BackColor = Field;
            numHours.ForeColor = Color.White;
            numHours.Font = new Font("Segoe UI", 10.5f);
            numHours.Margin = new Padding(0, 0, 0, (int)(12 * scale));
            flow.Controls.Add(numHours);

            flow.Controls.Add(MakeCaption("Park yeri", scale));
            for (int i = 0; i < spotCount; i++)
                if (!spots[i].IsOccupied && spots[i].Floor == member.GetPrimaryFloor())
                    cmbSpot.Items.Add(spots[i]);
            cmbSpot.DisplayMember = nameof(ParkingSpot.SpotCode);
            cmbSpot.Size = new Size(fieldW, fieldH);
            cmbSpot.BackColor = Field;
            cmbSpot.ForeColor = Color.White;
            cmbSpot.Font = new Font("Segoe UI", 10.5f);
            cmbSpot.Margin = new Padding(0, 0, 0, (int)(12 * scale));
            if (cmbSpot.Items.Count > 0) cmbSpot.SelectedIndex = 0;
            flow.Controls.Add(cmbSpot);

            flow.Controls.Add(new Label
            {
                Text = "10 ₺ kapora alınır; zamanında çıkışta düşülür, gelmezse iade edilmez.",
                AutoSize = true,
                MaximumSize = new Size(fieldW, 0),
                ForeColor = TextDim,
                Font = new Font("Segoe UI", 9f)
            });

            var bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = (int)(74 * scale),
                Padding = new Padding((int)(28 * scale), (int)(10 * scale), (int)(28 * scale), (int)(18 * scale)),
                BackColor = Bg
            };

            var btnSave = new Button
            {
                Text = "10 ₺ ÖDE VE AYIRT",
                Dock = DockStyle.Fill,
                BackColor = Accent,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Enabled = cmbSpot.Items.Count > 0
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += (s, e) =>
            {
                if (cmbSpot.SelectedItem is not ParkingSpot spot) return;
                Reservation? r = manager.Create(member, spot, simNow, dtpStart.Value, (int)numHours.Value, out string err);
                if (r == null) { MessageBox.Show(err, "Uyarı"); return; }
                CreatedReservation = r;
                DialogResult = DialogResult.OK;
            };

            bottom.Controls.Add(btnSave);
            Controls.Add(flow);
            Controls.Add(bottom);
        }

        private static Label MakeCaption(string text, float scale) => new()
        {
            Text = text,
            AutoSize = true,
            ForeColor = TextDim,
            Font = new Font("Segoe UI", 9.5f),
            Margin = new Padding(0, 0, 0, (int)(4 * scale))
        };
    }
}