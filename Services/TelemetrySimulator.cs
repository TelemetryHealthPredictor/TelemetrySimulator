using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;
using SharpPcap;
using SharpPcap.LibPcap;
using Telemetry_Simulator.Config;

namespace Telemetry_Simulator.Services
{
    public class TelemetrySimulator
    {
        private DateTime initialTime;
        private DateTime simStartTime;

        private readonly bool _offlineModeOn;

        private int count;

        public TelemetrySimulator(IOptions<ModeConfig> modeOptions)
        {
            _offlineModeOn = modeOptions.Value.OfflineModeOn;
        }

        public async Task StartSimulation(LibPcapLiveDevice device, List<string> pcapFiles)
        {
            foreach (string filePath in pcapFiles)
            {
                Console.WriteLine($"Handling file {filePath}");

                await SimulateFile(device, filePath);
            }
        }

        private async Task SimulateFile(LibPcapLiveDevice device, string filePath)
        {
            count = 1;
            initialTime = FindInitialTime(filePath);
            simStartTime = DateTime.Now;

            using CaptureFileReaderDevice reader = new CaptureFileReaderDevice(filePath);
            reader.Open();

            await HandleFile(reader, device);
        }

        private async Task HandleFile(CaptureFileReaderDevice reader, LibPcapLiveDevice device)
        {
            PacketCapture packetCapture;

            while (reader.GetNextPacket(out packetCapture) == GetPacketStatus.PacketRead)
            {
                RawCapture packet = packetCapture.GetPacket();

                DateTime curPacketTime = packet.Timeval.Date;

                if (!_offlineModeOn)
                {
                    await WaitForSend(curPacketTime);
                }

                Console.WriteLine($"Packet {count++}");

                device.SendPacket(packet.Data);
            }
        }

        private Task WaitForSend(DateTime curPacketTime)
        {
            TimeSpan timeToElapse = curPacketTime - initialTime;
            TimeSpan elapsedTime = DateTime.Now - simStartTime;
            TimeSpan remainingTime = timeToElapse - elapsedTime;

            if (remainingTime <= TimeSpan.Zero)
            {
                return Task.CompletedTask;
            }

            return Task.Delay(remainingTime);
        }

        private DateTime FindInitialTime(string firstFile)
        {
            using CaptureFileReaderDevice reader = new CaptureFileReaderDevice(firstFile);
            reader.Open();

            PacketCapture packetCapture;
            reader.GetNextPacket(out packetCapture);

            RawCapture packet = packetCapture.GetPacket();

            return packet.Timeval.Date;
        }
    }
}