using System.Collections.Generic;

namespace TradeStation.WebApi.Common.Threading
{
    public static class TimedMethodRegistrar
    {
        private static readonly object _SyncLock = new object();
        private static readonly HashSet<ITimedMethodRegistrarItem> _TimedMethodItems = new HashSet<ITimedMethodRegistrarItem>();

        internal static void RegisterTimedMethod(ITimedMethodRegistrarItem timedMethodRegistrarItem)
        {
            lock (_SyncLock)
            {
                if (!_TimedMethodItems.Contains(timedMethodRegistrarItem))
                {
                    _TimedMethodItems.Add(timedMethodRegistrarItem);
                }
            }
        }

        public static void UnregisterTimedMethod(ITimedMethodRegistrarItem timedMethodRegistrarItem)
        {
            lock (_SyncLock)
            {
                if (_TimedMethodItems.Contains(timedMethodRegistrarItem))
                {
                    _TimedMethodItems.Remove(timedMethodRegistrarItem);
                }
            }
        }

        public static void UnregisterAll()
        {
            lock (_SyncLock)
            {
                _TimedMethodItems.Clear();
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1002:DoNotExposeGenericLists")]
        public static List<ITimedMethodRegistrarItem> GetTimedMethodItems()
        {
            // Create a local cached copy of the active timed methods to reduce lock time.
            List<ITimedMethodRegistrarItem> timedMethodItems = new List<ITimedMethodRegistrarItem>();
            lock (_SyncLock)
            {
                timedMethodItems.AddRange(_TimedMethodItems);
            }

            return timedMethodItems;
        }
    }
}
