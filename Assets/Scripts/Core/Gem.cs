using UnityEngine;

namespace GemsCrush
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class Gem : MonoBehaviour
    {
        [SerializeField] private GemType _type;

        public GemType GetType()
        {
            return _type;
        }

        public void SetType(GemType type)
        {
            this._type = type;
            GetComponent<SpriteRenderer>().sprite = type.sprite;
        }
    }
}