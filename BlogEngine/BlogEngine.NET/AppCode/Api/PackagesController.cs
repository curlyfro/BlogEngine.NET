using BlogEngine.Core.Data.Contracts;
using BlogEngine.Core.Data.Models;
using BlogEngine.Core.Packaging;
using System.Collections.Generic;
using System;
using System.Net;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
public class PackagesController : ControllerBase
{
    readonly IPackageRepository repository;
    public PackagesController(IPackageRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public IEnumerable<Package> Get(int take = 10, int skip = 0, string filter = "", string order = "")
    {
        return repository.Find(take, skip, filter, order);
    }

    [HttpGet("{id}")]
    public IActionResult Get(string id)
    {
        var result = repository.FindById(id);
        if (result == null)
            return NotFound();
        return Ok(result);
    }

    [HttpPut("processChecked/{id}")]
    public IActionResult ProcessChecked(string id, [FromBody] List<Package> items)
    {
        if (items == null || items.Count == 0)
            return StatusCode((int)HttpStatusCode.ExpectationFailed);
        var action = id;
        try
        {
            if (action == "install")
            {
                foreach (var item in items)
                {
                    if (!repository.Install(item.Id))
                        return StatusCode((int)HttpStatusCode.InternalServerError);
                }
            }

            if (action == "uninstall")
            {
                foreach (var item in items)
                {
                    if (!repository.Uninstall(item.Id))
                        return StatusCode((int)HttpStatusCode.InternalServerError);
                }
            }

            if (action == "enable")
            {
                foreach (var item in items)
                {
                    item.Enabled = true;
                    repository.Update(item);
                }
            }

            if (action == "disable")
            {
                foreach (var item in items)
                {
                    item.Enabled = false;
                    repository.Update(item);
                }
            }

            return Ok();
        }
        catch (System.Exception ex)
        {
            BlogEngine.Core.Utils.Log("Error processing package", ex);
            return StatusCode((int)HttpStatusCode.InternalServerError);
        }
    }

    [HttpPut("update")]
    public IActionResult Update([FromBody] Package item)
    {
        try
        {
            repository.Update(item);
            return Ok(true);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
        catch (Exception ex)
        {
            BlogEngine.Core.Utils.Log("Error updating package", ex);
            return StatusCode((int)HttpStatusCode.InternalServerError);
        }
    }

    [HttpPut("install/{id}")]
    public IActionResult Install(string id)
    {
        if (string.IsNullOrEmpty(id))
            return StatusCode((int)HttpStatusCode.ExpectationFailed);
        repository.Install(id);
        return Ok();
    }

    [HttpPut("uninstall/{id}")]
    public IActionResult Uninstall(string id)
    {
        if (string.IsNullOrEmpty(id))
            return StatusCode((int)HttpStatusCode.ExpectationFailed);
        repository.Uninstall(id);
        return Ok();
    }

    [HttpPut("rate/{id}")]
    public IActionResult Rate(string id, [FromBody] Review review)
    {
        if (review == null)
            return StatusCode((int)HttpStatusCode.ExpectationFailed, "Review can not be null");
        if (review.Body.Length > 450)
            review.Body = review.Body.Substring(0, 450);
        var result = Gallery.RatePackage(id, review);
        return Ok(result);
    }

    [HttpPut("refresh")]
    public IActionResult Refresh()
    {
        try
        {
            BlogEngine.Core.Blog.CurrentInstance.Cache.Remove(Constants.CacheKey);
            return Ok(true);
        }
        catch (Exception ex)
        {
            BlogEngine.Core.Utils.Log("Error refreshing gallery cache", ex);
            return StatusCode((int)HttpStatusCode.InternalServerError);
        }
    }

    [HttpPut("setTheme/{id}")]
    public IActionResult SetTheme(string id)
    {
        if (!string.IsNullOrEmpty(id))
        {
            var bs = BlogEngine.Core.BlogSettings.Instance;
            bs.Theme = id;
            bs.Save();
        }

        return Ok();
    }
}
