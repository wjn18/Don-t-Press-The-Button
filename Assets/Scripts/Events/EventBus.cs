using System;
using System.Collections.Generic;

public static class EventBus<T>
{
    static readonly List<Action<T>> Handlers = new List<Action<T>>();

    public static void Subscribe(Action<T> handler)
    {
        if (handler == null)
            return;

        Handlers.Add(handler);
    }

    public static void Unsubscribe(Action<T> handler)
    {
        Handlers.Remove(handler);
    }

    public static void Raise(T evt)
    {
        var snapshot = Handlers.ToArray();
        foreach (var handler in snapshot)
            handler?.Invoke(evt);
    }

    public static void Clear() => Handlers.Clear();
}

public static class EventBus
{
    public static void Subscribe<T>(Action<T> handler) => EventBus<T>.Subscribe(handler);

    public static void Unsubscribe<T>(Action<T> handler) => EventBus<T>.Unsubscribe(handler);

    public static void Raise<T>(T evt) => EventBus<T>.Raise(evt);

    public static void Clear<T>() => EventBus<T>.Clear();
}
