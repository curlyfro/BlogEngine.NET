using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
public class SetupController : ControllerBase
{
    [HttpGet]
    public string Get(string version)
    {
        var updater = new BlogEngine.Core.Data.Services.Updater();
        return updater.Check(version);
    }
}
