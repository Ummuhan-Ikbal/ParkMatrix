using ParkMatrix.Core.IO;
using ParkMatrix.Core.Models;
using ParkMatrix.Core.Structures;
using ParkMatrix.Core.Services;
using ParkMatrix.UI;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Numerics;
using System.Windows.Forms;
namespace ParkMatrix
{
    public partial class Form1 : Form
    {
        private const int TotalFloors = 3;
        private const int Rows = 8;
        private readonly Dictionary<(int, int), string> wallLabels = new()
{
    { (0, 2), "ASANSÖR" },
    { (0, 7), "MERDİVEN" },
    { (7, 1), "ÇIKIŞ" },
    { (7, 8), "ASANSÖR" }
};
        private const int Cols = 10;
        private const double HourlyRate = 50.0;
        private const int OpenFloor = 4;               // Açık otopark, 4 numaralı "kat" olarak tutulur
        private const int OpenRows = 8;
       private const int OpenCols = 12;
        private const int OpenDisabledSpots = 3;       // Açık otoparkta engelli alanı (A-01 ... A-03)
        private const double OpenHourlyRate = 30.0;    // Kapalı otoparktan %40 ucuz
        private const double ClosedDailyCap = 300.0;   // Günlük ücret tavanı
       private const double OpenDailyCap = 150.0;
        private const int DisabledSpotsOnFloor1 = 5;   // 1. katta engellilere ayrılan alan sayısı (K1-P01 ... K1-P05)

        private readonly char[,] mapGrid = new char[Rows, Cols];
        private readonly ParkingSpot[] spots = new ParkingSpot[110];
        private int spotCount = 0;
        private int currentViewFloor = 1;

        private GridPoint entrancePoint;
        private ParkingGraph parkingGraph;
        // Açık otopark: kendi haritası, girişi ve rota grafı vardır
        private readonly char[,] openGrid = new char[OpenRows, OpenCols];
        private GridPoint openEntrance;
        private ParkingGraph openGraph;
        private static readonly string[] OpenMapLayout =
        {
            "ERRRRRRRRRRR",
            "RPPPPPPPPPPR",
            "RPPPPPPPPPPR",
            "RRRRRRRRRRRR",
            "RPPPPPPPPPPR",
            "RPPPPPPPPPPR",
            "RRRRRRRRRRRR",
            "RPPPPPPPPPPR"
        };

        // Kapalı / Açık otopark geçiş düğmeleri
        private FlowLayoutPanel floorFlowPanel;
        private Button btnLotClosed, btnLotOpen;
        private int lastClosedFloor = 1;

    // Kendi yazdığımız Veri Yapıları
    private readonly AvlTree activeVehiclesAvl = new AvlTree();
        private readonly Trie plateTrie = new Trie();
        private readonly CustomQueue waitingQueue = new CustomQueue();
        private readonly CustomStack undoStack = new CustomStack();
        private readonly CustomStack redoStack = new CustomStack();
        private readonly MemberDirectory memberDirectory = new MemberDirectory();
        private readonly GuestPassTable guestPasses = new GuestPassTable();   // Günlük ziyaretçi kartları (hash tablosu)
        private GuestPass currentGuestPass = null;

        // Geçmiş Fiş Dizisi
        private ParkingRecord[] historyRecords = new ParkingRecord[64];
        private int historyCount = 0;
        private int nextReceiptId = 1006;

        // Oturum ve Zaman Simülasyonu
        private bool isAdminMode = true;
        private Member currentMember = null;
        public bool SwitchAccountRequested { get; private set; }
        private double simulatedExtraHours = 0.0;

        // Animasyon ve Görsel Durum
        private GridPoint[] activePath = null;
        private int animatedStep = 0;
        private ParkingSpot pendingSpot = null;
        private string pendingPlate = string.Empty;
        private string highlightedSpotCode = string.Empty;
        private int hoveredRow = -1, hoveredCol = -1;
        private System.Windows.Forms.Timer pathAnimTimer;

        // Arayüz Bileşenleri
        private BufferedPanel mapCanvas;
        private Button[] btnFloors = new Button[TotalFloors];
        private Label lblSessionBadge;
        private TextBox txtPlate;
        private ListBox lstTrieSuggestions;
        private Button btnUndo, btnRedo, btnTimeSkip, btnDemoFill, btnHistoryReport, btnBigO, btnGuestPasses;
        private Panel queueCard, memberStatusCard;
        private Label lblMemberInfo, lblMemberLiveFee;
        private Label lblTotalVal, lblFreeVal, lblOccupiedVal;
        private Label lblQueueStatus, lblQueueList;
        private Label lblAlgoStats, lblTreeStats;
        private ListBox lstActivityLog;
        private readonly ReservationManager reservationManager = new();
        private Button btnReservation = null!;
        private DateTime CurrentSimTime => DateTime.Now.AddHours(simulatedExtraHours);

        public Form1()
        {
            InitializeComponent();
            this.AutoScaleMode = AutoScaleMode.None;
            this.DoubleBuffered = true;

            CsvManager.LoadMembers(memberDirectory);
            CsvManager.LoadGuestPasses(guestPasses);
            LoadThreeFloorMapFromCsv();
            LoadOpenLot();
            parkingGraph = new ParkingGraph(mapGrid, Rows, Cols);
            LoadPersistentState();
            reservationManager.Load();

            if (!ShowLoginPortal())
            {
                Environment.Exit(0);
                return;
            }

            BuildModernUI();
            ApplyRolePermissions();
            UpdateStats();
            UpdateFloorButtons();
            ShowLotChoiceIfNeeded();

        }

        private bool ShowLoginPortal()
        {
            using (LoginForm login = new LoginForm(memberDirectory, guestPasses))
            {
                if (login.ShowDialog() == DialogResult.OK)
                {
                    isAdminMode = login.IsAdminLogin;
                    currentMember = login.LoggedInMember;
                    currentGuestPass = login.LoggedInGuest;
                    return true;
                }
                return false;
            }
        }


