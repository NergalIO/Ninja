using System;
using Ninja.Core.Audio.Models;
using UnityEngine;
using UnityEngine.Audio;

namespace Ninja.Core.Audio.Catalog
{
    [Serializable]
    public sealed class AudioEntry
    {
        [Header("Audio Property")]
        [SerializeField] private AudioId id;
        [SerializeField] private AudioClip clip;
        [SerializeField] private AudioBus bus;
        [SerializeField] private AudioMixerGroup mixerGroup;
        [SerializeField] private bool loop;

        public AudioId Id => id;
        public AudioClip Clip => clip;
        public AudioBus Bus => bus;
        public AudioMixerGroup MixerGroup => mixerGroup;
        public bool Loop => loop;
    }
}