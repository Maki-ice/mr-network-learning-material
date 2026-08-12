using System.Collections;
using TMPro;
using TryAR.ExerciseManage;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace TryAR.Tutorial
{
    public enum TutorialStep
    {
        HandDetection,
        PressButton,
        GrabObject,
        PlaceObject,
        ConnectCable,
        Finish
    }

    public sealed class TutorialManager : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private TextMeshProUGUI _instructionText;
        [SerializeField] private TextMeshProUGUI _statusText;

        [Header("Guide Playback")]
        [SerializeField] private GhostHandPlayer _ghostHandPlayer;
        [SerializeField] private string _grabGuideId = "grab_object";
        [SerializeField] private string _placeGuideId = "place_object";
        [SerializeField] private string _connectCableGuideId = "connect_cable";

        [Header("Scene Flow")]
        [SerializeField] private bool _autoStart = true;
        [SerializeField] private bool _loadExerciseSceneOnFinish = true;
        [SerializeField] private string _fallbackExerciseSceneName = "ExerciseScene4";
        [SerializeField] private float _successMessageSeconds;
        [SerializeField] private float _finishLoadDelaySeconds = 1.0f;

        [Header("Messages")]
        [SerializeField] private string _handDetectionInstruction = "手を前に出してください";
        [SerializeField] private string _pressButtonInstruction = "ボタンを押してください";
        [SerializeField] private string _grabObjectInstruction = "半透明の手を参考にして、箱をつかんでください";
        [SerializeField] private string _placeObjectInstruction = "箱を光っている位置に置いてください";
        [SerializeField] private string _connectCableInstruction = "ケーブルを光っているポートに接続してください";
        [SerializeField] private string _finishInstruction = "チュートリアル完了";
        [SerializeField] private string _successMessage = "できました";

        [Header("Events")]
        [SerializeField] private UnityEvent<TutorialStep> _stepChanged;
        [SerializeField] private UnityEvent _tutorialCompleted;

        private TutorialStep _currentStep;
        private string _currentInstruction = string.Empty;
        private bool _hasStarted;
        private bool _isCompleted;
        private Coroutine _advanceCoroutine;
        private Coroutine _finishCoroutine;

        public TutorialStep CurrentStep => _currentStep;
        public string CurrentInstruction => _currentInstruction;
        public bool IsCompleted => _isCompleted;

        private void Start()
        {
            ResolveReferences();
            if (_autoStart)
            {
                BeginTutorial();
            }
        }

        public void SetLoadExerciseSceneOnFinish(bool loadExerciseSceneOnFinish)
        {
            _loadExerciseSceneOnFinish = loadExerciseSceneOnFinish;
        }

        public void BeginTutorial()
        {
            ResolveReferences();
            StopPendingCoroutines();
            _hasStarted = true;
            _isCompleted = false;
            EnterStep(TutorialStep.HandDetection);
        }

        public void OnHandDetected()
        {
            CompleteExpectedStep(TutorialStep.HandDetection);
        }

        public void OnButtonPressed()
        {
            CompleteExpectedStep(TutorialStep.PressButton);
        }

        public void OnObjectGrabbed()
        {
            CompleteExpectedStep(TutorialStep.GrabObject);
        }

        public void OnObjectPlaced()
        {
            CompleteExpectedStep(TutorialStep.PlaceObject);
        }

        public void OnCableConnected()
        {
            CompleteExpectedStep(TutorialStep.ConnectCable);
        }

        public void SkipToFinish()
        {
            if (!_hasStarted)
            {
                BeginTutorial();
            }

            EnterStep(TutorialStep.Finish);
        }

        private void CompleteExpectedStep(TutorialStep expectedStep)
        {
            if (!_hasStarted)
            {
                BeginTutorial();
            }

            if (_currentStep != expectedStep || _isCompleted)
            {
                return;
            }

            ShowStatus(_successMessage);
            TutorialStep nextStep = GetNextStep(expectedStep);
            if (_successMessageSeconds <= 0f)
            {
                EnterStep(nextStep);
                return;
            }

            if (_advanceCoroutine != null)
            {
                StopCoroutine(_advanceCoroutine);
            }

            _advanceCoroutine = StartCoroutine(EnterStepAfterDelay(nextStep, _successMessageSeconds));
        }

        private IEnumerator EnterStepAfterDelay(TutorialStep nextStep, float delay)
        {
            yield return new WaitForSeconds(delay);
            EnterStep(nextStep);
        }

        private void EnterStep(TutorialStep step)
        {
            _currentStep = step;
            _stepChanged?.Invoke(step);

            switch (step)
            {
                case TutorialStep.HandDetection:
                    StopGuide();
                    ShowInstruction(_handDetectionInstruction);
                    break;
                case TutorialStep.PressButton:
                    StopGuide();
                    ShowInstruction(_pressButtonInstruction);
                    break;
                case TutorialStep.GrabObject:
                    PlayGuide(_grabGuideId);
                    ShowInstruction(_grabObjectInstruction);
                    break;
                case TutorialStep.PlaceObject:
                    PlayGuide(_placeGuideId);
                    ShowInstruction(_placeObjectInstruction);
                    break;
                case TutorialStep.ConnectCable:
                    PlayGuide(_connectCableGuideId);
                    ShowInstruction(_connectCableInstruction);
                    break;
                case TutorialStep.Finish:
                    StopGuide();
                    ShowInstruction(_finishInstruction);
                    CompleteTutorial();
                    break;
            }
        }

        private void CompleteTutorial()
        {
            if (_isCompleted)
            {
                return;
            }

            _isCompleted = true;
            _tutorialCompleted?.Invoke();

            if (!_loadExerciseSceneOnFinish)
            {
                return;
            }

            if (_finishLoadDelaySeconds <= 0f)
            {
                LoadExerciseScene();
                return;
            }

            if (_finishCoroutine != null)
            {
                StopCoroutine(_finishCoroutine);
            }

            _finishCoroutine = StartCoroutine(LoadExerciseSceneAfterDelay());
        }

        private IEnumerator LoadExerciseSceneAfterDelay()
        {
            yield return new WaitForSeconds(_finishLoadDelaySeconds);
            LoadExerciseScene();
        }

        private void LoadExerciseScene()
        {
            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.LoadSelectedExerciseScene();
                return;
            }

            if (string.IsNullOrWhiteSpace(_fallbackExerciseSceneName))
            {
                Debug.LogWarning("[TutorialManager] No GameSceneManager or fallback exercise scene is configured.");
                return;
            }

            SceneManager.LoadScene(_fallbackExerciseSceneName);
        }

        private void PlayGuide(string guideId)
        {
            if (_ghostHandPlayer == null)
            {
                return;
            }

            _ghostHandPlayer.Play(guideId);
        }

        private void StopGuide()
        {
            if (_ghostHandPlayer != null)
            {
                _ghostHandPlayer.Stop();
            }
        }

        private void ShowInstruction(string message)
        {
            _currentInstruction = message;
            if (_instructionText != null)
            {
                _instructionText.text = message;
            }

            ShowStatus(string.Empty);
        }

        private void ShowStatus(string message)
        {
            if (_statusText != null)
            {
                _statusText.text = message;
            }
        }

        private void ResolveReferences()
        {
            if (_ghostHandPlayer == null)
            {
                _ghostHandPlayer = FindFirstObjectByType<GhostHandPlayer>();
            }
        }

        private void StopPendingCoroutines()
        {
            if (_advanceCoroutine != null)
            {
                StopCoroutine(_advanceCoroutine);
                _advanceCoroutine = null;
            }

            if (_finishCoroutine != null)
            {
                StopCoroutine(_finishCoroutine);
                _finishCoroutine = null;
            }
        }

        private static TutorialStep GetNextStep(TutorialStep step)
        {
            return step switch
            {
                TutorialStep.HandDetection => TutorialStep.PressButton,
                TutorialStep.PressButton => TutorialStep.GrabObject,
                TutorialStep.GrabObject => TutorialStep.PlaceObject,
                TutorialStep.PlaceObject => TutorialStep.ConnectCable,
                TutorialStep.ConnectCable => TutorialStep.Finish,
                _ => TutorialStep.Finish
            };
        }
    }
}
