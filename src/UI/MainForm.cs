using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SilverSwitch.Core;

namespace SilverSwitch.UI
{
    internal class MainForm : Form
    {
        private readonly UiOptions _options;
        private readonly string _uiFont = "Microsoft YaHei UI";
        private RuntimeEnvironment _env;
        private SwitchService _service;
        private GameStatus _status;
        private bool _busy;
        private string _lastConfigError;

        private Label _lblGamePath;
        private Label _lblStage;
        private Label _lblPercent;
        private Label _lblOfficialMeta;
        private Label _lblBiliMeta;
        private PillLabel _pillOfficial;
        private PillLabel _pillBili;
        private CardPanel _cardOfficial;
        private CardPanel _cardBili;
        private AccentButton _btnOfficial;
        private AccentButton _btnBili;
        private AccentButton _btnLaunch;
        private AccentButton _btnRollback;
        private AccentButton _btnOpenSnapshots;
        private AccentButton _btnCheck;
        private AccentButton _btnRefresh;
        private CheckBox _chkLaunch;
        private SlimProgressBar _progress;
        private TextBox _txtLog;

        public MainForm(UiOptions options)
        {
            _options = options ?? new UiOptions();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = UIFont(9F, FontStyle.Regular);
            BackColor = UiColors.Bg;
            ForeColor = UiColors.Text;
            ClientSize = new Size(1080, 784);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "白银之城 · 渠道转换器";
            DoubleBuffered = true;
            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (File.Exists(iconPath))
                    Icon = new Icon(iconPath);
            }
            catch
            {
            }
            BuildUi();
            Shown += OnFormShown;
            FormClosing += OnFormClosing;
        }

        private Font UIFont(float size, FontStyle style)
        {
            return new Font(_uiFont, size, style, GraphicsUnit.Point);
        }