        private void LoadThreeFloorMapFromCsv()
        {
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "map.csv");
            if (!File.Exists(filePath))
            {
                MessageBox.Show("Data/map.csv bulunamadı!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string[] lines = File.ReadAllLines(filePath);
            for (int r = 0; r < Rows && r < lines.Length; r++)
            {
                string[] cells = lines[r].Split(',');
                for (int c = 0; c < Cols && c < cells.Length; c++)
                {
                    string cellText = cells[c].Trim();
                    char ch = cellText.Length > 0 ? cellText[0] : 'W';
                    mapGrid[r, c] = ch;
                    if (ch == 'E') entrancePoint = new GridPoint(r, c);
                }
            }

            spotCount = 0;
            for (int floor = 1; floor <= TotalFloors; floor++)
            {
                int floorSpotIdx = 1;
                for (int r = 0; r < Rows; r++)
                {
                    for (int c = 0; c < Cols; c++)
                    {
                        if (mapGrid[r, c] == 'P')
                        {
                            string code = $"K{floor}-P{floorSpotIdx:D2}";
                            ParkingSpot sp = new ParkingSpot(floor, code, r, c);
                            // Girişe en yakın ilk 5 yer engelli alanı
                            sp.IsDisabledOnly = floor == 1 && floorSpotIdx <= DisabledSpotsOnFloor1;
                            spots[spotCount++] = sp;
                            floorSpotIdx++;
                        }
                    }
                }
            }
        }
        // ================= AÇIK OTOPARK =================

       private void LoadOpenLot()
        {
            for (int r = 0; r<OpenRows; r++)
            {
                for (int c = 0; c < OpenCols; c++)
                    {
                    char ch = OpenMapLayout[r][c];
                    openGrid[r, c] = ch;
                    if (ch == 'E') openEntrance = new GridPoint(r, c);
                }
            }

int idx = 1;
            for (int r = 0; r < OpenRows; r++)
                {
                    for (int c = 0; c < OpenCols; c++)
                        {
                            if (openGrid[r, c] != 'P') continue;
        ParkingSpot sp = new ParkingSpot(OpenFloor, $"A-{idx:D2}", r, c);
        sp.IsDisabledOnly = idx <= OpenDisabledSpots;   // Girişe en yakın 3 yer engelli alanı
        spots[spotCount++] = sp;
        idx++;
                        }
                }
openGraph = new ParkingGraph(openGrid, OpenRows, OpenCols);
        }

        private static bool IsOpenFloor(int floor) => floor == OpenFloor;

        // Ekranda gösterilen otoparkın haritası (açık / kapalı)
        private int CurRows => IsOpenFloor(currentViewFloor) ? OpenRows : Rows;
        private int CurCols => IsOpenFloor(currentViewFloor) ? OpenCols : Cols;
        private char[,] CurGrid => IsOpenFloor(currentViewFloor) ? openGrid : mapGrid;

        private ParkingGraph GraphFor(int floor) => IsOpenFloor(floor) ? openGraph : parkingGraph;
        private GridPoint EntranceFor(int floor) => IsOpenFloor(floor) ? openEntrance : entrancePoint;

        // Rampa cezası sadece kapalı otoparkın üst katları için geçerli
        private static int FloorPenalty(int floor) => IsOpenFloor(floor) ? 0 : (floor - 1) * 6;

        private static string FloorLabel(int floor) => IsOpenFloor(floor) ? "AÇIK OTOPARK" : $"KAT {floor}";

       // Bu plakanın, seçilen otoparkta kullanabileceği boş yer sayısı
        private int CountFreeFor(string plate, bool open)
        {
    int n = 0;
                for (int i = 0; i < spotCount; i++)
                        if (!spots[i].IsOccupied && IsOpenFloor(spots[i].Floor) == open &&
        CanParkOnFloor(spots[i].Floor) && CanUseSpot(spots[i], plate)) n++;
               return n;
           }

        private ParkingSpot FindFreeSpotInLot(string plate, bool open)
        {
                for (int i = 0; i < spotCount; i++)
                        if (!spots[i].IsOccupied && IsOpenFloor(spots[i].Floor) == open &&
        CanParkOnFloor(spots[i].Floor) && CanUseSpot(spots[i], plate)) return spots[i];
                return null;
            }

        private void SwitchLot(bool open)
       {
                if (pathAnimTimer.Enabled) return;
                if (open == IsOpenFloor(currentViewFloor)) return;
    
                if (open)
                    {
        lastClosedFloor = currentViewFloor;
        currentViewFloor = OpenFloor;
                    }
                else
                    {
        currentViewFloor = CanAccessFloor(lastClosedFloor)
                            ? lastClosedFloor
                            : (currentMember != null ? currentMember.GetPrimaryFloor() : 1);
                    }
    activePath = null;
    UpdateFloorButtons();
    mapCanvas.Invalidate();
            }

        // Girişten sonra üyeye "Kapalı mı, açık mı?" sorulur
        private void ShowLotChoiceIfNeeded()
        {
               if (isAdminMode || currentMember == null) return;
                if (activeVehiclesAvl.Search(currentMember.PlateNumber) != null) return;   // Zaten parkta
    
    string plate = currentMember.PlateNumber;
    double disc = currentMember.GetDiscountRate();
    string PriceText (double baseRate) => disc >= 1.0 ? "Ücretsiz" : $"{baseRate * (1.0 - disc):0.##} ₺ / saat";
    
                using (LotChoiceDialog dlg = new LotChoiceDialog(
    currentMember.FullName,
    CountFreeFor(plate, false), CountFreeFor(plate, true),
    PriceText(HourlyRate), PriceText(OpenHourlyRate),
    $"Günlük tavan: {ClosedDailyCap:0} ₺", $"Günlük tavan: {OpenDailyCap:0} ₺"))
                    {
        dlg.ShowDialog();
                        if (dlg.ChoseOpen)
                            {
            lastClosedFloor = currentViewFloor;
            currentViewFloor = OpenFloor;
            UpdateFloorButtons();
            mapCanvas.Invalidate();
                           }
                   }
            }







private void LoadPersistentState()
        {
            Vehicle[] savedVehicles = CsvManager.LoadActiveVehicles();
            for (int i = 0; i < savedVehicles.Length; i++)
            {
                Vehicle v = savedVehicles[i];
                for (int s = 0; s < spotCount; s++)
                {
                    if (spots[s].SpotCode == v.SpotCode)
                    {
                        spots[s].IsOccupied = true;
                        spots[s].PlateNumber = v.PlateNumber;
                        activeVehiclesAvl.Insert(v);
                        plateTrie.Insert(v.PlateNumber, v.SpotCode);
                        break;
                    }
                }
            }

            ParkingRecord[] loadedHistory = CsvManager.LoadHistory();
            for (int i = 0; i < loadedHistory.Length; i++)
            {
                AddHistoryRecordInternal(loadedHistory[i]);
                if (loadedHistory[i].ReceiptId >= nextReceiptId)
                    nextReceiptId = loadedHistory[i].ReceiptId + 1;
            }
        }

        private void SaveAllPersistentData()
        {
            CsvManager.SaveActiveVehicles(activeVehiclesAvl.GetAllSorted());
            CsvManager.SaveHistory(historyRecords, historyCount);
        }

        private void AddHistoryRecordInternal(ParkingRecord rec)
        {
            if (historyCount >= historyRecords.Length)
            {
                ParkingRecord[] bigger = new ParkingRecord[historyRecords.Length * 2];
                Array.Copy(historyRecords, bigger, historyRecords.Length);
                historyRecords = bigger;
            }
            historyRecords[historyCount++] = rec;
        }

        private void BuildModernUI()
        {
            this.Controls.Clear();
            this.Text = "ParkMatrix // Üniversite 3 Katlı Akıllı Otopark Sistemi ";
            this.ClientSize = new Size(1240, 680);
            this.MinimumSize = new Size(1060, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(18, 22, 30);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;

            // --- 1. ÜST BAŞLIK BANDI (Çakışmasız FlowLayout) ---
            Panel headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(24, 29, 40),
                Padding = new Padding(14, 0, 14, 0)
            };
            headerPanel.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(42, 50, 66), 1))
                    e.Graphics.DrawLine(p, 0, headerPanel.Height - 1, headerPanel.Width, headerPanel.Height - 1);
            };
            this.Controls.Add(headerPanel);

            FlowLayoutPanel topLeftFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 11, 0, 0),
                BackColor = Color.Transparent
            };
            headerPanel.Controls.Add(topLeftFlow);

            Label lblBrand = new Label
            {
                Text = "PARKMATRIX",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 0, 14, 0)
            };
            topLeftFlow.Controls.Add(lblBrand);

            lblSessionBadge = new Label
            {
                Text = "",
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 0)
            };
            topLeftFlow.Controls.Add(lblSessionBadge);

            FlowLayoutPanel topRightFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 10, 0, 0),
                BackColor = Color.Transparent
            };
            headerPanel.Controls.Add(topRightFlow);

            btnBigO = CreateFlowButton("BIG-O ANALİZ", Color.FromArgb(13, 148, 136), 125, 30);
            btnBigO.Click += (s, e) =>
            {
                using (ComplexityReportForm bigOForm = new ComplexityReportForm())
                    bigOForm.ShowDialog();
            };
            topRightFlow.Controls.Add(btnBigO);

            btnHistoryReport = CreateFlowButton("GEÇMİŞ FİŞLER && SORT/SEARCH", Color.FromArgb(99, 102, 241), 215, 30);
            btnHistoryReport.Click += (s, e) =>
            {
                ParkingRecord[] currentList = new ParkingRecord[historyCount];
                Array.Copy(historyRecords, currentList, historyCount);
                using (HistoryReportForm report = new HistoryReportForm(currentList))
                    report.ShowDialog();
            };
            topRightFlow.Controls.Add(btnHistoryReport);
            btnGuestPasses = CreateFlowButton("MİSAFİR KARTLARI", Color.FromArgb(124, 58, 237), 150, 30);
            btnGuestPasses.Click += (s, e) =>
                        {
                                using (GuestPassesForm gf = new GuestPassesForm(guestPasses, activeVehiclesAvl))
                    gf.ShowDialog(this);
                           }
            ;
            topRightFlow.Controls.Add(btnGuestPasses);

            Button btnSwitchAccount = CreateFlowButton("HESAP DEĞİŞTİR", Color.FromArgb(51, 65, 85), 140, 30);
            btnSwitchAccount.Margin = new Padding(0);
            btnSwitchAccount.Click += (s, e) =>
            {
                SwitchAccountRequested = true;
                Close();
            };
            topRightFlow.Controls.Add(btnSwitchAccount);

            // --- 2. ANA İÇERİK ALANI ---
            Panel mainBody = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                BackColor = Color.FromArgb(18, 22, 30)
            };
            this.Controls.Add(mainBody);
            mainBody.BringToFront();

            // Sağ Kontrol Sütunu (Ekrana tam oturan 432px genişlik)
            Panel rightColumn = new Panel
            {
                Dock = DockStyle.Right,
                Width = 480,
                Padding = new Padding(10, 0, 0, 0),
                BackColor = Color.Transparent
            };
            mainBody.Controls.Add(rightColumn);
            

            // Sol Harita Konteyneri
            Panel mapWrapper = CreateCardPanel(0, 0, 760, 600);
            mapWrapper.Dock = DockStyle.Fill;
            mainBody.Controls.Add(mapWrapper);
            mapWrapper.BringToFront();

            // Harita Üst Araç Çubuğu
            Panel mapToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                Padding = new Padding(10, 8, 10, 6),
                BackColor = Color.Transparent
            };
            mapWrapper.Controls.Add(mapToolbar);

            FlowLayoutPanel floorFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            mapToolbar.Controls.Add(floorFlow);
            floorFlowPanel = floorFlow;

            for (int f = 0; f < TotalFloors; f++)
            {
                int floorNum = f + 1;
                btnFloors[f] = CreateFlowButton($"{GetFloorShortName(floorNum)} (20/20)", Color.FromArgb(30, 38, 52), 172, 30);
                btnFloors[f].Click += (s, e) =>
                {
                    if (!CanAccessFloor(floorNum)) return;
                    currentViewFloor = floorNum;
                    activePath = null;
                    UpdateFloorButtons();
                    mapCanvas.Invalidate();
                };
                floorFlow.Controls.Add(btnFloors[f]);
            }

            btnTimeSkip = CreateActionButton("+1 SAAT İLERİ SAR", Color.FromArgb(217, 119, 6), 0, 0, 162, 30);
            btnTimeSkip.Dock = DockStyle.Right;
            btnTimeSkip.Click += (s, e) =>
            {
                simulatedExtraHours += 1.0;
                UpdateStats();
                int cancelled = reservationManager.ExpireDue(CurrentSimTime);
                if (cancelled > 0) AddLog($"[REZ] {cancelled} süresi dolan rezervasyon iptal edildi.");
                AddLog($"[ZAMAN] Sistem saati +1 saat ilerletildi (+{simulatedExtraHours:F0} sa).");
            };
            mapToolbar.Controls.Add(btnTimeSkip);

            // Harita Çizim Tuvali
            Panel canvasHolder = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 2, 10, 10),
                BackColor = Color.Transparent
            };
            mapWrapper.Controls.Add(canvasHolder);
            canvasHolder.BringToFront();
            FlowLayoutPanel legend = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                Padding = new Padding(14, 4, 0, 0),
                WrapContents = false,
                BackColor = Color.Transparent
            };
            void AddLegend(Color c, string text)
            {
                legend.Controls.Add(new Panel { Size = new Size(12, 12), BackColor = c, Margin = new Padding(0, 4, 4, 0) });
                legend.Controls.Add(new Label
                {
                    Text = text,
                    AutoSize = true,
                    ForeColor = Color.FromArgb(148, 163, 184),
                    Font = new Font("Segoe UI", 8f),
                    Margin = new Padding(0, 2, 16, 0)
                });
            }
            AddLegend(Color.FromArgb(13, 148, 102), "Boş");
            AddLegend(Color.FromArgb(190, 38, 65), "Dolu");
            AddLegend(Color.FromArgb(56, 189, 248), "Seçili / aracınız");
            AddLegend(Color.FromArgb(250, 204, 21), "A* rotası");
            mapWrapper.Controls.Add(legend);

            // Kapalı / Açık otopark seçici(haritanın en üstünde)
