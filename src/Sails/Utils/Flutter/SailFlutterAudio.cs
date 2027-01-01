// Reuses native spatial flap audio, driven explicitly by procedural sail flutter.
using System;
using MoreSailwindSails.Sails.Utils.Prefabs;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Flutter
{
    internal sealed class SailFlutterAudio : MonoBehaviour
    {
        [SerializeField]
        private Sail sail;

        [SerializeField]
        private AudioSource source;

        private float pitchCooldown;

        internal static SailFlutterAudio Configure(Sail sail, Sail donor, bool snap = false)
        {
            var native = donor.GetComponentInChildren<SailFlapAudio>(includeInactive: true);
            if (!native || !native.flapAudio)
                throw new InvalidOperationException("Expected the donor sail's flap audio source.");
            var audio = sail.gameObject.AddComponent<SailFlutterAudio>();
            audio.sail = sail;
            var node = SailPrefab.NewNode(name: "Flutter audio", parent: sail.transform);
            var source = native.flapAudio;
            audio.source = node.gameObject.AddComponent<AudioSource>();
            audio.source.clip = source.clip;
            audio.source.loop = source.loop;
            audio.source.outputAudioMixerGroup = source.outputAudioMixerGroup;
            audio.source.spatialize = source.spatialize;
            audio.source.spatialBlend = source.spatialBlend;
            audio.source.minDistance = source.minDistance;
            audio.source.maxDistance = source.maxDistance;
            audio.source.rolloffMode = source.rolloffMode;
            audio.source.dopplerLevel = source.dopplerLevel;
            audio.source.spread = source.spread;
            if (source.rolloffMode == AudioRolloffMode.Custom)
                audio.source.SetCustomCurve(
                    AudioSourceCurveType.CustomRolloff,
                    source.GetCustomCurve(AudioSourceCurveType.CustomRolloff)
                );
            if (snap)
            {
                // Awake spawns the hinge snap. Procedural flutter replaces Update.
                var flap = node.gameObject.AddComponent<SailFlapAudio>();
                flap.flapAudio = audio.source;
                flap.enabled = false;
            }
            audio.source.playOnAwake = false;
            audio.Silence();
            return audio;
        }

        private void Awake() => Silence();

        private void OnDisable() => Silence();

        internal void Silence()
        {
            if (!source)
                return;
            source.volume = 0;
            source.Stop();
            source.enabled = false;
        }

        internal void SetFlutter(float strength, float deployment, bool supported)
        {
            if (
                !isActiveAndEnabled
                || !supported
                || !sail
                || !source
                || !GameState.playing
                || GameState.currentShipyard
                || GameState.currentlyLoading
                || GameState.shipyardUpdatingOrder
                || (sail.damage && sail.damage.sunk)
                || Time.deltaTime <= 0
            )
            {
                Silence();
                return;
            }
            float volume = SailFlutterAudioResponse.Volume(
                strength: strength,
                deployment: deployment
            );
            if (volume <= 0.01f)
            {
                Silence();
                return;
            }
            source.transform.position = sail.windcenter.position;
            if (pitchCooldown <= 0)
            {
                pitchCooldown = UnityEngine.Random.Range(min: 1f, max: 4f);
                source.pitch = UnityEngine.Random.Range(min: 0.6f, max: 1.2f);
            }
            pitchCooldown -= Time.deltaTime;
            source.volume = volume;
            source.enabled = true;
            source.mute = false;
            if (!source.isPlaying)
                source.Play();
        }
    }
}
