internal static class ApplicationTopology
{
    internal static void Configure(IDistributedApplicationBuilder builder)
    {
        var postgres = builder.AddPostgres("postgres").WithImage("postgres", "18").WithDataVolume();
        var gateways = builder.AddApi(postgres, "checkout-gateways-api", "ViberEat.CheckoutSystem.Gateways", "checkout_gateways");
    }
}
