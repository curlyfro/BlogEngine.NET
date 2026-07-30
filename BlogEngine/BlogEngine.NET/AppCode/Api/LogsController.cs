using BlogEngine.Core;
using BlogEngine.Core.Data.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
public class LogsController : ControllerBase
{
    [HttpGet("{id}")]
    public IEnumerable<SelectOption> GetLog(string id)
    {
        if (!Security.IsAuthorizedTo(BlogEngine.Core.Rights.AccessAdminPages))
            throw new System.UnauthorizedAccessException();
        var action = id;
        switch (action)
        {
            case "file":
                return GetLogFile();
            default:
                break;
        }

        return new List<SelectOption>();
    }

    [HttpPut]
    public IActionResult PurgeLog()
    {
        if (!Security.IsAuthorizedTo(BlogEngine.Core.Rights.AccessAdminPages))
            throw new System.UnauthorizedAccessException();
        // [PORT-TODO: HostingEnvironment.MapPath is not available in ASP.NET Core; replace with IWebHostEnvironment.ContentRootPath or similar]
        string fileLocation = Path.Combine(BlogConfig.StorageLocation, "logger.txt");
        try
        {
            System.IO.File.Delete(fileLocation);
            return Ok();
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
        catch (Exception ex)
        {
            Utils.Log("Error purging log file", ex);
            return StatusCode((int)HttpStatusCode.InternalServerError);
        }
    }

    IEnumerable<SelectOption> GetLogFile()
    {
        // [PORT-TODO: HostingEnvironment.MapPath is not available in ASP.NET Core; replace with IWebHostEnvironment.ContentRootPath or similar]
        string fileLocation = Path.Combine(BlogConfig.StorageLocation, "logger.txt");
        var items = new List<SelectOption>();
        if (System.IO.File.Exists(fileLocation))
        {
            using (var sw = new StreamReader(fileLocation))
            {
                string line;
                string logItem = "";
                int count = 1;
                while ((line = sw.ReadLine()) != null)
                {
                    if (line.Contains("*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*"))
                    {
                        // new log item
                        if (!string.IsNullOrEmpty(logItem))
                        {
                            var item = new SelectOption();
                            item.OptionName = "Line" + count.ToString();
                            item.OptionValue = logItem;
                            items.Add(item);
                            logItem = "";
                            count++;
                        }
                    }
                    else
                    {
                        // append line to log item
                        logItem = logItem + line + "<br/>";
                    }
                }

                sw.Close();
                return items;
            }
        }
        else
        {
            return new List<SelectOption>();
        }
    }
}
