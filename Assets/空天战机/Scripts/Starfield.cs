using UnityEngine;

namespace KongTian
{
    /// <summary>关卡背景按比例铺满相机，缺图时使用程序生成的星点。</summary>
    public class Starfield : MonoBehaviour
    {
        private Camera _camera;
        private Sprite _sky;

        public void Init()
        {
            _camera = Camera.main;
            var texture = Resources.Load<Texture2D>("BattleSky");
            if (_camera != null && texture != null)
            {
                _sky = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
                var renderer = gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = _sky;
                renderer.sortingOrder = -110;
                LateUpdate();
                return;
            }
            CreateLayer("Stars_Far", -6f, new Vector2(2.4f, 1.4f), new Color(0.5f, 0.6f, 0.8f, 0.45f));
            CreateLayer("Stars_Near", -5f, new Vector2(1.8f, 1.1f), new Color(0.95f, 0.95f, 1f, 0.8f));
        }

        private void LateUpdate()
        {
            if (_sky == null || _camera == null) return;
            float height = _camera.orthographicSize * 2f;
            Vector3 size = _sky.bounds.size;
            float scale = Mathf.Max(height / size.y, height * _camera.aspect / size.x);
            transform.localScale = new Vector3(scale, scale, 1f);
            transform.position = _camera.transform.position + _camera.transform.forward * 10f;
        }

        private void OnDestroy()
        {
            if (_sky != null) Destroy(_sky);
        }

        private void CreateLayer(string name, float z, Vector2 scale, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShapeFactory.Starfield;
            sr.color = tint;
            sr.sortingOrder = -100;
        }
    }
}
