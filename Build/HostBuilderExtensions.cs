using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Telemetry_Simulator.Config;
using Telemetry_Simulator.Services.Abstractions;
using Telemetry_Simulator.Services.Implementations;

namespace Telemetry_Simulator.Build
{
    public static class HostBuilderExtensions
    {
        public static void AddAppServices(this IHostApplicationBuilder builder)
        {
            builder.Services.Configure<ModeConfig>
                (builder.Configuration.GetSection(nameof(ModeConfig)));

            builder.Services.Configure<FolderConfig>
                (builder.Configuration.GetSection(nameof(FolderConfig)));

            builder.Services.Configure<CaptureDeviceConfig>
                (builder.Configuration.GetSection(nameof(CaptureDeviceConfig)));

            builder.Services.AddSingleton<ICaptureDeviceService, CaptureDeviceService>();
            builder.Services.AddSingleton<IFileHandler, FileHandler>();
            builder.Services.AddSingleton<ICountingLogger, CountingLogger>();
            builder.Services.AddSingleton<ITelemetrySimulator, TelemetrySimulator>();

            builder.Services.AddHostedService<App>();
        }
    }
}
