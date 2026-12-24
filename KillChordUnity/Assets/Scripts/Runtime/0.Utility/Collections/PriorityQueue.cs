using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Debug = UnityEngine.Debug;

namespace KillChord.Runtime.Utility.Collections
{
    /// <summary>
    ///     優先度付きQueue。
    ///     .Netの実装をそのまま使用。
    /// </summary>
    /// <typeparam name="TElement"></typeparam>
    /// <typeparam name="TPriority"></typeparam>
    [DebuggerDisplay("Count = {Count}")]
    public class PriorityQueue<TElement, TPriority>
    {
        /// <summary>
        ///     d-ary ヒープの分岐数と、その対数の定数が矛盾しないかを検証する。
        /// </summary>
        static PriorityQueue()
        {
            Debug.Assert(LOG_2_ARITY > 0 && Math.Pow(2, LOG_2_ARITY) == ARITY);
        }

        private const int ARITY = 4;
        private const int LOG_2_ARITY = 2;
        private const int ARRAY_MAX_SIZE = 0X7FEFFFFF;

        private (TElement Element, TPriority Priority)[] _nodes;
        private readonly IComparer<TPriority> _comparer;
        private int _size;
        private int _version;

        /// <summary>
        ///     既定の比較子を使う空のキューを生成する。
        /// </summary>
        public PriorityQueue()
        {
            _nodes = Array.Empty<(TElement, TPriority)>();
            _comparer = InitializeComparer(null);
        }

        /// <summary>
        ///     初期容量を指定して、既定の比較子を使う空のキューを生成する。
        /// </summary>
        public PriorityQueue(int initialCapacity) : this(initialCapacity, comparer: null) { }

        /// <summary>
        ///     比較子を指定して空のキューを生成する。
        /// </summary>
        public PriorityQueue(IComparer<TPriority> comparer)
        {
            _nodes = Array.Empty<(TElement, TPriority)>();
            _comparer = InitializeComparer(comparer);
        }

        /// <summary>
        ///     初期容量と比較子を指定して空のキューを生成する。
        /// </summary>
        public PriorityQueue(int initialCapacity, IComparer<TPriority> comparer)
        {
            _nodes = new (TElement, TPriority)[initialCapacity];
            _comparer = InitializeComparer(comparer);
        }

        /// <summary> キューに入っている要素数。 </summary>
        public int Count => _size;
        /// <summary> 内部配列の現在の容量。 </summary>
        public int Capacity => _nodes.Length;
        /// <summary> 優先度の比較に使う比較子。 </summary>
        public IComparer<TPriority> Comparer => _comparer ?? Comparer<TPriority>.Default;

        /// <summary>
        ///     要素を優先度付きでキューに追加する。
        /// </summary>
        public void Enqueue(TElement element, TPriority priority)
        {
            int currentSize = _size;
            _version++;

            if (_nodes.Length == currentSize)
            {
                Grow(currentSize + 1);
            }

            _size = currentSize + 1;

            if (_comparer == null)
            {
                MoveUpDefaultComparer((element, priority), currentSize);
            }
            else
            {
                MoveUpCustomComparer((element, priority), currentSize);
            }
        }

        /// <summary>
        ///     最も優先度の高い要素を取り出さずに返す。
        ///     キューが空の場合は例外を投げる。
        /// </summary>
        public TElement Peek()
        {
            if (_size == 0)
            {
                throw new InvalidOperationException();
            }

            return _nodes[0].Element;
        }

        /// <summary>
        ///     最も優先度の高い要素を取り出して返す。
        ///     キューが空の場合は例外を投げる。
        /// </summary>
        public TElement Dequeue()
        {
            if (_size == 0)
            {
                throw new InvalidOperationException();
            }

            TElement element = _nodes[0].Element;
            RemoveRootNode();
            return element;
        }

        /// <summary>
        ///     最も優先度の高い要素を取り出してから、新しい要素を追加する。
        ///     キューが空の場合は例外を投げる。
        /// </summary>
        public TElement DequeueEnqueue(TElement element, TPriority priority)
        {
            if (_size == 0)
            {
                throw new InvalidOperationException();
            }

            (TElement Element, TPriority Priority) root = _nodes[0];

            if (_comparer == null)
            {
                if (Comparer<TPriority>.Default.Compare(priority, root.Priority) > 0)
                {
                    MoveDownDefaultComparer((element, priority), 0);
                }
                else
                {
                    _nodes[0] = (element, priority);
                }
            }
            else
            {
                if (_comparer.Compare(priority, root.Priority) > 0)
                {
                    MoveDownCustomComparer((element, priority), 0);
                }
                else
                {
                    _nodes[0] = (element, priority);
                }
            }

            _version++;
            return root.Element;
        }

