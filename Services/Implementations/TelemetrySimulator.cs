using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;
using SharpPcap;
using SharpPcap.LibPcap;
using Telemetry_Simulator.Config;
using Telemetry_Simulator.Services.Abstractions;

namespace Telemetry_Simulator.Services.Implementations
{
    public class TelemetrySimulator : ITelemetrySimulator
    {
        private DateTime initialTime;
        private DateTime simStartTime;

        private readonly bool _offlineModeOn;
        private readonly ICountingLogger _countingLogger;

        public TelemetrySimulator(IOptions<ModeConfig> modeOptions, ICountingLogger countingLogger)
        {
            _countingLogger = countingLogger;
            _offlineModeOn = modeOptions.Value.OfflineModeOn;
        }

        public async Task StartSimulation(LibPcapLiveDevice device, List<string> pcapFiles, CancellationToken ct)
        {
            foreach (string filePath in pcapFiles)
            {
                _countingLogger.NewFile(filePath);

                await SimulateFile(device, filePath, ct);
            }
        }

        private async Task SimulateFile(LibPcapLiveDevice device, string filePath, CancellationToken ct)
        {
            initialTime = FindInitialTime(filePath);
            simStartTime = DateTime.Now;

            using CaptureFileReaderDevice reader = new(filePath);
            reader.Open();

            await HandleFile(reader, device, ct);
        }

        private async Task HandleFile(CaptureFileReaderDevice reader, LibPcapLiveDevice device, CancellationToken ct)
        {
            while (reader.GetNextPacket(out PacketCapture packetCapture) == GetPacketStatus.PacketRead)
            {
                ct.ThrowIfCancellationRequested();

                RawCapture packet = packetCapture.GetPacket();

                DateTime curPacketTime = packet.Timeval.Date;

                if (!_offlineModeOn)
                {
                    await WaitForSend(curPacketTime, ct);
                }

                _countingLogger.LogPacket();

                device.SendPacket(packet.Data);
            }
        }

        private Task WaitForSend(DateTime curPacketTime, CancellationToken ct)
        {
            TimeSpan timeToElapse = curPacketTime - initialTime;
            TimeSpan elapsedTime = DateTime.Now - simStartTime;
            TimeSpan remainingTime = timeToElapse - elapsedTime;

            if (remainingTime <= TimeSpan.Zero)
            {
                return Task.CompletedTask;
            }

            return Task.Delay(remainingTime, ct);
        }

        private static DateTime FindInitialTime(string firstFile)
        {
            using CaptureFileReaderDevice reader = new(firstFile);
            reader.Open();

            reader.GetNextPacket(out PacketCapture packetCapture);

            RawCapture packet = packetCapture.GetPacket();

            return packet.Timeval.Date;
        }
    }
}