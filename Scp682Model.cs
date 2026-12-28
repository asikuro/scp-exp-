using UnityEngine;

namespace ScpExpansion.Systems;

/// <summary>Model z pliku SCP-682-SL.</summary>
public static class Scp682Model
{
    public static ModelSpec CreateSpec(float size) => new("SCP-682", 3.0682f, Mathf.Clamp(size, 0.3f, 1.5f));
}
