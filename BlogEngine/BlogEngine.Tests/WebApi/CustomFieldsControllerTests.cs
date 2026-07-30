using BlogEngine.Core.Data.Models;
using BlogEngine.Tests.Fakes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace BlogEngine.Tests.WebApi
{
    [TestClass]
    public class CustomFieldsControllerTests
    {
        private CustomFieldsController _ctrl;

        [TestInitialize]
        public void Init()
        {
            _ctrl = new CustomFieldsController(new FakeCustomFieldsRepository());
        }

        [TestMethod]
        public void CustomFieldsControllerGet()
        {
            var results = _ctrl.Get();
            Assert.IsTrue(results.Any());
        }

        //[TestMethod]
        //public void CustomFieldsControllerPost()
        //{
        //    var result = _ctrl.Post(new CustomField { CustomType = "test", BlogId = new Guid() });
        //    Assert.IsInstanceOfType(result, typeof(ObjectResult));
        //    var objectResult = (ObjectResult)result;
        //    Assert.AreEqual((int)HttpStatusCode.Created, objectResult.StatusCode);
        //}

        [TestMethod]
        public void CustomFieldsControllerUpdate()
        {
            var items = new List<CustomField>();
            items.Add(new CustomField { CustomType = "test", BlogId = new Guid() });
            var result = _ctrl.Put(items);
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }
    }
}