        private Label MakeLabel(string text, float fontSize, FontStyle style, Color color, Point location,
            Size size, ContentAlignment align)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = UIFont(fontSize, style);
            label.ForeColor = color;
            label.BackColor = UiColors.Bg;
            label.Location = location;
            label.Size = size;
            label.TextAlign = align;
            label.AutoSize = false;
            label.UseMnemonic = false;
            return label;
        }

        private Label MakeCardLabel(string text, float fontSize, FontStyle style, Color color, Point location,
            Size size, ContentAlignment align)
        {
            Label label = MakeLabel(text, fontSize, style, color, location, size, align);
            label.BackColor = UiColors.Surface;
            label.UseMnemonic = false;
            return label;
        }

        private AccentButton MakeButton(string text, int x, int y, int width, int height,
            Color normal, Color hover, Color pressed, Color textColor)
        {
            AccentButton b = new AccentButton();
            b.Text = text;
            b.Font = UIFont(10F, FontStyle.Bold);
            b.Location = new Point(x, y);
            b.Size = new Size(width, height);
            b.NormalColor = normal;
            b.HoverColor = hover;
            b.PressedColor = pressed;
            b.EnabledTextColor = textColor;
            return b;
        }

        private void BuildUi()
        {
            Label title = MakeLabel("白银之城 · 渠道转换器", 26F, FontStyle.Bold, UiColors.Text,
                new Point(30, 15), new Size(620, 48), ContentAlignment.MiddleLeft);
            Controls.Add(title);

            Label subtitle = MakeLabel("官服 ⇄ B服  ·  同一座城，两种登录入口", 10.5F, FontStyle.Regular,
                UiColors.Muted, new Point(34, 65), new Size(720, 26), ContentAlignment.MiddleLeft);
            Controls.Add(subtitle);

            PillLabel localPill = new PillLabel();
            localPill.Text = "PC版 · 本地离线切换";
            localPill.Font = UIFont(8.5F, FontStyle.Bold);
            localPill.FillColor = UiColors.Surface2;
            localPill.PillTextColor = UiColors.Muted;
            localPill.Location = new Point(864, 25);
            localPill.Size = new Size(186, 30);
            Controls.Add(localPill);

            Panel divider = new Panel();
            divider.BackColor = UiColors.Border;
            divider.Location = new Point(32, 94);
            divider.Size = new Size(1016, 1);
            Controls.Add(divider);

            CardPanel gameCard = new CardPanel();
            gameCard.Location = new Point(32, 104);
            gameCard.Size = new Size(1016, 76);
            gameCard.AccentColor = Color.FromArgb(81, 111, 155);
            Controls.Add(gameCard);

            Label gameCaption = MakeCardLabel("游戏安装目录", 8.5F, FontStyle.Regular, UiColors.Muted,
                new Point(22, 8), new Size(300, 18), ContentAlignment.MiddleLeft);
            gameCard.Controls.Add(gameCaption);

            _lblGamePath = MakeCardLabel("正在检测……", 11F, FontStyle.Bold, UiColors.Text,
                new Point(22, 30), new Size(820, 28), ContentAlignment.MiddleLeft);
            _lblGamePath.AutoEllipsis = true;
            gameCard.Controls.Add(_lblGamePath);

            _btnRefresh = MakeButton("重新检测", 0, 0, 120, 40, UiColors.Surface3,
                Color.FromArgb(48, 64, 93), UiColors.Surface2, UiColors.Text);
            _btnRefresh.Font = UIFont(9.5F, FontStyle.Bold);
            _btnRefresh.Location = new Point(876, 18);
            gameCard.Controls.Add(_btnRefresh);
            _btnRefresh.Click += BtnRefresh_Click;

            Label sectionTitle = MakeLabel("选择目标渠道", 8.75F, FontStyle.Bold, UiColors.Dim,
                new Point(32, 185), new Size(220, 20), ContentAlignment.MiddleLeft);
            Controls.Add(sectionTitle);

            _cardOfficial = BuildChannelCard(true);
            Controls.Add(_cardOfficial);
            _cardBili = BuildChannelCard(false);
            Controls.Add(_cardBili);

            _chkLaunch = new CheckBox();
            _chkLaunch.Text = "切换完成后启动对应登录器";
            _chkLaunch.AutoSize = true;
            _chkLaunch.Checked = true;
            _chkLaunch.ForeColor = UiColors.Text;
            _chkLaunch.BackColor = UiColors.Bg;
            _chkLaunch.Font = UIFont(9.75F, FontStyle.Regular);
            _chkLaunch.Location = new Point(32, 420);
            _chkLaunch.UseVisualStyleBackColor = false;
            _chkLaunch.FlatStyle = FlatStyle.Standard;
            Controls.Add(_chkLaunch);

            Label autoBackupHint = MakeLabel("切换前自动保存当前渠道快照 · 可一键回滚", 9F, FontStyle.Regular,
                UiColors.Dim, new Point(590, 420), new Size(458, 24), ContentAlignment.MiddleRight);
            Controls.Add(autoBackupHint);

            _lblStage = MakeLabel("正在检测游戏安装…", 10F, FontStyle.Bold, UiColors.Text,
                new Point(32, 452), new Size(900, 22), ContentAlignment.MiddleLeft);
            Controls.Add(_lblStage);

            _lblPercent = MakeLabel("0%", 10F, FontStyle.Bold, UiColors.Muted,
                new Point(976, 452), new Size(72, 22), ContentAlignment.MiddleRight);
            Controls.Add(_lblPercent);

            _progress = new SlimProgressBar();
            _progress.Location = new Point(32, 480);
            _progress.Size = new Size(1016, 10);
            Controls.Add(_progress);

            Panel logBorder = new Panel();
            logBorder.BackColor = UiColors.Border;
            logBorder.Location = new Point(32, 500);
            logBorder.Size = new Size(1016, 154);
            Controls.Add(logBorder);

            _txtLog = new TextBox();
            _txtLog.Location = new Point(1, 1);
            _txtLog.Size = new Size(1014, 152);
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.BorderStyle = BorderStyle.None;
            _txtLog.BackColor = UiColors.LogBg;
            _txtLog.ForeColor = Color.FromArgb(199, 210, 227);
            _txtLog.Font = new Font("Consolas", 9.25F, FontStyle.Regular, GraphicsUnit.Point);
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.WordWrap = false;
            _txtLog.TabStop = false;
            logBorder.Controls.Add(_txtLog);

            _btnLaunch = MakeButton("启动当前登录器", 32, 666, 180, 42, UiColors.Surface3,
                Color.FromArgb(49, 66, 95), UiColors.Surface2, UiColors.Text);
            Controls.Add(_btnLaunch);
            _btnLaunch.Click += BtnLaunch_Click;

            _btnRollback = MakeButton("回滚上次切换", 220, 666, 190, 42, UiColors.Surface3,
                Color.FromArgb(49, 66, 95), UiColors.Surface2, UiColors.Text);
            Controls.Add(_btnRollback);
            _btnRollback.Click += BtnRollback_Click;

            _btnOpenSnapshots = MakeButton("打开快照目录", 418, 666, 156, 42, UiColors.Surface3,
                Color.FromArgb(49, 66, 95), UiColors.Surface2, UiColors.Text);
            Controls.Add(_btnOpenSnapshots);
            _btnOpenSnapshots.Click += BtnOpenSnapshots_Click;

            _btnCheck = MakeButton("核对当前渠道", 582, 666, 156, 42, UiColors.Surface3,
                Color.FromArgb(49, 66, 95), UiColors.Surface2, UiColors.Text);
            Controls.Add(_btnCheck);
            _btnCheck.Click += BtnCheck_Click;

            Label footer1 = MakeLabel("官 B 同服，账号不互通  ·  本工具只切换渠道文件，不迁移或修改账号与存档",
                9F, FontStyle.Regular, UiColors.Muted, new Point(32, 722), new Size(1016, 22),
                ContentAlignment.MiddleLeft);
            Controls.Add(footer1);

            Label footer2 = MakeLabel("请先完全退出游戏与启动器，再执行切换。切换前会自动备份当前渠道快照；首次使用 B 服会部署随工具附带的官方 B 服登录器。",
                8.25F, FontStyle.Regular, UiColors.Dim, new Point(32, 745), new Size(1016, 22),
                ContentAlignment.MiddleLeft);
            Controls.Add(footer2);
        }

        private CardPanel BuildChannelCard(bool official)
        {
            CardPanel card = new CardPanel();
            card.Location = new Point(official ? 32 : 551, 207);
            card.Size = new Size(497, 201);
            card.AccentColor = official ? UiColors.Gold : UiColors.Pink;

            Label title = MakeCardLabel(official ? "官服" : "B 服", 19F, FontStyle.Bold, UiColors.Text,
                new Point(24, 15), new Size(260, 38), ContentAlignment.MiddleLeft);
            card.Controls.Add(title);

            Label sub = MakeCardLabel(official ? "乐元素官方账号登录" : "哔哩哔哩账号登录", 10F, FontStyle.Bold,
                official ? Color.FromArgb(225, 187, 115) : Color.FromArgb(255, 151, 179),
                new Point(24, 53), new Size(350, 24), ContentAlignment.MiddleLeft);
            card.Controls.Add(sub);

            Label desc = MakeCardLabel(official
                ? "使用官方通行证进入游戏。由乐元素官方 PC 启动器负责更新与登录。"
                : "使用 B 站账号进入同一游戏世界。首次切换会部署内置的官方 B 服登录器。",
                9F, FontStyle.Regular, UiColors.Muted, new Point(24, 81), new Size(430, 42),
                ContentAlignment.TopLeft);
            card.Controls.Add(desc);

            Label glyph = MakeCardLabel(official ? "官" : "B", 38F, FontStyle.Bold,
                official ? Color.FromArgb(63, 52, 34) : Color.FromArgb(79, 40, 55),
                new Point(398, 8), new Size(78, 68), ContentAlignment.MiddleRight);
            card.Controls.Add(glyph);

            Label meta = MakeCardLabel(official ? "渠道快照 · 19 个文件" : "渠道快照 · 89 个文件 · 首次使用部署登录器",
                8.5F, FontStyle.Regular, UiColors.Dim, new Point(24, 132), new Size(445, 22),
                ContentAlignment.MiddleLeft);
            card.Controls.Add(meta);

            PillLabel pill = new PillLabel();
            pill.Text = "当前渠道";
            pill.Font = UIFont(8F, FontStyle.Bold);
            pill.FillColor = official ? UiColors.Gold : UiColors.Pink;
            pill.PillTextColor = Color.FromArgb(26, 18, 10);
            pill.Location = new Point(official ? 100 : 98, 24);
            pill.Size = new Size(82, 24);
            pill.Visible = false;
            card.Controls.Add(pill);

            AccentButton button = MakeButton(official ? "切换到官服" : "切换到 B 服", 24, 157, 449, 38,
                official ? UiColors.Gold : UiColors.Pink,
                official ? UiColors.GoldHover : UiColors.PinkHover,
                official ? UiColors.GoldPressed : UiColors.PinkPressed,
                official ? Color.FromArgb(30, 23, 11) : Color.FromArgb(38, 16, 26));
            card.Controls.Add(button);

            if (official)
            {
                _btnOfficial = button;
                _pillOfficial = pill;
                _lblOfficialMeta = meta;
            }
            else
            {
                _btnBili = button;
                _pillBili = pill;
                _lblBiliMeta = meta;
            }
            button.Click += official ? (EventHandler)BtnOfficial_Click : BtnBili_Click;
            return card;
        }

        private async void OnFormShown(object sender, EventArgs e)
        {
            await InitializeAsync();
            if (!string.IsNullOrEmpty(_options.PreviewPath))
            {
                await Task.Delay(350);
                RenderPreview(_options.PreviewPath);
                Close();
            }
        }

        private async Task InitializeAsync()
        {
            SetBusy(true);
            try
            {
                _env = await Task.Run(() => RuntimeEnvironment.Load(_options.ConfigPath));
                _service = new SwitchService(_env);
                if (_options.NoAutoLaunch)
                    _chkLaunch.Checked = false;
                try
                {
                    _env.SaveUserSettings();
                }
                catch
                {
                }
                ResetProgress("正在检测游戏安装…");
                RefreshStatus();
                SetIdleStage();
                AppendLog("《白银之城》PC 版渠道转换器已就绪。");
                if (_env.IsTestProfile)
                    AppendLog("当前使用测试配置：" + _env.ProfilePath);
                if (_status != null && !string.IsNullOrEmpty(_status.ConfigError))
                    AppendLog("读取游戏配置出错：" + _status.ConfigError);
                if (_status != null && _status.Pending != null)
                    AppendLog("提示：检测到未完成的切换记录（" + ChannelCatalog.DisplayName(_status.Pending.From)
                        + " → " + ChannelCatalog.DisplayName(_status.Pending.To)
                        + "）。请重新执行切换或回滚，切勿直接启动游戏。");
                if (_status != null && !_status.BiliLauncherInstalled)
                    AppendLog("B 服登录器尚未部署；首次切换到 B 服时会自动完成。");
            }
            catch (Exception ex)
            {
                AppendLog("初始化失败：" + ex.Message);
                _lblStage.Text = "未找到可用的游戏安装";
                _lblStage.ForeColor = UiColors.Pink;
                MessageBox.Show(this, ex.Message, "无法检测游戏", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            if (busy)
            {
                _btnOfficial.Enabled = false;
                _btnBili.Enabled = false;
                _btnLaunch.Enabled = false;
                _btnRollback.Enabled = false;
                _btnOpenSnapshots.Enabled = false;
                _btnCheck.Enabled = false;
                _btnRefresh.Enabled = false;
                _chkLaunch.Enabled = false;
                Cursor = Cursors.WaitCursor;
            }
            else
            {
                Cursor = Cursors.Default;
                if (_service != null)
                    RefreshStatus();
            }
        }

        private void RefreshStatus()
        {
            if (_service == null)
                return;
            try
            {
                _status = _service.Inspect();
            }
            catch (Exception ex)
            {
                _lblStage.Text = "状态读取失败：" + ex.Message;
                return;
            }
            string channel = _status.CurrentChannel;
            bool valid = _status.GameFilesPresent && ChannelCatalog.IsValid(channel);
            _lblGamePath.Text = _env.GameDir ?? "未检测到《白银之城》安装目录";

            _pillOfficial.Visible = channel == ChannelCatalog.Official;
            _pillBili.Visible = channel == ChannelCatalog.Bilibili;
            _cardOfficial.IsCurrent = channel == ChannelCatalog.Official;
            _cardBili.IsCurrent = channel == ChannelCatalog.Bilibili;

            if (channel == ChannelCatalog.Official)
                _btnOfficial.Text = "当前已是官服";
            else if (!_status.OfficialLauncherInstalled)
                _btnOfficial.Text = "缺少官服启动器";
            else
                _btnOfficial.Text = "切换到官服";

            _btnBili.Text = channel == ChannelCatalog.Bilibili ? "当前已是 B 服" : "切换到 B 服";

            _btnOfficial.Enabled = !_busy && valid && channel != ChannelCatalog.Official && _status.OfficialLauncherInstalled;
            _btnBili.Enabled = !_busy && valid && channel != ChannelCatalog.Bilibili;

            _btnLaunch.Enabled = !_busy && valid && (channel != ChannelCatalog.Official || _status.OfficialLauncherInstalled);
            _btnLaunch.Text = valid ? "启动" + ChannelCatalog.DisplayName(channel) + "登录器" : "启动当前登录器";

            LastSwitchRecord last = _status.LastSwitch;
            bool canRollback = last != null && ChannelCatalog.IsValid(last.From) && last.From != channel;
            _btnRollback.Enabled = !_busy && valid && canRollback;
            _btnRollback.Text = canRollback ? "回滚到" + ChannelCatalog.DisplayName(last.From) : "回滚上次切换";

            _btnOpenSnapshots.Enabled = !_busy;
            _btnCheck.Enabled = !_busy && valid;
            _btnRefresh.Enabled = !_busy;
            _chkLaunch.Enabled = !_busy;

            _lblOfficialMeta.Text = "渠道快照 · " + _status.OfficialSnapshotFileCount + " 个文件 · 已就绪";
            _lblBiliMeta.Text = "渠道快照 · " + _status.BiliSnapshotFileCount + " 个文件 · 首次切换部署登录器";

            if (!string.IsNullOrEmpty(_status.ConfigError) && _status.ConfigError != _lastConfigError)
            {
                _lastConfigError = _status.ConfigError;
                AppendLog("读取渠道配置失败：" + _status.ConfigError);
            }
            if (!valid && _service != null)
            {
                _lblStage.Text = _status.GameFilesPresent ? "游戏目录有效，但渠道配置无法识别" : "未检测到有效的《白银之城》游戏目录";
                _lblStage.ForeColor = UiColors.Pink;
            }
        }

        private void SetIdleStage()
        {
            if (_status == null || !ChannelCatalog.IsValid(_status.CurrentChannel))
                return;
            if (_status.IsGameRunning)
            {
                _lblStage.Text = "检测到游戏或启动器正在运行，切换前请先完全退出";
                _lblStage.ForeColor = UiColors.Gold;
            }
            else
            {
                _lblStage.Text = "当前渠道：" + ChannelCatalog.DisplayName(_status.CurrentChannel) + " · 准备就绪";
                _lblStage.ForeColor = UiColors.Text;
            }
        }

        private void ResetProgress(string stage)
        {
            _progress.Value = 0;
            _lblPercent.Text = "0%";
            _lblStage.Text = stage;
            _lblStage.ForeColor = UiColors.Text;
        }

        private void OnProgress(SwitchProgress p)
        {
            if (p == null)
                return;
            _progress.Value = p.Percent;
            _lblPercent.Text = p.Percent + "%";
            _lblStage.Text = p.Stage ?? "";
            _lblStage.ForeColor = UiColors.Text;
        }

        private async void BtnOfficial_Click(object sender, EventArgs e)
        {
            await DoSwitchAsync(ChannelCatalog.Official, false);
        }

        private async void BtnBili_Click(object sender, EventArgs e)
        {
            await DoSwitchAsync(ChannelCatalog.Bilibili, false);
        }

        private async Task DoSwitchAsync(string target, bool rollback)
        {
            if (_busy || _service == null)
                return;
            string current;
            try
            {
                current = _service.ReadCurrentChannel();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "无法读取渠道", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (current == target)
            {
                AppendLog("当前已经是" + ChannelCatalog.DisplayName(target) + "，无需切换。");
                return;
            }
            string fromName = ChannelCatalog.DisplayName(current);
            string toName = ChannelCatalog.DisplayName(target);
            string confirm = (rollback ? "确认回滚到上次切换前的渠道" + toName + "？" : "确认把《白银之城》从" + fromName + "切换到" + toName + "？")
                + Environment.NewLine + Environment.NewLine
                + "• 仅替换渠道相关文件，切换前会自动备份当前渠道快照；" + Environment.NewLine
                + "• 官 B 同服，但登录账号不互通，本工具不迁移账号；" + Environment.NewLine
                + "• 请确认游戏与启动器已完全退出，并使用对应的" + toName + "账号登录。";
            DialogResult answer = MessageBox.Show(this, confirm, rollback ? "确认回滚" : "确认切换",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
                return;

            ResetProgress("准备切换…");
            SetBusy(true);
            bool success = false;
            try
            {
                AppendLog((rollback ? "开始回滚：" : "开始切换：") + fromName + " → " + toName);
                Progress<SwitchProgress> progress = new Progress<SwitchProgress>(OnProgress);
                SwitchOperationResult result = await Task.Run(() => _service.SwitchChannel(target, progress));
                success = true;
                AppendLog(result.Message);
                if (result.Changed)
                    AppendLog("原渠道快照已保存在：" + result.SnapshotBackupPath);
                _progress.Value = 100;
                _lblPercent.Text = "100%";
                _lblStage.Text = "切换完成 · 可启动" + toName + "登录器";
                _lblStage.ForeColor = UiColors.Success;
            }
            catch (Exception ex)
            {
                AppendLog("切换失败：" + ex.Message);
                _lblStage.Text = "切换失败，请查看日志";
                _lblStage.ForeColor = UiColors.Pink;
                MessageBox.Show(this, ex.Message, "切换失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
            if (success && _chkLaunch.Checked)
                await LaunchCurrentAsync();
        }

        private async void BtnLaunch_Click(object sender, EventArgs e)
        {
            await LaunchCurrentAsync();
        }

        private async Task LaunchCurrentAsync()
        {
            if (_busy || _service == null)
                return;
            SetBusy(true);
            try
            {
                string channel = _service.ReadCurrentChannel();
                ResetProgress("正在启动" + ChannelCatalog.DisplayName(channel) + "登录器…");
                Progress<SwitchProgress> progress = new Progress<SwitchProgress>(OnProgress);
                AppendLog("正在启动" + ChannelCatalog.DisplayName(channel) + "登录器…");
                LaunchResult result = await Task.Run(() => _service.LaunchChannel(channel, progress));
                if (result.Started)
                {
                    _progress.Value = 100;
                    _lblPercent.Text = "100%";
                    _lblStage.Text = ChannelCatalog.DisplayName(channel) + "登录器已启动，请在新窗口中登录";
                    _lblStage.ForeColor = UiColors.Success;
                    AppendLog(result.Message + " " + result.LauncherPath);
                }
                else
                {
                    _lblStage.Text = "未启动登录器";
                    _lblStage.ForeColor = UiColors.Gold;
                    AppendLog(result.Message);
                    MessageBox.Show(this, result.Message, "未启动登录器", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                AppendLog("启动失败：" + ex.Message);
                _lblStage.Text = "登录器启动失败";
                _lblStage.ForeColor = UiColors.Pink;
                MessageBox.Show(this, ex.Message, "启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void BtnRollback_Click(object sender, EventArgs e)
        {
            if (_busy || _service == null)
                return;
            LastSwitchRecord last = _service.ReadLastSwitch();
            if (last == null || !ChannelCatalog.IsValid(last.From))
            {
                MessageBox.Show(this, "没有可用的上次切换记录。", "无法回滚", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            await DoSwitchAsync(last.From, true);
        }

        private async void BtnCheck_Click(object sender, EventArgs e)
        {
            if (_busy || _service == null)
                return;
            SetBusy(true);
            ResetProgress("正在核对当前渠道文件…");
            try
            {
                string channel = _service.ReadCurrentChannel();
                AppendLog("开始核对" + ChannelCatalog.DisplayName(channel) + "渠道文件与快照…");
                Progress<SwitchProgress> progress = new Progress<SwitchProgress>(OnProgress);
                ChannelCompareResult result = await Task.Run(() => _service.CompareCurrentWithSnapshot(channel));
                string summary = "核对完成：共 " + result.Total + " 个渠道文件，匹配 " + result.Matching
                    + " 个，缺失 " + result.Missing + " 个，不同 " + result.Different + " 个。";
                AppendLog(summary);
                foreach (string example in result.Examples)
                    AppendLog("  " + example);
                if (result.Missing == 0 && result.Different == 0)
                {
                    _progress.Value = 100;
                    _lblPercent.Text = "100%";
                    _lblStage.Text = "核对通过：当前渠道文件与快照一致";
                    _lblStage.ForeColor = UiColors.Success;
                }
                else
                {
                    _lblStage.Text = "核对完成：有 " + (result.Missing + result.Different) + " 个文件与快照不同";
                    _lblStage.ForeColor = UiColors.Gold;
                    MessageBox.Show(this, summary + Environment.NewLine + Environment.NewLine
                        + "不同可能是启动器已经更新了游戏。下次切换前会自动保存当前渠道快照；如怀疑文件损坏，可启动当前渠道并执行启动器自带的修复功能。",
                        "核对结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                AppendLog("核对失败：" + ex.Message);
                _lblStage.Text = "核对失败";
                _lblStage.ForeColor = UiColors.Pink;
                MessageBox.Show(this, ex.Message, "核对失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void BtnOpenSnapshots_Click(object sender, EventArgs e)
        {
            if (_env == null)
                return;
            try
            {
                Directory.CreateDirectory(_env.ChannelsRoot);
                Process.Start("explorer.exe", _env.ChannelsRoot);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "无法打开目录", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnRefresh_Click(object sender, EventArgs e)
        {
            if (_busy)
                return;
            SetBusy(true);
            try
            {
                _env = await Task.Run(() => RuntimeEnvironment.Load(_options.ConfigPath));
                _service = new SwitchService(_env);
                RefreshStatus();
                SetIdleStage();
                AppendLog("已重新检测游戏安装与当前渠道。");
            }
            catch (Exception ex)
            {
                AppendLog("重新检测失败：" + ex.Message);
                MessageBox.Show(this, ex.Message, "重新检测失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void AppendLog(string message)
        {
            if (_txtLog == null)
                return;
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message;
            try
            {
                if (_txtLog.TextLength > 0)
                    _txtLog.AppendText(Environment.NewLine);
                _txtLog.AppendText(line);
                _txtLog.SelectionStart = _txtLog.TextLength;
                _txtLog.ScrollToCaret();
            }
            catch
            {
            }
            if (_env != null)
            {
                try
                {
                    string logDir = Path.Combine(_env.DataRoot, "logs");
                    Directory.CreateDirectory(logDir);
                    File.AppendAllText(Path.Combine(logDir, "ui.log"), line + Environment.NewLine, new UTF8Encoding(false));
                }
                catch
                {
                }
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                MessageBox.Show(this, "正在切换或核对文件，请等待操作完成后关闭窗口。", "请稍候",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void RenderPreview(string path)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                using (Bitmap bmp = new Bitmap(Width, Height))
                {
                    DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            catch
            {
            }
        }
    }
}
