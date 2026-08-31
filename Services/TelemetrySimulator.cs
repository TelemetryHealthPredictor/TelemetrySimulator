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
        private DateTime initialTime;
        private DateTime simStartTime;

        public async Task StartSimulation(LibPcapLiveDevice device, List<string> pcapFiles)
        {
            initialTime = FindInitialTime(pcapFiles[0]);
            simStartTime = DateTime.Now;

            foreach (string filePath in pcapFiles)
            {
                using CaptureFileReaderDevice reader = new CaptureFileReaderDevice(filePath);
                reader.Open();

                Console.WriteLine($"Handling file {filePath}");

                await HandleFile(reader, device);
            }
        }

        private async Task HandleFile(CaptureFileReaderDevice reader, LibPcapLiveDevice device)
        {
            PacketCapture packetCapture;

            while (reader.GetNextPacket(out packetCapture) == GetPacketStatus.PacketRead)
            {
                RawCapture packet = packetCapture.GetPacket();

                DateTime curPacketTime = packet.Timeval.Date;

                await WaitForSend(curPacketTime);

                Console.WriteLine($"Device: {device.Description}");

                Console.WriteLine($"Packet: {packet.Data}");

                device.SendPacket(packet.Data);
            }
        }

        private async Task WaitForSend(DateTime curPacketTime)
        {
            TimeSpan timeToElapse = curPacketTime - initialTime;
            TimeSpan elapsedTime = DateTime.Now - simStartTime;
            TimeSpan remainingTime = timeToElapse - elapsedTime;

            if (remainingTime <= TimeSpan.Zero)
            {
                return;
            }

            await Task.Delay(remainingTime);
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