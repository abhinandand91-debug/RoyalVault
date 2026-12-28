using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using RoyalVault.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RoyalVault.Tests
{
    // Images drawn one after another share an atlas page, so each group is one draw
    public sealed class BatchingTests
    {
        [UnityTest]
        public IEnumerator NeighboursInTheRotorLooksShareATexture()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            Assume.That(Object.FindFirstObjectByType<WinStripView>(FindObjectsInactive.Include), Is.Not.Null, "only the Emerald and Noir looks have these parts");

            AssertShared("Machine", "Window Shadow", "Housing");
            AssertShared("Spin Holder", "Spin Shadow", "Spin Rotor", "Spin Light");
            AssertShared("Win Strip", "Bed", "Edge");
            // the guardian's art is licensed, so it may be missing
            if (Object.FindFirstObjectByType<GuardianRigView>() != null)
            {
                AssertShared("Rig", "hips", "torso", "head", "flap", "upper_l", "upper_r", "forearm_l", "forearm_r");
            }
        }

        private static void AssertShared(string parent, params string[] names)
        {
            var found = new Dictionary<string, Texture>();
            foreach (Image image in Object.FindObjectsByType<Image>(FindObjectsSortMode.None))
            {
                if (image.transform.parent != null && image.transform.parent.name == parent && System.Array.IndexOf(names, image.name) >= 0)
                {
                    found[image.name] = image.mainTexture;
                }
            }

            foreach (string name in names)
            {
                Assert.That(found.ContainsKey(name), Is.True, name + " is under " + parent);
                Assert.That(found[name], Is.EqualTo(found[names[0]]), name + " shares a texture with " + names[0]);
            }
        }
    }
}
