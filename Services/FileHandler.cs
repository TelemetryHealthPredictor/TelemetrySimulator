using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Options;
using Telemetry_Simulator.Config;

namespace Telemetry_Simulator.Services
{
    public class FileHandler
    {
        private readonly string filePath;

        public FileHandler(IOptions<FileConfig> options)
        {
            filePath = options.Value.FilePath;
        }

        public List<string> GetFiles()
        {
            List<string> pcapFiles = Directory.GetFiles(filePath, "*.pcap*")
                .OrderBy(f => int.Parse(Path.GetFileNameWithoutExtension(f)))
                .ToList();

            if (pcapFiles.Count == 0)
            {
                throw new FileLoadException("No PCAP files found in current folder.");
            }

            return pcapFiles;
        }
    }
}
