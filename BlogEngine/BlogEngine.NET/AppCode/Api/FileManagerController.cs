using BlogEngine.Core;
using BlogEngine.Core.Data.Contracts;
using BlogEngine.Core.FileSystem;
using BlogEngine.Core.Providers;
using System;
using System.Collections.Generic;
using System.Net;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
public class FileManagerController : ControllerBase
{
    readonly IFileManagerRepository repository;
    public FileManagerController(IFileManagerRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public IEnumerable<FileInstance> Get(int take = 10, int skip = 0, string path = "", string order = "")
    {
        return repository.Find(take, skip, path, order);
    }

    [HttpPut("processChecked/{id}")]
    public IActionResult ProcessChecked(string id, [FromBody] List<FileInstance> items)
    {
        if (!Security.IsAdministrator)
        {
            throw new UnauthorizedAccessException();
        }

        if (items == null || items.Count == 0)
            return StatusCode((int)HttpStatusCode.ExpectationFailed);
        var action = id.ToLowerInvariant();
        if (action == "delete")
        {
            foreach (var item in items)
            {
                if (item.IsChecked)
                {
                    if (item.FileType == FileType.File || item.FileType == FileType.Image)
                        BlogService.DeleteFile(Extensions.SanitizePath(item.FullPath));
                    if (item.FileType == FileType.Directory)
                        BlogService.DeleteDirectory(Extensions.SanitizePath(item.FullPath));
                }
            }
        }

        return Ok();
    }

    [HttpPut("addFolder")]
    public IActionResult AddFolder([FromBody] FileInstance folder)
    {
        if (!Security.IsAdministrator)
        {
            throw new UnauthorizedAccessException();
        }

        BlogService.CreateDirectory(Extensions.SanitizePath(folder.FullPath) + "/" + Extensions.SanitizePath(folder.Name));
        return Ok();
    }
}
