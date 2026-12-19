using System.Collections.Generic;
using UnityEngine;

namespace KongTian
{
    /// <summary>通用对象池：复用子弹/敌人，避免频繁 Instantiate/Destroy（技术规划要求）。</summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly Stack<T> _pool = new Stack<T>();
        private readonly HashSet<T> _active = new HashSet<T>();
        private readonly System.Func<T> _factory;

        public ObjectPool(System.Func<T> factory) { _factory = factory; }

        public T Get()
        {
            T item = _pool.Count > 0 ? _pool.Pop() : _factory();
            item.gameObject.SetActive(true);
            _active.Add(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null || !_active.Remove(item)) return; // 防重复归还
            item.gameObject.SetActive(false);
            _pool.Push(item);
        }

        /// <summary>重开时回收全部活跃对象，不销毁 GameObject。</summary>
        public void Reset()
        {
            foreach (var item in _active)
            {
                if (item != null) item.gameObject.SetActive(false);
                _pool.Push(item);
            }
            _active.Clear();
        }
    }
}
