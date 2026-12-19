using System;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class WallViewport : MonoBehaviour
    {
        [SerializeField] private RectTransform viewport, wall, cursor;
        [SerializeField] private RawImage image;
        [SerializeField] private GameObject grid;
        [SerializeField] private PixelFlash[] effects;
        [SerializeField] private AudioManager audioManager;
        private Texture2D texture;
        private int size;
        private bool dirty;
        private float zoom = 1;
        private Vector2 pan;
        private Vector2 start, previous;
        private float pinch;
        private bool tracking, dragging, multiTouch;
        private int effectIndex;

        public event Action<int> Selected;
        public bool AcceptInput { get; set; } = true;

        public void Initialize(int cells)
        {
            size = cells;
            texture = new Texture2D(cells, cells, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Daily wall"
            };
            image.texture = texture;
            Clear();
            SetView();
        }

        public void Clear()
        {
            var pixels = new Color32[size * size];
            Array.Fill(pixels, new Color32(30, 39, 55, 255));
            texture.SetPixels32(pixels);
            dirty = true;
            cursor.gameObject.SetActive(false);
            foreach (var effect in effects)
                effect.gameObject.SetActive(false);
        }

        public void Draw(int index, Color32 color, bool flash)
        {
            int x = index % size;
            int y = index / size;
            texture.SetPixel(x, y, color);
            dirty = true;
            if (!flash)
                return;
            float cell = wall.rect.width / size;
            effects[effectIndex++ % effects.Length].Show(CellCenter(x, y), cell, color);
            audioManager.PlayPixelTick();
        }

        public void Cursor(int index)
        {
            if (index < 0)
            {
                cursor.gameObject.SetActive(false);
                return;
            }
            cursor.gameObject.SetActive(true);
            cursor.anchoredPosition = CellCenter(index % size, index / size);
            cursor.sizeDelta = Vector2.one * (wall.rect.width / size);
        }

        private Vector2 CellCenter(int x, int y) =>
            new(((x + .5f) / size - .5f) * wall.rect.width, ((y + .5f) / size - .5f) * wall.rect.height);

        private void LateUpdate()
        {
            if (dirty)
            {
                texture.Apply(false, false);
                dirty = false;
            }
        }

        private void Update()
        {
            if (texture == null || !AcceptInput)
                return;
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0).position;
                var b = Input.GetTouch(1).position;
                float distance = Vector2.Distance(a, b);
                if (multiTouch && pinch > 0)
                    Zoom(distance / pinch, (a + b) * .5f);
                pinch = distance;
                multiTouch = dragging = true;
                return;
            }

            if (Input.touchCount == 1)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began && !multiTouch)
                    Begin(touch.position);
                else if (touch.phase == TouchPhase.Moved && !multiTouch)
                    Drag(touch.position);
                else if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled)
                {
                    End(touch.position, touch.phase == TouchPhase.Ended && !multiTouch);
                    multiTouch = false;
                }
                return;
            }

            multiTouch = false;
            Vector2 mouse = Input.mousePosition;
            if (Input.mouseScrollDelta.y != 0 && Contains(mouse))
                Zoom(Mathf.Pow(1.2f, Input.mouseScrollDelta.y), mouse);
            if (Input.GetMouseButtonDown(0)) Begin(mouse);
            if (Input.GetMouseButton(0)) Drag(mouse);
            if (Input.GetMouseButtonUp(0)) End(mouse, true);
        }

        private bool Contains(Vector2 point) => RectTransformUtility.RectangleContainsScreenPoint(viewport, point);

        private void Begin(Vector2 point)
        {
            tracking = Contains(point);
            dragging = false;
            start = previous = point;
        }

        private void Drag(Vector2 point)
        {
            if (!tracking)
                return;
            dragging |= (start - point).sqrMagnitude >= 64;
            if (dragging)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, previous, null, out var from);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, point, null, out var to);
                pan += to - from;
                SetView();
            }
            previous = point;
        }

        private void End(Vector2 point, bool select)
        {
            if (tracking && !dragging && select)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(wall, point, null, out var p);
                Rect r = wall.rect;
                if (r.Contains(p))
                {
                    int x = Mathf.FloorToInt((p.x - r.xMin) / r.width * size);
                    int y = Mathf.FloorToInt((p.y - r.yMin) / r.height * size);
                    Selected?.Invoke(y * size + x);
                }
            }
            tracking = false;
        }

        private void Zoom(float factor, Vector2 focus)
        {
            float before = zoom;
            zoom = Mathf.Clamp(zoom * factor, 1, 8);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, focus, null, out var p);
            pan = p - (p - pan) * zoom / before;
            SetView();
        }

        private void SetView()
        {
            var limit = (Vector2)viewport.rect.size * ((zoom - 1) * .5f);
            pan = new Vector2(Mathf.Clamp(pan.x, -limit.x, limit.x), Mathf.Clamp(pan.y, -limit.y, limit.y));
            wall.localScale = Vector3.one * zoom;
            wall.anchoredPosition = pan;
            grid.SetActive(zoom >= 2.5f);
        }

        private void OnDestroy()
        {
            if (texture != null)
                Destroy(texture);
        }
    }
}
