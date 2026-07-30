using BlogEngine.Core.Data.Contracts;
using BlogEngine.Core.Data.Models;
using BlogEngine.Core.Data.ViewModels;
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
public class WidgetsController : ControllerBase
{
    readonly IWidgetsRepository repository;
    public WidgetsController(IWidgetsRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public WidgetsVM Get()
    {
        return new WidgetsVM();
    }

    [HttpPut]
    public IActionResult Update([FromBody] List<WidgetZone> items)
    {
        if (repository.Update(items))
        {
            return Ok();
        }
        else
        {
            return StatusCode((int)HttpStatusCode.InternalServerError);
        }
    }
}
