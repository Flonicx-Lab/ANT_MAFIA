# 웹 용량 줄이기 확정 스펙

정의서는 2026-12-22 대리인의 안내다. 사령관의 따로 적은 답과 의견은 없다. 규칙과 값은 바꾸지 않는다.

## 목적과 기준

- 목적: 처음 여는 사람이 덜 기다리고, 다시 빌드하기 쉽게 한다.
- 기준 A: 화면에 보이는 크기, 자리, 축이 그대로다.
- 기준 B: 얼룩, 띠, 번진 가장자리가 없다.
- 기준 C: 땅 그림(`Territory_Ground`)은 건드리지 않는다. 2026-12-24에 사령관이 예외를 허락했다. 아래 「땅 그림 압축」을 따른다.

## 실험으로 확인한 것

- 밉맵이 켜진 그림은 가로세로가 2의 거듭제곱일 때만 압축된다. 4의 배수인 700x400도 압축되지 않았다.
- 밉맵이 꺼진 그림은 가로세로가 4의 배수면 압축된다.
- 스프라이트는 `npotScale`을 켜도, 형식을 직접 지정해도 결과가 같다.
- 최대 크기를 줄이면 Unity가 PPU, 축, 자른 칸을 같은 비율로 줄여 월드 크기가 유지된다.

## 결정

| 결정 | 근거 | 보이면 틀린 것 |
| --- | --- | --- |
| 최대 크기는 1920x1080에서 가장 크게 보일 때보다 큰 2의 거듭제곱이다 | 화면 픽셀보다 촘촘한 원화는 보이지 않는다 | 고치기 전보다 흐리다 |
| 밉맵이 있으면 2의 거듭제곱, 없으면 4의 배수로 줄어드는 그림만 압축한다 | 여백을 더하지 않아도 된다. 나머지는 줄인 것만으로 작다 | 윤곽선에 네모 얼룩이 있다 |
| 원본 그림에 투명 여백을 더하지 않는다 | 셰이더가 그림 좌표 0~1을 그림 끝으로 읽어 물린 자국과 빛이 어긋난다 | 빛이 그림에서 떨어진다 |
| 가림막으로만 쓰는 `Floor_TableCorner`는 32로 줄인다 | 불투명한 네모 모양만 쓴다 | 땅이 단면 아래로 비친다 |
| 거의 1대1로 보이는 `Underground`, `Front_*`, UI_R5는 그대로 둔다 | 줄이면 흐려진다 | - |

## 결과

| 잰 것 | 전 | 후 |
| --- | --- | --- |
| 빌드에 들어가는 그림의 메모리 | 377.8MB | 105.6MB |
| 그중 땅 그림을 뺀 나머지 | 316.2MB | 44.0MB |
| 빌드에 들어가는 글꼴 그림 | 14.2MB | 5.1MB |

- 에디터에서 잰 값이다. 웹 빌드의 실제 용량은 빌드해야 안다. 고치기 전 웹 빌드의 압축된 데이터는 123.6MB였다.
- 줄인 그림의 월드 크기 차이는 가장 큰 것이 0.8%(꿀단지개미 다리)이고, 대부분 0.2% 아래다.
- 남은 그림의 58%가 땅 그림 한 장이다. 기준 C에 따라 그대로 둔다.

## 땅 그림 압축 (2026-12-24)

- 원화의 오른쪽과 위쪽에 가장자리 색을 이어 붙여 8192x4096으로 만들고, 스프라이트는 원래 5664x2852 칸만 쓴다. 밉맵을 지키며 압축된다.
- 기본 재질만 쓰는 그림이라 여백을 더해도 어긋나는 셰이더가 없다. 다른 그림에는 이 방법을 쓰지 않는다.
- 스프라이트의 fileID를 21300000으로 지켜 장면의 연결을 고치지 않았다.
- 보이면 틀린 것: 땅의 크기나 자리가 다르다. 땅 가장자리에 줄이 보인다. 첫 구역이 흐리다.

## 빌드에서 뺀 글꼴

- `NotoSansKR_SDF`: 닉네임 입력칸의 쓰이지 않는 설정이 끌고 왔다. 그 칸이 실제로 쓰는 글꼴로 바꿨다.
- `LiberationSans SDF`와 딸린 재질: `Resources` 안에 있어 늘 들어갔다. `Assets/TextMesh Pro/Fonts & Materials`로 옮겼다.

