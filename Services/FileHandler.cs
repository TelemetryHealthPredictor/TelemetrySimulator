using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Options;
using Telemetry_Simulator.Config;

namespace Telemetry_Simulator.Services
{
    public class FileHandler
    {
        private readonly string folderPath;

        public FileHandler(IOptions<FolderConfig> options)
        {
            folderPath = options.Value.FolderPath;
        }

        public List<string> GetFiles()
        {
            List<string> pcapFiles = Directory.GetFiles(folderPath, "*.pcap*")
                .OrderBy(f => long.Parse(Path.GetFileNameWithoutExtension(f)))
                .ToList();

            if (pcapFiles.Count == 0)
            {
                throw new FileLoadException("No PCAP files found in current folder.");
            }

            return pcapFiles;
        }
    }
}
