# 항구 상점과 사막 길 표지

항구의 정비소·식당·우편점·전기 수리점 네 입면은 게임을 위해 ImageGen으로 제작한 [PortFrontages.png](PortFrontages.png)에서 분할했다. 160×128 UV 텍스처에 간판, 상·하층 창문, 도색 프레임과 출입구를 배치했다. 식당과 전기 수리점에는 전면으로 돌출되는 차양을 덧댔다.

사막의 선인장 표피·사암층·노팔 선인장·목재는 ImageGen으로 제작한 [BasinSurfaces.png](BasinSurfaces.png)에 있다. [BasinSculpt.py](BasinSculpt.py)는 손으로 정한 단면과 분기 좌표로 선인장 세 종, 바위 두 종, 항구 신호기와 차단기의 편집 가능한 OBJ를 만든다. [RoadsidePaint.py](RoadsidePaint.py)는 두 아틀라스를 나누고 목제 점프대, 붉은 이정표, 패브릭 차양과 신호기 표면을 그린다.

폐품 교환기에는 별도 128×128 법랑 아틀라스를 입혔다. 모니터, 판금 측면, 후방 환기구, 양면 너트 표지를 각각 다른 영역에 매핑했다. 모델 재생성은 프로젝트 루트에서 `python SourceArt/BasinSculpt.py`, 텍스처 재생성은 Pillow가 설치된 환경에서 `python SourceArt/RoadsidePaint.py`를 실행한다. 게임 실행에는 Python이 필요하지 않다.
