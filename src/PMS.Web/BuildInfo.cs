namespace PMS.Web;

public static class BuildInfo
{
    public static readonly string Stamp =
        typeof(BuildInfo).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
            .Cast<System.Reflection.AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "BuildTimestamp")?.Value
        ?? "dev";
}
