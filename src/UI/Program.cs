using System;
using System.Windows.Forms;

namespace SilverSwitch.UI
{
    internal sealed class UiOptions
    {
        public string ConfigPath { get; set; }
        public string PreviewPath { get; set; }
        public bool NoAutoLaunch { get; set; }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            UiOptions options = new UiOptions();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--config" && i + 1 < args.Length)
                    options.ConfigPath = args[++i];
                else if (args[i] == "--preview" && i + 1 < args.Length)
                    options.PreviewPath = args[++i];
                else if (args[i] == "--no-launch")
                    options.NoAutoLaunch = true;
                else if (args[i] == "--help" || args[i] == "-h" || args[i] == "/?")
                {
                    MessageBox.Show(
                        "白银之城 · 渠道转换器\n\n"
                        + "直接双击运行即可。\n"
                        + "可选参数（排查问题用）：\n"
                        + "  --config  指定测试配置文件\n"
                        + "  --no-launch  切换后不自动启动登录器\n"
                        + "  --preview 将界面渲染为 PNG 后退出\n",
                        "白银之城 · 渠道转换器", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }
            }

            try
            {
                Application.Run(new MainForm(options));
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "渠道转换器启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
