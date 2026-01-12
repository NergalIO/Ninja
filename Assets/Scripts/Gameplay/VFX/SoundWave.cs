using UnityEngine;

namespace Ninja.Gameplay.VFX
{
    [RequireComponent(typeof(ParticleSystem))]
    public class SoundWave2D : MonoBehaviour
    {
        [Header("Rays")]
        [Range(16, 1024)] public int raysCount = 256;
        public float speed = 10f;

        [Header("Lifetime")]
        public float lifetime = 1.2f;          // начальный lifetime каждого луча
        public AnimationCurve intensityOverLife = AnimationCurve.EaseInOut(0, 1, 1, 0);

        [Header("Bounce")]
        public LayerMask obstacleMask;
        [Tooltip("Если препятствия сделаны Trigger-коллайдерами — включи это, чтобы лучи (и, соответственно, частицы) от них отражались.")]
        public bool includeTriggerObstacles = false;
        public float skin = 0.02f;             // отступ от поверхности после удара
        public int maxSubstepsPerFrame = 4;    // ограничитель циклов на один кадр (безопасность)
        public float minCast = 0.001f;

        [Header("Enemy hit (notify)")]
        [Tooltip("Слои, по которым SoundWave будет искать Enemy и отправлять ему событие попадания.")]
        public LayerMask enemyMask;

        [Tooltip("Если Enemy сделаны Trigger-коллайдерами — включи, чтобы попадания учитывались.")]
        public bool includeTriggerEnemies = true;

        [Tooltip("Если включено — луч/частица умирает после первого попадания в Enemy.")]
        public bool stopOnEnemyHit = true;

        [Tooltip("Если включено — один и тот же коллайдер не будет уведомляться повторно тем же лучом.")]
        public bool notifyEnemyOnlyOncePerRay = true;

        [Header("Hit penalty")]
        [Tooltip("При ударе луч теряет половину текущего remainingLife")]
        public bool halveRemainingLifeOnHit = true;

        [Header("Visual")]
        [Tooltip("Размер точки (частицы).")]
        public float width = 0.1f;
        public Color color = Color.white;

        [Header("Render (Particles)")]
        [Tooltip("Если включено — скрипт принудительно настроит ParticleSystemRenderer, чтобы эффект точно был виден.")]
        public bool forceRendererSetup = true;

        [Tooltip("Sorting Layer для частиц (актуально для 2D).")]
        public string sortingLayerName = "Default";

        [Tooltip("Sorting Order для частиц (актуально для 2D).")]
        public int sortingOrder = 50;

        [Tooltip("Материал для рендера частиц. Если не задан — будет использован fallback shader (URP Particles Unlit/Standard Unlit).")]
        public Material particleMaterialOverride;

        struct RayState
        {
            public Vector2 origin;
            public Vector2 pos;
            public Vector2 dir;
            public float remainingLife;
            public float initialLife;
            public bool alive;
            public int lastNotifiedEnemyColliderId;
        }

        ParticleSystem ps;
        ParticleSystemRenderer psr;
        ParticleSystem.Particle[] particles;
        RayState[] rays;

        static Material s_FallbackParticleMaterial;
        readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[1];
        readonly RaycastHit2D[] enemyHitBuffer = new RaycastHit2D[1];

        void Awake()
        {
            EnsureParticleSystem();
            ConfigureParticleSystem();
        }

        void EnsureParticleSystem()
        {
            if (ps != null) return;

            ps = GetComponent<ParticleSystem>();
            if (ps == null)
                ps = gameObject.AddComponent<ParticleSystem>();

            psr = GetComponent<ParticleSystemRenderer>();
        }

