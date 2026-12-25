using SharpPcap.LibPcap;

namespace Telemetry_Simulator.Services.Abstractions
{
    public interface ITelemetrySimulator
    {
        Task StartSimulation(LibPcapLiveDevice device, List<string> pcapFiles, CancellationToken ct);
    }
}
