// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.OpenTelemetry.for_OpenTelemetryExtensions;

public class when_receiving_remote_trace_context : given.a_configured_environment
{
    const string RemoteParent = "00-00000000000000000000000000000001-0000000000000002-01";

    [Theory]
    [InlineData(null, false, false, true)]
    [InlineData("none", false, false, false)]
    [InlineData("none", false, true, true)]
    [InlineData("none", true, false, false)]
    async Task should_follow_the_hosts_ingress_policy(string? propagators, bool deferred, bool applicationOverride, bool propagates)
    {
        Environment.SetEnvironmentVariable("OTEL_PROPAGATORS", deferred ? null : propagators);
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["OTEL_TRACES_SAMPLER"] = "parentbased_always_off";
        if (applicationOverride)
        {
            builder.Services.AddSingleton(DistributedContextPropagator.CreateNoOutputPropagator());
        }

        if (deferred)
        {
            builder.Services.AddOpenTelemetry().WithCratis();
            builder.Configuration["OTEL_PROPAGATORS"] = propagators;
        }
        else
        {
            builder.AddCratisOpenTelemetry();
        }

        await using var app = builder.Build();
        app.Run(context =>
        {
            var activity = context.Features.Get<IHttpActivityFeature>()!.Activity;
            context.Response.Headers["observed-parent"] = activity.ParentId ?? "absent";
            context.Response.Headers["observed-sampled"] = activity.Recorded.ToString();
            context.Response.Headers["observed-baggage"] = activity.GetBaggageItem("request-origin") ?? "absent";
            return Task.CompletedTask;
        });
        var cancellation = TestContext.Current.CancellationToken;
        await app.StartAsync(cancellation);
        var response = await app.GetTestServer().SendAsync(
            context =>
            {
                context.Request.Path = "/orders";
                context.Request.Headers.TraceParent = RemoteParent;
                context.Request.Headers.Baggage = "request-origin=remote";
            },
            cancellation);

        response.Response.Headers["observed-parent"].ToString().ShouldEqual(propagates ? RemoteParent : "absent");
        response.Response.Headers["observed-sampled"].ToString().ShouldEqual(propagates.ToString());
        response.Response.Headers["observed-baggage"].ToString().ShouldEqual(propagates ? "remote" : "absent");
    }
}
