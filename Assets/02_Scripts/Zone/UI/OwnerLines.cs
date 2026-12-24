using System.Collections.Generic;
using UnityEngine;

// 주인마다 상황에 맞는 말을 고르고, 다 쓸 때까지 같은 말을 되풀이하지 않는다.
public class OwnerLines
{
    // 구역을 여는 순서다. {0}에는 그 구역의 상납금이 들어간다. 값 뒤에는 읽는 법이 갈리는 조사를 붙이지 않는다.
    private static readonly Dictionary<OwnerMood, string[]>[] s_linesByOwner =
    {
        // 파리. 겁이 많아 존댓말로 빌고, 먹을 것 생각뿐이다.
        new()
        {
            [OwnerMood.Idle] = new[]
            {
                "저.. 식탁보는 제 거거든요.", "추워서 손 비비는 거예요.", "파리채만 없으면 살 만한데.",
                "저도 무서운 벌레예요. 진짜로요.", "어디서 잼 냄새 안 나요?", "부스러기 하나만 주면 안 돼요?"
            },
            [OwnerMood.Invite] = new[]
            {
                "저기요, 저 좀 눌러 봐요.", "{0} 주면 비킬게요. 저 눌러요.",
                "싸울 거 아니면 {0} 주세요.", "할 말 있으면 저 콕 눌러요."
            },
            [OwnerMood.Nibbled] = new[]
            {
                "방금 깨물었죠? 다 봤어요!", "그거 제가 먼저 앉은 건데..", "부스러기는 남겨 줘요.", "침은 제가 먼저 발랐거든요?"
            },
            [OwnerMood.Lifted] = new[]
            {
                "아.. 안돼!", "통째로요? 그건 반칙이죠!", "안돼! 제 저녁이에요!", "내려놔요! 맛도 못 봤는데!"
            },
            [OwnerMood.MoneyReady] = new[]
            {
                "{0} 모았네요? 저 눌러요.", "그 돈이면 저 비킬게요.", "마음 바뀌기 전에 주세요.", "우와, 그 돈 저 주는 거죠?"
            },
            [OwnerMood.AttackReady] = new[]
            {
                "이 칼.. 왜 제 앞에 꽂아요?", "저 싸움은 진짜 못해요..", "칼은 빵 썰 때만 써요, 네?", "떠는 거 아니에요. 추워서요!"
            },
            [OwnerMood.Won] = new[]
            {
                "제가 이겼어요? 진짜로요?", "봤죠? 저도 한다면 해요.", "눈 괜찮아요? 얼음 대요.", "휴, 죽는 줄 알았네."
            },
            [OwnerMood.Lost] = new[]
            {
                "아야! 날개는 때리지 마요!", "갈게요, 간다고요!", "식탁보 가져요. 다 가져요!", "엄마한테 이를 거예요!"
            },
            [OwnerMood.Leaving] = new[]
            {
                "고마워요. 이제 밥 먹겠다.", "식탁보 깨끗이 써요.", "다른 식탁 알아볼게요.", "우와, 진짜 주네.."
            },
            [OwnerMood.Pointed] = new[]
            {
                "저 때리려는 거 아니죠?", "가까이 오지 마요. 간지러워요."
            },
            [OwnerMood.Pressed] = new[]
            {
                "네! 저 부르셨어요?", "천천히 골라요. 때리는 쪽 말고요."
            },
            [OwnerMood.Pestered] = new[]
            {
                "그만 눌러요! 배 터져요!", "저 초인종 아니거든요?"
            },
            [OwnerMood.Hired] = new[]
            {
                "달도 잼 맛이에요? 저 할래요!", "저 써 주는 거예요? 진짜로요?"
            }
        },
        // 사마귀. 정원을 아끼는 까칠한 정원사다. 짧은 반말로 겁을 준다.
        new()
        {
            [OwnerMood.Idle] = new[]
            {
                "내 정원이야. 풀 밟지 마.", "앞발 모은 거, 기도 아니다.", "수박은 두드려 보면 알아.",
                "가지 치는 중이야. 말 걸지 마.", "아침 이슬 맛을 네가 알아?", "잡초랑 개미는 뽑아야지."
            },
            [OwnerMood.Invite] = new[]
            {
                "볼일 있으면 날 눌러.", "{0} 내든가, 덤비든가. 날 눌러.", "{0}. 깎아 줄 생각 없어.", "정원 탐나? 날 누르고 말해."
            },
            [OwnerMood.Nibbled] = new[]
            {
                "야금야금, 거슬리네.", "흘리지 마. 잡초 나.", "갉는 소리 여기까지 들려.", "그 이빨, 꽃에는 대지 마."
            },
            [OwnerMood.Lifted] = new[]
            {
                "안돼! 뿌리째 뽑아 가네!", "야! 그걸 통째로 들어?", "그 손 놔. 벤다?", "안돼! 꽃밭으로 지나가지 마!"
            },
            [OwnerMood.MoneyReady] = new[]
            {
                "{0} 모았네. 날 눌러.", "돈 들고 서 있지 말고 와.", "빨리 내. 물 줄 시간이야.", "그 돈이면 정원 넘긴다."
            },
            [OwnerMood.AttackReady] = new[]
            {
                "칼? 내 낫이 더 길어.", "누가 꽃밭에 칼을 심으래?", "안 떨었어. 바람 분 거야.", "그 칼, 가지치기용이지?"
            },
            [OwnerMood.Won] = new[]
            {
                "잡초 정리 끝.", "벨 것도 없네.", "꽃 밟은 놈 누구야?", "다음엔 더듬이 자른다."
            },
            [OwnerMood.Lost] = new[]
            {
                "내 낫이.. 부러졌어?", "떼로 덤비는 게 어딨어!", "두고 봐. 봄에 온다.", "수박 물은 꼭 줘라!"
            },
            [OwnerMood.Leaving] = new[]
            {
                "물은 아침저녁으로 줘.", "돈은 맞네. 정원 가져.", "꽃 꺾으면 돌아온다.", "어차피 이사하려 했어."
            },
            [OwnerMood.Pointed] = new[]
            {
                "뭘 봐. 풀 처음 봐?", "손대면 베인다."
            },
            [OwnerMood.Pressed] = new[]
            {
                "빨리 정해. 가지 치다 왔어.", "돈이야, 싸움이야? 하나만 해."
            },
            [OwnerMood.Pestered] = new[]
            {
                "한 번만 더 누르면 자른다.", "손가락이 몇 개나 남았어?"
            },
            [OwnerMood.Hired] = new[]
            {
                "달도 가지치기하면 되지?", "벨 거나 줘. 나머진 너희가 해."
            }
        },
        // 바퀴벌레. 뒷골목에서 살아남은 능글맞은 장사꾼이다. 누구나 형씨라고 부른다.
        new()
        {
            [OwnerMood.Idle] = new[]
            {
                "형씨, 밤길 조심해.", "약 뿌려 봐. 난 안 죽어.", "여기 주차비는 내가 걷어.",
                "하나 보이면 백은 있는 거야.", "하수구가 얼마나 아늑한데.", "불만 안 켜면 내 세상이지."
            },
            [OwnerMood.Invite] = new[]
            {
                "형씨, 거래할 거면 날 눌러.", "{0} 내면 길 터 줄게. 날 눌러.", "이 골목은 {0}부터야, 형씨.", "서 있지 말고 날 눌러, 형씨."
            },
            [OwnerMood.Nibbled] = new[]
            {
                "조금씩 빼 가면 모를 줄 알아?", "나도 좀 떼 줘. 입막음으로.", "배탈 나도 난 몰라, 형씨.", "이 동네 물건은 다 내 거야."
            },
            [OwnerMood.Lifted] = new[]
            {
                "안돼! 그거 아직 안 팔았어!", "통째로? 간도 크네!", "도둑이야! 아, 나도 도둑이지.", "형씨, 그건 두고 가야지!"
            },
            [OwnerMood.MoneyReady] = new[]
            {
                "{0} 있지? 다 보여, 형씨.", "지갑 두둑하네. 날 눌러.", "현금이지? 영수증은 없어.", "돈 냄새는 내가 기가 막혀."
            },
            [OwnerMood.AttackReady] = new[]
            {
                "형씨, 칼은 넣고 얘기하자.", "왜 이래, 우리 사이에.", "애들 많이도 데려왔네..", "칼 꽂는 것도 요금 받는데.."
            },
            [OwnerMood.Won] = new[]
            {
                "바퀴 목숨 질긴 거 몰랐어?", "이 골목은 아직 내 거야.", "치료비는 형씨가 내.", "집에 가서 불 끄고 자."
            },
            [OwnerMood.Lost] = new[]
            {
                "항복! 불 좀 꺼!", "난 하수구로 간다!", "졌다. 그래도 안 죽었지?", "아이고, 더듬이야!"
            },
            [OwnerMood.Leaving] = new[]
            {
                "거래 깔끔하네, 형씨.", "우리 본 적 없는 거다?", "이 골목, 비 오면 물 차.", "난 하수구로 돌아갈게."
            },
            [OwnerMood.Pointed] = new[]
            {
                "불 켜지 마, 형씨.", "쳐다보는 것도 요금 받아."
            },
            [OwnerMood.Pressed] = new[]
            {
                "좋아, 형씨. 조용히 얘기하자고.", "흥정은 짧게. 불 켜지기 전에."
            },
            [OwnerMood.Pestered] = new[]
            {
                "누를 때마다 한 마리씩 는다?", "형씨, 나 단단해. 소용없어."
            },
            [OwnerMood.Hired] = new[]
            {
                "형씨 밑에서 일하는 날도 오네.", "떨어진 돈은 내가 줍지, 보스."
            }
        },
        // 사슴벌레. 달을 지키는 늙은 두목이다. 낮고 느린 해라체로 말한다.
        new()
        {
            [OwnerMood.Idle] = new[]
            {
                "저 달은 내가 지킨다.", "젊을 땐 통나무도 들었지.", "조용히 해라. 달 떴다.",
                "이 뿔에 몇이나 걸렸더라.", "밤공기가 차구나.", "여기까지 온 개미는 드물다."
            },
            [OwnerMood.Invite] = new[]
            {
                "용건이 있으면 날 눌러라.", "언덕을 원하나? {0} 내라.", "돈이냐 뿔이냐. 날 눌러라.", "{0} 가져와서 날 눌러라."
            },
            [OwnerMood.Nibbled] = new[]
            {
                "쪼잔하게 깨물어 대는구나.", "턱 힘이 그것뿐이냐?", "갉작갉작, 잠을 못 자겠군.", "많이 먹어 둬라. 곧 혼난다."
            },
            [OwnerMood.Lifted] = new[]
            {
                "안돼! 내 보물이!", "감히 통째로 들어?", "내려놔라! 뿔 맛 볼 테냐!", "이놈들, 힘 좀 쓰는구나!"
            },
            [OwnerMood.MoneyReady] = new[]
            {
                "{0} 채웠구나. 날 눌러라.", "돈은 됐다. 아니, 다오.", "제법 모았구나. 이리 와라.", "언덕값은 되겠구나."
            },
            [OwnerMood.AttackReady] = new[]
            {
                "내 앞에 칼을 꽂아?", "떨리는군. 늙어서 그렇다.", "칼은 하나, 뿔은 두 개다.", "덤벼라. 달이 보고 있다."
            },
            [OwnerMood.Won] = new[]
            {
                "백 년은 이르다.", "뿔에 흠집도 안 났다.", "더 커서 와라.", "달은 아직 내 것이다."
            },
            [OwnerMood.Lost] = new[]
            {
                "내 뿔이.. 꺾이다니.", "나도 늙었구나.", "달을.. 부탁한다.", "훌륭하다. 언덕을 가져라."
            },
            [OwnerMood.Leaving] = new[]
            {
                "언덕은 이제 네 것이다.", "이 돈이면 노후는 됐다.", "달 앞에서는 떠들지 마라.", "달은 건드리지 마라. 알겠나?"
            },
            [OwnerMood.Pointed] = new[]
            {
                "눈싸움이라도 하자는 거냐?", "뿔은 만지지 마라. 닦아 놨다."
            },
            [OwnerMood.Pressed] = new[]
            {
                "그래, 어느 쪽이냐.", "서두르지 마라. 달은 안 도망간다."
            },
            [OwnerMood.Pestered] = new[]
            {
                "간지럽구나. 더 세게 눌러라.", "손자 녀석도 이러진 않는다."
            },
            [OwnerMood.Hired] = new[]
            {
                "좋다. 이 뿔로 달을 들어 주마.", "지키던 달을 내 손으로 드는구나."
            }
        }
    };

    private readonly Dictionary<(int, OwnerMood), List<string>> _unsaidLines = new();
    private List<string> _lastLines; // 방금 고른 말이 있던 묶음이다
    private string _last;

    public string Next(int ownerIndex, OwnerMood mood, string toll)
    {
        if (!_unsaidLines.TryGetValue((ownerIndex, mood), out List<string> lines))
        {
            lines = new List<string>();
            _unsaidLines.Add((ownerIndex, mood), lines);
        }

        if (lines.Count == 0)
        {
            lines.AddRange(s_linesByOwner[ownerIndex][mood]);
            lines.Remove(_last);
        }

        int index = Random.Range(0, lines.Count);
        _last = lines[index];
        lines.RemoveAt(index);
        _lastLines = lines;

        return string.Format(_last, toll);
    }

    // 띄우지 못한 말은 하지 않은 것으로 돌려놓는다.
    public void PutBackLast() => _lastLines.Add(_last);
}
