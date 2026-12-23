using UnityEngine;
using UnityEngine.UI;

namespace LatarBelakang
{
    /// <summary>
    /// Balon percakapan world-space di atas kepala NPC.
    /// Selalu menghadap kamera dan aman dibaca di VR.
    /// </summary>
    [DisallowMultipleComponent]
    public class NpcSpeechBubble : MonoBehaviour
    {
        const float CanvasScale = 0.0020f;
        const float PanelWidth = 760f;
        const float PanelHeight = 430f;

        static readonly Color PanelColor = new Color(0.025f, 0.070f, 0.043f, 0.97f);
        static readonly Color Lime = new Color(0.78f, 0.95f, 0.42f, 1f);
        static readonly Color WhiteText = new Color(0.96f, 0.98f, 0.95f, 1f);
        static readonly Color Muted = new Color(0.76f, 0.84f, 0.76f, 0.85f);

        Canvas _canvas;
        Text _speaker;
        Text _body;
        Text _page;
        Text _hint;
        Sprite _rounded;
        Font _font;
        bool _built;
        Transform _target;
        float _height = 4f;

        public static NpcSpeechBubble Create(Transform target, Sprite roundedSprite, Sprite outlineSprite)
        {
            var go = new GameObject("NpcSpeechBubble");
            var bubble = go.AddComponent<NpcSpeechBubble>();
            bubble._target = target;
            bubble.Build(roundedSprite, outlineSprite);
            bubble.Hide();
            return bubble;
        }

        void Build(Sprite roundedSprite, Sprite outlineSprite)
        {
            if (_built) return;
            _built = true;

            _rounded = roundedSprite;
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 24);

            var canvasGo = new GameObject("BubbleCanvas",
                typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.worldCamera = Camera.main;

            var rect = (RectTransform)canvasGo.transform;
            rect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            rect.localScale = Vector3.one * CanvasScale;
            rect.localPosition = Vector3.zero;

            var panel = NewImage("Panel", rect, _rounded, PanelColor);
            Stretch(panel.rectTransform);

            if (outlineSprite != null)
            {
                var border = NewImage("Border", rect, outlineSprite, new Color(0.78f, 0.95f, 0.42f, 0.90f));
                border.fillCenter = false;
                Stretch(border.rectTransform);
            }

            _speaker = NewText("Speaker", rect, 28, Lime, TextAnchor.UpperLeft, FontStyle.Bold);
            SetRect(_speaker.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 1f), new Vector2(34f, -24f), new Vector2(-68f, 38f));

            _body = NewText("Body", rect, 24, WhiteText, TextAnchor.UpperLeft, FontStyle.Normal);
            _body.lineSpacing = 1.14f;
            _body.horizontalOverflow = HorizontalWrapMode.Wrap;
            _body.verticalOverflow = VerticalWrapMode.Overflow;
            SetRect(_body.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(0f, 1f), new Vector2(34f, -78f), new Vector2(-68f, -150f));

            _page = NewText("Page", rect, 17, Muted, TextAnchor.LowerLeft, FontStyle.Normal);
            SetRect(_page.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(34f, 18f), new Vector2(180f, 26f));

            _hint = NewText("Hint", rect, 17, Muted, TextAnchor.LowerRight, FontStyle.Normal);
            SetRect(_hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-34f, 18f), new Vector2(560f, 26f));
            _hint.text = "X / Square : lanjut     B / Esc : tutup";
        }

        public void SetAnchorHeight(float height)
        {
            _height = height;
            if (_target != null)
                transform.position = _target.position + Vector3.up * _height;
        }

        public void Show(string speaker, string text, int pageIndex, int pageCount)
        {
            if (!_built) return;

            _canvas.gameObject.SetActive(true);
            _speaker.text = speaker;
            _body.text = text;
            _page.text = string.Format("{0:00} / {1:00}", pageIndex + 1, pageCount);

            // pop halus supaya bubble terasa muncul.
            StopAllCoroutines();
            StartCoroutine(PopIn());
        }

        System.Collections.IEnumerator PopIn()
        {
            var rect = (RectTransform)_canvas.transform;
            Vector3 target = Vector3.one * CanvasScale;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.14f;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                rect.localScale = Vector3.Lerp(target * 0.92f, target, k);
                yield return null;
            }
            rect.localScale = target;
        }

        public void Hide()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (_target != null)
                transform.position = _target.position + Vector3.up * _height;

            if (_canvas == null || !_canvas.gameObject.activeSelf) return;

            var cam = Camera.main;
            if (cam == null) return;

            Vector3 forward = _canvas.transform.position - cam.transform.position;
            if (forward.sqrMagnitude < 0.0001f) return;
            _canvas.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sprite != null && sprite.border.sqrMagnitude > 0f) image.type = Image.Type.Sliced;
            return image;
        }

        Text NewText(string name, Transform parent, int size, Color color,
            TextAnchor alignment, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }
    }
}
