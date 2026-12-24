// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial struct TMP_TextProcessingStack<T>
    {
        public int index;
        public T[] itemStack;
        public int Count { get { return default(int); } }
        public T current { get { return default(T); } }
        public int rolloverSize { get { return default(int); } set { } }
        public TMP_TextProcessingStack(int capacity) { this = default(TMP_TextProcessingStack<T>); }
        public TMP_TextProcessingStack(int capacity, int rolloverSize) { this = default(TMP_TextProcessingStack<T>); }
        public TMP_TextProcessingStack(T[] stack) { this = default(TMP_TextProcessingStack<T>); }
        public void Add(T item) {  }
        public void Clear() {  }
        public T CurrentItem() { return default(T); }
        public T Peek() { return default(T); }
        public T Pop() { return default(T); }
        public T PreviousItem() { return default(T); }
        public void Push(T item) {  }
        public T Remove() { return default(T); }
        public void SetDefault(T item) {  }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
