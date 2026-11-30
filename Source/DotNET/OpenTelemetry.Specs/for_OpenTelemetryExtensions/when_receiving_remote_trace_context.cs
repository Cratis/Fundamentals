// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Cratis.OpenTelemetry.for_OpenTelemetryExtensions;

public class when_receiving_remote_trace_context : given.a_configured_environment
{
    const string RemoteParent = "00-00000000000000000000000000000001-0000000000000002-01";

    [Theory]
    [InlineData(null, true, true)]
    [InlineData("none", false, false)]
    [InlineData("tracecontext", true, false)]
    [InlineData("baggage", false, true)]
    [InlineData("b3", false, false)]
    [InlineData(" Baggage, TraceContext ", true, true)]
    [InlineData("tracecontext,none,baggage", false, false)]
    async Task should_extract_only_configured_context(string? propagators, bool traceContext, bool baggage)
    {
        Environment.SetEnvironmentVariable("OTEL_PROPAGATORS", propagators);
        var builder = CreateWebBuilder();
        builder.AddCratisOpenTelemetry();
        await using var app = builder.Build();
        app.Run(ObserveActivity);

        await AssertIngress(app, app.GetTestServer, traceContext, baggage);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    async Task should_apply_configuration_added_after_registration(bool deferred)
    {
        var builder = CreateWebBuilder();
        if (deferred)
        {
            builder.Services.AddOpenTelemetry().WithCratis();
        }
        else
        {
            builder.AddCratisOpenTelemetry();
        }

        builder.Configuration["OTEL_PROPAGATORS"] = "none";
        await using var app = builder.Build();
        app.Run(ObserveActivity);

        await AssertIngress(app, app.GetTestServer, traceContext: false, baggage: false);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    async Task should_avoid_replacing_the_application_propagator(bool registerBeforeCratis)
    {
        Environment.SetEnvironmentVariable("OTEL_PROPAGATORS", "none");
        var builder = CreateWebBuilder();
        var propagator = DistributedContextPropagator.CreateNoOutputPropagator();
        if (registerBeforeCratis)
        {
            builder.Services.AddSingleton(propagator);
        }

        builder.AddCratisOpenTelemetry();
        if (!registerBeforeCratis)
        {
            builder.Services.AddSingleton(propagator);
        }

        await using var app = builder.Build();
        app.Run(ObserveActivity);

        await AssertIngress(app, app.GetTestServer, traceContext: true, baggage: true);
    }

    [Theory]
    [InlineData(false, "none", false)]
    [InlineData(true, "none", false)]
    [InlineData(false, "baggage", true)]
    [InlineData(true, "baggage", true)]
    async Task should_apply_generic_host_policy_in_either_registration_order(bool registerBeforeWebHost, string propagators, bool baggage)
    {
        Environment.SetEnvironmentVariable("OTEL_PROPAGATORS", propagators);
        Environment.SetEnvironmentVariable("OTEL_TRACES_SAMPLER", "parentbased_always_off");
        var builder = Host.CreateDefaultBuilder();
        if (registerBeforeWebHost)
        {
            builder.ConfigureServices(services => services.AddOpenTelemetry().WithCratis());
        }

        builder.ConfigureWebHost(web => web.UseTestServer().Configure(app => app.Run(ObserveActivity)));
        if (!registerBeforeWebHost)
        {
            builder.ConfigureServices(services => services.AddOpenTelemetry().WithCratis());
        }

        using var host = builder.Build();
        await AssertIngress(host, host.GetTestServer, traceContext: false, baggage);
    }

    [Theory]
    [InlineData("none", false)]
    [InlineData("tracecontext,none", false)]
    [InlineData("baggage", true)]
    [InlineData("b3", true)]
    async Task should_inject_through_the_host_propagator_only_when_propagation_is_on(string propagators, bool inject)
    {
        Environment.SetEnvironmentVariable("OTEL_PROPAGATORS", propagators);
        var builder = CreateWebBuilder();
        builder.AddCratisOpenTelemetry();
        await using var app = builder.Build();
        var propagator = app.Services.GetRequiredService<DistributedContextPropagator>();

        using var activity = new Activity("outbound").SetIdFormat(ActivityIdFormat.W3C).Start();
        activity.AddBaggage("request-origin", "local");
        var headers = new Dictionary<string, string>();
        propagator.Inject(activity, headers, (carrier, name, value) => ((Dictionary<string, string>)carrier!)[name] = value);

        (headers.Count > 0).ShouldEqual(inject);
        (propagator.Fields.Count > 0).ShouldEqual(inject);
    }

    static WebApplicationBuilder CreateWebBuilder()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["OTEL_TRACES_SAMPLER"] = "parentbased_always_off";
        return builder;
    }

    static Task ObserveActivity(HttpContext context)
    {
        var activity = context.Features.Get<IHttpActivityFeature>()!.Activity;
        context.Response.Headers["observed-parent"] = activity.ParentId ?? "absent";
        context.Response.Headers["observed-sampled"] = activity.Recorded.ToString();
        context.Response.Headers["observed-baggage"] = activity.GetBaggageItem("request-origin") ?? "absent";
        return Task.CompletedTask;
    }

    static async Task AssertIngress(IHost host, Func<TestServer> getServer, bool traceContext, bool baggage)
    {
        var cancellation = TestContext.Current.CancellationToken;
        await host.StartAsync(cancellation);
        var response = await getServer().SendAsync(
            context =>
            {
                context.Request.Path = "/orders";
                context.Request.Headers.TraceParent = RemoteParent;
                context.Request.Headers.Baggage = "request-origin=remote";
            },
            cancellation);

        response.Response.Headers["observed-parent"].ToString().ShouldEqual(traceContext ? RemoteParent : "absent");
        response.Response.Headers["observed-sampled"].ToString().ShouldEqual(traceContext.ToString());
        response.Response.Headers["observed-baggage"].ToString().ShouldEqual(baggage ? "remote" : "absent");
    }
}
