using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;

// Cross-platform stand-ins for WPF's weak-event managers (which live in WindowsBase).
//
// Both the WPF and Avalonia UIs use these relays, so weak-listener/GC semantics are identical on
// every platform: the relay is rooted by the event source, but the listener (handler target) is
// held weakly, so a closed tab/view-model can still be collected even while a long-lived source
// (such as the shared settings object) stays alive.
namespace ndu.ClefInspect.Services
{
    public static class PropertyChangedEventManager
    {
        public static void AddHandler(INotifyPropertyChanged source, EventHandler<PropertyChangedEventArgs> handler, string propertyName)
            => new WeakPropertyChangedRelay(source, handler, propertyName);
    }

    internal sealed class WeakPropertyChangedRelay
    {
        private readonly INotifyPropertyChanged _source;
        private readonly string _propertyName;
        private readonly WeakReference _target;
        private readonly MethodInfo _method;

        public WeakPropertyChangedRelay(INotifyPropertyChanged source, EventHandler<PropertyChangedEventArgs> handler, string propertyName)
        {
            _source = source;
            _propertyName = propertyName;
            _target = new WeakReference(handler.Target);
            _method = handler.Method;
            source.PropertyChanged += OnPropertyChanged;
        }

        private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // WPF invokes the handler when the changed property matches, or when the event carries
            // no property name (the "everything changed" convention).
            if (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != _propertyName)
            {
                return;
            }
            if (_method.IsStatic)
            {
                _method.Invoke(null, [sender, e]);
                return;
            }
            object? target = _target.Target;
            if (target == null)
            {
                _source.PropertyChanged -= OnPropertyChanged; // listener collected; stop relaying
                return;
            }
            _method.Invoke(target, [sender, e]);
        }
    }
}

namespace ndu.ClefInspect.Services
{
    public static class CollectionChangedEventManager
    {
        public static void AddHandler(INotifyCollectionChanged source, EventHandler<NotifyCollectionChangedEventArgs> handler)
            => new WeakCollectionChangedRelay(source, handler);
    }

    internal sealed class WeakCollectionChangedRelay
    {
        private readonly INotifyCollectionChanged _source;
        private readonly WeakReference _target;
        private readonly MethodInfo _method;

        public WeakCollectionChangedRelay(INotifyCollectionChanged source, EventHandler<NotifyCollectionChangedEventArgs> handler)
        {
            _source = source;
            _target = new WeakReference(handler.Target);
            _method = handler.Method;
            source.CollectionChanged += OnCollectionChanged;
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_method.IsStatic)
            {
                _method.Invoke(null, [sender, e]);
                return;
            }
            object? target = _target.Target;
            if (target == null)
            {
                _source.CollectionChanged -= OnCollectionChanged; // listener collected; stop relaying
                return;
            }
            _method.Invoke(target, [sender, e]);
        }
    }
}