        /// <summary>
        ///     最も優先度の高い要素と優先度を取り出す。
        ///     キューが空の場合は false を返す。
        /// </summary>
        public bool TryDequeue([MaybeNullWhen(false)] out TElement element, [MaybeNullWhen(false)] out TPriority priority)
        {
            if (_size != 0)
            {
                (element, priority) = _nodes[0];
                RemoveRootNode();
                return true;
            }

            element = default;
            priority = default;
            return false;
        }

        /// <summary>
        ///     最も優先度の高い要素と優先度を取り出さずに取得する。
        ///     キューが空の場合は false を返す。
        /// </summary>
        public bool TryPeek([MaybeNullWhen(false)] out TElement element, [MaybeNullWhen(false)] out TPriority priority)
        {
            if (_size != 0)
            {
                (element, priority) = _nodes[0];
                return true;
            }

            element = default;
            priority = default;
            return false;
        }

        /// <summary>
        ///     新しい要素を追加してから、最も優先度の高い要素を取り出す。
        ///     追加した要素が最優先の場合は、ヒープを変更せずにそのまま返す。
        /// </summary>
        public TElement EnqueueDequeue(TElement element, TPriority priority)
        {
            if (_size != 0)
            {
                (TElement Element, TPriority Priority) root = _nodes[0];

                if (_comparer == null)
                {
                    if (Comparer<TPriority>.Default.Compare(priority, root.Priority) > 0)
                    {
                        MoveDownDefaultComparer((element, priority), 0);
                        _version++;
                        return root.Element;
                    }
                }
                else
                {
                    if (_comparer.Compare(priority, root.Priority) > 0)
                    {
                        MoveDownCustomComparer((element, priority), 0);
                        _version++;
                        return root.Element;
                    }
                }
            }

            return element;
        }

        /// <summary>
        ///     要素と優先度の組をまとめてキューに追加する。
        /// </summary>
        public void EnqueueRange(IEnumerable<(TElement Element, TPriority Priority)> items)
        {
            int count = 0;
            var collection = items as ICollection<(TElement Element, TPriority Priority)>;
            if (collection is not null && (count = collection.Count) > _nodes.Length - _size)
            {
                Grow(checked(_size + count));
            }

            if (_size == 0)
            {
                // build using Heapify() if the queue is empty.

                if (collection is not null)
                {
                    collection.CopyTo(_nodes, 0);
                    _size = count;
                }
                else
                {
                    int i = 0;
                    (TElement, TPriority)[] nodes = _nodes;
                    foreach ((TElement element, TPriority priority) in items)
                    {
                        if (nodes.Length == i)
                        {
                            Grow(i + 1);
                            nodes = _nodes;
                        }

                        nodes[i++] = (element, priority);
                    }

                    _size = i;
                }

                _version++;

                if (_size > 1)
                {
                    Heapify();
                }
            }
            else
            {
                foreach ((TElement element, TPriority priority) in items)
                {
                    Enqueue(element, priority);
                }
            }
        }

        /// <summary>
        ///     複数の要素を同じ優先度でまとめてキューに追加する。
        /// </summary>
        public void EnqueueRange(IEnumerable<TElement> elements, TPriority priority)
        {
            int count;
            if (elements is ICollection<TElement> collection &&
                (count = collection.Count) > _nodes.Length - _size)
            {
                Grow(checked(_size + count));
            }

            if (_size == 0)
            {
                int i = 0;
                (TElement, TPriority)[] nodes = _nodes;
                foreach (TElement element in elements)
                {
                    if (nodes.Length == i)
                    {
                        Grow(i + 1);
                        nodes = _nodes;
                    }

                    nodes[i++] = (element, priority);
                }

                _size = i;
                _version++;
            }
            else
            {
                foreach (TElement element in elements)
                {
                    Enqueue(element, priority);
                }
            }
        }

