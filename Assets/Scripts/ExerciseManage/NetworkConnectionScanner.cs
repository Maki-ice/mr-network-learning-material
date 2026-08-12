using System.Collections.Generic;
using UnityEngine;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// Reads the physical port and cable state from scene components.
    /// </summary>
    public class NetworkConnectionScanner : MonoBehaviour
    {
        public List<NetworkExerciseManager.CurrentConnection> GetCurrentConnections(
            List<NetworkDeviceIdentity> devices)
        {
            return ScanAllConnections(devices).fullConnections;
        }

        public List<NetworkExerciseManager.PartialConnection> GetPartialConnections(
            List<NetworkDeviceIdentity> devices)
        {
            return ScanAllConnections(devices).partialConnections;
        }

        public (List<NetworkExerciseManager.CurrentConnection> fullConnections,
            List<NetworkExerciseManager.PartialConnection> partialConnections) ScanAllConnections(
                List<NetworkDeviceIdentity> devices)
        {
            var fullConnections = new List<NetworkExerciseManager.CurrentConnection>();
            var partialConnections = new List<NetworkExerciseManager.PartialConnection>();
            var processedCables = new HashSet<CableID>();

            if (devices == null)
            {
                Debug.LogWarning("[NetworkConnectionScanner] Device list is null.");
                return (fullConnections, partialConnections);
            }

            Debug.Log($"<color=cyan>[NetworkConnectionScanner] Scan start: devices.Count={devices.Count}</color>");

            foreach (NetworkDeviceIdentity device in devices)
            {
                if (device == null)
                {
                    continue;
                }

                Debug.Log($"<color=yellow>[NetworkConnectionScanner] Device: {device.deviceName}, ports.Count={device.ports.Count}</color>");

                foreach (NetworkPortIdentity port in device.ports)
                {
                    if (port == null)
                    {
                        Debug.Log("<color=red>[NetworkConnectionScanner] Port is null.</color>");
                        continue;
                    }

                    if (port.linkedSnapZone == null)
                    {
                        Debug.Log($"<color=red>[NetworkConnectionScanner] {device.deviceName}.{port.portType}: linkedSnapZone is null.</color>");
                        continue;
                    }

                    if (port.linkedSnapZone.CurrentGrabbable == null)
                    {
                        Debug.Log($"<color=gray>[NetworkConnectionScanner] {device.deviceName}.{port.portType}: no connector.</color>");
                        continue;
                    }

                    GameObject pluggedObj = port.linkedSnapZone.CurrentGrabbable.gameObject;
                    CableConnectorIdentity connector = pluggedObj.GetComponent<CableConnectorIdentity>();

                    if (connector == null || connector.parentCable == null)
                    {
                        Debug.Log($"<color=red>[NetworkConnectionScanner] {device.deviceName}.{port.portType}: CableConnectorIdentity is missing.</color>");
                        continue;
                    }

                    CableID cableId = connector.parentCable.cableId;
                    if (processedCables.Contains(cableId))
                    {
                        continue;
                    }

                    NetworkPortIdentity otherPort = FindOtherEndOfCable(connector.parentCable, pluggedObj, port, devices);
                    if (otherPort != null)
                    {
                        fullConnections.Add(new NetworkExerciseManager.CurrentConnection
                        {
                            portA = port,
                            portB = otherPort,
                            cableType = connector.parentCable.cableType
                        });

                        Debug.Log($"<color=green>[NetworkConnectionScanner] Full: {port.parentDeviceName}.{port.portType} <-> {otherPort.parentDeviceName}.{otherPort.portType} ({connector.parentCable.cableType})</color>");
                    }
                    else
                    {
                        partialConnections.Add(new NetworkExerciseManager.PartialConnection
                        {
                            connectedPort = port,
                            cableType = connector.parentCable.cableType,
                            cableId = cableId
                        });

                        Debug.Log($"<color=orange>[NetworkConnectionScanner] Partial: {port.parentDeviceName}.{port.portType} ({connector.parentCable.cableType})</color>");
                    }

                    processedCables.Add(cableId);
                }
            }

            Debug.Log($"<color=cyan>[NetworkConnectionScanner] Scan complete: full={fullConnections.Count}, partial={partialConnections.Count}</color>");
            return (fullConnections, partialConnections);
        }

        private NetworkPortIdentity FindOtherEndOfCable(
            NetworkCableIdentity cable,
            GameObject currentPlug,
            NetworkPortIdentity currentPort,
            List<NetworkDeviceIdentity> devices)
        {
            GameObject targetPlug = null;

            if (currentPlug == cable.plugA)
            {
                targetPlug = cable.plugB;
            }
            else if (currentPlug == cable.plugB)
            {
                targetPlug = cable.plugA;
            }
            else
            {
                return null;
            }

            foreach (NetworkDeviceIdentity device in devices)
            {
                if (device == null)
                {
                    continue;
                }

                foreach (NetworkPortIdentity port in device.ports)
                {
                    if (port == null || port == currentPort)
                    {
                        continue;
                    }

                    if (port.linkedSnapZone != null &&
                        port.linkedSnapZone.CurrentGrabbable != null &&
                        port.linkedSnapZone.CurrentGrabbable.gameObject == targetPlug)
                    {
                        return port;
                    }
                }
            }

            return null;
        }
    }
}
