using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using SharpPcap;
using SharpPcap.LibPcap;

namespace Telemetry_Simulator.Services
{
    public class TelemetrySimulator
    {
        private Stopwatch stopwatch = null!;
        private TimeSpan initialTime;
        private bool firstPacket;

        public void StartSimulation(LibPcapLiveDevice device, List<string> pcapFiles)
        {
            stopwatch = new Stopwatch();
            initialTime = default;
            firstPacket = true;

            foreach (string filePath in pcapFiles)
            {
                using CaptureFileReaderDevice reader = new CaptureFileReaderDevice(filePath);
                reader.Open();

                Console.WriteLine($"Handling file {filePath}");

                HandleFile(reader, device);
            }
        }

        private void HandleFile(CaptureFileReaderDevice reader, LibPcapLiveDevice device)
        {
            PacketCapture packetCapture;
            while (reader.GetNextPacket(out packetCapture) == GetPacketStatus.PacketRead)
            {
                RawCapture packet = packetCapture.GetPacket();
                TimeSpan timeSpan = TimeSpan.FromTicks(packet.Timeval.Date.Ticks);

                if (firstPacket)
                {
                    initialTime = timeSpan;
                    stopwatch.Start();
                    firstPacket = false;
                }

                TimeSpan timeToElapse = timeSpan - initialTime;
                WaitForSend(timeToElapse);

                Console.WriteLine($"Device: {device.Description}");

                Console.WriteLine($"Packet: {packet.Data}");

                device.SendPacket(packet.Data);
            }
        }

        private void WaitForSend(TimeSpan timeToElapse)
        {
            TimeSpan remainingTime = timeToElapse - stopwatch.Elapsed;

            if (remainingTime <= TimeSpan.Zero)
            {
                return;
            }

            if (remainingTime > TimeSpan.FromMilliseconds(2))
            {
                Thread.Sleep(remainingTime - TimeSpan.FromMilliseconds(2));
            }

            while (stopwatch.Elapsed < remainingTime)
            {
                Thread.SpinWait(50);
            }
        }
    }
}