using UnityEngine;

namespace KongTian
{
    /// <summary>星空背景：静态星点层（M4 视觉升级）。两层不同亮度制造纵深。</summary>
    public class Starfield : MonoBehaviour
    {
        public void Init()
        {
            CreateLayer("Stars_Far", -6f, new Vector2(2.4f, 1.4f), new Color(0.5f, 0.6f, 0.8f, 0.45f));
            CreateLayer("Stars_Near", -5f, new Vector2(1.8f, 1.1f), new Color(0.95f, 0.95f, 1f, 0.8f));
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
