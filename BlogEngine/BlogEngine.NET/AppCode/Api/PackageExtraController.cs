using BlogEngine.Core.Packaging;
using System;
using System.Collections.Generic;
using System.Net;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

namespace BlogEngine.NET.AppCode.Api
{
    [ApiController]
    [Route("[controller]")]
    public class PackageExtraController : ControllerBase
    {
        [HttpGet]
        public IEnumerable<PackageExtra> Get()
        {
            return Gallery.GetPackageExtras();
        }

        [HttpGet("{id}")]
        public IActionResult Get(string id)
        {
            if (string.IsNullOrEmpty(id))
                return StatusCode((int)HttpStatusCode.ExpectationFailed);
            var result = Gallery.GetPackageExtra(id);
            if (result != null)
                return Ok(result);
            return Ok();
        }
    }
}
