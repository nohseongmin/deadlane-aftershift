> Historical notes for the local prototype. Open index.html for the silent web build. The original sample library and its sound previews are excluded.

# DEADLANE 사운드 선정 기록

자동으로 재생하는 효과음 45개와 배경음 1곡을 검토했다. 보관함의 10,648개 원본은 사용자가 검색해 미리 들을 수 있다.

## 선택 기준

- **역할** — 파일명과 폴더에서 소리의 대상, 동작, 루프 여부를 확인한다. 엔진은 같은 차량의 RPM별 녹음, 차체 충돌은 금속성 충격, 증강은 장비 장착음으로 연결한다.
- **반응 시간** — 키 입력이나 타격에 붙는 소리는 파형의 앞 공백과 강한 소리가 나오는 위치를 확인한다. 경보와 부스터는 필요한 어택이 앞쪽에 오도록 사용 구간을 고른다.
- **재생 간격** — 단발음은 다음 동작을 가리지 않게 잔향을 조절한다. 속사포는 발사음·저역·탄피 세 층으로 구성하고 세 변형을 순환한다. 연사 간격이 샘플보다 짧아지면 잔향에 페이드아웃을 건다.
- **지속음** — 무한 재생할 엔진, 바람, 마찰음은 루프용 파일로 고른다. 원본 루프를 줄인 풍절음과 타이어음은 끝과 처음을 80 ms 교차 연결했다.
- **믹스** — 운전 중에는 엔진과 타이어가 들리도록 환경음·음악의 레벨을 낮춘다. 감염체 소리는 거리와 좌우 위치를 반영하고, 여러 마리 동시 타격음에는 재생 간격 제한을 둔다.

## 검토 후 바꾼 구간

- 부스터 도입음은 원본에서 주요 어택이 약 0.30초에 시작한다. 0.27초부터 0.64초를 사용해 Shift에 빠르게 반응하도록 했다.
- 5.74초짜리 사이렌의 최대 에너지 구간은 약 2.65초다. 원본 1.25~3.40초를 사용해 접근하는 소리와 정점을 모두 살렸다.
- 차체 충돌음은 콘크리트 단독 충격에서 금속 차체의 덜컹거림으로 교체했다. 2.19초 원본에서 처음 0.58초를 쓰고 끝을 감쇠시켰다.
- 속사포 도입 녹음은 1.42~1.46초, 저역 녹음은 0.46~0.49초, 탄피 녹음은 0.68~1.12초다. 한 발의 출력은 0.48초다. 속사포 Lv.10의 재생 창은 약 0.16초다.
- 감염체 신음은 각 원본의 강한 구간을 포함하는 1.50초를 골랐다. 레벨업음은 초기 여백 0.09초를 덜고 끝음까지 사용한다.

## 차량과 환경

