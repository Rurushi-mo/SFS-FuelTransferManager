using System;
using UnityEngine;
using UnityEngine.UI;

namespace FuelTransfer.SfsDesktop
{
    internal sealed class SharpCheckmarkGraphic : MaskableGraphic
    {
        private static Texture2D sharedTexture;

        public override Texture mainTexture
        {
            get { return EnsureTexture(); }
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect rect = GetPixelAdjustedRect();
            CheckmarkBounds bounds = CheckmarkGraphicLayout.GetBounds(
                Math.Abs(rect.width),
                Math.Abs(rect.height));
            float centerX = rect.center.x;
            float centerY = rect.center.y;

            AddVertex(
                helper,
                centerX + (float)bounds.Left,
                centerY + (float)bounds.Bottom,
                0.0f,
                0.0f);
            AddVertex(
                helper,
                centerX + (float)bounds.Left,
                centerY + (float)bounds.Top,
                0.0f,
                1.0f);
            AddVertex(
                helper,
                centerX + (float)bounds.Right,
                centerY + (float)bounds.Top,
                1.0f,
                1.0f);
            AddVertex(
                helper,
                centerX + (float)bounds.Right,
                centerY + (float)bounds.Bottom,
                1.0f,
                0.0f);

            helper.AddTriangle(0, 1, 2);
            helper.AddTriangle(0, 2, 3);
        }

        private void AddVertex(
            VertexHelper helper,
            float x,
            float y,
            float u,
            float v)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = new Vector3(x, y, 0.0f);
            vertex.uv0 = new Vector2(u, v);
            helper.AddVert(vertex);
        }

        private static Texture2D EnsureTexture()
        {
            if (sharedTexture != null)
            {
                return sharedTexture;
            }

            byte[] alpha = CheckmarkRasterizer.CreateAlphaMask();
            Color32[] pixels = new Color32[alpha.Length];
            for (int index = 0; index < alpha.Length; index++)
            {
                pixels[index] = new Color32(255, 255, 255, alpha[index]);
            }

            Texture2D texture = new Texture2D(
                CheckmarkRasterizer.Width,
                CheckmarkRasterizer.Height,
                TextureFormat.RGBA32,
                false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sharedTexture = texture;
            return sharedTexture;
        }
    }
}
