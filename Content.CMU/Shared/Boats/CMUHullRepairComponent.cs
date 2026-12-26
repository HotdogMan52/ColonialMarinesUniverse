using Content.Shared.FixedPoint;
using Robust.Shared.GameStates;

namespace Content.Shared.CMU14.Boats;

/// <summary>
/// Blowtorch repair where part of every hit can never be welded back.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CMUHullRepairComponent : Component
{
    /// <summary>Damage restored per weld.</summary>
    [DataField]
    public FixedPoint2 Heal = 50;

    [DataField]
    public TimeSpan Delay = TimeSpan.FromSeconds(4);

    /// <summary>Welder fuel used per weld.</summary>
    [DataField]
    public float Fuel = 1;

    /// <summary>Share of incoming damage that becomes permanent.</summary>
    [DataField]
    public float PermanentFraction = 0.25f;

    [DataField, AutoNetworkedField]
    public FixedPoint2 PermanentDamage;
}
