using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 파티클 효과. SoundPlayer처럼 다른 시스템의 C# 이벤트·getter만 읽음 → 효과를 빼거나 바꿔도 로직은 그대로.
    /// 파티클 시스템 3개(김·연기 / 반죽 방울 / 반짝임)를 Play 때 코드로 만들고, 필요한 자리에 직접 뿌림(Emit).
    /// 그래서 붕어빵이 서빙돼서 사라져도 이미 나온 김은 자연스럽게 흩어짐.
    /// - 틀: 굽는 동안 김 (딱 좋음을 넘으면 점점 회색 → 타면 검은 연기), 탄 순간 연기, 뒤집기·꺼내기 순간 김, 반죽 넘침 방울
    /// - 꺼낸 붕어빵: 따뜻할수록 김이 많이, 식으면 안 남
    /// - 돈: 손님이 놓을 때·걷을 때·돈통에 들어갈 때 반짝임
    /// - 피버 타임: 틀마다 계속 반짝임
    /// - 황금 붕어빵: 나온 순간·들고 있는 동안·손님이 받은 순간 반짝임
    /// 씬에 하나만 둠 (GameSceneBuilder가 Effects에 배치).
    /// </summary>
    public class EffectPlayer : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private EffectSettings settings;
        [SerializeField] private MoneyBox moneyBox;
        [SerializeField] private MoneyDropper moneyDropper;
        [Tooltip("피버 타임 (없어도 됨)")]
        [SerializeField] private FeverTime fever;

        // 초당 개수를 프레임마다 나눠 뿌리려고 남은 소수점을 모아 둠
        private class MoldEmitter
        {
            public Mold mold;
            public float steam;
            public float drip;
            public float sparkle;
        }

        private class BreadEmitter
        {
            public Bungeoppang bread;
            public float steam;
            public float sparkle;
        }

        private readonly List<MoldEmitter> molds = new List<MoldEmitter>();
        private readonly List<BreadEmitter> breads = new List<BreadEmitter>();
        private ParticleSystem puffs;    // 김·연기
        private ParticleSystem drops;    // 반죽 방울 (떨어져서 틀 위에 멈춤)
        private ParticleSystem sparkles; // 돈 반짝임
        private MaterialPropertyBlock block;
        private CustomerSpawner spawner; // 씬에서 찾음 (손님이 황금 붕어빵을 받을 때)

        public EffectSettings Settings => settings;

        private void Awake()
        {
            if (settings == null || settings.puffMaterial == null || settings.sparkleMaterial == null)
            {
                Debug.LogError($"[EffectPlayer] {name}: EffectSettings 또는 재질이 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            block = new MaterialPropertyBlock();
            puffs = NewSystem("Puffs", settings.puffMaterial, 600);
            SetFade(puffs, 0.12f, 1f);
            SetGrow(puffs, 0.6f, 1.7f);
            SetDrag(puffs, 0.6f);
            ParticleSystem.NoiseModule noise = puffs.noise;
            noise.enabled = true;
            noise.frequency = 1.2f;
            noise.scrollSpeed = 0.4f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            drops = NewSystem("BatterDrops", settings.puffMaterial, 200);
            SetFade(drops, 0f, 0.7f);
            ParticleSystem.MainModule dropMain = drops.main;
            dropMain.gravityModifier = 1f;

            sparkles = NewSystem("Sparkles", settings.sparkleMaterial, 200);
            SetFade(sparkles, 0f, 0.5f);
            SetGrow(sparkles, 1f, 0f);
            SetDrag(sparkles, 2f);
            ParticleSystem.RotationOverLifetimeModule spin = sparkles.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-4f, 4f); // 라디안/초
        }

        private void OnEnable()
        {
            if (moneyBox != null) moneyBox.Deposited += OnDeposited;
            if (moneyDropper != null) moneyDropper.MoneyDropped += OnMoneyDropped;
            if (fever != null) fever.FeverStarted += OnFeverStarted;
        }

        private void OnDisable()
        {
            if (moneyBox != null) moneyBox.Deposited -= OnDeposited;
            if (moneyDropper != null) moneyDropper.MoneyDropped -= OnMoneyDropped;
            if (fever != null) fever.FeverStarted -= OnFeverStarted;
            foreach (MoldEmitter e in molds)
            {
                if (e.mold != null) UnhookMold(e.mold);
            }
            if (spawner != null) spawner.CustomerArrived -= OnCustomerArrived;
            molds.Clear();
            breads.Clear();
        }

        private void Start()
        {
            // 틀은 씬에 고정돼 있어서 시작할 때 한 번 찾음
            foreach (Mold m in FindObjectsByType<Mold>(FindObjectsInactive.Exclude))
            {
                molds.Add(new MoldEmitter { mold = m });
                m.Flipped += OnFlipped;
                m.TakenOut += OnTakenOut;
                m.Overflowed += OnOverflowed;
                m.SideBurnt += OnSideBurnt;
            }

            spawner = FindAnyObjectByType<CustomerSpawner>();
            if (spawner != null) spawner.CustomerArrived += OnCustomerArrived;

            // 반죽 방울이 떨어져 멈추는 바닥 = 틀 쇠판 윗면 높이
            if (molds.Count > 0)
            {
                var floor = new GameObject("DropFloor").transform;
                floor.SetParent(transform, false);
                floor.position = molds[0].mold.transform.position + Vector3.up * 0.1f;
                ParticleSystem.CollisionModule col = drops.collision;
                col.enabled = true;
                col.type = ParticleSystemCollisionType.Planes;
                col.SetPlane(0, floor);
                col.dampen = 1f;
                col.bounce = 0.05f;
                col.lifetimeLoss = 0f;
                col.radiusScale = 0.5f;
            }
        }

        private void Update()
        {
            // Inspector에서 바꾸면 바로 반영되게 매 프레임 넣음
            ParticleSystem.NoiseModule noise = puffs.noise;
            noise.strength = settings.steamWobble;
            block.SetColor(BaseColorId, settings.sparkleColor);
            sparkles.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(block);

            float dt = Time.deltaTime;
            foreach (MoldEmitter e in molds) UpdateMold(e, dt);

            breads.RemoveAll(e => e.bread == null);
            foreach (BreadEmitter e in breads) UpdateBread(e, dt);
        }

        // ---- 틀 ----
        private void UpdateMold(MoldEmitter e, float dt)
        {
            Mold m = e.mold;
            if (m == null || m.Settings == null) return;

            bool baking = m.State == MoldState.Baking || m.State == MoldState.Done;
            if (baking)
            {
                float smoke = SmokeAmount(m);
                float rate = Mathf.Lerp(settings.moldSteamRate, settings.smokeRate, smoke);
                int n = Take(ref e.steam, rate * dt);
                for (int i = 0; i < n; i++) EmitPuff(MoldPoint(m), smoke, 0.05f);
            }
            else
            {
                e.steam = 0f;
            }

            if (fever != null && fever.IsFever)
            {
                int n = Take(ref e.sparkle, settings.feverSparkleRate * dt);
                for (int i = 0; i < n; i++) EmitSparkles(MoldPoint(m), 1);
            }

            // 넘친 채로 계속 부으면 가장자리로 방울이 흘러넘침
            if (m.IsPouring && m.IsOverflowed)
            {
                int n = Take(ref e.drip, settings.overflowDripRate * dt);
                for (int i = 0; i < n; i++) EmitDrop(m);
            }
            else
            {
                e.drip = 0f;
            }
        }

        /// <summary>0 = 김, 1 = 검은 연기. 어느 한 면이라도 딱 좋음(perfectMax)을 넘으면 회색 → 탐(burntThreshold)에서 연기</summary>
        private static float SmokeAmount(Mold m)
        {
            float worst = Mathf.Max(m.FrontDoneness, m.BackDoneness);
            return Mathf.InverseLerp(m.Settings.perfectMax, m.Settings.burntThreshold, worst);
        }

        private void OnFlipped(Mold m)
        {
            float smoke = m.Settings != null ? SmokeAmount(m) : 0f;
            for (int i = 0; i < settings.flipBurst; i++) EmitPuff(MoldPoint(m), smoke, settings.burstSpread);
        }

        private void OnTakenOut(Mold m, BungeoppangData data, Bungeoppang b)
        {
            float smoke = m.Settings != null ? SmokeAmount(m) : 0f;
            for (int i = 0; i < settings.takeOutBurst; i++) EmitPuff(MoldPoint(m), smoke, settings.burstSpread);
            if (b != null) breads.Add(new BreadEmitter { bread = b });
            if (data.golden) EmitSparkles(MoldPoint(m) + Vector3.up * 0.15f, settings.goldenBurst);
        }

        private void OnFeverStarted()
        {
            foreach (MoldEmitter e in molds)
            {
                if (e.mold == null) continue;
                for (int i = 0; i < settings.feverStartBurst; i++) EmitSparkles(MoldPoint(e.mold), 1);
            }
        }

        private void OnOverflowed(Mold m)
        {
            for (int i = 0; i < settings.overflowBurst; i++) EmitDrop(m);
        }

        private void OnSideBurnt(Mold m, bool front)
        {
            for (int i = 0; i < settings.burntBurst; i++) EmitPuff(MoldPoint(m), 1f, settings.burstSpread);
        }

        private void UnhookMold(Mold m)
        {
            m.Flipped -= OnFlipped;
            m.TakenOut -= OnTakenOut;
            m.Overflowed -= OnOverflowed;
            m.SideBurnt -= OnSideBurnt;
        }

        // ---- 꺼낸 붕어빵 ----
        private void UpdateBread(BreadEmitter e, float dt)
        {
            Bungeoppang b = e.bread;
            if (b.IsGolden && b.gameObject.activeInHierarchy)
            {
                int s = Take(ref e.sparkle, settings.goldenSparkleRate * dt);
                for (int i = 0; i < s; i++)
                    EmitSparkles(b.transform.position + Vector3.up * settings.breadEmitHeight + Flat(Random.insideUnitCircle * 0.2f), 1);
            }
            if (!b.gameObject.activeInHierarchy || b.IsCold)
            {
                e.steam = 0f;
                return;
            }
            float rate = settings.breadSteamRate * b.Temperature * (b.IsHeld ? settings.heldSteamScale : 1f);
            int n = Take(ref e.steam, rate * dt);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = b.transform.position + Vector3.up * settings.breadEmitHeight + Flat(Random.insideUnitCircle * 0.12f);
                EmitPuff(p, 0f, 0.03f);
            }
        }

        // ---- 손님 ----
        private void OnCustomerArrived(Customer c) => c.Served += OnServed; // 손님이 사라지면 구독도 같이 사라짐

        private void OnServed(Customer c, BungeoppangData data, int price)
        {
            if (data.golden) EmitSparkles(c.transform.position + Vector3.up * 0.4f, settings.goldenServeBurst);
        }

        // ---- 돈 ----
        private void OnMoneyDropped(Money money)
        {
            money.CollectStarted += OnMoneyCollect;
            EmitSparkles(money.transform.position + Vector3.up * 0.05f, settings.moneyDropBurst);
        }

        private void OnMoneyCollect(Money money)
        {
            money.CollectStarted -= OnMoneyCollect;
            EmitSparkles(money.transform.position + Vector3.up * 0.05f, settings.moneyCollectBurst);
        }

        private void OnDeposited(MoneyBox box, int amount, int total) => EmitSparkles(box.DropPoint, settings.depositBurst);

        // ---- 뿌리기 ----
        /// <summary>김(smoke 0) ~ 연기(smoke 1) 한 덩이. spread: 옆으로 퍼지는 속도</summary>
        private void EmitPuff(Vector3 pos, float smoke, float spread)
        {
            Vector3 velocity = Vector3.up * Random.Range(settings.steamRiseSpeed.x, settings.steamRiseSpeed.y)
                               + Flat(Random.insideUnitCircle * spread);
            float size = Random.Range(settings.steamSize.x, settings.steamSize.y) * Mathf.Lerp(1f, settings.smokeSizeScale, smoke);
            float life = Random.Range(settings.steamLifetime.x, settings.steamLifetime.y);
            Emit(puffs, pos, velocity, size, life, Color.Lerp(settings.steamColor, settings.smokeColor, smoke));
        }

        /// <summary>반죽 방울: 틀 홈 가장자리에서 바깥·위로 튐</summary>
        private void EmitDrop(Mold m)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector2 area = settings.moldEmitArea;
            Vector3 local = new Vector3(dir.x * area.x, settings.moldEmitHeight * 0.6f, dir.y * area.y);
            Vector3 pos = m.transform.TransformPoint(local);
            Vector3 outward = m.transform.TransformDirection(new Vector3(dir.x, 0f, dir.y));
            Vector3 velocity = outward * (settings.dropSpeed * Random.Range(0.4f, 1f)) + Vector3.up * Random.Range(0.6f, 1.3f);
            float size = Random.Range(settings.dropSize.x, settings.dropSize.y);
            Emit(drops, pos, velocity, size, Random.Range(1f, 1.6f), settings.batterColor);
        }

        private void EmitSparkles(Vector3 pos, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = Random.insideUnitSphere * settings.sparkleSpeed + Vector3.up * settings.sparkleSpeed * 0.6f;
                float size = Random.Range(settings.sparkleSize.x, settings.sparkleSize.y);
                float life = Random.Range(settings.sparkleLifetime.x, settings.sparkleLifetime.y);
                Emit(sparkles, pos + Random.insideUnitSphere * 0.08f, velocity, size, life, Color.white);
            }
        }

        private Vector3 MoldPoint(Mold m)
        {
            Vector2 area = settings.moldEmitArea;
            return m.transform.TransformPoint(new Vector3(
                Random.Range(-area.x, area.x), settings.moldEmitHeight, Random.Range(-area.y, area.y)));
        }

        private static void Emit(ParticleSystem ps, Vector3 pos, Vector3 velocity, float size, float life, Color color)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = velocity,
                startSize = size,
                startLifetime = life,
                startColor = color,
                rotation = Random.Range(0f, 360f),
                applyShapeToPosition = false
            };
            ps.Emit(p, 1);
        }

        /// <summary>이번 프레임에 뿌릴 개수 (소수점은 다음 프레임으로 넘김)</summary>
        private static int Take(ref float acc, float add)
        {
            acc += add;
            int n = Mathf.FloorToInt(acc);
            acc -= n;
            return n;
        }

        private static Vector3 Flat(Vector2 v) => new Vector3(v.x, 0f, v.y);

        // ---- 파티클 시스템 만들기 ----
        private ParticleSystem NewSystem(string systemName, Material material, int maxParticles)
        {
            var go = new GameObject(systemName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false; // 직접 Emit
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();
            return ps;
        }

        /// <summary>나타났다가(fadeIn까지) 사라짐(fadeOutStart부터 끝까지)</summary>
        private static void SetFade(ParticleSystem ps, float fadeIn, float fadeOutStart)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(fadeIn > 0f ? 0f : 1f, 0f),
                    new GradientAlphaKey(1f, Mathf.Max(fadeIn, 0.001f)),
                    new GradientAlphaKey(1f, Mathf.Min(fadeOutStart, 0.999f)),
                    new GradientAlphaKey(0f, 1f)
                });
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = gradient;
        }

        private static void SetGrow(ParticleSystem ps, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        private static void SetDrag(ParticleSystem ps, float drag)
        {
            ParticleSystem.LimitVelocityOverLifetimeModule limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.drag = drag;
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;
            limit.limit = 100f;
        }
    }
}
