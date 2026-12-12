using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>A wardrobe door that swings open or shut when you touch it (a HandButton calls Toggle).</summary>
    public class WardrobeDoor : MonoBehaviour
    {
        [Tooltip("Degrees around the vertical hinge when open (sign = which way it swings).")]
        public float openAngle = 105f;
        public float speed = 4f;

        Quaternion closed;
        bool open;
        float t;

        void Awake() => closed = transform.localRotation;

        public void Toggle()
        {
            open = !open;
            Sfx.PlayAt(Sfx.Click, transform.position, 0.5f);
        }

        void Update()
        {
            t = Mathf.MoveTowards(t, open ? 1f : 0f, Time.deltaTime * speed);
            // The door's pivot is on its hinge; turn it around the world vertical.
            var parent = transform.parent;
            Quaternion yaw = Quaternion.AngleAxis(Mathf.SmoothStep(0f, openAngle, t), parent != null ? parent.InverseTransformDirection(Vector3.up) : Vector3.up);
            transform.localRotation = yaw * closed;
        }
    }
}
