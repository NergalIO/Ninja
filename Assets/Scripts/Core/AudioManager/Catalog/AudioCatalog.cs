using System.Collections.Generic;
using Ninja.Core.Audio.Models;
using UnityEngine;

namespace Ninja.Core.Audio.Catalog
{
    [CreateAssetMenu(fileName = "AudioCatalog", menuName = "Audio/Audio Catalog")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [Header("Entries")]
        [SerializeField] private List<AudioEntry> entries = new();

        private Dictionary<AudioId, List<AudioEntry>> _lookup;

        private void OnEnable()
        {
            BuildLookup();
        }

        private void BuildLookup()
        {
            _lookup = new();

            if (entries == null)
                return;

            foreach (var entry in entries)
            {
                if (entry == null)
                    continue;
                
                if (!_lookup.TryGetValue(entry.Id, out var list))
                {
                    list = new List<AudioEntry>();
                    _lookup[entry.Id] = list;
                }
                
                list.Add(entry);
            }
        }

        public bool TryGetRandom(AudioId id, out AudioEntry entry)
        {
            if (!TryGetAll(id, out var list) || list.Count == 0)
            {
                entry = null;
                return false;
            }

            int randIndex = list.Count > 1 ? Random.Range(0, list.Count) : 0;
            entry = list[randIndex];
            return entry != null;
        }

        public bool TryGetAll(AudioId id, out List<AudioEntry> entries)
        {
            if (_lookup == null)
                BuildLookup();
            
            if (!_lookup.TryGetValue(id, out var list) || list.Count == 0)
            {
                entries = null;
                return false;
            }

            entries = list;
            return entries != null;
        }
    }
}