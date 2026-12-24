// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public abstract partial class TMP_InputValidator : global::UnityEngine.ScriptableObject
    {
        public abstract char Validate(ref string text, ref int pos, char ch);
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
