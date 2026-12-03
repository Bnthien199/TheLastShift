namespace TheLastShift.Interaction
{
    /// <summary>Injected by a future puzzle/progression owner; no global flag store in 04A.</summary>
    public interface IGameFlagProvider
    {
        bool IsFlagSet(string flagId);
    }
}
