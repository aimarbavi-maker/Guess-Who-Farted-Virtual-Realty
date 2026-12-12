using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// A wall mirror so players can see their own character. A camera placed at the reflection of the
    /// player's eye looks through the mirror rectangle with an off-axis projection (the classic "portal" method),
    /// and renders into the texture shown on the mirror quad.
    /// The mirror's +Z faces into the room; the quad is <see cref="width"/> x <see cref="height"/> metres.
    /// </summary>
    public class MirrorCamera : MonoBehaviour
    {
        public float width = 1.6f;
        public float height = 2.2f;
        public Camera mirrorCamera;
        public Renderer surface;
        public int textureHeight = 768;
        [Tooltip("Layers the mirror shows (it includes the player's own head, which the main camera hides).")]
        public LayerMask cullingMask = ~0;

        RenderTexture texture;

        void OnEnable()
        {
            int texWidth = Mathf.RoundToInt(textureHeight * width / height);
            texture = new RenderTexture(texWidth, textureHeight, 24) { name = "MirrorTexture", antiAliasing = 2 };
            mirrorCamera.targetTexture = texture;
            mirrorCamera.cullingMask = cullingMask;
            mirrorCamera.stereoTargetEye = StereoTargetEyeMask.None;
            surface.material.SetTexture("_BaseMap", texture);
        }

        void OnDisable()
        {
            if (mirrorCamera != null) mirrorCamera.targetTexture = null;
            if (texture != null) { texture.Release(); Destroy(texture); }
        }

        void LateUpdate()
        {
            var eye = Camera.main;
            if (eye == null || mirrorCamera == null) return;

            Vector3 n = transform.forward;                 // into the room
            Vector3 p = transform.position;
            Vector3 e = eye.transform.position;
            float side = Vector3.Dot(e - p, n);
            if (side <= 0.01f) return;                      // behind the mirror
            Vector3 reflected = e - 2f * side * n;          // the eye's reflection behind the glass

            Vector3 right = transform.right, up = transform.up;
            Vector3 pa = p - right * width * 0.5f - up * height * 0.5f; // bottom-left, seen from the reflected eye
            Vector3 pb = p + right * width * 0.5f - up * height * 0.5f;
            Vector3 pc = p - right * width * 0.5f + up * height * 0.5f;

            Vector3 va = pa - reflected, vb = pb - reflected, vc = pc - reflected;
            float d = Vector3.Dot(va, n);                   // distance from the reflected eye to the mirror plane
            float near = Mathf.Max(0.01f, d);
            float l = Vector3.Dot(right, va) * near / d;
            float r = Vector3.Dot(right, vb) * near / d;
            float b = Vector3.Dot(up, va) * near / d;
            float t = Vector3.Dot(up, vc) * near / d;

            mirrorCamera.transform.SetPositionAndRotation(reflected, Quaternion.LookRotation(n, up));
            mirrorCamera.projectionMatrix = Matrix4x4.Frustum(l, r, b, t, near, 30f);
        }
    }
}
