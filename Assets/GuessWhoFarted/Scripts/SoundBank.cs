using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// The game's sound clips (downloaded, see Assets/ThirdParty/Sounds/CREDITS.txt).
    /// Lives at Resources/SoundBank so any script can play a sound with <see cref="Sfx"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Guess Who Farted/Sound Bank")]
    public class SoundBank : ScriptableObject
    {
        public AudioClip[] farts;
        public AudioClip[] coughs;
        public AudioClip[] rulerHits;
        public AudioClip spray;
        public AudioClip click;
        public AudioClip correct;
        public AudioClip wrong;
        public AudioClip bell;
        public AudioClip window;
        public AudioClip deskSlap;
        public AudioClip[] squishes;
        public AudioClip furyMusic;
        public AudioClip[] screams;
        public AudioClip glassBreak;
    }

    /// <summary>Plays 3D one-shot sounds from the <see cref="SoundBank"/>.</summary>
    public static class Sfx
    {
        static SoundBank bank;
        static SoundBank Bank => bank != null ? bank : (bank = Resources.Load<SoundBank>("SoundBank"));

        static AudioClip Pick(AudioClip[] clips) => clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];

        public static AudioClip Fart => Bank != null ? Pick(Bank.farts) : null;
        public static AudioClip Cough => Bank != null ? Pick(Bank.coughs) : null;
        public static AudioClip Ruler => Bank != null ? Pick(Bank.rulerHits) : null;
        public static AudioClip Slap => Bank != null ? Bank.deskSlap : null;
        public static AudioClip Spray => Bank != null ? Bank.spray : null;
        public static AudioClip Click => Bank != null ? Bank.click : null;
        public static AudioClip Correct => Bank != null ? Bank.correct : null;
        public static AudioClip Wrong => Bank != null ? Bank.wrong : null;
        public static AudioClip Bell => Bank != null ? Bank.bell : null;
        public static AudioClip Squish => Bank != null ? Pick(Bank.squishes) : null;
        public static AudioClip GlassBreak => Bank != null ? Bank.glassBreak : null;
        public static AudioClip Scream => Bank != null ? Pick(Bank.screams) : null;
        public static AudioClip FuryMusic => Bank != null ? Bank.furyMusic : null;
        public static AudioClip Window => Bank != null ? Bank.window : null;

        /// <summary>Plays a clip at a point in the world, with a little random pitch.</summary>
        public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitchJitter = 0.08f, float maxDistance = 15f, Vector3? clue = null)
        {
            if (clip == null) return;
            if (Bank != null && (System.Array.IndexOf(Bank.farts, clip) >= 0 || System.Array.IndexOf(Bank.coughs, clip) >= 0))
                NoiseIndicator.Show(clue ?? position);
            var go = new GameObject("OneShot " + clip.name);
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.5f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            source.pitch = Random.Range(1f - pitchJitter, 1f + pitchJitter);
            source.Play();
            Object.Destroy(go, clip.length / source.pitch + 0.1f);
        }

        /// <summary>Plays a clip without position (UI, bells).</summary>
        public static void Play2D(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            var go = new GameObject("OneShot2D " + clip.name);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.spatialBlend = 0f;
            source.Play();
            Object.Destroy(go, clip.length + 0.1f);
        }
    }
}
