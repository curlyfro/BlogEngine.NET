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
public class CommentFilterController : ControllerBase
{
    readonly ICommentFilterRepository repository;
    public CommentFilterController(ICommentFilterRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public IEnumerable<CommentFilterItem> Get(int take = 10, int skip = 0, string filter = "", string order = "Filter")
    {
        return repository.Find(take, skip, filter, order);
    }

    [HttpPost]
    public IActionResult Post([FromBody] CommentFilterItem item)
    {
        var result = repository.Add(item);
        if (result == null)
            return NotFound();
        return StatusCode((int)HttpStatusCode.Created, result);
    }

    [HttpPut("deleteAll")]
    public IActionResult DeleteAll()
    {
        repository.RemoveAll();
        return Ok();
    }

    [HttpPut("processChecked/{id}")]
    public IActionResult ProcessChecked(string id, [FromBody] List<BlogEngine.Core.Data.Models.Blog> items)
    {
        if (items == null || items.Count == 0)
            return StatusCode((int)HttpStatusCode.ExpectationFailed);
        var action = id;
        if (action.ToLower() == "delete")
        {
            foreach (var item in items)
            {
                if (item.IsChecked)
                {
                    repository.Remove(item.Id);
                }
            }
        }

        return Ok();
    }
}
