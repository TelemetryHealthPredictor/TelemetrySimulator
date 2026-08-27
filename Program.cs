using Microsoft.Extensions.Hosting;
using Telemetry_Simulator.Build;

namespace Telemetry_Simulator;

internal class Program
{
    static async Task Main(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

        builder.AddAppServices();

        IHost host = builder.Build();

        await host.RunAsync();
    }
}