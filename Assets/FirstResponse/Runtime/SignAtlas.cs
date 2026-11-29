using UnityEngine;
using UnityEngine.UIElements;

namespace FirstResponse
{
    // A single offscreen panel renders live, fully shaped signs into a shared world texture.
    public sealed class SignAtlas : MonoBehaviour
    {
        const int Columns = 4;
        const int CellWidth = 512;
        const int CellHeight = 128;
        public UIDocument document;
        RenderTexture atlas;
        PanelSettings settings;
        Label[] labels;

        public void Refresh(LocalSign[] signs, Localization text, TrainingProgress progress, Font font)
        {
            if (labels == null) Initialize(signs);
            for (int i = 0; i < labels.Length; i++)
            {
                var label = labels[i];
                label.text = signs[i].Content(text, progress);
                int longest = 1;
                foreach (string line in label.text.Split('\n')) longest = Mathf.Max(longest, line.Length);
                int fontSize = Mathf.Clamp(730 / longest, 20, signs[i].showStatus ? 29 : 37);
                TrainingTypography.Style(label, TrainingTypography.Font(font), text.Arabic,
                    fontSize, new Color(.92f, .97f, .96f), false, TextAnchor.MiddleCenter);
            }
        }

        void Initialize(LocalSign[] signs)
        {
            int rows = Mathf.Max(1, (signs.Length + Columns - 1) / Columns);
            atlas = new RenderTexture(Columns * CellWidth, rows * CellHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "Localized room signs",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            atlas.Create();
            settings = Instantiate(document.panelSettings);
            settings.targetTexture = atlas;
            settings.clearColor = true;
            settings.colorClearValue = Color.clear;
            settings.clearDepthStencil = true;
            document.panelSettings = settings;
            var root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            labels = new Label[signs.Length];
            var blocks = new MaterialPropertyBlock();
            for (int i = 0; i < signs.Length; i++)
            {
                int column = i % Columns, row = i / Columns;
                var label = labels[i] = new Label { pickingMode = PickingMode.Ignore };
                label.style.position = Position.Absolute;
                label.style.left = column * CellWidth + 4;
                label.style.top = row * CellHeight + 2;
                label.style.width = CellWidth - 8;
                label.style.height = CellHeight - 4;
                root.Add(label);
                var surface = signs[i].surface;
                surface.GetPropertyBlock(blocks);
                blocks.SetTexture("_MainTex", atlas);
                blocks.SetVector("_MainTex_ST", new Vector4(1f / Columns, 1f / rows, column / (float)Columns, 1f - (row + 1f) / rows));
                surface.SetPropertyBlock(blocks);
            }
        }

        void OnDestroy()
        {
            if (atlas) { atlas.Release(); Destroy(atlas); }
            if (settings) Destroy(settings);
        }
    }
}
