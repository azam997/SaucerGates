using System;

namespace SaucerGates;

/// <summary>Values match GateType in FFXIVClientStructs, so a live GATE can be cast straight to this.</summary>
public enum Gate : byte
{
    Cliffhanger = 1,
    AnyWayTheWindBlows = 5,
    LeapOfFaith = 6,
    AirForceOne = 7,
    TheSliceIsRight = 8,
}

/// <summary>
/// Predicts GATEs from the time alone. The slot's Unix timestamp goes through the same hash the game
/// uses for weather, and the result picks from a weighted list.
/// Algorithm and weights: https://github.com/rooroodev/ffxivgateschedule
/// </summary>
public static class GateSchedule
{
    public const int SlotSeconds = 20 * 60;

    public static readonly Gate[] AllGates =
    [
        Gate.AirForceOne,
        Gate.AnyWayTheWindBlows,
        Gate.Cliffhanger,
        Gate.LeapOfFaith,
        Gate.TheSliceIsRight,
    ];

    // Weights as of patch 7.4. Each row adds up to 100 and the order matters.
    // If the plugin starts reporting wrong predictions after a patch, this is what needs updating.
    private static readonly (Gate Gate, int Weight)[][] Slots =
    [
        [(Gate.AirForceOne, 32), (Gate.Cliffhanger, 33), (Gate.LeapOfFaith, 35)],            // :00
        [(Gate.AnyWayTheWindBlows, 45), (Gate.TheSliceIsRight, 33), (Gate.AirForceOne, 22)], // :20
        [(Gate.TheSliceIsRight, 12), (Gate.LeapOfFaith, 13), (Gate.AirForceOne, 75)],        // :40
    ];

    public static long SlotStart(long unixSeconds) => unixSeconds - (unixSeconds % SlotSeconds);

    public static Gate Predict(long slotStart)
    {
        var seed = unchecked((uint)slotStart);
        var hash = seed ^ (seed << 11);
        var roll = (int)((hash ^ (hash >> 8)) % 100);

        foreach (var (gate, weight) in Slots[slotStart / SlotSeconds % 3])
        {
            if (roll < weight)
                return gate;
            roll -= weight;
        }

        throw new InvalidOperationException("GATE weights must add up to 100.");
    }

    public static string DisplayName(this Gate gate) => gate switch
    {
        Gate.AirForceOne => "Air Force One",
        Gate.AnyWayTheWindBlows => "Any Way the Wind Blows",
        Gate.Cliffhanger => "Cliffhanger",
        Gate.LeapOfFaith => "Leap of Faith",
        Gate.TheSliceIsRight => "The Slice Is Right",
        _ => $"Unknown GATE ({(byte)gate})",
    };
}
