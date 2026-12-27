using Meitou.Data.Fcs;
using Meitou.Data.World;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace DynamicShipwrecks;

internal sealed class SalvageSystem(ModContext context, WreckUi ui) : IWorldReady, IStateHashed, IModSaveData
{
    private const int FormatVersion = 1;
    private static readonly int ValidFlags = WreckSite.All.Sum(site => site.Flag);
    private readonly Recovery?[] _work = new Recovery?[WreckSite.All.Length];
    private int _present;
    private int _surveyed;
    private int _recovered;
    private int _working;
    private byte[]? _unreadableState;
    private WreckView? _published;

    public void Ready(World world, bool fromSave)
    {
        RefreshSites();
        Publish(world);
    }

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        RefreshSites();
        foreach (var queued in commands)
        {
            if (queued is SalvageCommand command && (uint)command.Site < (uint)WreckSite.All.Length)
                Apply(world, WreckSite.All[command.Site], command);
        }
    }

    private void Apply(World world, WreckSite site, SalvageCommand command)
    {
        int flag = site.Flag;
        if ((_present & flag) == 0 || ((_recovered | _working) & flag) != 0) return;
        if (ActorAt(world, command.Actor, site) is null)
        {
            Tell(world, "Select an able squad member on dry ground beside the wreck.");
            return;
        }

        double now = world.GameHours;
        if (command.Action == SalvageAction.Survey && (_surveyed & flag) == 0)
        {
            _surveyed |= flag;
            Tell(world, "Wreck charted. {1}", TideStatus(site, now));
            return;
        }

        if ((_surveyed & flag) == 0 || command.Action == SalvageAction.Survey) return;
        double closing = site.CloseAt(now);
        double finish = now + WreckSite.RecoveryHours;
        if (command.Action == SalvageAction.Recover && site.CanRecover(now))
        {
            _work[site.Index] = new(command.Actor, finish, closing);
            _working |= flag;
            Tell(world, "Recovering cargo. Stay beside the wreck for four game minutes.");
            return;
        }

        if (site.IsLowTide(now) && finish >= closing)
            Tell(world, "The tide is coming in. Try again at {1}.", site.NextLowTide(now));
        else
            world.Post(TideStatus(site, now));
    }

    public void SlowWorld(World world)
    {
        foreach (var site in WreckSite.All)
        {
            if (_work[site.Index] is { } work) ContinueRecovery(world, site, work);
        }
        Publish(world);
    }

    private void ContinueRecovery(World world, WreckSite site, Recovery work)
    {
        double now = world.GameHours;
        var actor = ActorAt(world, work.Actor, site);
        if ((_present & site.Flag) == 0 || actor is null || now >= work.Closing)
        {
            EndWork(site);
            Tell(world, "Cargo recovery interrupted.");
            return;
        }
        if (now < work.Finish) return;

        EndWork(site);
        var cargo = context.Population.Items.Create(site.Cargo, 1);
        if (cargo is null)
        {
            Tell(world, "This wreck's cargo is unavailable.");
            return;
        }
        if (actor.Inventory?.Add(cargo) != true)
        {
            Tell(world, "Make room in your inventory and try again.");
            return;
        }

        _recovered |= site.Flag;
        Tell(world, "Recovered cargo: {1}", cargo.ShownName());
    }

    private void EndWork(WreckSite site)
    {
        _work[site.Index] = null;
        _working &= ~site.Flag;
    }

    private void RefreshSites()
    {
        _present = 0;
        if (_unreadableState is not null || context.Population.LevelBuildingIds is not { } buildings) return;

        foreach (var site in WreckSite.All)
        {
            if (buildings.Holds(site.Zone, site.Instance) &&
                context.Data.Find(site.Building) is { Type: FcsRecordType.Building })
                _present |= site.Flag;
        }
    }

    private static CharacterCold? ActorAt(World world, CharacterId id, WreckSite site)
    {
        if (!world.Characters.TryResolveNext(id, out int slot) ||
            world.Characters.Cold(slot) is not { IsPlayer: true, InCombat: false } actor ||
            actor.Faction != world.Player.Faction || !actor.Carrying.IsNone ||
            CharacterFacts.TargetDown(actor) || CharacterFacts.Animal(actor))
            return null;

        var where = world.Characters.Next[slot].Position;
        return site.InReach(where) && world.Walkability.TerrainHeight(where.X, where.Z) > WorldWater.Height
            ? actor : null;
    }

    private string TideStatus(WreckSite site, double hour) => site.IsLowTide(hour)
        ? context.Tr("Low tide until {1}", site.LowTideEnd(hour))
        : context.Tr("Next low tide at {1}", site.NextLowTide(hour));

    private void Tell(World world, string english, params object?[] values) =>
        world.Post(context.Tr(english, values));

    private void Publish(World world)
    {
        double hour = Math.Floor(world.GameHours * 60) / 60;
        if (_published is { } last && last.Hour == hour && last.Present == _present && last.Surveyed == _surveyed &&
            last.Recovered == _recovered && last.Working == _working)
            return;

        _published = new(_present, _surveyed, _recovered, _working, hour);
        ui.Publish(_published);
    }

    public void Write(Stream stream)
    {
        if (_unreadableState is { } raw) { stream.Write(raw); return; }
        stream.WriteByte(FormatVersion);
        stream.WriteByte((byte)_surveyed);
        stream.WriteByte((byte)_recovered);
    }

    public void Read(Stream stream)
    {
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        _unreadableState = buffer.ToArray();
        Array.Clear(_work);
        _working = _present = 0;
        if (_unreadableState.Length != 3 || _unreadableState[0] != FormatVersion ||
            (_unreadableState[1] & ~ValidFlags) != 0 || (_unreadableState[2] & ~_unreadableState[1]) != 0)
            throw new InvalidDataException("Invalid salvage state. Wreck interactions are disabled for this world; the original payload will be preserved.");
        _surveyed = _unreadableState[1];
        _recovered = _unreadableState[2];
        _unreadableState = null;
    }

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_surveyed);
        hasher.Add(_recovered);
        hasher.Add(_unreadableState is not null);
        if (_unreadableState is { } raw) { hasher.Add(raw.Length); foreach (byte value in raw) hasher.Add((int)value); } 
        foreach (var work in _work)
        {
            hasher.Add(work is not null);
            if (work is null) continue;
            hasher.Add(work.Actor);
            hasher.Add(work.Finish);
            hasher.Add(work.Closing);
        }
    }

    private sealed record Recovery(CharacterId Actor, double Finish, double Closing);
}
