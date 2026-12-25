using Microsoft.Extensions.Logging;
using Telemetry_Simulator.Services.Abstractions;

namespace Telemetry_Simulator.Services.Implementations
{
    public class CountingLogger : ICountingLogger
    {
        private readonly ILogger<CountingLogger> _logger;

        private int _count;

        public CountingLogger(ILogger<CountingLogger> logger)
        {
            _logger = logger;
        }

        public void NewFile(string filePath)
        {
            _count = 0;

            _logger.LogInformation("Handling file {FilePath}", filePath);
        }

        public void LogPacket()
        {
            _count++;

            _logger.LogInformation("Packet {PacketNumber}", _count);
        }
    }
}
