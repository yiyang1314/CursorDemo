using System.IO;
using System.Reflection;
using System.Text;

namespace JDCloudChat.Views
{
    /// <summary>
    /// 以嵌入资源方式提供源码原文，避免把 .xaml/.cs 复制到程序输出目录。
    /// </summary>
    public static class GalleryEmbeddedSources
    {
        private const string Prefix = "JDCloudChat.Sources.";

        private static string _mainWindowXaml;
        private static string _mainWindowCSharp;
        private static string _galleryXaml;

        public static string MainWindowXaml
        {
            get
            {
                if (_mainWindowXaml == null)
                    _mainWindowXaml = Read("MainWindow.xaml");
                return _mainWindowXaml;
            }
        }

        public static string MainWindowCSharp
        {
            get
            {
                if (_mainWindowCSharp == null)
                    _mainWindowCSharp = Read("MainWindow.xaml.cs");
                return _mainWindowCSharp;
            }
        }

        public static string AyuGalleryViewXaml
        {
            get
            {
                if (_galleryXaml == null)
                    _galleryXaml = Read("AyuGalleryView.xaml");
                return _galleryXaml;
            }
        }

        private static string Read(string fileName)
        {
            Assembly assembly = typeof(GalleryEmbeddedSources).Assembly;
            using (Stream stream = assembly.GetManifestResourceStream(Prefix + fileName))
            {
                if (stream == null)
                    return string.Empty;

                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    return reader.ReadToEnd();
            }
        }
    }
}
