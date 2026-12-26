using Content.Shared._RMC14.Damage;
using Content.Shared._RMC14.Repairable;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Tools.Systems;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared.CMU14.Boats;

public sealed partial class CMUHullRepairSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedRMCDamageableSystem _rmcDamageable = default!;
    [Dependency] private SharedToolSystem _tool = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<CMUHullRepairComponent, DamageChangedEvent>(OnDamageChanged);
        // Before storage, so the hull does not swallow the blowtorch.
        SubscribeLocalEvent<CMUHullRepairComponent, InteractUsingEvent>(OnInteractUsing, before: [typeof(SharedStorageSystem)]);
        SubscribeLocalEvent<CMUHullRepairComponent, CMUHullRepairDoAfterEvent>(OnDoAfter);
        SubscribeLocalEvent<CMUHullRepairComponent, ExaminedEvent>(OnExamined);
    }

    private void OnDamageChanged(Entity<CMUHullRepairComponent> ent, ref DamageChangedEvent args)
    {
        if (_net.IsClient || !args.DamageIncreased || args.DamageDelta is not { } delta)
            return;

        ent.Comp.PermanentDamage += delta.GetTotal() * ent.Comp.PermanentFraction;
        Dirty(ent);
    }

    private void OnInteractUsing(Entity<CMUHullRepairComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !HasComp<BlowtorchComponent>(args.Used))
            return;

        args.Handled = true;
        TryWeld(ent, args.User, args.Used);
    }

    private void TryWeld(Entity<CMUHullRepairComponent> ent, EntityUid user, EntityUid tool)
    {
        if (Repairable(ent) <= FixedPoint2.Zero)
        {
            _popup.PopupClient(Loc.GetString("cmu-hull-repair-nothing", ("target", ent.Owner)), user, user);
            return;
        }

        _tool.UseTool(tool, user, ent, (float) ent.Comp.Delay.TotalSeconds, "Welding", new CMUHullRepairDoAfterEvent(), ent.Comp.Fuel);
    }

    private void OnDoAfter(Entity<CMUHullRepairComponent> ent, ref CMUHullRepairDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        var amount = FixedPoint2.Min(ent.Comp.Heal, Repairable(ent));
        if (amount <= FixedPoint2.Zero)
            return;

        var heal = -_rmcDamageable.DistributeTypesTotal(ent.Owner, amount);
        _damageable.TryChangeDamage(ent.Owner, heal, true);
        _popup.PopupClient(Loc.GetString("cmu-hull-repair-done", ("target", ent.Owner)), args.User, args.User);

        // Keep welding while there is still something to fix.
        if (args.Used is { } used && Repairable(ent) > FixedPoint2.Zero)
            TryWeld(ent, args.User, used);
    }

    private void OnExamined(Entity<CMUHullRepairComponent> ent, ref ExaminedEvent args)
    {
        if (ent.Comp.PermanentDamage > FixedPoint2.Zero)
            args.PushMarkup(Loc.GetString("cmu-hull-repair-examine", ("damage", ent.Comp.PermanentDamage.Int())));
    }

    private FixedPoint2 Repairable(Entity<CMUHullRepairComponent> ent)
    {
        if (!TryComp(ent, out DamageableComponent? damageable))
            return FixedPoint2.Zero;

        return _damageable.GetTotalDamage((ent.Owner, damageable)) - ent.Comp.PermanentDamage;
    }
}

[Serializable, NetSerializable]
public sealed partial class CMUHullRepairDoAfterEvent : SimpleDoAfterEvent;
