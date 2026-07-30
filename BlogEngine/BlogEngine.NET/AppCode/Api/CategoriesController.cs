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
public class CategoriesController : ControllerBase
{
    readonly ICategoryRepository repository;
    public CategoriesController(ICategoryRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public IEnumerable<CategoryItem> Get(int take = 10, int skip = 0, string filter = "", string order = "")
    {
        return repository.Find(take, skip, filter, order);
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
    public IActionResult Post([FromBody] CategoryItem item)
    {
        var result = repository.Add(item);
        if (result == null)
            return NotFound();
        return StatusCode((int)HttpStatusCode.Created, result);
    }

    [HttpPut]
    public IActionResult Update([FromBody] CategoryItem item)
    {
        repository.Update(item);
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
    public IActionResult ProcessChecked(string id, [FromBody] List<CategoryItem> items)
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
