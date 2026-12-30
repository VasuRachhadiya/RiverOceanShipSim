using System.Collections.Generic;
using UnityEngine;

namespace ShipSim.Core
{
    /// <summary>
    /// Lightweight composition root initializing core services in deterministic order.
    /// Keeps gameplay modules independent and strictly avoids monolithic logic.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Graphics Profiles (Low, Medium, High, Ultra)")]
        [SerializeField] private List<GraphicsTierProfileSO> qualityProfiles = new List<GraphicsTierProfileSO>();

        [Header("Scene Flow")]
        [SerializeField] private SceneLoaderService sceneLoader = null;
        [SerializeField] private string initialTargetScene = "";
        [SerializeField] private GameState initialTargetState = GameState.MainMenu;
        [SerializeField] private bool autoTransitionAfterBoot = false;

        public GameEventBus EventBus { get; private set; }
        public GameStateMachine StateMachine { get; private set; }
        public SaveSystem SaveSystem { get; private set; }
        public QualityManager QualityManager { get; private set; }

        private void Awake()
        {
            if (ServiceRegistry.TryResolve<GameBootstrap>(out _))
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            InitializeCoreServices();
        }

        private void Start()
        {
            if (autoTransitionAfterBoot && sceneLoader != null && !string.IsNullOrWhiteSpace(initialTargetScene))
            {
                sceneLoader.LoadSceneAsync(initialTargetScene, initialTargetState, StateMachine);
            }
            else
            {
                StateMachine.TryTransitionTo(initialTargetState);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveSystem?.Save();
            }
        }

        private void OnApplicationQuit()
        {
            SaveSystem?.Save();
        }

        private void InitializeCoreServices()
        {
            EventBus = new GameEventBus();
            StateMachine = new GameStateMachine(EventBus);
            SaveSystem = new SaveSystem(eventBus: EventBus);
            PlayerSaveData save = SaveSystem.LoadOrCreateDefault();

            QualityManager = new QualityManager(qualityProfiles, new UrpGraphicsTierApplier(), EventBus);

            GraphicsQualityTier chosenTier = save.Controls.AutoGraphicsTier
                ? QualityManager.DetectRecommendedTier()
                : save.Controls.SelectedQualityTier;
            save.Controls.SelectedQualityTier = chosenTier;
            QualityManager.ApplyTier(chosenTier);

            // Prevent screen dimming during extended voyages on mobile devices.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            ServiceRegistry.Register(this);
            ServiceRegistry.Register(EventBus);
            ServiceRegistry.Register(StateMachine);
            ServiceRegistry.Register(SaveSystem);
            ServiceRegistry.Register(QualityManager);

            if (sceneLoader != null)
            {
                ServiceRegistry.Register(sceneLoader);
            }
        }

        private void OnDestroy()
        {
            ServiceRegistry.Unregister(this);
            if (EventBus != null)
            {
                ServiceRegistry.Unregister(EventBus);
                EventBus.ClearAll();
            }
            if (StateMachine != null) ServiceRegistry.Unregister(StateMachine);
            if (SaveSystem != null) ServiceRegistry.Unregister(SaveSystem);
            if (QualityManager != null) ServiceRegistry.Unregister(QualityManager);
            if (sceneLoader != null) ServiceRegistry.Unregister(sceneLoader);
        }
    }
}
