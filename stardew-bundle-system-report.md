# Stardew Bundle System Report

작성일: 2026-04-30

## 조사 목적

스타듀밸리 원본 게임이 `번들 퀘스트/납품 UI`를 어떤 식으로 구성하는지 확인하고,  
`StardewTourism` 모드의 관광 인프라 번들 UI를 바닐라 방식에 더 가깝게 설계할 수 있는지 판단하기 위해 조사했다.

## 확인한 원본 파일

### 데이터

- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\Data\Bundles.xnb`
- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\Data\Bundles.ko-KR.xnb`
- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\Data\RandomBundles.xnb`

### 문자열

- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\Strings\BundleNames.xnb`
- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\Strings\BundleNames.ko-KR.xnb`

### UI / 스프라이트

- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\LooseSprites\JunimoNote.xnb`
- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\LooseSprites\JunimoNoteMobile.xnb`
- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\LooseSprites\BundleSprites.xnb`
- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\LooseSprites\JunimoNoteMobile_raccoon.xnb`
- `E:\SteamLibrary\steamapps\common\Stardew Valley\Content\LooseSprites\raccoon_bundle_menu.xnb`

## 언팩해 확인한 파일

- `C:\Users\smw31\Downloads\XNBExtract\UNPACKED\Data\Bundles.yaml`
- `C:\Users\smw31\Downloads\XNBExtract\UNPACKED\Data\Bundles.ko-KR.yaml`
- `C:\Users\smw31\Downloads\XNBExtract\UNPACKED\Strings\BundleNames.ko-KR.yaml`
- `C:\Users\smw31\Downloads\XNBExtract\UNPACKED\LooseSprites\JunimoNote.yaml`

보조 확인용으로 프로젝트 내부에도 언팩본이 있음:

- `E:\PROJECT\star dew\temp\xnb-inspect\out\JunimoNote\JunimoNote.png`
- `E:\PROJECT\star dew\temp\xnb-inspect\out\BundleSprites\BundleSprites.png`

## 핵심 결론

바닐라 번들 시스템은 크게 3층으로 나뉜다.

1. `Bundles.xnb`
   - 번들 요구조건, 보상, 슬롯 데이터가 들어 있다.
2. `BundleNames.xnb`
   - 번들 이름/표시 문자열 리소스가 들어 있다.
3. `JunimoNote.xnb`, `JunimoNoteMobile.xnb`, `BundleSprites.xnb`
   - 번들 메뉴 화면을 그릴 때 쓰는 UI 스프라이트 시트다.

즉, 바닐라 구조에서도:

- 실제 납품 규칙은 `데이터`
- 화면 틀은 `스프라이트 시트`
- 아이템 아이콘/수량/완료 표시는 `코드`

이렇게 분리되어 있다.

## `Bundles.xnb` 데이터 구조

언팩본 [Bundles.yaml](</C:/Users/smw31/Downloads/XNBExtract/UNPACKED/Data/Bundles.yaml:29>)의 `Construction` 항목:

```text
Crafts Room/17: "Construction/BO 114 1/388 99 0 388 99 0 390 99 0 709 10 0/4///Construction"
```

여기서 확실히 확인된 부분:

- `Crafts Room/17`
  - 어느 방의 몇 번째 번들인지 나타내는 키
- `Construction`
  - 내부 번들 이름
- `BO 114 1`
  - 보상 데이터
- `388 99 0 388 99 0 390 99 0 709 10 0`
  - 요구 재료 목록
  - `itemId amount quality` 3개 단위로 반복되는 구조
- 마지막 `Construction`
  - 표시용 이름 문자열

`Construction` 예시만 봐도 알 수 있는 점:

- 같은 아이템 ID가 여러 번 반복될 수 있다
- 품질 요구가 없는 경우 `0`이 들어간다
- 필요한 수량은 각 항목에 직접 박혀 있다

### 다른 샘플

[Quality Crops](</C:/Users/smw31/Downloads/XNBExtract/UNPACKED/Data/Bundles.yaml:22>)

```text
Pantry/3: "Quality Crops/BO 15 1/24 5 2 254 5 2 276 5 2 270 5 2/6/3//Quality Crops"
```

여기서는 후보가 4개지만 일부만 충족하면 되는 형태가 보인다.  
즉, 바닐라 번들은 항상 "전부 다 넣어야 함" 구조만 있는 게 아니다.

[Crab Pot](</C:/Users/smw31/Downloads/XNBExtract/UNPACKED/Data/Bundles.yaml:36>)

```text
Fish Tank/11: "Crab Pot/O 710 3/715 1 0 716 1 0 717 1 0 718 1 0 719 1 0 720 1 0 721 1 0 722 1 0 723 1 0 372 1 0/1/5//Crab Pot"
```

후보 아이템이 길게 이어지는 형태다.

[2,500g](</C:/Users/smw31/Downloads/XNBExtract/UNPACKED/Data/Bundles.yaml:40>)

```text
Vault/23: "2,500g/O 220 3/-1 2500 2500/4///2,500g"
```

돈 번들은 일반 아이템 ID 대신 `-1` 특수값을 사용한다.

## UI 관련 결론

[JunimoNote.yaml](</C:/Users/smw31/Downloads/XNBExtract/UNPACKED/LooseSprites/JunimoNote.yaml:14>)을 보면 `Texture2D` 메타데이터만 있다.

즉:

- `JunimoNote.xnb`는 상호작용 로직 파일이 아니다
- 단순히 UI 스프라이트 시트다
- 납품 판정, 완료 처리, 진행도 저장은 별도 코드가 담당한다

따라서 `yaml`은:

- 게임 실행 중 상호작용에 필요한 파일이 아니라
- XNB 언팩/리팩 과정용 작업 메타데이터다

## 이름 문자열 리소스

[BundleNames.ko-KR.yaml](</C:/Users/smw31/Downloads/XNBExtract/UNPACKED/Strings/BundleNames.ko-KR.yaml:19>)에는 번들 이름 문자열이 별도로 들어 있다.

예:

- `Rare Crops`
- `Fish Farmer's`
- `Engineer's`
- `Bookworm's`

