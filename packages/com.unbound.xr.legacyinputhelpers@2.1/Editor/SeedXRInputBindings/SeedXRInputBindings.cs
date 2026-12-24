// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityEditor.XR.LegacyInputHelpers
{
    /// <summary>
    /// Editor utility that seeds standard cross-platform XR controller axes and buttons into
    /// <c>ProjectSettings/InputManager.asset</c>.
    /// </summary>
    public class SeedXRInputBindings
    {
        private enum InputAxisType
        {
            KeyOrMouseButton = 0,
            MouseMovement = 1,
            JoystickAxis = 2,
        }

        private readonly struct AxisDefinition
        {
            public readonly string Name;
            public readonly string PositiveButton;
            public readonly string NegativeButton;
            public readonly string AltPositiveButton;
            public readonly string AltNegativeButton;
            public readonly float Gravity;
            public readonly float Dead;
            public readonly float Sensitivity;
            public readonly bool Snap;
            public readonly bool Invert;
            public readonly InputAxisType Type;
            public readonly int HardwareAxis1Based;
            public readonly int JoyNum;

            public AxisDefinition(
                string name,
                InputAxisType type,
                int hardwareAxis1Based = 1,
                string positiveButton = "",
                string negativeButton = "",
                string altPositiveButton = "",
                string altNegativeButton = "",
                float gravity = 0.0f,
                float dead = 0.001f,
                float sensitivity = 1.0f,
                bool snap = false,
                bool invert = false,
                int joyNum = 0)
            {
                Name = name;
                Type = type;
                HardwareAxis1Based = hardwareAxis1Based;
                PositiveButton = positiveButton;
                NegativeButton = negativeButton;
                AltPositiveButton = altPositiveButton;
                AltNegativeButton = altNegativeButton;
                Gravity = gravity;
                Dead = dead;
                Sensitivity = sensitivity;
                Snap = snap;
                Invert = invert;
                JoyNum = joyNum;
            }
        }

        private static readonly AxisDefinition[] s_StandardBindings =
        {
            // 18 Left-hand bindings
            new AxisDefinition("XRI_Left_Primary2DAxis_Vertical", InputAxisType.JoystickAxis, hardwareAxis1Based: 2, dead: 0.19f, sensitivity: 1.0f, invert: true),
            new AxisDefinition("XRI_Left_Primary2DAxis_Horizontal", InputAxisType.JoystickAxis, hardwareAxis1Based: 1, dead: 0.19f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Left_Secondary2DAxis_Vertical", InputAxisType.JoystickAxis, hardwareAxis1Based: 18, dead: 0.19f, sensitivity: 1.0f, invert: true),
            new AxisDefinition("XRI_Left_Secondary2DAxis_Horizontal", InputAxisType.JoystickAxis, hardwareAxis1Based: 17, dead: 0.19f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Left_Trigger", InputAxisType.JoystickAxis, hardwareAxis1Based: 9, dead: 0.001f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Left_Grip", InputAxisType.JoystickAxis, hardwareAxis1Based: 11, dead: 0.001f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Left_IndexTouch", InputAxisType.JoystickAxis, hardwareAxis1Based: 13, dead: 0.001f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Left_ThumbTouch", InputAxisType.JoystickAxis, hardwareAxis1Based: 15, dead: 0.001f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Left_PrimaryButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 2", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Left_SecondaryButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 3", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Left_PrimaryTouch", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 12", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Left_SecondaryTouch", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 13", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Left_GripButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 4", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Left_TriggerButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 14", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Left_MenuButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 6", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Left_Primary2DAxisClick", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 8", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Left_Primary2DAxisTouch", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 16", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Left_Thumbrest", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 18", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),

            // 18 Right-hand bindings
            new AxisDefinition("XRI_Right_Primary2DAxis_Vertical", InputAxisType.JoystickAxis, hardwareAxis1Based: 5, dead: 0.19f, sensitivity: 1.0f, invert: true),
            new AxisDefinition("XRI_Right_Primary2DAxis_Horizontal", InputAxisType.JoystickAxis, hardwareAxis1Based: 4, dead: 0.19f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Right_Secondary2DAxis_Vertical", InputAxisType.JoystickAxis, hardwareAxis1Based: 20, dead: 0.19f, sensitivity: 1.0f, invert: true),
            new AxisDefinition("XRI_Right_Secondary2DAxis_Horizontal", InputAxisType.JoystickAxis, hardwareAxis1Based: 19, dead: 0.19f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Right_Trigger", InputAxisType.JoystickAxis, hardwareAxis1Based: 10, dead: 0.001f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Right_Grip", InputAxisType.JoystickAxis, hardwareAxis1Based: 12, dead: 0.001f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Right_IndexTouch", InputAxisType.JoystickAxis, hardwareAxis1Based: 14, dead: 0.001f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Right_ThumbTouch", InputAxisType.JoystickAxis, hardwareAxis1Based: 16, dead: 0.001f, sensitivity: 1.0f),
            new AxisDefinition("XRI_Right_PrimaryButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 0", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Right_SecondaryButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 1", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Right_PrimaryTouch", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 10", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Right_SecondaryTouch", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 11", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Right_GripButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 5", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Right_TriggerButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 15", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Right_MenuButton", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 7", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Right_Primary2DAxisClick", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 9", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Right_Primary2DAxisTouch", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 17", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("XRI_Right_Thumbrest", InputAxisType.KeyOrMouseButton, positiveButton: "joystick button 19", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),

            // 4 uGUI bindings
            new AxisDefinition("Submit", InputAxisType.KeyOrMouseButton, positiveButton: "return", altPositiveButton: "joystick button 0", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("Cancel", InputAxisType.KeyOrMouseButton, positiveButton: "escape", altPositiveButton: "joystick button 1", gravity: 1000.0f, dead: 0.001f, sensitivity: 1000.0f),
            new AxisDefinition("Horizontal", InputAxisType.JoystickAxis, hardwareAxis1Based: 1, dead: 0.19f, sensitivity: 1.0f),
            new AxisDefinition("Vertical", InputAxisType.JoystickAxis, hardwareAxis1Based: 2, dead: 0.19f, sensitivity: 1.0f, invert: true),

            // 3 Combined bindings
            new AxisDefinition("XRI_Combined_Trigger", InputAxisType.JoystickAxis, hardwareAxis1Based: 3, dead: 0.19f, sensitivity: 1.0f),
            new AxisDefinition("XRI_DPad_Vertical", InputAxisType.JoystickAxis, hardwareAxis1Based: 7, dead: 0.19f, sensitivity: 1.0f),
            new AxisDefinition("XRI_DPad_Horizontal", InputAxisType.JoystickAxis, hardwareAxis1Based: 6, dead: 0.19f, sensitivity: 1.0f),
        };

        /// <summary>
        /// Menu command that seeds missing XR input bindings and opens the Input Manager project settings.
        /// </summary>
        [MenuItem("Assets/Seed XR Input Bindings")]
        public static void GenerateXRBindingsMenuItem()
        {
            SeedXRInputBindings seeder = new SeedXRInputBindings();
            seeder.GenerateXRBindings();
            SettingsService.OpenProjectSettings("Project/Input");
        }

        /// <summary>
        /// Idempotently appends any missing standard XR bindings to <c>ProjectSettings/InputManager.asset</c>.
        /// </summary>
        public void GenerateXRBindings()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
            if (assets == null || assets.Length == 0 || assets[0] == null)
            {
                Debug.LogWarning("Unable to load ProjectSettings/InputManager.asset to seed XR input bindings.");
                return;
            }

            SerializedObject serializedObject = new SerializedObject(assets[0]);
            SerializedProperty axesProperty = serializedObject.FindProperty("m_Axes");
            if (axesProperty == null || !axesProperty.isArray)
            {
                Debug.LogWarning("ProjectSettings/InputManager.asset does not contain an m_Axes array.");
                return;
            }

            HashSet<string> existingNames = new HashSet<string>(StringComparer.Ordinal);
            int existingCount = axesProperty.arraySize;
            for (int i = 0; i < existingCount; i++)
            {
                SerializedProperty existingEntry = axesProperty.GetArrayElementAtIndex(i);
                SerializedProperty nameProp = existingEntry.FindPropertyRelative("m_Name");
                if (nameProp != null && !string.IsNullOrEmpty(nameProp.stringValue))
                {
                    existingNames.Add(nameProp.stringValue);
                }
            }

            bool modified = false;
            for (int i = 0; i < s_StandardBindings.Length; i++)
            {
                AxisDefinition def = s_StandardBindings[i];
                if (existingNames.Contains(def.Name))
                {
                    continue;
                }

                int insertIndex = axesProperty.arraySize;
                axesProperty.InsertArrayElementAtIndex(insertIndex);
                SerializedProperty entry = axesProperty.GetArrayElementAtIndex(insertIndex);

                SetStringProperty(entry, "m_Name", def.Name);
                SetStringProperty(entry, "descriptiveName", string.Empty);
                SetStringProperty(entry, "descriptiveNegativeName", string.Empty);
                SetStringProperty(entry, "negativeButton", def.NegativeButton);
                SetStringProperty(entry, "positiveButton", def.PositiveButton);
                SetStringProperty(entry, "altNegativeButton", def.AltNegativeButton);
                SetStringProperty(entry, "altPositiveButton", def.AltPositiveButton);
                SetFloatProperty(entry, "gravity", def.Gravity);
                SetFloatProperty(entry, "dead", def.Dead);
                SetFloatProperty(entry, "sensitivity", def.Sensitivity);
                SetBoolProperty(entry, "snap", def.Snap);
                SetBoolProperty(entry, "invert", def.Invert);
                SetIntProperty(entry, "type", (int)def.Type);
                SetIntProperty(entry, "axis", def.HardwareAxis1Based > 0 ? def.HardwareAxis1Based - 1 : 0);
                SetIntProperty(entry, "joyNum", def.JoyNum);

                existingNames.Add(def.Name);
                modified = true;
            }

            if (modified)
            {
                serializedObject.ApplyModifiedProperties();
            }
        }

        private static void SetStringProperty(SerializedProperty parent, string name, string value)
        {
            SerializedProperty prop = parent.FindPropertyRelative(name);
            if (prop != null)
            {
                prop.stringValue = value ?? string.Empty;
            }
        }

        private static void SetFloatProperty(SerializedProperty parent, string name, float value)
        {
            SerializedProperty prop = parent.FindPropertyRelative(name);
            if (prop != null)
            {
                prop.floatValue = value;
            }
        }

        private static void SetBoolProperty(SerializedProperty parent, string name, bool value)
        {
            SerializedProperty prop = parent.FindPropertyRelative(name);
            if (prop != null)
            {
                prop.boolValue = value;
            }
        }

        private static void SetIntProperty(SerializedProperty parent, string name, int value)
        {
            SerializedProperty prop = parent.FindPropertyRelative(name);
            if (prop != null)
            {
                prop.intValue = value;
            }
        }
    }
}
