using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyWorkshop
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class AlchemySfx : MonoBehaviour
    {
        static AlchemySfx instance;
        static readonly System.Random random = new System.Random();
        static readonly string[] clipNames =
        {
            "card_fan_1", "card_hover", "card_reserve_1", "card_reserve_2",
            "card_slide_1", "card_slide_2", "noble_visit", "token_lay_1",
            "token_select_1", "token_select_2", "token_select_3", "token_stack_1",
            "token_stack_2", "token_take", "turn_start"
        };

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource source;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }

            instance = this;
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = .78f;
            foreach (string clipName in clipNames)
            {
                AudioClip clip = Resources.Load<AudioClip>("Alchemy/Audio/" + clipName);
                if (clip != null) clips[clipName] = clip;
            }
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Play(string clipName)
        {
            if (instance == null || instance.source == null) return;
            AudioClip clip;
            if (instance.clips.TryGetValue(clipName, out clip)) instance.source.PlayOneShot(clip);
        }

        public static void PlayRandom(params string[] choices)
        {
            if (choices == null || choices.Length == 0) return;
            Play(choices[random.Next(choices.Length)]);
        }
    }
}
