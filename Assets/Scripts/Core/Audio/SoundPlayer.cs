using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 게임 소리 재생. 다른 시스템의 C# 이벤트를 듣고 SoundSettings의 소리를 틈.
    /// 로직 코드는 소리를 모름 → 소리를 바꾸거나 빼도 로직은 그대로. 씬에 하나만 둠 (GameSceneBuilder가 Audio에 배치).
    /// - 틀: 붓는 동안·굽는 동안 틀 위치에서 반복 소리, 속 넣기·뒤집기·꺼내기·넘침·탐
    /// - 붕어빵·도구·보온통, 손님, 돈, 하루 진행(시작·카운트다운·마감·결과·엔딩·업그레이드)
    /// - 배경음악·환경음 반복
    /// 소리 파일이 비어 있는 칸은 건너뜀.
    /// </summary>
    public class SoundPlayer : MonoBehaviour
    {
        [SerializeField] private SoundSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private MoneyBox moneyBox;
        [SerializeField] private MoneyDropper moneyDropper;
        [SerializeField] private InteractionController input;
        [SerializeField] private RushHour rush;
        [SerializeField] private FlipCombo combo;
        [SerializeField] private FeverTime fever;
        [SerializeField] private Weather weather;
        [SerializeField] private NewMenu newMenu;
        [SerializeField] private FirstPersonCamera look;
        [Tooltip("동시에 겹쳐 낼 수 있는 효과음 수")]
        [SerializeField] private int voices = 10;

        private class MoldLoops
        {
            public AudioSource pour;
            public AudioSource sizzle;
        }

        private readonly Dictionary<Mold, MoldLoops> molds = new Dictionary<Mold, MoldLoops>();
        private readonly List<Warmer> warmers = new List<Warmer>();
        private AudioSource[] pool;
        private int nextVoice;
        private AudioSource music;
        private AudioSource ambience;
        private AudioSource wind;
        private int lastTakeOutFrame = -1;
        private int lastCountdown = -1;

        public SoundSettings Settings => settings;

        private void Awake()
        {
            if (settings == null)
            {
                Debug.LogError($"[SoundPlayer] {name}: SoundSettings가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            pool = new AudioSource[Mathf.Max(1, voices)];
            for (int i = 0; i < pool.Length; i++) pool[i] = NewSource($"Voice{i}", transform, false);
            music = NewSource("Music", transform, true);
            ambience = NewSource("Ambience", transform, true);
            wind = NewSource("SnowWind", transform, true);
        }

        private void OnEnable()
        {
            if (settings == null) return;
            if (dayManager != null)
            {
                dayManager.DayStarted += OnDayStarted;
                dayManager.ClosingStarted += OnClosingStarted;
                dayManager.DayEnded += OnDayEnded;
                dayManager.GameCleared += OnGameCleared;
                dayManager.GameOver += OnGameOver;
            }
            if (upgradeManager != null) upgradeManager.UpgradeChosen += OnUpgradeChosen;
            if (spawner != null) spawner.CustomerArrived += OnCustomerArrived;
            if (moneyBox != null) moneyBox.Deposited += OnDeposited;
            if (moneyDropper != null) moneyDropper.MoneyDropped += OnMoneyDropped;
            if (rush != null) rush.RushStarted += OnRushStarted;
            if (fever != null) fever.FeverStarted += OnFeverStarted;
            if (newMenu != null) newMenu.Launched += OnNewMenu;
            if (look != null) look.ViewChanged += OnViewChanged;
            if (combo != null)
            {
                combo.PerfectFlip += OnPerfectFlip;
                combo.Broken += OnComboBroken;
            }
            if (input != null && input.ChangeMaker != null)
            {
                input.ChangeMaker.CoinGiven += OnChangeCoin;
                input.ChangeMaker.Finished += OnChangeFinished;
            }
            if (input != null)
            {
                input.ToolChanged += OnToolChanged;
                input.DragStarted += OnDragStarted;
                input.DragEnded += OnDragEnded;
            }
        }

        private void OnDisable()
        {
            if (dayManager != null)
            {
                dayManager.DayStarted -= OnDayStarted;
                dayManager.ClosingStarted -= OnClosingStarted;
                dayManager.DayEnded -= OnDayEnded;
                dayManager.GameCleared -= OnGameCleared;
                dayManager.GameOver -= OnGameOver;
            }
            if (upgradeManager != null) upgradeManager.UpgradeChosen -= OnUpgradeChosen;
            if (spawner != null) spawner.CustomerArrived -= OnCustomerArrived;
            if (moneyBox != null) moneyBox.Deposited -= OnDeposited;
            if (moneyDropper != null) moneyDropper.MoneyDropped -= OnMoneyDropped;
            if (rush != null) rush.RushStarted -= OnRushStarted;
            if (fever != null) fever.FeverStarted -= OnFeverStarted;
            if (newMenu != null) newMenu.Launched -= OnNewMenu;
            if (look != null) look.ViewChanged -= OnViewChanged;
            if (combo != null)
            {
                combo.PerfectFlip -= OnPerfectFlip;
                combo.Broken -= OnComboBroken;
            }
            if (input != null && input.ChangeMaker != null)
            {
                input.ChangeMaker.CoinGiven -= OnChangeCoin;
                input.ChangeMaker.Finished -= OnChangeFinished;
            }
            if (input != null)
            {
                input.ToolChanged -= OnToolChanged;
                input.DragStarted -= OnDragStarted;
                input.DragEnded -= OnDragEnded;
            }
            foreach (Mold m in molds.Keys)
            {
                if (m != null) UnhookMold(m);
            }
            molds.Clear();
            foreach (Warmer w in warmers)
            {
                if (w != null) w.Rejected -= OnWarmerRejected;
            }
            warmers.Clear();
        }

        private void Start()
        {
            if (settings == null) return;

            // 틀·보온통은 씬에 고정돼 있어서 시작할 때 한 번 찾음
            foreach (Mold m in FindObjectsByType<Mold>(FindObjectsInactive.Exclude))
            {
                var loops = new MoldLoops
                {
                    pour = NewSource("PourLoop", m.transform, true),
                    sizzle = NewSource("SizzleLoop", m.transform, true)
                };
                molds[m] = loops;
                m.FillingAdded += OnFillingAdded;
                m.Flipped += OnFlipped;
                m.TakenOut += OnTakenOut;
                m.Overflowed += OnOverflowed;
                m.SideBurnt += OnSideBurnt;
            }
            foreach (Warmer w in FindObjectsByType<Warmer>(FindObjectsInactive.Exclude))
            {
                warmers.Add(w);
                w.Rejected += OnWarmerRejected;
            }

            StartLoop(music, settings.music, settings.musicVolume);
            StartLoop(ambience, settings.ambience, settings.musicVolume);
        }

        private void Update()
        {
            // 볼륨은 매 프레임 넣음: Inspector에서 바꾸면 바로 반영
            music.volume = Volume(settings.music, settings.musicVolume);
            ambience.volume = Volume(settings.ambience, settings.musicVolume);
            UpdateWind();

            foreach (KeyValuePair<Mold, MoldLoops> pair in molds)
            {
                Mold m = pair.Key;
                if (m == null) continue;
                bool baking = m.State == MoldState.Baking || m.State == MoldState.Done;
                SetLoop(pair.Value.pour, settings.pour, m.IsPouring);
                SetLoop(pair.Value.sizzle, settings.sizzle, baking);
            }

            UpdateCountdown();
        }

        // ---- 다른 시스템(UI 등)이 부르는 것 ----
        /// <summary>소리 하나 재생 (파일이 없으면 아무것도 안 함). at이 있으면 그 위치에서 (moldSpatialBlend만큼)</summary>
        public void Play(SoundCue cue, Vector3? at = null) => PlayOn(cue, at, false);

        /// <summary>화면 버튼 소리 (일시정지 중에도 남)</summary>
        public void PlayUiClick() => PlayOn(settings != null ? settings.uiClick : null, null, true);

        private void PlayOn(SoundCue cue, Vector3? at, bool ignorePause)
        {
            if (!enabled || cue == null) return;
            AudioClip clip = cue.Pick();
            if (clip == null) return;

            AudioSource s = pool[nextVoice];
            nextVoice = (nextVoice + 1) % pool.Length;
            if (at.HasValue)
            {
                s.transform.position = at.Value;
                s.spatialBlend = settings.moldSpatialBlend;
            }
            else
            {
                s.transform.localPosition = Vector3.zero;
                s.spatialBlend = 0f;
            }
            s.pitch = 1f + Random.Range(-cue.pitchJitter, cue.pitchJitter);
            s.volume = Volume(cue, settings.sfxVolume);
            s.clip = clip;
            s.ignoreListenerPause = ignorePause;
            s.Play();
        }

        // ---- 틀 ----
        private void OnFillingAdded(Mold m, FillingType f) => Play(settings.fillingAdded, m.transform.position);
        private void OnFlipped(Mold m) => Play(settings.flip, m.transform.position);
        private void OnOverflowed(Mold m) => Play(settings.overflow, m.transform.position);
        private void OnSideBurnt(Mold m, bool front) => Play(settings.burnt, m.transform.position);

        private void OnTakenOut(Mold m, BungeoppangData data, Bungeoppang b)
        {
            lastTakeOutFrame = Time.frameCount;
            Play(settings.takeOut, m.transform.position);
        }

        private void UnhookMold(Mold m)
        {
            m.FillingAdded -= OnFillingAdded;
            m.Flipped -= OnFlipped;
            m.TakenOut -= OnTakenOut;
            m.Overflowed -= OnOverflowed;
            m.SideBurnt -= OnSideBurnt;
        }

        // ---- 붕어빵·도구 ----
        private void OnToolChanged(HandTool tool)
        {
            if (tool != HandTool.None) Play(settings.toolSelect);
        }

        private void OnDragStarted(Bungeoppang b)
        {
            // 틀에서 꺼내면서 바로 든 경우는 꺼내는 소리만
            if (Time.frameCount != lastTakeOutFrame) Play(settings.pickUp);
        }

        private void OnDragEnded(Bungeoppang b, IBungeoppangReceiver receiver)
        {
            if (receiver == null) Play(settings.putDown);
            else if (receiver is Warmer) Play(settings.warmerIn);
            // 손님에게 준 소리는 Customer.Served에서
        }

        private void OnWarmerRejected(Warmer w, Bungeoppang b) => Play(settings.warmerFull);

        // ---- 손님 ----
        private void OnCustomerArrived(Customer c)
        {
            c.Served += OnServed;
            c.Rejected += OnCustomerRejected;
            c.OrderChanged += OnOrderChanged;
            c.RequestMet += OnRequestMet;
            c.Left += OnCustomerLeft;
            Play(settings.customerArrive);
        }

        private void OnServed(Customer c, BungeoppangData data, int price) => Play(settings.serve);
        private void OnCustomerRejected(Customer c, Bungeoppang b) =>
            Play(c.LastRejectReason == RejectReason.BadQuality && settings.pickyComplain.HasClip ? settings.pickyComplain : settings.customerReject);

        private void OnOrderChanged(Customer c, FillingType from, FillingType to) => Play(settings.pickyComplain);
        private void OnRequestMet(Customer c, BungeoppangData data, int price) => Play(settings.requestMet);

        private void OnCustomerLeft(Customer c, CustomerResult result)
        {
            c.Served -= OnServed;
            c.Rejected -= OnCustomerRejected;
            c.OrderChanged -= OnOrderChanged;
            c.RequestMet -= OnRequestMet;
            c.Left -= OnCustomerLeft;
            if (result != null && result.dismissed) return; // 발표자가 보낸 손님은 소리 없이
            Play(result != null && result.completed ? settings.customerHappy : settings.customerAngry);
        }

        // ---- 돈 ----
        private void OnMoneyDropped(Money money)
        {
            money.CollectStarted += OnMoneyCollect;
            Play(settings.moneyDrop);
        }

        private void OnMoneyCollect(Money money)
        {
            money.CollectStarted -= OnMoneyCollect;
            Play(settings.moneyCollect);
        }

        private void OnDeposited(MoneyBox box, int amount, int total) => Play(settings.moneyDeposit);

        // ---- 하루 진행 ----
        private void OnDayStarted(int day, int target)
        {
            lastCountdown = -1;
            Play(settings.dayStart);
        }

        private void OnClosingStarted(int day) => Play(settings.closing);

        private void OnDayEnded(DayResult r)
        {
            // 폐업·클리어는 GameOver·GameCleared 소리만
            if (r.passed && !r.isFinalDay) Play(settings.dayPassed);
        }

        private void OnGameCleared(DayResult r) => Play(settings.gameCleared);
        private void OnGameOver(DayResult r) => Play(settings.gameOver);
        private void OnUpgradeChosen(UpgradeOption o) => Play(settings.upgradeChosen);
        private void OnRushStarted() => Play(settings.rushStart);
        private void OnFeverStarted() => Play(settings.feverStart);
        private void OnChangeCoin(int coin, int given) => Play(settings.changeCoin);
        private void OnChangeFinished(Money money, int due, int given) => Play(given == due ? settings.changeExact : settings.changeOver);
        private void OnNewMenu(FillingType f) => Play(settings.newMenu);

        private void OnViewChanged(int view)
        {
            // 하루가 끝나 저절로 전체 보기로 돌아갈 때는 조용히
            if (input == null || input.InputEnabled) Play(settings.viewChange);
        }
        private void OnPerfectFlip(Mold m, int count, int bonus) => Play(settings.comboUp, m.transform.position);
        private void OnComboBroken(Mold m, int lost) => Play(settings.comboBreak, m.transform.position);

        private void UpdateCountdown()
        {
            if (dayManager == null || dayManager.Phase != GamePhase.Open || settings.countdownSeconds <= 0) return;
            int sec = Mathf.CeilToInt(dayManager.TimeRemaining);
            if (sec <= settings.countdownSeconds && sec > 0 && sec != lastCountdown)
            {
                lastCountdown = sec;
                Play(settings.countdownTick);
            }
        }

        // 눈 오는 동안만 바람 소리. 켜고 끌 때 1초에 걸쳐 커지고 작아짐
        private void UpdateWind()
        {
            bool on = weather != null && weather.IsSnowing;
            float full = Volume(settings.snowWind, settings.musicVolume);
            if (on && !wind.isPlaying)
            {
                AudioClip clip = settings.snowWind.Pick();
                if (clip == null) return;
                wind.clip = clip;
                wind.volume = 0f;
                wind.Play();
            }
            if (!wind.isPlaying) return;
            wind.volume = Mathf.MoveTowards(wind.volume, on ? full : 0f, Mathf.Max(0.01f, full) * Time.unscaledDeltaTime);
            if (!on && wind.volume <= 0f) wind.Stop();
        }

        // ---- 도우미 ----
        private float Volume(SoundCue cue, float group) => cue.volume * group * settings.masterVolume;

        private AudioSource NewSource(string sourceName, Transform parent, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 3f;
            s.maxDistance = 30f;
            return s;
        }

        private void StartLoop(AudioSource s, SoundCue cue, float group)
        {
            AudioClip clip = cue.Pick();
            if (clip == null) return;
            s.clip = clip;
            s.volume = Volume(cue, group);
            s.Play();
        }

        // 틀 반복 소리 켜고 끄기. 켤 때마다 파일을 새로 골라 시작 위치도 흩뜨림 (틀 여러 개가 똑같이 들리지 않게)
        private void SetLoop(AudioSource s, SoundCue cue, bool on)
        {
            if (on && !s.isPlaying)
            {
                AudioClip clip = cue.Pick();
                if (clip == null) return;
                s.clip = clip;
                s.spatialBlend = settings.moldSpatialBlend;
                s.pitch = 1f + Random.Range(-cue.pitchJitter, cue.pitchJitter);
                s.time = Random.Range(0f, clip.length * 0.9f);
                s.Play();
            }
            else if (!on && s.isPlaying)
            {
                s.Stop();
            }
            if (on) s.volume = Volume(cue, settings.sfxVolume);
        }
    }
}
