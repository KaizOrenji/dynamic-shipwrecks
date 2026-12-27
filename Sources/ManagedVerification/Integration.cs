using System.Numerics;
using Meitou.Content;
using Meitou.Data;
using Meitou.Data.Gameplay;
using Meitou.Data.Save;
using Meitou.Data.World;
using Meitou.Game.Ui;
using Meitou.Localisation;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Items;
using Meitou.Simulation.Population;
using Meitou.Simulation.Saving;

internal sealed class Integration
{
    private const string ModId = "kenshiprojects.dynamic-shipwrecks";
    private readonly bool _french;
    private readonly string _language;
    private int _checks;

    internal Integration(string language)
    {
        _language = language;
        _french = language == "fr_FR";
    }

    internal void Run(string installPath, string staged, string output)
    {
        if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Use a new synthetic save path.");
        Loc.Use(new GameLanguage(_language, _language == "en_GB", null, null, null, null));
        Console.WriteLine($"Meitou {typeof(ModHost).Assembly.GetName().Version}, language {Loc.Language.Code}");

        var install = GameInstall.Open(installPath);
        var order = new LoadOrder();
        foreach (string name in LoadOrder.BaseFiles) order.Entries.Add(new(name, Path.Combine(install.DataDirectory, name)));
        var db = GameDatabase.Load(order);
        var levels = WorldLevelData.Load(Path.Combine(install.DataDirectory, WorldLevelData.RelativeDirectory), order.Entries);
        using var terrain = TerrainHeightmap.Open(Path.Combine(install.DataDirectory, TerrainHeightmap.RelativePath));
        levels.PlaceOnGround(terrain.BuildingGroundAt);

        var placements = levels.Towns().ToArray();
        var appearances = new GeneratedAppearances(db, install.Root);
        var data = PopulationData.Create(db, placements, appearances, level: levels.Level);
        data.LevelBuildingIds = new LevelBuildingIds(levels);
        var walk = new OpenGroundWalkability((x, z) => terrain.HeightAt(x, z));
        var moves = new FixtureMoves();
        var sites = new[]
        {
            new Site("Fishman Island", "29.57:2-Newwworld-INGAME", "56986-Newwworld.mod", new(-10769.124f, 116829.72f),
                new(-10769.124f, 116829.72f), "42160-gamedata.base", 1),
            new Site("Stobe's Garden", "56.38:2-Newwworld-INGAME", "56978-Newwworld.mod", new(114363.8f, 28314.395f),
                new(114638.8f, 28314.395f), "42164-gamedata.base", 5),
            new Site("The Pits", "51.48:2-Newwworld-INGAME", "56983-Newwworld.mod", new(90597.44f, 76399.22f),
                new(90597.44f, 76124.22f), "43397-changes_otto.mod", 9),
            new Site("Silt-covered", "43.38:4-Newwworld-INGAME", "56983-Newwworld.mod", new(52351.082f,30399.77f),new(52451.082f,30399.77f),"42160-gamedata.base",3),
            new Site("Driftwood", "36.39:6-Boneyard Wolf-INGAME", "56986-Newwworld.mod", new(22123.55f,32933.92f),new(22423.55f,32933.92f),"42164-gamedata.base",7),
            new Site("Stranded cargo", "42.40:2-Newwworld-INGAME", "56978-Newwworld.mod",new(48834.68f,39124.625f),new(48934.68f,39124.625f),"43397-changes_otto.mod",11),
            new Site("Tide-worn", "47.45:2-Newwworld-INGAME", "56983-Newwworld.mod",new(69350.72f,60641.145f),new(69433.87f,60696.703f),"42160-gamedata.base",0),
            new Site("Salt-stained", "32.57:3-Newwworld-INGAME", "56983-Newwworld.mod",new(2827.236f,117013.73f),new(2642.4602f,117090.266f),"42164-gamedata.base",6),
        };
        var all = levels.Buildings().ToDictionary(placement => placement.Key);
        foreach (var site in sites)
        {
            Check(all.TryGetValue(site.Key, out var wreck) && wreck.BuildingId == site.Building &&
                  Vector2.Distance(new(wreck.Position.X, wreck.Position.Z), site.Anchor) < 1 &&
                  terrain.HeightAt(site.Dry.X, site.Dry.Y) > WorldWater.Height &&
                  Vector2.Distance(site.Anchor, site.Dry) < 400 && data.Items.Create(site.Cargo, 1) is not null,
                $"{site.Region} has the stock wreck, a nearby dry standpoint on stock terrain, and a valid stock cargo");
        }

        var file = Path.Combine(Path.GetFullPath(staged), "Dynamic Shipwrecks.mod");
        World? active = null;
        var host = ModHost.Load(new ModHostOptions([new ModInfo("Dynamic Shipwrecks", file, ModSource.Local)], db, data, () => active));
        Check(host.Mods.Count == 1 && host.Notices.Count == 0, "Stock Meitou loaded the staged mod");
        var ui = new UiHost();
        host.RegisterUi((extension, folder, catalog) => ui.Register(extension, folder, catalog));
        ui.Diagnostic += diagnostic => throw new InvalidOperationException("UI extension went away.", diagnostic.Error);

        var starter = NewGameStart.Find(NewGameStart.LoadAll(db), "Wanderer")!;
        var first = sites[0];
        using var world = NewWorld();
        active = world;
        var squad = world.Systems.OfType<PopulationSystem>().Single().StartPlayer(world,
            starter with { ForceStartPos = true, StartPosition = first.Dry });
        var hero = squad.Leader;
        world.GameHours = 24;
        world.TellReady(fromSave: false);
        world.RunTick();
        Check(Markers(world).Count == 0, "A fresh game reveals no sites on the map");
        Check(Rows(world, hero, [], ui).Count == 0, "An unselected character has no salvage row");

        var initialSurvey = Row(world, hero, "Survey", "Repérer l’épave");
        Place(world, hero, first.Dry + new Vector2(700, 0), runTick: false);
        initialSurvey.Choose();
        world.RunTick();
        Check(Markers(world).Count == 0 && Said(world, "dry ground", "terre ferme"),
            "A stale action fails when the player has moved out of range");
        Check(Rows(world, hero, [hero], ui).Count == 0, "The local menu hides out of range");

        Place(world, hero, first.Dry);
        Row(world, hero, "Survey", "Repérer l’épave").Choose();
        world.RunTick();
        Check(Said(world, "Wreck charted. Next low tide at 01:00", "Épave reportée sur la carte. Prochaine marée basse à 01:00"),
            "Surveying reports the first low-tide window in the active language");
        Check(Markers(world, 0).Count == 0 && Markers(world).Count == 1 && Markers(world).Single().Tooltip!.Contains("01:00"),
            "Only the surveyed wreck gets a zoomed-in map marker with its next tide");
        Row(world, hero, "Check tide", "Vérifier la marée").Choose();
        world.RunTick();
        Check(Said(world, "Next low tide at 01:00", "Prochaine marée basse à 01:00") && Cargo(world, hero, first) == 0,
            "High tide reports the timetable without granting cargo");

        SetTime(world, 24 + first.Opening);
        var recover = Row(world, hero, "Recover cargo", "Récupérer la cargaison");
        recover.Choose();
        world.RunTick();
        Check(Rows(world, hero, [hero], ui).Count == 0 && Cargo(world, hero, first) == 0 &&
              Said(world, "four game minutes", "quatre minutes en jeu"), "Recovery takes time and locks the wreck until completion");
        Place(world, hero, first.Dry + new Vector2(700, 0));
        Check(Cargo(world, hero, first) == 0 && Said(world, "recovery interrupted", "interrompue"), "Leaving shore range cancels recovery");

        Place(world, hero, first.Dry);
        SetTime(world, 24 + first.Opening + 3 - 0.02);
        Row(world, hero, "Check tide", "Vérifier la marée").Choose();
        world.RunTick();
        Check(Cargo(world, hero, first) == 0 && Said(world, "tide is coming in", "marée monte"),
            "A recovery cannot start when fewer than four game minutes remain");

        SetTime(world, 24 + first.Opening + 12);
        var originalInventory = world.Characters.Cold(hero.Slot)!.Inventory;
        world.Characters.Cold(hero.Slot)!.Inventory = new Inventory(0, 0);
        Row(world, hero, "Recover cargo", "Récupérer la cargaison").Choose();
        world.RunTick();
        SetTime(world, world.GameHours + .08);
        Check(Cargo(world, hero, first) == 0 && Said(world, "Make room in your inventory", "Faites de la place dans votre inventaire") &&
              Rows(world, hero, [hero], ui).Count == 1, "Full inventory preserves the opportunity for a retry");
        world.Characters.Cold(hero.Slot)!.Inventory = originalInventory;

        var retry = Row(world, hero, "Recover cargo", "Récupérer la cargaison");
        retry.Choose();
        retry.Choose();
        world.RunTick();
        SetTime(world, world.GameHours + .08);
        Check(Cargo(world, hero, first) == 1 && Said(world, "Recovered cargo", "Cargaison récupérée") &&
              Markers(world).Single().Tooltip!.Contains(_french ? "Cargaison récupérée" : "Cargo recovered"),
            "Duplicate commands award one native item and mark the wreck exhausted");

        retry.Choose();
        world.RunTick();
        Check(Cargo(world, hero, first) == 1 && Rows(world, hero, [hero], ui).Count == 0,
            "An old queued command cannot loot an exhausted wreck");

        foreach (var site in sites.Skip(1))
        {
            int beforeCargo = Cargo(world, hero, site);
            int beforeMarkers = Markers(world).Count;
            if (terrain.HeightAt(site.Anchor.X, site.Anchor.Y) <= WorldWater.Height)
            {
                Place(world, hero, site.Anchor);
                Row(world, hero, "Survey", "Repérer l’épave").Choose();
                world.RunTick();
                Check(Said(world, "dry ground", "terre ferme") && Markers(world).Count == beforeMarkers,
                    "The wreck can be inspected only from dry ground, even within range");
            }
            Place(world, hero, site.Dry);
            SetTime(world, 48 + site.Opening + 1);
            Row(world, hero, "Survey", "Repérer l’épave").Choose();
            world.RunTick();
            Row(world, hero, "Recover cargo", "Récupérer la cargaison").Choose();
            world.RunTick();
            SetTime(world, world.GameHours + .08);
            if(Cargo(world, hero, site) != beforeCargo + 1) Console.WriteLine("Diagnostic: "+string.Join(" | ",world.TakeMessages()));
            Check(Cargo(world, hero, site) == beforeCargo + 1, $"{site.Region} yields its own cargo in its separate time window");
            // Store recovered cargo on native ground at the synthetic save's final location.
            // This avoids invalid inventory dimensions and checks that old sites stay exhausted even after their loot is discarded.
            var inv = world.Characters.Cold(hero.Slot)!.Inventory!;
            foreach(var item in inv.Items.Where(x=>x.Record==site.Cargo).ToArray()) {
                inv.Remove(item);
                item.ModTag = "shipwreck-qa.fixture";
                world.GroundItems.Place(item,new Vector3(first.Dry.X,terrain.HeightAt(first.Dry.X,first.Dry.Y),first.Dry.Y),0,slot:null,owner:-1);
            }
        }

        Place(world, hero, first.Dry);
        SetTime(world, 72 + first.Opening + 1);
        var save = SaveCapture.Capture(world, data, new SaveClock(3, 2, 0),
            options: new SaveCaptureOptions { DataFiles = db.Files, Levels = levels, Placements = placements, Seed = world.Seed });
        host.CaptureSaveData(world, save.ModData);
        Check(save.ModData.ContainsKey(ModId), "Meitou captured the mod's save sidecar");
        save.Write(output);

        using var restored = NewWorld();
        active = restored;
        var loaded = SaveGame.Load(output);
        SaveLoader.Load(restored, loaded, data, new SaveLoadOptions { Appearances = appearances });
        host.RestoreSaveData(restored, loaded.ModData);
        restored.TellReady(fromSave: true);
        restored.RunTick();
        var restoredHero = restored.Snapshot.Characters.Single(character => character.IsPlayer).Id;
        Console.WriteLine($"Reload diagnostic: markers {Markers(restored).Count}; rows {Rows(restored,restoredHero,[restoredHero],ui).Count}; cargo "+string.Join(", ",sites.GroupBy(x=>x.Cargo).Select(g=>$"{g.Key} {CargoTotal(restored,restoredHero,g.First())}/{g.Count()}")));
        Check(Markers(restored).Count == sites.Length && Markers(restored).All(marker =>
                marker.Tooltip!.Contains(_french ? "Cargaison récupérée" : "Cargo recovered")) &&
              sites.GroupBy(site=>site.Cargo).All(group=>CargoTotal(restored, restoredHero, group.First())==group.Count()) && Rows(restored, restoredHero, [restoredHero], ui).Count == 0,
            "A real save reload preserves all eight markers and items with no action to loot them again");
        Check(!world.TryTakeModFaultNotice(out _) && !restored.TryTakeModFaultNotice(out _), "No mod fault occurred");
        using var malformed = NewWorld();
        active = malformed;
        var damaged = SaveGame.Load(output);
        SaveLoader.Load(malformed, damaged, data, new SaveLoadOptions { Appearances = appearances });
        damaged.ModData[ModId][^3] = 0xff;
        byte[] expected = damaged.ModData[ModId].ToArray();
        host.RestoreSaveData(malformed, damaged.ModData);
        malformed.TellReady(fromSave: true);
        malformed.RunTick();
        var damagedHero=malformed.Snapshot.Characters.Single(character=>character.IsPlayer).Id;
        Check(Markers(malformed).Count == 0 && Rows(malformed,damagedHero,[damagedHero],ui).Count==0,"Invalid salvage bytes disable map markers and wreck interactions");
        var recaptured=SaveCapture.Capture(malformed,data,new SaveClock(3,2,0),options:new SaveCaptureOptions{DataFiles=db.Files,Levels=levels,Placements=placements,Seed=malformed.Seed});
        host.CaptureSaveData(malformed,recaptured.ModData);
        Check(recaptured.ModData.TryGetValue(ModId,out var preserved) && preserved.SequenceEqual(expected),"Native capture preserves invalid salvage bytes exactly, rather than dropping the mod sidecar");
        Console.WriteLine($"PASS {_checks} — {_language}");

        World NewWorld() => new(new WorldSettings { Seed = 73 }, walk, [
            moves,
            .. StandardSystems.Build(data, walk, new StandardSystemOptions
            {
                SynchronousPaths = true,
                Extensions = host.Simulation,
                Population = new PopulationSettings { Background = false }
            }).Systems
        ]);

        IReadOnlyList<UiMapMarker> Markers(World owner, int level = 1) =>
            ui.MapMarkers(new UiMapContext(owner.Snapshot, level), group => group == "SmallPlace").Select(x => x.Marker).ToArray();

        UiMenuVerb Row(World owner, CharacterId id, string english, string french)
        {
            var row = Rows(owner, id, [id], ui).Single();
            if (!row.Caption.StartsWith(_french ? french : english, StringComparison.Ordinal))
                throw new InvalidOperationException($"Unexpected menu row: {row.Caption}");
            return row;
        }
    }

