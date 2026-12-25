using System;
using HUSEscape.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HUSEscape.World
{
    /// <summary>Scene-local presentation. Reads existing lamp/battery and cinematic state.</summary>
    [DefaultExecutionOrder(450)]
    public sealed class V445Atmosphere : MonoBehaviour
    {
        public JourneySceneEntry entry;
        public MidnightCinematic film;
        public Light[] leafProjectors = Array.Empty<Light>();
        public Light[] wornFixtures = Array.Empty<Light>();
        public Renderer[] atmosphericCards = Array.Empty<Renderer>();
        public Texture flashlightCookie;
        public Material dust;
        public Volume grading;
        public Volume cinematicLook;
        private float[] intensity;
        private Quaternion[] leafRest;
        private PlayerHeldItem hands;
        private Light lamp;
        private ParticleSystem motes;
        private float nextResolve;
        private int tier = -1;

        private void Awake()
        {
            leafRest = new Quaternion[leafProjectors.Length];
            for (int i=0;i<leafRest.Length;i++) if (leafProjectors[i]) leafRest[i] = leafProjectors[i].transform.localRotation;
            intensity = new float[wornFixtures.Length];
            for (int i=0;i<wornFixtures.Length;i++)
                if (wornFixtures[i]) intensity[i] = wornFixtures[i].intensity;
            if (entry && entry.player) hands = entry.player.GetComponentInChildren<PlayerHeldItem>(true);
        }

        private void LateUpdate()
        {
            int requested = QualitySettings.GetQualityLevel();
            if (requested != tier)
            {
                tier = requested;
                if (Array.IndexOf(Environment.GetCommandLineArgs(),"-hus-v18-perf") >= 0 &&
                    GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)
                    Debug.Log($"[V44.5 player] {gameObject.scene.name} {QualitySettings.names[tier]}: scale={asset.renderScale:F2}, shadows={asset.shadowDistance:F0}");
                foreach (var card in atmosphericCards) if (card) card.enabled = tier >= 1;
                if (grading && grading.profile.TryGet<FilmGrain>(out var grain))
                    grain.active = tier >= 2;
            }
            bool opening = film && film.Playing;
            if (grading)
                grading.weight = Mathf.MoveTowards(grading.weight,opening ? 0 : 1,Time.unscaledDeltaTime*4);
            if (cinematicLook)
                cinematicLook.weight = Mathf.MoveTowards(cinematicLook.weight,opening ? 1 : 0,Time.unscaledDeltaTime*4);

            bool quiet = GuardCaptureSequence.ReduceEffects || opening;
            UpdateFixtures(quiet);
            for (int i=0;i<leafRest.Length;i++)
                if (leafProjectors[i])
                {
                    float sway = quiet || tier==0 ? 0 : Mathf.Sin(Time.time*.69f+i*1.83f);
                    leafProjectors[i].transform.localRotation = leafRest[i] * Quaternion.Euler(.42f*sway,.51f*sway,.14f*sway);
                }
            UpdateLamp(quiet);
        }

        private void UpdateFixtures(bool quiet)
        {
            float time = Time.time;
            for (int i=0;i<wornFixtures.Length;i++)
            {
                var light = wornFixtures[i];
                if (!light) continue;
                float slowFault = Mathf.PerlinNoise(i*4.27f+1,time*.24f);
                float dips = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.59f,.81f,slowFault));
                float shimmer = .65f+.35f*Mathf.Sin(time*14f + i);
                light.intensity = intensity[i]*(quiet ? 1f : 1f-dips*.21f*shimmer);
            }
        }

        private void UpdateLamp(bool quiet)
        {
            if (!entry) return;
            if (!lamp)
            {
                if (Time.unscaledTime < nextResolve) return;
                nextResolve = Time.unscaledTime + .35f;
                if (!hands && entry.player) hands = entry.player.GetComponentInChildren<PlayerHeldItem>(true);
                lamp = hands ? hands.PresentationLamp : null;
                if (!lamp) return;
                lamp.cookie = flashlightCookie;
                lamp.spotAngle = 46;
                lamp.innerSpotAngle = 23;
                lamp.color = new Color(.91f,.95f,1);
                lamp.shadowStrength = .79f;
                lamp.shadowBias = .095f;
                lamp.shadowNormalBias = .23f;
                lamp.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier = 0;
                if (dust) motes = CreateDust(lamp.transform);
            }
            float remaining = entry.Gadgets ? entry.Gadgets.Battery/100f : 1f;
            float fade = Mathf.Lerp(.27f,1,Mathf.SmoothStep(0f,1f,remaining));
            float weak = 1-Mathf.Clamp01(remaining/.14f);
            float fault = quiet ? 0 : weak * .17f * Mathf.PerlinNoise(2.7f,Time.time*4.5f);
            lamp.intensity = 8.2f * fade * (1-fault);
            lamp.range = Mathf.Lerp(8f,17f,fade);
            var shadows = tier >= 2 ? LightShadows.Soft : LightShadows.None;
            if (lamp.shadows != shadows) lamp.shadows = shadows;
            if (motes)
            {
                var emission = motes.emission;
                emission.enabled = lamp.enabled && tier >= 2 && !quiet;
                emission.rateOverTime = 13*fade;
            }
        }

        private ParticleSystem CreateDust(Transform light)
        {
            var host = new GameObject("Dust in the handheld beam");
            host.transform.SetParent(light,false);
            host.transform.localPosition = Vector3.forward*.18f;
            host.transform.localRotation = Quaternion.identity;
            var particles = host.AddComponent<ParticleSystem>();
            particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.65f,1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.10f,.29f);
            main.startSize = new ParticleSystem.MinMaxCurve(.009f,.019f);
            main.startColor = new Color(.65f,.78f,.86f,.10f);
            main.maxParticles = 24;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14;
            shape.radius = .16f;
            shape.length = 1.7f;
            shape.radiusThickness = 1;
            shape.shapeType = ParticleSystemShapeType.ConeVolume;
            var noise = particles.noise;
            noise.enabled = true;
            noise.strength = .075f;
            noise.frequency = .48f;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = dust;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var emission = particles.emission;
            emission.enabled = false;
            particles.Play();
            return particles;
        }
    }
}
