using UnityEngine;

namespace AlchemyWorkshop
{
    public static class AlchemyAudioSettings
    {
        const string EnabledKey="AlchemyWorkshop.AudioEnabled";
        const string VolumeKey="AlchemyWorkshop.AudioVolume";

        public static bool IsEnabled{get{return PlayerPrefs.GetInt(EnabledKey,1)!=0;}}
        public static float Volume{get{return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey,1f));}}

        public static void Apply()
        {
            AudioListener.volume=IsEnabled?Volume:0f;
        }

        public static void SetEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(EnabledKey,enabled?1:0);
            PlayerPrefs.Save();
            Apply();
        }

        public static void SetVolume(float volume)
        {
            PlayerPrefs.SetFloat(VolumeKey,Mathf.Clamp01(volume));
            PlayerPrefs.Save();
            Apply();
        }
    }
}
