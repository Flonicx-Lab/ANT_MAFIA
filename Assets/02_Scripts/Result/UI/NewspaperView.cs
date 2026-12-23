using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 결산의 곡에 맞춰 신문이 날아와 놓이고, 군단, 사진, 도장이 차례로 나온다. 누르면 바로 다 펼친다.
public class NewspaperView : MonoBehaviour
{
    // 곡의 처음부터 잰, 북이 울리는 때다. 곡을 바꾸면 다시 잰다.
    private const float LandSeconds = 2.3f;
    private const float FirstAntSeconds = 2.79f;
    private const float CrewSeconds = 3.29f;
    private const float FlashSeconds = 4.28f; // 잠깐 조용하다가 북이 다시 들어오는 자리다
    private const float FirstStampSeconds = 5.28f;
    private const float BeatSeconds = 0.493f;

    // 음원의 처음부터 그 소리가 닿을 때까지다.
    private const float NewspaperHitSeconds = 0.92f;
    private const float FlashHitSeconds = 0.07f;

    private const float SlapSeconds = 0.1f; // 부풀었던 신문이 책상에 닿는 마지막 순간이다
    private const float FlownScale = 0.04f;
    private const float SlapScale = 1.14f;
    private const float SpinTurns = 3f;
    private const float FlashFadeSeconds = 0.35f;
    private const float GlareFadeSeconds = 0.9f;
    private const float FlashAlpha = 0.6f;

    [SerializeField] private CanvasGroup _sheet;
    [SerializeField] private ArmyView _army;
    [SerializeField] private ArmyBowView _henchmen;
    [SerializeField] private GameObject[] _targetStamps; // 서버 기획표 단계 순서
    [SerializeField] private RawImage _photo;
    [SerializeField] private Texture _moonlessSky;
    [SerializeField] private GameObject _photoCaption;
    [SerializeField] private GameObject _moonlessCaption;
    [SerializeField] private Image _photoGlare; // 번쩍인 뒤 사진 위에서 천천히 걷힌다
    [SerializeField] private Image _flash;

    private float _beganSeconds;
    private bool _isPlaying;
    private bool _isSkipped;
    private Vector3 _restScale;

    // 멈춘 게임 시간이 아니라 곡과 함께 흐르는 실제 시간이다.
    private float Elapsed => Time.realtimeSinceStartup - _beganSeconds;

    private void Awake() => _restScale = _sheet.transform.localScale;

    private void Update()
    {
        if (_isPlaying && !_isSkipped && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            _isSkipped = true;
            SoundPlayer.Instance.Cut(SoundCue.Newspaper);
        }
    }

    // 찍은 사진이 없으면 photo는 null이다.
    public void Open(IReadOnlyList<ColonyAnt> ants, IReadOnlyList<Henchman> hired, Texture photo)
    {
        _photo.texture = photo == null ? _moonlessSky : photo;
        _photoCaption.SetActive(photo != null);
        _moonlessCaption.SetActive(photo == null);
        Fold();
        StartCoroutine(OpenRoutine(ants, hired));
    }

    private void Fold()
    {
        _isPlaying = true;
        _isSkipped = false;
        // 펼치려고 누른 것이 단추까지 눌리지 않게 한다.
        _sheet.blocksRaycasts = false;
        _sheet.alpha = 0f;
        SetAlpha(_photoGlare, 0f);
        SetAlpha(_flash, 0f);
        _photo.enabled = false;

        foreach (GameObject stamp in _targetStamps)
        {
            stamp.SetActive(false);
        }
    }

    private IEnumerator OpenRoutine(IReadOnlyList<ColonyAnt> ants, IReadOnlyList<Henchman> hired)
    {
        // 이어 연 판은 카메라가 이번 프레임에 구역의 자리로 옮긴다. 캔버스는 그릴 때 따라오므로 그 뒤에 늘어놓는다.
        yield return new WaitForEndOfFrame();
        _army.Show(ants, hired);
        SoundPlayer.Instance.BeginResult();
        _beganSeconds = Time.realtimeSinceStartup;
        yield return FlyRoutine();
        yield return WaitRoutine(FirstAntSeconds);
        _army.RevealFirst();
        yield return WaitRoutine(CrewSeconds);
        _army.RevealCrew();
        yield return FlashRoutine();
        yield return StampRoutine();
        _isPlaying = false;
        // 펼치려고 누른 프레임에는 단추를 열지 않는다.
        yield return null;
        _sheet.blocksRaycasts = true;
        yield return _henchmen.BowRoutine();
    }

    private IEnumerator FlyRoutine()
    {
        yield return WaitRoutine(LandSeconds - NewspaperHitSeconds);
        PlayOnTime(SoundCue.Newspaper);
        _sheet.alpha = 1f;

        while (!IsDue(LandSeconds))
        {
            Fly(1f - ((LandSeconds - Elapsed) / NewspaperHitSeconds));
            yield return null;
        }

        _sheet.transform.localScale = _restScale;
        _sheet.transform.localRotation = Quaternion.identity;
    }

    // 멀리서 돌며 다가와 화면보다 부풀었다가 책상에 붙는다.
    private void Fly(float progress)
    {
        float slapStart = 1f - (SlapSeconds / NewspaperHitSeconds);
        float near = Mathf.Clamp01(progress / slapStart);
        float slap = Mathf.Clamp01((progress - slapStart) / (1f - slapStart));
        float scale = Mathf.Lerp(FlownScale, SlapScale, near * near) - ((SlapScale - 1f) * slap * slap);
        float left = 1f - near;
        _sheet.transform.localScale = _restScale * scale;
        _sheet.transform.localRotation = Quaternion.Euler(0f, 0f, 360f * SpinTurns * left * (1f + left) * 0.5f);
    }

    private IEnumerator FlashRoutine()
    {
        yield return WaitRoutine(FlashSeconds - FlashHitSeconds);
        PlayOnTime(SoundCue.Flash);
        yield return WaitRoutine(FlashSeconds);
        _photo.enabled = true;

        while (!IsDue(FlashSeconds + GlareFadeSeconds))
        {
            float age = Elapsed - FlashSeconds;
            SetAlpha(_flash, FlashAlpha * Fade(age / FlashFadeSeconds));
            SetAlpha(_photoGlare, Fade(age / GlareFadeSeconds));
            yield return null;
        }

        SetAlpha(_flash, 0f);
        SetAlpha(_photoGlare, 0f);
    }

    private IEnumerator StampRoutine()
    {
        for (int i = 0; i < _targetStamps.Length; i++)
        {
            yield return WaitRoutine(FirstStampSeconds + (BeatSeconds * i));
            _targetStamps[i].SetActive(true);
            PlayOnTime(SoundCue.Stamp);
        }

        yield return WaitRoutine(FirstStampSeconds + (BeatSeconds * _targetStamps.Length));
    }

    private IEnumerator WaitRoutine(float seconds)
    {
        while (!IsDue(seconds))
        {
            yield return null;
        }
    }

    private bool IsDue(float seconds) => _isSkipped || Elapsed >= seconds;

    // 건너뛰면 남은 소리가 한꺼번에 나지 않게 한다.
    private void PlayOnTime(SoundCue cue)
    {
        if (!_isSkipped)
        {
            SoundPlayer.Instance.Play(cue);
        }
    }

    private static float Fade(float ratio)
    {
        float left = 1f - Mathf.Clamp01(ratio);

        return left * left;
    }

    private static void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }
}