이 파일은 이름/표기 리소스 쪽이며, 실제 납품 규칙 자체는 `Bundles.xnb`에 있다.

## 우리 모드에 적용할 때의 의미

`StardewTourism`에서 바닐라에 가깝게 가려면 두 방법이 있다.

### 1. 현재 방식 유지

- 모드 내부 C# 리스트로 요구 재료 정의
- 메뉴 배경 PNG는 모드 에셋으로 직접 그림
- 납품 수량은 `saveData`에 직접 저장

장점:

- 구현이 빠르다
- 디버깅이 쉽다
- 지금 코드와 가장 잘 맞는다

단점:

- 번들 규칙이 코드에 박힌다
- 선착장/기차역이 늘수록 코드가 반복된다

### 2. 바닐라 데이터 방식 흉내내기

- 관광 번들 전용 데이터 파일을 따로 둔다
- 한 줄에 `itemId amount quality` 구조로 정의한다
- 메뉴는 그 데이터를 읽어 자동으로 요구 슬롯을 만든다

장점:

- 버스정류장/선착장/기차역 확장이 쉬움
- 바닐라 구조와 닮아서 유지보수성이 좋음

단점:

- 파서가 하나 더 필요함
- 초기 작업량이 조금 늘어남

## 현재 판단

지금 단계에서는:

- UI는 커스텀 PNG 기반 유지
- 데이터 구조는 바닐라처럼 `itemId amount quality` 반복형으로 바꾸는 방향

이 가장 균형이 좋다.

즉,

- 화면은 지금처럼 우리 모드 전용으로 가져가고
- 요구 재료 정의만 바닐라처럼 데이터화하면 확장성이 좋아진다

## 추가 조사 후보

다음이 필요하면 이어서 조사 가능하다.

1. `RandomBundles.xnb` 언팩해서 리믹스/랜덤 번들 구조 확인
2. 게임 DLL 디컴파일로 실제 번들 메뉴 코드 확인
3. 우리 모드용 `bundle data` 포맷 설계
4. `BusStop`, `Dock`, `Railroad` 공통 메뉴 클래스로 정리

