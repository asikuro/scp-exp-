using System;
using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using ScpExpansion.Roles;

namespace ScpExpansion.Core;

public sealed class ScpEntry(string id, Func<CustomScp> create, Func<PlayableConfig> getConfig, FacilityZone zone, Func<Player, bool> isCandidate)
{
    public string Id { get; } = id;

    public Func<CustomScp> Create { get; } = create;

    public Func<PlayableConfig> GetConfig { get; } = getConfig;

    public FacilityZone Zone { get; } = zone;

    /// <summary>Kogo można zamienić w to SCP na starcie rundy.</summary>
    public Func<Player, bool> IsCandidate { get; } = isCandidate;
}

/// <summary>Jedyne miejsce, w którym trzeba dopisać nowe grywalne SCP.</summary>
public static class ScpRegistry
{
    private static readonly Func<Player, bool> AnyScp = p => p.IsSCP && p.Role != RoleTypeId.Scp079;
    private static readonly Func<Player, bool> ClassD = p => p.Role == RoleTypeId.ClassD;

    public static readonly IReadOnlyList<ScpEntry> All = new[]
    {
        new ScpEntry("966", () => new Scp966(), () => Plugin.Cfg.Scp966, FacilityZone.HeavyContainment, AnyScp),
        new ScpEntry("076", () => new Scp076(), () => Plugin.Cfg.Scp076, FacilityZone.HeavyContainment, AnyScp),
        new ScpEntry("682", () => new Scp682(), () => Plugin.Cfg.Scp682, FacilityZone.HeavyContainment, AnyScp),
        new ScpEntry("973", () => new Scp973(), () => Plugin.Cfg.Scp973, FacilityZone.HeavyContainment, AnyScp),
        new ScpEntry("610", () => new Scp610(), () => Plugin.Cfg.Scp610, FacilityZone.HeavyContainment, AnyScp),
        new ScpEntry("835", () => new Scp835Jp(), () => Plugin.Cfg.Scp835Jp, FacilityZone.HeavyContainment, AnyScp),
        new ScpEntry("1048", () => new Scp1048(), () => Plugin.Cfg.Scp1048, FacilityZone.LightContainment, AnyScp),
        new ScpEntry("073", () => new Scp073(), () => Plugin.Cfg.Scp073, FacilityZone.LightContainment, ClassD),
    };

    public static ScpEntry? Find(string id) => All.FirstOrDefault(entry => entry.Id == id);
}
