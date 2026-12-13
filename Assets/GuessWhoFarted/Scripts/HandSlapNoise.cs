using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>Fast hand slaps on surfaces make a sound the bot teacher can hear.</summary>
    public class HandSlapNoise : MonoBehaviour
    {
        public float slapSpeed = 2.2f;
        public float suspicionPerSlap = 4f;

        GorillaLocomotion.Player player;
        Vector3 lastLeft, lastRight;
        bool wasLeftTouching, wasRightTouching;

        void Start()
        {
            player = GetComponent<GorillaLocomotion.Player>();
            lastLeft = player.leftHandTransform.position;
            lastRight = player.rightHandTransform.position;
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 left = player.leftHandTransform.position;
            Vector3 right = player.rightHandTransform.position;

            Check(player.wasLeftHandTouching, ref wasLeftTouching, (left - lastLeft).magnitude / dt, player.leftHandFollower.position, false);
            Check(player.wasRightHandTouching, ref wasRightTouching, (right - lastRight).magnitude / dt, player.rightHandFollower.position, true);

            lastLeft = left;
            lastRight = right;
        }

        void Check(bool touching, ref bool wasTouching, float speed, Vector3 position, bool isRight)
        {
            // A small tap in the controller every time the hand touches something, stronger when it hits hard.
            if (touching && !wasTouching) Haptics.Pulse(isRight, Mathf.Lerp(0.08f, 0.45f, speed / 4f), 0.03f);
            if (touching && !wasTouching && speed > slapSpeed)
            {
                Sfx.PlayAt(Sfx.Slap, position, 0.7f);
                if (Session.Role == PlayerRole.Student && TeacherAI.Instance != null)
                    TeacherAI.Instance.HearNoise(position, suspicionPerSlap, GetComponent<StudentIdentity>());
            }
            wasTouching = touching;
        }
    }
}
