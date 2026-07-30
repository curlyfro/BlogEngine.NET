using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BlogEngine.Core;
using ICSharpCode.SharpZipLib.Core;
using ICSharpCode.SharpZipLib.Zip;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace BlogEngine.NET.Controllers.Setup.Upgrade;

[ApiController]
[Route("setup/upgrade/[controller]")]
[Authorize]
public sealed class UpdaterController : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;

    private readonly StringCollection _ignoreDirs;
    private readonly List<InstalledLog> _installed;
    private readonly string _root;
    private readonly string _newZip;
    private readonly string _oldZip;
    private static readonly string _upgradeReleases = BlogConfig.GalleryFeedUrl.Replace("nuget", "/Releases/");
    private readonly string _downloadUrl;
    private readonly string _versionsTxt;
    private readonly bool _test = false; // when set to "true" will run in test mode without actually updating site
    private int _tries;

    public UpdaterController(IWebHostEnvironment env, IConfiguration configuration, IHttpClientFactory httpClientFactory)
    {
        _env = env;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;

        _root = _env.ContentRootPath;
        _newZip = Path.Combine(_root, "setup", "upgrade", "backup", "new.zip");
        _oldZip = Path.Combine(_root, "setup", "upgrade", "backup", "old.zip");
        _downloadUrl = _upgradeReleases + "{0}.zip";
        _versionsTxt = _upgradeReleases + "versions.txt";

        _ignoreDirs = new StringCollection();
        _ignoreDirs.Add(Path.Combine(_root, "Custom"));
        _ignoreDirs.Add(Path.Combine(_root, "setup", "upgrade"));

        _installed = new List<InstalledLog>();
    }

    public sealed record CheckRequest(string Version);

    [HttpPost("Check")]
    public async Task<ActionResult<string>> Check([FromBody] CheckRequest req)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var content = await client.GetStringAsync(_versionsTxt);
            using var reader = new StringReader(content);

            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (!string.IsNullOrEmpty(req.Version) && line.Contains('|'))
                {
                    var iCurrent = int.Parse(req.Version.Replace(".", ""));
                    var iFrom = int.Parse(line.Substring(0, line.IndexOf('|')).Replace(".", ""));
                    var iTo = int.Parse(line.Substring(line.LastIndexOf('|') + 1).Replace(".", ""));

                    if (iCurrent >= iFrom && iCurrent < iTo)
                    {
                        return Ok(line.Substring(line.LastIndexOf('|') + 1));
                    }
                }
            }
            return Ok("");
        }
        catch (Exception)
        {
            return Ok("");
        }
    }

    public sealed record DownloadRequest(string Version);

    [HttpPost("Download")]
    public async Task<ActionResult<string>> Download([FromBody] DownloadRequest req)
    {
        if (_test)
        {
            await Task.Delay(2000);
            return Ok("");
        }
        try
        {
            var backupDir = Path.Combine(_root, "setup", "upgrade", "backup");
            if (!Directory.Exists(backupDir))
                Directory.CreateDirectory(backupDir);

            if (System.IO.File.Exists(_newZip))
                System.IO.File.Delete(_newZip);

            var client = _httpClientFactory.CreateClient();
            var startTime = DateTime.UtcNow;
            using var responseStream = await client.GetStreamAsync(string.Format(_downloadUrl, req.Version.Replace(".", "")));
            using var fileStream = System.IO.File.OpenWrite(_newZip);

            byte[] buffer = new byte[4096];
            int bytesRead = await responseStream.ReadAsync(buffer, 0, 4096);
            while (bytesRead > 0)
            {
                await fileStream.WriteAsync(buffer, 0, bytesRead);
                DateTime nowTime = DateTime.UtcNow;
                if ((nowTime - startTime).TotalMinutes > 5)
                {
                    throw new ApplicationException("Download timed out");
                }
                bytesRead = await responseStream.ReadAsync(buffer, 0, 4096);
            }

            Utils.Log(string.Format("Upgrade: downloaded version {0} by {1}", req.Version, Security.CurrentUser.Identity.Name));
            return Ok("");
        }
        catch (Exception ex)
        {
            return Ok(ex.Message);
        }
    }

    [HttpPost("Extract")]
    public ActionResult<string> Extract()
    {
        if (_test)
        {
            System.Threading.Thread.Sleep(2000);
            return Ok("");
        }

        ZipFile? zf = null;
        string outFolder = Path.Combine(_root, "setup", "upgrade", "backup", "be");
        try
        {
            if (!Directory.Exists(outFolder))
                Directory.CreateDirectory(outFolder);

            FileStream fs = System.IO.File.OpenRead(_newZip);
            zf = new ZipFile(fs);

            foreach (ZipEntry zipEntry in zf)
            {
                if (!zipEntry.IsFile)
                {
                    continue;
                }
                string entryFileName = zipEntry.Name;

                byte[] buffer = new byte[4096];
                Stream zipStream = zf.GetInputStream(zipEntry);

                string fullZipToPath = Path.Combine(outFolder, entryFileName);
                string? directoryName = Path.GetDirectoryName(fullZipToPath);
                if (!string.IsNullOrEmpty(directoryName) && directoryName.Length > 0)
                    Directory.CreateDirectory(directoryName);

                using FileStream streamWriter = System.IO.File.Create(fullZipToPath);
                StreamUtils.Copy(zipStream, streamWriter, buffer);
            }
            return Ok("");
        }
        catch (Exception ex)
        {
            return Ok(ex.Message);
        }
        finally
        {
            if (zf != null)
            {
                zf.IsStreamOwner = true;
                zf.Close();
            }
        }
    }

    [HttpPost("Backup")]
    public ActionResult<string> Backup()
    {
        if (_test)
        {
            System.Threading.Thread.Sleep(2000);
            return Ok("");
        }

        try
        {
            var backupDir = Path.Combine(_root, "setup", "upgrade", "backup");
            var blogDir = _root;

            if (!Directory.Exists(backupDir))
                Directory.CreateDirectory(backupDir);

            if (System.IO.File.Exists(_oldZip))
                System.IO.File.Delete(_oldZip);

            var fsOut = System.IO.File.Create(_oldZip);
            var zipStream = new ZipOutputStream(fsOut);

            zipStream.SetLevel(3);
            int folderOffset = blogDir.Length + (blogDir.EndsWith(Path.DirectorySeparatorChar.ToString()) ? 0 : 1);

            CompressFolder(blogDir, zipStream, folderOffset);

            zipStream.IsStreamOwner = true;
            zipStream.Close();

            return Ok("");
        }
        catch (Exception ex)
        {
            return Ok(ex.Message);
        }
    }

    [HttpPost("Delete")]
    public ActionResult<string> DeleteFiles()
    {
        if (_test)
        {
            System.Threading.Thread.Sleep(2000);
            return Ok("");
        }
        try
        {
            DeleteDir("api");
            DeleteDir("editors");
            DeleteDir("Modules");
            DeleteDir("pics");

            // in version 3.3.0.0 widgets framework updated
            // and no longer compatible. delete for lesser versions
            int version = int.Parse(BlogSettings.Instance.Version().Replace(".", ""));
            if (version < 3300)
            {
                DeleteDir(Path.Combine("App_Data", "datastore", "widgets"));
            }

            ReplaceDir("Account");
            ReplaceDir("admin");
            ReplaceDir("fonts");

            ReplaceDir(Path.Combine("setup", "Mono"));
            ReplaceDir(Path.Combine("setup", "MySQL"));
            ReplaceDir(Path.Combine("setup", "SQL_CE"));
            ReplaceDir(Path.Combine("setup", "SQLite"));
            ReplaceDir(Path.Combine("setup", "SQLServer"));

            ReplaceDir("App_GlobalResources");
            ReplaceDir("Scripts");
            ReplaceDir("Content");
            ReplaceDir(Path.Combine("Custom", "Themes", "Standard"));
            ReplaceDir(Path.Combine("Custom", "Widgets"));

            return Ok("");
        }
        catch (Exception ex)
        {
            return Ok(ex.Message);
        }
    }

    [HttpPost("Install")]
    public ActionResult<string> Install()
    {
        if (_test)
        {
            CopyWebConfig();
            System.Threading.Thread.Sleep(2000);
            return Ok("");
        }
        try
        {
            ReplaceFile("archive.aspx");
            ReplaceFile("contact.aspx");
            ReplaceFile("default.aspx");
            ReplaceFile("error.aspx");
            ReplaceFile("error404.aspx");
            ReplaceFile("page.aspx");
            ReplaceFile("post.aspx");
            ReplaceFile("search.aspx");
            ReplaceFile("web.sitemap");
            ReplaceFile("wlwmanifest.xml");

            ReplaceFilesInDir("bin");

            ReplaceLabelsFile();

            CopyWebConfig();

            ReplaceFile("Global.asax");

            FixSH();

            // add few new custom controls
            string from = Path.Combine(_root, "setup", "upgrade", "backup", "be", "Custom", "Controls", "{0}");
            string to = Path.Combine(_root, "Custom", "Controls", "{0}");
            CopyFile(string.Format(from, "CommentList.ascx"), string.Format(to, "CommentList.ascx"));
            CopyFile(string.Format(from, "PostList.ascx"), string.Format(to, "PostList.ascx"));
            CopyFile(string.Format(from, Path.Combine("Defaults", "CommentView.ascx")), string.Format(to, Path.Combine("Defaults", "CommentView.ascx")));
            CopyFile(string.Format(from, Path.Combine("Defaults", "PostView.ascx")), string.Format(to, Path.Combine("Defaults", "PostView.ascx")));

            Directory.Delete(Path.Combine(_root, "setup", "upgrade", "backup"), true);
            Utils.Log(string.Format("Upgrade completed by {0}", Security.CurrentUser.Identity.Name));

            return Ok("");
        }
        catch (Exception ex)
        {
            return Ok(ex.Message);
        }
    }

    [HttpPost("Rollback")]
    public ActionResult<string> Rollback()
    {
        try
        {
            foreach (var item in _installed)
            {
                if (item.IsDirectory)
                {
                    var source = new DirectoryInfo(item.To);
                    var target = new DirectoryInfo(item.From);
                    CopyRecursive(source, target);
                }
                else
                {
                    System.IO.File.Copy(item.To, item.From, true);
                }
            }
            return Ok("");
        }
        catch (Exception ex)
        {
            return Ok(ex.Message);
        }
    }

    #region Private Helpers

    private void CopyWebConfig()
    {
        // [PORT-TODO: web.config manipulation is a legacy upgrade concern; review if this is still needed on ASP.NET Core with appsettings.json]
        string webConfig = Path.Combine(_root, "web.config");
        if (!System.IO.File.Exists(webConfig))
            return;

        string content = System.IO.File.ReadAllText(webConfig);

        if (content.Contains("defaultProvider=\"DbBlogProvider"))
        {
            ReplaceDbConfig(content);
        }
        else
        {
            ReplaceXMLConfig(content);
        }
    }

    private void ReplaceLabelsFile()
    {
        string sourceFile = Path.Combine(_root, "setup", "upgrade", "backup", "be", "App_Data", "labels.txt");
        string targetFile = Path.Combine(_root, "App_Data", "labels.txt");

        if (System.IO.File.Exists(sourceFile) && System.IO.File.Exists(targetFile))
        {
            System.IO.File.Delete(targetFile);
            System.IO.File.Copy(sourceFile, targetFile);
        }
    }

    private void ReplaceXMLConfig(string content)
    {
        string targetFile = Path.Combine(_root, "Web.config");
        DeleteFile(targetFile);

        content = UpdateWebConfig(content);

        System.IO.File.WriteAllText(targetFile, content);
    }

    private void ReplaceDbConfig(string content)
    {
        // [PORT-TODO: WebConfigurationManager replaced — retrieve connection strings from IConfiguration instead]
        var oldCon = _configuration.GetConnectionString("BlogEngine") ?? "";
        string sourceFile = Path.Combine(_root, "setup", "upgrade", "backup", "be", "web.config");
        string defCon = "";

        // [PORT-TODO: Provider-based connection string detection needs review for ASP.NET Core configuration model]
        // Simplified: attempt to detect provider from configuration or fallback
        var conPrv = _configuration.GetSection("ConnectionStrings:BlogEngine_ProviderName").Value ?? "System.Data.SqlClient";

        if (conPrv.StartsWith("System.Data.SqlServerCe"))
        {
            sourceFile = Path.Combine(_root, "setup", "upgrade", "backup", "be", "setup", "SQL_CE", "SQL_CE_Web.Config");
            defCon = @"Data Source=|DataDirectory|BlogEngine.sdf;";
        }
        else if (conPrv.StartsWith("MySql.Data.MySqlClient"))
        {
            sourceFile = Path.Combine(_root, "setup", "upgrade", "backup", "be", "setup", "MySQL", "MySQLWeb.Config");
            defCon = @"Server=localhost;Database=blogengine;Uid=beUser;Pwd=password;";
        }
        else if (conPrv.StartsWith("System.Data.SQLite"))
        {
            sourceFile = Path.Combine(_root, "setup", "upgrade", "backup", "be", "setup", "SQLite", "SQLiteWeb.Config");
            defCon = @"Data Source=|DataDirectory|\BlogEngine.s3db;Version=3;BinaryGUID=False;";
        }
        else if (conPrv == "System.Data.SqlClient")
        {
            sourceFile = Path.Combine(_root, "setup", "upgrade", "backup", "be", "setup", "SQLServer", "DbWeb.Config");
            defCon = @"Server=.\SQLEXPRESS;Database=BlogEngine;Trusted_Connection=True;";
        }

        string targetFile = Path.Combine(_root, "Web.config");

        DeleteFile(targetFile);
        CopyFile(sourceFile, targetFile);

        // replace connection string
        string webContent = System.IO.File.ReadAllText(targetFile);
        webContent = webContent.Replace(defCon, oldCon);
        webContent = UpdateWebConfig(webContent);

        System.IO.File.WriteAllText(targetFile, webContent);
    }

    private string UpdateWebConfig(string content)
    {
        var defaultValidationKey = "D9F7287EFDE8DF4CAFF79011D5308643D8F62AE10CDF30DAB640B7399BF6C57B0269D60A23FBCCC736FC2487ED695512BA95044DE4C58DC02C2BA0C4A266454C";
        var defaultDecryptionKey = "BDAAF7E00B69BA47B37EEAC328929A06A6647D4C89FED3A7D5C52B12B23680F4";

        string validationKey = CreateKey(64);
        string decryptionKey = CreateKey(24);

        content = content.Replace(defaultValidationKey, validationKey);
        content = content.Replace(defaultDecryptionKey, decryptionKey);

        // replace old editor path in web.config
        content = content.Replace("~/editors", "~/admin/editors");

        // replace runtime tag in web.config
        var newWebConfig = Path.Combine(_root, "setup", "upgrade", "backup", "be", "Web.Config");
        try
        {
            string newContent = System.IO.File.ReadAllText(newWebConfig);

            var oldRuntimeTag = content.Substring(content.IndexOf("<runtime>"), (content.IndexOf("</runtime>") - content.IndexOf("<runtime>") + 11));
            var newRuntimeTag = newContent.Substring(newContent.IndexOf("<runtime>"), (newContent.IndexOf("</runtime>") - newContent.IndexOf("<runtime>") + 11));

            if (oldRuntimeTag.Length > 0 && newRuntimeTag.Length > 0)
            {
                content = content.Replace(oldRuntimeTag, newRuntimeTag);
            }
        }
        catch (Exception)
        {
            // Ignore if runtime tags are not found
        }
        return content;
    }

    private static string CreateKey(int numBytes)
    {
        byte[] buff = new byte[numBytes];
        RandomNumberGenerator.Fill(buff);
        return BytesToHexString(buff);
    }

    private static string BytesToHexString(byte[] bytes)
    {
        var hexString = new StringBuilder(64);
        for (int counter = 0; counter < bytes.Length; counter++)
        {
            hexString.Append(string.Format("{0:X2}", bytes[counter]));
        }
        return hexString.ToString();
    }

    private void ReplaceDir(string dir)
    {
        try
        {
            DeleteDir(dir);
            CopyDir(dir);
            _tries = 0;
            Utils.Log(string.Format("Updater: replaced directory {0}", dir));
        }
        catch (Exception ex)
        {
            // wait 2 seconds then repeat
            System.Threading.Thread.Sleep(2000);
            _tries++;

            if (_tries == 3)
            {
                _tries = 0;
                throw new ApplicationException(string.Format("Failed to replace directory {0}; error: {1}", dir, ex.Message));
            }

            if (_tries < 4)
            {
                ReplaceDir(dir);
            }
        }
    }

    private void DeleteDir(string dir)
    {
        var fullPath = Path.Combine(_root, dir);
        if (Directory.Exists(fullPath))
        {
            Directory.Delete(fullPath, true);
        }
    }

    private void CopyDir(string dir)
    {
        var source = new DirectoryInfo(Path.Combine(_root, "setup", "upgrade", "backup", "be", dir));
        var target = new DirectoryInfo(Path.Combine(_root, dir));
        CopyRecursive(source, target);
    }

    private void ReplaceFile(string file)
    {
        string sourceFile = Path.Combine(_root, "setup", "upgrade", "backup", "be", file);
        string targetFile = Path.Combine(_root, file);

        try
        {
            DeleteFile(targetFile);
        }
        catch (Exception ex)
        {
            Utils.Log(string.Format("Updater: failed to delete file {0}; error: {1}", file, ex.Message));
        }

        if (!System.IO.File.Exists(targetFile))
        {
            CopyFile(sourceFile, targetFile);
        }
    }

    private static void DeleteFile(string file)
    {
        if (System.IO.File.Exists(file))
            System.IO.File.Delete(file);
    }

    private static void CopyFile(string from, string to)
    {
        var dir = Path.GetDirectoryName(to);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        System.IO.File.Copy(from, to, true);
    }

    private void ReplaceFilesInDir(string dir)
    {
        string sourceDir = Path.Combine(_root, "setup", "upgrade", "backup", "be", dir);
        string[] files = Directory.GetFiles(sourceDir);

        foreach (string sourceFile in files)
        {
            string fileName = Path.GetFileName(sourceFile);
            ReplaceFile(Path.Combine(dir, fileName));
        }
    }

    private void CompressFolder(string path, ZipOutputStream zipStream, int folderOffset)
    {
        if (IgnoredDirectory(path))
            return;

        string[] files = Directory.GetFiles(path);

        foreach (string filename in files)
        {
            FileInfo fi = new FileInfo(filename);
            string entryName = filename.Substring(folderOffset);
            entryName = ZipEntry.CleanName(entryName);
            ZipEntry newEntry = new ZipEntry(entryName);
            newEntry.DateTime = fi.LastWriteTime;
            newEntry.Size = fi.Length;
            zipStream.PutNextEntry(newEntry);

            byte[] buffer = new byte[4096];
            using FileStream streamReader = System.IO.File.OpenRead(filename);
            StreamUtils.Copy(streamReader, zipStream, buffer);
            zipStream.CloseEntry();
        }
        string[] folders = Directory.GetDirectories(path);
        foreach (string folder in folders)
        {
            CompressFolder(folder, zipStream, folderOffset);
        }
    }

    private static void CopyRecursive(DirectoryInfo source, DirectoryInfo target)
    {
        if (!Directory.Exists(target.FullName))
            Directory.CreateDirectory(target.FullName);

        foreach (var dir in source.GetDirectories())
        {
            var dirPath = Path.Combine(target.FullName, dir.Name);
            CopyRecursive(dir, Directory.CreateDirectory(dirPath));
        }

        foreach (var file in source.GetFiles())
        {
            var filePath = Path.Combine(target.FullName, file.Name);
            file.CopyTo(filePath, true);
        }
    }

    private bool IgnoredDirectory(string item)
    {
        return _ignoreDirs.Contains(item);
    }

    private void FixSH()
    {
        var themesPath = Path.Combine(_root, "Custom", "Themes");

        if (!Directory.Exists(themesPath))
            return;

        var themes = new DirectoryInfo(themesPath);

        foreach (var dir in themes.GetDirectories())
        {
            if (dir.Name != "RazorHost")
            {
                foreach (var file in dir.GetFiles())
                {
                    if (file.Name.Contains(".cs") ||
                        file.Name.Contains(".ascx") ||
                        file.Name.Contains(".cshtml") ||
                        file.Name.Contains(".master"))
                    {
                        ReplaceInFile(file.FullName, "editors/tiny_mce_3_5_8/plugins", "Scripts");
                    }
                }
            }
        }
    }

    private static void ReplaceInFile(string filePath, string searchText, string replaceText)
    {
        string content = System.IO.File.ReadAllText(filePath);
        int originalLength = content.Length;

        content = Regex.Replace(content, searchText, replaceText);

        if (originalLength > 0 && originalLength != content.Length)
        {
            Utils.Log(string.Format("Updater: replacing in {0} from {1} to {2}", filePath, searchText, replaceText));
        }

        System.IO.File.WriteAllText(filePath, content);
    }

    #endregion
}

public class InstalledLog
{
    public InstalledLog() { }
    public Operation Action { get; set; }
    public bool IsDirectory { get; set; }
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
}

public enum Operation
{
    Copy,
    Delete
}
