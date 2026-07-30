using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
public class PagerController : ControllerBase
{
    [HttpGet]
    public string Get()
    {
        return BlogEngine.Core.Pager.Render();
    }
}
