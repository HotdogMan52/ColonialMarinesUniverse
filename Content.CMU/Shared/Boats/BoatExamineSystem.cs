using Content.Shared.Examine;

namespace Content.Shared.CMU14.Boats;

public sealed partial class BoatExamineSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<BoatComponent, ExaminedEvent>(OnExamined);
    }

    private void OnExamined(Entity<BoatComponent> ent, ref ExaminedEvent args)
    {
        var deep = _lookup.GetEntitiesInRange<BoatWaterComponent>(Transform(ent).Coordinates, 0.1f).Count > 0;
        args.PushText(deep ? "It is over deep water." : "It is NOT over deep water.");
    }
}
