using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;

namespace DynamicShipwrecks;

public sealed class DynamicShipwrecksMod : IMod
{
    public void Initialize(ModContext context)
    {
        context.AddTranslations("dynamic-shipwrecks");
        var ui = new WreckUi(context);
        context.AddUi(ui);
        context.AddSystem("salvage", _ => new SalvageSystem(context, ui), SystemAnchor.End);
    }
}

internal enum SalvageAction
{
    Survey,
    Recover,
    CheckTide
}

internal sealed record SalvageCommand(CharacterId Actor, int Site, SalvageAction Action) : SimCommand;

internal sealed record WreckView(int Present, int Surveyed, int Recovered, int Working, double Hour);

internal sealed class WreckUi(ModContext text) : IUiExtension
{
    private WreckView _view = new(0, 0, 0, 0, 0);

    public string Id => "dynamic-shipwrecks";

    public void Register(UiRegistration registration)
    {
        registration.AddCharacterMenuVerbs(Verbs);
        registration.AddMapMarkers(Markers);
    }

    internal void Publish(WreckView view) => Volatile.Write(ref _view, view);

    private IEnumerable<UiMenuVerb> Verbs(UiMenuContext menu)
    {
        if (!menu.Target.IsPlayer || !menu.Selected.Contains(menu.Target.Id)) yield break;

        var view = Volatile.Read(ref _view);
        foreach (var site in WreckSite.All)
        {
            int flag = site.Flag;
            if ((view.Present & flag) == 0 || ((view.Recovered | view.Working) & flag) != 0 ||
                !site.InReach(menu.Target.Position))
                continue;

            bool surveyed = (view.Surveyed & flag) != 0;
            string name = text.Tr(site.Name);
            if (!surveyed)
                yield return Verb(text.Tr("Survey {1}", name), site, SalvageAction.Survey, menu);
            else if (site.CanRecoverInDisplayedMinute(view.Hour))
                yield return Verb(text.Tr("Recover cargo from {1}", name), site, SalvageAction.Recover, menu);
            else
                yield return Verb(text.Tr("Check tide at {1}", name), site, SalvageAction.CheckTide, menu);
        }
    }

    private static UiMenuVerb Verb(string caption, WreckSite site, SalvageAction action, UiMenuContext menu) =>
        new(caption, () => menu.Enqueue(new SalvageCommand(menu.Target.Id, site.Index, action) { Tick = menu.Tick }));

    private IEnumerable<UiMapMarker> Markers(UiMapContext map)
    {
        if (map.Level < 1) yield break;

        var view = Volatile.Read(ref _view);
        foreach (var site in WreckSite.All)
        {
            int flag = site.Flag;
            if ((view.Present & view.Surveyed & flag) == 0) continue;

            bool recovered = (view.Recovered & flag) != 0;
            bool low = site.IsLowTide(view.Hour);
            string details = (view.Working & flag) != 0 ? text.Tr("Recovery in progress") : recovered
                ? text.Tr("Cargo recovered")
                : low && !site.CanRecoverInDisplayedMinute(view.Hour) ? text.Tr("Tide rising: return at {1}", site.NextLowTide(view.Hour))
                : low ? text.Tr("Low tide until {1}", site.LowTideEnd(view.Hour))
                    : text.Tr("Next low tide at {1}", site.NextLowTide(view.Hour));
            var colour = recovered ? new System.Numerics.Vector4(.55f, .55f, .55f, 1)
                : low ? new(.44f, .83f, .74f, 1) : new(.58f, .68f, .9f, 1);
            yield return new UiMapMarker(site.Position, "SmallPlace", colour,
                Tooltip: text.Tr(site.Name) + "\n" + details, Label: text.Tr(site.Name), FromLevel: 1, Scale: .9f);
        }
    }
}
