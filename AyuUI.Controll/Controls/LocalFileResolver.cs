using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Markup;

namespace AyuUI.Controll.Controls
{
    /// <summary>
    /// 把 XAML 里写的相对路径解析成真实文件路径。
    /// 依次尝试：当前工作目录 → 应用程序目录 → 从应用程序目录逐级向上（开发期 bin\Release → 项目目录）。
    /// </summary>
    internal static class LocalFileResolver
    {
        private const int MaxParentLevels = 5;
        private const string PackPrefix = "pack://application:,,,/";

        private static readonly HttpClient Http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        public static bool TryRead(string path, out string content)
        {
            content = null;
            if (string.IsNullOrWhiteSpace(path)) return false;

            path = path.Trim();

            // 1. 网络文件 (http / https)
            if (IsHttpUrl(path))
            {
                return TryReadFromWeb(path, out content);
            }

            // 2. WPF 程序集资源 (Pack URI 或 /Assembly;component/...)
            // 必须在 Path.IsPathRooted 之前判断
            if (IsPackUri(path))
            {
                if (TryReadFromPackUri(path, out content)) return true;
                if (TryReadFromManifestResource(path, out content)) return true;
                return false;
            }

            // 3. 本地绝对路径 / UNC 路径
            if (Path.IsPathRooted(path) || path.StartsWith(@"\\", StringComparison.Ordinal))
            {
                return TryReadLocalFile(path, out content);
            }

            // 4. 本地相对路径
            foreach (string candidate in EnumerateCandidates(path))
            {
                if (TryReadLocalFile(candidate, out content))
                {
                    return true;
                }
            }

            return false;
        }

        public static string Resolve(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            path = path.Trim();

            if (IsPackUri(path) || IsHttpUrl(path)) return null;

            try
            {
                if ((Path.IsPathRooted(path) || path.StartsWith(@"\\", StringComparison.Ordinal))
                    && File.Exists(path))
                {
                    return Path.GetFullPath(path);
                }
            }
            catch
            {
            }

            foreach (string candidate in EnumerateCandidates(path))
            {
                try
                {
                    if (File.Exists(candidate))
                        return Path.GetFullPath(candidate);
                }
                catch
                {
                }
            }

            return null;
        }

        #region 网络读取

        private static bool IsHttpUrl(string path)
        {
            Uri uri;
            return Uri.TryCreate(path, UriKind.Absolute, out uri)
                   && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static bool TryReadFromWeb(string url, out string content)
        {
            content = null;
            try
            {
                content = Http.GetStringAsync(url).GetAwaiter().GetResult();
                return true;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region WPF 程序集资源

        private static bool IsPackUri(string path)
        {
            return path.StartsWith("pack://", StringComparison.OrdinalIgnoreCase)
                   || path.IndexOf(";component/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool TryReadFromPackUri(string path, out string content)
        {
            content = null;
            try
            {
                string asmName = ExtractAssemblyName(path);
                if (!string.IsNullOrEmpty(asmName))
                {
                    try { Assembly.Load(asmName); } catch { }
                }

                Uri uri = path.StartsWith("pack://", StringComparison.OrdinalIgnoreCase)
                    ? new Uri(path, UriKind.Absolute)
                    : new Uri(path, UriKind.Relative);

                var info = Application.GetResourceStream(uri);
                if (info == null || info.Stream == null) return false;

                using (Stream stream = info.Stream)
                using (var ms = new MemoryStream())
                {
                    stream.CopyTo(ms);
                    byte[] bytes = ms.ToArray();
                    if (bytes.Length == 0) return false;

                    // 如果是 BAML（被误编译为 Page），尝试转回 XAML 文本
                    if (LooksLikeBinaryBaml(bytes))
                    {
                        using (var bamlStream = new MemoryStream(bytes))
                        {
                            object obj = XamlReader.Load(bamlStream);
                            content = XamlWriter.Save(obj);
                            return true;
                        }
                    }

                    content = Encoding.UTF8.GetString(bytes);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static string ExtractAssemblyName(string path)
        {
            int idx = path.IndexOf(";component/", StringComparison.OrdinalIgnoreCase);
            if (idx <= 0) return null;

            string prefix = path.Substring(0, idx);

            // 修复：.NET 4.8 不支持三参数 Replace，改用 StartsWith + Substring
            if (prefix.StartsWith(PackPrefix, StringComparison.OrdinalIgnoreCase))
            {
                prefix = prefix.Substring(PackPrefix.Length);
            }

            prefix = prefix.TrimStart('/');
            return string.IsNullOrWhiteSpace(prefix) ? null : prefix;
        }

        private static bool LooksLikeBinaryBaml(byte[] bytes)
        {
            if (bytes.Length < 2) return false;

            int nonPrintable = 0;
            int checkLen = Math.Min(bytes.Length, 64);
            for (int i = 0; i < checkLen; i++)
            {
                byte b = bytes[i];
                if (b < 9 || (b > 13 && b < 32))
                {
                    nonPrintable++;
                }
            }
            return nonPrintable > checkLen / 4;
        }

        #endregion

        #region EmbeddedResource 兜底

        private static bool TryReadFromManifestResource(string path, out string content)
        {
            content = null;
            try
            {
                string asmName = ExtractAssemblyName(path);
                if (string.IsNullOrEmpty(asmName)) return false;

                Assembly asm = Assembly.Load(asmName);
                int idx = path.IndexOf(";component/", StringComparison.OrdinalIgnoreCase);
                string relative = idx >= 0 ? path.Substring(idx + ";component/".Length) : path;
                relative = relative.Replace('/', '.').Replace('\\', '.');

                string resourceName = asm.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith(relative, StringComparison.OrdinalIgnoreCase));

                if (resourceName == null) return false;

                using (Stream stream = asm.GetManifestResourceStream(resourceName))
                {
                    if (stream == null) return false;
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        content = reader.ReadToEnd();
                        return true;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region 本地文件读取

        private static bool TryReadLocalFile(string path, out string content)
        {
            content = null;
            try
            {
                if (!File.Exists(path)) return false;
                content = File.ReadAllText(path, Encoding.UTF8);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static IEnumerable<string> EnumerateCandidates(string path)
        {
            yield return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
            yield return Path.Combine(Directory.GetCurrentDirectory(), path);

            string dir = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < MaxParentLevels && !string.IsNullOrEmpty(dir); i++)
            {
                yield return Path.Combine(dir, path);
                DirectoryInfo parent = Directory.GetParent(dir);
                dir = parent != null ? parent.FullName : null;
            }
        }

        #endregion
    }
}
