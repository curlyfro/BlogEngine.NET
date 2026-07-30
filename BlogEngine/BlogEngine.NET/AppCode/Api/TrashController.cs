using BlogEngine.Core.Data.Contracts;
using BlogEngine.Core.Data.Models;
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
public class TrashController : ControllerBase
{
    readonly ITrashRepository repository;
    public TrashController(ITrashRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public TrashVM Get(int type = 1, int take = 10, int skip = 0, string filter = "1==1", string order = "DateCreated descending")
    {
        return repository.GetTrash((TrashType)type, take, skip, filter, order);
    }

    [HttpPut("purge")]
    public IActionResult Purge([FromBody] TrashItem item)
    {
        repository.Purge(item.ObjectType, item.Id);
        return Ok();
    }

    [HttpPut("purgeAll")]
    public IActionResult PurgeAll()
    {
        repository.PurgeAll();
        return Ok();
    }

    [HttpPut("restore")]
    public IActionResult Restore([FromBody] TrashItem item)
    {
        repository.Restore(item.ObjectType, item.Id);
        return Ok();
    }
}
