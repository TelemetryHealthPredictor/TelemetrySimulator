namespace Telemetry_Simulator.Services.Abstractions
{
    public interface ICountingLogger
    {
        void NewFile(string filePath);

        void LogPacket();
    }
}
