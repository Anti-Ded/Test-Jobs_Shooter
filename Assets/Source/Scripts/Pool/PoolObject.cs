using System.Collections.Generic;
using UnityEngine;

namespace TestJobsTDS.Pools
{
    public class PoolObject
    {
        readonly GameObject _prefab;
        readonly Transform _parent;
        readonly Stack<GameObject> _stack = new();

        public PoolObject(GameObject prefab, int preload, Transform parent = null)
        {
            _prefab = prefab;
            _parent = parent;
            for (int i = 0; i < preload; i++)
            {
                var go = Object.Instantiate(prefab, parent);
                go.SetActive(false);
                _stack.Push(go);
            }
        }

        public GameObject Get(Vector3 pos, Quaternion rot)
        {
            var go = _stack.Count > 0
                ? _stack.Pop()
                : Object.Instantiate(_prefab, _parent);
            go.transform.SetPositionAndRotation(pos, rot);
            go.SetActive(true);
            return go;
        }

        public void Return(GameObject go)
        {
            go.SetActive(false);
            _stack.Push(go);
        }
    }
}