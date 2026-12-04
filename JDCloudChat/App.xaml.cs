using AyuUI.Controll.Controls;
using AyuUI.Controll.IOC;
using AyuUI.Controll.IOC.Simple;
using AyuUI.Controll.Messaging;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;

namespace JDCloudChat
{
    /// <summary>
    /// App.xaml 的交互逻辑
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) => WriteCrashLog(e.ExceptionObject as Exception);
            DispatcherUnhandledException += (s, e) => WriteCrashLog(e.Exception);
        }

        private static void WriteCrashLog(Exception ex)
        {
            if (ex == null) return;
            try
            {
                File.WriteAllText(
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine + ex);
            }
            catch
            {
                // 日志写入失败时不影响主流程
            }
        }

        private static void ConfigureServices()
        {
            var container = AyuContainer.Default;

            // 1. 自动扫描当前程序集内所有标记了 [Service] 的类
            container.RegisterFromAssembly(Assembly.GetExecutingAssembly());
            container.RegisterSingleton<AyuMessenger>();
           // container.RegisterSingleton<NotificationWindow>();
        }
        protected override void OnStartup(StartupEventArgs e)
        {
            ConfigureServices();
            base.OnStartup(e);
        }
    }
}
