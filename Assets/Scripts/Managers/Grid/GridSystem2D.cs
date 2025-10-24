using System;
using UnityEngine;
using TMPro;

namespace GemsCrush
{
    public class GridSystem2D<T>
    {
        private readonly int _width;
        private readonly int _height;
        private readonly float _cellSize;
        private readonly Vector3 _origin;
        private readonly T[,] _gridArray;

        private readonly CoordinateConverter _coordinateConverter;

        public event Action<int, int, T> OnValueChangeEvent;

        public static GridSystem2D<T> VerticalGrid(int width, int height, int cellSize, Vector3 origin, bool debug = false)
        {
            return new GridSystem2D<T>(width, height, cellSize, origin, new VerticalConverter(), debug);
        }

        public static GridSystem2D<T> HorizontalGrid(int width, int height, int cellSize, Vector3 origin, bool debug = false)
        {
            return new GridSystem2D<T>(width, height, cellSize, origin, new HorizontalConverter(), debug);
        }

        public GridSystem2D(int width, int height, float cellSize, Vector3 origin, CoordinateConverter coordinateConverter, bool debug)
        {
            this._width = width;
            this._height = height;
            this._cellSize = cellSize;
            this._origin = origin;
            this._coordinateConverter = coordinateConverter ?? new VerticalConverter();

            _gridArray = new T[width, height];

            if (debug)
            {
                DrawDebugLines();
            }
        }

        // get value from a grid position:
        public T GetValue(Vector3 worldPosition)
        {
            var gridposition = GetGridXY(worldPosition);
            return GetValue(gridposition.x, gridposition.y);
        }

        public T GetValue(int x, int y)
        {
            return IsValid(x, y) ? _gridArray[x, y] : default;
        }

        // set value from a grid position:
        public void SetValue(Vector3 worldPosition, T value)
        {
            var gridPosition = _coordinateConverter.WorldToGrid(worldPosition, _cellSize, _origin);
            SetValue(gridPosition.x, gridPosition.y, value);
        }

        public void SetValue(int x, int y, T value)
        {
            if (IsValid(x, y))
            {
                _gridArray[x, y] = value;
                OnValueChangeEvent?.Invoke(x, y, value);
            }
        }

        private bool IsValid(int x, int y) => x >= 0 && y >= 0 && x < _width && y < _height;

        public Vector3 GetWorldPositionCenter(int x, int y) => _coordinateConverter.GridToWorldCenter(x, y, _cellSize, _origin);

        public Vector3 GetWorldPosition(int x, int y) => _coordinateConverter.GridToWorld(x, y, _cellSize, _origin);

        public Vector2Int GetGridXY(Vector3 worldPosition) => _coordinateConverter.WorldToGrid(worldPosition, _cellSize, _origin);

        private void DrawDebugLines()
        {
            const float duration = 100f;
            var parent = new GameObject("Debugging");
            for (int i = 0; i < _width; i++)
            {
                for (int j = 0; j < _height; j++)
                {
                    CreateWorldText(parent, i + "_" + j, GetWorldPositionCenter(i, j), _coordinateConverter.Forward);
                    Debug.DrawLine(GetWorldPosition(i, j), GetWorldPosition(i, j + 1), Color.white, duration);
                    Debug.DrawLine(GetWorldPosition(i, j), GetWorldPosition(i + 1, j), Color.white, duration);
                }
            }
            Debug.DrawLine(GetWorldPosition(0, _height), GetWorldPosition(_width, _height), Color.white, duration);
            Debug.DrawLine(GetWorldPosition(_width, 0), GetWorldPosition(_width, _height), Color.white, duration);
        }

        TextMeshPro CreateWorldText(GameObject parent, string text, Vector3 position, Vector3 direction,
            int fontSize = 3, Color color = default, TextAlignmentOptions textAnchor = TextAlignmentOptions.Center, int sortingOrder = 0)
        {
            var gameObject = new GameObject("DebugText_" + text, typeof(TextMeshPro));
            gameObject.transform.SetParent(parent.transform);
            gameObject.transform.position = position;
            gameObject.transform.forward = direction;

            TextMeshPro textMeshPro = gameObject.GetComponent<TextMeshPro>();
            textMeshPro.text = text;
            textMeshPro.fontSize = fontSize;
            textMeshPro.color = color == default ? Color.white : color;
            textMeshPro.alignment = textAnchor;
            textMeshPro.sortingOrder = sortingOrder;

            return textMeshPro;
        }
    }

    public class VerticalConverter: CoordinateConverter 
    {
        public override Vector3 Forward => Vector3.forward;

        public override Vector3 GridToWorld(int x, int y, float cellSize, Vector3 origin)
        {
            return new Vector3(x, y, 0) * cellSize + origin;
        }

        public override Vector2Int WorldToGrid(Vector3 worldPosition, float cellSize, Vector3 origin)
        {
            var gridPosition = (worldPosition - origin) / cellSize;
            var x = Mathf.FloorToInt(gridPosition.x);
            var y = Mathf.FloorToInt(gridPosition.y);
            return new Vector2Int(x, y);
        }

        public override Vector3 GridToWorldCenter(int x, int y, float cellSize, Vector3 origin)
        {
            return new Vector3(x * cellSize + cellSize * 0.5f, y * cellSize + cellSize * 0.5f, 0) + origin;
        }
    }

    public class HorizontalConverter : CoordinateConverter
    {
        public override Vector3 Forward => -Vector3.up;

        public override Vector3 GridToWorld(int x, int y, float cellSize, Vector3 origin)
        {
            return new Vector3(x, 0, y) * cellSize + origin;
        }

        public override Vector2Int WorldToGrid(Vector3 worldPosition, float cellSize, Vector3 origin)
        {
            var gridPosition = (worldPosition - origin) / cellSize;
            var x = Mathf.FloorToInt(gridPosition.x);
            var y = Mathf.FloorToInt(gridPosition.z);
            return new Vector2Int(x, y);
        }

        public override Vector3 GridToWorldCenter(int x, int y, float cellSize, Vector3 origin)
        {
            return new Vector3(x * cellSize + cellSize * 0.5f, 0, y * cellSize + cellSize * 0.5f);
        }
    }

    public abstract class CoordinateConverter
    {
        public abstract Vector3 GridToWorld(int x, int y, float cellSize, Vector3 origin);
        public abstract Vector2Int WorldToGrid(Vector3 worldPosition, float cellSize, Vector3 origin);
        // returns center of a cell in world coordinates:
        public abstract Vector3 GridToWorldCenter(int x, int y, float cellSize, Vector3 origin);
        public abstract Vector3 Forward { get; }
    }
}