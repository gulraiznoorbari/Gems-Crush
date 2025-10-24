using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

namespace GemsCrush
{
    public class Match3 : MonoBehaviour
    {
        [Header("Grid System")]
        [SerializeField] private int _width = 8;
        [SerializeField] private int _height = 8;
        [SerializeField] private int _cellSize = 1;
        [SerializeField] private bool _isDebugMode = true;
        [Header("Player Input")]
        [SerializeField] private Camera _camera;
        [SerializeField] private InputReader _playerInputReader;
        [Header("Gems")]
        [SerializeField] private Gem _gemPrefab;
        [SerializeField] private GemType[] _gemTypes;
        [SerializeField] private AudioManager _audioManager;
        [SerializeField] private Ease _ease = Ease.InOutQuad;
        [SerializeField] private GameObject explosion;

        private Vector3 _originPosition = Vector3.zero;
        private GridSystem2D<Tile<Gem>> _grid;
        private Vector2Int _selectedGem = Vector2Int.one * -1;
        private int _matchingGemPairStartColumn;
        private int _matchingGemPairEndColumn;

        private void Start()
        {
            InitializeGrid();
            _playerInputReader.Fire += OnSelectGem;
        }

        private void OnDestroy()
        {
            _playerInputReader.Fire -= OnSelectGem;
        }

        private void InitializeGrid()
        {
            _grid = GridSystem2D<Tile<Gem>>.VerticalGrid(_width, _height, _cellSize, _originPosition, _isDebugMode);

            for (int row = 0; row < _width; row++)
            {
                for (int col = 0; col < _height; col++)
                {
                    CreateGems(row, col);
                }
            }
        }

        private void CreateGems(int x, int y)
        {
            var gem = Instantiate(_gemPrefab, _grid.GetWorldPositionCenter(x, y), Quaternion.identity, transform);
            gem.SetType(_gemTypes[Random.Range(0, _gemTypes.Length)]);
            
            var tile = new Tile<Gem>(_grid, x, y);
            tile.SetGem(gem);
            
            _grid.SetValue(x, y, tile);
        }

        private void OnSelectGem()
        {
            var gridPosition = _grid.GetGridXY(_camera.ScreenToWorldPoint(_playerInputReader.Selected));

            if (!IsValidPosition(gridPosition) || IsEmptyPosition(gridPosition)) return;

            if (_selectedGem == gridPosition)  // double click on a gem
            {
                DeselectGem();
                _audioManager.PlayDeselectSound();
            } 
            else if (_selectedGem == Vector2Int.one * -1) // if gem not already selected
            {
                SelectGem(gridPosition);
                _audioManager.PlayClickSound();
            } 
            else
            {
                if (AreAdjacent(_selectedGem, gridPosition))
                {
                    StartCoroutine(RunGameLoop(_selectedGem, gridPosition));
                } 
                else
                {
                    DeselectGem();
                }
            }
        }

        private void DeselectGem() 
        {
            _selectedGem = new Vector2Int(-1, -1);
        }

        private void SelectGem(Vector2Int gridPosition) 
        {
            _selectedGem = gridPosition;
        }

        private bool AreAdjacent(Vector2Int a, Vector2Int b)
        {
            var dx = Mathf.Abs(a.x - b.x);
            var dy = Mathf.Abs(a.y - b.y);
            return (dx == 1 && dy == 0) || (dx == 0 && dy == 1);
            // for considering diagonals as well:
            // return (dx <= 1 && dy <= 1) && (dx + dy > 0);
        }

        private IEnumerator RunGameLoop(Vector2Int gridPositionA, Vector2Int gridPositionB)
        {
            // swap gems
            yield return StartCoroutine(SwapGems(gridPositionA, gridPositionB));
            // find matching pair
            var matchingGems = FindMatchingGems();
            // destroy/explode the pair
            yield return StartCoroutine(ExplodeMatchedTiles(matchingGems));
            // make remaining gems fall down
            yield return StartCoroutine(MakeGemsFallDown());
            // replace empty spot
            yield return StartCoroutine(FillEmptySpots());

            DeselectGem();
        }

