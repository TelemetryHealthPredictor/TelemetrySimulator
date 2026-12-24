using SharpPcap.LibPcap;

namespace Telemetry_Simulator.Services.Abstractions
{
    public interface ICaptureDeviceService
    {
        LibPcapLiveDevice Device { get; }
    }
}
