using System.Collections.Generic;
using TryAR.ExerciseManage;
using TryAR.MarkerTracking;
using TryAR.PlantUML;
using TryAR.Snap;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(NetworkConnectionScanner))]
[RequireComponent(typeof(NetworkAnswerValidator))]
[RequireComponent(typeof(ScenarioAnswerKeyLoader))]
public class NetworkExerciseManager : MonoBehaviour
{
    [System.Serializable]
    public class TargetConnection
    {
        [Header("Start")]
        public DeviceType device1;
        public PortType port1;

        [Header("End")]
        public DeviceType device2;
        public PortType port2;

        [Header("Cable")]
        public CableType cableType;
    }

    public class CurrentConnection
    {
        public NetworkPortIdentity portA;
        public NetworkPortIdentity portB;
        public CableType cableType;
    }

    public class PartialConnection
    {
        public NetworkPortIdentity connectedPort;
        public CableType cableType;
        public CableID cableId;
    }

    [Header("Environment")]
    public List<NetworkDeviceIdentity> allDevices = new List<NetworkDeviceIdentity>();

    [Header("Answer Key")]
    public List<TargetConnection> answerKey = new List<TargetConnection>();

    [Header("Dependencies")]
    [SerializeField] private NetworkDiagramExporter _diagramExporter;
    [SerializeField] private AIFeedbackManager _feedbackManager;
    [SerializeField] private ExercisePanelController _panelController;
    [SerializeField] private NetworkConnectionScanner _connectionScanner;
    [SerializeField] private NetworkAnswerValidator _answerValidator;
    [SerializeField] private ScenarioAnswerKeyLoader _scenarioAnswerKeyLoader;
    [SerializeField] private ArUcoTrackingAppCoordinator _markerTrackingCoordinator;

    [Header("Marker Tracking Runtime")]
    [SerializeField] private bool _stopMarkerDetectionOnFirstExerciseInteraction = false;

    [Header("Audio")]
    public AudioClip successSound;
    public AudioClip failureSound;

    private AudioSource _audioSource;
    private int _errorCount;
    private List<CurrentConnection> _lastLoggedConnections = new List<CurrentConnection>();
    private List<PartialConnection> _lastLoggedPartials = new List<PartialConnection>();
    private bool _hasStoppedMarkerDetectionForExercise;

    public int ErrorCount => _errorCount;

    public List<CurrentConnection> GetCurrentConnections()
    {
        ResolveDependencies();
        return _connectionScanner.GetCurrentConnections(allDevices);
    }

    public List<PartialConnection> GetPartialConnections()
    {
        ResolveDependencies();
        return _connectionScanner.GetPartialConnections(allDevices);
    }

    private void Awake()
    {
        ResolveLocalComponents();
    }

    private void Start()
    {
        ResolveDependencies();
        _scenarioAnswerKeyLoader.LoadSelectedScenarioAnswerKey(answerKey);

        if (ExerciseLogger.Instance != null)
        {
            ExerciseLogger.Instance.StartSession();
        }

        _lastLoggedConnections = _connectionScanner.GetCurrentConnections(allDevices);
        _lastLoggedPartials = _connectionScanner.GetPartialConnections(allDevices);
        SnapZoneManager.OnConnectionChanged += OnConnectionChangedForLogging;
    }

    private void OnDestroy()
    {
        SnapZoneManager.OnConnectionChanged -= OnConnectionChangedForLogging;
    }

    public void OnCheckButtonClicked()
    {
        if (_stopMarkerDetectionOnFirstExerciseInteraction)
        {
            StopMarkerDetectionForExerciseStart();
        }

        Debug.Log("<color=cyan>--- Check process started ---</color>");

        ResolveDependencies();

        List<CurrentConnection> currentConnections = _connectionScanner.GetCurrentConnections(allDevices);
        bool isCorrect = _answerValidator.Validate(answerKey, currentConnections);
        int correctCount = _answerValidator.CountCorrectConnections(answerKey, currentConnections);
        string errorType = isCorrect
            ? ""
            : _answerValidator.GetPrimaryErrorType(answerKey, currentConnections);

        if (ExerciseLogger.Instance != null)
        {
            int wrongCount = currentConnections.Count - correctCount;
            ExerciseLogger.Instance.LogCheckAttempt(
                isCorrect,
                correctCount,
                answerKey.Count,
                errorType,
                GetRelatedConceptId(errorType, currentConnections));

            if (!isCorrect)
            {
                ExerciseLogger.Instance.CurrentSession.wrongConnectionCount = wrongCount;
            }
        }

        if (isCorrect)
        {
            CompleteExercise(currentConnections);
            return;
        }

        _errorCount++;
        Debug.Log($"<color=red>Incorrect connection remains. Error count: {_errorCount}</color>");
        if (failureSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(failureSound);
        }
    }

