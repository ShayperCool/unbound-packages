using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D.Animation;

namespace UnityEditor.U2D.Animation.SpriteLibraryEditor
{
    internal enum ActionType
    {
        None = 0,
        CreateCategory = 1,
        RenameCategory = 2,
        DeleteCategory = 3,
        CreateLabel = 4,
        RenameLabel = 5,
        DeleteLabel = 6,
        SetLabelSprite = 7,
        RevertCategory = 8,
        RevertLabel = 9
    }

    internal class SpriteLibraryEditorModel : ScriptableObject
    {
        [SerializeField]
        private ActionType m_LastActionType;

        [SerializeField]
        private List<int> m_SelectedCategoryIndices = new List<int>();

        [SerializeField]
        private List<int> m_SelectedLabelIndices = new List<int>();

        [SerializeField]
        private List<SpriteLibCategoryOverride> m_CurrentLibrary = new List<SpriteLibCategoryOverride>();

        [SerializeField]
        private uint m_CurrentVersion;

        [SerializeField]
        private string m_PrimaryLibraryGUID;
    }
}
