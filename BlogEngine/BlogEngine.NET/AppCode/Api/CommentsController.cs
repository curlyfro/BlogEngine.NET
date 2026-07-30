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
public class CommentsController : ControllerBase
{
    readonly ICommentsRepository repository;
    public CommentsController(ICommentsRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public CommentsVM Get()
    {
        return repository.Get();
    }

    [HttpGet("{id}")]
    public IActionResult Get(string id)
    {
        var result = repository.FindById(new Guid(id));
        if (result == null)
            return NotFound();
        return Ok(result);
    }

    [HttpPost]
    public IActionResult Post([FromBody] CommentDetail item)
    {
        var result = repository.Add(item);
        if (result == null)
            return StatusCode((int)HttpStatusCode.NotModified);
        return StatusCode((int)HttpStatusCode.Created, result);
    }

    [HttpPut]
    public IActionResult Put([FromBody] CommentItem item)
    {
        repository.Update(item, "update");
        return Ok();
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(string id)
    {
        Guid gId;
        if (Guid.TryParse(id, out gId))
            repository.Remove(gId);
        return Ok();
    }

    [HttpPut("processChecked/{id}")]
    public IActionResult ProcessChecked(string id, [FromBody] List<CommentItem> items)
    {
        if (items == null || items.Count == 0)
            return StatusCode((int)HttpStatusCode.ExpectationFailed);
        var action = id.ToLowerInvariant();
        foreach (var item in items)
        {
            if (item.IsChecked)
            {
                if (action == "delete")
                {
                    repository.Remove(item.Id);
                }
                else
                {
                    repository.Update(item, action);
                }
            }
        }

        return Ok();
    }

    [HttpPut("deleteAll/{id}")]
    public IActionResult DeleteAll(string id, [FromBody] CommentItem item)
    {
        var action = id;
        if (action.ToLower() == "pending" || action.ToLower() == "spam")
        {
            repository.DeleteAll(action);
        }

        return Ok();
    }
}
