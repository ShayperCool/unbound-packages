// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Events
{
    [global::System.Serializable]
    public partial class UnityEventGameObject : global::UnityEngine.Events.UnityEvent<global::UnityEngine.GameObject>
    {
        public UnityEventGameObject() {}
    }

    [global::System.Serializable]
    public partial class UnityEventSprite : global::UnityEngine.Events.UnityEvent<global::UnityEngine.Sprite>
    {
        public UnityEventSprite() {}
    }

    [global::System.Serializable]
    public partial class UnityEventString : global::UnityEngine.Events.UnityEvent<string>
    {
        public UnityEventString() {}
    }

    [global::System.Serializable]
    public partial class UnityEventStringList : global::UnityEngine.Events.UnityEvent<global::System.Collections.Generic.List<string>>
    {
        public UnityEventStringList() {}
    }

    [global::System.Serializable]
    public partial class UnityEventTexture : global::UnityEngine.Events.UnityEvent<global::UnityEngine.Texture>
    {
        public UnityEventTexture() {}
    }
}
