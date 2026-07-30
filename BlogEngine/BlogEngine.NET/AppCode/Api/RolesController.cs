using BlogEngine.Core;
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
public class RolesController : ControllerBase
{
    readonly IRolesRepository repository;
    public RolesController(IRolesRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public IEnumerable<RoleItem> Get(int take = 10, int skip = 0, string filter = "", string order = "")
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
    public IActionResult Post([FromBody] RoleItem role)
    {
        var result = repository.Add(role);
        if (result == null)
            return NotFound();
        return StatusCode((int)HttpStatusCode.Created, result);
    }

    [HttpPut]
    public IActionResult Put([FromBody] List<RoleItem> items)
    {
        if (items == null || items.Count == 0)
            return NotFound();
        foreach (var item in items)
        {
            repository.Remove(item.RoleName);
        }

        return Ok();
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(string id)
    {
        repository.Remove(id);
        return Ok();
    }

    [HttpPut("processChecked/{id}")]
    public IActionResult ProcessChecked(string id, [FromBody] List<RoleItem> items)
    {
        if (items == null || items.Count == 0)
            return NotFound();
        var action = id;
        if (action.ToLower() == "delete")
        {
            foreach (var item in items)
            {
                if (item.IsChecked)
                {
                    repository.Remove(item.RoleName);
                }
            }
        }

        return Ok();
    }

    [HttpGet("rights/{id}")]
    public IActionResult GetRights(string id)
    {
        var result = repository.GetRoleRights(id);
        return Ok(result);
    }

    [HttpGet("userRoles/{id}")]
    public IActionResult GetUserRoles(string id)
    {
        var result = repository.GetUserRoles(id);
        return Ok(result);
    }

    [HttpPut("saveRights/{id}")]
    public IActionResult SaveRights(string id, [FromBody] List<Group> rights)
    {
        repository.SaveRights(rights, id);
        return Ok();
    }
}