| 사용처 | 원본 파일명 | 원본 길이 | 게임 적용 |
| --- | --- | --- | --- |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_600_RPM_idle_loop_mono.wav` | 3.07초 | 3.07초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_1000_RPM_loop_mono.wav` | 2.65초 | 2.65초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_1500_RPM_loop_mono.wav` | 3.38초 | 3.38초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_2000_RPM_loop_mono.wav` | 3.48초 | 3.48초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_2500_RPM_loop_mono.wav` | 3.13초 | 3.13초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_3000_RPM_loop_mono.wav` | 3.52초 | 3.52초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_3500_RPM_loop_mono.wav` | 2.83초 | 2.83초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_4000_RPM_loop_mono.wav` | 1.47초 | 1.47초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_4500_RPM_loop_mono.wav` | 2.36초 | 2.36초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_5000_RPM_loop_mono.wav` | 3.31초 | 3.31초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_5500_RPM_loop_mono.wav` | 2.96초 | 2.96초 |
| RPM 구간 교차 재생 · 루프 | `CAR_ENGINE_i6_3L_6000_RPM_loop_mono.wav` | 0.86초 | 0.86초 |
| 도시 배경 · 루프 | `AMBIENCE_City_Street_Calm_Day_Short_loop_stereo.wav` | 6.16초 | 6.16초 |
| 고속 풍절음 · 루프 | `WIND_Storm_Blowing_02_loop_mono.wav` | 6.52초 | 4.92초 |
| 횡미끄러짐 · 루프 | `CAR_Tire_Skid_04_loop_mono.wav` | 4.81초 | 2.92초 |
| 부스터 분사 · 루프 | `THRUSTER_Burning_Air_loop_mono.wav` | 1.84초 | 1.84초 |
| 시동 1회 | `CAR_Start_Engine_By_Engine_mono.wav` | 1.98초 | 1.98초 |
| 부스터 시작 | `WHOOSH_SciFi_ZoomBy_01_mono.wav` | 1.29초 | 0.64초 (0.27초부터) |
| 부스터 해제 | `WHOOSH_Air_Fast_Subtle_RR1_mono.wav` | 0.19초 | 0.19초 |
| 차체 피격·충돌 | `IMPACT_Metal_Large_Deep_Metallic_Bang_Rattle_stereo.wav` | 2.19초 | 0.58초 |
| 차단선 파괴 | `DESTRUCTION_Tin_Debris_01_mono.wav` | 0.85초 | 0.85초 |
| 차단선 접근 | `POLICE_AMBULANCE_FIRETRUCK_Siren_Passby_02_stereo.wav` | 5.74초 | 2.15초 (1.25초부터) |

## 전투와 감염체

| 사용처 | 원본 파일명 | 원본 길이 | 게임 적용 |
| --- | --- | --- | --- |
| 차량 속사포 | `FIREARM_Assault_Rifle_Model_03_Fire_Single_RR1_mono.wav`<br>`FIREARM_RTS_Machine_Gun_Model_05_Fire_Single_RR1_mono.wav`<br>`CASING_7-62_mm_Hard_Surface_RR1_mono.wav` | 1.42초<br>0.46초<br>1.12초 | 0.48초 합성 |
| 차량 속사포 | `FIREARM_Assault_Rifle_Model_03_Fire_Single_RR2_mono.wav`<br>`FIREARM_RTS_Machine_Gun_Model_05_Fire_Single_RR2_mono.wav`<br>`CASING_7-62_mm_Hard_Surface_RR2_mono.wav` | 1.44초<br>0.47초<br>1.06초 | 0.48초 합성 |
| 차량 속사포 | `FIREARM_Assault_Rifle_Model_03_Fire_Single_RR3_mono.wav`<br>`FIREARM_RTS_Machine_Gun_Model_05_Fire_Single_RR3_mono.wav`<br>`CASING_7-62_mm_Hard_Surface_RR3_mono.wav` | 1.46초<br>0.49초<br>0.68초 | 0.48초 합성 |
| 충격파 발사 | `PLASMA_CANNON_Short_Dry_mono.wav` | 0.28초 | 0.28초 |
| 전격 | `ELECTRICITY_Spark_01_mono.wav` | 0.12초 | 0.12초 |
| 전격 | `ELECTRICITY_Spark_02_mono.wav` | 0.24초 | 0.24초 |
| 전격 | `ELECTRICITY_Spark_03_mono.wav` | 0.12초 | 0.12초 |
| 충돌 타격 | `SPLAT_Generic_01_mono.wav` | 0.73초 | 0.70초 |
| 충돌 타격 | `SPLAT_Generic_02_mono.wav` | 0.45초 | 0.45초 |
| 충돌 타격 | `SPLAT_Generic_03_mono.wav` | 0.71초 | 0.70초 |
| 주변 감염체 | `ZOMBIE_Moan_01_mono.wav` | 4.27초 | 1.50초 (0.40초부터) |
| 주변 감염체 | `ZOMBIE_Moan_02_mono.wav` | 4.51초 | 1.50초 (1.12초부터) |
| 주변 감염체 | `ZOMBIE_Moan_03_mono.wav` | 3.58초 | 1.50초 (0.90초부터) |
| 주변 철갑종 | `ZOMBIE_Male_01_mono.wav` | 1.05초 | 1.05초 |
| 주변 철갑종 | `ZOMBIE_Male_02_mono.wav` | 0.50초 | 0.50초 |
| 주변 철갑종 | `ZOMBIE_Male_03_mono.wav` | 1.06초 | 1.06초 |

## 인터페이스와 음악

| 사용처 | 원본 파일명 | 원본 길이 | 게임 적용 |
| --- | --- | --- | --- |
| 부품 수집 | `item_pick_up_02.wav` | 0.45초 | 0.35초 |
| 부품 수집 | `item_pick_up_03.wav` | 0.46초 | 0.35초 |
| 일시 정지 | `button_click_01.wav` | 0.28초 | 0.28초 |
| 레벨업 | `level_up_02.wav` | 1.46초 | 1.37초 (0.09초부터) |
| 증강 장착 | `upgrade_applied_07.wav` | 1.72초 | 0.80초 |
| 완주 | `mission_success_01.wav` | 2.08초 | 2.08초 |
| 패배 | `action_failed_01.wav` | 0.52초 | 0.52초 |
| 주행 음악 | `083 레이싱 - 네온 고속도로.mp3` | 119.59초 | 119.59초 |