    public int GetCorrectConnectionCount(List<CurrentConnection> currentList)
    {
        ResolveDependencies();
        return _answerValidator.CountCorrectConnections(answerKey, currentList);
    }

    public void OnGenerateUMLButtonClicked()
    {
        ResolveDependencies();
        if (_diagramExporter == null)
        {
            return;
        }

        var scanResult = _connectionScanner.ScanAllConnections(allDevices);
        _diagramExporter.ExportToUML(allDevices, scanResult.fullConnections, scanResult.partialConnections);
    }

    public bool CheckCompletion(List<CurrentConnection> currentList)
    {
        ResolveDependencies();
        return _answerValidator.Validate(answerKey, currentList);
    }

    private void OnConnectionChangedForLogging()
    {
        if (_stopMarkerDetectionOnFirstExerciseInteraction)
        {
            StopMarkerDetectionForExerciseStart();
        }

        ResolveDependencies();

        var scanResult = _connectionScanner.ScanAllConnections(allDevices);
        List<CurrentConnection> currentConnections = scanResult.fullConnections;
        List<PartialConnection> currentPartials = scanResult.partialConnections;

        LogConnectionDiff(_lastLoggedConnections, currentConnections);
        LogPartialConnectionDiff(_lastLoggedPartials, currentPartials);

        _lastLoggedConnections = currentConnections;
        _lastLoggedPartials = currentPartials;
    }

    private void LogConnectionDiff(List<CurrentConnection> previousConnections, List<CurrentConnection> currentConnections)
    {
        if (ExerciseLogger.Instance == null)
        {
            return;
        }

        Dictionary<string, CurrentConnection> previousMap = BuildConnectionMap(previousConnections);
        Dictionary<string, CurrentConnection> currentMap = BuildConnectionMap(currentConnections);

        foreach (var currentPair in currentMap)
        {
            if (!previousMap.ContainsKey(currentPair.Key))
            {
                LogConnectionChange("CONNECT", currentPair.Value);
            }
        }

        foreach (var previousPair in previousMap)
        {
            if (!currentMap.ContainsKey(previousPair.Key))
            {
                LogConnectionChange("DISCONNECT", previousPair.Value);
            }
        }
    }

    private Dictionary<string, CurrentConnection> BuildConnectionMap(List<CurrentConnection> connections)
    {
        var map = new Dictionary<string, CurrentConnection>();
        if (connections == null)
        {
            return map;
        }

        foreach (CurrentConnection connection in connections)
        {
            string key = GetConnectionKey(connection);
            if (!string.IsNullOrEmpty(key) && !map.ContainsKey(key))
            {
                map.Add(key, connection);
            }
        }

        return map;
    }

    private string GetConnectionKey(CurrentConnection connection)
    {
        if (connection == null || connection.portA == null || connection.portB == null)
        {
            return "";
        }

        string endpointA = GetEndpointKey(connection.portA);
        string endpointB = GetEndpointKey(connection.portB);
        if (string.CompareOrdinal(endpointA, endpointB) > 0)
        {
            string temp = endpointA;
            endpointA = endpointB;
            endpointB = temp;
        }

        return $"{endpointA}|{endpointB}|{connection.cableType}";
    }

    private string GetEndpointKey(NetworkPortIdentity port)
    {
        if (port == null)
        {
            return "";
        }

        return $"{port.parentDeviceName}:{port.portType}";
    }

    private void LogConnectionChange(string eventType, CurrentConnection connection)
    {
        if (connection == null)
        {
            return;
        }

        string connectionResult = _answerValidator.IsCorrectConnection(answerKey, connection)
            ? "correct"
            : "incorrect";
        string errorType = connectionResult == "correct"
            ? ""
            : _answerValidator.GetConnectionErrorType(answerKey, connection);

        ExerciseLogger.Instance.LogConnectionEvent(
            eventType,
            connection.portA != null ? connection.portA.parentDeviceName : "",
            connection.portA != null ? connection.portA.portType.ToString() : "",
            connection.portB != null ? connection.portB.parentDeviceName : "",
            connection.portB != null ? connection.portB.portType.ToString() : "",
            connection.cableType.ToString(),
            connectionResult,
            errorType,
            GetRelatedConceptId(errorType, connection));
    }

