# 해담호 (Unity 6000.6.7f1)

바다 낚시 게임. 첫 시험판은 1낚시터 바다에서 배를 몰고, 낚고, 돌아오는 부분입니다.

- `Assets/Scripts/Sim`: 게임 규칙. Unity를 쓰지 않는 C#이라 따로 시험할 수 있습니다.
- `Assets/Scripts`: 화면과 조작
- `Assets/Resources/Shaders`: 바다, 하늘, 모델 셰이더
- `Assets/Editor`: 처음 열 때 한 번 하는 설정과 APK 만들기 메뉴
- `Assets/Art`: 비공개 `assets` 저장소 연결

처음 열면 설정과 장면을 자동으로 만들고, 재생 버튼을 누르면 시작합니다.
PC에서는 화살표 키로 방향을 잡고 스페이스로 전진, 던지기, 당기기를 합니다.
안드로이드 앱은 메뉴 `해담호 > 안드로이드 시험용 APK 만들기`로 만듭니다.

글꼴: 나눔고딕 (SIL Open Font License, `Assets/Resources/Fonts/NanumGothic-OFL.txt`)
