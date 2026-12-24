using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Hosting;
using SharpPcap;
using SharpPcap.LibPcap;
using Telemetry_Simulator.Services.Abstractions;

namespace Telemetry_Simulator.Build
{
    public class App : BackgroundService
    {
        private readonly IFileHandler _fileHandler;
        private readonly ICaptureDeviceService _deviceService;
        private readonly ITelemetrySimulator _telemetrySimulator;
        private readonly IHostApplicationLifetime _lifetime;

        public App
        (
            IFileHandler fileHandler,
            ICaptureDeviceService deviceService,
            ITelemetrySimulator telemetrySimulator,
            IHostApplicationLifetime lifetime
        )
        {
            _fileHandler = fileHandler;
            _deviceService = deviceService;
            _telemetrySimulator = telemetrySimulator;
            _lifetime = lifetime;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await SimulateTelemetryAsync(stoppingToken);

            _lifetime.StopApplication();
        }

        private async Task SimulateTelemetryAsync(CancellationToken ct)
        {
            List<string> pcapFiles = _fileHandler.GetFiles();
            LibPcapLiveDevice device = _deviceService.Device;

            using (device)
            {
                device.Open(DeviceModes.Promiscuous);

                await _telemetrySimulator.StartSimulation(device, pcapFiles, ct);
            }
        }
    }
}
