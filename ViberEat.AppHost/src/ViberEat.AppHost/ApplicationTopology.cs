internal static class ApplicationTopology
{
    internal static void Configure(IDistributedApplicationBuilder builder)
    {
        var postgres = builder.AddPostgres("postgres").WithImage("postgres", "18").WithDataVolume();
    }
}
