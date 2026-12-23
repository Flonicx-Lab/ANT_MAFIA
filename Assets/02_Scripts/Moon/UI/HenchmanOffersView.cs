using System;
using UnityEngine;

// 달 구역의 빈 주차장에 옛 주인 넷을 사는 단추를 걸고, 산 부하와 그 자리를 알린다.
public class HenchmanOffersView : MonoBehaviour
{
    [SerializeField] private ZoneView _zone;
    [SerializeField] private PriceTagView[] _tags; // Henchman 순서다
    [SerializeField] private Transform[] _nails; // 단추가 걸리는 땅의 자리다. 사도 남은 단추는 움직이지 않는다

    private Action[] _handlers;
    private HeistManager _heist;

    // 산 부하와 튀어나올 땅의 자리다.
    public event Action<Henchman, Vector2> Hired;

    private void Awake()
    {
        _handlers = new Action[_tags.Length];

        for (int i = 0; i < _tags.Length; i++)
        {
            var henchman = (Henchman)i;
            _handlers[i] = () => OnTagPressed(henchman);
        }
    }

    private void OnEnable()
    {
        for (int i = 0; i < _tags.Length; i++)
        {
            _tags[i].Pressed += _handlers[i];
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < _tags.Length; i++)
        {
            _tags[i].Pressed -= _handlers[i];
        }
    }

    public void Begin(HeistManager heist)
    {
        _heist = heist;
        Follow();
    }

    // 돈이 모자라도 걸어 두어 다음에 살 것이 늘 보인다.
    public void Follow()
    {
        for (int i = 0; i < _tags.Length; i++)
        {
            var henchman = (Henchman)i;

            if (_heist.IsFinished || _heist.Shop.Henchmen.CheckHire(henchman) != HeistFailure.None)
            {
                _tags[i].gameObject.SetActive(false);
                continue;
            }

            Money cost = _heist.Shop.Henchmen.GetCost(henchman);
            _tags[i].Follow(cost, _heist.Money.CanPay(cost), _zone.FindTagPoint(_nails[i].position));
        }
    }

    private void OnTagPressed(Henchman henchman)
    {
        HeistFailure result = _heist.Shop.Hire(henchman);
        SoundPlayer.Instance.PlayPurchase(result);

        if (result == HeistFailure.None)
        {
            Hired?.Invoke(henchman, _nails[(int)henchman].position);
        }
    }
}