        /// <summary>
        ///     指定した要素をキューから削除する。
        ///     見つからない場合は false を返す。
        /// </summary>
        public bool Remove(
            TElement element,
            [MaybeNullWhen(false)] out TElement removedElement,
            [MaybeNullWhen(false)] out TPriority priority,
            IEqualityComparer<TElement> equalityComparer = null)
        {
            // 対象の要素の位置を探す。見つからない場合は失敗を返す。
            int index = FindIndex(element, equalityComparer);
            if (index < 0)
            {
                removedElement = default;
                priority = default;
                return false;
            }

            // 対象の要素を取り出し、末尾の要素でその位置を埋める。
            (TElement Element, TPriority Priority)[] nodes = _nodes;
            (removedElement, priority) = nodes[index];
            int newSize = --_size;

            // 埋めた要素が削除した要素より優先される場合は上へ、そうでなければ下へ移動してヒープを保つ。
            if (index < newSize)
            {
                (TElement Element, TPriority Priority) lastNode = nodes[newSize];

                if (_comparer == null)
                {
                    if (Comparer<TPriority>.Default.Compare(lastNode.Priority, priority) < 0)
                    {
                        MoveUpDefaultComparer(lastNode, index);
                    }
                    else
                    {
                        MoveDownDefaultComparer(lastNode, index);
                    }
                }
                else
                {
                    if (_comparer.Compare(lastNode.Priority, priority) < 0)
                    {
                        MoveUpCustomComparer(lastNode, index);
                    }
                    else
                    {
                        MoveDownCustomComparer(lastNode, index);
                    }
                }
            }

            // 参照を残さないよう末尾を空にする。
            nodes[newSize] = default;
            _version++;
            return true;
        }

        /// <summary>
        ///     キューを空にする。
        /// </summary>
        public void Clear()
        {
            if (RuntimeHelpers.IsReferenceOrContainsReferences<(TElement, TPriority)>())
            {
                Array.Clear(_nodes, 0, _size);
            }
            _size = 0;
            _version++;
        }

        /// <summary>
        ///     容量が指定値以上になるよう内部配列を拡張し、拡張後の容量を返す。
        /// </summary>
        public int EnsureCapacity(int capacity)
        {
            if (_nodes.Length < capacity)
            {
                Grow(capacity);
                _version++;
            }

            return _nodes.Length;
        }

        /// <summary>
        ///     要素数が容量の 90% 未満の場合、内部配列を要素数まで縮める。
        /// </summary>
        public void TrimExcess()
        {
            int threshold = (int)(_nodes.Length * 0.9);
            if (_size < threshold)
            {
                Array.Resize(ref _nodes, _size);
                _version++;
            }
        }

        /// <summary>
        ///     指定容量以上になるよう内部配列を拡張する。
        /// </summary>
        private void Grow(int minCapacity)
        {
            Debug.Assert(_nodes.Length < minCapacity);

            const int GrowFactor = 2;
            const int MinimumGrow = 4;

            int newcapacity = GrowFactor * _nodes.Length;

            if ((uint)newcapacity > ARRAY_MAX_SIZE) { newcapacity = ARRAY_MAX_SIZE; }

            newcapacity = Math.Max(newcapacity, _nodes.Length + MinimumGrow);

            if (newcapacity < minCapacity) { newcapacity = minCapacity; }

            Array.Resize(ref _nodes, newcapacity);
        }

        /// <summary>
        ///     ルートノードを削除し、末尾ノードを降ろしてヒープを保つ。
        /// </summary>
        private void RemoveRootNode()
        {
            int lastNodeIndex = --_size;
            _version++;

            if (lastNodeIndex > 0)
            {
                (TElement Element, TPriority Priority) lastNode = _nodes[lastNodeIndex];
                if (_comparer == null)
                {
                    MoveDownDefaultComparer(lastNode, 0);
                }
                else
                {
                    MoveDownCustomComparer(lastNode, 0);
                }
            }

            if (RuntimeHelpers.IsReferenceOrContainsReferences<(TElement, TPriority)>())
            {
                _nodes[lastNodeIndex] = default;
            }
        }

        /// <summary>
        ///     親ノードのインデックスを求める。
        /// </summary>
        private static int GetParentIndex(int index) => (index - 1) >> LOG_2_ARITY;

        /// <summary>
        ///     最初の子ノードのインデックスを求める。
        /// </summary>
        private static int GetFirstChildIndex(int index) => (index << LOG_2_ARITY) + 1;

        /// <summary>
        ///     内部配列全体をヒープ条件を満たすように並べ替える。
        /// </summary>
        private void Heapify()
        {
            (TElement Element, TPriority Priority)[] nodes = _nodes;
            int lastParentWithChildren = GetParentIndex(_size - 1);

            if (_comparer == null)
            {
                for (int index = lastParentWithChildren; index >= 0; --index)
                {
                    MoveDownDefaultComparer(nodes[index], index);
                }
            }
            else
            {
                for (int index = lastParentWithChildren; index >= 0; --index)
                {
                    MoveDownCustomComparer(nodes[index], index);
                }
            }
        }

