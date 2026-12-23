using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LatarBelakang
{
    /// <summary>
    /// Quest panen berlevel: kumpulkan sejumlah karung siap panen sebelum waktu habis.
    /// Karung busuk tidak menambah progres level, sesuai aturan kualitas 80/20.
    /// Quest dimulai lewat dialog NPC Pak Tani.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public class RiceQuest : MonoBehaviour
    {
        public enum QuestState
        {
            WaitingForNpc,
            Running,
            Success,
            Failed,
            Complete
        }

        [Serializable]
        public class Level
        {
            public string name = "Panen Perdana";
            [Min(1)] public int targetGood = 4;
            [Min(5f)] public float timeLimit = 60f;
            [TextArea] public string brief;
        }

        public static RiceQuest Instance { get; private set; }

        [Header("Referensi")]
        public RiceCollection collection;
        public RiceHUD hud;
        public NpcDialogue npc;
        public PlayerInputReader input;
        public TextAsset questIntroDialogue;

        [Header("Level")]
        public Level[] levels = CreateDefaultLevels();

        [Header("Aturan")]
        [Min(0.5f)] public float successDelay = 3f;
        [Min(0.5f)] public float failDelay = 2.5f;
        [Min(1f)] public float completeCardTime = 7f;

        [Header("Status")]
        [SerializeField] QuestState _state = QuestState.WaitingForNpc;
        [SerializeField] int _currentLevel;
        [SerializeField] int _levelGood;
        [SerializeField] int _levelRotten;
        [SerializeField] float _timeRemaining;
        [SerializeField] int _totalGood;
        [SerializeField] int _totalRotten;
        [SerializeField] float _stateTimer;

        TextAsset _loreDialogue;
        AudioClip[] _loreVoiceClips;
        Transform _marker;
        Vector3 _markerBase;
        bool _collectionSubscribed;
        bool _npcSubscribed;

        public event Action StateChanged;

        // ------------------------------------------------------------- status

        public QuestState State { get { return _state; } }
        public int CurrentLevelIndex { get { return _currentLevel; } }
        public int LevelNumber { get { return _currentLevel + 1; } }
        public int LevelCount { get { return levels != null ? levels.Length : 0; } }
        public int LevelGood { get { return _levelGood; } }
        public int LevelRotten { get { return _levelRotten; } }
        public int LevelGraded { get { return _levelGood + _levelRotten; } }
        public int TotalGood { get { return _totalGood; } }
        public int TotalRotten { get { return _totalRotten; } }
        public float TimeRemaining { get { return _timeRemaining; } }
        public float StateTimeRemaining { get { return _stateTimer; } }

        public Level CurrentLevel
        {
            get
            {
                if (levels == null || levels.Length == 0) return null;
                return levels[Mathf.Clamp(_currentLevel, 0, levels.Length - 1)];
            }
        }

        public int TargetGood
        {
            get
            {
                Level level = CurrentLevel;
                return level != null ? level.targetGood : 0;
            }
        }

        public float TimeLimit
        {
            get
            {
                Level level = CurrentLevel;
                return level != null ? Mathf.Max(0.01f, level.timeLimit) : 1f;
            }
        }

        public float Progress01
        {
            get
            {
                int target = TargetGood;
                return target > 0 ? Mathf.Clamp01(_levelGood / (float)target) : 0f;
            }
        }

        public float LevelQualityPercent
        {
            get { return LevelGraded > 0 ? _levelGood * 100f / LevelGraded : 0f; }
        }

        public float LevelRottenPercent
        {
            get { return LevelGraded > 0 ? _levelRotten * 100f / LevelGraded : 0f; }
        }

        public float TotalQualityPercent
        {
            get
            {
                int total = _totalGood + _totalRotten;
                return total > 0 ? _totalGood * 100f / total : 0f;
            }
        }

        public bool IsPaused
        {
            get
            {
                if (_state != QuestState.Running) return false;
                if (NpcDialogue.AnyTalking) return true;
                return input != null && input.inputBlocked;
            }
        }

        public bool CardVisible
        {
            get
            {
                if (_state == QuestState.Success || _state == QuestState.Failed) return true;
                return _state == QuestState.Complete && _stateTimer > 0f;
            }
        }

        // ------------------------------------------------------------- lifecycle

        void Awake()
        {
            Instance = this;

            if (collection == null) collection = RiceCollection.Instance;
            if (input == null) input = FindObjectOfType<PlayerInputReader>();
            if (npc == null) npc = FindObjectOfType<NpcDialogue>();
            if (hud == null) hud = FindObjectOfType<RiceHUD>(true);

            if (hud != null) hud.quest = this;

            if (npc != null)
            {
                _loreDialogue = npc.dialogueFile;
                _loreVoiceClips = npc.voiceClips;
                npc.interactionEnabled = true;
                if (questIntroDialogue != null)
                {
                    // Dialog pembuka quest tidak punya dubbing lore.
                    npc.voiceClips = null;
                    npc.SetDialogueFile(questIntroDialogue);
                }
            }

            BuildMarker();
        }

        void Start()
        {
            if (collection == null) collection = RiceCollection.Instance;
            if (hud != null) hud.quest = this;

            Subscribe();
            SetState(QuestState.WaitingForNpc);
        }

        void OnEnable()
        {
            if (Application.isPlaying) Subscribe();
        }

        void OnDisable()
        {
            Unsubscribe();
        }

        void Subscribe()
        {
            if (collection == null) collection = RiceCollection.Instance;
            if (npc == null) npc = FindObjectOfType<NpcDialogue>();

            if (!_collectionSubscribed && collection != null)
            {
                collection.OnSackCollected += HandleSackCollected;
                _collectionSubscribed = true;
            }

            if (!_npcSubscribed && npc != null)
            {
                npc.onDialogueFinished += HandleNpcDialogueFinished;
                _npcSubscribed = true;
            }
        }

        void Unsubscribe()
        {
            if (_collectionSubscribed && collection != null)
                collection.OnSackCollected -= HandleSackCollected;
            if (_npcSubscribed && npc != null)
                npc.onDialogueFinished -= HandleNpcDialogueFinished;

            _collectionSubscribed = false;
            _npcSubscribed = false;
        }

        // ------------------------------------------------------------- flow

        void HandleNpcDialogueFinished()
        {
            if (_state == QuestState.WaitingForNpc)
            {
                _totalGood = 0;
                _totalRotten = 0;
                StartLevel(0);
            }
            else if (_state == QuestState.Complete)
            {
                // Selesai semua level: bicara lagi ke Pak Tani untuk mengulang quest.
                _totalGood = 0;
                _totalRotten = 0;
                if (collection != null) collection.ResetKarung();
                StartLevel(0);
            }
        }

        public void StartLevel(int index)
        {
            if (levels == null || levels.Length == 0)
            {
                Debug.LogWarning("[RiceQuest] Belum ada level yang diatur.");
                return;
            }

            _currentLevel = Mathf.Clamp(index, 0, levels.Length - 1);
            _levelGood = 0;
            _levelRotten = 0;
            _timeRemaining = TimeLimit;
            _stateTimer = 0f;

            if (npc != null) npc.interactionEnabled = false;

            SetState(QuestState.Running);

            if (hud != null)
            {
                Level level = CurrentLevel;
                hud.ShowToast(string.Format("LEVEL {0} DIMULAI", LevelNumber), RiceHUD.LimeColor);
                if (level != null && !string.IsNullOrEmpty(level.brief))
                    Debug.Log(string.Format("[RiceQuest] Level {0}: {1}", LevelNumber, level.brief));
            }
        }

        void HandleSackCollected(int good, int rotten)
        {
            _totalGood += good;
            _totalRotten += rotten;

            if (_state == QuestState.Running)
            {
                _levelGood += good;
                _levelRotten += rotten;
            }

            if (hud != null) hud.ShowCollectionToast(good, rotten);

            if (_state == QuestState.Running && _levelGood >= TargetGood)
                CompleteLevel();
        }

        void CompleteLevel()
        {
            if (_state != QuestState.Running) return;

            _stateTimer = successDelay;
            SetState(QuestState.Success);
        }

        void AdvanceLevel()
        {
            if (_currentLevel + 1 < LevelCount) StartLevel(_currentLevel + 1);
            else CompleteQuest();
        }

        void FailLevel()
        {
            if (_state != QuestState.Running) return;

            _stateTimer = failDelay;
            SetState(QuestState.Failed);
        }

        void CompleteQuest()
        {
            _stateTimer = completeCardTime;
            SetState(QuestState.Complete);

            if (npc != null)
            {
                npc.interactionEnabled = true;
                if (_loreDialogue != null) npc.SetDialogueFile(_loreDialogue);
                npc.voiceClips = _loreVoiceClips;
            }
        }

        void SetState(QuestState next)
        {
            _state = next;
            if (StateChanged != null) StateChanged();
        }

        // ------------------------------------------------------------- update

        void Update()
        {
            UpdateMarker();

            switch (_state)
            {
                case QuestState.Running:
                    if (!IsPaused)
                    {
                        _timeRemaining -= Time.deltaTime;
                        if (_timeRemaining <= 0f)
                        {
                            _timeRemaining = 0f;
                            FailLevel();
                        }
                    }
                    break;

                case QuestState.Success:
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f) AdvanceLevel();
                    break;

                case QuestState.Failed:
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f) StartLevel(_currentLevel);
                    break;

                case QuestState.Complete:
                    if (_stateTimer > 0f) _stateTimer -= Time.deltaTime;
                    break;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DebugHotkeys();
#endif
        }

        // ------------------------------------------------------------- marker NPC

        void BuildMarker()
        {
            if (npc == null) return;

            var go = new GameObject("QuestMarker");
            _marker = go.transform;

            var text = go.AddComponent<TextMesh>();
            text.text = "!";
            text.fontSize = 96;
            text.characterSize = 0.05f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = RiceHUD.LimeColor;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = 20;

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(go.transform, false);
            shadowGo.transform.localPosition = new Vector3(0.018f, -0.018f, 0.01f);

            var shadow = shadowGo.AddComponent<TextMesh>();
            shadow.text = "!";
            shadow.fontSize = 96;
            shadow.characterSize = 0.05f;
            shadow.anchor = TextAnchor.MiddleCenter;
            shadow.alignment = TextAlignment.Center;
            shadow.color = new Color(0f, 0f, 0f, 0.6f);

            var shadowRenderer = shadowGo.GetComponent<MeshRenderer>();
            if (shadowRenderer != null) shadowRenderer.sortingOrder = 19;

            float top = npc.transform.position.y + 3f;
            foreach (var r in npc.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r is SpriteRenderer) continue;
                if (r.GetComponent<TextMesh>() != null) continue;
                top = Mathf.Max(top, r.bounds.max.y);
            }

            _markerBase = new Vector3(
                npc.transform.position.x,
                top + 0.9f,
                npc.transform.position.z);

            go.SetActive(false);
        }

        void UpdateMarker()
        {
            if (_marker == null) return;

            bool show = _state == QuestState.WaitingForNpc || _state == QuestState.Complete;
            if (_marker.gameObject.activeSelf != show)
                _marker.gameObject.SetActive(show);
            if (!show) return;

            float bob = Mathf.Sin(Time.time * 3f) * 0.12f;
            _marker.position = _markerBase + Vector3.up * bob;

            var cam = Camera.main;
            if (cam != null)
                _marker.rotation = Quaternion.LookRotation(
                    _marker.position - cam.transform.position, Vector3.up);
        }

        // ------------------------------------------------------------- debug

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        void DebugHotkeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // F9: mulai quest / tambah 1 karung saat level berjalan.
            if (kb.f9Key.wasPressedThisFrame)
            {
                if (_state == QuestState.WaitingForNpc) StartLevel(0);
                else if (_state == QuestState.Running && collection != null) collection.TryAdd(1);
            }

            // F10: kurangi waktu 15 detik untuk menguji kegagalan.
            if (kb.f10Key.wasPressedThisFrame && _state == QuestState.Running)
                _timeRemaining = Mathf.Max(0.01f, _timeRemaining - 15f);
        }
#endif

        // ------------------------------------------------------------- default

        public static Level[] CreateDefaultLevels()
        {
            return new Level[]
            {
                new Level
                {
                    name = "Panen Perdana",
                    targetGood = 4,
                    timeLimit = 60f,
                    brief = "Kumpulkan 4 karung siap panen dari petak sawah."
                },
                new Level
                {
                    name = "Hasil Meningkat",
                    targetGood = 6,
                    timeLimit = 75f,
                    brief = "Kumpulkan 6 karung siap panen sebelum waktu habis."
                },
                new Level
                {
                    name = "Musim Ramai",
                    targetGood = 8,
                    timeLimit = 90f,
                    brief = "Kumpulkan 8 karung siap panen."
                },
                new Level
                {
                    name = "Panen Cepat",
                    targetGood = 10,
                    timeLimit = 105f,
                    brief = "Kumpulkan 10 karung siap panen."
                },
                new Level
                {
                    name = "Panen Besar",
                    targetGood = 12,
                    timeLimit = 120f,
                    brief = "Kumpulkan 12 karung siap panen untuk menyelesaikan panen besar."
                }
            };
        }
    }
}
