using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>Floating text that rises, faces the player and fades out.</summary>
    public class Popup : MonoBehaviour
    {
        public float lifetime = 2.5f;
        public float riseSpeed = 0.25f;

        TextMeshPro tmp;
        float born;
        Color baseColor;

        public static void Show(string text, Vector3 position, Color color, TMP_FontAsset font = null, float size = 1.6f)
        {
            var go = new GameObject("Popup");
            go.transform.position = position;
            var t = go.AddComponent<TextMeshPro>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = new Vector2(2f, 0.6f);
            t.color = color;
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(0, 0, 0, 255);
            var p = go.AddComponent<Popup>();
            p.tmp = t;
            p.baseColor = color;
            p.born = Time.time;
        }

        void LateUpdate()
        {
            float age = Time.time - born;
            if (age > lifetime) { Destroy(gameObject); return; }
            transform.position += Vector3.up * riseSpeed * Time.deltaTime;
            var cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
            var c = baseColor;
            c.a = Mathf.Clamp01((lifetime - age) / 0.6f);
            tmp.color = c;
        }
    }
}
