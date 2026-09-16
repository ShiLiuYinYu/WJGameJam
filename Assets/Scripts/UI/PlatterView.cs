using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 右侧拼果盘视图：在盘子矩形内放置水果色块，后放置的总显示在更上层。
    /// 盘面坐标以盘子中心为原点（盘子 pivot 必须为 0.5, 0.5）。
    /// </summary>
    public class PlatterView : MonoBehaviour
    {
        [SerializeField] private RectTransform plateRect;
        [SerializeField] private TMP_FontAsset fruitFont;
        [SerializeField] private Vector2 fruitSize = new Vector2(120f, 120f);

        private readonly List<RectTransform> placedFruits = new List<RectTransform>();
        private readonly List<FruitDefinition> placedDefinitions = new List<FruitDefinition>();
        private RectTransform rect;

        private RectTransform Plate
        {
            get
            {
                if (plateRect != null)
                {
                    return plateRect;
                }

                if (rect == null)
                {
                    rect = (RectTransform)transform;
                }

                return rect;
            }
        }

        /// <summary>盘面上已放置的水果数量。</summary>
        public int PlacedCount => placedFruits.Count;

        /// <summary>屏幕点是否落在盘子矩形内。</summary>
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(Plate, screenPoint, null);
        }

        /// <summary>把水果放置到屏幕点对应的盘面位置，新放置的位于最上层。</summary>
        public void PlaceFruit(FruitDefinition definition, Vector2 screenPoint)
        {
            if (definition == null)
            {
                return;
            }

            var fruit = new GameObject("Fruit_" + definition.Id, typeof(RectTransform), typeof(Image));
            var fruitRect = (RectTransform)fruit.transform;
            fruitRect.SetParent(Plate, false);
            fruitRect.anchorMin = new Vector2(0.5f, 0.5f);
            fruitRect.anchorMax = new Vector2(0.5f, 0.5f);
            fruitRect.pivot = new Vector2(0.5f, 0.5f);
            fruitRect.sizeDelta = fruitSize;

            var image = fruit.GetComponent<Image>();
            image.color = definition.Color;
            image.raycastTarget = false;

            var nameObject = new GameObject("Name", typeof(RectTransform));
            var nameRect = (RectTransform)nameObject.transform;
            nameRect.SetParent(fruitRect, false);
            nameRect.anchorMin = Vector2.zero;
            nameRect.anchorMax = Vector2.one;
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;

            var label = nameObject.AddComponent<TextMeshProUGUI>();
            label.text = definition.DisplayName;
            label.fontSize = fruitSize.x * 0.32f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.12f, 0.14f, 0.16f, 0.92f);
            label.raycastTarget = false;
            if (fruitFont != null)
            {
                label.font = fruitFont;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Plate, screenPoint, null, out Vector2 localPoint))
            {
                fruitRect.anchoredPosition = ClampToPlate(localPoint);
            }

            fruitRect.SetAsLastSibling();

            placedFruits.Add(fruitRect);
            placedDefinitions.Add(definition);
        }

        /// <summary>取屏幕点下最上层的水果并从盘面移除；成功时返回其种类。</summary>
        public bool TryTakeTopFruit(Vector2 screenPoint, out FruitDefinition definition)
        {
            definition = null;

            for (int i = placedFruits.Count - 1; i >= 0; i--)
            {
                RectTransform fruitRect = placedFruits[i];
                if (fruitRect == null)
                {
                    continue;
                }

                if (!RectTransformUtility.RectangleContainsScreenPoint(fruitRect, screenPoint, null))
                {
                    continue;
                }

                definition = placedDefinitions[i];
                placedFruits.RemoveAt(i);
                placedDefinitions.RemoveAt(i);
                Destroy(fruitRect.gameObject);
                return true;
            }

            return false;
        }

        /// <summary>取走盘面上全部水果并移除其显示，返回它们的种类（结束营业回收用）。</summary>
        public List<FruitDefinition> TakeAllFruits()
        {
            var result = new List<FruitDefinition>(placedDefinitions);

            for (int i = 0; i < placedFruits.Count; i++)
            {
                if (placedFruits[i] != null)
                {
                    Destroy(placedFruits[i].gameObject);
                }
            }

            placedFruits.Clear();
            placedDefinitions.Clear();
            return result;
        }

        private Vector2 ClampToPlate(Vector2 localPoint)
        {
            Vector2 halfPlate = Plate.rect.size * 0.5f;
            Vector2 halfFruit = fruitSize * 0.5f;
            float maxX = Mathf.Max(0f, halfPlate.x - halfFruit.x);
            float maxY = Mathf.Max(0f, halfPlate.y - halfFruit.y);
            return new Vector2(Mathf.Clamp(localPoint.x, -maxX, maxX), Mathf.Clamp(localPoint.y, -maxY, maxY));
        }
    }
}