    private void LogPartialConnectionDiff(List<PartialConnection> previousPartials, List<PartialConnection> currentPartials)
    {
        if (ExerciseLogger.Instance == null)
        {
            return;
        }

        Dictionary<string, PartialConnection> previousMap = BuildPartialConnectionMap(previousPartials);
        Dictionary<string, PartialConnection> currentMap = BuildPartialConnectionMap(currentPartials);

        foreach (var currentPair in currentMap)
        {
            if (!previousMap.ContainsKey(currentPair.Key))
            {
                PartialConnection partial = currentPair.Value;
                ExerciseLogger.Instance.LogPartialConnectionEvent(
                    "PARTIAL_CONNECT",
                    partial.connectedPort != null ? partial.connectedPort.parentDeviceName : "",
                    partial.connectedPort != null ? partial.connectedPort.portType.ToString() : "",
                    partial.cableType.ToString());
            }
        }

        foreach (var previousPair in previousMap)
        {
            if (!currentMap.ContainsKey(previousPair.Key))
            {
                PartialConnection partial = previousPair.Value;
                ExerciseLogger.Instance.LogPartialConnectionEvent(
                    "PARTIAL_DISCONNECT",
                    partial.connectedPort != null ? partial.connectedPort.parentDeviceName : "",
                    partial.connectedPort != null ? partial.connectedPort.portType.ToString() : "",
                    partial.cableType.ToString());
            }
        }
    }

    private Dictionary<string, PartialConnection> BuildPartialConnectionMap(List<PartialConnection> partials)
    {
        var map = new Dictionary<string, PartialConnection>();
        if (partials == null)
        {
            return map;
        }

        foreach (PartialConnection partial in partials)
        {
            string key = GetPartialConnectionKey(partial);
            if (!string.IsNullOrEmpty(key) && !map.ContainsKey(key))
            {
                map.Add(key, partial);
            }
        }

        return map;
    }

    private string GetPartialConnectionKey(PartialConnection partial)
    {
        if (partial == null || partial.connectedPort == null)
        {
            return "";
        }

        return $"{partial.connectedPort.parentDeviceName}:{partial.connectedPort.portType}|{partial.cableId}";
    }

    private string GetRelatedConceptId(string errorType)
    {
        return ConnectionErrorConceptMap.GetDefaultConceptId(errorType);
    }

    private string GetRelatedConceptId(string errorType, CurrentConnection connection)
    {
        if (string.IsNullOrEmpty(errorType))
        {
            return "";
        }

        switch (errorType)
        {
            case ConnectionErrorTypes.WrongCableType:
                return connection != null && connection.cableType == CableType.LAN
                    ? ConnectionConceptIds.CableOpticalRole
                    : ConnectionConceptIds.CableLanRole;
            case ConnectionErrorTypes.WrongRouterPort:
                return GetRouterPortConceptId(connection);
            case ConnectionErrorTypes.WrongDevicePair:
                string connectionConceptId = GetWrongDevicePairConceptId(connection);
                if (string.IsNullOrEmpty(connectionConceptId))
                {
                    connectionConceptId = GetConnectionConceptId(connection);
                }

                return string.IsNullOrEmpty(connectionConceptId)
                    ? ConnectionConceptIds.TopologyBasicHomeNetwork
                    : connectionConceptId;
            default:
                return GetRelatedConceptId(errorType);
        }
    }

    private string GetRelatedConceptId(string errorType, List<CurrentConnection> currentConnections)
    {
        if (string.IsNullOrEmpty(errorType))
        {
            return "";
        }

        if (currentConnections != null)
        {
            foreach (CurrentConnection current in currentConnections)
            {
                string currentErrorType = _answerValidator.GetConnectionErrorType(answerKey, current);
                if (currentErrorType == errorType)
                {
                    return GetRelatedConceptId(errorType, current);
                }
            }
        }

        if (errorType == ConnectionErrorTypes.MissingConnection)
        {
            string missingConnectionConceptId = GetMissingConnectionConceptId(currentConnections);
            if (!string.IsNullOrEmpty(missingConnectionConceptId))
            {
                return missingConnectionConceptId;
            }
        }

        return GetRelatedConceptId(errorType);
    }

