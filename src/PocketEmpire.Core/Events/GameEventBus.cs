namespace PocketEmpire.Events;

/// <summary>
/// Экземплярная шина событий для изоляции тестов и параллельных симуляций.
/// </summary>
public class GameEventBus
{
    public static GameEventBus Default { get; } = new();

    private readonly List<Action<GameEvent>> _subscribers = new();

    public IDisposable Subscribe(Action<GameEvent> subscriber)
    {
        _subscribers.Add(subscriber);
        return new Subscription(this, subscriber);
    }

    public void Publish(GameEvent gameEvent)
    {
        // Снимок списка защищает от модификации во время итерации (например, при отписке в обработчике).
        foreach (var sub in _subscribers.ToArray())
            sub(gameEvent);
    }

    private sealed class Subscription : IDisposable
    {
        private readonly GameEventBus _bus;
        private Action<GameEvent>? _handler;

        public Subscription(GameEventBus bus, Action<GameEvent> handler)
        {
            _bus = bus;
            _handler = handler;
        }

        public void Dispose()
        {
            if (_handler is not null)
            {
                _bus._subscribers.Remove(_handler);
                _handler = null;
            }
        }
    }
}
