using BlogEngine.Core.Data.Models;
using BlogEngine.Tests.Fakes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace BlogEngine.Tests.WebApi
{
    [TestClass]
    public class PageControllerTests
    {
        private PagesController _ctrl;

        [TestInitialize]
        public void Init()
        {
            _ctrl = new PagesController(new FakePageRepository());
        }

        [TestMethod]
        public void PageControllerGet()
        {
            var results = _ctrl.Get(0, 0);
            Assert.IsTrue(results.Any());
        }

        [TestMethod]
        public void PageControllerGetById()
        {
            var result = _ctrl.Get("96d5b379-7e1d-4dac-a6ba-1e50db561b04");
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(OkObjectResult));
            var okResult = (OkObjectResult)result;
            Assert.IsNotNull(okResult.Value);
        }

        [TestMethod]
        public void PageControllerPost()
        {
            var result = _ctrl.Post(new PageDetail { Id = Guid.NewGuid() });
            Assert.IsInstanceOfType(result, typeof(ObjectResult));
            var objectResult = (ObjectResult)result;
            Assert.AreEqual((int)HttpStatusCode.Created, objectResult.StatusCode);

            var item = objectResult.Value as PageDetail;

            Assert.IsNotNull(item);
            Assert.IsTrue(item.Id != Guid.Empty && item.Id != null);
        }

        [TestMethod]
        public void PageControllerUpdate()
        {
            var result = _ctrl.Update(new PageDetail()
            {
                Id = Guid.NewGuid()
            });
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }

        [TestMethod]
        public void PageControllerDelete()
        {
            var result = _ctrl.Delete("96d5b379-7e1d-4dac-a6ba-1e50db561b04");
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }

        [TestMethod]
        public void PageControllerProcessChecked()
        {
            var items = new List<PageDetail>();
            items.Add(new PageDetail()
            {
                IsChecked = true,
                Id = Guid.NewGuid()
            });

            var result = _ctrl.ProcessChecked("delete", items);
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }
    }
}
