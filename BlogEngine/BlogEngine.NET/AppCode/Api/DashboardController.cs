using BlogEngine.Core.Data.Contracts;
using BlogEngine.Core.Data.ViewModels;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
public class DashboardController : ControllerBase
{
    readonly IDashboardRepository repository;
    public DashboardController(IDashboardRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public DashboardVM Get()
    {
        return repository.Get();
    }
}
