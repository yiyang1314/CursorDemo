using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JDCloudChat.Models
{
    public static class GlobalVar
    {
        public static string PrefixUrl = "https://github.com/yiyang1314/CursorDemo/releases/tag/";

        /// <summary>
        /// AyuUI.Controll 程序集版本（形如 v1.1.5）。默认值直接取自程序集，
        /// 保证设计器（不会执行 App.OnStartup）等早期访问场景也不为空。
        /// </summary>
        public static string Version { get; set; } = GetFrameworkVersion();

        public static string GithubUrl => (PrefixUrl + Version);

        private static string GetFrameworkVersion()
        {
            var v = typeof(AyuUI.Controll.Controls.CustomWindow).Assembly.GetName().Version;
            return $"v{v?.Major}.{v?.Minor}.{v?.Build}";
        }
    }
}