    private string GetRouterPortConceptId(CurrentConnection connection)
    {
        NetworkPortIdentity routerPort = GetRouterPort(connection);
        NetworkPortIdentity otherPort = GetOtherPort(connection, routerPort);

        if (routerPort == null)
        {
            return ConnectionConceptIds.PortRouterWan;
        }

        if (routerPort.portType == PortType.WAN && otherPort != null && otherPort.deviceType == DeviceType.PC)
        {
            return ConnectionConceptIds.PortRouterLan;
        }

        if (routerPort.portType == PortType.LAN1 ||
            routerPort.portType == PortType.LAN2 ||
            routerPort.portType == PortType.LAN3)
        {
            return ConnectionConceptIds.PortRouterWan;
        }

        return routerPort.portType == PortType.WAN
            ? ConnectionConceptIds.PortRouterLan
            : ConnectionConceptIds.PortRouterWan;
    }

    private NetworkPortIdentity GetRouterPort(CurrentConnection connection)
    {
        if (connection == null)
        {
            return null;
        }

        if (connection.portA != null && connection.portA.deviceType == DeviceType.Router)
        {
            return connection.portA;
        }

        if (connection.portB != null && connection.portB.deviceType == DeviceType.Router)
        {
            return connection.portB;
        }

        return null;
    }

    private NetworkPortIdentity GetOtherPort(CurrentConnection connection, NetworkPortIdentity port)
    {
        if (connection == null || port == null)
        {
            return null;
        }

        if (connection.portA == port)
        {
            return connection.portB;
        }

        if (connection.portB == port)
        {
            return connection.portA;
        }

        return null;
    }

    private string GetConnectionConceptId(CurrentConnection connection)
    {
        if (connection == null)
        {
            return "";
        }

        return GetConnectionConceptId(
            connection.portA != null ? connection.portA.deviceType : DeviceType.None,
            connection.portB != null ? connection.portB.deviceType : DeviceType.None);
    }

    private string GetConnectionConceptId(TargetConnection target)
    {
        if (target == null)
        {
            return "";
        }

        return GetConnectionConceptId(target.device1, target.device2);
    }

    private string GetWrongDevicePairConceptId(CurrentConnection connection)
    {
        if (answerKey == null || connection == null || connection.portA == null || connection.portB == null)
        {
            return "";
        }

        foreach (TargetConnection target in answerKey)
        {
            if (target.cableType == connection.cableType &&
                HasMatchingTargetEndpoint(target, connection) &&
                !IsTargetDevicePair(target, connection))
            {
                return GetConnectionConceptId(target);
            }
        }

        return "";
    }

    private bool HasMatchingTargetEndpoint(TargetConnection target, CurrentConnection connection)
    {
        return IsTargetEndpoint(target.device1, target.port1, connection.portA) ||
               IsTargetEndpoint(target.device2, target.port2, connection.portA) ||
               IsTargetEndpoint(target.device1, target.port1, connection.portB) ||
               IsTargetEndpoint(target.device2, target.port2, connection.portB);
    }

    private bool IsTargetEndpoint(DeviceType deviceType, PortType portType, NetworkPortIdentity port)
    {
        return port != null && port.deviceType == deviceType && port.portType == portType;
    }

    private bool IsTargetDevicePair(TargetConnection target, CurrentConnection connection)
    {
        return (IsTargetDevice(target.device1, connection.portA) &&
                IsTargetDevice(target.device2, connection.portB)) ||
               (IsTargetDevice(target.device1, connection.portB) &&
                IsTargetDevice(target.device2, connection.portA));
    }

    private bool IsTargetDevice(DeviceType deviceType, NetworkPortIdentity port)
    {
        return port != null && port.deviceType == deviceType;
    }

    private string GetConnectionConceptId(DeviceType deviceA, DeviceType deviceB)
    {
        if (IsDevicePair(deviceA, deviceB, DeviceType.SC, DeviceType.ONU))
        {
            return ConnectionConceptIds.ConnectionScOnu;
        }

        if (IsDevicePair(deviceA, deviceB, DeviceType.ONU, DeviceType.Router))
        {
            return ConnectionConceptIds.ConnectionOnuRouter;
        }

        if (IsDevicePair(deviceA, deviceB, DeviceType.Router, DeviceType.PC))
        {
            return ConnectionConceptIds.ConnectionRouterPc;
        }

        return "";
    }

