using BlogEngine.Core.Data.Models;
using BlogEngine.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Hosting;
using System.Web.Http.Routing;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;

namespace BlogEngine.Tests.WebApi
{
[TestClass]
public class PostControllerTests : ControllerBase
    {
        private PostsController _ctrl;

        [TestInitialize]
        public void Init()
        {
            _ctrl = new PostsController(new FakePostRepository());

            var config = new HttpConfiguration();
            var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/be/api");
            var route = config.Routes.MapHttpRoute("DefaultApi", "api/{controller}/{id}");
            var routeData = new HttpRouteData(route, new HttpRouteValueDictionary { { "controller", "posts" } });

            // Use reflection to set the request property as it's not directly accessible in .NET Core
            PropertyInfo requestProperty = typeof(PostsController).GetProperty("Request", BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
            if (requestProperty != null)
            {
                requestProperty.SetValue(_ctrl, request);

                // Set properties on the request
                request.Properties[HttpPropertyKeys.HttpConfigurationKey] = config;
            }
        }

        [TestMethod]
        public void PostControllerGet()
        {
            var results = _ctrl.Get(0, 0);
            Assert.IsTrue(results.Any());
        }

        [TestMethod]
        public void PostControllerGetById()
        {
            var item = _ctrl.Get("96d5b379-7e1d-4dac-a6ba-1e50db561b04");
            Assert.IsNotNull(item);
        }

        [TestMethod]
        public void PostControllerPost()
        {
            var result = _ctrl.Post(new PostDetail { Id = Guid.NewGuid() });
            Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);

            var json = result.Content.ReadAsStringAsync().Result;
            var item = JsonConvert.DeserializeObject<PostDetail>(json);

            Assert.IsNotNull(item);
            Assert.IsTrue(item.Id != Guid.Empty && item.Id != null);
        }

        [TestMethod]
        public void PostControllerUpdate()
        {
            var result = _ctrl.Update(new PostDetail()
            {
                Id = Guid.NewGuid()
            });
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }

        [TestMethod]
        public void PostControllerDelete()
        {
            var result = _ctrl.Delete("96d5b379-7e1d-4dac-a6ba-1e50db561b04");
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }

        [TestMethod]
        public void PostControllerProcessChecked()
        {
            var config = new HttpConfiguration();
            var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/be/api");
            var route = config.Routes.MapHttpRoute("DefaultApi", "api/{controller}/{id}");
            var routeData = new HttpRouteData(route, new HttpRouteValueDictionary { { "id", "delete" } });

            // Use reflection to set the request property as it's not directly accessible in .NET Core
            PropertyInfo requestProperty = typeof(PostsController).GetProperty("Request", BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
            if (requestProperty != null)
            {
                requestProperty.SetValue(_ctrl, request);

                // Set properties on the request
                request.Properties[HttpPropertyKeys.HttpConfigurationKey] = config;
            }

            var items = new List<PostDetail>();
            items.Add(new PostDetail()
            {
                IsChecked = true,
                Id = Guid.NewGuid()
            });

            var result = _ctrl.ProcessChecked(items);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }
    }
}
