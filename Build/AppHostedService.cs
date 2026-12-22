using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SharpPcap;
using SharpPcap.LibPcap;
using Telemetry_Simulator.Config;
using Telemetry_Simulator.Services;

namespace Telemetry_Simulator.Build
{
    public class AppHostedService : BackgroundService
    {
        private readonly string filePath;
        private readonly CaptureDeviceService deviceService;
        private readonly TelemetrySimulator telemetrySimulator;
        private readonly IHostApplicationLifetime _lifetime;

        public AppHostedService
        (
            CaptureDeviceService deviceService,
            TelemetrySimulator telemetrySimulator,
            IOptions<FileConfig> fileOptions,
            IHostApplicationLifetime lifetime
        )
        {
            this.deviceService = deviceService;
            this.telemetrySimulator = telemetrySimulator;
            filePath = fileOptions.Value.FilePath;
            _lifetime = lifetime;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            LibPcapLiveDevice device;

            device = deviceService.Device;

            using (device)
            {
                device.Open(DeviceModes.Promiscuous);

                await telemetrySimulator.StartSimulation(device, filePath);
            }

            _lifetime.StopApplication();
        }
    }
}