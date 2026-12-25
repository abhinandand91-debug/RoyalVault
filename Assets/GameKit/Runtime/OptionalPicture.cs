using UnityEngine;
using UnityEngine.UI;

namespace GameKit
{
    // Hides an image whose sprite is missing from the project; Unity would draw it as a white box
    public sealed class OptionalPicture : MonoBehaviour
    {
        [SerializeField]
        private Image picture;

        //--------- Unity Methods ------
        private void Awake()
        {
            HideWithoutSprite();
        }

        //--------- Unity Methods ------
        public static OptionalPicture Attach(Image image)
        {
            var optional = image.gameObject.AddComponent<OptionalPicture>();
            optional.picture = image;
            optional.HideWithoutSprite();
            return optional;
        }

        private void HideWithoutSprite()
        {
            // null only while Attach is still adding the component
            if (picture != null)
            {
                picture.enabled = picture.sprite != null;
            }
        }
    }
}
