internal static class ApplicationTopology
{
    internal static void Configure(IDistributedApplicationBuilder builder)
    {
        var postgres = builder.AddPostgres("postgres").WithImage("postgres", "18").WithDataVolume();
        var gateways = builder.AddApi(postgres, "checkout-gateways-api", "ViberEat.CheckoutSystem.Gateways", "checkout_gateways");
        var communications = builder.AddApi(postgres, "communications-api", "VibeEat.Communications", "communications");
        var referential = builder.AddApi(postgres, "referential-api", "ViberEat.Referential", "referential");
        var eatersApi = builder.AddApi(postgres, "viber-eaters-api", "ViberEat.Eaters", "eaters");
        var adminApi = builder.AddApi(postgres, "admin-api", "ViberEaters.Admin", "administration");
        var emailsApi = builder.AddApi(postgres, "emails-api", "ViberEat.Emails", "emails");
        var fooApi = builder.AddApi(postgres, "foo-food-api", "FooFood", "foo_food");
        var kixApi = builder.AddApi(postgres, "kix-food-api", "KixFood", "kix_food");
        var barApi = builder.AddApi(postgres, "bar-food-api", "BarFood", "bar_food");
        builder.AddWorker("orchestrator", "ViberEaters.Orchestrator", referential, gateways, communications);
        builder.AddWorker("checkout-events", "ViberEat.CheckoutSystemEvents", referential);

        var eaters = builder.AddVite("vibereat-app", eatersApi, "VIBER_EATERS_API_PROXY_TARGET");
        eatersApi.WithExternalHttpEndpoints().PublishWithContainerFiles(eaters, "wwwroot");
        var admin = builder.AddNextJsApp("vibereat-admin-app", "../../../vibereat-admin-app")
            .WithReference(adminApi).WaitFor(adminApi).WithEnvironment("ADMIN_API_URL", adminApi.GetEndpoint("http"))
            .WithOtlpExporter(OtlpProtocol.HttpProtobuf);
        var inbox = builder.AddVite("vibereat-emails-app", emailsApi);
        var foo = builder.AddVite("foo-food-app", fooApi);
        var kix = builder.AddVite("kix-food-app", kixApi);
        var bar = builder.AddVite("bar-food-app", barApi);

        if (builder.ExecutionContext.IsRunMode)
        {
            var authorities = new LocalAuthorities(builder, postgres);
            var central = authorities.AddServer("ViberEatAuthority", "vibereat_authority", 8511);
            var vendors = authorities.AddServer("CheckoutSystemAuthority", "checkout_authority", 8513);
            var consumers = authorities.AddRealm(central, "consumers", "viber-consumer", "viber-consumer", eatersApi, eaters, 5173);
            var admins = authorities.AddRealm(central, "admins", "viber-admin", "viber-admin", adminApi, admin, 5175);
            authorities.AddRealm(central, "emails", "vibereat-emails-web", "vibereat-emails", emailsApi, inbox, 5174, consumers, admins);
            authorities.AddRealm(vendors, "FooFood", "foofood-spa", "foofood-spa", fooApi, foo, 5176);
            authorities.AddRealm(vendors, "KixFood", "kixfood-spa", "kixfood-spa", kixApi, kix, 5177);
            authorities.AddRealm(vendors, "BarFood", "barfood-spa", "barfood-spa", barApi, bar, 5178);
            authorities.Render();
        }
    }
}
