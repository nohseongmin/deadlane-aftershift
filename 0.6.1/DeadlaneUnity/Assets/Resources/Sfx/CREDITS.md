# DEADLANE AFTERSHIFT 음악과 효과음

이 버전의 다섯 곡은 게임을 위해 작곡하고 스테레오로 편곡했다. FM 전기 피아노, 금속현, 리드, 패드, 베이스와 드럼을 합성해 트래커 방식으로 배치했다. 곡마다 도입, 주제, 브리지와 마지막 반복이 있다.

| 곡 | 사용처 | 빠르기 | 구성 |
| --- | --- | --- | --- |
| 차고의 잔광 | 부팅·타이틀 | 94 BPM | FM 건반과 부드러운 베이스, 24마디 |
| 마른 전파 | 사막 | 112 BPM | 뜯는 금속현, 박자를 밀어치는 베이스, 32마디 |
| 순환 고가 | 도시 | 129 BPM | FM 리드와 엇박 건반, 32마디 |
| 경계선 질주 | 추격 주행 | 151 BPM | 왜곡된 5도 음정, 브레이크비트, 32마디 |
| 새벽의 차단기 | 파쇄왕 출현 | 140 BPM | 반음계 리드, 저음 스탭, 32마디 |

엔진의 열두 RPM 구간, 변속, 타이어, 충돌, 자동포, 부스터, 부팅과 메뉴 알림도 같은 작업에서 합성했다. 음악은 32 kHz 스테레오, 효과음은 32 kHz 모노 PCM 마스터에서 렌더했다. 작곡·합성 원본은 [AudioScore.py](../../../SourceArt/AudioScore.py)에 있다.

## 효과음 재생

43개 모노 효과음은 [SpuBank.py](../../../SourceArt/SpuBank.py)로 11,025·14,700·22,050 Hz에 맞춰 대역 제한한 뒤 SPU ADPCM으로 압축했다. 16바이트마다 필터와 시프트, 반복 플래그, 28개 4비트 표본을 담는다. 엔진 배기 펄스와 타이어 마찰음, 충돌 저역 및 메뉴 타격음을 이 단계에서 조정한다.

게임은 이 뱅크를 로드할 때 부호 있는 잔차와 직전 두 표본으로 복원한다. 효과음 버스는 24개 보이스에서 12비트 분수 피치와 4탭 보간으로 재생한다. 차체 횡속도가 타이어 팬을 정하며, 효과음의 일부만 짧은 스테레오 리버브로 보낸다. 4탭 가우스 커널, 어택·릴리스와 리버브는 근사 구현이다. [PSX-SPX 하드웨어 사양](https://psx-spx.consoledev.net/soundprocessingunitspu/) · [DuckStation SPU 구현](https://github.com/stenzek/duckstation/blob/master/src/core/spu.cpp)

작품 레퍼런스는 1996년 PlayStation판 *Twisted Metal 2*다. Sony가 발행한 매뉴얼은 음악과 효과음의 독립 음량, 방대한 무기와 차종 구성을 설명한다. 그 구분을 참고해 자작 엔진·무기·메뉴음을 음악과 별도로 처리했다. 당시 게임의 샘플 주파수, 보이스 배정과 리버브 계수는 확인하지 못했다. [원본 매뉴얼, 옵션 및 차량 설명](https://www.gamesdatabase.org/Media/SYSTEM/Sony_Playstation/Manual/formated/Twisted_Metal_2_-_1996_-_Sony_Computer_Entertainment.pdf#page=5) · [PlayStation 제품 설명](https://store.playstation.com/en-tw/product/UP9000-PPSA16429_00-SCUS943060000000/)
