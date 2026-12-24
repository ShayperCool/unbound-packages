#if UNITY_EDITOR && ENABLE_2D_ANIMATION
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unbound.PsdImporter.Tests
{
    public class CharacterRigTests
    {
        [UnityTest]
        public IEnumerator RotatedChain_InstantiationPreservesLocalPoseUnderScaledParent()
        {
            var parent = new GameObject("ScaledParent");
            try
            {
                parent.transform.localScale = new Vector3(2f, 0.5f, 1f);
                parent.transform.localRotation = Quaternion.Euler(0f, 0f, 27f);
                string path = AssetDatabase.GUIDToAssetPath("7b0edca35e0b405dad7bb67ff5ecea90");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab);
                var instance = Object.Instantiate(prefab, parent.transform, false);
                yield return null;

                // Early is serialized before Late. The completed parent must contribute
                // to the imported scale even when the prefab is cloned under a scaled rig.
                Transform child = instance.transform.Find("Base/Late/Early");
                Assert.IsNotNull(child);
                Assert.AreEqual(new Vector3(0.375f, 0.5f, 0f), child.localPosition);
                Assert.AreEqual(Quaternion.identity, child.localRotation);
                Assert.AreEqual(new Vector3(0.9999999f, 0.9999999f, 1f), child.localScale);
                Assert.AreEqual(new Vector3(0.5f, 0.125f, 0f), child.parent.localPosition);
                Assert.AreEqual(new Quaternion(0f, 0f, 0.398749083f, 0.9170601f), child.parent.localRotation);
                Assert.AreEqual(new Vector3(0.999999762f, 0.999999762f, 1f), child.parent.localScale);
            }
            finally
            {
                Object.Destroy(parent);
            }
        }
    }
}
#endif
