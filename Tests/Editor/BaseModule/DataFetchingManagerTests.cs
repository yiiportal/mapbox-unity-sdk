using System;
using System.Collections.Generic;
using Mapbox.BaseModule.Data.DataFetchers;
using Mapbox.BaseModule.Data.Platform;
using Mapbox.BaseModule.Data.Tiles;
using NUnit.Framework;

namespace Mapbox.BaseModuleTests
{
    [TestFixture]
    internal class DataFetchingManagerTests
    {
        private const int Limit = 4;
        private TestDataFetchingManager _manager;
        private List<FakeTile> _started;

        [SetUp]
        public void SetUp()
        {
            _manager = new TestDataFetchingManager();
            _manager.SetRequestLimits(Limit, 0f);
            _started = new List<FakeTile>();
        }

        [TearDown]
        public void TearDown()
        {
            _manager.OnDestroy();
        }

        [Test]
        public void OneDispatchFillsEveryFreeSlotAndNoMore()
        {
            Enqueue(10, completesImmediately: false);

            _manager.Dispatch();
            Assert.AreEqual(Limit, _started.Count);

            _manager.Dispatch();
            Assert.AreEqual(Limit, _started.Count, "no slot was free");

            _started[0].Complete();
            _started[1].Complete();
            _manager.Dispatch();
            Assert.AreEqual(Limit + 2, _started.Count);
        }

        [Test]
        public void SynchronousCompletionsCannotExceedTheLimitInOneDispatch()
        {
            Enqueue(10, completesImmediately: true);

            _manager.Dispatch();

            Assert.AreEqual(Limit, _started.Count);
            Assert.AreEqual(10 - Limit, _manager.QueuedRequestCount);
        }

        private void Enqueue(int count, bool completesImmediately)
        {
            for (int i = 0; i < count; i++)
            {
                var tile = new FakeTile(new CanonicalTileId(10, i, 0), _started, completesImmediately);
                _manager.EnqueueForFetching(new FetchInfo(tile, _ => { }));
            }
        }

        private sealed class TestDataFetchingManager : DataFetchingManager
        {
            public TestDataFetchingManager() : base(string.Empty, () => string.Empty)
            {
            }

            public void Dispatch() => DispatchQueuedRequests();
        }

        private sealed class FakeTile : RasterTile
        {
            private readonly List<FakeTile> _started;
            private readonly bool _completesImmediately;
            private Action<DataFetchingResult> _completed;

            public FakeTile(CanonicalTileId id, List<FakeTile> started, bool completesImmediately)
                : base(id, "test.tileset", true)
            {
                _started = started;
                _completesImmediately = completesImmediately;
            }

            public override void Initialize(IFileSource fileSource, Action<DataFetchingResult> completed)
            {
                _completed = completed;
                _started.Add(this);
                if (_completesImmediately)
                {
                    Complete();
                }
            }

            public void Complete() => _completed(new DataFetchingResult { State = WebResponseResult.Success });
        }
    }
}