        /// <summary>
        ///     既定の比較子を使い、ノードを親方向へ移動してヒープ条件を満たす位置に置く。
        /// </summary>
        private void MoveUpDefaultComparer((TElement Element, TPriority Priority) node, int nodeIndex)
        {
            Debug.Assert(_comparer is null);
            Debug.Assert(0 <= nodeIndex && nodeIndex < _size);

            (TElement Element, TPriority Priority)[] nodes = _nodes;

            while (nodeIndex > 0)
            {
                int parentIndex = GetParentIndex(nodeIndex);
                (TElement Element, TPriority Priority) parent = nodes[parentIndex];

                if (Comparer<TPriority>.Default.Compare(node.Priority, parent.Priority) < 0)
                {
                    nodes[nodeIndex] = parent;
                    nodeIndex = parentIndex;
                }
                else
                {
                    break;
                }
            }

            nodes[nodeIndex] = node;
        }

        /// <summary>
        ///     指定の比較子を使い、ノードを親方向へ移動してヒープ条件を満たす位置に置く。
        /// </summary>
        private void MoveUpCustomComparer((TElement Element, TPriority Priority) node, int nodeIndex)
        {
            Debug.Assert(_comparer is not null);
            Debug.Assert(0 <= nodeIndex && nodeIndex < _size);

            IComparer<TPriority> comparer = _comparer;
            (TElement Element, TPriority Priority)[] nodes = _nodes;

            while (nodeIndex > 0)
            {
                int parentIndex = GetParentIndex(nodeIndex);
                (TElement Element, TPriority Priority) parent = nodes[parentIndex];

                if (comparer.Compare(node.Priority, parent.Priority) < 0)
                {
                    nodes[nodeIndex] = parent;
                    nodeIndex = parentIndex;
                }
                else
                {
                    break;
                }
            }

            nodes[nodeIndex] = node;
        }

        /// <summary>
        ///     既定の比較子を使い、ノードを子方向へ移動してヒープ条件を満たす位置に置く。
        /// </summary>
        private void MoveDownDefaultComparer((TElement Element, TPriority Priority) node, int nodeIndex)
        {
            Debug.Assert(_comparer is null);
            Debug.Assert(0 <= nodeIndex && nodeIndex < _size);

            (TElement Element, TPriority Priority)[] nodes = _nodes;
            int size = _size;

            int i;
            while ((i = GetFirstChildIndex(nodeIndex)) < size)
            {
                (TElement Element, TPriority Priority) minChild = nodes[i];
                int minChildIndex = i;

                int childIndexUpperBound = Math.Min(i + ARITY, size);
                while (++i < childIndexUpperBound)
                {
                    (TElement Element, TPriority Priority) nextChild = nodes[i];
                    if (Comparer<TPriority>.Default.Compare(nextChild.Priority, minChild.Priority) < 0)
                    {
                        minChild = nextChild;
                        minChildIndex = i;
                    }
                }

                if (Comparer<TPriority>.Default.Compare(node.Priority, minChild.Priority) <= 0)
                {
                    break;
                }

                nodes[nodeIndex] = minChild;
                nodeIndex = minChildIndex;
            }

            nodes[nodeIndex] = node;
        }

        /// <summary>
        ///     指定の比較子を使い、ノードを子方向へ移動してヒープ条件を満たす位置に置く。
        /// </summary>
        private void MoveDownCustomComparer((TElement Element, TPriority Priority) node, int nodeIndex)
        {

            Debug.Assert(_comparer is not null);
            Debug.Assert(0 <= nodeIndex && nodeIndex < _size);

            IComparer<TPriority> comparer = _comparer;
            (TElement Element, TPriority Priority)[] nodes = _nodes;
            int size = _size;

            // 子ノードのうち最も優先されるものを探す。
            int i;
            while ((i = GetFirstChildIndex(nodeIndex)) < size)
            {
                (TElement Element, TPriority Priority) minChild = nodes[i];
                int minChildIndex = i;

                int childIndexUpperBound = Math.Min(i + ARITY, size);
                while (++i < childIndexUpperBound)
                {
                    (TElement Element, TPriority Priority) nextChild = nodes[i];
                    if (comparer.Compare(nextChild.Priority, minChild.Priority) < 0)
                    {
                        minChild = nextChild;
                        minChildIndex = i;
                    }
                }

                // ノードが子より優先される位置まで来たら止める。そうでなければ子を上に上げて下へ進む。
                if (comparer.Compare(node.Priority, minChild.Priority) <= 0)
                {
                    break;
                }

                nodes[nodeIndex] = minChild;
                nodeIndex = minChildIndex;
            }

            nodes[nodeIndex] = node;
        }