        private IEnumerator FillEmptySpots()
        {
            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    if (_grid.GetValue(x, y) == null)
                    {
                        CreateGems(x, y);
                        _audioManager.PlayPopSound();
                        yield return new WaitForSeconds(0.1f);
                    }
                }
            }
        }

        private IEnumerator MakeGemsFallDown()
        {
            for (int x = _matchingGemPairStartColumn; x < _matchingGemPairEndColumn; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    if (_grid.GetValue(x, y) == null)
                    {
                        for (int i = y + 1; i < _height; i++)
                        {
                            if (_grid.GetValue(x, i) != null)
                            {
                                var gem = _grid.GetValue(x, i).GetGem();

                                _grid.SetValue(x, y, _grid.GetValue(x, i));
                                _grid.SetValue(x, i, null);
                                
                                gem.transform.DOLocalMove(_grid.GetWorldPositionCenter(x, y), 0.25f).SetEase(_ease);
                                _audioManager.PlayWooshSound();
                                yield return new WaitForSeconds(0.1f);
                                break;
                            }
                        }
                    }
                }
            }
        }

        private IEnumerator ExplodeMatchedTiles(List<Vector2Int> matchedTiles)
        {
            _audioManager.PlayPopSound();
            foreach (var tile in matchedTiles)
            {
                var gem = _grid.GetValue(tile.x, tile.y).GetGem();
                _grid.SetValue(tile.x, tile.y, null);
                
                ExplodeVFX(tile);

                gem.transform.DOPunchScale(Vector3.one * 0.1f, 0.1f, 1, 0.5f);
                yield return new WaitForSeconds(0.1f);
                Destroy(gem.gameObject, 0.1f);
            }
        }

        private void ExplodeVFX(Vector2Int tile)
        {
            var vfx = Instantiate(explosion, transform);
            vfx.transform.position = _grid.GetWorldPositionCenter(tile.x, tile.y);
            Destroy(vfx, 3.0f);
        }

        private List<Vector2Int> FindMatchingGems()
        {
            var matches = new HashSet<Vector2Int>();

            // Horizontal
            for (int col = 0; col < _height; col++)
            {
                for (int row = 0; row < _width - 2; row++)
                {
                    var gem1 = _grid.GetValue(row, col);
                    var gem2 = _grid.GetValue(row + 1, col);
                    var gem3 = _grid.GetValue(row + 2, col);

                    if (gem1 == null || gem2 == null || gem3 == null) continue;

                    if (gem1.GetGem().GetType() == gem2.GetGem().GetType() && gem2.GetGem().GetType() == gem3.GetGem().GetType())
                    {
                        matches.Add(new Vector2Int(row, col));
                        matches.Add(new Vector2Int(row + 1, col));
                        matches.Add(new Vector2Int(row + 2, col));
                        _matchingGemPairStartColumn = row;
                        _matchingGemPairEndColumn =  row + 3;
                    }
                }
            }

            // Vertical
            for (int row = 0; row < _width; row++)
            {
                for (int col = 0; col < _height - 2; col++)
                {
                    var gem1 = _grid.GetValue(row, col);
                    var gem2 = _grid.GetValue(row, col + 1);
                    var gem3 = _grid.GetValue(row, col + 2);

                    if (gem1 == null || gem2 == null || gem3 == null) continue;

                    if (gem1.GetGem().GetType() == gem2.GetGem().GetType() && gem2.GetGem().GetType() == gem3.GetGem().GetType())
                    {
                        matches.Add(new Vector2Int(row, col));
                        matches.Add(new Vector2Int(row, col + 1));
                        matches.Add(new Vector2Int(row, col + 2));
                        _matchingGemPairStartColumn = row;
                        _matchingGemPairEndColumn = row + 1;
                    }
                }
            }

            if (matches.Count == 0)
            {
                _audioManager.PlayNoMatchSound();
            }
            else
            {
                _audioManager.PlayMatchSound();
            }

            return new List<Vector2Int>(matches);
        }

        IEnumerator SwapGems(Vector2Int gridPositionA, Vector2Int gridPositionB)
        {
            var tileA = _grid.GetValue(gridPositionA.x, gridPositionA.y);
            var tileB = _grid.GetValue(gridPositionB.x, gridPositionB.y);

            tileA.GetGem().transform.DOLocalMove(_grid.GetWorldPositionCenter(gridPositionB.x, gridPositionB.y), 0.5f).SetEase(_ease);
            tileB.GetGem().transform.DOLocalMove(_grid.GetWorldPositionCenter(gridPositionA.x, gridPositionA.y), 0.5f).SetEase(_ease);

            _grid.SetValue(gridPositionA.x, gridPositionA.y, tileB);
            _grid.SetValue(gridPositionB.x, gridPositionB.y, tileA);

            yield return new WaitForSeconds(0.5f);
        }

        private bool IsValidPosition(Vector2 gridPosition)
        {
            return gridPosition.x >= 0 && gridPosition.y >= 0 && gridPosition.x < _width && gridPosition.y < _height;
        }

        private bool IsEmptyPosition(Vector2Int gridPosition)
        {
            return _grid.GetValue(gridPosition.x, gridPosition.y) == null;
        }
    }
}