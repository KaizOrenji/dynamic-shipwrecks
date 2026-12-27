using System.Globalization;
using System.Numerics;
using Meitou.Data.World;

namespace DynamicShipwrecks;

internal sealed record WreckSite(int Index, string Name, ZoneCoordinate Zone, string Instance, string Building,
    Vector2 Position, int FirstLowTide, string Cargo)
{
    // The indexes occupy one byte per saved flag set. Keep existing indexes when extending the list.
    internal static readonly WreckSite[] All =
    [
        // Stock barges at Fishman Island, Stobe's Garden, and The Pits.
        new(0, "Split-hull barge", new(29, 57), "2-Newwworld-INGAME", "56986-Newwworld.mod",
            new(-10769.124f, 116829.72f), 1, "42160-gamedata.base"),
        new(1, "Reefside barge", new(56, 38), "2-Newwworld-INGAME", "56978-Newwworld.mod",
            new(114363.8f, 28314.395f), 5, "42164-gamedata.base"),
        new(2, "Broken-keel barge", new(51, 48), "2-Newwworld-INGAME", "56983-Newwworld.mod",
            new(90597.44f, 76399.22f), 9, "43397-changes_otto.mod"),
        // Verified vanilla placements: dry land and water within 375 world units.
        new(3, "Silt-covered barge", new(43, 38), "4-Newwworld-INGAME", "56983-Newwworld.mod",
            new(52351.082f, 30399.77f), 3, "42160-gamedata.base"),
        new(4, "Driftwood barge", new(36, 39), "6-Boneyard Wolf-INGAME", "56986-Newwworld.mod",
            new(22123.55f, 32933.92f), 7, "42164-gamedata.base"),
        new(5, "Stranded cargo barge", new(42, 40), "2-Newwworld-INGAME", "56978-Newwworld.mod",
            new(48834.68f, 39124.625f), 11, "43397-changes_otto.mod"),
        new(6, "Tide-worn barge", new(47, 45), "2-Newwworld-INGAME", "56983-Newwworld.mod",
            new(69350.72f, 60641.145f), 0, "42160-gamedata.base"),
        new(7, "Salt-stained barge", new(32, 57), "3-Newwworld-INGAME", "56983-Newwworld.mod",
            new(2827.236f, 117013.73f), 6, "42164-gamedata.base"),
    ];

    internal const float Reach = 400;
    internal const double RecoveryHours = 4d / 60;
    private const int TidePeriod = 12;
    private const int LowTideHours = 3;

    internal int Flag => 1 << Index;
    internal bool InReach(Vector3 where) => Vector2.DistanceSquared(new(where.X, where.Z), Position) <= Reach * Reach;

    internal bool IsLowTide(double hours) => Phase(hours) < LowTideHours;
    internal bool CanRecover(double hours) => IsLowTide(hours) && hours + RecoveryHours < CloseAt(hours);
    internal bool CanRecoverInDisplayedMinute(double minute) => IsLowTide(minute) && CanRecover(minute + 1d / 60);
    internal double CloseAt(double hours) => Math.Floor(hours) + LowTideHours - Phase(hours);

    internal string NextLowTide(double hours) =>
        Clock(Math.Floor(hours) + TidePeriod - Phase(hours));

    internal string LowTideEnd(double hours) => Clock(CloseAt(hours));

    private int Phase(double hours) => Mod((int)(Math.Floor(hours) % TidePeriod) - FirstLowTide, TidePeriod);

    private static string Clock(double wholeHours) =>
        Mod((int)(wholeHours % 24), 24).ToString("00", CultureInfo.InvariantCulture) + ":00";

    private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;
}
