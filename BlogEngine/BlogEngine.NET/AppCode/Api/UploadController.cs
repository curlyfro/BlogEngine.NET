using App_Code;
using BlogEngine.Core;
using BlogEngine.Core.API.BlogML;
using BlogEngine.Core.Providers;
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Http;

[ApiController]
[Route("[controller]")]
public class UploadController : ControllerBase
{
    [HttpPost]
    public IActionResult Post(string action, string dirPath = "")
    {
        WebUtils.CheckRightsForAdminPostPages(false);
        // [PORT-TODO: HttpContext.Current.Request.Files is not available in ASP.NET Core; use IFormFile parameter or Request.Form.Files instead]
        var file = HttpContext.Request.Form.Files.Count > 0 ? HttpContext.Request.Form.Files[0] : null;
        action = action.ToLowerInvariant();
        if (file != null && file.Length > 0)
        {
            var dirName = string.Format("/{0}/{1}", DateTime.Now.ToString("yyyy"), DateTime.Now.ToString("MM"));
            var fileName = new FileInfo(file.FileName).Name; // to work in IE and others
            // iOS sends all images as "image.jpg" or "image.png"
            fileName = fileName.Replace("image.jpg", DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".jpg");
            fileName = fileName.Replace("image.png", DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".png");
            var root = Blog.CurrentInstance.StorageLocation + Utils.FilesFolder;
            dirPath = dirPath.SanitizePath(root);
            if (!string.IsNullOrEmpty(dirPath))
                dirName = dirPath;
            if (action == "filemgr" || action == "file")
            {
                string[] ImageExtensnios =
                {
                    ".jpg",
                    ".png",
                    ".jpeg",
                    ".tiff",
                    ".gif",
                    ".bmp"
                };
                if (ImageExtensnios.Any(x => fileName.ToLower().Contains(x.ToLower())))
                    action = "image";
                else
                    action = "file";
            }

            var dir = new BlogEngine.Core.FileSystem.Directory();
            var retUrl = "";
            if (action == "import")
            {
                if (Security.IsAdministrator)
                {
                    return ImportBlogML();
                }
            }

            if (action == "profile")
            {
                if (Security.IsAuthorizedTo(Rights.EditOwnUser))
                {
                    // upload profile image
                    dir = BlogService.GetDirectory("/avatars");
                    var dot = fileName.LastIndexOf(".");
                    var ext = dot > 0 ? fileName.Substring(dot) : "";
                    if (User.Identity.Name.Contains("/") || User.Identity.Name.Contains(@"\"))
                        throw new ApplicationException("Invalid character detected in UserName");
                    var profileFileName = User.Identity.Name + ext;
                    // [PORT-TODO: Server.MapPath is not available in ASP.NET Core; use IWebHostEnvironment.ContentRootPath or similar]
                    var imgPath = Path.Combine(dir.FullPath, profileFileName);
                    var image = Image.FromStream(file.OpenReadStream());
                    Image thumb = image.GetThumbnailImage(80, 80, () => false, IntPtr.Zero);
                    thumb.Save(imgPath);
                    return StatusCode((int)HttpStatusCode.Created, profileFileName);
                }
            }

            if (action == "image")
            {
                if (Security.IsAuthorizedTo(Rights.EditOwnPosts))
                {
                    dir = BlogService.GetDirectory(dirName);
                    var uploaded = BlogService.UploadFile(file.OpenReadStream(), fileName, dir, true);
                    return StatusCode((int)HttpStatusCode.Created, uploaded.AsImage.ImageUrl);
                }
            }

            if (action == "file")
            {
                if (Security.IsAuthorizedTo(Rights.EditOwnPosts))
                {
                    dir = BlogService.GetDirectory(dirName);
                    var uploaded = BlogService.UploadFile(file.OpenReadStream(), fileName, dir, true);
                    retUrl = uploaded.FileDownloadPath + "|" + fileName + " (" + BytesToString(uploaded.FileSize) + ")";
                    return StatusCode((int)HttpStatusCode.Created, retUrl);
                }
            }

            if (action == "video")
            {
                if (Security.IsAuthorizedTo(Rights.EditOwnPosts))
                {
                    // default media folder
                    var mediaFolder = "Custom/Media";
                    // get the mediaplayer extension and use it's folder
                    var mediaPlayerExtension = BlogEngine.Core.Web.Extensions.ExtensionManager.GetExtension("MediaElementPlayer");
                    mediaFolder = mediaPlayerExtension.Settings[0].GetSingleValue("folder");
                    var folder = Utils.ApplicationRelativeWebRoot + mediaFolder + "/";
                    UploadVideo(folder, file, fileName);
                    return StatusCode((int)HttpStatusCode.Created, fileName);
                }
            }
        }

        return BadRequest();
    }

#region Private methods
    IActionResult ImportBlogML()
    {
        var file = HttpContext.Request.Form.Files.Count > 0 ? HttpContext.Request.Form.Files[0] : null;
        if (file != null && file.Length > 0)
        {
            var reader = new BlogReader();
            var rdr = new StreamReader(file.OpenReadStream());
            reader.XmlData = rdr.ReadToEnd();
            if (reader.Import())
            {
                return Ok();
            }
        }

        return StatusCode((int)HttpStatusCode.InternalServerError);
    }

    static String BytesToString(long byteCount)
    {
        string[] suf =
        {
            "B",
            "KB",
            "MB",
            "GB",
            "TB",
            "PB",
            "EB"
        };
        if (byteCount == 0)
            return "0" + suf[0];
        long bytes = Math.Abs(byteCount);
        int place = Convert.ToInt32(Math.Floor(Math.Log(bytes, 1024)));
        double num = Math.Round(bytes / Math.Pow(1024, place), 1);
        return (Math.Sign(byteCount) * num).ToString() + suf[place];
    }

    // [PORT-TODO: Server.MapPath is not available in ASP.NET Core; use IWebHostEnvironment.ContentRootPath or similar]
    private void UploadVideo(string virtualFolder, IFormFile file, string fileName)
    {
        var folder = Path.Combine(Directory.GetCurrentDirectory(), virtualFolder.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString()));
        if (!System.IO.Directory.Exists(folder))
        {
            System.IO.Directory.CreateDirectory(folder);
        }

        using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
        {
            file.CopyTo(stream);
        }
    }
#endregion
}
