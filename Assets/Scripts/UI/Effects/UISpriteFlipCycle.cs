using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class UISpriteFlipCycle : MonoBehaviour
{
    private const float EdgeAngle = 90f;

    [SerializeField] private Sprite[] _sprites;
    [SerializeField] private float _flipDuration = 0.4f;
    [SerializeField] private float _holdDuration = 0.6f;
    [SerializeField] private bool _isRandomOrder = true;

    private Image _image;

    private Vector3 _initialEuler;
    private int _currentIndex;

    private Sequence _flipSequence;

    private void Awake()
    {
        _image = GetComponent<Image>();
        _initialEuler = transform.localEulerAngles;
    }

    private void OnEnable()
    {
        transform.localEulerAngles = _initialEuler;

        if (_sprites == null || _sprites.Length == 0)
        {
            return;
        }

        _currentIndex = _isRandomOrder ? Random.Range(0, _sprites.Length) : 0;
        _image.sprite = _sprites[_currentIndex];

        float halfDuration = _flipDuration * 0.5f;
        Vector3 edgeEuler = _initialEuler + new Vector3(0f, EdgeAngle, 0f);
        Vector3 oppositeEdgeEuler = _initialEuler - new Vector3(0f, EdgeAngle, 0f);

        _flipSequence = DOTween.Sequence().AppendInterval(_holdDuration).Append(transform.DOLocalRotate(edgeEuler, halfDuration).From(_initialEuler, false).SetEase(Ease.InSine)).AppendCallback(ShowNextSprite).Append(transform.DOLocalRotate(_initialEuler, halfDuration).From(oppositeEdgeEuler, false).SetEase(Ease.OutSine)).SetLoops(-1).SetUpdate(true).SetLink(gameObject);
    }

    private void OnDisable()
    {
        if (_flipSequence != null)
        {
            _flipSequence.Kill();
            _flipSequence = null;
        }

        transform.localEulerAngles = _initialEuler;
    }
   
    private void ShowNextSprite()
    {
        _currentIndex = GetNextIndex();
        _image.sprite = _sprites[_currentIndex];
    }

    private int GetNextIndex()
    {
        if (_sprites.Length == 1)
        {
            return 0;
        }

        if (!_isRandomOrder)
        {
            return (_currentIndex + 1) % _sprites.Length;
        }

        int nextIndex = Random.Range(0, _sprites.Length - 1);

        if (nextIndex >= _currentIndex)
        {
            nextIndex++;
        }

        return nextIndex;
    }
}
