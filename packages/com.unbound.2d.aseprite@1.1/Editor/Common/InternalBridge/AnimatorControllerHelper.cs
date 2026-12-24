#if UNITY_EDITOR
using System;
using UnityEditor.Animations;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite.Common
{
    internal static class AnimatorControllerHelper
    {
        public static AnimatorController CreateController(string name)
        {
            var controller = new AnimatorController
            {
                name = name ?? string.Empty
            };
            controller.AddLayer("Base Layer");
            return controller;
        }
    }
}
#endif
