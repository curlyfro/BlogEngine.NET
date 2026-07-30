using App_Code;
using System;
using System.IO;
using System.Net;
using System.Security.Principal;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
public class ToolsController : ControllerBase
{
    private static object _SyncRoot = new object ();

    [HttpGet("{id}")]
    public IActionResult Get(string id)
    {
        if (id == "check1")
        {
            var result = string.Format("ASP.NET application Identity is: {0}", WindowsIdentity.GetCurrent().Name);
            return Ok(result);
        }
        else if (id == "trust")
        {
            // [PORT-TODO: AspNetHostingPermissionLevel and AspNetHostingPermission are not available in ASP.NET Core; trust levels do not apply]
            var data = new
            {
                success = true,
                msg = "Trust level check is not applicable in ASP.NET Core"
            };
            return Ok(data);
        }
        else
        {
            string fileName = GetFileName(id);
            var processed = Process(fileName);
            if (string.IsNullOrEmpty(processed))
            {
                var data = new
                {
                    success = true,
                    msg = "Can create and delete file " + fileName
                };
                return Ok(data);
            }
            else
            {
                var data = new
                {
                    success = false,
                    msg = "Error creating file " + fileName
                };
                return Ok(data);
            }
        }
    }

#region Private methods
    private string Process(string file)
    {
        string processed = WriteToFile(file);
        if (!string.IsNullOrEmpty(processed))
            return processed;
        return DeleteFile(file);
    }

    private string WriteToFile(string file)
    {
        lock (_SyncRoot)
        {
            try
            {
                using (FileStream fs = new FileStream(file, FileMode.Create))
                {
                    using (StreamWriter sw = new StreamWriter(fs))
                    {
                        sw.WriteLine(@"*-*-*");
                        sw.Close();
                        fs.Close();
                        return "";
                    }
                }
            }
            catch (Exception e)
            {
                return e.Message;
            }
        }
    }

    private string DeleteFile(string file)
    {
        try
        {
            System.IO.File.Delete(file);
            return "";
        }
        catch (Exception e)
        {
            return e.Message;
        }
    }

    // [PORT-TODO: HostingEnvironment.MapPath is not available in ASP.NET Core; replace with IWebHostEnvironment.ContentRootPath or similar]
    private static string GetFileName(string dir)
    {
        if (dir == "root")
            return Path.Combine(Directory.GetCurrentDirectory(), "tmp.txt");
        if (dir == "data")
            return Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "tmp.txt");
        return Path.Combine(Directory.GetCurrentDirectory(), dir, "tmp.txt");
    }
#endregion
}
