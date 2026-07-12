using UnityEngine;

public readonly struct CoinCollectedEvent
{
    public CoinCollectedEvent(Coin coin, int value, Vector3 position, GameObject collector)
    {
        Coin = coin;
        Value = value;
        Position = position;
        Collector = collector;
    }

    public Coin Coin { get; }
    public int Value { get; }
    public Vector3 Position { get; }
    public GameObject Collector { get; }
}
