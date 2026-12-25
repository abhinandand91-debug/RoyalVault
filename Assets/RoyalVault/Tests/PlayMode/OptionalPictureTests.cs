using System.Collections;
using GameKit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RoyalVault.Tests
{
    // Licensed art is not in the public repository, so the pictures that use it must vanish cleanly
    public sealed class OptionalPictureTests
    {
        [Test]
        public void APictureShowsOnlyWithItsSprite()
        {
            Sprite sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            Image empty = NewImage(null);
            Image filled = NewImage(sprite);

            OptionalPicture.Attach(empty);
            OptionalPicture.Attach(filled);

            Assert.IsFalse(empty.enabled, "without a sprite");
            Assert.IsTrue(filled.enabled, "with a sprite");
            Object.Destroy(empty.gameObject);
            Object.Destroy(filled.gameObject);
            Object.Destroy(sprite);
        }

        [UnityTest]
        public IEnumerator EveryGuardianPictureInTheGameIsOptional()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            foreach (Image image in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (image.name == "Guardian" || image.name == "Guide")
                {
                    Assert.IsNotNull(image.GetComponent<OptionalPicture>(), image.transform.parent.name + "/" + image.name);
                }
            }
        }

        private static Image NewImage(Sprite sprite)
        {
            var image = new GameObject("Picture", typeof(RectTransform)).AddComponent<Image>();
            image.sprite = sprite;
            return image;
        }
    }
}
