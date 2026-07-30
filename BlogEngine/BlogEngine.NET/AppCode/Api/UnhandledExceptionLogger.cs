using System;
using BlogEngine.Core;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BlogEngine.NET.AppCode.Api
{
    public class UnhandledExceptionLogger : ExceptionFilterAttribute
    {
        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is UnauthorizedAccessException) { return; }

            var request = context.HttpContext.Request;
            Utils.Log("{0} {1}{2}: {3}", request.Method, request.Path, request.QueryString, context.Exception.Message);
        }
    }
}
