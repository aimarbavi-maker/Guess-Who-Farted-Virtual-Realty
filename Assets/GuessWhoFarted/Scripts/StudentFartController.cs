using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GuessWhoFarted
{
    /// <summary>
    /// Student player: right trigger farts (+4% gas, 12 s cooldown).
    /// Covering the mouth with either hand within 1.5 s turns it into a cough the teacher barely notices.
    /// A (right controller): a roulette shows up on your right arm with a spinning needle. Press A
    /// again to stop it: on the red spot the fart comes out together with a cough and is hard to tell
    /// apart; anywhere else it is heard clearly.
    /// B (right controller): a fake cough, no fart, to confuse the teacher.
    /// Active only when the player's role is Student, and not while sent out of class.
    /// </summary>
    public class StudentFartController : MonoBehaviour
    {
        public InputActionProperty fartAction;
        public GasCloud gasCloudPrefab;
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;
        public StudentIdentity identity;

        [Header("Cough roulette (A) and fake cough (B)")]
        public InputActionProperty coverAction;
        public InputActionProperty coughAction;
        public GameObject roulette;
        public Renderer rouletteDisk;
        public Transform needle;
        [Tooltip("Turns per second of the needle.")]
        public float needleSpeed = 1.3f;
        [Tooltip("Size of the red spot, in degrees.")]
        public float redSpot = 34f;
        public float rouletteTimeout = 3f;
        public float fakeCoughCooldown = 3f;
        public float suspicionIfFakeCough = 1.5f;

        [Header("Balance")]
        public float methanePerFart = 4f;
        public float cooldown = 12f;
        public float coughWindow = 1.5f;
        public float mouthRadius = 0.15f;
        public float suspicionIfHeard = 30f;
        public float suspicionIfCoughed = 6f;

        float lastFartTime = -999f;

        public float CooldownLeft => Mathf.Max(0f, lastFartTime + cooldown - Time.time);
        public bool Ready => CooldownLeft <= 0f;

        public float BonusUntil { get; private set; }
        bool spinning;
        float needleAngle, redStart, spinEnd, nextFakeCough;
        float spinSpeed; // this spin's speed and direction (changes every time so you can't learn the timing)
        bool resolving;  // the 1 second wait between stopping the needle and the fart
        Texture2D diskTexture;

        void OnEnable() { fartAction.action?.Enable(); coverAction.action?.Enable(); coughAction.action?.Enable(); }
        void OnDisable() { fartAction.action?.Disable(); coverAction.action?.Disable(); coughAction.action?.Disable(); StopAllCoroutines(); resolving = false; StopRoulette(); }

        void Update()
        {
            var gm = GameManager.Instance;
            // Also works in the lobby (no game running) to practise; there it adds no gas.
            bool canPlay = (gm == null || gm.Result == MatchResult.None) && (identity == null || !identity.IsOut);
            if (!canPlay) { StopRoulette(); return; }

            // With web swing on, the right trigger shoots webs instead.
            if (!Session.WebSwing && fartAction.action != null && fartAction.action.WasPressedThisFrame() && Ready && !spinning) StartCoroutine(Fart(gm));

            bool aPressed = coverAction.action != null && coverAction.action.WasPressedThisFrame();
            if (spinning)
            {
                needleAngle = Mathf.Repeat(needleAngle + spinSpeed * 360f * Time.deltaTime, 360f);
                if (needle != null) needle.localRotation = Quaternion.Euler(0f, 0f, -needleAngle); // clockwise as you look at it
                if (aPressed) StartCoroutine(DelayedFart(gm, OnRed()));
                else if (Time.time > spinEnd) StartCoroutine(DelayedFart(gm, false)); // took too long: it slips out
            }
            else if (aPressed && Ready && !resolving) StartRoulette();

            if (coughAction.action != null && coughAction.action.WasPressedThisFrame() && Time.time >= nextFakeCough) FakeCough();
        }

        void StartRoulette()
        {
            if (roulette == null) return;
            spinning = true;
            spinEnd = Time.time + rouletteTimeout;
            needleAngle = Random.Range(0f, 360f);
            // Random speed and direction, and the red spot anywhere (never right next to where the
            // needle starts), so the timing can't be learned.
            spinSpeed = needleSpeed * Random.Range(0.75f, 1.35f) * (Random.value < 0.5f ? -1f : 1f);
            redStart = Mathf.Repeat(needleAngle + Random.Range(70f, 290f - redSpot), 360f);
            DrawDisk();
            roulette.SetActive(true);
        }

        void StopRoulette()
        {
            spinning = false;
            if (roulette != null) roulette.SetActive(false);
        }

        bool OnRed() => Mathf.Repeat(needleAngle - redStart, 360f) <= redSpot;

        /// <summary>Stops the needle: hit or miss sound now, the fart a second later.</summary>
        IEnumerator DelayedFart(GameManager gm, bool covered)
        {
            spinning = false; // the needle stays where you stopped it for a moment
            resolving = true;
            lastFartTime = Time.time;
            // Hit or miss sound right away, then the fart (with or without the cough) one second later.
            if (head != null)
            {
                Sfx.PlayAt(covered ? Sfx.Correct : Sfx.Wrong, head.position, 0.6f, 0f, 3f);
                NetPlayer.Share(covered ? SharedSound.Correct : SharedSound.Wrong, head.position);
            }
            yield return new WaitForSeconds(1f);
            resolving = false;
            StopRoulette();
            if ((gm != null && gm.Result != MatchResult.None) || (identity != null && identity.IsOut)) yield break;
            CoveredFart(gm, covered);
        }

        bool Release(GameManager gm, out Vector3 seat)
        {
            lastFartTime = Time.time;
            Haptics.Pulse(true, 0.5f, 0.3f); // a rumble to feel your own fart
            Haptics.Pulse(false, 0.5f, 0.3f);
            bool hidden = gm != null && gm.Class.CanHide(head.position);
            if (identity != null) identity.RegisterFart();
            if (gm != null)
            {
                gm.CountPlayerFart(hidden);
                gm.AddMethane(methanePerFart + (hidden ? ClassroomReactions.Bonus : 0f));
            }
            seat = head.position + Vector3.down * 0.9f;
            seat.y = Mathf.Max(0.2f, seat.y);
            if (gasCloudPrefab != null) Instantiate(gasCloudPrefab, seat, Quaternion.identity);
            BotStudent.NoteFart(seat, identity);
            if (hidden)
            {
                BonusUntil = Time.time + 2.5f;
                Sfx.Play2D(Sfx.Correct, 0.35f);
            }
            return hidden;
        }

        void CoveredFart(GameManager gm, bool covered)
        {
            bool hidden = Release(gm, out var seat);
            if (covered)
            {
                // Both at once: the cough on top, the fart underneath. Hard to tell which one you heard.
                Sfx.PlayAt(Sfx.Cough, head.position, 1f);
                Sfx.PlayAt(Sfx.Fart, seat, 0.45f, 0.03f, 8f);
                NetPlayer.Share(SharedSound.Cough, head.position);
                NetPlayer.Share(SharedSound.QuietFart, seat, true);
            }
            else PlayFart(seat, hidden);
            if (TeacherAI.Instance != null)
                TeacherAI.Instance.HearNoise(seat, hidden ? 3f : covered ? suspicionIfCoughed : suspicionIfHeard, identity);
        }

        void FakeCough()
        {
            nextFakeCough = Time.time + fakeCoughCooldown;
            Sfx.PlayAt(Sfx.Cough, head.position, 1f);
            NetPlayer.Share(SharedSound.Cough, head.position);
            if (TeacherAI.Instance != null) TeacherAI.Instance.HearNoise(head.position, suspicionIfFakeCough, identity);
        }

        /// <summary>White dial with a red spot where the needle has to stop.</summary>
        void DrawDisk()
        {
            if (rouletteDisk == null) return;
            const int N = 128;
            if (diskTexture == null)
            {
                diskTexture = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                rouletteDisk.material.mainTexture = diskTexture;
            }
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Same angle convention as the needle (0 = up, clockwise as you look at the dial).
                    float a = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f);
                    Color32 c;
                    if (r > 1f) c = new Color32(0, 0, 0, 0);
                    else if (r > 0.9f) c = new Color32(40, 40, 50, 255);
                    else if (r > 0.35f && Mathf.Repeat(a - redStart, 360f) <= redSpot) c = new Color32(230, 40, 40, 255);
                    else c = (int)(a / 30f) % 2 == 0 ? new Color32(245, 245, 240, 255) : new Color32(220, 225, 235, 255);
                    px[y * N + x] = c;
                }
            diskTexture.SetPixels32(px);
            diskTexture.Apply();
        }

        void PlayFart(Vector3 seat, bool quiet)
        {
            Sfx.PlayAt(Sfx.Fart, seat, quiet ? 0.45f : 1f, 0.03f, quiet ? 8f : 20f);
            NetPlayer.Share(quiet ? SharedSound.QuietFart : SharedSound.Fart, seat, true);
        }

        IEnumerator Fart(GameManager gm)
        {
            bool hidden = Release(gm, out var seat);
            PlayFart(seat, hidden);
            if (hidden)
            {
                if (TeacherAI.Instance != null) TeacherAI.Instance.HearNoise(seat, 3f, identity);
                yield break;
            }

            bool masked = false;
            float end = Time.time + coughWindow;
            while (Time.time < end && !masked)
            {
                masked = HandAtMouth(leftHand) || HandAtMouth(rightHand);
                yield return null;
            }

            if ((gm != null && gm.Result != MatchResult.None) || (identity != null && identity.IsOut)) yield break;
            if (masked) { Sfx.PlayAt(Sfx.Cough, head.position); NetPlayer.Share(SharedSound.Cough, head.position); }
            if (TeacherAI.Instance != null)
                TeacherAI.Instance.HearNoise(seat, masked ? suspicionIfCoughed : suspicionIfHeard, identity);
        }

        bool HandAtMouth(Transform hand)
        {
            if (hand == null) return false;
            Vector3 mouth = head.position + head.forward * 0.08f - head.up * 0.08f;
            return Vector3.Distance(hand.position, mouth) < mouthRadius;
        }
    }
}