## 지울 만한 것

빌드에 들어가지 않으므로 웹 용량과는 관계없다. 지우지 않았다.

- `Assets/07_Fonts/NotoSansKR` 폴더: 쓰는 곳이 없다.
- `Art/Environment`: Cloth, Decor_Leaves, Garden_Edge, Hole_Manhole, Plate, Shade_Edge, Space, Stage01_Integrated, Street
- `Art/Ants/Gear_Strap`, `Art/Market`: Crest_Ant, Market_Dock
- `Art/UI_R5/Icons`: Icon_Contract, Icon_Pheromone, Icon_Recruit, Icon_Strength
- `Art/Cards/Effect_CoinClink`
- `Temp`: T_Ring, T_Square, T_Triangle

## 새 그림을 넣을 때

- 최대 크기는 1920x1080에서 가장 크게 보일 때보다 큰 2의 거듭제곱으로 둔다.
- 밉맵이 없는 그림은 줄인 가로세로가 모두 4의 배수가 되는 최대 크기를 고른다. 카드와 카드 효과가 그렇게 압축된다.
- 상점의 개미 아이콘 둘은 192다. 128은 밉맵 단계가 어긋나 흐려졌다.

## 그림별 측정

첫 단계 확대, 1920x1080 기준이다. 화면에 나오지 않은 그림은 씬과 프리팹의 크기로 계산했다.