    private static IReadOnlyList<UiMenuVerb> Rows(World world, CharacterId hero, CharacterId[] selected, UiHost ui) =>
        ui.CharacterMenuVerbs(new UiMenuContext(world.Snapshot.Characters.Single(character => character.Id == hero),
            selected, Vector2.Zero, () => false, () => world.Tick, world.Commands.Enqueue));

    private static void SetTime(World world, double hours)
    {
        world.GameHours = hours;
        world.RunTick();
    }

    private static void Place(World world, CharacterId hero, Vector2 at, bool runTick = true)
    {
        world.Commands.Enqueue(new TestMove(hero, at) { Tick = world.Tick });
        if (runTick) world.RunTick();
    }

    private static int Cargo(World world, CharacterId hero, Site site) =>
        world.Characters.Cold(hero.Slot)!.Inventory!.All().Where(item => item.Record == site.Cargo).Sum(item => item.Quantity);

    private static int CargoTotal(World world,CharacterId hero,Site site) => Cargo(world,hero,site)+world.GroundItems.All.Where(x=>x.Item.Record==site.Cargo && x.Item.ModTag=="shipwreck-qa.fixture").Sum(x=>x.Item.Quantity);

    private bool Said(World world, string english, string french) =>
        world.TakeMessages().Any(message => message.Contains(_french ? french : english, StringComparison.Ordinal));

    private void Check(bool success, string description)
    {
        if (!success) throw new InvalidOperationException(description);
        Console.WriteLine($"OK  {description}");
        _checks++;
    }

    private sealed record Site(string Region, string Key, string Building, Vector2 Anchor, Vector2 Dry, string Cargo, int Opening);
    private sealed record TestMove(CharacterId Character, Vector2 At) : SimCommand;

    private sealed class FixtureMoves : ITickSystem
    {
        public void Inputs(World world, IReadOnlyList<SimCommand> commands)
        {
            foreach (var command in commands)
            {
                if (command is not TestMove move || !world.Characters.TryResolveNext(move.Character, out int slot)) continue;
                float x = move.At.X, z = move.At.Y;
                world.Characters.Next[slot].Position = new Vector3(x, world.Walkability.GroundHeight(x, z), z);
                world.Characters.Next[slot].Velocity = Vector3.Zero;
            }
        }
    }
}

