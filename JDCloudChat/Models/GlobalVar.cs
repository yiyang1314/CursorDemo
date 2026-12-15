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
        public static string Version { get; set; } = string.Empty;

        public static string GithubUrl => (PrefixUrl + Version);
    }
}
