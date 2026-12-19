using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace StepVerse
{
    public interface IBackend
    {
        bool IsMock { get; }
        bool Connected { get; }
        string Uid { get; }
        event Action<bool> ConnectionChanged;

        Task SignIn(string handle);
        Task<DataNode> Read(string path);
        Task Update(IReadOnlyDictionary<string, object> changes);
        Task Publish(string path, object value);
        Task RegisterPresence();
        IDisposable Watch(string path, Action<DataNode> observer, string order = null, int last = 0);
    }

    public sealed class DataNode
    {
        public object Value { get; }
        public DataNode(object value) => Value = value;
        public IEnumerable<KeyValuePair<string, object>> Children =>
            Value is IDictionary<string, object> map ? map : Array.Empty<KeyValuePair<string, object>>();
        public DataNode this[string key] =>
            new(Value is IDictionary<string, object> map && map.TryGetValue(key, out object child) ? child : null);
        public bool Exists => Value != null;
        public string Text => Value as string ?? "";
        public long Number => Value is IConvertible ? Convert.ToInt64(Value) : 0;
        public bool True => Value is true;
    }

    internal sealed class Subscription : IDisposable
    {
        private Action remove;
        public Subscription(Action remove) => this.remove = remove;
        public void Dispose()
        {
            remove?.Invoke();
            remove = null;
        }
    }
}
