using BlogEngine.Core.Data.Models;
using BlogEngine.Tests.Fakes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Net;

namespace BlogEngine.Tests.WebApi
{
    [TestClass]
    public class UserControllerTests
    {
        private UsersController _ctrl;

        [TestInitialize]
        public void Init()
        {
            _ctrl = new UsersController(new FakeUsersRepository());
        }

        [TestMethod]
        public void UsersControllerGet()
        {
            var results = _ctrl.Get(0, 0);
            Assert.IsNotNull(results);
        }

        [TestMethod]
        public void UsersControllerGetById()
        {
            var result = _ctrl.Get("test");
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(OkObjectResult));
            var okResult = (OkObjectResult)result;
            Assert.IsNotNull(okResult.Value);
        }

        [TestMethod]
        public void UsersControllerPost()
        {
            var result = _ctrl.Post(new BlogUser());
            Assert.IsInstanceOfType(result, typeof(ObjectResult));
            var objectResult = (ObjectResult)result;
            Assert.AreEqual((int)HttpStatusCode.Created, objectResult.StatusCode);

            var item = objectResult.Value as BlogUser;
            Assert.IsNotNull(item);
        }

        [TestMethod]
        public void UsersControllerUpdate()
        {
            var result = _ctrl.Update(new BlogUser());
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }

        [TestMethod]
        public void UsersControllerDelete()
        {
            var result = _ctrl.Delete("test");
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }

        [TestMethod]
        public void UsersControllerProcessChecked()
        {
            var items = new List<BlogUser>();
            items.Add(new BlogUser());

            var result = _ctrl.ProcessChecked("delete", items);
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }
    }
}
