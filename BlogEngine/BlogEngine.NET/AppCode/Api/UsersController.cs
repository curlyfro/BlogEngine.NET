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
public class UsersController : ControllerBase
{
    readonly IUsersRepository repository;
    public UsersController(IUsersRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public IEnumerable<BlogUser> Get(int take = 10, int skip = 0, string filter = "1 == 1", string order = "UserName")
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

    [HttpPost]
    public IActionResult Post([FromBody] BlogUser item)
    {
        var result = repository.Add(item);
        if (result == null)
            return StatusCode((int)HttpStatusCode.NotModified);
        return StatusCode((int)HttpStatusCode.Created, result);
    }

    [HttpPut]
    public IActionResult Update([FromBody] BlogUser item)
    {
        repository.Update(item);
        return Ok();
    }

    [HttpPut("saveProfile")]
    public IActionResult SaveProfile([FromBody] BlogUser item)
    {
        repository.SaveProfile(item);
        return Ok();
    }

    [HttpPut("processChecked/{id}")]
    public IActionResult ProcessChecked(string id, [FromBody] List<BlogUser> items)
    {
        if (items == null || items.Count == 0)
            return StatusCode((int)HttpStatusCode.ExpectationFailed);
        var action = id.ToLowerInvariant();
        if (action == "delete")
        {
            foreach (var item in items)
            {
                if (item.IsChecked)
                {
                    repository.Remove(item.UserName);
                }
            }
        }

        return Ok();
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(string id)
    {
        repository.Remove(id);
        return Ok();
    }
}
