using SharpPcap;
using SharpPcap.LibPcap;

namespace Telemetry_Simulator;

internal class Program
{
    private static void Main()
    {
        Console.Write("Enter path to folder containing PCAP files: ");
        string? folderPath = Console.ReadLine();

        while (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
        {
            Console.WriteLine("Enter path to folder containing PCAP files: ");
            folderPath = Console.ReadLine();
        }

        List<string> pcapFiles = Directory.GetFiles(folderPath, "*.pcap*").ToList();

        if (pcapFiles.Count == 0)
        {
            Console.WriteLine("No PCAP files found in the given folder.");
            return;
        }

        Console.WriteLine($"Found {pcapFiles.Count} PCAP file(s).");

        LibPcapLiveDeviceList devices = LibPcapLiveDeviceList.Instance;
        if (devices.Count == 0)
        {
            Console.WriteLine("No capture-capable network devices found.");
            return;
        }

        Console.WriteLine("\nAvailable devices:");
        for (int i = 0; i < devices.Count; i++)
        {
            Console.WriteLine($"  [{i}] {devices[i].Name} - {devices[i].Description}");
        }

        Console.Write("Select device index to send on: ");
        _ = int.TryParse(Console.ReadLine(), out int deviceIndex);

        while (deviceIndex < 0 || deviceIndex >= devices.Count)
        {
            Console.WriteLine("Invalid device selection.");
            Console.Write("Select device index to send on: ");
            _ = int.TryParse(Console.ReadLine(), out deviceIndex);
        }

        using LibPcapLiveDevice device = devices[deviceIndex];
        device.Open(DeviceModes.Promiscuous, 1000);

        Console.WriteLine($"\nSending on: {device.Name}\n");

        SendFiles(pcapFiles, device);

        Console.WriteLine("\nDone. Press Enter to exit.");
        Console.ReadLine();
    }

    /// <summary>
    /// Treats all given PCAP files as one continuous capture stream: reads every packet from
    /// every file (in file order, which matches chronological order per file), loads them all
    /// into a single SendQueue, and transmits once. Because timing is derived from each packet's
    /// original timestamp within one queue, gaps between the last packet of one file and the
    /// first packet of the next are preserved exactly as if it had never been split into files.
    ///
    /// Each file is opened, fully read, and closed before the next file is opened — so only one
    /// file's data is resident in memory at any given time. SendQueue's capacity must be fixed at
    /// construction, so a first pass (file-by-file, same "one file in memory" discipline) totals
    /// the exact byte count needed before the second pass actually enqueues the data.
    /// </summary>
    private static void SendFiles(List<string> filePaths, LibPcapLiveDevice device)
    {
        int totalBytes = 0;
        int totalPackets = 0;

        // First pass: open each file one at a time, sum its packets' byte lengths, then close it
        // (via the using block) before moving to the next file, so its data isn't held in memory.
        foreach (string filePath in filePaths)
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
        foreach (string filePath in filePaths)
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