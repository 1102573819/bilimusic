using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;

// Restore the x64 WebView2 SDK components needed by this WinForms build.
static class Restore
{
    const string Version = "1.0.4370.26";
    const string Hash = "1C0DACAC84B70109B3FD42F90C53A0BA942ABC3A87590D7A4E0CCD86E4A06CF4";
    static readonly string[] Entries = {
        "lib/net462/Microsoft.Web.WebView2.Core.dll",
        "lib/net462/Microsoft.Web.WebView2.WinForms.dll",
        "runtimes/win-x64/native/WebView2Loader.dll"
    };

    static int Main()
    {
        try
        {
            string url = "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/" +
                Version + "/microsoft.web.webview2." + Version + ".nupkg";
            Console.WriteLine("Restoring Microsoft.Web.WebView2 " + Version + " from NuGet...");
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            byte[] data;
            using (var web = new WebClient()) data = web.DownloadData(url);
            using (var sha = SHA256.Create())
            {
                if (BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "") != Hash)
                    throw new InvalidDataException("WebView2 package checksum mismatch.");
            }

            Directory.CreateDirectory("lib");
            using (var stream = new MemoryStream(data, false))
            using (var zip = new ZipArchive(stream))
            {
                foreach (var path in Entries)
                {
                    var file = Path.Combine("lib", Path.GetFileName(path));
                    var entry = zip.GetEntry(path);
                    if (entry == null) throw new InvalidDataException("Missing entry: " + path);
                    entry.ExtractToFile(file, true);
                }
            }
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }
}
