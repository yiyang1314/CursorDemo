using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AyuUI.Controll.Controls
{
    /// <summary>
    /// 把 XAML 里写的相对路径解析成真实文件路径。
    /// 依次尝试：当前工作目录 → 应用程序目录 → 从应用程序目录逐级向上（开发期 bin\Release → 项目目录）。
    /// </summary>
    internal static class LocalFileResolver
    {
        private const int MaxParentLevels = 5;

        public static string Resolve(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;

            try
            {
                if (Path.IsPathRooted(path))
                    return File.Exists(path) ? Path.GetFullPath(path) : null;
            }
            catch
            {
                return null;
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
                    // 非法路径片段直接跳过
                }
            }

            return null;
        }

        public static bool TryRead(string path, out string content)
        {
            content = null;
            string fullPath = Resolve(path);
            if (fullPath == null) return false;

            try
            {
                content = File.ReadAllText(fullPath, Encoding.UTF8);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static IEnumerable<string> EnumerateCandidates(string path)
        {
            yield return Path.Combine(Environment.CurrentDirectory, path);
            yield return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);

            DirectoryInfo dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            for (int i = 0; i < MaxParentLevels && dir != null; i++, dir = dir.Parent)
            {
                yield return Path.Combine(dir.FullName, path);
            }
        }
    }
}
