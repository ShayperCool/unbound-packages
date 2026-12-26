// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial struct TMP_TextProcessingStack<T>
    {
        private const int k_DefaultCapacity = 4;

        public T[] itemStack;
        public int index;

        private T m_DefaultItem;
        private int m_Capacity;
        private int m_RolloverSize;
        private int m_Count;

        public int Count => m_Count;

        public T current => CurrentItem();

        public int rolloverSize
        {
            get => m_RolloverSize;
            set => m_RolloverSize = value;
        }

        public TMP_TextProcessingStack(T[] stack)
        {
            itemStack = stack;
            m_Capacity = stack != null ? stack.Length : 0;
            index = 0;
            m_RolloverSize = 0;
            m_DefaultItem = default(T);
            m_Count = 0;
        }

        public TMP_TextProcessingStack(int capacity)
        {
            itemStack = new T[capacity];
            m_Capacity = capacity;
            index = 0;
            m_RolloverSize = 0;
            m_DefaultItem = default(T);
            m_Count = 0;
        }

        public TMP_TextProcessingStack(int capacity, int rolloverSize)
        {
            itemStack = new T[capacity];
            m_Capacity = capacity;
            index = 0;
            m_RolloverSize = rolloverSize;
            m_DefaultItem = default(T);
            m_Count = 0;
        }

        private static int WrapIndex(int value, int modulus)
        {
            int rem = value % modulus;
            return rem < 0 ? rem + modulus : rem;
        }

        public void Clear()
        {
            if (itemStack != null && itemStack.Length > 0)
                global::System.Array.Clear(itemStack, 0, itemStack.Length);
            index = 0;
            m_Count = 0;
        }

        public void SetDefault(T item)
        {
            if (itemStack == null || itemStack.Length == 0)
            {
                m_Capacity = m_Capacity > 0 ? m_Capacity : k_DefaultCapacity;
                itemStack = new T[m_Capacity];
            }

            itemStack[0] = item;
            m_DefaultItem = item;
            index = 1;
            m_Count = 0;
        }

        public void Add(T item)
        {
            if (itemStack != null && index >= 0 && index < itemStack.Length)
            {
                itemStack[index] = item;
                index++;
                m_Count++;
            }
        }

        public T Remove()
        {
            index--;
            if (m_Count > 0)
                m_Count--;

            if (index <= 0)
            {
                index = 1;
                return m_DefaultItem;
            }

            if (itemStack == null || index - 1 >= itemStack.Length)
                return m_DefaultItem;

            return itemStack[index - 1];
        }

        public void Push(T item)
        {
            if (itemStack == null || itemStack.Length == 0)
            {
                m_Capacity = m_Capacity > 0 ? m_Capacity : k_DefaultCapacity;
                itemStack = new T[m_Capacity];
            }

            if (m_RolloverSize > 0)
            {
                if (itemStack.Length < m_RolloverSize)
                {
                    global::System.Array.Resize(ref itemStack, m_RolloverSize);
                    m_Capacity = m_RolloverSize;
                }

                int writeIndex = WrapIndex(index, m_RolloverSize);
                itemStack[writeIndex] = item;
                index = (writeIndex + 1) % m_RolloverSize;
                if (m_Count < m_RolloverSize)
                    m_Count++;
            }
            else
            {
                if (index < 0)
                    index = 0;

                if (index >= itemStack.Length)
                {
                    int nextCapacity = itemStack.Length > 0 ? itemStack.Length * 2 : k_DefaultCapacity;
                    if (nextCapacity <= index)
                        nextCapacity = index + 1;
                    m_Capacity = nextCapacity;
                    global::System.Array.Resize(ref itemStack, m_Capacity);
                }

                itemStack[index] = item;
                index++;
                m_Count++;
            }
        }

        public T Pop()
        {
            if (itemStack == null || itemStack.Length == 0)
                return m_DefaultItem;

            if (m_RolloverSize > 0)
            {
                if (m_Count <= 0)
                    return m_DefaultItem;

                int readIndex = WrapIndex(index - 1, m_RolloverSize);
                index = readIndex;
                m_Count--;
                if (readIndex >= itemStack.Length)
                    return m_DefaultItem;

                T rolledItem = itemStack[readIndex];
                itemStack[readIndex] = m_DefaultItem;
                return rolledItem;
            }

            if (index <= 0)
                return m_DefaultItem;

            index--;
            if (m_Count > 0)
                m_Count--;

            if (index >= itemStack.Length)
                return m_DefaultItem;

            T item = itemStack[index];
            itemStack[index] = m_DefaultItem;
            return item;
        }

        public T Peek()
        {
            return CurrentItem();
        }

        public T CurrentItem()
        {
            if (itemStack == null || itemStack.Length == 0)
                return m_DefaultItem;

            if (m_RolloverSize > 0)
            {
                if (m_Count <= 0)
                    return m_DefaultItem;

                int topIndex = WrapIndex(index - 1, m_RolloverSize);
                return topIndex < itemStack.Length ? itemStack[topIndex] : m_DefaultItem;
            }

            if (index <= 0)
                return m_DefaultItem;

            return index - 1 < itemStack.Length ? itemStack[index - 1] : m_DefaultItem;
        }

        public T PreviousItem()
        {
            if (itemStack == null || itemStack.Length == 0)
                return m_DefaultItem;

            if (m_RolloverSize > 0)
            {
                if (m_Count <= 0)
                    return m_DefaultItem;

                if (m_Count == 1 || m_RolloverSize == 1)
                {
                    int topIndex = WrapIndex(index - 1, m_RolloverSize);
                    return topIndex < itemStack.Length ? itemStack[topIndex] : m_DefaultItem;
                }

                int prevIndex = WrapIndex(index - 2, m_RolloverSize);
                return prevIndex < itemStack.Length ? itemStack[prevIndex] : m_DefaultItem;
            }

            if (index > 1 && index - 2 < itemStack.Length)
                return itemStack[index - 2];

            if (index == 1)
                return itemStack[0];

            return m_DefaultItem;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
