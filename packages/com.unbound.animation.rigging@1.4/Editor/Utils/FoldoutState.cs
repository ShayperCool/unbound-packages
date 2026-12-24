namespace UnityEditor.Animations.Rigging
{
    internal class FoldoutState
    {
        public bool value { get; set; }

        public FoldoutState(bool defaultValue = false)
        {
            value = defaultValue;
        }
    }
}
