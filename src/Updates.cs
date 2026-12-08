using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Duo
{
    internal static class Updates
    {
        internal static bool Valid(string revision)
        {
            return revision != null && Regex.IsMatch(revision,@"\A[0-9a-f]{40}\z");
        }
        internal static string InstalledRevision()
        {
            var attr = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
                typeof(Updates).Assembly,typeof(AssemblyInformationalVersionAttribute));
            return attr != null && Valid(attr.InformationalVersion) ? attr.InformationalVersion : null;
        }
        internal static string PublishedRevision()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/icschlup/DUO/git/ref/heads/main");
            request.UserAgent = "DUO-Windows"; request.Accept = "application/vnd.github+json";
            request.Timeout = request.ReadWriteTimeout = 12000; request.AllowAutoRedirect = false;
            using (var response = request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                var buffer = new char[8193];
                int n = reader.ReadBlock(buffer,0,buffer.Length);
                if (n == buffer.Length) throw new InvalidDataException("Invalid GitHub ref.");
                object record = new JavaScriptSerializer().DeserializeObject(new string(buffer,0,n));
                object obj = Fields.Get(record,"object");
                string sha = Fields.Get(obj,"sha") as string;
                if (Fields.Get(record,"ref") as string != "refs/heads/main" ||
                    Fields.Get(obj,"type") as string != "commit" || !Valid(sha)) throw new InvalidDataException("Invalid GitHub ref.");
                return sha;
            }
        }
        internal static Process Launch(string revision,int pid)
        {
            if (!Valid(revision) || pid <= 0) throw new ArgumentException("Invalid update target.");
            string command = "$ErrorActionPreference='Stop';try { & ([scriptblock]::Create((Invoke-RestMethod " +
                "'https://raw.githubusercontent.com/icschlup/DUO/"+revision+"/install.ps1'))) -Revision '"+revision+
                "' -UpdateProcessId "+pid.ToString(System.Globalization.CultureInfo.InvariantCulture)+
                " } catch { Add-Type -AssemblyName System.Windows.Forms; [void][Windows.Forms.MessageBox]::Show($_.Exception.Message,'DUO'); exit 1 }";
            string shell = Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
            return Process.Start(new ProcessStartInfo(shell,"-NoProfile -NonInteractive -EncodedCommand " +
                Convert.ToBase64String(Encoding.Unicode.GetBytes(command))) { UseShellExecute = false,CreateNoWindow = true });
        }
    }
}