| 그림 | 원본 | 가장 크게 보일 때 가로(px) | 지금 | 형식 | 메모리(KB) |
| --- | --- | --- | --- | --- | --- |
| Territory_Ground | 5664x2852 | 4800 | 8192x4096(그림은 5664x2852) | DXT1 | 21845 |
| Underground | 1774x887 | 1416 | 1774x887 | RGB24 | 6143 |
| Floor_Wood | 1254x1254 | 1920 | 1254x1254 | RGB24 | 4607 |
| Front_Road | 1584x222 | 1378 | 1584x222 | RGBA32 | 1830 |
| Front_Grass | 1584x218 | 1378 | 1584x218 | RGBA32 | 1797 |
| Table_Front | 1628x199 | 1416 | 1628x199 | RGBA32 | 1684 |
| Target_Sugar | 1312x1199 | 197 | 512x468 | RGBA32 | 1248 |
| Front_Night | 940x234 | 818 | 940x234 | RGBA32 | 1145 |
| Card_Legendary | 416x604 | 450 | 416x604 | RGBA32 | 982 |
| Card_Rare | 413x604 | 450 | 413x604 | RGBA32 | 974 |
| Card_Common | 411x604 | 450 | 411x604 | RGBA32 | 970 |
| Market_Station | 1536x1024 | 447 | 512x341 | RGBA32 | 908 |
| Market_StationFront | 1536x1024 | 447 | 512x341 | RGBA32 | 908 |
| Market_Crate | 1536x1024 | 464 | 512x341 | RGBA32 | 908 |
| Logo_AntMafia | 878x746 | 353 | 512x435 | RGBA32 | 870 |
| Slide | 1024x498 | 346 | 512x249 | RGBA32 | 663 |
| Command_Ticket | 607x251 | 182 | 607x251 | RGBA32 | 595 |
| Command_Ticket_Disabled | 607x251 | 182 | 607x251 | RGBA32 | 595 |
| Front_RoadMask | 1584x64 | 재지 않음 | 1584x64 | RGBA32 | 528 |
| Paper_Memo | 494x260 | 148 | 494x260 | RGBA32 | 502 |
| Hole_WoodInside | 1049x374 | 426 | 512x183 | RGBA32 | 487 |
| Hole_Wood | 2098x749 | 426 | 512x183 | RGBA32 | 487 |
| Target_Donut | 1254x1254 | 185 | 512x512 | DXT5 | 341 |
| Target_Melon_Inner | 1254x1254 | 160 | 512x512 | DXT5 | 341 |
| Target_Melon | 1254x1254 | 160 | 512x512 | DXT5 | 341 |
| Target_Donut_Inner | 1254x1254 | 185 | 512x512 | DXT5 | 341 |
| Target_Moon | 1254x1254 | 234 | 512x512 | DXT5 | 341 |
| Target_Moon_Inner | 1254x1254 | 234 | 512x512 | DXT5 | 341 |
| Hideout_Rack | 432x400 | 154 | 256x237 | RGBA32 | 316 |
| Dust_Thump | 368x163 | 281 | 368x163 | RGBA32 | 312 |
| Hideout_Shelf | 468x416 | 138 | 256x228 | RGBA32 | 304 |
| Passage_Shaft | 606x680 | 205 | 228x256 | RGBA32 | 304 |
| Crew_ErrandBody | 456x404 | 162 | 256x227 | RGBA32 | 302 |
| Crew_ErrandHead | 456x404 | 162 | 256x227 | RGBA32 | 302 |
| Hideout_Safe | 492x412 | 140 | 256x214 | RGBA32 | 285 |
| Money_Bundle | 308x245 | 113 | 256x204 | RGBA32 | 272 |
| Crew_Boss | 548x432 | 177 | 256x202 | RGBA32 | 269 |
| Hideout_DeskPhone | 500x392 | 179 | 256x201 | RGBA32 | 268 |
| Hideout_Desk | 500x392 | 168 | 256x201 | RGBA32 | 268 |
| Honey_Road | 1024x46 | 재지 않음 | 1024x46 | RGBA32 | 244 |
| Card_Jaws | 580x566 | 338 | 496x484 | DXT5 | 234 |
| Card_EndlessMarch | 629x661 | 314 | 472x496 | DXT5 | 229 |
| Ant_Merchant | 1536x1024 | 230 | 256x171 | RGBA32 | 227 |
| Card_Broom | 589x594 | 327 | 472x476 | DXT5 | 219 |
| Icon_Hand | 215x256 | 81 | 215x256 | RGBA32 | 215 |
| Card_AllOut | 1028x887 | 345 | 496x428 | DXT5 | 207 |
| Card_Whistle | 849x812 | 345 | 460x440 | DXT5 | 198 |
| Evolution_Wind | 700x400 | 87 | 256x146 | RGBA32 | 194 |
| Card_Premium | 906x843 | 345 | 460x428 | DXT5 | 192 |
| Gear_Bag | 192x191 | 30 | 192x191 | RGBA32 | 191 |
| Card_AntRain | 646x664 | 321 | 432x444 | DXT5 | 187 |
| Market_Receiver | 1774x887 | 268 | 512x256 | DXT5 | 171 |
| Target_Car_Inner | 1774x887 | 290 | 512x256 | DXT5 | 171 |
| Target_Car_Whole | 1774x887 | 170 | 512x256 | DXT5 | 171 |
| Target_Car | 1774x887 | 290 | 512x256 | DXT5 | 171 |
| Card_Shovel | 548x586 | 309 | 404x432 | DXT5 | 170 |
| Card_MoneyWhirl | 622x616 | 333 | 416x412 | DXT5 | 167 |
| Card_Overtime | 574x603 | 314 | 396x416 | DXT5 | 161 |
| Card_Raid | 487x674 | 238 | 344x476 | DXT5 | 160 |
| Card_TunnelNet | 696x563 | 345 | 440x356 | DXT5 | 153 |
| Card_Slingshot | 527x595 | 292 | 372x420 | DXT5 | 153 |
| Card_GoldPiece | 550x533 | 341 | 388x376 | DXT5 | 142 |
| Card_Charge | 748x539 | 345 | 444x320 | DXT5 | 139 |
| Card_BigPalm | 565x565 | 330 | 376x376 | DXT5 | 138 |
| Card_GoldCannon | 685x596 | 345 | 400x348 | DXT5 | 136 |
| Card_ChainHeist | 680x518 | 345 | 420x320 | DXT5 | 131 |
| Ant_Soldier | 1536x1024 | 78 | 192x128 | RGBA32 | 128 |
| Ant_Worker | 1536x1024 | 78 | 192x128 | RGBA32 | 128 |
| Card_Tunnel | 713x482 | 345 | 432x292 | DXT5 | 123 |
| Gear_Teeth | 160x145 | 16 | 160x145 | RGBA32 | 121 |
| Coin_Face | 152x150 | 39 | 152x150 | RGBA32 | 119 |
| Card_Might | 441x588 | 248 | 288x384 | DXT5 | 108 |
| Card_Domino | 679x481 | 345 | 384x272 | DXT5 | 102 |
| Mafia_Pin | 153x160 | 16 | 153x160 | RGBA32 | 96 |
| Effect_ShockRing | 792x371 | 324 | 444x208 | DXT5 | 90 |
| Coin_Flat | 158x106 | 39 | 158x106 | RGBA32 | 87 |
| Cargo_Stage2to5_Atlas | 1254x1254 | 94 | 256x256 | DXT5 | 85 |
| Cargo_Sugar_Gold | 256x256 | 74 | 256x256 | DXT5 | 85 |
| Cargo_Donut_Gold | 256x256 | 47 | 256x256 | DXT5 | 85 |
| Cargo_Car_Gold | 256x256 | 재지 않음 | 256x256 | DXT5 | 85 |
| Cargo_Melon_Gold | 256x256 | 재지 않음 | 256x256 | DXT5 | 85 |
| Shop_LeatherBag | 256x254 | 47 | 128x127 | RGBA32 | 84 |
| Shop_HoneyRoad | 251x256 | 78 | 126x128 | RGBA32 | 84 |
| Collector_Part_HeadClosed | 587x597 | 31 | 126x128 | RGBA32 | 84 |
| Ant_Part_HeadClosed | 587x596 | 49 | 126x128 | RGBA32 | 84 |
| HoneyPot_Part_HeadClosed | 587x600 | 31 | 125x128 | RGBA32 | 83 |
| Shop_SecondHole | 256x243 | 78 | 128x122 | RGBA32 | 81 |
| Winged_Part_LegBent | 334x350 | 17 | 122x128 | RGBA32 | 81 |
| HoneyPot_Part_LegBent | 369x388 | 32 | 122x128 | RGBA32 | 81 |
| Soldier_Part_HeadClosed | 589x624 | 45 | 121x128 | RGBA32 | 80 |
| Ant_Part_LegBent | 392x416 | 58 | 121x128 | RGBA32 | 80 |
| Collector_Part_LegBent | 390x414 | 30 | 121x128 | RGBA32 | 80 |
| Shop_Mouth | 239x256 | 78 | 120x128 | RGBA32 | 80 |
| Soldier_Part_LegBent | 395x422 | 35 | 120x128 | RGBA32 | 80 |
| Winged_Part_HeadOpen | 592x639 | 22 | 119x128 | RGBA32 | 79 |
| Gear_Shoe | 128x118 | 12 | 128x118 | RGBA32 | 79 |
| Collector_Part_HeadOpen | 588x638 | 31 | 118x128 | RGBA32 | 79 |
| Ant_Part_HeadOpen | 587x637 | 49 | 118x128 | RGBA32 | 79 |
| Shop_WheelShoes | 256x236 | 47 | 128x118 | RGBA32 | 79 |
| Shop_Bargain | 256x235 | 78 | 128x118 | RGBA32 | 79 |
| HoneyPot_Part_HeadOpen | 588x641 | 31 | 117x128 | RGBA32 | 78 |
| Shop_Crit | 234x256 | 78 | 117x128 | RGBA32 | 78 |
| HoneyPot_Part_AbdomenFull | 542x491 | 28 | 128x116 | RGBA32 | 77 |
| Soldier_Part_HeadOpen | 589x677 | 45 | 111x128 | RGBA32 | 74 |
| Shop_SteelTeeth | 256x222 | 47 | 128x111 | RGBA32 | 74 |
| Car_Wheel | 922x1080 | 33 | 109x128 | RGBA32 | 72 |
| Flag_Mark | 228x270 | 86 | 108x128 | RGBA32 | 72 |
| Shop_Jaw | 215x256 | 78 | 108x128 | RGBA32 | 72 |
| Collector_Part_Bag | 294x369 | 14 | 102x128 | RGBA32 | 68 |
| HoneyPot_Part_Thorax | 408x309 | 19 | 128x97 | RGBA32 | 64 |
| Ant_Part_Thorax | 406x308 | 31 | 128x97 | RGBA32 | 64 |
| Collector_Part_Thorax | 408x309 | 20 | 128x97 | RGBA32 | 64 |
| Winged_Part_Thorax | 336x252 | 14 | 128x96 | RGBA32 | 64 |
| Shop_GoldenOrder | 253x256 | 78 | 127x128 | RGBA32 | 64 |
| Soldier_Part_Thorax | 417x305 | 30 | 128x94 | RGBA32 | 63 |
| Shop_Collector | 256x185 | 78 | 128x93 | RGBA32 | 62 |
| Shop_HoneyPot | 256x183 | 78 | 128x92 | RGBA32 | 61 |
| Shop_Winged | 256x184 | 78 | 128x92 | RGBA32 | 61 |
| HoneyPot_Part_AbdomenSlim | 378x269 | 24 | 128x91 | RGBA32 | 60 |
| Soldier_Part_Abdomen | 562x394 | 25 | 128x90 | RGBA32 | 60 |
| Ant_Part_Abdomen | 560x394 | 43 | 128x90 | RGBA32 | 60 |
| Collector_Part_Abdomen | 561x393 | 27 | 128x90 | RGBA32 | 60 |
| Winged_Part_Abdomen | 462x321 | 19 | 128x89 | RGBA32 | 59 |
| Shop_Walk | 256x177 | 78 | 128x89 | RGBA32 | 59 |
| Shop_BottomDeal | 485x436 | 78 | 128x115 | RGBA32 | 58 |
| Shop_Slide | 256x218 | 78 | 128x109 | RGBA32 | 55 |
| Winged_Part_WingOpen | 522x323 | 21 | 128x79 | RGBA32 | 52 |
| Effect_Crack | 722x380 | 273 | 304x160 | DXT5 | 48 |
| Evolution_Glint | 85x102 | 재지 않음 | 85x102 | RGBA32 | 45 |
| Hole_Soil | 1774x887 | 140 | 256x128 | DXT5 | 43 |
| Effect_Burst | 607x562 | 173 | 216x200 | DXT5 | 42 |
| Winged_Part_WingFolded | 546x244 | 22 | 128x57 | RGBA32 | 38 |
| Shadow_Wide | 256x128 | 120 | 256x128 | DXT5 | 32 |
| Shadow_Contact | 256x128 | 479 | 256x128 | DXT5 | 32 |
| Winged_Part_LegStraight | 154x432 | 6 | 46x128 | RGBA32 | 31 |
| HoneyPot_Part_LegStraight | 168x473 | 10 | 45x128 | RGBA32 | 30 |
| Collector_Part_LegStraight | 178x506 | 10 | 45x128 | RGBA32 | 30 |
| Ant_Part_LegStraight | 179x514 | 24 | 45x128 | RGBA32 | 30 |
| Soldier_Part_LegStraight | 181x523 | 14 | 44x128 | RGBA32 | 29 |
| Effect_Dust | 734x321 | 216 | 256x112 | DXT5 | 28 |
| Winged_Part_HeadClosed | 592x591 | 22 | 128x128 | DXT5 | 21 |
| Hideout_Glow | 128x128 | 242 | 128x128 | DXT5 | 21 |
| Cargo_Sugar | 1254x1254 | 74 | 128x128 | DXT5 | 21 |
| Hideout_Whistle | 128x128 | 재지 않음 | 128x128 | DXT5 | 21 |
| Crumb_0 | 204x214 | 9 | 61x64 | RGBA32 | 20 |
| Crumb_2 | 206x186 | 9 | 64x58 | RGBA32 | 19 |
| Crumb_3 | 197x172 | 9 | 64x56 | RGBA32 | 19 |
| Crumb_1 | 137x164 | 9 | 53x64 | RGBA32 | 18 |
| Effect_Wind | 691x393 | 86 | 176x100 | DXT5 | 17 |
| Cargo_Moon | 1254x1254 | 34 | 128x128 | DXT5 | 16 |
| Shop_Ledger | 256x232 | 78 | 128x116 | DXT5 | 15 |
| Crumb_4 | 190x190 | 9 | 64x64 | DXT5 | 5 |
| Floor_TableCorner | 2720x1530 | 가림막 | 32x18 | RGB24 | 2 |