FlowLayoutPanel lotBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
AutoSize = true,
AutoSizeMode = AutoSizeMode.GrowAndShrink,
WrapContents = true,
Padding = new Padding(10, 8, 10, 0),
BackColor = Color.Transparent
            }
            ;
            btnLotClosed = CreateFlowButton("KAPALI OTOPARK", Color.FromArgb(30, 38, 52), 200, 32);
            btnLotOpen = CreateFlowButton("AÇIK OTOPARK", Color.FromArgb(30, 38, 52), 200, 32);
            btnLotClosed.Click += (s, e) => SwitchLot(false);
            btnLotOpen.Click += (s, e) => SwitchLot(true);
            lotBar.Controls.Add(btnLotClosed);
            lotBar.Controls.Add(btnLotOpen);
            mapWrapper.Controls.Add(lotBar);
            lotBar.SendToBack();   // En üstte docklansın

            mapCanvas = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(20, 25, 34),
                Cursor = Cursors.Hand
            };
            mapCanvas.Paint += MapCanvas_Paint;
            mapCanvas.MouseMove += MapCanvas_MouseMove;
            mapCanvas.MouseLeave += (s, e) => { hoveredRow = -1; hoveredCol = -1; mapCanvas.Invalidate(); };
            mapCanvas.MouseClick += MapCanvas_MouseClick;
            canvasHolder.Controls.Add(mapCanvas);

            // --- SAĞ PANEL (içeriğe göre kendi boyutunu ayarlar) ---
            TableLayoutPanel rightRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Color.Transparent
            };
            rightRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            rightRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // istatistik
            rightRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // araç operasyonu
            rightRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // kuyruk (yönetici)
            rightRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // üye durumu (üye)
            rightRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // algoritma + log
            rightColumn.Controls.Add(rightRoot);

            // 1) İstatistik satırı
            TableLayoutPanel kpiRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, 10)
            };
            for (int i = 0; i < 3; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            kpiRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            lblTotalVal = MakeKpi(kpiRow, 0, "TOPLAM", "60", Color.FromArgb(56, 189, 248));
            lblFreeVal = MakeKpi(kpiRow, 1, "BOŞ", "60", Color.FromArgb(52, 211, 153));
            lblOccupiedVal = MakeKpi(kpiRow, 2, "DOLU", "0", Color.FromArgb(248, 113, 113));
            rightRoot.Controls.Add(kpiRow, 0, 0);

            // 2) Araç operasyonu
            TableLayoutPanel opsCard = NewCard();
            AddRow(opsCard, new Label
            {
                Text = "ARAÇ OPERASYONU",
                AutoSize = true,
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 8)
            });

            txtPlate = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                BackColor = Color.FromArgb(18, 22, 30),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                CharacterCasing = CharacterCasing.Upper,
                Text = "34 IST 2026",
                Margin = new Padding(0, 0, 0, 6)
            };
            txtPlate.TextChanged += TxtPlate_TextChanged;
            AddRow(opsCard, txtPlate);

            lstTrieSuggestions = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(15, 19, 26),
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle,
                IntegralHeight = false,
                HorizontalScrollbar = true
            };
            lstTrieSuggestions.SelectedIndexChanged += LstTrieSuggestions_SelectedIndexChanged;
            Panel trieHolder = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
            trieHolder.Height = lstTrieSuggestions.ItemHeight * 3 + 8;
            trieHolder.Controls.Add(lstTrieSuggestions);
            AddRow(opsCard, trieHolder);

            Button btnParkAuto = NewButton("EN YAKIN YERE PARK ET (A*)", Color.FromArgb(14, 165, 233));
            btnParkAuto.Click += (s, e) => StartParkProcess(null);
            AddRow(opsCard, btnParkAuto);

            Button btnExitVehicle = NewButton("ARAÇ ÇIKIŞI YAP && ÜCRET KES", Color.FromArgb(225, 29, 72));
            btnExitVehicle.Click += BtnExitVehicle_Click;
            AddRow(opsCard, btnExitVehicle);

            TableLayoutPanel undoRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0)
            };
            undoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            undoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            undoRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            btnUndo = NewButton("GERİ AL (0)", Color.FromArgb(71, 85, 105));
            btnUndo.Margin = new Padding(0, 0, 4, 0);
            btnUndo.Click += BtnUndo_Click;
            btnRedo = NewButton("YİNELE (0)", Color.FromArgb(71, 85, 105));
            btnRedo.Margin = new Padding(4, 0, 0, 0);
            btnRedo.Click += BtnRedo_Click;
            undoRow.Controls.Add(btnUndo, 0, 0);
            undoRow.Controls.Add(btnRedo, 1, 0);
            AddRow(opsCard, undoRow);
            btnReservation = NewButton("REZERVASYON YAP", Color.FromArgb(2, 132, 199));
            btnReservation.Click += (s, e) =>
            {
                if (isAdminMode || currentMember == null || currentMember.IsGuest)
                {
                    MessageBox.Show("Rezervasyon yalnızca üyelere açıktır.", "Uyarı");
                    return;
                }
                using var dlg = new ReservationDialog(reservationManager, currentMember, spots, spotCount, CurrentSimTime);
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.CreatedReservation != null)
                {
                    AddLog($"[REZ] {dlg.CreatedReservation.Code} -> {dlg.CreatedReservation.SpotCode}");
                    UpdateStats();
                    mapCanvas.Invalidate();
                }
            };
            AddRow(opsCard, btnReservation);
            rightRoot.Controls.Add(opsCard, 0, 1);

            // 3A) Bekleme kuyruğu (yönetici)
            TableLayoutPanel qCard = NewCard();
            queueCard = qCard;
            lblQueueStatus = new Label
            {
                Text = "BEKLEME KUYRUĞU: 0 ARAÇ",
                AutoSize = true,
                ForeColor = Color.FromArgb(250, 204, 21),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 4)
            };
            AddRow(qCard, lblQueueStatus);
            lblQueueList = new Label
            {
                Text = "Kuyruk boş. 3 kat (60 yer) dolduğunda gelen araçlar sıraya alınır.",
                AutoSize = true,
                MaximumSize = new Size(430, 0),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Consolas", 8.5f),
                Margin = new Padding(0, 0, 0, 8)
            };
            AddRow(qCard, lblQueueList);
            btnDemoFill = NewButton("59/60 TEST DOLDUR", Color.FromArgb(99, 102, 241));
            btnDemoFill.Margin = new Padding(0);
            btnDemoFill.Click += BtnDemoFill_Click;
            AddRow(qCard, btnDemoFill);
            rightRoot.Controls.Add(qCard, 0, 2);

            // 3B) Üye durum kartı (üye)
            TableLayoutPanel mCard = NewCard();
            memberStatusCard = mCard;
            memberStatusCard.Visible = false;
            lblMemberInfo = new Label
            {
                Text = "",
                AutoSize = true,
                MaximumSize = new Size(430, 0),
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 4)
            };
            AddRow(mCard, lblMemberInfo);
            lblMemberLiveFee = new Label
            {
                Text = "",
                AutoSize = true,
                MaximumSize = new Size(430, 0),
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            AddRow(mCard, lblMemberLiveFee);
            rightRoot.Controls.Add(mCard, 0, 3);

            // 4) Algoritma bilgisi + etkinlik günlüğü
            TableLayoutPanel logCard = NewCard();
            logCard.AutoSize = false;
            logCard.Margin = new Padding(0);
            lblAlgoStats = new Label
            {
                Text = "A* -> Hedef: -  |  Maliyet: -  |  Süre: -",
                AutoSize = true,
                MaximumSize = new Size(430, 0),
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 4)
            };
            AddRow(logCard, lblAlgoStats);
            lblTreeStats = new Label
            {
                Text = "AVL -> Araç: 0 | Yükseklik: 0 | Üye AVL: 0",
                AutoSize = true,
                MaximumSize = new Size(430, 0),
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 8)
            };
            AddRow(logCard, lblTreeStats);
            lstActivityLog = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(18, 22, 30),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Consolas", 8.5f),
                BorderStyle = BorderStyle.None,
                IntegralHeight = false,
                HorizontalScrollbar = true
            };
            logCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            logCard.RowCount = logCard.RowStyles.Count;
            logCard.Controls.Add(lstActivityLog, 0, logCard.RowCount - 1);
            rightRoot.Controls.Add(logCard, 0, 4);

            UpdateFloorButtons();
            RefreshTrieSuggestions();
            AddLog($"Sistem hazır. Kalıcı CSV yüklendi ({activeVehiclesAvl.Count} aktif araç).");

            pathAnimTimer = new System.Windows.Forms.Timer { Interval = 70 };
            pathAnimTimer.Tick += PathAnimTimer_Tick;
        }

        private static string GetFloorShortName(int floorNum)
        {
            return floorNum switch
            {
                1 => "K1: AKAD./ENG.",
                2 => "K2: MEMUR",
                3 => "K3: ÖĞRENCİ",
                _ => $"KAT {floorNum}"
            };
        }

        // Genel (engelli alanı olmayan) boş yer sayısı
        private int GetFloorFreeCount(int floorNum)
        {
            int freeOnFloor = 0;
            for (int i = 0; i < spotCount; i++)
                if (spots[i].Floor == floorNum && !spots[i].IsOccupied && !spots[i].IsDisabledOnly) freeOnFloor++;
            return freeOnFloor;
        }

        private int GetFloorGeneralTotal(int floorNum)
        {
            int total = 0;
            for (int i = 0; i < spotCount; i++)
                if (spots[i].Floor == floorNum && !spots[i].IsDisabledOnly) total++;
            return total;
        }

        // Engelli alanlarındaki boş / toplam sayısı
        // floorNum = 0 ise tüm otoparklar, aksi halde sadece o kat
        private int GetDisabledFreeCount(int floorNum = 0)
        {
            int free = 0;
            for (int i = 0; i < spotCount; i++)
                if (spots[i].IsDisabledOnly && !spots[i].IsOccupied && (floorNum == 0 || spots[i].Floor == floorNum)) free++;
            return free;
        }


        private int GetDisabledTotal(int floorNum = 0)
        {
            int total = 0;
            for (int i = 0; i < spotCount; i++)
                if (spots[i].IsDisabledOnly && (floorNum == 0 || spots[i].Floor == floorNum)) total++;
            return total;
        }

        // closedOnly = true ise sadece kapalı otoparkın genel boş yerleri
       private int GetGeneralFreeTotal(bool closedOnly = false)
            {
            int free = 0;
            for (int i = 0; i < spotCount; i++)
                if (!spots[i].IsOccupied && !spots[i].IsDisabledOnly && (!closedOnly || !IsOpenFloor(spots[i].Floor))) free++;
            return free;
        }

        private bool IsDisabledDriver(string plate)
        {
            Member m = memberDirectory.FindByPlate(plate);
            return m != null && m.Tier == "Engelli";
        }
        // ---- Ziyaretçi (misafir) kartı yardımcıları ----
        private GuestPass FindActiveGuestPass(string plate)
        {
            GuestPass g = guestPasses.Find(plate);
            return g != null && g.IsValidNow? g : null;
        }

        // Plakanın ücret sınıfı: üye ünvanı > geçerli ziyaretçi kartı > ücretli misafir (yönetici girişi)
        private string ResolveTier(string plate)
        {
            Member m = memberDirectory.FindByPlate(plate);
            if (m != null) return m.Tier;
            return FindActiveGuestPass(plate) != null ? GuestPass.TierName : "Misafir";
        }

       private string FindGuestName(string plate)
        {
    GuestPass g = guestPasses.Find(plate);
                return g != null ? g.FullName : string.Empty;
            }

        private string GuestUntilText()
        {
                return currentGuestPass != null ? currentGuestPass.ValidUntil.ToString("HH:mm") : "23:59";
           }

