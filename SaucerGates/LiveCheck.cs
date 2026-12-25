namespace SaucerGates;

/// <summary>
/// Compares the GATE the game is really running with the predicted one, at most once per slot.
/// A patch can change the weights, and this is how we find out.
/// </summary>
public sealed class LiveCheck
{
    // Only judge the first half of a slot, when that slot's own GATE is the one running.
    private const int CheckWindowSeconds = 10 * 60;

    // The previous GATE could still be loaded just after a slot starts, so a mismatch has to last.
    private const int MismatchSeconds = 60;

    private long checkedSlot = -1;
    private long? mismatchSince;

    public int Matches { get; private set; }

    public int Mismatches { get; private set; }

    /// <param name="now">Server time in Unix seconds.</param>
    /// <param name="live">The GATE currently running, or null if there is none or it can't be seen from here.</param>
    /// <returns>True if this call found a wrong prediction.</returns>
    public bool Update(long now, Gate? live)
    {
        var slot = GateSchedule.SlotStart(now);
        if (live is null || slot == checkedSlot || now - slot >= CheckWindowSeconds)
        {
            mismatchSince = null;
            return false;
        }

        if (live == GateSchedule.Predict(slot))
        {
            checkedSlot = slot;
            mismatchSince = null;
            Matches++;
            return false;
        }

        if (mismatchSince is not { } since || since < slot)
        {
            mismatchSince = now;
            return false;
        }

        if (now - since < MismatchSeconds)
            return false;

        checkedSlot = slot;
        mismatchSince = null;
        Mismatches++;
        return true;
    }
}
