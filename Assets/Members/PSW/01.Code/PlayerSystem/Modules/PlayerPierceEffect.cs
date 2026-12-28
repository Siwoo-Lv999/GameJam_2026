using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>갈고리로 적을 뚫고 지나갈 때의 그림. 몸이 늘어나고, 잔상이 남고, 뚫은 자리에 선이 번쩍인다.</summary>
    public class PlayerPierceEffect : MonoModule
    {
        [SerializeField] private SpriteRenderer body;
        [Tooltip("잔상과 관통선에 쓰는, 조명을 받지 않는 머티리얼")]
        [SerializeField] private Material unlitMaterial;

        [Header("Stretch")]
        [Tooltip("이동 방향으로 늘어나는 배율")]
        [SerializeField] private float stretch = 1.7f;
        [SerializeField] private float recoverTime = 0.1f;

        [Header("Afterimage")]
        [SerializeField] private int imageCount = 6;
        [SerializeField] private float imageTime = 0.28f;
        [SerializeField] private Color startColor = new(1f, 0.54f, 0.557f, 0.75f);
        [SerializeField] private Color endColor = new(1f, 0.682f, 0.573f, 0.75f);

        [Header("Pierce Line")]
        [SerializeField] private LineRenderer line;
        [SerializeField] private float lineWidth = 0.4f;
        [SerializeField] private float lineTime = 0.16f;

        private SpriteRenderer[] _images;
        private float[] _imageAges;
        private Vector3 _bodyScale;
        private Vector3 _stretchScale;
        private Vector2 _start;
        private Vector2 _end;
        private int _nextImage;
        private bool _isMoving;
        private float _recoverAge;
        private float _lineAge;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _bodyScale = body.transform.localScale;
            _recoverAge = recoverTime;
            _lineAge = lineTime;
            line.enabled = false;

            _images = new SpriteRenderer[imageCount];
            _imageAges = new float[imageCount];
            for (int i = 0; i < imageCount; i++)
                _images[i] = CreateImage();
        }

        // 플레이어를 따라 움직이지 않도록 밖에 만든다
        private SpriteRenderer CreateImage()
        {
            SpriteRenderer image = new GameObject("PierceAfterimage").AddComponent<SpriteRenderer>();
            image.sharedMaterial = unlitMaterial;
            image.sortingLayerID = body.sortingLayerID;
            image.sortingOrder = body.sortingOrder - 1;
            image.enabled = false;
            return image;
        }

        private void OnDestroy()
        {
            if (_images == null) return;
            foreach (SpriteRenderer image in _images)
                if (image != null) Destroy(image.gameObject);
        }

        public void Begin(Vector2 start, Vector2 end)
        {
            _start = start;
            _end = end;
            _nextImage = 0;
            _isMoving = true;

            // 가로로 가면 가로로, 세로로 가면 세로로 늘어나고 반대쪽은 가늘어진다
            Vector2 direction = (end - start).normalized;
            float x = Mathf.Lerp(1f / stretch, stretch, direction.x * direction.x);
            float y = Mathf.Lerp(1f / stretch, stretch, direction.y * direction.y);
            _stretchScale = Vector3.Scale(_bodyScale, new Vector3(x, y, 1f));
            body.transform.localScale = _stretchScale;
        }

        /// <summary>지나간 자리에 잔상을 남긴다. progress는 0에서 1까지 이동한 비율이다.</summary>
        public void Move(float progress)
        {
            while (_nextImage < imageCount && progress >= (float)_nextImage / imageCount)
            {
                ShowImage(_nextImage, (float)_nextImage / imageCount);
                _nextImage++;
            }
        }

        private void ShowImage(int index, float progress)
        {
            SpriteRenderer image = _images[index];
            Vector2 offset = body.transform.position - Owner.transform.position;

            image.transform.SetPositionAndRotation(Vector2.Lerp(_start, _end, progress) + offset, body.transform.rotation);
            image.transform.localScale = body.transform.lossyScale;
            image.sprite = body.sprite;
            image.color = GetImageColor(index);
            image.enabled = true;
            _imageAges[index] = 0f;
        }

        private Color GetImageColor(int index) =>
            Color.Lerp(startColor, endColor, imageCount > 1 ? index / (imageCount - 1f) : 0f);

        /// <summary>몸을 되돌리기 시작한다. 끝까지 뚫고 갔으면 entry부터 도착한 곳까지 선을 번쩍인다.</summary>
        public void End(bool isArrived, Vector2 entry)
        {
            _isMoving = false;
            _recoverAge = 0f;
            if (!isArrived) return;

            line.SetPosition(0, entry - (_end - entry).normalized * 0.6f);
            line.SetPosition(1, (entry + _end) * 0.5f);
            line.SetPosition(2, _end);
            line.widthMultiplier = lineWidth;
            line.enabled = true;
            _lineAge = 0f;
        }

        private void LateUpdate()
        {
            UpdateBody();
            UpdateImages();
            UpdateLine();
        }

        private void UpdateBody()
        {
            if (_isMoving || _recoverAge >= recoverTime) return;

            _recoverAge += Time.deltaTime;
            body.transform.localScale = Vector3.Lerp(_stretchScale, _bodyScale, _recoverAge / recoverTime);
        }

        private void UpdateImages()
        {
            for (int i = 0; i < imageCount; i++)
            {
                if (!_images[i].enabled) continue;

                _imageAges[i] += Time.deltaTime;
                Color color = GetImageColor(i);
                color.a *= 1f - Mathf.Clamp01(_imageAges[i] / imageTime);
                _images[i].color = color;
                _images[i].enabled = color.a > 0f;
            }
        }

        private void UpdateLine()
        {
            if (!line.enabled) return;

            _lineAge += Time.deltaTime;
            float remain = 1f - Mathf.Clamp01(_lineAge / lineTime);
            line.widthMultiplier = lineWidth * remain;
            line.enabled = remain > 0f;
        }
    }
}
