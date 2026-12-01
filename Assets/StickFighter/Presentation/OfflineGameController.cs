using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

namespace StickFighter
{
    public sealed partial class OfflineGameController : MonoBehaviour
    {
        [SerializeField] private GameObject[] screens;
        [SerializeField] private Transform arena;
        [SerializeField] private Camera arenaCamera;
        [SerializeField] private Sprite bodySprite;
        [SerializeField] private Sprite headSprite;
        [SerializeField] private GameObject prototypePrefab;
        [SerializeField] private TextMeshProUGUI notice;
        private readonly Stack<string> history = new Stack<string>();
        private readonly Dictionary<string, GameObject> views = new Dictionary<string, GameObject>();
        private readonly List<MoveDefinition> library = new List<MoveDefinition>();
        private MoveStore store;
        private MoveEditorController editor;
        private MoveLibraryController libraryView;
        private GameFeedback feedback;
        private PrototypeFighter player, opponent;
        private MoveDefinition slotA, slotB, testMove, pendingDraft;
        private readonly MoveDefinition[] gestureMoves = new MoveDefinition[SkillLoadout.Count];
        private readonly List<CombatControls> combatControls = new List<CombatControls>();
        private string[] bindingIds;
        private readonly MoveDefinition[] guardLoadouts = new MoveDefinition[SkillLoadout.GuardCount];
        private string[] guardIds;
        private MoveSavePanel savePanel;
        private MoveManagementPanel managementPanel;
        private string[] managementSkills, managementGuards;
        private MoveDefinition editorSavedVersion;
        private CombatTimeEffects timeEffects;
        private CombatExchange exchange;
        private bool knockoutPending, touchGuardHeld, keyboardGuardHeld;
        private SkillBindingsPanel bindingPanel;
        private FighterProportions proportions;
        private string current = "Home", background = "Home", beforeSettings = "Home", settingsBackground = "Home";
        private bool matchActive, training, paused, ended, leftHeld, rightHeld, jumpHeld, physicsFaulted;
        private float matchTime, noticeUntil;
        private readonly ComputerOpponentBrain computerBrain = new ComputerOpponentBrain();
        private RenderTexture arenaTexture;
        private RectTransform arenaViewport;
        private Camera uiDisplayCamera;
        private MatchHistoryDatabase matchHistory;
        private CurrencyWallet wallet;
        private AchievementManager achievementManager;
        private ShopManager shopManager;
        private AchievementsViewController achievementsController;
        private ShopViewController shopController;
        private CustomizeGearController customizeGearController;
        private int matchMaxCombo, matchCurrentCombo, matchGuardBlocks, matchDamageDealt;
        private float lastPlayerHitTime;

        public void Configure(GameObject[] screenObjects, Transform world, Camera camera, Sprite shape, Sprite headShape, GameObject prototype, TextMeshProUGUI noticeLabel)
        {
            screens = screenObjects;
            arena = world;
            arenaCamera = camera;
            bodySprite = shape;
            headSprite = headShape;
            prototypePrefab = prototype;
            notice = noticeLabel;
        }

        private void Start()
        {
            EnsureDisplayCamera();
            timeEffects = gameObject.AddComponent<CombatTimeEffects>();
            exchange = gameObject.AddComponent<CombatExchange>();
            exchange.ContactResolved += point => timeEffects.Hit();
            exchange.HitResolved += OnCombatHitResolved;
            timeEffects.ResetRound();
            if (Application.isMobilePlatform)
            {
                Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
            foreach (var screen in screens) views.Add(screen.name, screen);
            feedback = gameObject.AddComponent<GameFeedback>();
            feedback.Initialize(arenaCamera);
            store = new MoveStore(Path.Combine(Application.persistentDataPath, "moves-v1"));
            ReloadLibrary();
            BindScreenRoutes();
            InitializeMoveDialogs();
            InitializeMoveViews();
            BindTemplates();
            BindDialogs();
            BindSettings();
            SetupArenaView("Training");
            SetupArenaView("Battle");
            foreach (string id in new[] { "Training", "Battle" }) BindCombat(id);
            Relabel();
            ConfigureNotice();
            InitializeProgression();
            InitializeLocalDuel();
            Show("Home");
        }
    }
}