        /// <summary>
        ///     指定した要素のインデックスを探す。見つからない場合は -1 を返す。
        /// </summary>
        private int FindIndex(TElement element, IEqualityComparer<TElement> equalityComparer)
        {
            equalityComparer ??= EqualityComparer<TElement>.Default;
            ReadOnlySpan<(TElement Element, TPriority Priority)> nodes = _nodes.AsSpan(0, _size);

            if (typeof(TElement).IsValueType && equalityComparer == EqualityComparer<TElement>.Default)
            {
                for (int i = 0; i < nodes.Length; i++)
                {
                    if (EqualityComparer<TElement>.Default.Equals(element, nodes[i].Element))
                    {
                        return i;
                    }
                }
            }
            else
            {
                for (int i = 0; i < nodes.Length; i++)
                {
                    if (equalityComparer.Equals(element, nodes[i].Element))
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        /// <summary>
        ///     比較子を初期化する。
        ///     値型で既定の比較子の場合は null を返し、高速な既定比較の経路を使う。
        /// </summary>
        private static IComparer<TPriority> InitializeComparer(IComparer<TPriority> comparer)
        {
            if (typeof(TPriority).IsValueType)
            {
                if (comparer == Comparer<TPriority>.Default)
                {
                    return null;
                }

                return comparer;
            }
            else
            {
                return comparer ?? Comparer<TPriority>.Default;
            }
        }

        /// <summary>
        ///     キュー内の要素を順不同で列挙するコレクション。
        /// </summary>
        private sealed class UnorderedItemsCollection :
            IReadOnlyCollection<(TElement Element, TPriority Priority)>
        {
            internal readonly PriorityQueue<TElement, TPriority> _queue;

            /// <summary>
            ///     対象のキューを指定して生成する。
            /// </summary>
            internal UnorderedItemsCollection(PriorityQueue<TElement, TPriority> queue)
            {
                _queue = queue;
            }

            /// <summary> キューに入っている要素数。 </summary>
            public int Count => _queue._size;

            /// <summary>
            ///     要素を列挙する列挙子を取得する。
            /// </summary>
            public Enumerator GetEnumerator() => new Enumerator(_queue);

            IEnumerator<(TElement Element, TPriority Priority)>
                IEnumerable<(TElement Element, TPriority Priority)>.GetEnumerator()
                => GetEnumerator();

            /// <summary>
            ///     要素を列挙する列挙子を取得する。
            /// </summary>
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            /// <summary>
            ///     キュー内の要素を内部配列の順に列挙する列挙子。
            /// </summary>
            public struct Enumerator : IEnumerator<(TElement Element, TPriority Priority)>
            {
                private readonly PriorityQueue<TElement, TPriority> _queue;
                private readonly int _version;
                private int _index;
                private (TElement Element, TPriority Priority) _current;

                /// <summary>
                ///     対象のキューを指定して生成する。
                /// </summary>
                internal Enumerator(PriorityQueue<TElement, TPriority> queue)
                {
                    _queue = queue;
                    _version = queue._version;
                    _index = 0;
                    _current = default;
                }

                /// <summary> 現在の要素と優先度の組。 </summary>
                public (TElement Element, TPriority Priority) Current => _current;

                object IEnumerator.Current => _current;

                /// <summary>
                ///     次の要素へ進む。
                ///     列挙中にキューが変更された場合は例外を投げる。
                /// </summary>
                public bool MoveNext()
                {
                    if (_version != _queue._version)
                        throw new InvalidOperationException("Collection was modified during enumeration.");

                    if (_index < _queue._size)
                    {
                        _current = _queue._nodes[_index];
                        _index++;
                        return true;
                    }

                    _index = -1;
                    _current = default;
                    return false;
                }

                /// <summary>
                ///     列挙位置を先頭に戻す。
                /// </summary>
                public void Reset()
                {
                    if (_version != _queue._version)
                        throw new InvalidOperationException("Collection was modified.");

                    _index = 0;
                    _current = default;
                }

                /// <summary>
                ///     破棄時の処理。解放するリソースは無い。
                /// </summary>
                public void Dispose() { }
            }
        }
    }
}
