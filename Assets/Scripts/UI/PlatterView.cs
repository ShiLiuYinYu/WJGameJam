using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 右侧果盘视图：在盘子矩形内放置水果色块，后放置的总显示在更上层；盘子可被鼠标拖动。
    /// 盘面坐标以盘子中心为原点（盘子 pivot 必须为 0.5, 0.5），拖动范围钳制在父级区域内。
    /// </summary>
    public class PlatterView : MonoBehaviour
    {
        [SerializeField] private RectTransform plateRect;
        [SerializeField] private TMP_FontAsset fruitFont;

        /// <summary>水果显示尺寸（固定，不随体积缩放）。</summary>
        [SerializeField] private Vector2 fruitSize = new Vector2(120f, 120f);

        /// <summary>常驻容量提示文本（显示「果盘 已用/总容量 格」）。</summary>
        [SerializeField] private TextMeshProUGUI capacityLabel;

        private readonly List<RectTransform> placedFruits = new List<RectTransform>();
        private readonly List<FruitDefinition> placedDefinitions = new List<FruitDefinition>();
        private RectTransform rect;
        private Vector2 plateHomePosition;
        private Vector2 grabOffset;
        private bool homeRecorded;
        private int capacity = PlayerProfile.BasePlatterCapacity;
        private int currentVolume;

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

        /// <summary>盘面矩形（拖动范围与命中判定都以它为准）。</summary>
        public RectTransform PlateRect => Plate;

        /// <summary>盘面上已放置的水果数量。</summary>
        public int PlacedCount => placedFruits.Count;

        /// <summary>盘面上已放置的水果种类（出餐结算用，按放置顺序）。</summary>
        public IReadOnlyList<FruitDefinition> PlacedFruits => placedDefinitions;

        /// <summary>果盘容量（格）。</summary>
        public int Capacity
        {
            get { return capacity; }
            set
            {
                capacity = value > 0 ? value : PlayerProfile.BasePlatterCapacity;
                RefreshCapacityLabel();
            }
        }

        /// <summary>盘面上已占用的体积（格）。</summary>
        public int PlacedVolume => currentVolume;

        private void Awake()
        {
            capacity = PlayerProfile.PlatterCapacity;
            RecordHomePosition();
            RefreshCapacityLabel();
        }

        /// <summary>记录盘子初始位置，供拖动结束后回位。</summary>
        public void RecordHomePosition()
        {
            plateHomePosition = Plate.anchoredPosition;
            homeRecorded = true;
        }

        /// <summary>屏幕点是否落在盘子矩形内。</summary>
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(Plate, screenPoint, null);
        }

        /// <summary>屏幕点下是否压着盘面上已有的水果（压在水果上是拾取，不是拖盘子）。</summary>
        public bool IsFruitAtScreenPoint(Vector2 screenPoint)
        {
            return IndexOfFruitAt(screenPoint) >= 0;
        }

        /// <summary>
        /// 尝试从屏幕点开始拖动盘子：只有按在盘子空白处才成立（按在水果上属于拾取）。
        /// </summary>
        /// <returns>是否可以开始拖动。</returns>
        public bool BeginPlateDrag(Vector2 screenPoint)
        {
            if (!ContainsScreenPoint(screenPoint) || IsFruitAtScreenPoint(screenPoint))
            {
                return false;
            }

            if (!homeRecorded)
            {
                RecordHomePosition();
            }

            var parent = Plate.parent as RectTransform;
            if (parent == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, null, out Vector2 localPoint))
            {
                return false;
            }

            grabOffset = Plate.anchoredPosition - localPoint;
            return true;
        }

        /// <summary>拖动盘子到屏幕点对应的位置，位置钳制在父级区域内。</summary>
        public void DragPlateTo(Vector2 screenPoint)
        {
            var parent = Plate.parent as RectTransform;
            if (parent == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, null, out Vector2 localPoint))
            {
                return;
            }

            Plate.anchoredPosition = ClampToBounds(parent, localPoint + grabOffset);
        }

        /// <summary>盘子回到拖动前记录的初始位置。</summary>
        public void ResetPlatePosition()
        {
            Plate.anchoredPosition = plateHomePosition;
        }

        /// <summary>把水果放置到屏幕点对应的盘面位置，新放置的位于最上层；sprite 为 null 时回退色块。</summary>
        public bool PlaceFruit(FruitDefinition definition, Sprite sprite, Vector2 screenPoint)
        {
            if (definition == null)
            {
                return false;
            }

            Vector2 displaySize = fruitSize;

            var fruit = new GameObject("Fruit_" + definition.Id, typeof(RectTransform), typeof(Image));
            var fruitRect = (RectTransform)fruit.transform;
            fruitRect.SetParent(Plate, false);
            fruitRect.anchorMin = new Vector2(0.5f, 0.5f);
            fruitRect.anchorMax = new Vector2(0.5f, 0.5f);
            fruitRect.pivot = new Vector2(0.5f, 0.5f);
            fruitRect.sizeDelta = displaySize;

            var image = fruit.GetComponent<Image>();
            image.raycastTarget = false;

            if (sprite != null)
            {
                image.sprite = sprite;
                image.preserveAspect = true;
                image.color = Color.white;
            }
            else
            {
                image.color = definition.Color;
            }

            var nameObject = new GameObject("Name", typeof(RectTransform));
            var nameRect = (RectTransform)nameObject.transform;
            nameRect.SetParent(fruitRect, false);
            nameRect.anchorMin = Vector2.zero;
            nameRect.anchorMax = Vector2.one;
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;

            var label = nameObject.AddComponent<TextMeshProUGUI>();
            label.text = sprite != null ? string.Empty : definition.DisplayName;
            label.fontSize = displaySize.x * 0.32f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.12f, 0.14f, 0.16f, 0.92f);
            label.raycastTarget = false;
            if (fruitFont != null)
            {
                label.font = fruitFont;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Plate, screenPoint, null, out Vector2 localPoint))
            {
                fruitRect.anchoredPosition = ClampToPlate(localPoint, displaySize);
            }

            fruitRect.SetAsLastSibling();

            placedFruits.Add(fruitRect);
            placedDefinitions.Add(definition);
            currentVolume += definition.Volume;
            RefreshCapacityLabel();
            return true;
        }

        /// <summary>盘面剩余容量是否放得下该水果（体积之和 ≤ 容量）。</summary>
        public bool CanPlace(FruitDefinition definition)
        {
            return definition != null && currentVolume + definition.Volume <= capacity;
        }

        /// <summary>刷新常驻容量提示文本（果盘 已用/总容量 格）。</summary>
        private void RefreshCapacityLabel()
        {
            if (capacityLabel != null)
            {
                capacityLabel.text = "果盘 " + currentVolume + "/" + capacity + " 格";
            }
        }

        /// <summary>取屏幕点下最上层的水果并从盘面移除；成功时返回其种类。</summary>
        public bool TryTakeTopFruit(Vector2 screenPoint, out FruitDefinition definition)
        {
            definition = null;

            int index = IndexOfFruitAt(screenPoint);
            if (index < 0)
            {
                return false;
            }

            RectTransform fruitRect = placedFruits[index];
            definition = placedDefinitions[index];
            placedFruits.RemoveAt(index);
            placedDefinitions.RemoveAt(index);
            currentVolume -= definition.Volume;

            if (fruitRect != null)
            {
                Destroy(fruitRect.gameObject);
            }

            RefreshCapacityLabel();
            return true;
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
            currentVolume = 0;
            RefreshCapacityLabel();
            return result;
        }

        /// <summary>清空盘面显示但不返回水果（出餐结算卖出用）。</summary>
        public void ClearPlacedFruits()
        {
            for (int i = 0; i < placedFruits.Count; i++)
            {
                if (placedFruits[i] != null)
                {
                    Destroy(placedFruits[i].gameObject);
                }
            }

            placedFruits.Clear();
            placedDefinitions.Clear();
            currentVolume = 0;
            RefreshCapacityLabel();
        }

        private int IndexOfFruitAt(Vector2 screenPoint)
        {
            for (int i = placedFruits.Count - 1; i >= 0; i--)
            {
                if (placedFruits[i] != null && RectTransformUtility.RectangleContainsScreenPoint(placedFruits[i], screenPoint, null))
                {
                    return i;
                }
            }

            return -1;
        }

        private Vector2 ClampToPlate(Vector2 localPoint, Vector2 fruitDisplaySize)
        {
            Vector2 halfPlate = Plate.rect.size * 0.5f;
            Vector2 halfFruit = fruitDisplaySize * 0.5f;
            float maxX = Mathf.Max(0f, halfPlate.x - halfFruit.x);
            float maxY = Mathf.Max(0f, halfPlate.y - halfFruit.y);
            return new Vector2(Mathf.Clamp(localPoint.x, -maxX, maxX), Mathf.Clamp(localPoint.y, -maxY, maxY));
        }

        private Vector2 ClampToBounds(RectTransform bounds, Vector2 position)
        {
            Vector2 halfBounds = bounds.rect.size * 0.5f;
            Vector2 halfPlate = Plate.rect.size * 0.5f;
            float maxX = Mathf.Max(0f, halfBounds.x - halfPlate.x);
            float maxY = Mathf.Max(0f, halfBounds.y - halfPlate.y);
            return new Vector2(Mathf.Clamp(position.x, -maxX, maxX), Mathf.Clamp(position.y, -maxY, maxY));
        }
    }
}
