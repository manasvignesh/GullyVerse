using UnityEngine;

namespace GullyVerse
{
    [RequireComponent(typeof(TextMesh),typeof(MeshRenderer))]
    public sealed class StreetSign : MonoBehaviour
    {
        private TextMesh label;
        private MeshRenderer letters;

        private void OnEnable()
        {
            label=GetComponent<TextMesh>();
            letters=GetComponent<MeshRenderer>();
            Font.textureRebuilt+=UseFontAtlas;
            if(label.font==null) return;
            label.font.RequestCharactersInTexture(label.text,label.fontSize,label.fontStyle);
            UseFontAtlas(label.font);
        }

        private void OnDisable() => Font.textureRebuilt-=UseFontAtlas;

        private void UseFontAtlas(Font font)
        {
            if(font == label.font && letters.sharedMaterial != null)
                letters.sharedMaterial.mainTexture=font.material.mainTexture;
        }
    }
}
