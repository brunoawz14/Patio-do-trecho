using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle(RotaSave.Brand.Name)]
[assembly: AssemblyProduct(RotaSave.Brand.Name)]
[assembly: AssemblyVersion(RotaSave.Brand.AssemblyVersion)]
[assembly: AssemblyFileVersion(RotaSave.Brand.AssemblyVersion)]

namespace RotaSave
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Editor());
        }
    }

    internal sealed class Editor : Form
    {
        private enum Appearance { Surface, Muted, Primary, Banner, BannerSubtitle, BannerAction, Pix, Star, License }
        private static readonly Color Asphalt = Color.FromArgb(28, 29, 33);
        private static readonly Color Lane = Color.FromArgb(246, 186, 75);
        private bool dark = WindowsPrefersDark();
        private bool statusError;
        private Color Background { get { return dark ? Color.FromArgb(19, 19, 21) : Color.FromArgb(242, 242, 244); } }
        private Color PanelColor { get { return dark ? Color.FromArgb(30, 30, 33) : Color.White; } }
        private Color FieldColor { get { return dark ? Color.FromArgb(47, 47, 51) : Color.FromArgb(234, 234, 237); } }
        private Color Ink { get { return dark ? Color.FromArgb(247, 247, 248) : Color.FromArgb(21, 21, 24); } }
        private Color Muted { get { return dark ? Color.FromArgb(179, 179, 184) : Color.FromArgb(91, 91, 98); } }
        private Color ErrorColor { get { return dark ? Color.FromArgb(255, 171, 169) : Color.FromArgb(160, 31, 41); } }
        private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");
        private static readonly string[] Skills = { "Longa distância", "Carga de alto valor", "Carga frágil", "Entrega urgente", "Direção econômica" };
        private static readonly string[] Adr = { "1 · Explosivos", "2 · Gases", "3 · Líquidos inflamáveis", "4 · Sólidos inflamáveis", "6 · Tóxicos", "8 · Corrosivos" };

        private readonly ComboBox slots = new ComboBox();
        private readonly Label status;
        private readonly Label selected;
        private readonly Button save;
        private readonly Button restore;
        private readonly Button open;
        private readonly Button refresh;
        private readonly Button theme;
        private readonly Button quickMoney;
        private readonly Label backupNote;
        private readonly ToolTip savePath = new ToolTip();
        private readonly SaveNumber money = Number(long.MinValue, long.MaxValue);
        private readonly SaveNumber level = Number(0, Progression.MaxLevel);
        private readonly SkillRating[] skill = new SkillRating[5];
        private readonly LicenseStar[] adr = new LicenseStar[6];
        private SaveDocument document;
        private bool busy;
        private bool updating;

        internal Editor()
        {
            Text = Brand.Name + " · Editor de saves do ETS2";
            Font = new Font("Segoe UI", 10f);
            ForeColor = Ink;
            BackColor = Background;
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(870, 704);
            MinimumSize = new Size(764, 722);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

            var shell = Grid(1, 5);
            shell.Padding = new Padding(22, 18, 22, 12);
            foreach (int height in new[] { 98, 110, 0, 54, 34 })
                shell.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, height));
            Controls.Add(shell);

            var header = Card(4, 1, Appearance.Banner);
            header.Margin = new Padding(0, 0, 0, 12);
            header.Padding = new Padding(16, 0, 12, 0);
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 158));
            var mark = new Control { Dock = DockStyle.Fill, Margin = Padding.Empty };
            mark.Paint += PaintRoadMark;
            header.Controls.Add(mark, 0, 0);
            var brand = Grid(1, 2);
            brand.Padding = new Padding(0, 9, 0, 10);
            brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            brand.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            brand.Controls.Add(LabelText(Brand.Name, 25f, true), 0, 0);
            var context = LabelText("Editor de saves do ETS2", 9.5f);
            context.Tag = Appearance.BannerSubtitle;
            brand.Controls.Add(context, 0, 1);
            header.Controls.Add(brand, 1, 0);
            theme = ActionButton("");
            theme.Tag = Appearance.BannerAction;
            theme.Size = new Size(40, 40);
            theme.Dock = DockStyle.None;
            theme.Anchor = AnchorStyles.None;
            UpdateThemeLabel();
            theme.Click += delegate {
                dark = !dark;
                UpdateThemeLabel();
                ApplyTheme(this);
            };
            header.Controls.Add(theme, 2, 0);
            var support = ActionButton("Apoiar via Pix");
            support.Tag = Appearance.Pix;
            support.Font = new Font(Font, FontStyle.Bold);
            support.Margin = new Padding(7, 21, 0, 21);
            support.Click += delegate { ShowSupport(); };
            header.Controls.Add(support, 3, 0);
            shell.Controls.Add(header, 0, 0);

            var source = Card(3, 3);
            source.Padding = new Padding(17, 9, 14, 3);
            source.Margin = new Padding(0, 0, 0, 10);
            source.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            source.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
            source.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142));
            source.RowStyles.Add(new RowStyle(SizeType.Absolute, 23));
            source.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
            source.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var sourceTitle = LabelText("Perfil e save", 12f, true);
            source.Controls.Add(sourceTitle, 0, 0);
            source.SetColumnSpan(sourceTitle, 3);
            slots.Dock = DockStyle.Fill;
            slots.Margin = new Padding(0, 5, 8, 1);
            slots.DropDownStyle = ComboBoxStyle.DropDownList;
            slots.DropDownWidth = 680;
            slots.FlatStyle = FlatStyle.Flat;
            slots.DrawMode = DrawMode.OwnerDrawFixed;
            Round(slots, 6);
            slots.BackColor = FieldColor;
            slots.ForeColor = Ink;
            slots.AccessibleName = "Save detectado";
            slots.Items.Add(new Slot { Name = "Escolha um save local" });
            slots.SelectedIndex = 0;
            slots.DrawItem += DrawSlot;
            source.Controls.Add(slots, 0, 1);
            refresh = ActionButton("Atualizar");
            open = ActionButton("Abrir arquivo…");
            source.Controls.Add(refresh, 1, 1);
            source.Controls.Add(open, 2, 1);
            selected = LabelText("Escolha o save que você pretende carregar no ETS2.", 8.5f);
            selected.Tag = Appearance.Muted;
            selected.AutoEllipsis = true;
            source.Controls.Add(selected, 0, 2);
            source.SetColumnSpan(selected, 3);
            shell.Controls.Add(source, 0, 1);

            var editor = Grid(1, 3);
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 9));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            shell.Controls.Add(editor, 0, 2);

            var progression = Card(2, 4);
            progression.Padding = new Padding(17, 8, 15, 5);
            foreach (int percent in new[] { 50, 50 })
                progression.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, percent));
            foreach (int height in new[] { 31, 23, 33, 38 })
                progression.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            var finances = LabelText("Saldo e carreira", 13f, true);
            progression.Controls.Add(finances, 0, 0);
            progression.SetColumnSpan(finances, 2);
            progression.Controls.Add(LabelText("Saldo (€)", 9f), 0, 1);
            progression.Controls.Add(LabelText("Nível", 9f), 1, 1);
            money.AccessibleName = "Saldo em euros";
            level.AccessibleName = "Nível";
            progression.Controls.Add(money, 0, 2);
            progression.Controls.Add(level, 1, 2);
            quickMoney = ActionButton("+ € 1.000.000");
            quickMoney.Click += delegate { money.Value = Math.Min(money.Maximum, money.Value + 1000000); };
            progression.Controls.Add(quickMoney, 0, 3);
            Label rule = LabelText("Curva do jogo base. Mods podem alterar o nível.", 8.5f);
            rule.Tag = Appearance.Muted;
            progression.Controls.Add(rule, 1, 3);
            editor.Controls.Add(progression, 0, 0);

            var abilities = Grid(2, 1);
            abilities.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            abilities.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var ranked = Card(2, 7);
            ranked.Margin = new Padding(0, 0, 5, 0);
            ranked.Padding = new Padding(13, 8, 13, 5);
            ranked.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ranked.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 184));
            ranked.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            var rankedTitle = LabelText("Habilidades do motorista", 13f, true);
            ranked.Controls.Add(rankedTitle, 0, 0);
            ranked.SetColumnSpan(rankedTitle, 2);
            for (int index = 0; index < Skills.Length; index++)
            {
                ranked.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
                skill[index] = new SkillRating(this, Skills[index]);
                ranked.Controls.Add(LabelText(Skills[index], 9.5f), 0, index + 1);
                ranked.Controls.Add(skill[index], 1, index + 1);
                skill[index].ValueChanged += delegate { UpdateButtons(); };
            }
            ranked.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var licenses = Card(2, 8);
            licenses.Margin = new Padding(5, 0, 0, 0);
            licenses.Padding = new Padding(13, 8, 13, 5);
            licenses.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34));
            licenses.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            licenses.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            var adrTitle = LabelText("Licenças ADR", 13f, true);
            licenses.Controls.Add(adrTitle, 0, 0);
            licenses.SetColumnSpan(adrTitle, 2);
            for (int index = 0; index < Adr.Length; index++)
            {
                licenses.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
                var toggle = new LicenseStar(Adr[index]);
                adr[index] = toggle;
                licenses.Controls.Add(adr[index], 0, index + 1);
                var licenseName = LabelText(Adr[index], 9.5f);
                licenseName.Cursor = Cursors.Hand;
                licenseName.Click += delegate { toggle.PerformClick(); };
                licenses.Controls.Add(licenseName, 1, index + 1);
                toggle.CheckedChanged += delegate {
                    ApplyTheme(toggle);
                    UpdateButtons();
                };
            }
            licenses.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            abilities.Controls.Add(ranked, 0, 0);
            abilities.Controls.Add(licenses, 1, 0);
            editor.Controls.Add(abilities, 0, 2);

            var actions = Card(3, 1);
            actions.Margin = new Padding(0, 6, 0, 0);
            actions.Padding = new Padding(14, 3, 6, 3);
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 174));
            backupNote = LabelText("Backup automático ao salvar", 9f);
            backupNote.Tag = Appearance.Muted;
            actions.Controls.Add(backupNote, 0, 0);
            restore = ActionButton("Restaurar backup");
            save = ActionButton("Salvar alterações", true);
            actions.Controls.Add(restore, 1, 0);
            actions.Controls.Add(save, 2, 0);
            shell.Controls.Add(actions, 0, 3);

            status = LabelText("", 9f);
            status.LiveSetting = System.Windows.Forms.Automation.AutomationLiveSetting.Polite;
            var footer = Grid(2, 1);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            footer.Controls.Add(status, 0, 0);
            supportAfterSave = ActionButton("Apoiar o beta");
            supportAfterSave.Tag = Appearance.Pix;
            supportAfterSave.Visible = false;
            supportAfterSave.Click += delegate { ShowSupport(); };
            footer.Controls.Add(supportAfterSave, 1, 0);
            shell.Controls.Add(footer, 0, 4);

            open.Click += delegate { Browse(); };
            refresh.Click += delegate { Discover(true); };
            save.Click += async delegate { await Persist(null); };
            restore.Click += async delegate { await ChooseBackup(); };
            slots.SelectionChangeCommitted += async delegate {
                var slot = slots.SelectedItem as Slot;
                if (slot != null && slot.Path != null && CanDiscard()) await LoadSlot(slot.Path);
                else SelectCurrent();
            };
            money.ValueChanged += delegate { UpdateButtons(); };
            level.ValueChanged += delegate { UpdateButtons(); };
            FormClosing += delegate(object sender, FormClosingEventArgs e) { e.Cancel = busy || !CanDiscard(); };
            Shown += delegate { Discover(false); };
            Disposed += delegate { savePath.Dispose(); };
            ApplyTheme(this);
            UpdateButtons();
        }

        private static TableLayoutPanel Grid(int columns, int rows)
        {
            return new TableLayoutPanel { ColumnCount = columns, RowCount = rows, Dock = DockStyle.Fill, Margin = Padding.Empty };
        }

        private static TableLayoutPanel Card(int columns, int rows, Appearance appearance = Appearance.Surface)
        {
            var card = new RoundedCard { ColumnCount = columns, RowCount = rows, Dock = DockStyle.Fill, Margin = Padding.Empty };
            card.Tag = appearance;
            Round(card, 16);
            return card;
        }

        private static void Round(Control control, int radius)
        {
            control.SizeChanged += delegate {
                if (control.Width < 2 || control.Height < 2) return;
                using (var outline = RoundedOutline(control.Size, radius)) control.Region = new Region(outline);
            };
        }

        private static GraphicsPath RoundedOutline(Size size, int radius)
        {
            int diameter = Math.Min(radius * 2, Math.Min(size.Width, size.Height));
            var outline = new GraphicsPath();
            outline.AddArc(0, 0, diameter, diameter, 180, 90);
            outline.AddArc(size.Width - diameter, 0, diameter, diameter, 270, 90);
            outline.AddArc(size.Width - diameter, size.Height - diameter, diameter, diameter, 0, 90);
            outline.AddArc(0, size.Height - diameter, diameter, diameter, 90, 90);
            outline.CloseFigure();
            return outline;
        }

        private static void PaintRounded(Control control, Graphics graphics, Color fill, int radius)
        {
            if (control.Width < 2 || control.Height < 2) return;
            graphics.Clear(control.Parent == null ? SystemColors.Control : control.Parent.BackColor);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = RoundedOutline(control.Size, radius))
            using (var brush = new SolidBrush(fill)) graphics.FillPath(brush, path);
        }

        private sealed class RoundedCard : TableLayoutPanel
        {
            protected override void OnPaintBackground(PaintEventArgs e) { PaintRounded(this, e.Graphics, BackColor, 16); }
        }

        private class RoundedButton : Button
        {
            private bool hover;

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Color surrounding = Parent == null ? SystemColors.Control : Parent.BackColor;
                Color fill = Enabled
                    ? (hover && !FlatAppearance.MouseOverBackColor.IsEmpty ? FlatAppearance.MouseOverBackColor : BackColor)
                    : Blend(surrounding, surrounding.GetBrightness() < .5f ? Color.White : Color.Black, .07f);
                PaintRounded(this, e.Graphics, fill, 8);
                Color ink = Enabled ? ForeColor : (surrounding.GetBrightness() < .5f ? Color.Silver : Color.DimGray);
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                if (Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), ink, fill);
                if (Object.Equals(Tag, Appearance.BannerAction)) PaintMoon(this, e);
            }

            private static Color Blend(Color background, Color tint, float amount)
            {
                return Color.FromArgb((int)(background.R + (tint.R - background.R) * amount),
                    (int)(background.G + (tint.G - background.G) * amount), (int)(background.B + (tint.B - background.B) * amount));
            }
        }
        private void UpdateThemeLabel()
        {
            theme.AccessibleName = dark ? "Ativar modo claro" : "Ativar modo escuro";
            savePath.SetToolTip(theme, theme.AccessibleName);
        }

        private static void PaintMoon(object sender, PaintEventArgs e)
        {
            var button = (Button)sender;
            float size = Math.Min(button.Width, button.Height) * 0.46f;
            float x = (button.Width - size) / 2;
            float y = (button.Height - size) / 2;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var moon = new GraphicsPath())
            using (var brush = new SolidBrush(button.ForeColor))
            {
                moon.AddArc(x, y, size, size, -104, -222);
                moon.AddBezier(x + size * .91f, y + size * .78f, x + size * .41f, y + size * .91f,
                    x + size * .17f, y + size * .29f, x + size * .38f, y + size * .02f);
                moon.CloseFigure();
                e.Graphics.FillPath(brush, moon);
            }
        }

        private readonly Button supportAfterSave;

        private static bool WindowsPrefersDark()
        {
            try
            {
                using (var settings = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    return settings != null && Object.Equals(settings.GetValue("AppsUseLightTheme", 1), 0);
            }
            catch (System.Security.SecurityException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private sealed class LicenseStar : RoundedButton
        {
            private bool enabledLicense;
            internal event EventHandler CheckedChanged;

            internal LicenseStar(string license)
            {
                Text = "☆";
                Font = new Font("Segoe UI Symbol", 12f);
                AccessibleName = license;
                AccessibleDescription = "Licença desativada";
                Tag = Appearance.License;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                UseVisualStyleBackColor = false;
                Dock = DockStyle.Fill;
                Margin = new Padding(1, 0, 6, 2);
                Cursor = Cursors.Hand;
                Round(this, 6);
            }

            internal bool Checked
            {
                get { return enabledLicense; }
                set
                {
                    if (enabledLicense == value) return;
                    enabledLicense = value;
                    Text = value ? "★" : "☆";
                    AccessibleDescription = value ? "Licença ativada" : "Licença desativada";
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }

            protected override void OnClick(EventArgs e)
            {
                Checked = !Checked;
                base.OnClick(e);
            }
        }

        private sealed class SkillRating : TableLayoutPanel
        {
            private readonly Editor editor;
            private readonly Button[] stars = new Button[7];
            private readonly string skillName;
            private int value;
            internal event EventHandler ValueChanged;

            internal SkillRating(Editor editor, string skillName)
            {
                this.editor = editor;
                this.skillName = skillName;
                AccessibleName = skillName;
                ColumnCount = 7;
                RowCount = 1;
                Dock = DockStyle.Fill;
                Margin = Padding.Empty;
                for (int index = 0; index < stars.Length; index++)
                {
                    int rank = index;
                    ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / stars.Length));
                    var star = ActionButton(index == 0 ? "0" : "☆");
                    star.Tag = Appearance.Star;
                    if (index != 0) star.Font = new Font("Segoe UI Symbol", 12f);
                    star.Margin = new Padding(1, 2, 1, 2);
                    star.AccessibleName = skillName + ": nível " + rank;
                    star.Click += delegate { Value = rank; };
                    stars[index] = star;
                    Controls.Add(star, index, 0);
                }
            }

            internal int Value
            {
                get { return value; }
                set
                {
                    if (this.value == value) return;
                    this.value = value;
                    AccessibleName = skillName + ": " + value + " de 6";
                    for (int rank = 1; rank < stars.Length; rank++)
                    {
                        stars[rank].Text = rank <= value ? "★" : "☆";
                        editor.ApplyTheme(stars[rank]);
                    }
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }

            internal void SetEditable(bool editable)
            {
                foreach (Button star in stars) star.Enabled = editable;
            }
        }

        private void ShowSupport(bool saveCompleted = false)
        {
            string key = Brand.PixKey;
            using (Stream resource = typeof(Editor).Assembly.GetManifestResourceStream("RotaSave.PixKey"))
            {
                if (resource != null)
                    using (var reader = new StreamReader(resource)) key = reader.ReadToEnd().Trim();
            }

            using (Stream qr = typeof(Editor).Assembly.GetManifestResourceStream("RotaSave.PixQr"))
            using (Stream qrKey = typeof(Editor).Assembly.GetManifestResourceStream("RotaSave.PixQrKey"))
            using (var qrKeyReader = qrKey == null ? null : new StreamReader(qrKey))
            using (var qrImage = qr != null && qrKeyReader != null && String.Equals(qrKeyReader.ReadToEnd().Trim(), key, StringComparison.Ordinal)
                ? new Bitmap(qr) : null)
            using (var dialog = new Form {
                Text = saveCompleted ? "Save atualizado" : "Apoie o criador", ClientSize = new Size(460, qrImage == null ? 285 : 525), AutoScaleMode = AutoScaleMode.Dpi,
                StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, Font = Font, BackColor = Background, ForeColor = Ink })
            {
                var content = Grid(1, 6);
                content.Padding = new Padding(20, 12, 20, 12);
                foreach (int height in new[] { 36, 62, qrImage == null ? 0 : 247, 49, 33, 47 })
                    content.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
                dialog.Controls.Add(content);
                content.Controls.Add(LabelText("Apoie o criador", 19f, true), 0, 0);
                content.Controls.Add(LabelText(
                    (saveCompleted ? "Seu save foi atualizado e o backup foi criado. " : "") +
                    "Se o Pátio do Trecho te ajudou, você pode contribuir com qualquer valor.", 10f), 0, 1);
                bool configured = key.Length > 0;
                if (qrImage != null)
                {
                    content.Controls.Add(new PictureBox { Image = qrImage, Dock = DockStyle.Fill, Margin = Padding.Empty,
                        SizeMode = PictureBoxSizeMode.CenterImage, AccessibleName = "QR Code Pix de valor livre" }, 0, 2);
                }
                var detail = LabelText(qrImage != null ? "Escaneie pelo app do banco. Confira o destinatário e escolha o valor." :
                    configured ? "Cole a chave no app do banco. Confira o destinatário e escolha o valor." :
                    "A chave Pix ainda não foi configurada. Todas as funções do beta estão disponíveis.", 9.5f);
                detail.Tag = Appearance.Muted;
                content.Controls.Add(detail, 0, 3);
                if (configured)
                {
                    var keyField = new TextBox { Text = key, ReadOnly = true, AccessibleName = "Chave Pix",
                        Dock = DockStyle.Fill, Margin = new Padding(2, 2, 2, 5), TextAlign = HorizontalAlignment.Center };
                    content.Controls.Add(keyField, 0, 4);
                }
                var actions = Grid(2, 1);
                actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
                actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
                var copy = ActionButton("Copiar chave Pix");
                copy.Tag = Appearance.Pix;
                copy.Enabled = configured;
                copy.Click += delegate {
                    try { Clipboard.SetText(key); copy.Text = "Chave copiada"; }
                    catch (System.Runtime.InteropServices.ExternalException) { detail.Text = "A área de transferência está ocupada. Tente copiar novamente."; }
                };
                var close = ActionButton(saveCompleted ? "Agora não" : "Fechar");
                close.DialogResult = DialogResult.Cancel;
                dialog.CancelButton = close;
                actions.Controls.Add(copy, 0, 0);
                actions.Controls.Add(close, 1, 0);
                content.Controls.Add(actions, 0, 5);
                ApplyTheme(dialog);
                dialog.ShowDialog(this);
            }
        }

        private static Label LabelText(string text, float size, bool bold = false)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty };
        }

        private sealed class SaveNumber : NumericUpDown
        {
            internal bool HasSave { get; private set; }

            internal void ShowValue(bool hasSave)
            {
                if (HasSave == hasSave) return;
                HasSave = hasSave;
                UpdateEditText();
            }

            protected override void UpdateEditText()
            {
                if (HasSave) base.UpdateEditText();
                else Text = "—";
            }
        }

        private static SaveNumber Number(decimal min, decimal max)
        {
            var number = new SaveNumber { Minimum = min, Maximum = max, ThousandsSeparator = true, Dock = DockStyle.Fill,
                TextAlign = HorizontalAlignment.Right, BorderStyle = BorderStyle.None, Margin = new Padding(0, 1, 8, 2) };
            Round(number, 5);
            return number;
        }

        private static Button ActionButton(string text, bool primary = false)
        {
            var button = new RoundedButton { Text = text, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat,
                Tag = primary ? (object)Appearance.Primary : null, Margin = new Padding(2, 3, 2, 3),
                UseVisualStyleBackColor = false, Cursor = Cursors.Hand };
            button.FlatAppearance.BorderSize = 0;
            Round(button, 8);
            return button;
        }

        private void ApplyTheme(Control control)
        {
            if (control is Form || control is TableLayoutPanel)
                control.BackColor = Object.Equals(control.Tag, Appearance.Banner) ? Asphalt :
                    Object.Equals(control.Tag, Appearance.Surface) ? PanelColor :
                    (control.Parent == null ? Background : control.Parent.BackColor);
            control.ForeColor = Object.Equals(control.Tag, Appearance.Muted) ? Muted : Ink;
            if (control.Parent != null && control.Parent.BackColor == Asphalt)
                control.ForeColor = Object.Equals(control.Tag, Appearance.BannerSubtitle) ?
                    Color.FromArgb(199, 200, 205) : Color.White;
            if (control is ComboBox || control is NumericUpDown || control is TextBox || control is Button)
            {
                bool primary = Object.Equals(control.Tag, Appearance.Primary);
                control.BackColor = primary ? Ink : FieldColor;
                control.ForeColor = primary ? Background : Ink;
            }
            var action = control as Button;
            if (action != null && Object.Equals(action.Tag, Appearance.BannerAction))
            {
                action.BackColor = Color.FromArgb(51, 53, 59);
                action.ForeColor = Color.White;
                action.FlatAppearance.MouseOverBackColor = Color.FromArgb(69, 72, 79);
            }
            if (action != null && Object.Equals(action.Tag, Appearance.Pix))
            {
                action.BackColor = Color.FromArgb(22, 118, 80);
                action.ForeColor = Color.White;
                action.FlatAppearance.MouseOverBackColor = Color.FromArgb(17, 96, 64);
            }
            if (Object.Equals(control.Tag, Appearance.Star) || Object.Equals(control.Tag, Appearance.License))
            {
                bool active = control.Text.StartsWith("★", StringComparison.Ordinal);
                control.BackColor = FieldColor;
                control.ForeColor = active ? (dark ? Lane : Color.FromArgb(121, 68, 0)) : Ink;
            }
            if (!(control is NumericUpDown))
                foreach (Control child in control.Controls) ApplyTheme(child);
            if (control == this) status.ForeColor = statusError ? ErrorColor : Muted;
            control.Invalidate();
        }

        private static void PaintRoadMark(object sender, PaintEventArgs e)
        {
            var mark = (Control)sender;
            float size = Math.Min(mark.ClientSize.Width, mark.ClientSize.Height) * .78f;
            Brand.DrawMark(e.Graphics, 1, (mark.ClientSize.Height - size) / 2, size);
        }

        private sealed class Slot
        {
            internal string Path;
            internal string Name;
            internal DateTime SavedAt;
            public override string ToString() { return Name; }
        }

        private void DrawSlot(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool highlighted = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var fill = new SolidBrush(highlighted ? Ink : FieldColor))
                e.Graphics.FillRectangle(fill, e.Bounds);
            var area = new Rectangle(e.Bounds.X + 7, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 14), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, slots.Items[e.Index].ToString(), slots.Font, area,
                highlighted ? Background : Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            e.DrawFocusRectangle();
        }

        private void Discover(bool explicitRefresh)
        {
            string favorite = document == null ? null : document.Path;
            try
            {
                string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Euro Truck Simulator 2", "profiles");
                var found = new List<Slot>();
                if (Directory.Exists(root))
                {
                    foreach (string profile in Directory.EnumerateDirectories(root))
                    {
                        string folder = Path.Combine(profile, "save");
                        if (!Directory.Exists(folder)) continue;
                        string profileName = ProfileName(profile);
                        foreach (string directory in Directory.EnumerateDirectories(folder))
                        {
                            string path = Path.Combine(directory, "game.sii");
                            if (!File.Exists(path) || new FileInfo(path).Length < 4) continue;
                            found.Add(ReadSlot(path, profileName));
                        }
                    }
                }
                slots.Items.Clear();
                slots.Items.Add(new Slot { Name = "Escolha um save local" });
                slots.Items.AddRange(found.OrderByDescending(item => item.SavedAt).ToArray());
                SelectCurrent();
                if (found.Count == 0)
                    SetStatus("Nenhum save local encontrado. Você pode abrir um game.sii manualmente.");
                else if (explicitRefresh || favorite == null)
                    SetStatus(found.Count + " save(s) encontrado(s). Feche o jogo antes de gravar.");
            }
            catch (Exception exception) { SetStatus(exception.Message, true); }
            UpdateButtons();
        }

        private static Slot ReadSlot(string path, string profileName)
        {
            string directory = Path.GetDirectoryName(path);
            string infoPath = Path.Combine(directory, "info.sii");
            string info = ReadMetadata(infoPath);
            string name = MetadataField(info, "name");
            if (String.IsNullOrWhiteSpace(name) || name.StartsWith("@@", StringComparison.Ordinal))
                name = DescribeSlot(Path.GetFileName(directory));

            DateTime savedAt = File.GetLastWriteTime(path);
            long timestamp;
            if (long.TryParse(MetadataField(info, "file_time"), NumberStyles.None, CultureInfo.InvariantCulture, out timestamp) &&
                timestamp > 0 && timestamp <= 253402300799L)
                savedAt = DateTimeOffset.FromUnixTimeSeconds(timestamp).LocalDateTime;

            return new Slot { Path = path, SavedAt = savedAt,
                Name = profileName + "  /  " + name + "  ·  " + savedAt.ToString("dd/MM/yyyy 'às' HH:mm", Pt) };
        }

        private static string ProfileName(string profile)
        {
            string name = MetadataField(ReadMetadata(Path.Combine(profile, "profile.sii")), "profile_name");
            return String.IsNullOrWhiteSpace(name) ? DecodeName(Path.GetFileName(profile)) : name;
        }

        private static string ReadMetadata(string path)
        {
            try
            {
                var file = new FileInfo(path);
                return file.Exists && file.Length >= 4 && file.Length <= 1024 * 1024
                    ? SaveFormat.Decode(SaveFormat.Read(path)) : "";
            }
            catch (InvalidDataException) { return ""; }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
            catch (System.Text.DecoderFallbackException) { return ""; }
        }

        private static string MetadataField(string text, string key)
        {
            Match field = Regex.Match(text, @"(?m)^[ \t]*" + key + @":[ \t]*(?<value>[^\r\n]*)");
            string value = field.Groups["value"].Value.Trim();
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
            {
                value = value.Substring(1, value.Length - 2);
                value = Regex.Replace(value, @"(?:\\x[0-9a-fA-F]{2})+|\\[""\\]", match => {
                    if (match.Length == 2) return match.Value.Substring(1);
                    byte[] bytes = Regex.Matches(match.Value, @"\\x([0-9a-fA-F]{2})").Cast<Match>()
                        .Select(part => Convert.ToByte(part.Groups[1].Value, 16)).ToArray();
                    return System.Text.Encoding.UTF8.GetString(bytes);
                });
            }
            return value.Any(char.IsControl) ? "" : value;
        }

        private static string DescribeSlot(string name)
        {
            if (name == "autosave") return "Save automático";
            Match automatic = Regex.Match(name, @"^autosave_(drive|job)(_[0-9]+)?$");
            if (automatic.Success)
            {
                string category = automatic.Groups[1].Value == "drive" ? "Viagem" : "Entrega";
                return category + automatic.Groups[2].Value.Replace('_', ' ');
            }
            return Regex.IsMatch(name, @"^[0-9]+$") ? "Save manual " + name : name;
        }

        private static string DecodeName(string folder)
        {
            if (folder.Length % 2 != 0 || !Regex.IsMatch(folder, @"^[a-fA-F0-9]+$")) return folder;
            try
            {
                byte[] bytes = Enumerable.Range(0, folder.Length / 2)
                    .Select(index => Convert.ToByte(folder.Substring(index * 2, 2), 16)).ToArray();
                string name = SaveFormat.Utf8.GetString(bytes);
                return name.Any(char.IsControl) ? folder : name;
            }
            catch (System.Text.DecoderFallbackException) { return folder; }
        }

        private void SelectCurrent()
        {
            string current = document == null ? null : document.Path;
            int index = slots.Items.Cast<Slot>().ToList()
                .FindIndex(slot => String.Equals(slot.Path, current, StringComparison.OrdinalIgnoreCase));
            if (index < 0 && current != null)
            {
                var slotDirectory = new DirectoryInfo(Path.GetDirectoryName(current));
                var saveDirectory = slotDirectory.Parent;
                string profileName = saveDirectory != null && saveDirectory.Parent != null &&
                    String.Equals(saveDirectory.Name, "save", StringComparison.OrdinalIgnoreCase)
                    ? ProfileName(saveDirectory.Parent.FullName) : "Arquivo avulso";
                index = slots.Items.Add(ReadSlot(current, profileName));
            }
            slots.SelectedIndex = Math.Max(0, index);
        }

        private async void Browse()
        {
            if (!CanDiscard()) return;
            using (var dialog = new OpenFileDialog { Filter = "Save do ETS2 (game.sii)|game.sii", Title = "Abrir save do ETS2", CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) await LoadSlot(dialog.FileName);
            }
        }

        private async Task LoadSlot(string path)
        {
            SetBusy(true);
            SetStatus("Lendo o save…");
            try
            {
                SaveDocument loaded = await Task.Run(() => SaveDocument.Open(path));
                ShowDocument(loaded);
                SetStatus("Save aberto. Feche o jogo antes de gravar.");
            }
            catch (Exception error) { SetStatus(error.Message, true); }
            finally { SelectCurrent(); SetBusy(false); }
        }

        private void ShowDocument(SaveDocument loaded)
        {
            updating = true;
            try
            {
                document = loaded;
                money.Value = loaded.Values[0];
                level.Value = Progression.Level((int)loaded.Values[1]);
                for (int index = 0; index < adr.Length; index++)
                    adr[index].Checked = (loaded.Values[2] & (1 << index)) != 0;
                for (int index = 0; index < skill.Length; index++)
                    skill[index].Value = (int)loaded.Values[index + 3];
                SelectCurrent();
                var slot = (Slot)slots.SelectedItem;
                string format = loaded.Format == "ScsC" ? "Compactado" : loaded.Format == "SiiN" ? "Texto" : loaded.Format;
                selected.Text = slot.Name + "  ·  " + format;
                savePath.SetToolTip(selected, slot.Name + Environment.NewLine + loaded.Path + Environment.NewLine + "Formato: " + loaded.Format);
            }
            finally { updating = false; }
        }

        private long[] CurrentValues()
        {
            long flags = 0;
            for (int index = 0; index < adr.Length; index++)
                if (adr[index].Checked) flags |= 1L << index;
            int chosen = (int)level.Value;
            long savedXp = document == null ? 0 : document.Values[1];
            long experience = chosen == Progression.Level((int)savedXp) ? savedXp : Progression.MinimumXp(chosen);
            return new[] { (long)money.Value, experience, flags }.Concat(skill.Select(input => (long)input.Value)).ToArray();
        }

        private bool CanDiscard()
        {
            return document == null || document.Values.SequenceEqual(CurrentValues()) ||
                MessageBox.Show(this, "Descartar as alterações que ainda estão abertas?", "Alterações pendentes",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private async Task ChooseBackup()
        {
            using (var dialog = new OpenFileDialog { Title = "Escolher backup para restaurar",
                InitialDirectory = Path.GetDirectoryName(document.Path), Filter = "Backup do RotaSave|game.sii.rotasave.*.bak", CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (MessageBox.Show(this, "Restaurar este backup? O estado atual do arquivo também será guardado.",
                    "Restaurar backup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    await Persist(dialog.FileName);
            }
        }

        private async Task Persist(string backup)
        {
            long[] values = CurrentValues();
            SaveDocument active = document;
            bool offerSupport = false;
            SetBusy(true);
            try
            {
                string created = await Task.Run(() => backup == null ? active.Save(values) : active.Restore(backup));
                if (created == null)
                {
                    SetStatus("O arquivo já está com esses dados.");
                    return;
                }
                ShowDocument(await Task.Run(() => SaveDocument.Open(active.Path)));
                SetStatus(backup == null ? "Alterações salvas. Backup criado na pasta do save." : "Backup restaurado. Uma cópia do estado anterior foi criada.");
                if (backup == null)
                {
                    supportAfterSave.Visible = true;
                    offerSupport = true;
                }
            }
            catch (Exception error) { SetStatus(error.Message, true); }
            finally { SetBusy(false); }
            if (offerSupport) ShowSupport(true);
        }

        private void SetBusy(bool value)
        {
            busy = value;
            UseWaitCursor = value;
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            if (updating) return;
            open.Enabled = refresh.Enabled = !busy;
            slots.Enabled = !busy && slots.Items.Count > 1;
            bool canEdit = !busy && document != null;
            money.ShowValue(document != null);
            level.ShowValue(document != null);
            money.Enabled = level.Enabled = quickMoney.Enabled = canEdit;
            foreach (SkillRating rating in skill) rating.SetEditable(canEdit);
            foreach (LicenseStar license in adr) license.Enabled = canEdit;
            restore.Enabled = canEdit;
            save.Enabled = canEdit;
            int count = document == null ? 0 : CurrentValues().Zip(document.Values, (current, original) => current != original).Count(changed => changed);
            backupNote.Text = document == null ? "Escolha um save para liberar a edição" :
                count == 0 ? "Backup automático ao salvar" :
                (count == 1 ? "1 campo alterado" : count + " campos alterados") + " · Backup automático";
        }

        private void SetStatus(string text, bool error = false)
        {
            status.Text = text;
            statusError = error;
            status.ForeColor = error ? ErrorColor : Muted;
        }
    }
}
