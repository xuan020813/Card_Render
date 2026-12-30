using UnityEngine;

namespace HSR
{
    /// <summary>
    /// 用真实卡牌素材驱动卡面：
    ///  ←/→ 或 A/D 切换卡牌（12 张）
    ///  ↑/↓ 或 W/S 切换色变体（每张 10 个）
    ///  数字键 1..0 直接跳到对应变体
    /// 边框 / 反光颜色随变体自动切换。
    /// </summary>
    public class CardImageController : MonoBehaviour
    {
        [Header("数据")]
        public Texture2D[] images;      // 平铺：card * variantsPerCard + variant
        public int cardCount = 12;
        public int variantsPerCard = 10;

        [Header("色变体边框配色（10 色，对应 c01..c10）")]
        public Color[] variantColors = new Color[]
        {
            new Color(0.95f, 0.35f, 0.20f), // 1 焰红
            new Color(0.35f, 0.65f, 1.00f), // 2 冰蓝
            new Color(0.75f, 0.45f, 1.00f), // 3 雷紫
            new Color(0.40f, 0.90f, 0.55f), // 4 风绿
            new Color(1.00f, 0.80f, 0.35f), // 5 金
            new Color(0.35f, 0.90f, 0.95f), // 6 青
            new Color(0.55f, 0.40f, 0.95f), // 7 量子靛
            new Color(0.90f, 0.85f, 0.70f), // 8 物理灰金
            new Color(1.00f, 0.95f, 0.50f), // 9 虚数黄
            new Color(1.00f, 0.50f, 0.70f)  // 10 玫粉
        };

        [Header("引用")]
        public Renderer cardRenderer;

        Material mat;
        int cardIndex;
        int variantIndex;

        void Start()
        {
            mat = cardRenderer != null ? cardRenderer.material : null;
            Apply();
        }

        void Update()
        {
            bool changed = false;

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            { cardIndex = (cardIndex - 1 + cardCount) % cardCount; changed = true; }
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            { cardIndex = (cardIndex + 1) % cardCount; changed = true; }
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            { variantIndex = (variantIndex - 1 + variantsPerCard) % variantsPerCard; changed = true; }
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            { variantIndex = (variantIndex + 1) % variantsPerCard; changed = true; }

            for (int i = 0; i < variantsPerCard; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                { variantIndex = i; changed = true; }
            }

            if (changed) Apply();
        }

        public void SetCard(int c) { cardIndex = Mathf.Clamp(c, 0, cardCount - 1); Apply(); }
        public void SetVariant(int v) { variantIndex = Mathf.Clamp(v, 0, variantsPerCard - 1); Apply(); }

        public void NextCard() { cardIndex = (cardIndex + 1) % cardCount; Apply(); }
        public void PrevCard() { cardIndex = (cardIndex - 1 + cardCount) % cardCount; Apply(); }

        void Apply()
        {
            int idx = cardIndex * variantsPerCard + variantIndex;

            if (mat != null && images != null && idx < images.Length && images[idx] != null)
                mat.SetTexture("_CardTex", images[idx]);

            Color accent = Color.white;
            if (variantColors != null && variantIndex < variantColors.Length)
                accent = variantColors[variantIndex];

            if (mat != null)
            {
                mat.SetColor("_BorderColor", accent);
                mat.SetColor("_BorderGlow", new Color(accent.r * 1.6f, accent.g * 1.6f, accent.b * 1.6f, 1f));
                mat.SetColor("_ShineColor", new Color(
                    Mathf.Clamp01(accent.r * 1.2f + 0.2f),
                    Mathf.Clamp01(accent.g * 1.2f + 0.2f),
                    Mathf.Clamp01(accent.b * 1.2f + 0.2f), 1f));
                mat.SetColor("_InnerLineColor", new Color(
                    Mathf.Clamp01(accent.r * 1.1f + 0.3f),
                    Mathf.Clamp01(accent.g * 1.1f + 0.3f),
                    Mathf.Clamp01(accent.b * 1.1f + 0.3f), 1f));
            }
        }
    }
}