    private bool IsDevicePair(DeviceType deviceA, DeviceType deviceB, DeviceType expectedA, DeviceType expectedB)
    {
        return (deviceA == expectedA && deviceB == expectedB) ||
               (deviceA == expectedB && deviceB == expectedA);
    }

    private string GetMissingConnectionConceptId(List<CurrentConnection> currentConnections)
    {
        if (answerKey == null)
        {
            return "";
        }

        foreach (TargetConnection target in answerKey)
        {
            bool found = false;

            if (currentConnections != null)
            {
                foreach (CurrentConnection current in currentConnections)
                {
                    if (_answerValidator.IsCorrectConnection(new List<TargetConnection> { target }, current))
                    {
                        found = true;
                        break;
                    }
                }
            }

            if (!found)
            {
                string conceptId = GetConnectionConceptId(target);
                return string.IsNullOrEmpty(conceptId)
                    ? ConnectionConceptIds.TopologyBasicHomeNetwork
                    : conceptId;
            }
        }

        return ConnectionConceptIds.TopologyBasicHomeNetwork;
    }

    private void CompleteExercise(List<CurrentConnection> currentConnections)
    {
        Debug.Log("<color=green>All connections are correct.</color>");

        if (successSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(successSound);
        }

        bool usesUnifiedFinishFlow =
            _panelController != null &&
            _panelController.UsesUnifiedFinishButtonForFeedbackFlow;
        bool willRequestFeedback = usesUnifiedFinishFlow || (_feedbackManager != null && !usesUnifiedFinishFlow);

        if (ExerciseLogger.Instance != null)
        {
            if (_diagramExporter != null)
            {
                string plantUml = _diagramExporter.GetPlantUMLCode(allDevices, currentConnections);
                ExerciseLogger.Instance.SetFinalConnectionState(plantUml);
            }

            if (willRequestFeedback)
            {
                ExerciseLogger.Instance.MarkSessionCompletedForFeedback();
            }
            else
            {
                ExerciseLogger.Instance.EndSession(true);
            }
        }

        if (_feedbackManager != null && !usesUnifiedFinishFlow)
        {
            _feedbackManager.RequestFeedback();
        }

        if (_panelController != null)
        {
            _panelController.OnExerciseCompleted();
        }
    }

    public void StopMarkerDetectionForExerciseStart()
    {
        if (_hasStoppedMarkerDetectionForExercise)
        {
            return;
        }

        ResolveMarkerTrackingCoordinator();
        if (_markerTrackingCoordinator == null)
        {
            return;
        }

        _markerTrackingCoordinator.StopMarkerDetection();
        _hasStoppedMarkerDetectionForExercise = true;
    }

    private void ResolveDependencies()
    {
        ResolveLocalComponents();

        _diagramExporter = SceneComponentResolver.ResolveOrFind(
            _diagramExporter,
            "[NetworkExerciseManager]",
            nameof(_diagramExporter));

        _feedbackManager = SceneComponentResolver.ResolveOrFind(
            _feedbackManager,
            "[NetworkExerciseManager]",
            nameof(_feedbackManager));

        _panelController = SceneComponentResolver.ResolveOrFind(
            _panelController,
            "[NetworkExerciseManager]",
            nameof(_panelController));

        ResolveMarkerTrackingCoordinator();
    }

    private void ResolveMarkerTrackingCoordinator()
    {
        _markerTrackingCoordinator = SceneComponentResolver.ResolveOrFind(
            _markerTrackingCoordinator,
            "[NetworkExerciseManager]",
            nameof(_markerTrackingCoordinator));
    }

    private void ResolveLocalComponents()
    {
        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
        }

        if (_connectionScanner == null)
        {
            _connectionScanner = GetComponent<NetworkConnectionScanner>();
        }

        if (_answerValidator == null)
        {
            _answerValidator = GetComponent<NetworkAnswerValidator>();
        }

        if (_scenarioAnswerKeyLoader == null)
        {
            _scenarioAnswerKeyLoader = GetComponent<ScenarioAnswerKeyLoader>();
        }
    }
}
