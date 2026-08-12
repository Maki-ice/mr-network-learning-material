using System.Collections.Generic;
using UnityEngine;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// Compares scanned connections with the configured answer key.
    /// </summary>
    public class NetworkAnswerValidator : MonoBehaviour
    {
        public bool Validate(
            List<NetworkExerciseManager.TargetConnection> answerKey,
            List<NetworkExerciseManager.CurrentConnection> currentConnections)
        {
            if (answerKey == null || answerKey.Count == 0 || currentConnections == null)
            {
                return false;
            }

            foreach (NetworkExerciseManager.TargetConnection target in answerKey)
            {
                bool matchFound = false;

                foreach (NetworkExerciseManager.CurrentConnection current in currentConnections)
                {
                    bool matchDir1 = IsMatch(target.device1, target.port1, current.portA) &&
                                     IsMatch(target.device2, target.port2, current.portB);

                    bool matchDir2 = IsMatch(target.device1, target.port1, current.portB) &&
                                     IsMatch(target.device2, target.port2, current.portA);

                    if ((matchDir1 || matchDir2) && target.cableType == current.cableType)
                    {
                        matchFound = true;
                        break;
                    }
                }

                if (!matchFound)
                {
                    return false;
                }
            }

            return true;
        }

        public int CountCorrectConnections(
            List<NetworkExerciseManager.TargetConnection> answerKey,
            List<NetworkExerciseManager.CurrentConnection> currentConnections)
        {
            if (answerKey == null || currentConnections == null)
            {
                return 0;
            }

            int count = 0;
            foreach (NetworkExerciseManager.TargetConnection target in answerKey)
            {
                foreach (NetworkExerciseManager.CurrentConnection current in currentConnections)
                {
                    bool matchDir1 = IsMatch(target.device1, target.port1, current.portA) &&
                                     IsMatch(target.device2, target.port2, current.portB);

                    bool matchDir2 = IsMatch(target.device1, target.port1, current.portB) &&
                                     IsMatch(target.device2, target.port2, current.portA);

                    if ((matchDir1 || matchDir2) && target.cableType == current.cableType)
                    {
                        count++;
                        break;
                    }
                }
            }

            return count;
        }

        public bool IsCorrectConnection(
            List<NetworkExerciseManager.TargetConnection> answerKey,
            NetworkExerciseManager.CurrentConnection current)
        {
            if (answerKey == null || current == null)
            {
                return false;
            }

            foreach (NetworkExerciseManager.TargetConnection target in answerKey)
            {
                bool matchDir1 = IsMatch(target.device1, target.port1, current.portA) &&
                                 IsMatch(target.device2, target.port2, current.portB);

                bool matchDir2 = IsMatch(target.device1, target.port1, current.portB) &&
                                 IsMatch(target.device2, target.port2, current.portA);

                if ((matchDir1 || matchDir2) && target.cableType == current.cableType)
                {
                    return true;
                }
            }

            return false;
        }

        public string GetConnectionErrorType(
            List<NetworkExerciseManager.TargetConnection> answerKey,
            NetworkExerciseManager.CurrentConnection current)
        {
            if (IsCorrectConnection(answerKey, current))
            {
                return "";
            }

            if (answerKey == null || current == null || current.portA == null || current.portB == null)
            {
                return ConnectionErrorTypes.PartialConnection;
            }

            foreach (NetworkExerciseManager.TargetConnection target in answerKey)
            {
                bool endpointMatchDir1 = IsMatch(target.device1, target.port1, current.portA) &&
                                         IsMatch(target.device2, target.port2, current.portB);
                bool endpointMatchDir2 = IsMatch(target.device1, target.port1, current.portB) &&
                                         IsMatch(target.device2, target.port2, current.portA);

                if (endpointMatchDir1 || endpointMatchDir2)
                {
                    return ConnectionErrorTypes.WrongCableType;
                }

                bool devicePairMatchDir1 = IsDeviceMatch(target.device1, current.portA) &&
                                           IsDeviceMatch(target.device2, current.portB);
                bool devicePairMatchDir2 = IsDeviceMatch(target.device1, current.portB) &&
                                           IsDeviceMatch(target.device2, current.portA);

                if ((devicePairMatchDir1 || devicePairMatchDir2) &&
                    (IsRouterPort(current.portA) || IsRouterPort(current.portB)))
                {
                    return ConnectionErrorTypes.WrongRouterPort;
                }

                if (target.cableType == current.cableType &&
                    HasMatchingTargetEndpoint(target, current) &&
                    !(devicePairMatchDir1 || devicePairMatchDir2))
                {
                    return ConnectionErrorTypes.WrongDevicePair;
                }
            }

            return ConnectionErrorTypes.ExtraConnection;
        }

        public string GetPrimaryErrorType(
            List<NetworkExerciseManager.TargetConnection> answerKey,
            List<NetworkExerciseManager.CurrentConnection> currentConnections)
        {
            if (Validate(answerKey, currentConnections))
            {
                return "";
            }

            if (currentConnections != null)
            {
                foreach (NetworkExerciseManager.CurrentConnection current in currentConnections)
                {
                    string errorType = GetConnectionErrorType(answerKey, current);
                    if (!string.IsNullOrEmpty(errorType))
                    {
                        return errorType;
                    }
                }
            }

            return ConnectionErrorTypes.MissingConnection;
        }

        private bool IsMatch(DeviceType targetDevice, PortType targetPort, NetworkPortIdentity identity)
        {
            return identity != null &&
                   identity.deviceType == targetDevice &&
                   identity.portType == targetPort;
        }

        private bool IsDeviceMatch(DeviceType targetDevice, NetworkPortIdentity identity)
        {
            return identity != null && identity.deviceType == targetDevice;
        }

        private bool HasMatchingTargetEndpoint(
            NetworkExerciseManager.TargetConnection target,
            NetworkExerciseManager.CurrentConnection current)
        {
            return IsMatch(target.device1, target.port1, current.portA) ||
                   IsMatch(target.device2, target.port2, current.portA) ||
                   IsMatch(target.device1, target.port1, current.portB) ||
                   IsMatch(target.device2, target.port2, current.portB);
        }

        private bool IsRouterPort(NetworkPortIdentity identity)
        {
            return identity != null && identity.deviceType == DeviceType.Router;
        }
    }
}
