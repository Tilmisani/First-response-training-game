using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace FirstResponse
{
    public static class TrainingTypography
    {
        static FontAsset resource;
        public static FontAsset Font(Font source)
        {
            if (!resource) resource = FontAsset.CreateFontAsset(source);
            return resource;
        }

        public static void Style(UnityEngine.UIElements.TextElement control, FontAsset font, bool arabic, int size, Color color, bool wrap, TextAnchor alignment)
        {
            control.enableRichText = false;
            control.languageDirection = arabic ? LanguageDirection.RTL : LanguageDirection.LTR;
            control.style.unityTextGenerator = TextGeneratorType.Advanced;
            control.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
            control.style.fontSize = size;
            control.style.color = color;
            control.style.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            control.style.unityTextAlign = alignment;
            control.style.marginTop = 0;
            control.style.marginBottom = 0;
            control.style.marginLeft = 0;
            control.style.marginRight = 0;
        }
    }
}
