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
    public class CommentControllerTests
    {
        private CommentsController _ctrl;

        [TestInitialize]
        public void Init()
        {
            _ctrl = new CommentsController(new FakeCommentRepository());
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
        //    var result = _ctrl.Post(new CommentDetail { Id = Guid.NewGuid() });
        //    Assert.IsInstanceOfType(result, typeof(ObjectResult));
        //    var objectResult = (ObjectResult)result;
        //    Assert.AreEqual((int)HttpStatusCode.Created, objectResult.StatusCode);

        //    var item = objectResult.Value as CategoryItem;

        //    Assert.IsNotNull(item);
        //    Assert.IsTrue(item.Id != Guid.Empty && item.Id != null);
        //}

        [TestMethod]
        public void CommentsControllerUpdate()
        {
            var result = _ctrl.Put(new CommentItem() { Id = Guid.NewGuid() });
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }

        [TestMethod]
        public void CommentsControllerDelete()
        {
            var result = _ctrl.Delete("96d5b379-7e1d-4dac-a6ba-1e50db561b04");
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }

        [TestMethod]
        public void CommentsControllerProcessChecked()
        {
            var items = new List<CommentItem>();
            items.Add(new CommentItem() { IsChecked = true, Id = Guid.NewGuid() });

            var result = _ctrl.ProcessChecked("delete", items);
            Assert.IsInstanceOfType(result, typeof(OkResult));
        }
    }
}
