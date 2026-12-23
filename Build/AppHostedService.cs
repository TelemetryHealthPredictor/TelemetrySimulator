using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Hosting;
using SharpPcap;
using SharpPcap.LibPcap;
using Telemetry_Simulator.Services;

namespace Telemetry_Simulator.Build
{
    public class AppHostedService : BackgroundService
    {
        private readonly FileHandler fileHandler;
        private readonly CaptureDeviceService deviceService;
        private readonly TelemetrySimulator telemetrySimulator;
        private readonly IHostApplicationLifetime _lifetime;

        public AppHostedService
        (
            FileHandler fileHandler,
            CaptureDeviceService deviceService,
            TelemetrySimulator telemetrySimulator,
            IHostApplicationLifetime lifetime
        )
        {
            this.fileHandler = fileHandler;
            this.deviceService = deviceService;
            this.telemetrySimulator = telemetrySimulator;
            _lifetime = lifetime;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            List<string> pcapFiles;
            LibPcapLiveDevice device;

            pcapFiles = fileHandler.GetFiles();

            device = deviceService.Device;

            using (device)
            {
                device.Open(DeviceModes.Promiscuous);

                await telemetrySimulator.StartSimulation(device, pcapFiles);
            }

            _lifetime.StopApplication();
        }
    }
}
