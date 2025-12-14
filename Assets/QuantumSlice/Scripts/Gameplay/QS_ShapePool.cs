using System.Collections.Generic;
using UnityEngine;

namespace QuantumSlice.Gameplay
{
    public class QS_ShapePool : MonoBehaviour
    {
        [System.Serializable]
        public class ShapePoolEntry
        {
            public string id;
            public QS_Shape prefab;
            public int initialCount = 20;
            public Transform poolParent;
        }

        [SerializeField] private Transform poolsRoot;
        [SerializeField] private Transform shapesRoot;
        [SerializeField] private ShapePoolEntry[] entries;

        private readonly Dictionary<string, Stack<QS_ShapeMotion>> _availableById = new Dictionary<string, Stack<QS_ShapeMotion>>();
        private readonly Dictionary<QS_ShapeMotion, ShapePoolEntry> _entryByMotion = new Dictionary<QS_ShapeMotion, ShapePoolEntry>();

        private void Awake()
        {
            if (poolsRoot == null)
            {
                poolsRoot = transform;
            }

            if (entries == null)
            {
                return;
            }

            foreach (var entry in entries)
            {
                if (entry == null || entry.prefab == null || string.IsNullOrEmpty(entry.id))
                {
                    continue;
                }

                if (entry.poolParent == null)
                {
                    entry.poolParent = poolsRoot;
                }

                var stack = new Stack<QS_ShapeMotion>(entry.initialCount);
                _availableById[entry.id] = stack;

                for (int i = 0; i < entry.initialCount; i++)
                {
                    QS_ShapeMotion motion = CreateInstance(entry);
                    if (motion != null)
                    {
                        motion.ResetState();
                        motion.gameObject.SetActive(false);
                        stack.Push(motion);
                    }
                }
            }
        }

        public QS_ShapeMotion BorrowShape(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning("[QS_ShapePool] BorrowShape called with empty id.");
                return null;
            }

            if (!_availableById.TryGetValue(id, out var stack))
            {
                Debug.LogWarning($"[QS_ShapePool] No pool entry found for id '{id}'.");
                return null;
            }

            QS_ShapeMotion motion = stack.Count > 0 ? stack.Pop() : CreateInstance(FindEntry(id));

            if (motion == null)
            {
                return null;
            }

            motion.ResetState();
            if (shapesRoot != null)
            {
                motion.transform.SetParent(shapesRoot, false);
            }
            motion.gameObject.SetActive(true);

            return motion;
        }

        public void ReturnShape(QS_ShapeMotion motion)
        {
            if (motion == null)
            {
                return;
            }

            if (!_entryByMotion.TryGetValue(motion, out var entry))
            {
                motion.gameObject.SetActive(false);
                Destroy(motion.gameObject);
                return;
            }

            motion.ResetState();
            motion.gameObject.SetActive(false);
            if (entry.poolParent != null)
            {
                motion.transform.SetParent(entry.poolParent, false);
            }

            if (_availableById.TryGetValue(entry.id, out var stack))
            {
                stack.Push(motion);
            }
        }

        private ShapePoolEntry FindEntry(string id)
        {
            if (entries == null)
            {
                return null;
            }

            foreach (var entry in entries)
            {
                if (entry != null && entry.id == id)
                {
                    return entry;
                }
            }

            return null;
        }

        private QS_ShapeMotion CreateInstance(ShapePoolEntry entry)
        {
            if (entry == null || entry.prefab == null || string.IsNullOrEmpty(entry.id))
            {
                return null;
            }

            Transform parent = entry.poolParent != null ? entry.poolParent : poolsRoot;
            QS_Shape instance = Instantiate(entry.prefab, Vector3.zero, Quaternion.identity, parent);
            QS_ShapeMotion motion = instance.GetComponent<QS_ShapeMotion>();
            if (motion == null)
            {
                Debug.LogWarning($"[QS_ShapePool] Prefab for id '{entry.id}' is missing QS_ShapeMotion.");
                Destroy(instance.gameObject);
                return null;
            }

            _entryByMotion[motion] = entry;
            return motion;
        }
    }
}
