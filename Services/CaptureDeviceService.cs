using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Options;
using SharpPcap;
using SharpPcap.LibPcap;
using Telemetry_Simulator.Config;

namespace Telemetry_Simulator.Services
{
    public class CaptureDeviceService
    {
        private readonly string CaptureDeviceDescription;

        public LibPcapLiveDevice Device
        {
            get
            {
                LibPcapLiveDeviceList devices = LibPcapLiveDeviceList.Instance;

                if (devices.Count == 0)
                {
                    throw new Exception("No capture-capable network devices found.");
                }

                return GetDeviceByDescription(devices);
            }
        }

        public CaptureDeviceService(IOptions<CaptureDeviceConfig> options)
        {
            CaptureDeviceDescription = options.Value.DeviceDesc;
        }

        private LibPcapLiveDevice GetDeviceByDescription(LibPcapLiveDeviceList devices)
        {
            LibPcapLiveDevice? device = null;

            foreach (LibPcapLiveDevice d in devices)
            {
                if (d.Description == CaptureDeviceDescription)
                {
                    device = d;
                }
            }

            if (device == null)
            {
                throw new Exception("Correct capture device not found.");
            }

            return device;
        }
    }
}
