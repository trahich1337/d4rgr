using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Rejoin FPS")]
[assembly: System.Reflection.AssemblyDescription("Пресеты графики GTA V для Rejoin")]
[assembly: System.Reflection.AssemblyVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.4.0.0")]

namespace RejoinFps
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Dashboard());
        }
    }

    internal static class Theme
    {
        internal static readonly Color Page = Color.FromArgb(13, 18, 25);
        internal static readonly Color Card = Color.FromArgb(21, 28, 37);
        internal static readonly Color Field = Color.FromArgb(15, 21, 30);
        internal static readonly Color Border = Color.FromArgb(46, 58, 70);
        internal static readonly Color Text = Color.FromArgb(238, 244, 247);
        internal static readonly Color Muted = Color.FromArgb(163, 177, 191);
        internal static readonly Color Accent = Color.FromArgb(191, 242, 148);
        internal static readonly Color GreenPanel = Color.FromArgb(37, 56, 47);
        internal static readonly Color Warning = Color.FromArgb(255, 194, 116);
        internal static readonly Color Error = Color.FromArgb(255, 147, 149);
        internal static readonly Font Body = new Font("Segoe UI", 10f);
        internal static readonly Font Small = new Font("Segoe UI", 9f);
        internal static readonly Font Strong = new Font("Segoe UI Semibold", 10f);
        internal static readonly Font Section = new Font("Segoe UI Semibold", 12f);
        internal static readonly Font Title = new Font("Segoe UI Semibold", 18f);
        internal static readonly Font Big = new Font("Segoe UI Semibold", 28f);

        internal static GraphicsPath Rounded(RectangleF r, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class Card : Panel
    {
        internal readonly Color Surface;
        private readonly float radius;

        internal Card(Color surface, Color? surround = null, float radius = 16)
        {
            Surface = surface;
            this.radius = radius;
            BackColor = surround ?? Theme.Page;
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var contour = Theme.Rounded(new RectangleF(.5f, .5f, Width - 1, Height - 1),
                radius * e.Graphics.DpiX / 96f))
            using (var fill = new SolidBrush(Surface))
            using (var stroke = new Pen(Theme.Border))
            {
                e.Graphics.FillPath(fill, contour);
                e.Graphics.DrawPath(stroke, contour);
            }
            base.OnPaint(e);
        }
    }

    internal sealed class Art : Panel
    {
        private readonly bool banner;

        internal Art(bool banner)
        {
            this.banner = banner;
            BackColor = Theme.Page;
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Theme.Rounded(new RectangleF(0, 0, Width - 1, Height - 1), banner ? 15 : 11))
            {
                Rectangle r = ClientRectangle;
                if (!banner)
                {
                    using (var fill = new SolidBrush(Theme.Accent)) g.FillPath(fill, path);
                    g.ScaleTransform(Width / 42f, Height / 42f);
                    using (var ink = new SolidBrush(Theme.Page))
                        g.FillPolygon(ink, new[] { new Point(23, 7), new Point(12, 23), new Point(20, 23),
                            new Point(18, 35), new Point(31, 17), new Point(23, 17) });
                    return;
                }

                using (var fill = new LinearGradientBrush(r, Color.FromArgb(25, 46, 39),
                    Color.FromArgb(19, 32, 40), 12f)) g.FillPath(fill, path);
                g.SetClip(path);
                g.ScaleTransform(Width / 944f, Height / 111f);
                using (var line = new Pen(Color.FromArgb(50, Theme.Accent), 1))
                using (var bright = new Pen(Color.FromArgb(125, Theme.Accent), 2.2f))
                using (var dot = new SolidBrush(Theme.Accent))
                {
                    for (int i = 0; i < 8; i++)
                    {
                        int x = 574 + i * 46;
                        g.DrawLine(line, x, 111, x + 65, 0);
                    }
                    for (int y = 22; y < 111; y += 24) g.DrawLine(line, 582, y, 944, y);
                    var spark = new[] { new Point(586, 88), new Point(657, 88), new Point(704, 67),
                        new Point(745, 75), new Point(784, 50), new Point(828, 53), new Point(888, 23), new Point(933, 23) };
                    g.DrawLines(bright, spark);
                    g.FillEllipse(dot, 884, 19, 8, 8);
                }
            }
        }
    }

    internal sealed class DarkButton : Button
    {
        private readonly Color surround;
        private bool primary, selected, hover, pressed;

        internal DarkButton(Color surround)
        {
            this.surround = surround;
            DoubleBuffered = true;
        }

        internal void SetAppearance(bool isPrimary, bool isSelected)
        {
            primary = isPrimary;
            selected = isSelected;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            pressed = e.Button == MouseButtons.Left;
            Invalidate();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture) pressed = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(surround);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float dpi = g.DpiX / 96f;
            float radius = Math.Min((primary ? 14 : 11) * dpi, (Height - 2) / 2f);
            RectangleF bounds = new RectangleF(.65f, .65f, Width - 1.3f, Height - 1.3f);
            Color fill = Color.FromArgb(26, 36, 47);
            Color edge = Theme.Border;
            Color ink = Theme.Text;

            if (!Enabled)
            {
                fill = Color.FromArgb(23, 31, 41);
                ink = Theme.Muted;
            }
            else if (primary)
            {
                fill = pressed && hover ? Color.FromArgb(164, 218, 121) :
                    hover ? Color.FromArgb(216, 252, 182) : Theme.Accent;
                edge = fill;
                ink = Theme.Page;
            }
            else if (selected)
            {
                fill = hover ? Color.FromArgb(49, 72, 57) : Theme.GreenPanel;
                edge = Color.FromArgb(112, 156, 113);
                ink = Theme.Accent;
            }
            else if (hover)
            {
                fill = pressed ? Color.FromArgb(34, 47, 57) : Color.FromArgb(39, 53, 64);
                edge = Color.FromArgb(74, 91, 102);
            }

            using (var outline = Theme.Rounded(bounds, radius))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(edge))
            {
                g.FillPath(brush, outline);
                g.DrawPath(pen, outline);
            }
            if (Focused && ShowFocusCues)
            {
                bounds.Inflate(-3, -3);
                using (var focus = Theme.Rounded(bounds, Math.Max(2, radius - 3)))
                using (var stroke = new Pen(ink) { DashStyle = DashStyle.Dot })
                    g.DrawPath(stroke, focus);
            }
            var label = Rectangle.Inflate(ClientRectangle, -5, 0);
            TextRenderer.DrawText(g, Text, Font, label, ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    internal sealed class MenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.Field; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.Border; } }
        public override Color MenuItemSelected { get { return Theme.GreenPanel; } }
    }

    internal sealed class Dashboard : Form
    {
        private const int RowsPerPage = 4;
        private readonly Label pathText, modeText, statusTitle, statusText, previewCount, backupHint, pageLabel, renderHint;
        private readonly Button fps, balancedButton, apply, restore, backupPicker, nextPage, prevPage;
        private readonly Button[] renderButtons;
        private readonly RenderScale[] renderOptions = { RenderScale.Keep, RenderScale.ThreeQuarters, RenderScale.TwoThirds, RenderScale.Half };
        private readonly DataGridView previewGrid;
        private readonly ToolTip tooltips = new ToolTip();
        private List<Backup> backups = new List<Backup>();
        private Backup selectedBackup;
        private List<Change> displayed = new List<Change>();
        private int page;
        private GraphicsFile file;
        private Preview preview;
        private bool balanced;
        private RenderScale renderScale = RenderScale.Keep;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        internal Dashboard(bool autoDiscover = true)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1000, 668);
            AutoScroll = true;
            Text = "Rejoin FPS";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Page;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            Icon = Icon.ExtractAssociatedIcon(typeof(Program).Assembly.Location);

            Place(this, new Art(false), 28, 22, 42, 42);
            TextAt(this, "Rejoin FPS", Theme.Title, Theme.Text, Theme.Page, 82, 17, 300, 30);
            TextAt(this, "ПРЕСЕТЫ ГРАФИКИ GTA V", Theme.Small, Theme.Muted, Theme.Page, 83, 49, 310, 19);
            Button screenButton = ButtonAt(this, "Экран", 505, 24, 91, 38);
            screenButton.Click += delegate { ShowScreen(); };
            Button colorButton = ButtonAt(this, "Цвет", 608, 24, 88, 38);
            colorButton.Click += delegate { ChooseColor(colorButton); };
            Button redux = ButtonAt(this, "Редукс", 708, 24, 114, 38);
            redux.Click += delegate { ShowRedux(); };
            Button find = ButtonAt(this, "Найти игру", 834, 24, 138, 38);
            find.Click += delegate { FindTarget(); };

            var banner = Place(this, new Art(true), 28, 82, 944, 111);
            var bannerTitle = TextAt(banner, "Больше кадров в Rejoin", Theme.Big, Theme.Text,
                Color.Transparent, 21, 14, 600, 50);
            var bannerSub = TextAt(banner, "Облегчи графику GTA V и проверь FPS на своём маршруте.",
                Theme.Body, Color.FromArgb(196, 214, 207), Color.Transparent, 24, 70, 550, 24);
            bannerTitle.TabStop = false;
            bannerSub.TabStop = false;

            var editing = Place(this, new Card(Theme.Card), 28, 210, 582, 362);
            TextAt(editing, "Источник настроек", Theme.Section, Theme.Text, Theme.Card, 18, 13, 350, 25);
            var pathField = Place(editing, new Card(Theme.Field, Theme.Card, 10), 18, 47, 408, 33);
            pathText = TextAt(pathField, "Файл ещё не выбран", Theme.Body, Theme.Text, Theme.Field,
                11, 3, 386, 27);
            Button browse = ButtonAt(editing, "Выбрать…", 436, 46, 128, 35);
            browse.Click += delegate { Browse(); };
            modeText = TextAt(editing, "", Theme.Small, Theme.Muted, Theme.Card, 18, 84, 546, 20);

            TextAt(editing, "Пресет", Theme.Section, Theme.Text, Theme.Card, 18, 110, 215, 24);
            fps = ButtonAt(editing, "Максимум FPS", 18, 139, 268, 39);
            balancedButton = ButtonAt(editing, "Баланс", 296, 139, 268, 39);
            fps.Click += delegate { ChooseProfile(false); };
            balancedButton.Click += delegate { ChooseProfile(true); };
            tooltips.SetToolTip(fps, "Текстуры и отражения «Нормально», дальность 25%.");
            tooltips.SetToolTip(balancedButton, "Текстуры и отражения «Высоко», дальность 36%.");

            TextAt(editing, "Предпросмотр", Theme.Section, Theme.Text, Theme.Card, 18, 189, 250, 24);
            previewCount = TextAt(editing, "", Theme.Small, Theme.Muted, Theme.Card, 234, 191, 166, 20);
            previewCount.TextAlign = ContentAlignment.MiddleRight;
            prevPage = ButtonAt(editing, "‹", 420, 188, 34, 26);
            prevPage.AccessibleName = "Предыдущие параметры";
            prevPage.Click += delegate { ShowPage(page - 1); };
            pageLabel = TextAt(editing, "", Theme.Small, Theme.Muted, Theme.Card, 456, 190, 72, 22);
            pageLabel.TextAlign = ContentAlignment.MiddleCenter;
            nextPage = ButtonAt(editing, "›", 530, 188, 34, 26);
            nextPage.AccessibleName = "Следующие параметры";
            nextPage.Click += delegate { ShowPage(page + 1); };
            previewGrid = Place(editing, MakeGrid(), 18, 222, 546, 116);
            previewGrid.MouseWheel += delegate(object sender, MouseEventArgs e)
            {
                if (e.Delta != 0) ShowPage(page - Math.Sign(e.Delta));
            };

            var render = Place(this, new Card(Theme.Card), 626, 210, 346, 164);
            TextAt(render, "Масштаб рендера", Theme.Section, Theme.Text, Theme.Card, 18, 13, 310, 25);
            TextAt(render, "Меньше пикселей в кадре для видеокарты.", Theme.Small, Theme.Muted,
                Theme.Card, 18, 43, 310, 22);
            renderButtons = new[] {
                ButtonAt(render, "Как в игре", 18, 74, 108, 37),
                ButtonAt(render, "¾", 134, 74, 59, 37),
                ButtonAt(render, "⅔", 201, 74, 59, 37),
                ButtonAt(render, "½", 268, 74, 60, 37)
            };
            for (int i = 0; i < renderButtons.Length; i++)
            {
                RenderScale option = renderOptions[i];
                renderButtons[i].Click += delegate { renderScale = option; RefreshPreview(); };
            }
            renderHint = TextAt(render, "", Theme.Small, Theme.Muted, Theme.Card, 18, 120, 310, 25);

            var recovery = Place(this, new Card(Theme.Card), 626, 389, 346, 183);
            TextAt(recovery, "Резервные копии", Theme.Section, Theme.Text, Theme.Card, 18, 13, 310, 25);
            backupHint = TextAt(recovery, "Копия сохраняется перед изменением.", Theme.Small,
                Theme.Muted, Theme.Card, 18, 43, 310, 22);
            backupPicker = ButtonAt(recovery, "Нет резервных копий", 18, 76, 310, 34);
            backupPicker.AccessibleName = "Выбрать резервную копию";
            backupPicker.Click += delegate { PickBackup(); };
            restore = ButtonAt(recovery, "Восстановить копию", 18, 123, 310, 39);
            restore.Click += delegate { Restore(); };

            Place(this, new Panel { BackColor = Theme.Border }, 28, 590, 944, 1);
            statusTitle = TextAt(this, "Выбери файл настроек", Theme.Section, Theme.Text, Theme.Page,
                28, 603, 650, 23);
            statusText = TextAt(this, "Перед применением закрой игру.", Theme.Small, Theme.Muted,
                Theme.Page, 28, 628, 650, 20);
            apply = ButtonAt(this, "Применить пресет  →", 718, 604, 254, 45, true);
            apply.Click += delegate { Apply(); };
            apply.EnabledChanged += delegate { PaintButton(apply, true, false); };
            restore.EnabledChanged += delegate { PaintButton(restore, false, false); };
            PaintButton(fps, false, true);
            AllowDrop = true;
            DragEnter += HandleDragEnter;
            DragDrop += HandleDrop;
            ResumeLayout(false);
            UpdateRestore();

            if (autoDiscover) FindTarget();
            else RefreshPreview();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int enabled = 1;
            if (DwmSetWindowAttribute(Handle, 20, ref enabled, sizeof(int)) != 0)
                DwmSetWindowAttribute(Handle, 19, ref enabled, sizeof(int));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Rectangle desktop = Screen.FromControl(this).WorkingArea;
            if (Width > desktop.Width || Height > desktop.Height)
            {
                Size = new Size(Math.Min(Width, desktop.Width), Math.Min(Height, desktop.Height));
                Location = new Point(desktop.Left + (desktop.Width - Width) / 2,
                    desktop.Top + (desktop.Height - Height) / 2);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tooltips.Dispose();
            base.Dispose(disposing);
        }

        private static T Place<T>(Control parent, T control, int x, int y, int w, int h) where T : Control
        {
            control.SetBounds(x, y, w, h);
            parent.Controls.Add(control);
            return control;
        }

        private static Label TextAt(Control parent, string text, Font font, Color ink, Color background,
                                    int x, int y, int w, int h)
        {
            return Place(parent, new Label {
                Text = text, Font = font, ForeColor = ink, BackColor = background,
                AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false
            }, x, y, w, h);
        }

        private static Button ButtonAt(Control parent, string text, int x, int y, int w, int h, bool primary = false)
        {
            var card = parent as Card;
            var button = new DarkButton(card == null ? parent.BackColor : card.Surface) {
                Text = text, Font = Theme.Strong, FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false, Cursor = Cursors.Hand, UseMnemonic = false
            };
            PaintButton(button, primary, false);
            return Place(parent, button, x, y, w, h);
        }

        private static void PaintButton(Button button, bool primary, bool selected)
        {
            ((DarkButton)button).SetAppearance(primary, selected);
        }

        private static DataGridView MakeGrid()
        {
            var grid = new DataGridView {
                BackgroundColor = Theme.Field, BorderStyle = BorderStyle.None, GridColor = Theme.Border,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, RowHeadersVisible = false,
                EnableHeadersVisualStyles = false, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None, ColumnHeadersHeight = 23,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ReadOnly = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
                AllowUserToResizeColumns = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ScrollBars = ScrollBars.None, AccessibleName = "Предпросмотр параметров графики"
            };
            grid.RowTemplate.Height = 23;
            grid.DefaultCellStyle = new DataGridViewCellStyle {
                Font = Theme.Small, BackColor = Theme.Field, ForeColor = Theme.Text,
                SelectionBackColor = Color.FromArgb(37, 53, 59), SelectionForeColor = Theme.Text,
                Padding = new Padding(6, 0, 0, 0)
            };
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle {
                Font = Theme.Small, BackColor = Theme.Card, ForeColor = Theme.Muted,
                SelectionBackColor = Theme.Card, SelectionForeColor = Theme.Muted, Padding = new Padding(6, 0, 0, 0)
            };
            foreach (var column in new[] {
                new DataGridViewTextBoxColumn { HeaderText = "Параметр", FillWeight = 50 },
                new DataGridViewTextBoxColumn { HeaderText = "В файле", FillWeight = 25 },
                new DataGridViewTextBoxColumn { HeaderText = "Будет", FillWeight = 25 }
            })
            {
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
                grid.Columns.Add(column);
            }
            return grid;
        }

        private void ChooseProfile(bool useBalanced)
        {
            balanced = useBalanced;
            PaintButton(fps, false, !balanced);
            PaintButton(balancedButton, false, balanced);
            RefreshPreview();
        }

        private void SetStatus(string title, string detail, Color tone)
        {
            statusTitle.Text = title;
            statusTitle.ForeColor = tone;
            statusText.Text = detail;
            tooltips.SetToolTip(statusText, detail);
        }

        private void FindTarget()
        {
            string gateMp = Discovery.GateMpSettings();
            if (File.Exists(gateMp))
            {
                SetTarget(gateMp);
                return;
            }
            string game = Discovery.LauncherGameFolder();
            if (game != null)
            {
                string settings = Path.Combine(game, "settings.xml");
                SetTarget(File.Exists(settings) ? settings : Path.Combine(game, "commandline.txt"));
                return;
            }

            var configs = Discovery.ConfigFolders().Select(folder => Path.Combine(folder, "settings.xml"))
                .Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (configs.Count == 1)
            {
                SetTarget(configs[0]);
                return;
            }
            RefreshPreview();
            SetStatus(configs.Count > 1 ? "Найдено несколько файлов GTA V" : "Папка Rejoin не найдена",
                "Нажми «Выбрать…» и укажи gta5_settings.xml или GTA5.exe.", Theme.Warning);
        }

        private void Browse()
        {
            using (var picker = new OpenFileDialog())
            {
                picker.Title = "Выбери файл настроек GateMP или GTA V";
                picker.Filter = "Настройки GTA V и GateMP (*.xml, *.exe)|*.xml;*.exe|Все файлы|*.*";
                picker.CheckFileExists = true;
                picker.RestoreDirectory = true;
                picker.InitialDirectory = file != null ? Path.GetDirectoryName(file.Path) :
                    Discovery.LauncherGameFolder() ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (picker.ShowDialog(this) == DialogResult.OK) OpenSelection(picker.FileName);
            }
        }

        private void HandleDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void HandleDrop(object sender, DragEventArgs e)
        {
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null && paths.Length == 1) OpenSelection(paths[0]);
        }

        private void OpenSelection(string path)
        {
            string name = Path.GetFileName(path);
            bool gameExe = name.Equals("GTA5.exe", StringComparison.OrdinalIgnoreCase);
            bool commandFile = name.Equals("commandline.txt", StringComparison.OrdinalIgnoreCase);
            if (gameExe || commandFile)
            {
                string folder = Path.GetDirectoryName(path);
                if (File.Exists(Path.Combine(folder, "GTA5.exe")))
                {
                    SetTarget(Path.Combine(folder, "commandline.txt"));
                    return;
                }
            }
            else if (GraphicsFile.IsSettingsName(name))
            {
                SetTarget(path);
                return;
            }
            SetStatus("Файл не подходит", "Выбери gta5_settings.xml, settings.xml или GTA5.exe.", Theme.Warning);
        }

        internal void SetTarget(string path)
        {
            file = new GraphicsFile(path);
            renderScale = RenderScale.Keep;
            pathText.Text = file.Path;
            tooltips.SetToolTip(pathText, file.Path);
            modeText.Text = file.IsGateMp ? "GateMP · настройки графики Rejoin" :
                file.IsXml ? "Режим XML · параметры текущего профиля игры" :
                "Режим запуска GTA V · MSAA проверь в настройках игры";
            RefreshPreview();
            RefreshBackups();
        }

        private void RefreshPreview()
        {
            preview = null;
            if (file != null)
            {
                try { preview = file.Read(balanced, renderScale); }
                catch (Exception exception)
                {
                    if (!IsFileError(exception)) throw;
                    SetStatus("Не удалось прочитать настройки", exception.Message, Theme.Error);
                }
            }

            displayed = (preview == null ? GraphicsFile.Sample(balanced) : preview.Changes).ToList();
            ShowPage(0);
            RefreshRenderControls();
            apply.Enabled = preview != null && preview.Count > 0;
            previewCount.Text = preview == null ? "Значения пресета" : "Изменится: " + preview.Count;

            if (file == null)
                SetStatus("Выбери файл настроек", "Можно перетащить gta5_settings.xml или settings.xml в окно.", Theme.Text);
            else if (preview != null && preview.Count == 0)
                SetStatus("Пресет уже применён", "Параметры в файле совпадают с выбранным пресетом.", Theme.Accent);
            else if (preview != null)
                SetStatus("Можно применить пресет", preview.Original == null ?
                    "Будет создан commandline.txt. Его можно убрать через восстановление." :
                    "Перед изменением закрой игру. Исходный файл будет сохранён.", Theme.Text);
        }

        private void RefreshRenderControls()
        {
            bool enabled = preview != null && preview.SupportsRenderScale;
            for (int i = 0; i < renderButtons.Length; i++)
            {
                renderButtons[i].Enabled = enabled;
                PaintButton(renderButtons[i], false, enabled && renderOptions[i] == renderScale);
            }
            if (!enabled)
            {
                renderHint.Text = "Доступно через XML настроек GTA V Legacy.";
                return;
            }
            switch (renderScale)
            {
                case RenderScale.ThreeQuarters: renderHint.Text = "На 44% меньше пикселей, чем при 100%."; break;
                case RenderScale.TwoThirds: renderHint.Text = "На 56% меньше пикселей, чем при 100%."; break;
                case RenderScale.Half: renderHint.Text = "На 75% меньше пикселей, чем при 100%."; break;
                default:
                    Change current = preview.Changes.First(change => change.Setting.XmlName == "SamplingMode");
                    renderHint.Text = "Сейчас: " + current.Setting.Display(current.Before) + ". Для теста выбери ¾.";
                    break;
            }
        }

        private void ShowPage(int index)
        {
            int pages = Math.Max(1, (displayed.Count + RowsPerPage - 1) / RowsPerPage);
            page = Math.Min(Math.Max(0, index), pages - 1);
            prevPage.Enabled = page > 0;
            nextPage.Enabled = page + 1 < pages;
            pageLabel.Text = (page + 1) + " / " + pages;
            previewGrid.Rows.Clear();
            foreach (Change change in displayed.Skip(page * RowsPerPage).Take(RowsPerPage))
            {
                string after = preview != null && !change.Available ? "—" : change.Setting.Display(change.After);
                int rowIndex = previewGrid.Rows.Add(change.Setting.Label, change.Setting.Display(change.Before), after);
                DataGridViewRow row = previewGrid.Rows[rowIndex];
                row.Cells[1].Style.ForeColor = Theme.Muted;
                row.Cells[2].Style.ForeColor = change.Changed ? Theme.Accent : Theme.Muted;
                if (!change.Available && preview != null)
                    row.Cells[2].ToolTipText = "Такого параметра нет в выбранном файле.";
            }
            previewGrid.ClearSelection();
        }

        private void RefreshBackups(bool selectLatest = false)
        {
            string selected = selectLatest || selectedBackup == null ? null : selectedBackup.Path;
            backups.Clear();
            selectedBackup = null;
            if (file != null)
            {
                try
                {
                    backups = file.ListBackups();
                    selectedBackup = backups.FirstOrDefault(item => item.Path == selected) ?? backups.FirstOrDefault();
                }
                catch (Exception exception)
                {
                    if (!IsFileError(exception)) throw;
                    backupHint.Text = "Не удалось прочитать папку с копиями.";
                    tooltips.SetToolTip(backupHint, exception.Message);
                    UpdateRestore();
                    return;
                }
            }
            backupHint.Text = backups.Count == 0 ? "Копия появится после применения." :
                "Выбери сохранённую версию по времени.";
            tooltips.SetToolTip(backupHint, backupHint.Text);
            UpdateRestore();
        }

        private void UpdateRestore()
        {
            bool hasBackup = selectedBackup != null;
            restore.Enabled = hasBackup;
            backupPicker.Enabled = hasBackup;
            backupPicker.Text = hasBackup ? selectedBackup + "   ▾" : "Нет резервных копий";
            tooltips.SetToolTip(backupPicker, hasBackup ? selectedBackup.Path : "Резервных копий пока нет.");
        }

        private void PickBackup()
        {
            var menu = new ContextMenuStrip {
                Renderer = new ToolStripProfessionalRenderer(new MenuColors()),
                ShowImageMargin = false, ForeColor = Theme.Text, BackColor = Theme.Field, Font = Theme.Body
            };
            foreach (Backup backup in backups)
            {
                var row = new ToolStripMenuItem(backup.ToString()) { ForeColor = Theme.Text };
                row.Click += delegate { selectedBackup = backup; UpdateRestore(); };
                menu.Items.Add(row);
            }
            menu.Closed += delegate { menu.Dispose(); };
            menu.Show(backupPicker, new Point(0, backupPicker.Height));
        }

        private void Apply()
        {
            if (file == null || preview == null || !GameClosed()) return;
            try
            {
                if (!file.Apply(preview))
                {
                    RefreshPreview();
                    SetStatus("Файл изменился", "Предпросмотр обновлён. Проверь его и снова нажми «Применить».", Theme.Warning);
                    return;
                }
                RefreshBackups(true);
                RefreshPreview();
                SetStatus("Пресет записан", file.IsXml ? "Запусти Rejoin и проверь настройки графики." :
                    "Запусти Rejoin и проверь действие параметров запуска в игре.", Theme.Accent);
            }
            catch (Exception exception)
            {
                if (!IsFileError(exception)) throw;
                SetStatus("Не удалось применить пресет", exception.Message, Theme.Error);
            }
        }

        private void Restore()
        {
            Backup backup = selectedBackup;
            if (file == null || backup == null || !GameClosed()) return;
            string action = backup.WasAbsent ? "Убрать созданный программой commandline.txt?" :
                "Восстановить настройки из выбранной копии?";
            if (MessageBox.Show(this, action + "\n\nТекущая версия будет сохранена отдельно.",
                "Восстановление", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try
            {
                byte[] current = file.ReadCurrent();
                if (!file.Restore(backup, current))
                {
                    RefreshPreview();
                    SetStatus("Файл изменился", "Проверь настройки и повтори восстановление.", Theme.Warning);
                    return;
                }
                RefreshBackups(true);
                RefreshPreview();
                SetStatus("Настройки восстановлены", "Можно снова запустить Rejoin.", Theme.Accent);
            }
            catch (Exception exception)
            {
                if (!IsFileError(exception)) throw;
                SetStatus("Не удалось восстановить копию", exception.Message, Theme.Error);
            }
        }

        private bool GameClosed()
        {
            foreach (string name in new[] { "GTA5", "GTA5_BE", "GTA5_Enhanced", "GateMP_GameProcess" })
            {
                Process[] running = Process.GetProcessesByName(name);
                foreach (Process process in running) process.Dispose();
                if (running.Length == 0) continue;
                SetStatus("GTA V сейчас запущена", "Закрой игру, чтобы она не перезаписала настройки при выходе.", Theme.Warning);
                return false;
            }
            return true;
        }

        private static bool IsFileError(Exception exception)
        {
            return exception is IOException || exception is UnauthorizedAccessException ||
                exception is InvalidDataException || exception is System.Xml.XmlException ||
                exception is ArgumentException;
        }

        private void ChooseColor(Button anchor)
        {
            var menu = new ContextMenuStrip {
                Renderer = new ToolStripProfessionalRenderer(new MenuColors()), ShowImageMargin = false,
                BackColor = Theme.Field, Font = Theme.Body
            };
            var nvidia = new ToolStripMenuItem("NVIDIA · 55%") { ForeColor = Theme.Text };
            var amd = new ToolStripMenuItem("AMD · 105%") { ForeColor = Theme.Text };
            nvidia.Click += delegate { ShowColor(true); };
            amd.Click += delegate { ShowColor(false); };
            menu.Items.AddRange(new ToolStripItem[] { nvidia, amd });
            menu.Closed += delegate { menu.Dispose(); };
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        private static ComboBox ScreenPicker(Form form, string label, int x, int y, int width)
        {
            return Place(form, new ComboBox {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Theme.Field, ForeColor = Theme.Text, Font = Theme.Body,
                AccessibleName = label, MaxDropDownItems = 10
            }, x, y, width, 30);
        }

        private void ShowScreen()
        {
            if (file == null || !file.IsXml)
            {
                MessageBox.Show(this, "Запусти Rejoin один раз, затем выбери его gta5_settings.xml.",
                    "Настройки экрана", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DisplayMode current;
            try { current = file.ReadDisplay(); }
            catch (Exception error)
            {
                if (!IsFileError(error)) throw;
                MessageBox.Show(this, error.Message, "Настройки экрана", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var dialog = new Form {
                Text = "Экран Rejoin", StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                ShowInTaskbar = false, BackColor = Theme.Page, ForeColor = Theme.Text, Icon = Icon,
                AutoScaleMode = AutoScaleMode.Dpi, AutoScaleDimensions = new SizeF(96, 96),
                ClientSize = new Size(532, 365)
            })
            {
                TextAt(dialog, "Экран Rejoin", Theme.Title, Theme.Text, Theme.Page, 20, 12, 492, 36);
                Label currentLabel = TextAt(dialog, "В файле: " + current, Theme.Small, Theme.Muted,
                    Theme.Page, 21, 51, 492, 24);
                TextAt(dialog, "Монитор для подбора разрешений", Theme.Small, Theme.Muted, Theme.Page, 21, 83, 492, 22);
                ComboBox monitor = ScreenPicker(dialog, "Монитор для подбора разрешений", 21, 108, 490);

                TextAt(dialog, "Формат", Theme.Small, Theme.Muted, Theme.Page, 21, 145, 492, 22);
                Button[] aspects = {
                    ButtonAt(dialog, "16:9", 21, 171, 154, 36),
                    ButtonAt(dialog, "16:10", 189, 171, 154, 36),
                    ButtonAt(dialog, "4:3", 357, 171, 154, 36)
                };
                int[] horizontal = { 16, 16, 4 };
                int[] vertical = { 9, 10, 3 };
                int active = 0;
                for (int i = 0; i < aspects.Length; i++)
                    if (current.Width * vertical[i] == current.Height * horizontal[i]) active = i;

                TextAt(dialog, "Разрешение и частота", Theme.Small, Theme.Muted, Theme.Page, 21, 216, 492, 22);
                ComboBox modes = ScreenPicker(dialog, "Разрешение и частота", 21, 241, 490);
                Label result = TextAt(dialog, "", Theme.Small, Theme.Muted, Theme.Page, 21, 278, 490, 22);
                Button scaling = ButtonAt(dialog, "Как растянуть", 21, 314, 158, 36);
                Button save = ButtonAt(dialog, "Применить экран", 326, 314, 185, 36, true);
                scaling.Click += delegate {
                    MessageBox.Show(dialog,
                        "Панель управления NVIDIA → Дисплей → Регулировка размера и положения рабочего стола.\n\n" +
                        "Выбери нужный монитор, на вкладке масштабирования поставь «Во весь экран» и «ГП». " +
                        "Если есть галочка переопределения режима масштабирования игры, включи её и нажми «Применить».",
                        "Растяжение на весь экран", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };

                Screen[] screens = Screen.AllScreens;
                for (int i = 0; i < screens.Length; i++)
                {
                    Screen device = screens[i];
                    monitor.Items.Add("Экран " + (i + 1) + " · " + device.Bounds.Width + "×" +
                        device.Bounds.Height + (device.Primary ? " · основной" : ""));
                }
                Action refresh = delegate
                {
                    modes.Items.Clear();
                    for (int i = 0; i < aspects.Length; i++) PaintButton(aspects[i], false, i == active);
                    if (monitor.SelectedIndex >= 0)
                    {
                        Screen device = screens[monitor.SelectedIndex];
                        var choices = ScreenModes.ForAspect(ScreenModes.Read(device.DeviceName), horizontal[active],
                            vertical[active], device.Bounds.Width, device.Bounds.Height, current.RefreshRate);
                        modes.Items.AddRange(choices.Cast<object>().ToArray());
                        if (choices.Count != 0)
                            modes.SelectedIndex = Math.Max(0, choices.FindIndex(choice => choice.Matches(current)));
                    }
                    result.ForeColor = Theme.Muted;
                    result.Text = modes.Items.Count == 0 ? "Монитор не сообщает режимы этого формата." :
                        "Полноэкранный режим · с резервной копией.";
                    save.Enabled = modes.SelectedItem != null;
                };
                for (int i = 0; i < aspects.Length; i++)
                {
                    int index = i;
                    aspects[i].Click += delegate { active = index; refresh(); };
                }
                monitor.SelectedIndexChanged += delegate { refresh(); };
                if (screens.Length != 0)
                    monitor.SelectedIndex = Math.Max(0, Array.FindIndex(screens, device => device.Primary));
                else refresh();

                save.Click += delegate
                {
                    var mode = modes.SelectedItem as DisplayMode;
                    if (mode == null) return;
                    if (!GameClosed())
                    {
                        result.ForeColor = Theme.Warning;
                        result.Text = "Закрой игру, чтобы сохранить экранный режим.";
                        return;
                    }
                    try
                    {
                        if (!ScreenModes.Read(screens[monitor.SelectedIndex].DeviceName).Any(item => item.Matches(mode)))
                        {
                            refresh();
                            result.ForeColor = Theme.Warning;
                            result.Text = "Монитор изменился. Выбери режим заново.";
                            return;
                        }
                        Preview changes = file.ReadDisplay(mode);
                        if (changes.Count == 0)
                        {
                            result.ForeColor = Theme.Accent;
                            result.Text = "Этот полноэкранный режим уже сохранён.";
                            return;
                        }
                        if (!file.Apply(changes))
                        {
                            result.ForeColor = Theme.Warning;
                            result.Text = "Файл изменился. Повтори применение.";
                            return;
                        }
                        current = mode;
                        currentLabel.Text = "В файле: " + current;
                        RefreshBackups(true);
                        RefreshPreview();
                        SetStatus("Экранный режим сохранён", mode + " · полноэкранный режим.", Theme.Accent);
                        result.ForeColor = Theme.Accent;
                        result.Text = "Сохранено. Запусти Rejoin.";
                    }
                    catch (Exception error)
                    {
                        if (!IsFileError(error)) throw;
                        result.ForeColor = Theme.Error;
                        result.Text = error.Message;
                    }
                    tooltips.SetToolTip(result, result.Text);
                };
                dialog.ShowDialog(this);
            }
        }

        private void ShowRedux()
        {
            string exported = null;
            using (var guide = new Form {
                Text = "Редукс для Rejoin", StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                ShowInTaskbar = false, BackColor = Theme.Page, ForeColor = Theme.Text, Icon = Icon,
                AutoScaleMode = AutoScaleMode.Dpi, AutoScaleDimensions = new SizeF(96, 96),
                ClientSize = new Size(530, 326)
            })
            {
                TextAt(guide, "Texture Lite Color v3", Theme.Title, Theme.Accent, Theme.Page, 20, 13, 490, 35);
                TextAt(guide, "142 облегчённые текстуры дорог, грунта и фасадов.", Theme.Body,
                    Theme.Text, Theme.Page, 21, 51, 487, 26);
                var card = Place(guide, new Card(Theme.Card), 20, 88, 490, 95);
                TextAt(card, "Добавь новый файл через лаунчер", Theme.Section, Theme.Text, Theme.Card, 14, 9, 461, 26);
                TextAt(card, "Модификации → Свои моды → Добавить мод → Файл .rpf", Theme.Body,
                    Theme.Text, Theme.Card, 14, 37, 460, 22);
                TextAt(card, "Отключи старый Texture Lite и выбери новый RPF.", Theme.Small,
                    Theme.Muted, Theme.Card, 14, 63, 458, 21);

                TextAt(guide, "Масштаб изображения при 1920×1080", Theme.Section, Theme.Text,
                    Theme.Page, 21, 195, 485, 24);
                TextAt(guide, "В игре попробуй ¾ (1440×810) или ⅔ (1280×720).", Theme.Body,
                    Theme.Muted, Theme.Page, 21, 220, 485, 24);
                Label result = TextAt(guide, "", Theme.Small, Theme.Muted, Theme.Page, 21, 253, 488, 21);
                Button reveal = ButtonAt(guide, "Показать папку", 20, 280, 184, 34);
                reveal.Enabled = false;
                reveal.Click += delegate
                {
                    if (exported == null) return;
                    try { Process.Start(new ProcessStartInfo(Path.GetDirectoryName(exported)) { UseShellExecute = true }); }
                    catch (System.ComponentModel.Win32Exception error) { result.Text = error.Message; }
                };
                Button save = ButtonAt(guide, "Сохранить редукс", 309, 280, 201, 34, true);
                save.Click += delegate
                {
                    using (var folder = new FolderBrowserDialog {
                        Description = "Выбери папку для " + ReduxPackage.FileName + ".",
                        SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                    })
                    {
                        if (folder.ShowDialog(guide) != DialogResult.OK) return;
                        try
                        {
                            exported = ReduxPackage.Export(folder.SelectedPath);
                            reveal.Enabled = true;
                            result.ForeColor = Theme.Accent;
                            result.Text = "Готово: " + exported;
                        }
                        catch (Exception error)
                        {
                            if (!IsFileError(error)) throw;
                            result.ForeColor = Theme.Error;
                            result.Text = error.Message;
                        }
                        tooltips.SetToolTip(result, result.Text);
                    }
                };
                guide.ShowDialog(this);
            }
        }

        private void ShowColor(bool isNvidia)
        {
            string title = isNvidia ? "NVIDIA · 55%" : "AMD · 105%";
            string steps = isNvidia ?
                "1.  Открой «Панель управления NVIDIA».\n\n2.  Выбери «Дисплей → Регулировка параметров цвета рабочего стола».\n\n3.  Поставь «Цифровая интенсивность» на 55% и нажми «Применить»." :
                "1.  Открой AMD Software: Adrenalin Edition.\n\n2.  Найди «Пользовательский цвет» и открой профиль игры через Game Color.\n\n3.  Включи пользовательский цвет и поставь «Насыщенность» на 105%.";
            string note = isNvidia ? "Изменение действует на выбранный экран." :
                "Если профиль игры недоступен, настройку можно применить для экрана.";
            using (var guide = new Form {
                Text = "Настройка цвета", StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                ShowInTaskbar = false, BackColor = Theme.Page, ForeColor = Theme.Text, Icon = Icon,
                AutoScaleMode = AutoScaleMode.Dpi, AutoScaleDimensions = new SizeF(96, 96),
                ClientSize = new Size(488, 303)
            })
            {
                TextAt(guide, title, Theme.Title, Theme.Accent, Theme.Page, 19, 14, 452, 37);
                TextAt(guide, steps, Theme.Body, Theme.Text, Theme.Page, 21, 57, 446, 146);
                TextAt(guide, note, Theme.Small, Theme.Muted, Theme.Page, 21, 212, 446, 26);
                Button okay = ButtonAt(guide, "Готово", 353, 248, 115, 38, true);
                okay.DialogResult = DialogResult.OK;
                guide.AcceptButton = okay;
                guide.CancelButton = okay;
                guide.ShowDialog(this);
            }
        }
    }
}
