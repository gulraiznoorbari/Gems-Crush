namespace GemsCrush
{
    public class Tile<T>
    {
        private GridSystem2D<Tile<T>> _grid;
        private readonly int _x;
        private readonly int _y;
        private T _gem;

        public Tile(GridSystem2D<Tile<T>> grid, int x, int y)
        {
            this._grid = grid;
            this._x = x;
            this._y = y;
        }

        public void SetGem(T gem)
        {
            this._gem = gem;
        }

        public T GetGem() => _gem;

    }
}
