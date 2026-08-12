using System;
using System.Collections.Generic;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// Converts scenario assets into strongly typed exercise connections.
    /// This parser is designed to be reusable from future AI-based scenario generators.
    /// </summary>
    public static class ScenarioConnectionParser
    {
        private static readonly Dictionary<string, DeviceType> DeviceAliases = new Dictionary<string, DeviceType>
        {
            { "sc", DeviceType.SC },
            { "splitter", DeviceType.SC },
            { "onu", DeviceType.ONU },
            { "router", DeviceType.Router },
            { "wifirouter", DeviceType.Router },
            { "wifi", DeviceType.Router },
            { "pc", DeviceType.PC },
            { "laptop", DeviceType.PC },
            { "fibercable", DeviceType.FiberCable },
            { "opticalcable", DeviceType.FiberCable },
            { "lancable", DeviceType.LANCable }
        };

        private static readonly Dictionary<string, PortType> PortAliases = new Dictionary<string, PortType>
        {
            { "fiber", PortType.OpticalFiber },
            { "opticalfiber", PortType.OpticalFiber },
            { "optical", PortType.OpticalFiber },
            { "uni", PortType.UNI },
            { "wan", PortType.WAN },
            { "lan", PortType.LAN1 },
            { "lan1", PortType.LAN1 },
            { "lan2", PortType.LAN2 },
            { "lan3", PortType.LAN3 }
        };

        public static bool TryConvert(
            TargetConnectionData data,
            out NetworkExerciseManager.TargetConnection targetConnection,
            out string errorMessage)
        {
            targetConnection = null;
            errorMessage = string.Empty;

            if (data == null)
            {
                errorMessage = "Connection data is null.";
                return false;
            }

            if (!TryParseDeviceType(data.DeviceA, out DeviceType deviceA))
            {
                errorMessage = $"Unknown device: {data.DeviceA}";
                return false;
            }

            if (!TryParseDeviceType(data.DeviceB, out DeviceType deviceB))
            {
                errorMessage = $"Unknown device: {data.DeviceB}";
                return false;
            }

            if (!TryParsePortType(data.PortA, out PortType portA))
            {
                errorMessage = $"Unknown port: {data.PortA}";
                return false;
            }

            if (!TryParsePortType(data.PortB, out PortType portB))
            {
                errorMessage = $"Unknown port: {data.PortB}";
                return false;
            }

            targetConnection = new NetworkExerciseManager.TargetConnection
            {
                device1 = deviceA,
                port1 = portA,
                device2 = deviceB,
                port2 = portB,
                cableType = data.CableType
            };

            return true;
        }

        public static bool TryConvert(
            ScenarioConnectionDefinition data,
            IReadOnlyDictionary<string, ScenarioDeviceData> devicesById,
            out NetworkExerciseManager.TargetConnection targetConnection,
            out string errorMessage)
        {
            targetConnection = null;
            errorMessage = string.Empty;

            if (data == null)
            {
                errorMessage = "Structured connection data is null.";
                return false;
            }

            if (devicesById == null)
            {
                errorMessage = "Device lookup is missing.";
                return false;
            }

            if (!TryResolveStructuredDeviceType(data.DeviceAId, devicesById, out DeviceType deviceA, out errorMessage))
            {
                return false;
            }

            if (!TryResolveStructuredDeviceType(data.DeviceBId, devicesById, out DeviceType deviceB, out errorMessage))
            {
                return false;
            }

            if (!TryParsePortType(data.PortAId, out PortType portA))
            {
                errorMessage = $"Unknown port: {data.PortAId}";
                return false;
            }

            if (!TryParsePortType(data.PortBId, out PortType portB))
            {
                errorMessage = $"Unknown port: {data.PortBId}";
                return false;
            }

            targetConnection = new NetworkExerciseManager.TargetConnection
            {
                device1 = deviceA,
                port1 = portA,
                device2 = deviceB,
                port2 = portB,
                cableType = data.CableType
            };

            return true;
        }

        public static Dictionary<string, ScenarioDeviceData> BuildDeviceLookup(ScenarioDeviceData[] devices)
        {
            var lookup = new Dictionary<string, ScenarioDeviceData>(StringComparer.OrdinalIgnoreCase);
            if (devices == null)
            {
                return lookup;
            }

            foreach (ScenarioDeviceData device in devices)
            {
                if (device == null || string.IsNullOrWhiteSpace(device.DeviceId))
                {
                    continue;
                }

                lookup[device.DeviceId.Trim()] = device;
            }

            return lookup;
        }

        public static bool TryParseDeviceType(string value, out DeviceType deviceType)
        {
            string normalized = Normalize(value);
            if (Enum.TryParse(normalized, true, out deviceType))
            {
                return true;
            }

            return DeviceAliases.TryGetValue(normalized, out deviceType);
        }

        public static bool TryParsePortType(string value, out PortType portType)
        {
            string normalized = Normalize(value);
            if (Enum.TryParse(normalized, true, out portType))
            {
                return true;
            }

            return PortAliases.TryGetValue(normalized, out portType);
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return value.Trim().Replace(" ", string.Empty).Replace("-", string.Empty).Replace("_", string.Empty);
        }

        private static bool TryResolveStructuredDeviceType(
            string deviceId,
            IReadOnlyDictionary<string, ScenarioDeviceData> devicesById,
            out DeviceType deviceType,
            out string errorMessage)
        {
            deviceType = DeviceType.None;
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(deviceId))
            {
                errorMessage = "Structured device ID is empty.";
                return false;
            }

            if (!devicesById.TryGetValue(deviceId.Trim(), out ScenarioDeviceData deviceData) || deviceData == null)
            {
                errorMessage = $"Unknown structured device ID: {deviceId}";
                return false;
            }

            deviceType = deviceData.DeviceType;
            if (deviceType == DeviceType.None)
            {
                errorMessage = $"Structured device '{deviceId}' does not define a valid DeviceType.";
                return false;
            }

            return true;
        }
    }
}
