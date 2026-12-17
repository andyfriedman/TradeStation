using System;
using System.Collections.ObjectModel;

namespace TradeStation.WebApi.Common.Threading
{
    public class TimedMethodWorkItem
    {
        public string Name { get; private set; }
        public object Data { get; private set; }

        public TimedMethodWorkItem(string name, object data)
        {
            this.Name = name;
            this.Data = data;
        }
    }

    public class TimedMethodWorkItems : KeyedCollection<string, TimedMethodWorkItem>
    {
        protected override string GetKeyForItem(TimedMethodWorkItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            return item.Name;
        }
    }
}
