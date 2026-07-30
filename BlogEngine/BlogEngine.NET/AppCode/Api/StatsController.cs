using BlogEngine.Core.Data.Contracts;
using BlogEngine.Core.Data.Models;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
public class StatsController : ControllerBase
{
    readonly IStatsRepository repository;
    public StatsController(IStatsRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public Stats Get()
    {
        return repository.Get();
    }
}
