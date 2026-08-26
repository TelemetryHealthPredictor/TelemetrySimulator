using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SharpPcap;
using SharpPcap.LibPcap;
using Telemetry_Simulator.Config;
using Telemetry_Simulator.Services;

namespace Telemetry_Simulator;

internal class Program
{
    static void Main(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

        builder.Services.Configure<FolderConfig>(builder.Configuration.GetSection(nameof(FolderConfig)));
        builder.Services.AddSingleton<FileHandler>();

        builder.Services.Configure<CaptureDeviceConfig>(builder.Configuration.GetSection(nameof(CaptureDeviceConfig)));
        builder.Services.AddSingleton<CaptureDeviceService>();

        builder.Services.AddSingleton<TelemetrySimulator>();

        IHost host = builder.Build();

        FileHandler fileHandler = host.Services.GetRequiredService<FileHandler>();
        CaptureDeviceService deviceService = host.Services.GetRequiredService<CaptureDeviceService>();
        TelemetrySimulator telemetrySimulator = host.Services.GetRequiredService<TelemetrySimulator>();

        List<string> pcapFiles;
        LibPcapLiveDevice device;

        try
        {
            pcapFiles = fileHandler.GetFiles();
        }
        catch (FileLoadException ex)
        {
            Console.WriteLine(ex.Message);
            return;
        }

        try
        {
            device = deviceService.Device;
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
            return;
        }

        using (device)
        {
            device.Open(DeviceModes.Promiscuous);

            telemetrySimulator.StartSimulation(device, pcapFiles);
        }

        Console.WriteLine("\nDone. Press Enter to exit.");
        Console.ReadLine();
    }
}