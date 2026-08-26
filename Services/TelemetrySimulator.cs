using System;
using System.Collections.Generic;
using System.Text;
using SharpPcap;
using SharpPcap.LibPcap;

namespace Telemetry_Simulator.Services
{
    public class TelemetrySimulator
    {
        public void StartSimulation(LibPcapLiveDevice device, List<string> pcapFiles)
        {
            int totalBytes = 0;
            int totalPackets = 0;

            // First pass: open each file one at a time, sum its packets' byte lengths, then close it
            // (via the using block) before moving to the next file, so its data isn't held in memory.
            foreach (string filePath in pcapFiles)
            {
                using CaptureFileReaderDevice sizingReader = new CaptureFileReaderDevice(filePath);
                sizingReader.Open();

                PacketCapture sizingCapture;
                while (sizingReader.GetNextPacket(out sizingCapture) == GetPacketStatus.PacketRead)
                {
                    totalBytes += sizingCapture.Data.Length;
                    totalPackets++;
                }
            }

            if (totalPackets == 0)
            {
                Console.WriteLine("No packets found across the given files.");
                return;
            }

            Console.WriteLine($"Found {totalPackets} packet(s) totaling {totalBytes} byte(s) across all files.");

            // SendQueue's internal record overhead (its own header per packet) means the raw
            // payload byte total isn't quite enough headroom; pad generously to be safe.
            SendQueue queue = new SendQueue(totalBytes + (totalPackets * 32));

            // Second pass: same one-file-at-a-time discipline, this time actually enqueuing each
            // packet. Each reader is disposed at the end of its iteration before the next file opens,
            // so only the current file's packets are in memory — already-enqueued packets live inside
            // the SendQueue's own buffer, not in any per-file collection we're holding onto.
            foreach (string filePath in pcapFiles)
            {
                using CaptureFileReaderDevice reader = new CaptureFileReaderDevice(filePath);
                reader.Open();

                PacketCapture capture;
                while (reader.GetNextPacket(out capture) == GetPacketStatus.PacketRead)
                {
                    RawCapture rawPacket = capture.GetPacket();

                    if (!queue.Add(rawPacket))
                    {
                        Console.WriteLine("Error: send queue capacity exceeded unexpectedly. Aborting.");
                        return;
                    }
                }

                // reader (and this file's captured data) is disposed here, before the next file opens.
            }

            Console.WriteLine("Transmitting...");

            // Synced mode replays packets spaced according to their original pcap timestamps,
            // now applied across the entire multi-file stream rather than resetting per file.
            int result = queue.Transmit(device, SendQueueTransmitModes.Synchronized);

            Console.WriteLine($"Sent {totalPackets} packet(s), {result} byte(s) transmitted.");
        }
    }
}
