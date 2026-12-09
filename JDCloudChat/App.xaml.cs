using AyuUI.Controll.Controls;
using AyuUI.Controll.IOC;
using AyuUI.Controll.IOC.Simple;
using AyuUI.Controll.Messaging;
using JDCloudChat.Models;
using JDCloudChat.Views;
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
        protected override async void OnStartup(StartupEventArgs e)
        {
            ConfigureServices();
            base.OnStartup(e);
            // 1. 显示启动动画窗口
            var splash = new SplashWindow();
            var v = typeof(AyuUI.Controll.Controls.CustomWindow).Assembly.GetName().Version;
            GlobalVar.Version = $"v{v?.Major}.{v?.Minor}.{v?.Build}";
            splash.VersionText.Text = GlobalVar.Version;
            splash.Show();

            // 2. 在后台线程异步加载数据，保持 UI 动画流畅不卡顿
            await Task.Run(async () =>
            {
                splash.UpdateStatus("正在加载基础配置...");
                await Task.Delay(800); // 模拟耗时操作

                splash.UpdateStatus("正在连接数据库...");
                await Task.Delay(800);

                splash.UpdateStatus("正在加载自定义数据...");
                await Task.Delay(500);

                splash.UpdateStatus("加载完成，正在进入主界面...");
                await Task.Delay(400);
            });

            // 3. 初始化并显示主窗口
            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();

            // 4. 淡出关闭启动窗口
            await splash.CloseWithFadeOutAsync();
        }
    }
}
