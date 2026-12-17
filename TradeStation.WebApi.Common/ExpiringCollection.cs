using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace TradeStation.WebApi.Common
{
    public class ExpiringCollection<TItem> : IDisposable
    {
#pragma warning disable CS0693 // Type parameter has the same name as the type parameter from outer type
        private class ExpiringItem<TItem> : IDisposable
#pragma warning restore CS0693 // Type parameter has the same name as the type parameter from outer type
        {
            private readonly Guid _id = Guid.NewGuid();
            private readonly TItem _item;
            private readonly Timer _timer;
            private bool _disposed;

            public ExpiringItem(TItem item, TimeSpan expiration, TimerCallback expirationCallback)
            {
                _item = item;
                _timer = new Timer(expirationCallback, _id, expiration, TimeSpan.Zero);
            }

            public Guid Id => _id;

            public TItem Item => _item;

            protected virtual void Dispose(bool disposing)
            {
                if (!_disposed)
                {
                    if (disposing)
                    {
                        _timer?.Dispose();
                    }
                    _disposed = true;
                }
            }

            public void Dispose()
            {
                Dispose(disposing: true);
                GC.SuppressFinalize(this);
            }
        }

        private readonly TimeSpan _expiration;
        private readonly ConcurrentDictionary<Guid, ExpiringItem<TItem>> _expiringItems = 
            new ConcurrentDictionary<Guid, ExpiringItem<TItem>>();
        private bool _disposed;

        public ExpiringCollection(TimeSpan expiration)
        {
            _expiration = expiration;
        }

        public void Add(TItem item)
        {
            if (!_disposed)
            {
                var expiringItem = new ExpiringItem<TItem>(item, _expiration, ExpirationCallback);
                _expiringItems.TryAdd(expiringItem.Id, expiringItem);
                Debug.WriteLine($"Item added: {expiringItem.Id}");
            }
        }

        public IEnumerable<TItem> GetAll()
        {
            return _expiringItems.Values.Select(item => item.Item);
        }

        public IEnumerable<TItem> RemoveAll()
        {
            foreach (var key in _expiringItems.Keys)
            {
                if (_expiringItems.TryRemove(key, out ExpiringItem<TItem> expiringItem))
                {
                    var item = expiringItem.Item;
                    expiringItem.Dispose();
                    Debug.WriteLine($"Item retrieved: {expiringItem.Id}");
                    yield return item;
                }
            }
        }

        public void Clear()
        {
            var expiringItems = _expiringItems.Values.ToList();
            _expiringItems.Clear();
            expiringItems.ForEach(item => item.Dispose());            
        }

        private void ExpirationCallback(object id)
        {
            if (_expiringItems.TryRemove((Guid)id, out ExpiringItem<TItem> expiringItem))
            {
                expiringItem.Dispose();
            }
            Debug.WriteLine($"Item expired: {id}");
        }

        protected virtual void Dispose(bool disposing)
        {
            var disposed = _disposed;
            _disposed = true;

            if (!disposed)
            {
                if (disposing)
                {
                    Clear();
                }                
            }
        }

        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