        void ConfigureParticleSystem()
        {
            if (ps == null) return;

            // Настраиваемся под "ручное" управление частицами (мы сами задаём позиции/цвета через SetParticles).
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;

            if (forceRendererSetup && psr != null)
            {
                psr.enabled = true;
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.sortingLayerName = sortingLayerName;
                psr.sortingOrder = sortingOrder;

                if (particleMaterialOverride != null)
                {
                    psr.sharedMaterial = particleMaterialOverride;
                }
                else
                {
                    EnsureFallbackMaterial();
                    if (s_FallbackParticleMaterial != null)
                        psr.sharedMaterial = s_FallbackParticleMaterial;
                }
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        static void EnsureFallbackMaterial()
        {
            if (s_FallbackParticleMaterial != null) return;

            // URP: наиболее вероятный вариант.
            var urp = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (urp != null)
            {
                s_FallbackParticleMaterial = new Material(urp);
                return;
            }

            // Built-in pipeline fallback.
            var legacy = Shader.Find("Particles/Standard Unlit");
            if (legacy != null)
            {
                s_FallbackParticleMaterial = new Material(legacy);
            }
        }

        /// <summary>Запуск эффекта из точки origin.</summary>
        public void StartPing(Vector2 origin)
        {
            EnsureParticleSystem();
            ConfigureParticleSystem();

            transform.position = origin;

            rays = new RayState[raysCount];
            particles = new ParticleSystem.Particle[raysCount];

            // Обновляем лимиты/визуал под текущее raysCount.
            if (ps == null) return;

            var main = ps.main;
            main.maxParticles = raysCount;
            main.startSize = width;
            main.startColor = new Color(color.r, color.g, color.b, 1f);
            // Держим частицы "живыми" долго, а видимость контролируем сами (alpha/remainingLifetime).
            main.startLifetime = Mathf.Max(999f, lifetime + 1f);
            main.duration = Mathf.Max(0.01f, lifetime);

            for (int i = 0; i < raysCount; i++)
            {
                float a = (i / (float)raysCount) * Mathf.PI * 2f;
                Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));

                rays[i] = new RayState
                {
                    origin = origin,
                    pos = origin,
                    dir = dir.normalized,
                    remainingLife = lifetime,
                    initialLife = lifetime,
                    alive = true,
                    lastNotifiedEnemyColliderId = 0
                };

                particles[i] = new ParticleSystem.Particle
                {
                    position = origin,
                    startColor = new Color(color.r, color.g, color.b, 1f),
                    startSize = width,
                    startLifetime = 999f,
                    remainingLifetime = 999f,
                    velocity = Vector3.zero
                };
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.SetParticles(particles, particles.Length);
            ps.Play();
        }

        void Update()
        {
            if (rays == null || rays.Length == 0) return;

            float dt = Time.deltaTime;
            float stepDist = speed * dt;

            int aliveCount = 0;

            for (int i = 0; i < rays.Length; i++)
            {
                var r = rays[i];
                if (!r.alive)
                {
                    // Скрываем частицу, если луч мёртв.
                    var pDead = particles[i];
                    pDead.remainingLifetime = 0f;
                    particles[i] = pDead;
                    continue;
                }

                // убывает время жизни
                r.remainingLife -= dt;
                if (r.remainingLife <= 0f)
                {
                    r.alive = false;
                    r.remainingLife = 0f;
                    rays[i] = r;

                    var pDead = particles[i];
                    pDead.remainingLifetime = 0f;
                    particles[i] = pDead;
                    continue;
                }

                // симуляция движения с отражениями
                float remainingDist = stepDist;
                int sub = 0;

                while (remainingDist > minCast && sub < maxSubstepsPerFrame)
                {
                    sub++;

                    var obstacleFilter = new ContactFilter2D
                    {
                        useLayerMask = true,
                        layerMask = obstacleMask,
                        useTriggers = includeTriggerObstacles
                    };

                    var enemyFilter = new ContactFilter2D
                    {
                        useLayerMask = true,
                        layerMask = enemyMask,
                        useTriggers = includeTriggerEnemies
                    };

                    int obstacleHitCount = Physics2D.Raycast(r.pos, r.dir, obstacleFilter, hitBuffer, remainingDist);
                    bool hasObstacleHit = obstacleHitCount > 0 && hitBuffer[0].collider;
                    RaycastHit2D obstacleHit = hasObstacleHit ? hitBuffer[0] : default;

                    int enemyHitCount = Physics2D.Raycast(r.pos, r.dir, enemyFilter, enemyHitBuffer, remainingDist);
                    bool hasEnemyHit = enemyHitCount > 0 && enemyHitBuffer[0].collider;
                    RaycastHit2D enemyHit = hasEnemyHit ? enemyHitBuffer[0] : default;

                    // Если ближайшее столкновение — с Enemy, то уведомляем его.
                    if (hasEnemyHit && (!hasObstacleHit || enemyHit.distance <= obstacleHit.distance))
                    {
                        int enemyColliderId = enemyHit.collider.GetInstanceID();
                        bool alreadyNotified = notifyEnemyOnlyOncePerRay && r.lastNotifiedEnemyColliderId == enemyColliderId;

                        // доходим до точки удара
                        Vector2 hitPoint = enemyHit.point;
                        float traveled = enemyHit.distance;
                        r.pos = hitPoint + r.dir * skin;

                        if (!alreadyNotified)
                        {
                            r.lastNotifiedEnemyColliderId = enemyColliderId;

                            float life01Now = (r.initialLife <= 0.0001f) ? 0f : Mathf.Clamp01(r.remainingLife / r.initialLife);
                            float intensity01Now = Mathf.Clamp01(intensityOverLife.Evaluate(1f - life01Now));

                            var receiver = enemyHit.collider.GetComponentInParent<ISoundWaveReceiver>();
                            if (receiver != null)
                            {
                                float age = r.initialLife - r.remainingLife;
                                SoundWaveHitInfo info = new SoundWaveHitInfo(
                                    waveOrigin: r.origin,
                                    rayDirection: r.dir,
                                    hitPoint: hitPoint,
                                    intensity01: intensity01Now,
                                    remainingLife: r.remainingLife,
                                    initialLife: r.initialLife,
                                    age: age,
                                    lifetime: r.initialLife
                                );
                                receiver.OnSoundWaveHit(in info);
                            }
                        }

                        remainingDist -= traveled;

                        if (stopOnEnemyHit)
                        {
                            r.alive = false;
                            break;
                        }

                        // иначе "пролетаем сквозь" Enemy (после уведомления) и продолжаем движение на остаток дистанции.
                        continue;
                    }

                    if (hasObstacleHit)
                    {
                        RaycastHit2D hit = obstacleHit;
                        // доходим до точки удара
                        Vector2 hitPoint = hit.point;
                        float traveled = hit.distance;
                        r.pos = hitPoint + hit.normal * skin;

                        // "штраф" по lifetime
                        if (halveRemainingLifeOnHit)
                            r.remainingLife *= 0.5f;

                        // отражение
                        r.dir = Vector2.Reflect(r.dir, hit.normal).normalized;

                        // продолжаем на остаток дистанции
                        remainingDist -= traveled;
                        if (r.remainingLife <= 0.01f)
                        {
                            r.remainingLife = 0f;
                            r.alive = false;
                            break;
                        }
                    }
                    else
                    {
                        r.pos += r.dir * remainingDist;
                        remainingDist = 0f;
                    }
                }

                rays[i] = r;

                if (!r.alive)
                {
                    // Скрываем частицу сразу, если луч умер в процессе сабстепов (например, при попадании в Enemy).
                    var pDead = particles[i];
                    pDead.remainingLifetime = 0f;
                    particles[i] = pDead;
                    continue;
                }

                aliveCount++;
                float life01 = (r.initialLife <= 0.0001f) ? 0f : Mathf.Clamp01(r.remainingLife / r.initialLife);
                float intensity = intensityOverLife.Evaluate(1f - life01); // 0->start,1->end

                // Обновляем частицу: позиция и alpha.
                var p = particles[i];
                p.position = r.pos;
                p.startSize = width;
                p.startColor = new Color(color.r, color.g, color.b, Mathf.Clamp01(intensity));
                p.remainingLifetime = 999f;
                particles[i] = p;
            }

            if (aliveCount == 0)
            {
                Destroy(gameObject);
                return;
            }

            ps.SetParticles(particles, particles.Length);
        }
    }
}