using UnityEngine;

namespace AlchemyWorkshop
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class AlchemyBgm : MonoBehaviour
    {
        const string MusicResource = "Alchemy/Audio/Loop_The_Old_Tower_Inn";
        static AlchemyBgm instance;

        AudioSource source;

        public static void EnsurePlaying()
        {
            if (instance != null) return;
            new GameObject("Alchemy Workshop BGM").AddComponent<AlchemyBgm>();
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = .24f;
            source.clip = Resources.Load<AudioClip>(MusicResource);
            if (source.clip != null) source.Play();
            else Debug.LogWarning("Alchemy Workshop BGM clip was not found at Resources/" + MusicResource + ".");
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
