namespace ScpExpansion.Systems;

/// <summary>Model z pliku SCP-966-SL.</summary>
public static class Scp966Model
{
    private const float Mark = 3.0966f;

    public static ModelSpec Spec { get; } = new("SCP-966", Mark, Mark);
}
