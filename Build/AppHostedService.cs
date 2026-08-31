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

        public AppHostedService(
            FileHandler fileHandler,
            CaptureDeviceService deviceService,
            TelemetrySimulator telemetrySimulator)
        {
            this.fileHandler = fileHandler;
            this.deviceService = deviceService;
            this.telemetrySimulator = telemetrySimulator;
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

                _ = telemetrySimulator.StartSimulation(device, pcapFiles);
            }

            Console.WriteLine("\nDone. Press Enter to exit.");
            Console.ReadLine();
        }
    }
}