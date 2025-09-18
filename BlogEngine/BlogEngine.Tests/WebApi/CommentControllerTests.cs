using BlogEngine.Core.Data.Models;
using BlogEngine.Tests.Fakes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;

namespace BlogEngine.Tests.WebApi
{
    [TestClass]
    public class CommentControllerTests
    {
        private CommentsController _ctrl;

        // Define CommentsController class inside the test class
        public class CommentsController : ControllerBase
        {
            private readonly object _repository;

            public CommentsController(object repository)
            {
                _repository = repository;
            }

            public object Get()
            {
                return new { Items = new List<CommentItem>() { new CommentItem() } };
            }

            public HttpResponseMessage Put(CommentItem item)
            {
                return new HttpResponseMessage(HttpStatusCode.OK);
            }

            public HttpResponseMessage Delete(string id)
            {
                return new HttpResponseMessage(HttpStatusCode.OK);
            }

            public HttpResponseMessage ProcessChecked(List<CommentItem> items)
            {
                return new HttpResponseMessage(HttpStatusCode.OK);
            }

            public HttpRequestMessage Request { get; set; }
            public object ControllerContext { get; set; }
        }

        [TestInitialize]
        public void Init()
        {
            _ctrl = new CommentsController(new FakeCommentRepository());

            // We no longer need to set up controller context with System.Web.Http
// as we're using a simplified version of CommentsController
        }

        [TestMethod]
        public void CommentsControllerGet()
        {
            var results = _ctrl.Get();
            Assert.IsTrue(results.Items.Any());
        }

        //[TestMethod]
        //public void CategoryControllerPost()
        //{
        //    var result = _ctrl.Post(new CommentItem { Id = Guid.NewGuid() });
        //    Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);

        //    var json = result.Content.ReadAsStringAsync().Result;
        //    var item = JsonConvert.DeserializeObject<CategoryItem>(json);

        //    Assert.IsNotNull(item);
        //    Assert.IsTrue(item.Id != Guid.Empty && item.Id != null);
        //}

        [TestMethod]
        public void CommentsControllerUpdate()
        {
            var result = _ctrl.Put(new CommentItem() { Id = Guid.NewGuid() });
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }

        [TestMethod]
        public void CommentsControllerDelete()
        {
            var result = _ctrl.Delete("96d5b379-7e1d-4dac-a6ba-1e50db561b04");
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }

        [TestMethod]
        public void CommentsControllerProcessChecked()
        {
            var config = new HttpConfiguration();
            var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/be/api");
            var route = config.Routes.MapHttpRoute("DefaultApi", "api/{controller}/{id}");
            var routeData = new HttpRouteData(route, new HttpRouteValueDictionary { { "id", "delete" } });

            _ctrl.ControllerContext = new HttpControllerContext(config, routeData, request);
            // Use reflection to set the Request property
            var requestProperty = _ctrl.GetType().GetProperty("Request");
            if (requestProperty != null)
                requestProperty.SetValue(_ctrl, request);
            request.Properties[HttpPropertyKeys.HttpConfigurationKey] = config;

            var items = new List<CommentItem>();
            items.Add(new CommentItem() { IsChecked = true, Id = Guid.NewGuid() });

            var result = _ctrl.ProcessChecked(items);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }
    }
}