// Bu plaka bu yeri kullanabilir mi? (engelli alanı sadece Engelli üyelere açık)
private bool CanUseSpot(ParkingSpot spot, string plate)
        {
            return !spot.IsDisabledOnly || IsDisabledDriver(plate);
        }

        // Bu plaka için herhangi bir katta boş yer var mı?
        private bool HasAnyFreeSpotFor(string plate)
        {
            for (int i = 0; i < spotCount; i++)
                if (!spots[i].IsOccupied && CanUseSpot(spots[i], plate)) return true;
            return false;
        }

        // 1. katta (üyenin kullanabileceği) boş yer var mı? Taşma (overflow) kararı için
        private int Floor1FreeFor(Member m)
        {
            int free = GetFloorFreeCount(1);
            if (m != null && m.Tier == "Engelli") free += GetDisabledFreeCount(1);
            return free;
        }

        private bool CanAccessFloor(int floorNum)
        {
            if (isAdminMode || currentMember == null) return true;
            if (IsOpenFloor(floorNum)) return true;   // Açık otopark herkese açık

            Vehicle parked = activeVehiclesAvl.Search(currentMember.PlateNumber);
            if (parked != null && parked.Floor == floorNum) return true;

            if (floorNum == currentMember.GetPrimaryFloor()) return true;
            if (currentMember.HasOverflowPrivilege() && Floor1FreeFor(currentMember) == 0) return true;

            return false;
        }

        private bool CanParkOnFloor(int floorNum)
        {
            if (isAdminMode || currentMember == null) return true;
            if (IsOpenFloor(floorNum)) return true;   // Açık otopark herkese açık
            if (floorNum == currentMember.GetPrimaryFloor()) return true;
            if (currentMember.HasOverflowPrivilege() && Floor1FreeFor(currentMember) == 0) return true;
            return false;
        }

        private void ApplyRolePermissions()
        {
            if (isAdminMode)
            {
                lblSessionBadge.Text = "OTURUM: YÖNETİCİ / OPERATÖR MODU";
                lblSessionBadge.ForeColor = Color.FromArgb(250, 204, 21);

                txtPlate.ReadOnly = false;
                btnUndo.Visible = true;
                btnRedo.Visible = true;
                btnTimeSkip.Visible = true;
                btnHistoryReport.Visible = true;
                btnBigO.Visible = true;
                btnGuestPasses.Visible = true;
                queueCard.Visible = true;
                memberStatusCard.Visible = false;
            }
            else if (currentMember != null)
            {
                int discPct = (int)(currentMember.GetDiscountRate() * 100);
                string discText = discPct >= 100 ? "Ücretsiz" : $"%{discPct} İndirim";
                string permNote = currentMember.IsGuest
                     ? $"Sadece {currentMember.GetPrimaryFloor()}. Kat | Bugün {GuestUntilText()}'a kadar"
                     : currentMember.HasOverflowPrivilege()
                         ? "1. Kat | Doluysa 2-3. Kat"
                         : $"Sadece {currentMember.GetPrimaryFloor()}. Kat";
                string tierLabel = currentMember.IsGuest ? "MİSAFİR KARTI" : currentMember.Tier.ToUpperInvariant();
                lblSessionBadge.Text = $"{tierLabel}: {currentMember.FullName.ToUpperInvariant()} ({permNote} | {discText})";
                lblSessionBadge.ForeColor = Color.FromArgb(52, 211, 153);

                txtPlate.Text = currentMember.PlateNumber;
                txtPlate.ReadOnly = true;
                btnUndo.Visible = false;
                btnRedo.Visible = false;
                btnTimeSkip.Visible = false;
                btnHistoryReport.Visible = false;
                btnBigO.Visible = false;
                btnGuestPasses.Visible = false;
                queueCard.Visible = false;
                memberStatusCard.Visible = true;

                Vehicle parked = activeVehiclesAvl.Search(currentMember.PlateNumber);
                if (parked != null)
                {
                    currentViewFloor = parked.Floor;
                    highlightedSpotCode = parked.SpotCode;
                }
                else
                {
                    currentViewFloor = currentMember.GetPrimaryFloor();
                }
                UpdateFloorButtons();
            }
        }

        private void CalculateFeeDetails(Vehicle v, out double hours, out double baseFee, out double discount, out double finalFee)
        {
            double rawHours = (DateTime.Now - v.EntryTime).TotalHours + simulatedExtraHours;
            hours = Math.Max(1.0, Math.Round(rawHours, 1));
            bool openLot = IsOpenFloor(v.Floor);
            double lotRate = openLot ? OpenHourlyRate : HourlyRate;
            double dailyCap = openLot ? OpenDailyCap : ClosedDailyCap;
                        // Saatlik ücret, her başlanan gün için günlük tavanı geçemez
            baseFee = Math.Min(hours * lotRate, dailyCap * Math.Ceiling(hours / 24.0));
            Member m = memberDirectory.FindByPlate(v.PlateNumber);
            double rate = m != null ? m.GetDiscountRate() : (v.MemberTier == GuestPass.TierName ? 1.0 : 0.0);
            discount = baseFee * rate;
            finalFee = baseFee - discount;
        }

        private void StartParkProcess(ParkingSpot chosenSpot)
        {
            if (pathAnimTimer.Enabled) return;

            string plate = isAdminMode ? txtPlate.Text.Trim().ToUpperInvariant() : currentMember.PlateNumber;
            if (string.IsNullOrWhiteSpace(plate))
            {
                MessageBox.Show("Lütfen geçerli bir plaka girin.", "Uyarı");
                return;
            }

            Vehicle existing = activeVehiclesAvl.Search(plate);
            if (existing != null)
            {
                currentViewFloor = existing.Floor;
                highlightedSpotCode = existing.SpotCode;
                UpdateFloorButtons();
                mapCanvas.Invalidate();
                MessageBox.Show($"{plate} plakalı araç zaten {existing.SpotCode} ({FloorLabel(existing.Floor)}) noktasında park halinde!", "Uyarı");
                return;
            }

            if (waitingQueue.Contains(plate))
            {
                MessageBox.Show($"{plate} plakalı araç zaten giriş bekleme kuyruğunda!", "Uyarı");
                return;
            }

            if (!HasAnyFreeSpotFor(plate))
            {
                waitingQueue.Enqueue(plate);
                UpdateStats();
                AddLog($"[QUEUE] Uygun yer kalmadı! {plate} bekleme kuyruğuna alındı.");
                if (isAdminMode) GenerateNextPlate();
                return;
            }

            Stopwatch sw = Stopwatch.StartNew();
            GridPoint[] bestPath = null;
            ParkingSpot targetSpot = null;
            int minEffectiveCost = int.MaxValue;
            string reqTier = isAdminMode ? "Operatör" : (currentMember?.Tier ?? "Misafir");
            if (chosenSpot == null &&
                reservationManager.All.FirstOrDefault(r => r.Status == "Aktif" && r.PlateNumber == plate && CurrentSimTime >= r.StartTime.AddMinutes(-30)) is { } resSpot)
            {
                ParkingSpot? lockedSpot = Array.Find(spots, s => s != null && s.SpotCode == resSpot.SpotCode);
                if (lockedSpot != null && !lockedSpot.IsOccupied && reservationManager.CanUseSpot(lockedSpot, plate, reqTier, CurrentSimTime, out _))
                    chosenSpot = lockedSpot;
            }
            if (chosenSpot != null)
            {
                if (!CanParkOnFloor(chosenSpot.Floor))
                {
                    MessageBox.Show(
                        $"Ünvanınız ({currentMember.Tier}) şu anda {chosenSpot.Floor}. kata park etme yetkisine sahip değil!",
                        "Yetkisiz Kat",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
                if (!CanUseSpot(chosenSpot, plate))
                {
                    MessageBox.Show(
                        $"{chosenSpot.SpotCode} engelli bireylere ayrılmış bir park alanıdır.\nBu alanı sadece 'Engelli' üyelik tipine sahip araçlar kullanabilir.",
                        "Engelli Park Alanı",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
                if (chosenSpot.IsOccupied)
                {
                    MessageBox.Show($"{chosenSpot.SpotCode} şu anda dolu!", "Uyarı");
                    return;
                }
                bestPath = GraphFor(chosenSpot.Floor).FindShortestPathAStar(EntranceFor(chosenSpot.Floor), new GridPoint(chosenSpot.Row, chosenSpot.Col), out _);
                targetSpot = chosenSpot;
            }
            else
            {
                bool disabledDriver = IsDisabledDriver(plate);
                bool viewOpen = IsOpenFloor(currentViewFloor);
                for (int i = 0; i < spotCount; i++)
                {
                    if (!spots[i].IsOccupied && IsOpenFloor(spots[i].Floor) == viewOpen && CanParkOnFloor(spots[i].Floor) && CanUseSpot(spots[i], plate))
                    {
                        GridPoint[] candidatePath = GraphFor(spots[i].Floor).FindShortestPathAStar(EntranceFor(spots[i].Floor),
                           new GridPoint(spots[i].Row, spots[i].Col),
                            out _);

                        if (candidatePath != null)
                        {
                            int rampPenalty = FloorPenalty(spots[i].Floor);
                            int totalCost = (candidatePath.Length - 1) + rampPenalty;
                            // Engelli sürücü önce kendine ayrılan alanlara yönlendirilir
                            if (disabledDriver && !spots[i].IsDisabledOnly) totalCost += 1000;
                            if (totalCost < minEffectiveCost)
                            {
                                minEffectiveCost = totalCost;
                                bestPath = candidatePath;
                                targetSpot = spots[i];
                            }
                        }
                    }
                }
            }

            sw.Stop();
            if (bestPath == null || targetSpot == null)
            {
                // Görünen otopark dolu: diğer otoparkta yer varsa yönlendirmeyi öner
                bool viewingOpen = IsOpenFloor(currentViewFloor);
                ParkingSpot alt = FindFreeSpotInLot(plate, !viewingOpen);
                               if (alt != null && chosenSpot == null)
                                    {
                    string fromLot = viewingOpen ? "Açık otopark" : "Kapalı otopark";
                    string toLot = viewingOpen ? "kapalı" : "açık";
                                        if (MessageBox.Show($"{fromLot} şu an dolu.\nBunun yerine {toLot} otoparka yönlendirilmek ister misiniz?",
                    "Otopark dolu", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                                            {
                        currentViewFloor = alt.Floor;
                        UpdateFloorButtons();
                        StartParkProcess(null);
                                            }
                                        return;
                                    }
                if (!isAdminMode)
                    MessageBox.Show("Yetkili olduğunuz katta şu an boş yer yok. Lütfen daha sonra tekrar deneyin.",
                                    "Kat dolu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            currentViewFloor = targetSpot.Floor;
            UpdateFloorButtons();

            int totalDist = (bestPath.Length - 1) + FloorPenalty(targetSpot.Floor);
            lblAlgoStats.Text = $"A* -> {FloorLabel(targetSpot.Floor)} ({targetSpot.SpotCode})  |  Maliyet: {totalDist} br  |  {sw.Elapsed.TotalMilliseconds:F2} ms";
            AddLog($"[A*] {plate} -> {FloorLabel(targetSpot.Floor)} / {targetSpot.SpotCode} yönlendiriliyor...");

            highlightedSpotCode = targetSpot.SpotCode;
            activePath = bestPath;
            animatedStep = 0;
            pendingSpot = targetSpot;
            pendingPlate = plate;
            ShowDirections(bestPath, targetSpot, plate);
            pathAnimTimer.Start();
        }

        private void PathAnimTimer_Tick(object sender, EventArgs e)
        {
            if (activePath == null)
            {
                pathAnimTimer.Stop();
                return;
            }

            animatedStep++;
            mapCanvas.Invalidate();

            if (animatedStep >= activePath.Length - 1)
            {
                pathAnimTimer.Stop();
                pendingSpot.IsOccupied = true;
                pendingSpot.PlateNumber = pendingPlate;

                string tier = ResolveTier(pendingPlate);
                int totalDist = (activePath.Length - 1) + FloorPenalty(pendingSpot.Floor);

                Vehicle newVehicle = new Vehicle(pendingPlate, pendingSpot.Floor, pendingSpot.SpotCode, totalDist, tier);
                activeVehiclesAvl.Insert(newVehicle);
                plateTrie.Insert(pendingPlate, pendingSpot.SpotCode);

                undoStack.Push(new ParkAction(ActionType.Park, newVehicle));
                redoStack.Clear();

                SaveAllPersistentData();
                UpdateStats();
                AddLog($"[PARK] {pendingPlate} ({tier}) -> {pendingSpot.SpotCode} yerleşti.");

                if (isAdminMode) GenerateNextPlate();
                RefreshTrieSuggestions();
                mapCanvas.Invalidate();
            }
        }

        private void BtnExitVehicle_Click(object sender, EventArgs e)
        {
            if (pathAnimTimer.Enabled) return;

            string plate = isAdminMode ? txtPlate.Text.Trim().ToUpperInvariant() : currentMember.PlateNumber;
            Vehicle vehicle = activeVehiclesAvl.Search(plate);
            if (vehicle == null)
            {
                MessageBox.Show($"'{plate}' plakalı araç otoparkta bulunamadı.", "Bulunamadı");
                return;
            }

            CalculateFeeDetails(vehicle, out double hours, out double baseFee, out double discount, out double finalFee);
            double deposit = reservationManager.ConsumeDepositOnExit(vehicle.PlateNumber, CurrentSimTime);
            finalFee = Math.Max(0, finalFee - deposit);
            ExecuteVehicleExit(vehicle, recordUndo: true);

            ParkingRecord receipt = new ParkingRecord(
                nextReceiptId++,
                vehicle.PlateNumber,
                vehicle.SpotCode,
                vehicle.MemberTier,
                hours,
                baseFee,
                discount,
                finalFee,
                DateTime.Now
            );
            AddHistoryRecordInternal(receipt);
            SaveAllPersistentData();

            Member owner = memberDirectory.FindByPlate(vehicle.PlateNumber);
            using (ReceiptForm rf = new ReceiptForm(receipt, owner?.FullName ?? FindGuestName(vehicle.PlateNumber)))
                rf.ShowDialog(this);

            ProcessNextInQueueIfAvailable();
        }

        private void ExecuteVehicleExit(Vehicle vehicle, bool recordUndo)
        {
            for (int i = 0; i < spotCount; i++)
            {
                if (spots[i].SpotCode == vehicle.SpotCode)
                {
                    spots[i].IsOccupied = false;
                    spots[i].PlateNumber = string.Empty;
                    break;
                }
            }

            activeVehiclesAvl.Delete(vehicle.PlateNumber);
            plateTrie.Remove(vehicle.PlateNumber);

            if (recordUndo)
            {
                undoStack.Push(new ParkAction(ActionType.Exit, vehicle));
                redoStack.Clear();
            }

            if (highlightedSpotCode == vehicle.SpotCode)
                highlightedSpotCode = string.Empty;

            activePath = null;
            SaveAllPersistentData();
            UpdateStats();
            RefreshTrieSuggestions();
            mapCanvas.Invalidate();
            AddLog($"[ÇIKIŞ] {vehicle.PlateNumber} ayrıldı ({vehicle.SpotCode}).");
        }

        private void ProcessNextInQueueIfAvailable()
        {
            if (waitingQueue.Count > 0 && activeVehiclesAvl.Count < spotCount)
            {
                string nextPlate = waitingQueue.Dequeue();
                UpdateStats();
                AddLog($"[QUEUE] Sıradaki {nextPlate} içeri alınıyor...");
                if (isAdminMode) txtPlate.Text = nextPlate;
                StartParkProcess(null);
            }
        }

        private void BtnDemoFill_Click(object sender, EventArgs e)
        {
            if (pathAnimTimer.Enabled) return;

            string[] cities = { "34", "06", "35", "16", "07", "41", "01" };
            string[] codes = { "ABC", "KLM", "XYZ", "DEF", "PRS", "VYZ", "MNO" };
            Random rnd = new Random();
            int added = 0;

            // Engelli alanları boş bırakılır; genel alanlarda 1 yer kalana kadar doldurulur

            for (int i = 0; i < spotCount && GetGeneralFreeTotal(true) > 1; i++)
                            {
                                if (!spots[i].IsOccupied && !spots[i].IsDisabledOnly && !IsOpenFloor(spots[i].Floor))
                {
                    string plate;
                    do
                    {
                        plate = $"{cities[rnd.Next(cities.Length)]} {codes[rnd.Next(codes.Length)]} {rnd.Next(100, 999)}";
                    } while (activeVehiclesAvl.Search(plate) != null);

                    spots[i].IsOccupied = true;
                    spots[i].PlateNumber = plate;

                    Vehicle v = new Vehicle(plate, spots[i].Floor, spots[i].SpotCode, 5, "Misafir");
                    activeVehiclesAvl.Insert(v);
                    plateTrie.Insert(plate, spots[i].SpotCode);
                    added++;
                }
            }

            SaveAllPersistentData();
            UpdateStats();
            RefreshTrieSuggestions();
            mapCanvas.Invalidate();
            AddLog($"[DEMO] {added} araç yerleştirildi (kapalı otoparkta genel alanda 1 yer + {GetDisabledFreeCount(1)} engelli alanı boş; açık otopark boş).");
        }

        private void BtnUndo_Click(object sender, EventArgs e)
        {
            if (pathAnimTimer.Enabled || undoStack.Count == 0) return;

            ParkAction lastAction = undoStack.Pop();
            redoStack.Push(lastAction);

            if (lastAction.Type == ActionType.Park)
            {
                Vehicle v = activeVehiclesAvl.Search(lastAction.VehicleData.PlateNumber);
                if (v != null)
                {
                    ExecuteVehicleExit(v, recordUndo: false);
                    AddLog($"[UNDO] {v.PlateNumber} park işlemi geri alındı.");
                }
            }
            else if (lastAction.Type == ActionType.Exit)
            {
                RestoreVehicleToSpot(lastAction.VehicleData);
                AddLog($"[UNDO] {lastAction.VehicleData.PlateNumber} çıkışı geri alındı.");
            }

            SaveAllPersistentData();
            UpdateStats();
        }

        private void BtnRedo_Click(object sender, EventArgs e)
        {
            if (pathAnimTimer.Enabled || redoStack.Count == 0) return;

            ParkAction action = redoStack.Pop();
            undoStack.Push(action);

            if (action.Type == ActionType.Park)
            {
                RestoreVehicleToSpot(action.VehicleData);
                AddLog($"[REDO] {action.VehicleData.PlateNumber} tekrar park edildi.");
            }
            else if (action.Type == ActionType.Exit)
            {
                Vehicle v = activeVehiclesAvl.Search(action.VehicleData.PlateNumber);
                if (v != null)
                {
                    ExecuteVehicleExit(v, recordUndo: false);
                    AddLog($"[REDO] {v.PlateNumber} çıkışı yinelendi.");
                }
            }

            SaveAllPersistentData();
            UpdateStats();
        }

        private void RestoreVehicleToSpot(Vehicle v)
        {
            ParkingSpot target = null;
            for (int i = 0; i < spotCount; i++)
            {
                if (spots[i].SpotCode == v.SpotCode && !spots[i].IsOccupied && CanUseSpot(spots[i], v.PlateNumber))
                {
                    target = spots[i];
                    break;
                }
            }

            if (target == null)
            {
                for (int i = 0; i < spotCount; i++)
                {
                    if (!spots[i].IsOccupied && CanUseSpot(spots[i], v.PlateNumber))
                    {
                        target = spots[i];
                        v.Floor = target.Floor;
                        v.SpotCode = target.SpotCode;
                        break;
                    }
                }
            }

            if (target == null) return;

            target.IsOccupied = true;
            target.PlateNumber = v.PlateNumber;
            activeVehiclesAvl.Insert(v);
            plateTrie.Insert(v.PlateNumber, target.SpotCode);
            currentViewFloor = target.Floor;
            highlightedSpotCode = target.SpotCode;

            UpdateFloorButtons();
            RefreshTrieSuggestions();
            mapCanvas.Invalidate();
        }

        private void GenerateNextPlate()
        {
            string[] cities = { "34", "06", "35", "16", "07" };
            string[] letters = { "IST", "ANK", "IZM", "MRX", "KOD" };
            Random rnd = new Random();
            txtPlate.Text = $"{cities[rnd.Next(cities.Length)]} {letters[rnd.Next(letters.Length)]} {rnd.Next(100, 999)}";
        }

        private void TxtPlate_TextChanged(object sender, EventArgs e)
        {
            if (isAdminMode) RefreshTrieSuggestions();
        }

        private void RefreshTrieSuggestions()
        {
            lstTrieSuggestions.Items.Clear();

            if (!isAdminMode && currentMember != null)
            {
                lstTrieSuggestions.Items.Add($" [Üye Plakası] {currentMember.PlateNumber} ({currentMember.Tier})");
                return;
            }

            string query = txtPlate.Text.Trim();
            if (activeVehiclesAvl.Count == 0)
            {
                lstTrieSuggestions.Items.Add(" [Trie] Henüz içeride aktif araç yok.");
                return;
            }

            string[] matches = plateTrie.GetSuggestions(query, 5);
            if (matches.Length == 0)
            {
                lstTrieSuggestions.Items.Add($" [Trie] '{query}' ile eşleşen araç yok.");
            }
            else
            {
                for (int i = 0; i < matches.Length; i++)
                    lstTrieSuggestions.Items.Add($" [Trie Eşleşme] {matches[i]}");
            }
        }

        private void LstTrieSuggestions_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!isAdminMode || lstTrieSuggestions.SelectedItem == null) return;
            string item = lstTrieSuggestions.SelectedItem.ToString();
            if (!item.StartsWith(" [Trie Eşleşme] ")) return;

            string content = item.Replace(" [Trie Eşleşme] ", "");
            int bracketIdx = content.IndexOf('[');
            if (bracketIdx > 0)
            {
                string selectedPlate = content.Substring(0, bracketIdx).Trim();
                Vehicle found = activeVehiclesAvl.Search(selectedPlate);
                if (found != null)
                {
                    txtPlate.TextChanged -= TxtPlate_TextChanged;
                    txtPlate.Text = found.PlateNumber;
                    txtPlate.TextChanged += TxtPlate_TextChanged;

                    currentViewFloor = found.Floor;
                    highlightedSpotCode = found.SpotCode;
                    UpdateFloorButtons();
                    mapCanvas.Invalidate();
                }
            }
        }

        private void MapCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            GetCellAtPoint(e.Location, out int r, out int c);
            if (r != hoveredRow || c != hoveredCol)
            {
                hoveredRow = r;
                hoveredCol = c;
                mapCanvas.Invalidate();
            }
        }

        private void MapCanvas_MouseClick(object sender, MouseEventArgs e)
        {
            GetCellAtPoint(e.Location, out int r, out int c);
            if (r < 0 || c < 0) return;

            ParkingSpot clickedSpot = GetSpotAt(currentViewFloor, r, c);
            if (clickedSpot != null)
            {
                if (clickedSpot.IsOccupied)
                {
                    if (!isAdminMode && currentMember != null && clickedSpot.PlateNumber != currentMember.PlateNumber)
                        return;

                    txtPlate.Text = clickedSpot.PlateNumber;
                    highlightedSpotCode = clickedSpot.SpotCode;
                    mapCanvas.Invalidate();
                }
                else
                {
                    StartParkProcess(clickedSpot);
                }
            }
        }

        private void GetCellAtPoint(Point pt, out int row, out int col)
        {
            int padX = 14, padY = 14, gap = 6;
            int cellW = (mapCanvas.Width - padX * 2 - gap * (CurCols - 1)) / CurCols;
            int cellH = (mapCanvas.Height - padY * 2 - gap * (CurRows - 1)) / CurRows;


            col = (pt.X - padX) / (cellW + gap);
            row = (pt.Y - padY) / (cellH + gap);

            if (row < 0 || row >=CurRows || col < 0 || col >= CurCols)
            {
                row = -1;
                col = -1;
            }
        }

        private ParkingSpot GetSpotAt(int floor, int r, int c)
        {
            for (int i = 0; i < spotCount; i++)
            {
                if (spots[i].Floor == floor && spots[i].Row == r && spots[i].Col == c)
                    return spots[i];
            }
            return null;
        }

        private string MaskPlateIfNeeded(string plate)
        {
            if (isAdminMode) return plate;
            if (currentMember != null && plate == currentMember.PlateNumber) return plate;
            if (plate.Length <= 4) return "****";
            return $"{plate.Substring(0, 2)} *** {plate.Substring(plate.Length - 2)}";
        }
        private void DrawCarIcon(Graphics g, Rectangle cell)
        {
            int w = (int)(cell.Width * 0.44);
            int h = (int)(cell.Height * 0.22);
            int x = cell.X + (cell.Width - w) / 2;
            int y = cell.Y + (int)(cell.Height * 0.14);
            Rectangle body = new Rectangle(x, y, w, h);

            using (SolidBrush bodyBrush = new SolidBrush(Color.FromArgb(240, 255, 255, 255)))
            using (SolidBrush glass = new SolidBrush(Color.FromArgb(150, 60, 70, 95)))
            using (SolidBrush wheel = new SolidBrush(Color.FromArgb(200, 25, 28, 38)))
            using (GraphicsPath path = CreateRoundedRect(body, Math.Max(4, h / 3)))
            {
                int ww = (int)(w * 0.2), wh = Math.Max(3, h / 6);
                g.FillRectangle(wheel, x + (int)(w * 0.12), y - wh / 2, ww, wh);
                g.FillRectangle(wheel, x + (int)(w * 0.68), y - wh / 2, ww, wh);
                g.FillRectangle(wheel, x + (int)(w * 0.12), y + h - wh / 2, ww, wh);
                g.FillRectangle(wheel, x + (int)(w * 0.68), y + h - wh / 2, ww, wh);
                g.FillPath(bodyBrush, path);
                g.FillRectangle(glass, x + (int)(w * 0.60), y + h / 6, (int)(w * 0.17), h - h / 3);
                g.FillRectangle(glass, x + (int)(w * 0.20), y + h / 6, (int)(w * 0.13), h - h / 3);
            }
        }
        private void MapCanvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            int padX = 14, padY = 14, gap = 6;
            int cellW = (mapCanvas.Width - padX * 2 - gap * (CurCols - 1)) / CurCols;
            int cellH = (mapCanvas.Height - padY * 2 - gap * (CurRows - 1)) / CurRows;

            using Font gateFont = new Font("Segoe UI", 8f, FontStyle.Bold);
            using Font spotFont = new Font("Segoe UI", 7.6f, FontStyle.Bold);

            // Yazılar rotadan sonra çizilecek, bu yüzden önce listeye alıyoruz
            var labels = new List<(string Text, Rectangle Rect, Font Font)>();

            // 1) HÜCRELER
            for (int r = 0; r < CurRows; r++)
            {
                for (int c = 0; c < CurCols; c++)
                {
                    int x = padX + c * (cellW + gap);
                    int y = padY + r * (cellH + gap);
                    Rectangle rect = new Rectangle(x, y, cellW, cellH);

                    char cell = CurGrid[r, c];
                    bool isHover = (r == hoveredRow && c == hoveredCol);

                    using (GraphicsPath path = CreateRoundedRect(rect, 8))
                    {
                        if (cell == 'W')
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(30, 36, 48)))
                                g.FillPath(b, path);
                            if (!IsOpenFloor(currentViewFloor) && wallLabels.TryGetValue((r, c), out string wallText))
                                labels.Add((wallText, rect, gateFont));
                        }
                        else if (cell == 'E')
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(2, 132, 199)))
                                g.FillPath(b, path);
                            string label = (currentViewFloor == 1 || IsOpenFloor(currentViewFloor)) ? "GİRİŞ" : $"RAMPA K{currentViewFloor}";
                            labels.Add((label, rect, gateFont));
                        }
                        else if (cell == 'R')
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(44, 52, 68)))
                                g.FillPath(b, path);
                            using (SolidBrush dot = new SolidBrush(Color.FromArgb(90, 102, 125)))
                                g.FillEllipse(dot, x + cellW / 2 - 2, y + cellH / 2 - 2, 4, 4);
                        }
                        else if (cell == 'P')
                        {
                            ParkingSpot spot = GetSpotAt(currentViewFloor, r, c);
                            bool isSelected = spot.SpotCode == highlightedSpotCode;

                            bool isReserved = reservationManager.GetLockedActiveReservation(spot.SpotCode, CurrentSimTime) != null;
                            Color freeColor = spot.IsDisabledOnly
                                ? (isHover ? Color.FromArgb(59, 130, 246) : Color.FromArgb(37, 99, 235))
                                : (isHover ? Color.FromArgb(16, 185, 129) : Color.FromArgb(13, 148, 102));
                            Color fill = spot.IsOccupied
                                ? Color.FromArgb(190, 38, 65)
                                : (isReserved ? Color.FromArgb(217, 119, 6) : freeColor);
                            using (SolidBrush b = new SolidBrush(fill))
                                g.FillPath(b, path);

                            Color borderColor = isSelected
                                ? Color.FromArgb(56, 189, 248)
                                : (isHover ? Color.White
                                    : (spot.IsDisabledOnly ? Color.FromArgb(147, 197, 253) : Color.FromArgb(60, 255, 255, 255)));
                            float borderWidth = isSelected ? 2.6f : (isHover ? 1.8f : (spot.IsDisabledOnly ? 2f : 1f));

                            using (Pen border = new Pen(borderColor, borderWidth))
                                g.DrawPath(border, path);

                            if (spot.IsOccupied)
                            {
                                DrawCarIcon(g, rect);
                                Rectangle textRect = new Rectangle(rect.X, rect.Y + rect.Height * 45 / 100,
                                                                   rect.Width, rect.Height * 55 / 100);
                                labels.Add((spot.IsDisabledOnly
                                    ? $"♿ {spot.SpotCode}\n{MaskPlateIfNeeded(spot.PlateNumber)}"
                                    : $"{spot.SpotCode}\n{MaskPlateIfNeeded(spot.PlateNumber)}", textRect, spotFont));
                            }
                            else
                            {
                                labels.Add((spot.IsDisabledOnly ? $"♿ {spot.SpotCode}\nENGELLİ" : $"{spot.SpotCode}\nBOŞ", rect, spotFont));
                            }
                        }
                    }
                }
            }

            // 2) ROTA (hücrelerin üstünde, yazıların altında)
            if (activePath != null && activePath.Length > 1)
            {
                int limit = Math.Min(animatedStep, activePath.Length - 1);
                using (Pen glowPen = new Pen(Color.FromArgb(70, 250, 204, 21), 8f))
                using (Pen linePen = new Pen(Color.FromArgb(235, 250, 204, 21), 3f))
                {
                    glowPen.StartCap = glowPen.EndCap = LineCap.Round;
                    linePen.StartCap = linePen.EndCap = LineCap.Round;

                    for (int i = 0; i < limit; i++)
                    {
                        Point p1 = GetCellCenter(activePath[i], padX, padY, cellW, cellH, gap);
                        Point p2 = GetCellCenter(activePath[i + 1], padX, padY, cellW, cellH, gap);
                        g.DrawLine(glowPen, p1, p2);
                        g.DrawLine(linePen, p1, p2);
                    }
                }
            }

            // 3) YAZILAR (rotanın üstünde, okunaklı)
            foreach (var (text, rect, font) in labels)
                DrawCenteredText(g, text, rect, font, Color.White);

            // 4) ARAÇ İŞARETİ (en üstte)
            if (activePath != null && activePath.Length > 1)
            {
                int limit = Math.Min(animatedStep, activePath.Length - 1);
                Point carPos = GetCellCenter(activePath[limit], padX, padY, cellW, cellH, gap);
                using (SolidBrush carBrush = new SolidBrush(Color.White))
                using (Pen carRing = new Pen(Color.FromArgb(250, 204, 21), 3f))
                {
                    g.FillEllipse(carBrush, carPos.X - 8, carPos.Y - 8, 16, 16);
                    g.DrawEllipse(carRing, carPos.X - 8, carPos.Y - 8, 16, 16);
                }
            }
        }

        private void UpdateFloorButtons()
        {
            for (int f = 0; f < TotalFloors; f++)
            {
                int floorNum = f + 1;
                int freeOnFloor = GetFloorFreeCount(floorNum);
                bool canAccess = CanAccessFloor(floorNum);

                string label = $"{GetFloorShortName(floorNum)} ({freeOnFloor}/{GetFloorGeneralTotal(floorNum)})";
                if (GetDisabledTotal(floorNum) > 0)
                    label += $" ♿{GetDisabledFreeCount(floorNum)}/{GetDisabledTotal(floorNum)}";
                btnFloors[f].Enabled = canAccess;
                btnFloors[f].Text = canAccess ? label : $"🔒 {label}";
                btnFloors[f].ForeColor = canAccess ? Color.White : Color.FromArgb(100, 116, 139);
                btnFloors[f].BackColor = !canAccess
                    ? Color.FromArgb(22, 26, 36)
                    : (floorNum == currentViewFloor ? Color.FromArgb(14, 165, 233) : Color.FromArgb(30, 38, 52));
            }
            // Kapalı / Açık otopark düğmeleri
            bool viewOpen = IsOpenFloor(currentViewFloor);
                        if (floorFlowPanel != null) floorFlowPanel.Visible = !viewOpen;   // Kat düğmeleri sadece kapalı otoparkta
            if (btnLotClosed != null && btnLotOpen != null)
            {
                int closedTotal = GetFloorGeneralTotal(1) + GetFloorGeneralTotal(2) + GetFloorGeneralTotal(3);
                btnLotClosed.Text = $"KAPALI OTOPARK  {GetGeneralFreeTotal(true)}/{closedTotal} boş  ·  {HourlyRate:0} ₺/sa";
                btnLotOpen.Text = $"AÇIK OTOPARK  {GetFloorFreeCount(OpenFloor)}/{GetFloorGeneralTotal(OpenFloor)} boş  ♿{GetDisabledFreeCount(OpenFloor)}/{GetDisabledTotal(OpenFloor)}  ·  {OpenHourlyRate:0} ₺/sa";
                btnLotClosed.BackColor = viewOpen ? Color.FromArgb(30, 38, 52) : Color.FromArgb(14, 165, 233);
                btnLotOpen.BackColor = viewOpen ? Color.FromArgb(14, 165, 233) : Color.FromArgb(30, 38, 52);
            }
        }

        private void UpdateStats()
        {
            int occupied = activeVehiclesAvl.Count;
            lblTotalVal.Text = spotCount.ToString();
            lblFreeVal.Text = (spotCount - occupied).ToString();
            lblOccupiedVal.Text = occupied.ToString();

            UpdateFloorButtons();
            lblTreeStats.Text = $"AVL -> Araç: {activeVehiclesAvl.Count} | h: {activeVehiclesAvl.GetTreeHeight()} | Üye AVL: {memberDirectory.Count}";

            if (isAdminMode)
            {
                btnUndo.Text = $"GERİ AL ({undoStack.Count})";
                btnUndo.BackColor = undoStack.Count > 0 ? Color.FromArgb(217, 119, 6) : Color.FromArgb(51, 65, 85);

                btnRedo.Text = $"YİNELE ({redoStack.Count})";
                btnRedo.BackColor = redoStack.Count > 0 ? Color.FromArgb(13, 148, 136) : Color.FromArgb(51, 65, 85);

                lblQueueStatus.Text = $"BEKLEME KUYRUĞU: {waitingQueue.Count} ARAÇ";
                if (waitingQueue.Count == 0)
                {
                    lblQueueList.Text = "Kuyruk boş. 3 kat (60 yer) dolduğunda gelen araçlar sıraya alınır.";
                }
                else
                {
                    string[] qItems = waitingQueue.ToArray();
                    string formatted = "";
                    for (int i = 0; i < qItems.Length; i++)
                    {
                        formatted += $"[{i + 1}. {qItems[i]}]";
                        if (i < qItems.Length - 1) formatted += " -> ";
                    }
                    lblQueueList.Text = formatted;
                }
            }
            else if (currentMember != null)
            {
                Vehicle parked = activeVehiclesAvl.Search(currentMember.PlateNumber);
                if (parked != null)
                {
                    CalculateFeeDetails(parked, out double hrs, out double baseFee, out double disc, out double finalFee);
                    lblMemberInfo.Text = $"PARK HALİNDE -> {parked.SpotCode} ({FloorLabel(parked.Floor)})";
                    lblMemberLiveFee.Text = $"Süre: {hrs:F1} sa | Ham: {baseFee:F0} ₺ | İndirim: -{disc:F0} ₺\nGüncel Net Tutar: {finalFee:F2} ₺";
                    if (currentMember.IsGuest)
                                            {
                        bool expired = currentGuestPass != null && !currentGuestPass.IsValidNow;
                        lblMemberLiveFee.Text += expired
                                                    ? "\nMisafir kartı SÜRESİ DOLDU - lütfen aracınızı çıkarın."
                                                    : $"\nMisafir kartı bugün {GuestUntilText()}'a kadar geçerli.";
                     }
                }
                else
                {
                    lblMemberInfo.Text = $"HOŞ GELDİNİZ, {currentMember.FullName.ToUpperInvariant()}";
                    string floorInfo = currentMember.IsGuest
                         ? $"Misafir kartı: sadece {currentMember.GetPrimaryFloor()}. kata park edebilirsiniz. Ücretsiz, bugün {GuestUntilText()}'a kadar geçerli."
                         : currentMember.HasOverflowPrivilege()
                         ? (currentMember.Tier == "Engelli"
                            ? "1. katta size ayrılmış engelli alanları (♿) önceliklidir. Yer kalmazsa 2. ve 3. katlar açılır."
                            : "1. katta yer yoksa 2. ve 3. katlar otomatik açılır. (♿ alanları engelli bireylere ayrılmıştır)")
                        : $"Sadece {currentMember.GetPrimaryFloor()}. katı gezebilir ve park edebilirsiniz.";
                    lblMemberLiveFee.Text = $"{currentMember.PlateNumber} şu an otoparkta değil.\n{floorInfo}";
                }
            }
        }

        private Point GetCellCenter(GridPoint gp, int padX, int padY, int cellW, int cellH, int gap)
        {
            int x = padX + gp.Col * (cellW + gap) + cellW / 2;
            int y = padY + gp.Row * (cellH + gap) + cellH / 2;
            return new Point(x, y);
        }

        private void DrawCenteredText(Graphics g, string text, Rectangle rect, Font font, Color color)
        {
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (SolidBrush brush = new SolidBrush(color))
                g.DrawString(text, font, brush, rect, sf);
        }

        private GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private Panel CreateCardPanel(int x, int y, int w, int h)
        {
            Panel card = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.FromArgb(26, 32, 44)
            };
            card.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(45, 55, 72), 1))
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
            };
            return card;
        }

        private Label CreateKpiCell(TableLayoutPanel table, int col, string title, string initialVal, Color accent)
        {
            Panel box = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(3),
                BackColor = Color.FromArgb(20, 25, 34)
            };
            table.Controls.Add(box, col, 0);

            Label lblTitle = new Label
            {
                Text = title,
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 7f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 20,
                Padding = new Padding(6, 4, 0, 0)
            };
            box.Controls.Add(lblTitle);

            Label lblVal = new Label
            {
                Text = initialVal,
                ForeColor = accent,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Padding = new Padding(6, 0, 0, 0)
            };
            box.Controls.Add(lblVal);
            lblVal.BringToFront();
            return lblVal;
        }

        private Button CreateFlowButton(string text, Color backColor, int w, int h)
        {
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(w, h),
                Padding = new Padding(8, 0, 8, 0),
                Margin = new Padding(0, 0, 8, 0),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Button CreateActionButton(string text, Color backColor, int x, int y, int w, int h)
        {
            Button btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }
        private static void AddRow(TableLayoutPanel t, Control c)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowCount = t.RowStyles.Count;
            t.Controls.Add(c, 0, t.RowCount - 1);
        }

        private TableLayoutPanel NewCard()
        {
            TableLayoutPanel card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Padding = new Padding(12),
                Margin = new Padding(0, 0, 0, 10),
                BackColor = Color.FromArgb(26, 32, 44)
            };
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            card.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(45, 55, 72), 1))
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
            };
            return card;
        }

        private Button NewButton(string text, Color back)
        {
            Button b = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(6, 8, 6, 8),
                Margin = new Padding(0, 0, 0, 6),
                BackColor = back,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private Label MakeKpi(TableLayoutPanel parent, int col, string title, string val, Color accent)
        {
            TableLayoutPanel cell = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Padding = new Padding(10, 8, 10, 8),
                Margin = new Padding(col == 0 ? 0 : 4, 0, col == 2 ? 0 : 4, 0),
                BackColor = Color.FromArgb(26, 32, 44)
            };
            cell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            AddRow(cell, new Label
            {
                Text = title,
                AutoSize = true,
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            });
            Label v = new Label
            {
                Text = val,
                AutoSize = true,
                ForeColor = accent,
                Font = new Font("Segoe UI", 16f, FontStyle.Bold)
            };
            AddRow(cell, v);
            parent.Controls.Add(cell, col, 0);
            return v;
        }
        private const int MetersPerCell = 5;   // 1 hücre ≈ 5 m (kendi ölçeğinize göre değiştirin)

        private List<string> BuildDirections(GridPoint[] path, ParkingSpot spot)
        {
            var steps = new List<string> { "Giriş bariyerinden otoparka girin." };
            if (spot.Floor > 1 && !IsOpenFloor(spot.Floor)) steps.Add($"Rampayı kullanarak Kat {spot.Floor}'e çıkın.");

            if (path.Length >= 2)
            {
                int dr = path[1].Row - path[0].Row;
                int dc = path[1].Col - path[0].Col;
                int run = 1;

                for (int i = 2; i < path.Length; i++)
                {
                    int nr = path[i].Row - path[i - 1].Row;
                    int nc = path[i].Col - path[i - 1].Col;

                    if (nr == dr && nc == dc) { run++; continue; }

                    // dc: yatay eksen (sağ +), dr: dikey eksen (aşağı +)
                    int cross = dc * nr - dr * nc;
                    string turn = cross > 0 ? "sağa" : "sola";
                    steps.Add($"{run * MetersPerCell} m ilerleyin, sonra {turn} dönün.");
                    dr = nr; dc = nc; run = 1;
                }
                steps.Add($"{run * MetersPerCell} m ilerleyin.");
            }
            steps.Add($"{spot.SpotCode} numaralı yere park edin.");
            return steps;
        }

        private void ShowDirections(GridPoint[] path, ParkingSpot spot, string plate)
        {
            List<string> steps = BuildDirections(path, spot);

            // Sadece aracın sahibi kendi oturumundaysa pencere açılır
            bool ownerSession = !isAdminMode && currentMember != null && currentMember.PlateNumber == plate;
                        if (ownerSession && IsOpenFloor(spot.Floor))
                steps.Insert(0, "Açık otoparka yönlendiriliyorsunuz.");
                        else if (ownerSession && spot.Floor != currentMember!.GetPrimaryFloor())

                steps.Insert(0, $"{currentMember.GetPrimaryFloor()}. kat dolu olduğu için {spot.Floor}. kata yönlendiriliyorsunuz.");

            // AddLog en üste eklediği için ters sırayla yazıyoruz
            for (int i = steps.Count - 1; i >= 0; i--)
                AddLog($"[YÖNLENDİR] {i + 1}. {steps[i]}");

            if (ownerSession)
            {
                string text = string.Join("\n", steps.Select((s, i) => $"{i + 1}. {s}"));
                MessageBox.Show(text, $"Yönlendirme: {spot.SpotCode} ({FloorLabel(spot.Floor)})",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        private void AddLog(string msg)
        {
            lstActivityLog.Items.Insert(0, $"{DateTime.Now:HH:mm:ss} {msg}");
        }
    }

    public class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
        }
    }
}