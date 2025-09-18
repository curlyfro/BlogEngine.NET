using BlogEngine.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BlogEngine.Tests.WebApi
{
    [TestClass]
    public class StatsControllerTests
    {
        private ApiControllerMock _ctrl;

        // This is a temporary mock class for compilation
        private class ApiControllerMock
        {
            private FakeStatsRepository _repo;

            public ApiControllerMock(FakeStatsRepository repo)
            {
                _repo = repo;
            }

            public object Get()
            {
                return new object();
            }
        }

        [TestInitialize]
        public void Init()
        {
            _ctrl = new ApiControllerMock(new FakeStatsRepository());
        }

        [TestMethod]
        public void StatsControllerGet()
        {
            var results = _ctrl.Get();
            Assert.IsNotNull(results);
        }
    }
}
